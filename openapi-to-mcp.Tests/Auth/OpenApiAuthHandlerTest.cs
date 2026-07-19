using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.OpenApi.Models;
using NUnit.Framework;
using OpenApiToMcp.Auth;

namespace OpenApiToMcp.Tests.Auth;

public class OpenApiAuthHandlerTest
{
    [Test]
    public async Task ShouldAddConfiguredApiKeyHeader()
    {
        var command = NewCommand();
        command.ApiKey = "api-key-value";
        command.ApiKeyHeader = "x-custom-key";
        var configuration = new OpenApiAuthConfiguration(command, new OpenApiDocument());
        var capture = new CaptureHandler();
        using var handler = new OpenApiAuthHandler(configuration) { InnerHandler = capture };
        using var client = new HttpClient(handler);

        await client.GetAsync("https://example.com/resource");

        Assert.That(capture.Request, Is.Not.Null);
        Assert.That(capture.Request!.Headers.GetValues("x-custom-key").Single(), Is.EqualTo("api-key-value"));
    }

    [Test]
    public void ShouldIgnoreMalformedAuthorizationOverride()
    {
        var command = NewCommand();
        command.BearerToken = "configured-token";
        var context = new DefaultHttpContext();
        context.Request.Headers.Authorization = "malformed";

        var configuration = new OpenApiAuthConfiguration(command, new OpenApiDocument(), context);

        Assert.That(configuration.BearerToken, Is.EqualTo("configured-token"));
    }

    private static Command NewCommand() => new()
    {
        OpenApi = "openapi.json",
        Transport = Transport.sdtio,
        ToolNamingStrategy = ToolNamingStrategy.extension_or_operationid_or_verbandpath,
    };

    private sealed class CaptureHandler : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            Request = request;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        }
    }
}
