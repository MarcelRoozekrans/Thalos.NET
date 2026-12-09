namespace Thalos.Mcp;

/// <summary>One MCP server. Same JSON shape as Claude Code's <c>.mcp.json</c> entries.</summary>
public sealed class McpServerDefinition
{
    /// <summary>"stdio" | "http" | "sse". Defaults to "stdio" when <see cref="Command"/> is set, else "http".</summary>
    public string? Type { get; set; }

    /// <summary>
    /// Executable to launch (stdio), started without a shell. On Windows it is found through the server's own <c>PATH</c>
    /// and <c>PATHEXT</c>; a <c>.cmd</c> or <c>.bat</c> file runs through <c>cmd.exe</c>, and then an argument containing
    /// <c>%</c>, <c>"</c> or a line break fails the start.
    /// </summary>
    public string? Command { get; set; }

    /// <summary>Command-line arguments (stdio), passed unchanged: no shell expands or splits them.</summary>
    public IReadOnlyList<string>? Args { get; set; }

    /// <summary>Extra environment variables for the child process (stdio).</summary>
    public IReadOnlyDictionary<string, string>? Env { get; set; }

    /// <summary>
    /// stdio only: names of host environment variables passed through to the child. A stdio server does not inherit the
    /// host's environment: it starts from ModelContextProtocol's curated defaults
    /// (<c>StdioClientTransportOptions.GetDefaultEnvironmentVariables()</c>: PATH, HOME/USERPROFILE, TEMP and the like),
    /// then these, then <see cref="Env"/>. A secret such as GITHUB_TOKEN reaches a server only if it is listed here.
    /// </summary>
    public IReadOnlyList<string>? PassEnvironment { get; set; }

    /// <summary>Working directory for the child process (stdio).</summary>
    public string? Cwd { get; set; }

    /// <summary>Endpoint (http/sse).</summary>
    public string? Url { get; set; }

    /// <summary>Additional request headers (http/sse).</summary>
    public IReadOnlyDictionary<string, string>? Headers { get; set; }

    /// <summary>Connect + list-tools timeout. Default 30 seconds.</summary>
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>
    /// stdio only: how long a stop waits, after closing the server's standard input, for the server to exit before it is
    /// killed, on Windows together with every process in its job. A server that exits when its input ends stops at once;
    /// only one that does not waits the full timeout. After the kill the stop also waits, up to a fixed 30 s, until the
    /// killed processes have closed their handles, so the server's working directory is free when the stop returns.
    /// Default 2 seconds. In <c>.mcp.json</c> this is the <c>shutdownTimeout</c> property as a <c>hh:mm:ss</c> string
    /// (e.g. <c>"00:00:01"</c>).
    /// </summary>
    public TimeSpan ShutdownTimeout { get; set; } = TimeSpan.FromSeconds(2);

    /// <summary>
    /// stdio only: when set, each workflow run also gets its own copy of this server, started against the run's
    /// workspace by <see cref="RunMcpServerRegistry"/>. In <c>.mcp.json</c> this is the <c>runScoped</c> object.
    /// <see langword="null"/> means the server is host-wide only.
    /// </summary>
    public RunScopedMcpDefinition? RunScoped { get; set; }

    /// <summary><see cref="Type"/> lower-cased, or the default inferred from <see cref="Command"/>.</summary>
    public string EffectiveType => (Type ?? (Command is not null ? "stdio" : "http")).ToLowerInvariant();
}
