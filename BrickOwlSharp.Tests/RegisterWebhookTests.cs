#region License
// Copyright (c) 2024 Stephan Stapel
//
// Permission is hereby granted, free of charge, to any person
// obtaining a copy of this software and associated documentation
// files (the "Software"), to deal in the Software without
// restriction, including without limitation the rights to use,
// copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the
// Software is furnished to do so, subject to the following
// conditions:
//
// The above copyright notice and this permission notice shall be
// included in all copies or substantial portions of the Software.
//
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND,
// EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES
// OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND
// NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT
// HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY,
// WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING
// FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR
// OTHER DEALINGS IN THE SOFTWARE.
# endregion
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using BrickOwlSharp.Client;
using Xunit;

namespace BrickOwlSharp.Tests;

public class RegisterWebhookTests
{
    private sealed class Capture
    {
        public int RequestCount { get; set; }
        public string? Url { get; set; }
        public string? Body { get; set; }
        public string? Authorization { get; set; }
    }

    private static (IBrickOwlClient client, Capture capture) BuildClient(string responseJson = "{\"status\":\"success\"}")
    {
        var capture = new Capture();
        var handler = new StubHttpMessageHandler(async (request, _) =>
        {
            capture.RequestCount++;
            capture.Url = request.RequestUri?.ToString();
            capture.Authorization = request.Headers.Authorization?.ToString();
            if (request.Content != null)
                capture.Body = await request.Content.ReadAsStringAsync();
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(responseJson) };
        });
        return (BrickOwlClientFactory.Build(new HttpClient(handler), apiKey: "default-key"), capture);
    }

    [Fact]
    public async Task RegisterWebhookAsync_PostsWebhookPathToRegisterEndpoint()
    {
        var (client, capture) = BuildClient();

        bool result = await client.RegisterWebhookAsync("https://example.com/brickowl/webhook?store=7");

        Assert.True(result);
        Assert.Equal(1, capture.RequestCount);
        Assert.Equal("https://api.brickowl.com/v1/webhook/register", capture.Url);
        Assert.Equal("webhook_path=https%3A%2F%2Fexample.com%2Fbrickowl%2Fwebhook%3Fstore%3D7", capture.Body);
    }

    [Fact]
    public async Task RegisterWebhookAsync_WithExplicitApiKey_SendsKeyInHeaderOnly()
    {
        var (client, capture) = BuildClient();

        await client.RegisterWebhookAsync("https://example.com/hook", apiKey: "shop-key");

        Assert.Equal("Bearer shop-key", capture.Authorization);
        Assert.DoesNotContain("shop-key", capture.Body);
        Assert.DoesNotContain("shop-key", capture.Url);
    }

    [Fact]
    public async Task RegisterWebhookAsync_PlainHttpUrl_IsAccepted()
    {
        var (client, capture) = BuildClient();

        await client.RegisterWebhookAsync("http://example.com/hook");

        Assert.Equal(1, capture.RequestCount);
    }

    [Fact]
    public async Task RegisterWebhookAsync_ErrorStatus_ReturnsFalse()
    {
        var (client, _) = BuildClient("{\"status\":\"error\"}");

        Assert.False(await client.RegisterWebhookAsync("https://example.com/hook"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("/brickowl/webhook")]
    [InlineData("brickowl/webhook")]
    [InlineData("example.com/brickowl/webhook")]
    [InlineData("file:///C:/brickowl/webhook")]
    [InlineData("ftp://example.com/brickowl/webhook")]
    public async Task RegisterWebhookAsync_NotAnAbsoluteHttpUrl_ThrowsWithoutSending(string? webhookPath)
    {
        var (client, capture) = BuildClient();

        var exception = await Assert.ThrowsAsync<ArgumentException>(() => client.RegisterWebhookAsync(webhookPath!));

        Assert.Equal("webhookPath", exception.ParamName);
        Assert.Equal(0, capture.RequestCount);
    }
}
