using System;
using System.Collections.Generic;
using Bks.Engine.Sessions;
using Xunit;

namespace Bks.Engine.Tests.Sessions;

public sealed class RequestHeaderTests
{
    [Fact]
    public void ToString_HidesTheCredentialAndTheExtraHeaders()
    {
        var header = new BksRequestHeader("dev-1", "wallet", "u-1", "a-1", "token-sigiloso-1",
            new Dictionary<string, string> { ["Authorization"] = "Bearer cabecalho-sigiloso-1" });

        var text = header.ToString();

        Assert.DoesNotContain("token-sigiloso-1", text, StringComparison.Ordinal);
        Assert.DoesNotContain("cabecalho-sigiloso-1", text, StringComparison.Ordinal);
        Assert.Contains("Credential = ***", text, StringComparison.Ordinal);
        Assert.Contains("Headers = 1", text, StringComparison.Ordinal);
        Assert.Contains("DeviceId = dev-1", text, StringComparison.Ordinal);
    }

    [Fact]
    public void ToString_WithoutCredential_ShowsItEmpty()
    {
        var text = new BksRequestHeader("dev-1", null, null, null, null, null).ToString();

        Assert.Contains("Credential = ,", text, StringComparison.Ordinal);
        Assert.Contains("Headers = 0", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Equality_StillComparesTheCredential()
    {
        var one = new BksRequestHeader("dev-1", null, null, null, "a", null);

        Assert.NotEqual(one, one with { Credential = "b" });
    }
}
