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
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using BrickOwlSharp.Client;
using Xunit;

namespace BrickOwlSharp.Tests;

public class BrickOwlClientApiKeyTests
{
    private sealed class CapturingHandler : HttpMessageHandler
    {
        public string? CapturedUrl { get; private set; }
        public string? CapturedBody { get; private set; }
        public string? CapturedUserAgent { get; private set; }
        public string? CapturedAuthorization { get; private set; }
        private readonly string _responseJson;

        public CapturingHandler(string responseJson)
        {
            _responseJson = responseJson;
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            CapturedUrl = request.RequestUri?.ToString();
            CapturedUserAgent = request.Headers.UserAgent.ToString();
            CapturedAuthorization = request.Headers.Authorization?.ToString();
            if (request.Content != null)
                CapturedBody = await request.Content.ReadAsStringAsync();
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(_responseJson)
            };
        }
    }

    private sealed class TrackingHandler : HttpMessageHandler
    {
        public List<string> CapturedUrls { get; } = new();
        public List<string?> CapturedAuthorizations { get; } = new();
        private readonly Func<string, string> _responseSelector;

        public TrackingHandler(Func<string, string> responseSelector)
        {
            _responseSelector = responseSelector;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var url = request.RequestUri?.ToString() ?? string.Empty;
            CapturedUrls.Add(url);
            CapturedAuthorizations.Add(request.Headers.Authorization?.ToString());
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(_responseSelector(url))
            });
        }
    }

    private static (IBrickOwlClient client, CapturingHandler handler) BuildClient(string responseJson)
    {
        var handler = new CapturingHandler(responseJson);
        var client = BrickOwlClientFactory.Build(new HttpClient(handler));
        return (client, handler);
    }

    [Fact]
    public async Task GetOrdersAsync_WithoutApiKey_UsesInstanceApiKey()
    {
        BrickOwlClientConfiguration.Instance.ApiKey = "instance-key";
        var (client, handler) = BuildClient("[]");

        await client.GetOrdersAsync();

        Assert.Equal("Bearer instance-key", handler.CapturedAuthorization);
    }

    [Fact]
    public async Task GetOrdersAsync_WithExplicitApiKey_UsesExplicitKey()
    {
        BrickOwlClientConfiguration.Instance.ApiKey = "instance-key";
        var (client, handler) = BuildClient("[]");

        await client.GetOrdersAsync(apiKey: "explicit-key");

        Assert.Equal("Bearer explicit-key", handler.CapturedAuthorization);
    }

    [Fact]
    public async Task GetOrderAsync_WithExplicitApiKey_UsesSameKeyForBothRequests()
    {
        BrickOwlClientConfiguration.Instance.ApiKey = "instance-key";
        var trackingHandler = new TrackingHandler(url =>
            url.Contains("order/items") ? "[]" : "{}");
        var client = BrickOwlClientFactory.Build(new HttpClient(trackingHandler));

        await client.GetOrderAsync(42, apiKey: "shop-key");

        Assert.Equal(new[] { "Bearer shop-key", "Bearer shop-key" }, trackingHandler.CapturedAuthorizations);
    }

    [Fact]
    public async Task UpdateOrderStatusAsync_WithoutApiKey_UsesInstanceApiKeyInHeader()
    {
        BrickOwlClientConfiguration.Instance.ApiKey = "instance-key";
        var (client, handler) = BuildClient("{\"status\":\"success\"}");

        await client.UpdateOrderStatusAsync(1, OrderStatus.Processing);

        Assert.Equal("Bearer instance-key", handler.CapturedAuthorization);
    }

    [Fact]
    public async Task UpdateOrderStatusAsync_WithExplicitApiKey_UsesExplicitKeyInHeader()
    {
        BrickOwlClientConfiguration.Instance.ApiKey = "instance-key";
        var (client, handler) = BuildClient("{\"status\":\"success\"}");

        await client.UpdateOrderStatusAsync(1, OrderStatus.Processing, apiKey: "shop2-key");

        Assert.Equal("Bearer shop2-key", handler.CapturedAuthorization);
    }

    [Fact]
    public async Task UpdateOrderNoteAsync_WithExplicitApiKey_UsesExplicitKeyInHeader()
    {
        BrickOwlClientConfiguration.Instance.ApiKey = "instance-key";
        var (client, handler) = BuildClient("{\"status\":\"success\"}");

        await client.UpdateOrderNoteAsync(1, "test note", apiKey: "shop3-key");

        Assert.Equal("Bearer shop3-key", handler.CapturedAuthorization);
    }

    [Fact]
    public async Task GetOrdersAsync_DoesNotSendApiKeyInUrl()
    {
        BrickOwlClientConfiguration.Instance.ApiKey = "secret-key";
        var (client, handler) = BuildClient("[]");

        await client.GetOrdersAsync();

        Assert.DoesNotContain("key=", handler.CapturedUrl);
        Assert.DoesNotContain("secret-key", handler.CapturedUrl);
    }

    [Fact]
    public async Task UpdateOrderStatusAsync_DoesNotSendApiKeyInUrlOrFormData()
    {
        BrickOwlClientConfiguration.Instance.ApiKey = "secret-key";
        var (client, handler) = BuildClient("{\"status\":\"success\"}");

        await client.UpdateOrderStatusAsync(1, OrderStatus.Processing);

        Assert.DoesNotContain("secret-key", handler.CapturedUrl);
        Assert.DoesNotContain("key=", handler.CapturedBody);
        Assert.DoesNotContain("secret-key", handler.CapturedBody);
    }

    [Fact]
    public async Task UpdateInventoryAsync_DoesNotSendApiKeyInFormData()
    {
        BrickOwlClientConfiguration.Instance.ApiKey = "secret-key";
        var (client, handler) = BuildClient("{\"status\":\"success\"}");

        await client.UpdateInventoryAsync(new UpdateInventory { LotId = 1, ForSale = true }, apiKey: "lot-key");

        Assert.Equal("Bearer lot-key", handler.CapturedAuthorization);
        Assert.DoesNotContain("key=", handler.CapturedBody);
        Assert.DoesNotContain("lot-key", handler.CapturedBody);
    }

    [Fact]
    public async Task UpdateOrderStatusAsync_WithNoKeyAnywhere_ThrowsInvalidOperationException()
    {
        BrickOwlClientConfiguration.Instance.ApiKey = null;
        var (client, _) = BuildClient("{\"status\":\"success\"}");

        await Assert.ThrowsAsync<InvalidOperationException>(() => client.UpdateOrderStatusAsync(1, OrderStatus.Processing));
    }

    [Fact]
    public async Task GetOrdersAsync_KeyWithSurroundingWhitespace_SendsTrimmedKey()
    {
        BrickOwlClientConfiguration.Instance.ApiKey = "  file-key\r\n";
        var (client, handler) = BuildClient("[]");

        await client.GetOrdersAsync();

        Assert.Equal("Bearer file-key", handler.CapturedAuthorization);
    }

    [Fact]
    public async Task GetOrdersAsync_WhitespaceOnlyKey_ThrowsInvalidOperationException()
    {
        BrickOwlClientConfiguration.Instance.ApiKey = " \n";
        var (client, _) = BuildClient("[]");

        await Assert.ThrowsAsync<InvalidOperationException>(() => client.GetOrdersAsync());
    }

    [Fact]
    public async Task GetOrdersAsync_WithNoKeyAnywhere_ThrowsInvalidOperationException()
    {
        BrickOwlClientConfiguration.Instance.ApiKey = null;
        var (client, _) = BuildClient("[]");

        await Assert.ThrowsAsync<InvalidOperationException>(() => client.GetOrdersAsync());
    }

    [Fact]
    public async Task Build_WithFactoryApiKey_UsesFactoryKeyWhenNoPerCallKey()
    {
        BrickOwlClientConfiguration.Instance.ApiKey = null;
        var handler = new CapturingHandler("[]");
        var client = BrickOwlClientFactory.Build(new HttpClient(handler), apiKey: "factory-key");

        await client.GetOrdersAsync();

        Assert.Equal("Bearer factory-key", handler.CapturedAuthorization);
    }

    [Fact]
    public async Task Build_WithFactoryApiKey_PerCallKeyOverridesFactoryKey()
    {
        BrickOwlClientConfiguration.Instance.ApiKey = null;
        var handler = new CapturingHandler("[]");
        var client = BrickOwlClientFactory.Build(new HttpClient(handler), apiKey: "factory-key");

        await client.GetOrdersAsync(apiKey: "override-key");

        Assert.Equal("Bearer override-key", handler.CapturedAuthorization);
    }

    [Fact]
    public async Task GetOrdersAsync_WithMinUpdateTime_AppendsUpdateTimeAsUnixTimestamp()
    {
        BrickOwlClientConfiguration.Instance.ApiKey = "test-key";
        var (client, handler) = BuildClient("[]");
        var updateTime = new DateTime(2024, 1, 15, 12, 0, 0, DateTimeKind.Utc);
        var expectedTimestamp = ((DateTimeOffset)updateTime).ToUnixTimeSeconds();

        await client.GetOrdersAsync(minUpdateTime: updateTime);

        Assert.Contains($"update_time={expectedTimestamp}", handler.CapturedUrl);
    }

    [Fact]
    public async Task UpdateInventoryAsync_ForSaleFalse_SendsForSaleZeroInBody()
    {
        BrickOwlClientConfiguration.Instance.ApiKey = "test-key";
        var (client, handler) = BuildClient("{\"status\":\"success\"}");

        await client.UpdateInventoryAsync(new UpdateInventory { ForSale = false });

        Assert.Contains("for_sale=0", handler.CapturedBody);
    }

    [Fact]
    public async Task UpdateInventoryAsync_ForSaleTrue_SendsForSaleOneInBody()
    {
        BrickOwlClientConfiguration.Instance.ApiKey = "test-key";
        var (client, handler) = BuildClient("{\"status\":\"success\"}");

        await client.UpdateInventoryAsync(new UpdateInventory { ForSale = true });

        Assert.Contains("for_sale=1", handler.CapturedBody);
    }

    [Fact]
    public async Task UpdateInventoryAsync_ExternalIdSet_SendsExternalIdStringInBody()
    {
        // ExternalId is a caller-supplied opaque string tag (e.g. a GUID from the caller's own
        // system) that BrickOwl's API stores and echoes back verbatim - it was previously typed
        // as int?, which could not represent a non-numeric external id and was inconsistent with
        // NewInventory.ExternalId, which is already a string.
        BrickOwlClientConfiguration.Instance.ApiKey = "test-key";
        var (client, handler) = BuildClient("{\"status\":\"success\"}");

        await client.UpdateInventoryAsync(new UpdateInventory { ExternalId = "3f9a2b7c-1d4e-4a5b-9c6d-7e8f9a0b1c2d" });

        Assert.Contains("external_id=3f9a2b7c-1d4e-4a5b-9c6d-7e8f9a0b1c2d", handler.CapturedBody);
    }

    [Fact]
    public async Task UpdateInventoryAsync_UpdateExternalIdSet_SendsUpdateExternalIdStringInBody()
    {
        // ExternalId/LotId identify which lot the update targets; UpdateExternalId carries the
        // new external_id value to write onto that lot - it's a value field, not a boolean flag,
        // so it needs the same string type as ExternalId/NewInventory.ExternalId.
        BrickOwlClientConfiguration.Instance.ApiKey = "test-key";
        var (client, handler) = BuildClient("{\"status\":\"success\"}");

        await client.UpdateInventoryAsync(new UpdateInventory { UpdateExternalId = "3f9a2b7c-1d4e-4a5b-9c6d-7e8f9a0b1c2d" });

        Assert.Contains("update_external_id_1=3f9a2b7c-1d4e-4a5b-9c6d-7e8f9a0b1c2d", handler.CapturedBody);
    }

    [Fact]
    public async Task GetOrdersAsync_WithoutUserAgent_SendsDefaultUserAgent()
    {
        BrickOwlClientConfiguration.Instance.ApiKey = "test-key";
        BrickOwlClientConfiguration.Instance.UserAgent = null;
        var (client, handler) = BuildClient("[]");

        await client.GetOrdersAsync();

        Assert.Equal("BrickOwlSharp/1.0", handler.CapturedUserAgent);
    }

    [Fact]
    public async Task GetOrdersAsync_WithCustomUserAgent_SendsCustomUserAgent()
    {
        BrickOwlClientConfiguration.Instance.ApiKey = "test-key";
        BrickOwlClientConfiguration.Instance.UserAgent = "MyShop/2.3";
        var (client, handler) = BuildClient("[]");

        await client.GetOrdersAsync();

        Assert.Equal("MyShop/2.3", handler.CapturedUserAgent);
    }

    [Fact]
    public async Task UpdateOrderStatusAsync_WithCustomUserAgent_SendsCustomUserAgent()
    {
        BrickOwlClientConfiguration.Instance.ApiKey = "test-key";
        BrickOwlClientConfiguration.Instance.UserAgent = "MyShop/2.3";
        var (client, handler) = BuildClient("{\"status\":\"success\"}");

        await client.UpdateOrderStatusAsync(1, OrderStatus.Processing);

        Assert.Equal("MyShop/2.3", handler.CapturedUserAgent);
    }

    [Fact]
    public void UserAgent_SetToEmpty_FallsBackToDefault()
    {
        BrickOwlClientConfiguration.Instance.UserAgent = "";

        Assert.Equal("BrickOwlSharp/1.0", BrickOwlClientConfiguration.Instance.UserAgent);
    }
}
