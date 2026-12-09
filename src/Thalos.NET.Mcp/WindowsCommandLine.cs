using System.Buffers;
using System.Text;

namespace Thalos.Mcp;

/// <summary>
/// How a stdio server's command becomes a Windows process: which file it names and the command line it starts with.
/// No shell resolves or parses it, except a batch file, which only <c>cmd.exe</c> can run.
/// </summary>
/// <remarks>
/// <para>
/// <b>Resolution.</b> A command with a directory part is resolved against the server's working directory. A bare name
/// is looked up in the directories of the server's own <c>PATH</c>, never in the working directory first, as
/// <c>cmd.exe</c> would: a run's workspace is written by the run, so a file planted there must not stand in for the
/// server. Each candidate is tried as named, when it has an extension, and then with each extension of the server's
/// <c>PATHEXT</c>.
/// </para>
/// <para>
/// <b>Executables</b> (<c>.exe</c>, <c>.com</c>) start directly, their arguments quoted by the rules the C runtime and
/// <c>CommandLineToArgvW</c> parse, the same rules <c>ProcessStartInfo.ArgumentList</c> uses. Nothing is expanded.
/// </para>
/// <para>
/// <b>Batch files</b> (<c>.cmd</c>, <c>.bat</c>), such as the <c>npx.cmd</c> shim npm installs, start as
/// <c>cmd.exe /d /e:on /v:off /s /c ""file" args"</c>. <c>cmd.exe</c> expands <c>%NAME%</c> even inside quotes and
/// cannot escape a quote inside a quoted argument, so a batch file's path or argument containing <c>%</c>, <c>"</c> or a
/// line break is refused rather than reach the batch file changed. Every other argument is quoted when it contains a
/// character that <c>cmd.exe</c> or a batch file's own argument splitting would act on.
/// </para>
/// </remarks>
internal static class WindowsCommandLine
{
    private const string DefaultPathExt = ".COM;.EXE;.BAT;.CMD";

    /// <summary>Characters that make an argument for a batch file need quotes: whitespace, cmd's operators and the batch argument delimiters.</summary>
    private static readonly SearchValues<char> BatchQuoteTriggers = SearchValues.Create(" \t&|<>^(),;=!");

    /// <summary>Characters no argument for a batch file may contain.</summary>
    private static readonly SearchValues<char> BatchRefused = SearchValues.Create("%\"\r\n\0");

    /// <summary>
    /// The file <paramref name="command"/> names and how to start it with <paramref name="arguments"/>.
    /// </summary>
    /// <param name="command">The definition's command.</param>
    /// <param name="arguments">The arguments, unquoted.</param>
    /// <param name="workingDirectory">The server's working directory, absolute.</param>
    /// <param name="environment">The server's environment: its <c>PATH</c> and <c>PATHEXT</c> are read, without regard to case.</param>
    /// <param name="systemDirectory">The directory that holds <c>cmd.exe</c>.</param>
    /// <param name="fileExists">Whether a file exists at a full path.</param>
    /// <exception cref="FileNotFoundException">No file matches the command.</exception>
    /// <exception cref="ArgumentException">The file is not an executable or batch file, or a batch file's path or argument cannot be passed unchanged.</exception>
    public static (string Application, string CommandLine) Build(
        string command, IReadOnlyList<string> arguments, string workingDirectory, IReadOnlyDictionary<string, string?> environment,
        string systemDirectory, Func<string, bool> fileExists)
    {
        var file = Resolve(command, workingDirectory, environment, fileExists);
        var extension = Path.GetExtension(file);
        if (extension.Equals(".exe", StringComparison.OrdinalIgnoreCase) || extension.Equals(".com", StringComparison.OrdinalIgnoreCase))
        {
            var line = new StringBuilder();
            line.Append('"').Append(file).Append('"');
            foreach (var argument in arguments)
            {
                line.Append(' ');
                AppendArgument(line, argument);
            }

            return (file, line.ToString());
        }

        if (extension.Equals(".cmd", StringComparison.OrdinalIgnoreCase) || extension.Equals(".bat", StringComparison.OrdinalIgnoreCase))
        {
            return BatchCommandLine(file, arguments, systemDirectory);
        }

        throw new ArgumentException($"MCP server command '{command}' resolves to '{file}', which is neither an executable (.exe, .com) nor a batch file (.cmd, .bat).", nameof(command));
    }

    /// <summary>The full path of the file <paramref name="command"/> names; see the class remarks.</summary>
    /// <exception cref="FileNotFoundException">No file matches.</exception>
    internal static string Resolve(string command, string workingDirectory, IReadOnlyDictionary<string, string?> environment, Func<string, bool> fileExists)
    {
        var extensions = Split(Get(environment, "PATHEXT") is { Length: > 0 } pathExt ? pathExt : DefaultPathExt);
        var hasDirectory = command.IndexOfAny(['\\', '/', ':']) >= 0;
        var bases = hasDirectory
            ? [Path.GetFullPath(Path.Combine(workingDirectory, command))]
            : Split(Get(environment, "PATH") ?? string.Empty)
                .Where(directory => Path.IsPathFullyQualified(directory))
                .Select(directory => Path.Combine(directory, command));

        foreach (var candidate in bases)
        {
            if (Path.HasExtension(command) && fileExists(candidate))
            {
                return candidate;
            }

            foreach (var extension in extensions)
            {
                if (fileExists(candidate + extension))
                {
                    return candidate + extension;
                }
            }
        }

        throw new FileNotFoundException(hasDirectory
            ? $"MCP server command '{command}' was not found relative to '{workingDirectory}'."
            : $"MCP server command '{command}' was not found in the server's PATH.");
    }

    /// <summary>
    /// Appends <paramref name="argument"/> so that <c>CommandLineToArgvW</c> and the C runtime parse it back unchanged:
    /// quoted when it is empty or holds whitespace or a quote, a quote escaped with a backslash, and the backslashes
    /// before a quote, or before the closing quote, doubled.
    /// </summary>
    internal static void AppendArgument(StringBuilder line, string argument)
    {
        if (argument.Length > 0 && !argument.Any(c => char.IsWhiteSpace(c) || c == '"'))
        {
            line.Append(argument);
            return;
        }

        line.Append('"');
        var at = 0;
        while (at < argument.Length)
        {
            var backslashes = 0;
            while (at < argument.Length && argument[at] == '\\')
            {
                backslashes++;
                at++;
            }

            if (at == argument.Length)
            {
                line.Append('\\', backslashes * 2);
            }
            else if (argument[at] == '"')
            {
                line.Append('\\', (backslashes * 2) + 1).Append('"');
                at++;
            }
            else
            {
                line.Append('\\', backslashes).Append(argument[at]);
                at++;
            }
        }

        line.Append('"');
    }

    /// <summary>
    /// The <c>CreateProcessW</c> environment block: <c>NAME=value</c> strings sorted by name without regard to case, as
    /// Windows requires, each ended by a NUL and the block by another. A <see langword="null"/> value leaves its name out;
    /// of names that differ only in case, the last one given wins.
    /// </summary>
    internal static string EnvironmentBlock(IReadOnlyDictionary<string, string?> environment)
    {
        var merged = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        foreach (var (name, value) in environment)
        {
            merged[name] = value;
        }

        var block = new StringBuilder();
        foreach (var (name, value) in merged.OrderBy(entry => entry.Key, StringComparer.OrdinalIgnoreCase))
        {
            if (value is not null)
            {
                block.Append(name).Append('=').Append(value).Append('\0');
            }
        }

        if (block.Length == 0)
        {
            block.Append('\0'); // an empty block is still two NULs
        }

        return block.Append('\0').ToString();
    }

    private static (string Application, string CommandLine) BatchCommandLine(string file, IReadOnlyList<string> arguments, string systemDirectory)
    {
        if (file.AsSpan().IndexOfAny(BatchRefused) >= 0)
        {
            throw new ArgumentException($"The batch file path '{file}' contains '%', '\"' or a line break, which cmd.exe would not pass unchanged.", nameof(file));
        }

        var cmd = Path.Combine(systemDirectory, "cmd.exe");
        var line = new StringBuilder();
        line.Append('"').Append(cmd).Append("\" /d /e:on /v:off /s /c \"\"").Append(file).Append('"');
        foreach (var argument in arguments)
        {
            if (argument.AsSpan().IndexOfAny(BatchRefused) >= 0)
            {
                throw new ArgumentException(
                    $"An argument for batch file '{file}' contains '%', '\"' or a line break, which cmd.exe would not pass unchanged. Start the program the batch file runs directly instead.",
                    nameof(arguments));
            }

            line.Append(' ');
            if (argument.Length > 0 && argument.AsSpan().IndexOfAny(BatchQuoteTriggers) < 0)
            {
                line.Append(argument);
                continue;
            }

            // Inside quotes cmd.exe takes every character but % and " literally; trailing backslashes are doubled so the
            // program the batch file passes them to does not read the closing quote as escaped.
            var trailing = argument.Length - argument.TrimEnd('\\').Length;
            line.Append('"').Append(argument).Append('\\', trailing).Append('"');
        }

        line.Append('"');
        return (cmd, line.ToString());
    }

    private static string? Get(IReadOnlyDictionary<string, string?> environment, string name)
    {
        string? found = null;
        foreach (var (key, value) in environment)
        {
            if (key.Equals(name, StringComparison.OrdinalIgnoreCase))
            {
                found = value; // the last of differently cased names wins, as it does when the block is built
            }
        }

        return found;
    }

    private static IEnumerable<string> Split(string list) =>
        list.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(entry => entry.Trim('"'))
            .Where(entry => entry.Length > 0);
}
