using LivreWatt.BuildingBlocks.Security;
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
using LivreWatt.Onboarding.Infra.Data.Context;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Comandos e consultas são JSON pequeno: 64 KB sobra e evita ler corpo gigante para a memória.
builder.WebHost.ConfigureKestrel(kestrel => kestrel.Limits.MaxRequestBodySize = 64 * 1024);

builder.Services.AddOnboarding(builder.Configuration);

// Valida o access token (JwtBearer) e registra as políticas por perfil. Negar por padrão:
// endpoint sem política explícita exige usuário autenticado.
builder.Services.AddLivreWattSecurity(builder.Configuration);

builder.Services.AddHealthChecks();

builder.Services.AddProblemDetails();

// Cada handler trata um tipo de exceção e devolve false para os demais, e o próximo tenta.
builder.Services.AddExceptionHandler<DomainExceptionHandler>();
builder.Services.AddExceptionHandler<NotFoundExceptionHandler>();
builder.Services.AddExceptionHandler<ConcurrencyConflictExceptionHandler>();

var app = builder.Build();

// Só no ambiente local em contêiner, onde ninguém roda o dotnet ef. Em produção a migração é
// um passo do deploy: com várias réplicas subindo juntas, cada uma tentaria migrar o banco.
if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<OnboardingDbContext>().Database.MigrateAsync();
}

app.UseExceptionHandler();

app.UseAuthentication();
app.UseAuthorization();

// Único endpoint público: o orquestrador precisa saber se o serviço está de pé sem ter um token.
app.MapHealthChecks("/health").AllowAnonymous();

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
