using System.Net;
using System.Net.Sockets;

namespace Thalos.Tests.Git.Workspaces;

public sealed class LoopbackHttpListenerTests
{
    /// <summary>
    /// The race behind the flake: another process takes the probed port before the listener binds it. The seam hands
    /// out a port that is already held, then a free one. Red: start only once, on the first port.
    /// </summary>
    [Fact]
    public void A_port_taken_between_probe_and_bind_is_replaced_by_a_new_one()
    {
        using var squatter = new TcpListener(IPAddress.Loopback, 0);
        squatter.Start();
        var taken = ((IPEndPoint)squatter.LocalEndpoint).Port;
        var picks = 0;

        var (listener, port) = LoopbackHttpListener.Start(() => ++picks == 1 ? taken : FreePort());
        using (listener)
        {
            // The free port is probed and released too, so it can be taken in turn: more than two picks is a retry
            // that worked as well.
            picks.Should().BeInRange(2, LoopbackHttpListener.MaxAttempts);
            port.Should().NotBe(taken);
            listener.IsListening.Should().BeTrue();
            listener.Prefixes.Should().Equal($"http://127.0.0.1:{port}/");
        }
    }

    /// <summary>A port that stays taken ends the retries after the bound. Red: retry once more than the bound.</summary>
    [Fact]
    public void A_start_that_keeps_finding_the_port_taken_gives_up_after_the_bound()
    {
        using var squatter = new TcpListener(IPAddress.Loopback, 0);
        squatter.Start();
        var taken = ((IPEndPoint)squatter.LocalEndpoint).Port;
        var picks = 0;

        var start = () => LoopbackHttpListener.Start(() =>
        {
            picks++;
            return taken;
        });

        start.Should().Throw<HttpListenerException>();
        picks.Should().Be(LoopbackHttpListener.MaxAttempts);
    }

    private static int FreePort()
    {
        using var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        return ((IPEndPoint)probe.LocalEndpoint).Port;
    }
}
