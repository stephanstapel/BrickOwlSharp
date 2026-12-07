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
using System.Text.Json;
using System.Threading.Tasks;
using BrickOwlSharp.Client;
using Xunit;

namespace BrickOwlSharp.Tests;

public class OrderAdditionalDataTests
{
    private const string OrderListJson = """
        [{"order_id":"1001","order_date":"1700000000","total_quantity":"5","total_lots":"2","base_order_total":"12.34","status_id":"2",
          "status":"Payment Received","unmapped_list_field":{"nested":"value"}}]
        """;

    private const string OrderViewJson = """
        {"order_id":"1001","store_id":"77","status_id":"2","base_order_total":"12.34","buyer_name":"Jane",
         "unmapped_view_field":"view-value","unmapped_flag":true}
        """;

    private const string OrderItemsJson = """
        [{"order_item_id":"555","lot_id":"321","name":"Brick 2 x 4","ordered_quantity":"3","base_price":"0.25",
          "external_lot_ids":{"other":"abc"},"unmapped_item_field":42}]
        """;

    private static IBrickOwlClient BuildClient()
    {
        var handler = new StubHttpMessageHandler((request, _) =>
        {
            string path = request.RequestUri!.AbsolutePath;
            string body = path.EndsWith("order/list") ? OrderListJson
                : path.EndsWith("order/view") ? OrderViewJson
                : path.EndsWith("order/items") ? OrderItemsJson
                : throw new InvalidOperationException($"Unexpected request {path}");
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body) });
        });
        return BrickOwlClientFactory.Build(new HttpClient(handler), apiKey: "test-key");
    }

    [Fact]
    public async Task GetOrdersAsync_UnmappedFields_EndUpInAdditionalData()
    {
        var orders = await BuildClient().GetOrdersAsync();

        var order = Assert.Single(orders);
        Assert.Equal(1001, order.Id);
        Assert.Equal(5, order.TotalQuantity);
        Assert.Equal(12.34m, order.BaseOrderTotal);
        Assert.Equal("Payment Received", order.AdditionalData["status"].GetString());
        Assert.Equal("value", order.AdditionalData["unmapped_list_field"].GetProperty("nested").GetString());
        Assert.DoesNotContain("order_id", order.AdditionalData.Keys);
    }

    [Fact]
    public async Task GetOrderAsync_UnmappedOrderViewFields_EndUpInAdditionalData()
    {
        var details = await BuildClient().GetOrderAsync(1001);

        Assert.Equal(1001, details.Id);
        Assert.Equal(77, details.StoreId);
        Assert.Equal("Jane", details.BuyerName);
        Assert.Equal("view-value", details.AdditionalData["unmapped_view_field"].GetString());
        Assert.True(details.AdditionalData["unmapped_flag"].GetBoolean());
        Assert.Equal(2, details.AdditionalData.Count);
    }

    [Fact]
    public async Task GetOrderAsync_UnmappedOrderItemFields_EndUpInAdditionalData()
    {
        var details = await BuildClient().GetOrderAsync(1001);

        var item = Assert.Single(details.OrderItems);
        Assert.Equal(555, item.OrderItemId);
        Assert.Equal(321, item.LotId);
        Assert.Equal(3, item.OrderedQuantity);
        Assert.Equal(0.25m, item.BasePrice);
        var reference = Assert.Single(item.ExternalLotIds);
        Assert.Equal("abc", reference.Id);
        Assert.Equal(42, item.AdditionalData["unmapped_item_field"].GetInt32());
        Assert.Single(item.AdditionalData);
    }

    [Fact]
    public void Deserialize_WithoutUnmappedFields_LeavesAdditionalDataEmpty()
    {
        var order = JsonSerializer.Deserialize<Order>("{\"order_id\":\"1\"}")!;

        Assert.NotNull(order.AdditionalData);
        Assert.Empty(order.AdditionalData);
        Assert.Empty(new OrderDetails().AdditionalData);
        Assert.Empty(new OrderItem().AdditionalData);
    }
}
