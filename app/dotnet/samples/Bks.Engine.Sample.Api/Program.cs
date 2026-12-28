using Bks.Engine;
using Bks.Engine.Sample.Api;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddBksEngine(engine => engine
    .UsePostgreSql()
    .SourceSystem("bks-engine-sample")
    .Tenants<ConfiguredTenants>()
    .Identity<DeclaredIdentity>()
    .Authorization<AllowAll>()
    .Transaction("CARD.PAYMENT", static payment => payment
        .Step<UndoNeedsReason>()
        .Step<PaymentLog>()));

var app = builder.Build();
app.MapTransactions();
app.Run();
