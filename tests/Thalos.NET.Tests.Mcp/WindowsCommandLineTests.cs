using System.Text;
using Thalos.Mcp;

namespace Thalos.Tests.Mcp;

/// <summary>
/// How a Windows command is resolved and quoted, checked as plain string logic over a fake file system, so it runs on
/// every OS. Paths are built with the host's <see cref="Path"/>, since resolution combines them the same way.
/// </summary>
public sealed class WindowsCommandLineTests
{
    private static readonly string Root = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "thalos-cmdline"));
    private static readonly string Bin1 = Path.Combine(Root, "bin1");
    private static readonly string Bin2 = Path.Combine(Root, "bin2");
    private static readonly string Work = Path.Combine(Root, "work");
    private static readonly string System32 = Path.Combine(Root, "System32");

    /// <summary>Red: build arguments with a plain join, without AppendArgument's rules.</summary>
    [Theory]
    [InlineData("plain", "plain")]
    [InlineData("", "\"\"")]
    [InlineData("a b", "\"a b\"")]
    [InlineData("say \"hi\"", "\"say \\\"hi\\\"\"")]
    [InlineData(@"C:\dir\", @"C:\dir\")]
    [InlineData(@"C:\my dir\", "\"C:\\my dir\\\\\"")]
    [InlineData("a\\\"b", "\"a\\\\\\\"b\"")]
    [InlineData("100%", "100%")]
    public void An_argument_is_quoted_so_the_C_runtime_parses_it_back_unchanged(string argument, string expected)
    {
        var line = new StringBuilder();
        WindowsCommandLine.AppendArgument(line, argument);
        line.ToString().Should().Be(expected);
    }

    /// <summary>Red: search the working directory before PATH in Resolve.</summary>
    [Fact]
    public void A_bare_name_is_found_in_PATH_in_order_and_never_in_the_working_directory()
    {
        var files = Files(Path.Combine(Work, "server.exe"), Path.Combine(Bin2, "server.exe"), Path.Combine(Bin1, "other.exe"));

        var resolved = WindowsCommandLine.Resolve("server", Work, Env(), files.Contains);

        resolved.Should().Be(Path.Combine(Bin2, "server.EXE"), "the workspace is written by the run, so a file there must not stand in for the server");
    }

    /// <summary>Red: try only <c>.EXE</c> instead of each PATHEXT extension in order.</summary>
    [Fact]
    public void Each_PATHEXT_extension_is_tried_in_order_within_one_directory()
    {
        var files = Files(Path.Combine(Bin1, "npx.cmd"), Path.Combine(Bin1, "npx.bat"));

        WindowsCommandLine.Resolve("npx", Work, Env(pathExt: ".EXE;.CMD;.BAT"), files.Contains).Should().Be(Path.Combine(Bin1, "npx.CMD"));
    }

    /// <summary>Red: append PATHEXT extensions even when the command names one.</summary>
    [Fact]
    public void A_name_with_an_extension_is_taken_as_named()
    {
        var files = Files(Path.Combine(Bin1, "node.exe"));

        WindowsCommandLine.Resolve("node.exe", Work, Env(), files.Contains).Should().Be(Path.Combine(Bin1, "node.exe"));
    }

    /// <summary>Red: look a command with a directory part up in PATH instead of the working directory.</summary>
    [Fact]
    public void A_command_with_a_directory_part_is_resolved_against_the_working_directory()
    {
        var files = Files(Path.Combine(Work, "tools", "server.exe"));

        WindowsCommandLine.Resolve(Path.Combine("tools", "server"), Work, Env(), files.Contains).Should().Be(Path.Combine(Work, "tools", "server.EXE"));
    }

    /// <summary>Red: fall back to the host's own PATH when the server's environment has none.</summary>
    [Fact]
    public void A_command_not_in_the_servers_PATH_is_not_found()
    {
        var act = () => WindowsCommandLine.Resolve("server", Work, Env(), Files().Contains);

        act.Should().Throw<FileNotFoundException>().WithMessage("*'server'*PATH*");
    }

    /// <summary>Red: start an executable through cmd.exe.</summary>
    [Fact]
    public void An_executable_starts_directly_with_its_path_quoted()
    {
        var files = Files(Path.Combine(Bin1, "server.exe"));

        var (application, commandLine) = WindowsCommandLine.Build("server", ["a b", "100%"], Work, Env(), System32, files.Contains);

        application.Should().Be(Path.Combine(Bin1, "server.EXE"));
        commandLine.Should().Be($"\"{Path.Combine(Bin1, "server.EXE")}\" \"a b\" 100%");
    }

    /// <summary>
    /// Red, quoted: drop the quoting of BatchCommandLine, so <c>x&amp;y</c> and <c>a,b</c> reach cmd.exe bare.
    /// Red, backslashes: drop the doubling of trailing backslashes.
    /// </summary>
    [Fact]
    public void A_batch_file_runs_through_cmd_with_each_argument_that_cmd_would_act_on_quoted()
    {
        var shim = Path.Combine(Bin1, "npx.cmd");
        var files = Files(shim);

        var (application, commandLine) = WindowsCommandLine.Build("npx", ["-y", "x&y", "a,b", "a b", @"C:\my dir\", @"C:\dir\", ""], Work, Env(pathExt: ".CMD"), System32, files.Contains);

        application.Should().Be(Path.Combine(System32, "cmd.exe"));
        commandLine.Should().Be(
            $"\"{Path.Combine(System32, "cmd.exe")}\" /d /e:on /v:off /s /c \"\"{Path.Combine(Bin1, "npx.CMD")}\" -y \"x&y\" \"a,b\" \"a b\" \"C:\\my dir\\\\\" C:\\dir\\ \"\"\"");
    }

    /// <summary>Red: drop the refusal of <c>%</c>, <c>"</c> and line breaks in BatchCommandLine.</summary>
    [Theory]
    [InlineData("100%")]
    [InlineData("%PATH%")]
    [InlineData("say \"hi\"")]
    [InlineData("two\nlines")]
    public void An_argument_cmd_would_change_is_refused_for_a_batch_file(string argument)
    {
        var files = Files(Path.Combine(Bin1, "npx.cmd"));

        var act = () => WindowsCommandLine.Build("npx.cmd", [argument], Work, Env(), System32, files.Contains);

        act.Should().Throw<ArgumentException>().WithMessage("*batch file*");
    }

    /// <summary>Red: drop the refusal of <c>%</c> in the batch file's own path in BatchCommandLine.</summary>
    [Fact]
    public void A_batch_file_whose_path_cmd_would_change_is_refused()
    {
        var shim = Path.Combine(Root, "100%", "npx.cmd");

        var act = () => WindowsCommandLine.Build(shim, [], Work, Env(), System32, Files(shim).Contains);

        act.Should().Throw<ArgumentException>().WithMessage("*batch file path*");
    }

    /// <summary>Red: start any resolved file, whatever its extension.</summary>
    [Fact]
    public void A_file_that_is_neither_executable_nor_batch_is_refused()
    {
        var files = Files(Path.Combine(Bin1, "server.ps1"));

        var act = () => WindowsCommandLine.Build("server.ps1", [], Work, Env(), System32, files.Contains);

        act.Should().Throw<ArgumentException>().WithMessage("*neither an executable*");
    }

    /// <summary>
    /// Red, sorted: append the names in the order given. Red, null: write a null value as an empty one. Red, case: keep
    /// both of two names that differ only in case.
    /// </summary>
    [Fact]
    public void The_environment_block_is_sorted_without_case_skips_null_values_and_keeps_the_last_of_one_name()
    {
        var block = WindowsCommandLine.EnvironmentBlock(new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            ["Path"] = "first",
            ["b"] = "2",
            ["A"] = "1",
            ["UNSET"] = null,
            ["PATH"] = "second",
        });

        block.Should().Be("A=1\0b=2\0Path=second\0\0");
    }

    [Fact]
    public void An_empty_environment_block_is_two_NULs()
    {
        WindowsCommandLine.EnvironmentBlock(new Dictionary<string, string?>(StringComparer.Ordinal)).Should().Be("\0\0");
    }

    private static Dictionary<string, string?> Env(string pathExt = ".COM;.EXE;.BAT;.CMD") => new(StringComparer.Ordinal)
    {
        ["Path"] = $"{Bin1};\"{Bin2}\";;relative",
        ["PATHEXT"] = pathExt,
    };

    /// <summary>A file system that holds exactly <paramref name="paths"/>, matched without regard to case as on Windows.</summary>
    private static HashSet<string> Files(params string[] paths) => new(paths, StringComparer.OrdinalIgnoreCase);
}
