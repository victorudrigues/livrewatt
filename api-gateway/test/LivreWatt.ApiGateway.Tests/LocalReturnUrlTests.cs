using LivreWatt.ApiGateway.Bff;

namespace LivreWatt.ApiGateway.Tests;

public sealed class LocalReturnUrlTests
{
    [Theory]
    [InlineData("/migrations", "/migrations")]
    [InlineData("/migrations/1?x=2", "/migrations/1?x=2")]
    [InlineData(null, "/")]
    [InlineData("", "/")]
    [InlineData("https://evil.example/x", "/")]
    [InlineData("//evil.example", "/")]
    [InlineData("/\\evil.example", "/")]
    [InlineData("migrations", "/")]
    [InlineData("/a\r\nSet-Cookie: x", "/")]
    public void So_aceita_caminhos_do_proprio_site(string? input, string expected)
        => Assert.Equal(expected, LocalReturnUrl.Sanitize(input));
}
