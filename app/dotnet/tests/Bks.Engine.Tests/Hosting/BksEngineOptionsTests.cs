using System;
using Bks.Engine.Hosting;
using Xunit;

namespace Bks.Engine.Tests.Hosting;

public sealed class BksEngineOptionsTests
{
    [Fact]
    public void Defaults_AreTheDocumentedOnes()
    {
        var options = new BksEngineOptions { TenantId = "acme" };

        Assert.Equal(BksDatabase.PostgreSql, options.Database);
        Assert.Equal(TimeSpan.FromMinutes(5), options.ExecutionTimeout);
        Assert.Equal("ConnectionString", options.ConnectionSecretName);
        Assert.Empty(options.Secrets);
        Assert.Equal(60999, options.DefaultFailureCode);
        Assert.Equal("Transação não concluída", options.DefaultFailureMessage);
    }

    [Fact]
    public void Database_HasOneValue_PostgreSqlAtZero()
    {
        var value = Assert.Single(Enum.GetValues<BksDatabase>());

        Assert.Equal(BksDatabase.PostgreSql, value);
        Assert.Equal(0, (int)value);
    }
}
