using Thalos.Mcp;

namespace Thalos.Tests.Mcp;

/// <summary>A stdio server waits silently for its next request, and the read of its output waits as long as it does.</summary>
[Collection(CappedThreadPoolTests.Name)]
public sealed class StdioServerOutputReadTests : IDisposable
{
    private static readonly TimeSpan HangGuard = TimeSpan.FromMinutes(2);
    private readonly string _root = Directory.CreateTempSubdirectory("thalos-stdio-read-").FullName;

    /// <summary>
    /// A pending read of an idle server's output holds no thread-pool thread, or a few idle servers starve the host's
    /// pool. Red: in WindowsJobProcess, open the parent's ends of the pipes for synchronous I/O, with CreatePipe and
    /// isAsync false; each pending read then holds a worker thread, and the queued work item never runs.
    /// </summary>
    [Fact]
    public async Task Pending_reads_of_idle_servers_hold_no_thread_pool_thread()
    {
        var reads = new List<Task<int>>();
        var ran = await CappedThreadPool.QueuedWorkRunsAsync(
            count =>
            {
                var servers = new List<StdioServerProcess>();
                for (var i = 0; i < count; i++)
                {
                    var server = StdioServerProcess.Start(Launch());
                    servers.Add(server);
                    reads.Add(server.StandardOutput.ReadAsync(new byte[1]).AsTask());
                }

                return servers;
            },
            servers =>
            {
                foreach (var server in servers)
                {
                    server.Dispose();
                }
            },
            TimeSpan.FromSeconds(10));

        foreach (var read in reads)
        {
            try
            {
                await read.WaitAsync(HangGuard);
            }
            catch (Exception ex) when (ex is IOException or ObjectDisposedException or OperationCanceledException)
            {
                // the server was ended under the read
            }
        }

        ran.Should().BeTrue("a read that waits for a silent server holds no worker thread while it waits");
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(_root, recursive: true);
        }
        catch (IOException)
        {
            // best effort
        }
    }

    private StdioServerLaunch Launch() =>
        new("idle", "dotnet", [McpServerFixture.ServerDll], StdioEnvironment.Build(new McpServerDefinition(), overrides: null, System.Environment.GetEnvironmentVariable), _root, TimeSpan.FromSeconds(1));
}
