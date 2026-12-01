using System.Reflection;
using Bks.Engine.Internal.Contract;
using Xunit;

namespace Bks.Engine.Tests.Internal.Contract;

public sealed class TransactionRegistrationTests
{
    [Fact]
    public void Binding_DeclaresNoVariance()
    {
        var parameters = typeof(ITransactionBinding<,>).GetGenericArguments();

        Assert.All(parameters, parameter =>
            Assert.Equal(GenericParameterAttributes.None, parameter.GenericParameterAttributes & GenericParameterAttributes.VarianceMask));
        Assert.Equal(2, parameters.Length);
    }
}
