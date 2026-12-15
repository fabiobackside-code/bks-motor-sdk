using System;
using Bks.Engine.Extensibility;
using Xunit;

namespace Bks.Engine.Tests.Extensibility;

public sealed class BksSecretTests
{
    [Fact]
    public void ToString_HidesTheValue()
    {
        var secret = new BksSecret("s3gr3d0");

        Assert.Equal("***", secret.ToString());
        Assert.Equal("***", $"{secret}");
    }

    [Fact]
    public void Reveal_ReturnsTheValue()
    {
        Assert.Equal("s3gr3d0", new BksSecret("s3gr3d0").Reveal());
    }

    [Fact]
    public void Rejects_NullValue()
    {
        Assert.Throws<ArgumentNullException>(() => new BksSecret(null!));
    }
}
