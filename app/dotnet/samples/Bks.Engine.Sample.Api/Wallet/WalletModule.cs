using Bks.Engine.Hosting;
using Bks.Engine.Sample.Api.Transactions;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace Bks.Engine.Sample.Api.Wallet;

/// <summary>A carteira: validar senha e consultar saldo.</summary>
public static class WalletModule
{
    /// <summary>Validar a senha da conta.</summary>
    public const string PasswordValidate = "WALLET.PASSWORD.VALIDATE";

    /// <summary>Consultar o saldo da conta.</summary>
    public const string BalanceGet = "WALLET.BALANCE.GET";

    private const string Channel = "wallet";

    /// <summary>Registra as transações do domínio.</summary>
    public static IServiceCollection AddWallet(this IServiceCollection services) =>
        services
            .AddBksTransaction<PasswordInput, PasswordEnvelope, PasswordCheck>(PasswordValidate, transaction => transaction
                .Envelope((seed, input) => new PasswordEnvelope(seed, input)).Executor<PasswordExecutor>())
            .AddBksTransaction<BalanceInput, BalanceEnvelope, AccountBalance>(BalanceGet, transaction => transaction
                .Envelope((seed, input) => new BalanceEnvelope(seed, input)).Executor<BalanceExecutor>());

    /// <summary>Mapeia um <c>POST</c> por transação no grupo <c>/wallet</c>.</summary>
    public static void MapWallet(this WebApplication app)
    {
        var group = app.MapGroup("/wallet");
        group.MapTransaction<PasswordInput, PasswordCheck>("/password/validate", Channel, PasswordValidate, KeyRule.None);
        group.MapTransaction<BalanceInput, AccountBalance>("/balance", Channel, BalanceGet, KeyRule.None);
    }
}
