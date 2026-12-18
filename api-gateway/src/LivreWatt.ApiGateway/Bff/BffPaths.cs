namespace LivreWatt.ApiGateway.Bff;

internal static class BffPaths
{
    public const string Api = "/api";
    public const string User = "/bff/user";
    public const string Login = "/bff/login";
    public const string Logout = "/bff/logout";
    public const string BackChannelLogout = "/bff/backchannel-logout";

    // Chamadas feitas por JavaScript: nunca redirecionam para o login (o fetch seguiria o
    // redirect para outra origem e falharia sem explicação); respondem 401 e o front decide.
    public static bool IsAjax(PathString path)
        => path.StartsWithSegments(Api) || path.StartsWithSegments(User);
}
