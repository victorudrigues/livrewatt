using LivreWatt.BuildingBlocks.Messaging;
using LivreWatt.Onboarding.Api;
using LivreWatt.Onboarding.Api.Features.RequestMigration;
using LivreWatt.Onboarding.Application.Features.RequestMigration;
using LivreWatt.Onboarding.Infra.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfraData(
    builder.Configuration.GetConnectionString("Sql")
        ?? throw new InvalidOperationException("ConnectionStrings:Sql não configurado."));

builder.Services.AddMessaging(builder.Configuration);

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<RequestMigrationHandler>();

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();

var app = builder.Build();

app.UseExceptionHandler();

app.MapGet("/", () => "Hello World!");
app.MapRequestMigration();

app.Run();
