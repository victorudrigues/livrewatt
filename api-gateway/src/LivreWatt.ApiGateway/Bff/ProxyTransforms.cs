using Microsoft.Net.Http.Headers;
using Yarp.ReverseProxy.Transforms;
using Yarp.ReverseProxy.Transforms.Builder;

namespace LivreWatt.ApiGateway.Bff;

internal static class ProxyTransforms
{
    // O serviço recebe o access token, nunca o cookie de sessão do navegador.
    public static void AttachUserToken(TransformBuilderContext builder)
        => builder.AddRequestTransform(context =>
        {
            context.ProxyRequest.Headers.Remove(HeaderNames.Cookie);
            context.ProxyRequest.Headers.Remove(AntiforgeryHeaderMiddleware.HeaderName);

            if (context.HttpContext.Items[UserAccessTokenMiddleware.ItemKey] is string token)
                context.ProxyRequest.Headers.Authorization = new("Bearer", token);

            return ValueTask.CompletedTask;
        });
}
