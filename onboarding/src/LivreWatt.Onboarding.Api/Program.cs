using LivreWatt.Onboarding.Infra.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfraData(
    builder.Configuration.GetConnectionString("Sql")
        ?? throw new InvalidOperationException("ConnectionStrings:Sql não configurado."));

var app = builder.Build();

app.MapGet("/", () => "Hello World!");

app.Run();
