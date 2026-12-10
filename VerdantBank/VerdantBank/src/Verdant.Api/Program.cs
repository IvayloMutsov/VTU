using Verdant.Api.Endpoints;
using Verdant.Api.Ledger;
using Verdant.Contracts;

var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(options => VerdantJson.Apply(options.SerializerOptions));
builder.Services.AddSingleton(_ => new LedgerService());

var app = builder.Build();

DemoData.Seed(app.Services.GetRequiredService<LedgerService>());

app.MapLedgerEndpoints();

app.Run();

public partial class Program;
