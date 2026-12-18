namespace LivreWatt.ApiGateway.Bff;

// Evita redirecionamento aberto: depois do login só se volta para um caminho do próprio site.
internal static class LocalReturnUrl
{
    public static string Sanitize(string? returnUrl)
    {
        if (string.IsNullOrEmpty(returnUrl)
            || returnUrl[0] != '/'
            || returnUrl.StartsWith("//", StringComparison.Ordinal)
            || returnUrl.StartsWith("/\\", StringComparison.Ordinal)
            || returnUrl.Any(char.IsControl))
            return "/";

        return returnUrl;
    }
}
