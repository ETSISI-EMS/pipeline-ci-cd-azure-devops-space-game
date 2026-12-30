using System;
using System.Net;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace TailSpin.SpaceGame.Web.Tests;

// Pruebas de integración: arrancan la aplicación en memoria y le envían peticiones HTTP.
public sealed class WebApplicationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    private static readonly WebApplicationFactoryClientOptions Options = new()
    {
        BaseAddress = new Uri("https://localhost"),
        AllowAutoRedirect = false
    };

    public WebApplicationTests(WebApplicationFactory<Program> factory) => _factory = factory;

    [Theory]
    [InlineData("/")]
    [InlineData("/Home/Privacy")]
    [InlineData("/profile/1")]
    [InlineData("/css/site.min.css")]
    public async Task Get_ReturnsSuccess(string url)
    {
        var response = await _factory.CreateClient(Options).GetAsync(url);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task UnknownProfile_RedirectsToHome()
    {
        var response = await _factory.CreateClient(Options).GetAsync("/profile/no-existe");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/", response.Headers.Location?.OriginalString);
    }
}
