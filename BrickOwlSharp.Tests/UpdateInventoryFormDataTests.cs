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
using System.Threading;
using System.Threading.Tasks;
using BrickOwlSharp.Client;
using Xunit;

namespace BrickOwlSharp.Tests;

public class UpdateInventoryFormDataTests
{
    private sealed class CapturingHandler : HttpMessageHandler
    {
        public string? CapturedBody { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (request.Content != null)
                CapturedBody = await request.Content.ReadAsStringAsync();
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{\"status\":\"success\"}")
            };
        }
    }

    [Fact]
    public async Task UpdateInventoryAsync_SalesPercent_IsSentAsSalePercent()
    {
        var handler = new CapturingHandler();
        var client = BrickOwlClientFactory.Build(new HttpClient(handler));

        await client.UpdateInventoryAsync(new UpdateInventory { LotId = 1, SalesPercent = 15 }, apiKey: "key");

        Assert.Contains("sale_percent=15", handler.CapturedBody);
        Assert.DoesNotContain("sales_percent", handler.CapturedBody);
    }

    [Fact]
    public async Task UpdateInventoryAsync_SalesPercentZero_IsSentToClearTheSale()
    {
        var handler = new CapturingHandler();
        var client = BrickOwlClientFactory.Build(new HttpClient(handler));

        await client.UpdateInventoryAsync(new UpdateInventory { LotId = 1, SalesPercent = 0 }, apiKey: "key");

        Assert.Contains("sale_percent=0", handler.CapturedBody);
    }
}
