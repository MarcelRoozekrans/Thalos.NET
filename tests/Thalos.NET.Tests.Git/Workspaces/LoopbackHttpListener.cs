using System.Net;
using System.Net.Sockets;

namespace Thalos.Tests.Git.Workspaces;

/// <summary>Starts an <see cref="HttpListener"/> on a free loopback port, for test HTTP servers.</summary>
/// <remarks>
/// <see cref="HttpListener"/> cannot bind port 0, so the port comes from a probe that binds port 0 and lets go of it
/// again. Another process can take the port between the probe and <see cref="HttpListener.Start"/>; CI runs the test
/// hosts of every project and framework at once. Probe and bind cannot be made atomic, so a start that finds the
/// port taken tries again on a new port, a bounded number of times.
/// </remarks>
internal static class LoopbackHttpListener
{
    /// <summary>How many ports a start tries before it gives up.</summary>
    public const int MaxAttempts = 10;

    /// <summary>Starts a listener on a port that a probe found free.</summary>
    public static (HttpListener Listener, int Port) Start() => Start(ProbeFreePort);

    /// <summary>Starts a listener on a port <paramref name="pickPort"/> returns, trying a new one while the port is taken.</summary>
    public static (HttpListener Listener, int Port) Start(Func<int> pickPort)
    {
        for (var attempt = 1; ; attempt++)
        {
            var port = pickPort();
            var listener = new HttpListener();
            listener.Prefixes.Add($"http://127.0.0.1:{port}/");
            try
            {
                listener.Start();
                return (listener, port);
            }
            catch (HttpListenerException ex) when (attempt < MaxAttempts && IsAddressInUse(ex))
            {
                listener.Close();
            }
            catch
            {
                listener.Close();
                throw;
            }
        }
    }

    /// <summary>
    /// Whether the start failed because the port is taken. On Linux and macOS the managed listener passes on the
    /// socket's errno, EADDRINUSE; on Windows http.sys answers with a Win32 error.
    /// </summary>
    private static bool IsAddressInUse(HttpListenerException ex)
    {
        if (OperatingSystem.IsWindows())
        {
            // ERROR_SHARING_VIOLATION: a process other than http.sys holds the port.
            // ERROR_ALREADY_EXISTS: another http.sys registration holds the prefix.
            return ex.ErrorCode is 32 or 183;
        }

        return ex.ErrorCode == (OperatingSystem.IsMacOS() ? 48 : 98);
    }

    private static int ProbeFreePort()
    {
        using var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        return ((IPEndPoint)probe.LocalEndpoint).Port;
    }
}
