using LivreWatt.Onboarding.Api;
using LivreWatt.Onboarding.Api.Extensions;
using LivreWatt.Onboarding.Api.Features.RequestMigration;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOnboarding(builder.Configuration);

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();

var app = builder.Build();

app.UseExceptionHandler();

app.MapGet("/", () => "Hello World!");
app.MapRequestMigration();

app.Run();
