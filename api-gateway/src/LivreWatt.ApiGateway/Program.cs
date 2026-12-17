using LivreWatt.ApiGateway.Bff;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddBffAuthentication(builder.Configuration);
builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"))
    .AddTransforms(ProxyTransforms.AttachUserToken);
builder.Services.AddHealthChecks();

var app = builder.Build();

// O Angular compilado é servido pelo próprio gateway: mesma origem, sem CORS e com o cookie
// SameSite funcionando sem exceções.
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseAuthentication();
app.UseMiddleware<AntiforgeryHeaderMiddleware>();
app.UseAuthorization();
app.UseMiddleware<UserAccessTokenMiddleware>();

app.MapHealthChecks("/health");
app.MapBffEndpoints();
app.MapReverseProxy();
app.MapFallbackToFile("{*path:regex(^(?!api/|bff/).*$)}", "index.html");

app.Run();

public partial class Program;
