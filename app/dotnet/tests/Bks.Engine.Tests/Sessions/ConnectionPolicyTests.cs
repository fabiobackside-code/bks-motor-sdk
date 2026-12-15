using System.Collections.Generic;
using System.Threading.Tasks;
using Bks.Engine.Hosting;
using Bks.Engine.Sessions.Results;
using Xunit;
using static Bks.Engine.Tests.Sessions.SessionTestKit;

namespace Bks.Engine.Tests.Sessions;

public sealed class ConnectionPolicyTests
{
    [Theory]
    [InlineData("Host=db.example.com;Database=bks;SSL Mode=Disable")]
    [InlineData("Host=db.example.com;Database=bks;SSL Mode=Prefer")]
    [InlineData("Host=db.example.com;Database=bks;SSL Mode=Allow")]
    [InlineData("Host=db.example.com;Database=bks")]
    [InlineData("Database=bks;SSL Mode=Require")]
    [InlineData("Host=db.example.com;SSL Mode=Require")]
    [InlineData("isto não é uma string de conexão")]
    [InlineData("Host=localhost,db.example.com;Database=bks;SSL Mode=Disable")]
    public async Task Rejects_52002(string connection)
    {
        using var provider = Build(Options(new() { ["ConnectionString"] = connection }));

        AssertFailure(await OpenAsync(provider), BksErrorType.Infrastructure, 52002);
    }

    [Theory]
    [InlineData("Host=localhost;Database=bks;SSL Mode=Disable")]
    [InlineData("Host=127.0.0.1;Database=bks")]
    [InlineData("Host=LOCALHOST;Database=bks;SSL Mode=Disable")]
    [InlineData("Host=db.example.com;Database=bks;SSL Mode=Require")]
    [InlineData("Host=db.example.com;Database=bks;SSL Mode=VerifyFull")]
    public async Task Accepts(string connection)
    {
        using var provider = Build(Options(new Dictionary<string, string> { ["ConnectionString"] = connection }));

        var result = await OpenAsync(provider);

        Assert.True(result.IsSuccess);
        await result.Value!.DisposeAsync();
    }

    [Fact]
    public async Task Rejection_DoesNotCarryTheConnectionString()
    {
        const string connection = "Host=db.example.com;Database=bks;Password=s3gr3d0;SSL Mode=Disable";
        using var provider = Build(Options(new() { ["ConnectionString"] = connection }));

        var result = await OpenAsync(provider);

        Assert.All(result.Errors, error =>
        {
            Assert.DoesNotContain("s3gr3d0", error.Message, System.StringComparison.Ordinal);
            Assert.DoesNotContain(connection, error.Message, System.StringComparison.Ordinal);
        });
    }
}
