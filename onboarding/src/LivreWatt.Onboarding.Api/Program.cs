using LivreWatt.BuildingBlocks.Messaging;
using LivreWatt.Onboarding.Api;
using LivreWatt.Onboarding.Api.Features.RequestMigration;
using LivreWatt.Onboarding.Application.Features.RequestMigration;
using LivreWatt.Onboarding.Infra.Data;
using LivreWatt.Onboarding.IntegrationEvents;
using Rebus.Config;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfraData(
    builder.Configuration.GetConnectionString("Sql")
        ?? throw new InvalidOperationException("ConnectionStrings:Sql não configurado."));

builder.Services.AutoRegisterHandlersFromAssemblyOf<MigrationRequestedHandler>();
builder.Services.AddMessaging(
    builder.Configuration,
    subscribe: bus => bus.Subscribe<MigrationRequested>());

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<RequestMigrationHandler>();

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();

var app = builder.Build();

app.UseExceptionHandler();

app.MapGet("/", () => "Hello World!");
app.MapRequestMigration();

app.Run();
