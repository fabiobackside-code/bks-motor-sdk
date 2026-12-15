using System;
using Bks.Engine.Hosting;
using Bks.Engine.Sample.Api.Clinic;
using Bks.Engine.Sample.Api.Gym;
using Bks.Engine.Sample.Api.Transactions;
using Bks.Engine.Sample.Api.Wallet;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

var options = builder.Configuration.GetSection("Bks").Get<BksEngineOptions>()
    ?? throw new InvalidOperationException("A seção Bks não está na configuração.");
builder.Services.AddBksEngine(options);
builder.Services.AddSampleTelemetry(builder.Configuration);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddBksReferenceDateProvider<CalendarReferenceDate>();
builder.Services.AddWallet();
builder.Services.AddGym();
builder.Services.AddClinic();
builder.Services.AddSampleIdempotencyCache(builder.Configuration);

var app = builder.Build();

app.MapWallet();
app.MapGym();
app.MapClinic();

app.Run();
