using LivreWatt.Onboarding.Api;
using LivreWatt.Onboarding.Api.Extensions;
using LivreWatt.Onboarding.Api.Features.ActivateMigration;
using LivreWatt.Onboarding.Api.Features.CancelMigration;
using LivreWatt.Onboarding.Api.Features.GetMigrationRequest;
using LivreWatt.Onboarding.Api.Features.ListMigrationRequests;
using LivreWatt.Onboarding.Api.Features.RegisterCommercialAgreement;
using LivreWatt.Onboarding.Api.Features.RejectMigration;
using LivreWatt.Onboarding.Api.Features.RequestMigration;
using LivreWatt.Onboarding.Api.Features.SignMigrationContract;
using LivreWatt.Onboarding.Api.Features.ValidateMigration;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOnboarding(builder.Configuration);

builder.Services.AddProblemDetails();

// Cada handler trata um tipo de exceção e devolve false para os demais, e o próximo tenta.
builder.Services.AddExceptionHandler<DomainExceptionHandler>();
builder.Services.AddExceptionHandler<NotFoundExceptionHandler>();
builder.Services.AddExceptionHandler<ConcurrencyConflictExceptionHandler>();

var app = builder.Build();

app.UseExceptionHandler();

app.MapGet("/", () => "Hello World!");
app.MapRequestMigration();
app.MapRegisterCommercialAgreement();
app.MapGetMigrationRequest();
app.MapListMigrationRequests();
app.MapValidateMigration();
app.MapSignMigrationContract();
app.MapActivateMigration();
app.MapRejectMigration();
app.MapCancelMigration();

app.Run();

// Expõe o Program para os testes de integração subirem a API (WebApplicationFactory).
public partial class Program;
