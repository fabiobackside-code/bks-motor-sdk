using System;
using Bks.Engine.Hosting;
using Bks.Engine.Sample.Api.Sessions;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;

var builder = WebApplication.CreateBuilder(args);

var options = builder.Configuration.GetSection("Bks").Get<BksEngineOptions>()
    ?? throw new InvalidOperationException("A seção Bks não está na configuração.");
builder.Services.AddBksEngine(options);

var app = builder.Build();

app.MapSessionGroup("/wallet", "wallet");
app.MapSessionGroup("/gym", "gym");
app.MapSessionGroup("/clinic", "clinic");

app.Run();
