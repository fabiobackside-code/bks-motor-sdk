using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Bks.Engine.Internal.Database.PostgreSql;
using Bks.Engine.Internal.Ports;
using Bks.Engine.Tests.Architecture.Sources;
using Xunit;

namespace Bks.Engine.Tests.Internal.Database.PostgreSql;

public sealed class PostgreSqlConnectionTests
{
    private const string ConnectorFile = "src/Bks.Engine/Internal/Database/PostgreSql/PostgreSqlConnector.cs";

    [Fact]
    public void Of_RefusesAConnectionOfAnotherType()
    {
        var of = typeof(PostgreSqlConnection).GetMethod("Of", BindingFlags.Public | BindingFlags.Static, [typeof(IDatabaseConnection)]);
        Assert.True(of is not null, "PostgreSqlConnection.Of(IDatabaseConnection) não existe");

        var thrown = Assert.Throws<TargetInvocationException>(() => of!.Invoke(null, [new OtherConnection()]));

        Assert.IsType<InvalidOperationException>(thrown.InnerException);
    }

    [Fact]
    public void Adapter_HasNoDirectCast_OutsideOf()
    {
        var casts = SourceTree.ReadEngineSources(AppContext.BaseDirectory)
            .Where(file => file.RelativePath != ConnectorFile && file.Content.Contains("(PostgreSqlConnection)", StringComparison.Ordinal))
            .Select(file => file.RelativePath)
            .ToList();

        Assert.Empty(casts);
    }

    private sealed class OtherConnection : IDatabaseConnection
    {
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
