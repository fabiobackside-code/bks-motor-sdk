using System.Threading.Tasks;
using Bks.Engine.Hosting;
using Bks.Engine.Sessions.Results;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static Bks.Engine.Tests.Sessions.SessionTestKit;

namespace Bks.Engine.Tests.Sessions;

public sealed class IdentityTests
{
    [Fact]
    public async Task EveryIdentityRejection_HasTheSameCodeAndMessage()
    {
        using var trusted = Build(Options());
        using var rejecting = Build(Options(), services => services.AddBksIdentityResolver<RejectingIdentityResolver>());
        using var otherTenant = Build(Options(), services => services.AddBksIdentityResolver<OtherTenantIdentityResolver>());

        BksResult<Bks.Engine.Sessions.IBksSession>[] results =
        [
            await OpenAsync(trusted, ValidHeader with { UserId = null }),
            await OpenAsync(rejecting),
            await OpenAsync(otherTenant),
        ];

        Assert.All(results, result => AssertFailure(result, BksErrorType.Security, 70001));
        Assert.All(results, result => Assert.Equal(results[0].Errors[0].Message, result.Errors[0].Message));
    }

    [Fact]
    public async Task ConsumerResolverFailure_DoesNotLeakItsOwnCode()
    {
        using var provider = Build(Options(), services => services.AddBksIdentityResolver<RejectingIdentityResolver>());

        var result = await OpenAsync(provider);

        Assert.DoesNotContain(result.Errors, error => error.Code == 79999);
    }
}
