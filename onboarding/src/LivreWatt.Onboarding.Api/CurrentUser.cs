using System.Security.Claims;
using LivreWatt.Onboarding.Application.Abstractions;
using LivreWatt.Onboarding.Domain.Actors;

namespace LivreWatt.Onboarding.Api;

// Autor das ações vindas por HTTP: o usuário do access token já validado pelo JwtBearer.
// Falha em vez de devolver um autor genérico: uma trilha de auditoria com "desconhecido"
// parece completa e não está.
public sealed class CurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public Actor Actor
    {
        get
        {
            var user = accessor.HttpContext?.User;
            var id = user?.FindFirstValue("sub");

            if (user?.Identity?.IsAuthenticated != true || string.IsNullOrWhiteSpace(id))
                throw new InvalidOperationException("Caso de uso executado sem usuário autenticado.");

            var name = user.FindFirstValue("name") ?? user.Identity.Name ?? id;

            return new Actor(id, name);
        }
    }
}
