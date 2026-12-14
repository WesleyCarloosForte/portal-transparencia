using System.Net;

namespace TransparenciaPuertoAdela.Importer.Tests;

public class IpRangeGuardTests
{
    [Theory]
    [InlineData("127.0.0.1")] [InlineData("127.255.255.254")]
    [InlineData("10.0.0.1")] [InlineData("10.255.255.255")]
    [InlineData("172.16.0.1")] [InlineData("172.31.255.255")]
    [InlineData("192.168.1.1")]
    [InlineData("169.254.169.254")]
    [InlineData("0.0.0.0")] [InlineData("0.1.2.3")]
    [InlineData("100.64.0.1")] [InlineData("100.127.255.255")]
    [InlineData("224.0.0.1")] [InlineData("239.255.255.250")]
    [InlineData("255.255.255.255")] [InlineData("240.0.0.1")]
    [InlineData("::1")] [InlineData("::")]
    [InlineData("fe80::1")] [InlineData("febf::1")]
    [InlineData("fc00::1")] [InlineData("fd12:3456::1")]
    [InlineData("ff02::1")]
    [InlineData("::ffff:127.0.0.1")] [InlineData("::ffff:10.0.0.1")] [InlineData("::ffff:169.254.169.254")]
    [InlineData("64:ff9b::7f00:1")]
    public void Blocks_non_public(string ip) => Assert.True(IpRangeGuard.IsBlocked(IPAddress.Parse(ip)), ip);

    [Theory]
    [InlineData("93.184.216.34")] [InlineData("8.8.8.8")]
    [InlineData("172.15.255.255")] [InlineData("172.32.0.1")]
    [InlineData("100.63.255.255")] [InlineData("100.128.0.1")]
    [InlineData("2606:2800:220:1::1")] [InlineData("::ffff:8.8.8.8")]
    public void Allows_public(string ip) => Assert.False(IpRangeGuard.IsBlocked(IPAddress.Parse(ip)), ip);

    [Fact]
    public void Loopback_allowed_only_with_internal_flag()
    {
        Assert.False(IpRangeGuard.IsBlocked(IPAddress.Loopback, allowLoopback: true));
        Assert.False(IpRangeGuard.IsBlocked(IPAddress.IPv6Loopback, allowLoopback: true));
        Assert.True(IpRangeGuard.IsBlocked(IPAddress.Parse("10.0.0.1"), allowLoopback: true));
    }
}
