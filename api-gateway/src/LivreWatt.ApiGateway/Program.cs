using LivreWatt.ApiGateway.Bff;
using LivreWatt.ApiGateway.Hardening;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(kestrel =>
{
    // Não anunciar o servidor: é informação de graça para quem procura versões vulneráveis.
    kestrel.AddServerHeader = false;
    // As chamadas da API são JSON pequeno; 64 KB sobra e corta corpo gigante antes do Onboarding.
    kestrel.Limits.MaxRequestBodySize = 64 * 1024;
});

builder.Services.AddGatewayDataProtection(builder.Configuration);
builder.Services.AddProblemDetails();
builder.Services.AddBffAuthentication(builder.Configuration);
builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"))
    .AddTransforms(ProxyTransforms.AttachUserToken);
builder.Services.AddHealthChecks();
builder.Services.AddGatewayRateLimiting(builder.Configuration);
builder.Services.AddTrustedForwardedHeaders(builder.Configuration);

var app = builder.Build();

// Primeiro de todos: esquema e IP corretos antes de qualquer decisão que dependa deles.
app.UseForwardedHeaders();
// Erro não tratado sai como ProblemDetails genérico, em qualquer ambiente: sem pilha, cabeçalhos
// nem cookies na resposta. O detalhe fica no log.
app.UseExceptionHandler();
app.UseMiddleware<SecurityEventLoggingMiddleware>();
app.UseMiddleware<SecurityHeadersMiddleware>();

if (!app.Environment.IsDevelopment())
    app.UseHsts();

// O Angular compilado é servido pelo próprio gateway: mesma origem, sem CORS e com o cookie
// SameSite funcionando sem exceções.
app.UseDefaultFiles();
app.UseStaticFiles();
// Roteamento explícito depois dos estáticos: sem isso o fallback do SPA é escolhido antes e
// o UseStaticFiles se cala, devolvendo index.html no lugar de cada .js.
app.UseRouting();

app.UseAuthentication();
// Depois da autenticação, para o limite ser por usuário quando houver sessão.
app.UseRateLimiter();
app.UseMiddleware<AntiforgeryHeaderMiddleware>();
app.UseAuthorization();
app.UseMiddleware<UserAccessTokenMiddleware>();

app.MapHealthChecks("/health");
app.MapBffEndpoints();
app.MapBackChannelLogout();
app.MapReverseProxy();
app.MapFallbackToFile("{*path:regex(^(?!api/|bff/).*$)}", "index.html");

app.Run();

public partial class Program;
