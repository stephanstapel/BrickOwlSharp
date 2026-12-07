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
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using BrickOwlSharp.Client.Json;

namespace BrickOwlSharp.Client
{
    internal sealed class BrickOwlClient : IBrickOwlClient
    {
        private static readonly Uri _baseUri = new Uri("https://api.brickowl.com/v1/");
        private readonly HttpClient _httpClient;
        private readonly bool _disposeHttpClient;
        private readonly string _defaultApiKey;

        private bool _isDisposed;
        private readonly IBrickOwlRequestHandler _requestHandler;

        public BrickOwlClient(HttpClient httpClient,
            bool disposeHttpClient,
            string defaultApiKey = null,
            IBrickOwlRequestHandler requestHandler = null)
        {
            _httpClient = httpClient;
            _disposeHttpClient = disposeHttpClient;
            _defaultApiKey = defaultApiKey;
            _requestHandler = requestHandler;
        }


        public void Dispose()
        {
            if (_isDisposed)
            {
                return;
            }

            if (_disposeHttpClient)
            {
                _httpClient.Dispose();
            }

            _isDisposed = true;
        } // !Dispose()


        public async Task<List<Order>> GetOrdersAsync(
            OrderStatus? orderStatusFilter = null,
            DateTime? minOrderTime = null,
            DateTime? minUpdateTime = null,
            int? limit = null,
            OrderType? orderType = null,
            OrderSortType? orderSortType = null,
            string apiKey = default,
            CancellationToken cancellationToken = default)
        {
            var url = new Uri(_baseUri, $"order/list").ToString();

            if (orderStatusFilter.HasValue)
            {
                url = AppendOptionalParam(url, "status", (int)orderStatusFilter);
            }

            if (minOrderTime.HasValue)
            {
                url = AppendOptionalParam(url, "order_time", ((DateTimeOffset)minOrderTime.Value).ToUnixTimeSeconds());
            }

            if (minUpdateTime.HasValue)
            {
                url = AppendOptionalParam(url, "update_time", ((DateTimeOffset)minUpdateTime.Value).ToUnixTimeSeconds());
            }

            if (limit.HasValue)
            {
                url = AppendOptionalParam(url, "limit", limit);
            }

            if (orderType.HasValue)
            {
                if (orderType == OrderType.Placed)
                {
                    url = AppendOptionalParam(url, "list_type", "customer");
                }
                else if (orderType == OrderType.Received)
                {
                    url = AppendOptionalParam(url, "list_type", "store");
                }
            }

            if (orderSortType.HasValue)
            {
                url = AppendOptionalParam(url, "sort_by", orderSortType.Value.ToString().ToLowerInvariant());
            }

            List<Order> result = await ExecuteGet<List<Order>>(url, apiKey, cancellationToken);
            await _measureRequest(ResourceType.Order, cancellationToken);
            return result;
        } // !GetOrdersAsync()


        public async Task<OrderDetails> GetOrderAsync(int orderId, string apiKey = default, CancellationToken cancellationToken = default)
        {
            var detailsUrl = AppendOptionalParam(new Uri(_baseUri, "order/view").ToString(), "order_id", orderId);
            var itemUrl = AppendOptionalParam(new Uri(_baseUri, "order/items").ToString(), "order_id", orderId);

            async Task<OrderDetails> FetchDetails()
            {
                var result = await ExecuteGet<OrderDetails>(detailsUrl, apiKey, cancellationToken);
                await _measureRequest(ResourceType.Order, cancellationToken);
                return result;
            }

            async Task<List<OrderItem>> FetchItems()
            {
                var result = await ExecuteGet<List<OrderItem>>(itemUrl, apiKey, cancellationToken);
                await _measureRequest(ResourceType.Order, cancellationToken);
                return result;
            }

            var detailsTask = FetchDetails();
            var itemsTask = FetchItems();

            await Task.WhenAll(detailsTask, itemsTask);

            var details = detailsTask.Result;
            details.OrderItems = itemsTask.Result;
            return details;
        } // !GetOrderAsync()


        public async Task<bool> UpdateOrderStatusAsync(int orderId, OrderStatus status, string apiKey = default, CancellationToken cancellationToken = default)
        {
            Dictionary<string, string> formData = new Dictionary<string, string>()
            {
                { "order_id", orderId.ToString() },
                { "status_id", ((int)status).ToString() }
            };

            var url = new Uri(_baseUri, $"order/set_status").ToString();

            return await _ExecutePostReturningSuccess(url, formData, apiKey, ResourceType.Order, cancellationToken);
        } // !UpdateOrderStatusAsync()


        public async Task<bool> UpdateOrderTrackingAsync(int orderId, string trackingIdOrUrl, string apiKey = default, CancellationToken cancellationToken = default)
        {
            Dictionary<string, string> formData = new Dictionary<string, string>
            {
                { "order_id", orderId.ToString() },
                { "tracking_id", trackingIdOrUrl }
            };

            var url = new Uri(_baseUri, "order/tracking").ToString();

            return await _ExecutePostReturningSuccess(url, formData, apiKey, ResourceType.Order, cancellationToken);
        } // !UpdateOrderTrackingAsync()


        public async Task<List<Wishlist>> GetWishlistsAsync(
           string apiKey = default,
           CancellationToken cancellationToken = default)
        {
            var url = new Uri(_baseUri, $"wishlist/lists").ToString();
            List<Wishlist> result = await ExecuteGet<List<Wishlist>>(url, apiKey, cancellationToken);
            await _measureRequest(ResourceType.Wishlist, cancellationToken);
            return result;
        } // !GetWishlistsAsync()


        public async Task<List<CatalogItem>> GetCatalogAsync(
           string apiKey = default,
           CancellationToken cancellationToken = default)
        {
            var url = new Uri(_baseUri, $"catalog/list").ToString();
            List<CatalogItem> result = await ExecuteGet<List<CatalogItem>>(url, apiKey, cancellationToken);
            await _measureRequest(ResourceType.Catalog, cancellationToken);
            return result;
        } // !GetCatalogAsync()


        public async Task<BulkBatchResponse> BulkBatchAsync(
            IEnumerable<(string Endpoint, string RequestMethod, IEnumerable<Dictionary<string, string>> Parameters)> requests,
            string apiKey = default,
            CancellationToken cancellationToken = default)
        {
            var payload = new
            {
                requests = (requests ?? Enumerable.Empty<(string Endpoint, string RequestMethod, IEnumerable<Dictionary<string, string>> Parameters)>())
                    .Select(request => new
                    {
                        endpoint = request.Endpoint,
                        request_method = request.RequestMethod,
                        @params = request.Parameters?.ToList() ?? new List<Dictionary<string, string>>()
                    })
                    .ToList()
            };
            string requestsJson = JsonSerializer.Serialize(payload);
            Dictionary<string, string> formData = new Dictionary<string, string>()
            {
                { "requests", requestsJson }
            };

            var url = new Uri(_baseUri, "bulk/batch").ToString();
            BulkBatchResponse result = await ExecutePost<BulkBatchResponse>(url, formData, apiKey, cancellationToken);
            await _measureRequest(ResourceType.Unknown, cancellationToken);
            return result;
        } // !BulkBatchAsync()


        public async Task<CatalogBulkResponse> CatalogBulkAsync(string type, string apiKey = default, CancellationToken cancellationToken = default)
        {
            var url = new Uri(_baseUri, "catalog/bulk").ToString();
            url = AppendOptionalParam(url, "type", type);
            CatalogBulkResponse result = await ExecuteGet<CatalogBulkResponse>(url, apiKey, cancellationToken);
            await _measureRequest(ResourceType.Catalog, cancellationToken);
            return result;
        } // !CatalogBulkAsync()


        public async Task<CatalogBulkLookupResponse> CatalogBulkLookupAsync(IEnumerable<string> boids, string apiKey = default, CancellationToken cancellationToken = default)
        {
            var url = new Uri(_baseUri, "catalog/bulk_lookup").ToString();
            url = AppendOptionalParam(url, "boids", string.Join(",", boids ?? Enumerable.Empty<string>()));
            CatalogBulkLookupResponse result = await ExecuteGet<CatalogBulkLookupResponse>(url, apiKey, cancellationToken);
            await _measureRequest(ResourceType.Catalog, cancellationToken);
            return result;
        } // !CatalogBulkLookupAsync()


        public async Task<CatalogSearchResponse> CatalogSearchAsync(string query, int? page = null, string missingData = null, string apiKey = default, CancellationToken cancellationToken = default)
        {
            var url = new Uri(_baseUri, "catalog/search").ToString();
            url = AppendOptionalParam(url, "query", query);
            url = AppendOptionalParam(url, "page", page);
            url = AppendOptionalParam(url, "missing_data", missingData);
            CatalogSearchResponse result = await ExecuteGet<CatalogSearchResponse>(url, apiKey, cancellationToken);
            await _measureRequest(ResourceType.Catalog, cancellationToken);
            return result;
        } // !CatalogSearchAsync()


        public async Task<CatalogConditionListResponse> GetCatalogConditionListAsync(string apiKey = default, CancellationToken cancellationToken = default)
        {
            var url = new Uri(_baseUri, "catalog/condition_list").ToString();
            CatalogConditionListResponse result = await ExecuteGet<CatalogConditionListResponse>(url, apiKey, cancellationToken);
            await _measureRequest(ResourceType.Catalog, cancellationToken);
            return result;
        } // !GetCatalogConditionListAsync()


        public async Task<CatalogFieldOptionListResponse> GetCatalogFieldOptionListAsync(string type, string language = null, string apiKey = default, CancellationToken cancellationToken = default)
        {
            var url = new Uri(_baseUri, "catalog/field_option_list").ToString();
            url = AppendOptionalParam(url, "type", type);
            url = AppendOptionalParam(url, "language", language);
            CatalogFieldOptionListResponse result = await ExecuteGet<CatalogFieldOptionListResponse>(url, apiKey, cancellationToken);
            await _measureRequest(ResourceType.Catalog, cancellationToken);
            return result;
        } // !GetCatalogFieldOptionListAsync()

        public async Task<CatalogCartBasicResponse> CreateCatalogCartBasicAsync(
            IEnumerable<(string DesignId, int? ColorId, string Boid, int Quantity)> items,
            string condition,
            string country,
            string apiKey = default,
            CancellationToken cancellationToken = default)
        {
            var itemList = new List<Dictionary<string, string>>();
            foreach (var (designId, colorId, boid, quantity) in items ?? Enumerable.Empty<(string DesignId, int? ColorId, string Boid, int Quantity)>())
            {
                var itemDictionary = new Dictionary<string, string>
                {
                    { "qty", quantity.ToString() }
                };

                if (!string.IsNullOrWhiteSpace(designId))
                {
                    itemDictionary["design_id"] = designId;
                }

                if (colorId.HasValue)
                {
                    itemDictionary["color_id"] = colorId.Value.ToString();
                }

                if (!string.IsNullOrWhiteSpace(boid))
                {
                    itemDictionary["boid"] = boid;
                }

                itemList.Add(itemDictionary);
            }

            var payload = new
            {
                items = itemList
            };
            string itemsJson = JsonSerializer.Serialize(payload);
            Dictionary<string, string> formData = new Dictionary<string, string>()
            {
                { "items", itemsJson },
                { "condition", condition },
                { "country", country }
            };

            var url = new Uri(_baseUri, "catalog/cart_basic").ToString();
            CatalogCartBasicResponse result = await ExecutePost<CatalogCartBasicResponse>(url, formData, apiKey, cancellationToken);
            await _measureRequest(ResourceType.Catalog, cancellationToken);
            return result;
        } // !CreateCatalogCartBasicAsync()


        public async Task<Dictionary<string, CatalogItemAvailability>> CatalogAvailabilityAsync(string boid, string country, int? quantity = null, string storeCountry = null, string apiKey = default, CancellationToken cancellationToken = default)
        {
            var url = new Uri(_baseUri, $"catalog/availability").ToString();
            url = AppendOptionalParam(url, "boid", boid);
            url = AppendOptionalParam(url, "country", country);

            if (quantity.HasValue)
            {
                url = AppendOptionalParam(url, "quantity", quantity.ToString());
            }

            if (!String.IsNullOrWhiteSpace(storeCountry))
            {
                url = AppendOptionalParam(url, "store_country", storeCountry);
            }

            Dictionary<string, CatalogItemAvailability> result = await ExecuteGet<Dictionary<string, CatalogItemAvailability>>(url, apiKey, cancellationToken);
            await _measureRequest(ResourceType.Catalog, cancellationToken);
            return result;
        } // !CatalogAvailabilityAsync()


        public async Task<CatalogItem> CatalogLookupAsync(string boid, string apiKey = default, CancellationToken cancellationToken = default)
        {
            var url = new Uri(_baseUri, $"catalog/lookup").ToString();
            url = AppendOptionalParam(url, "boid", boid);
            CatalogItem result = await ExecuteGet<CatalogItem>(url, apiKey, cancellationToken);
            await _measureRequest(ResourceType.Catalog, cancellationToken);
            return result;
        } // !CatalogLookupAsync()


        public async Task<List<string>> CatalogIdLookupAsync(string boid, ItemType type, IdType? idType = null, string apiKey = default, CancellationToken cancellationToken = default)
        {
            var url = new Uri(_baseUri, $"catalog/id_lookup").ToString();
            url = AppendOptionalParam(url, "id", boid);
            url = AppendOptionalParam(url, "type", type.ToString());

            if (idType.HasValue)
            {
                url = AppendOptionalParam(url, "id_type", idType.Value.EnumToString());
            }

            CatalogItemIds result = await ExecuteGet<CatalogItemIds>(url, apiKey, cancellationToken);
            await _measureRequest(ResourceType.Catalog, cancellationToken);
            return result.BOIDs;
        } // !CatalogIdLookupAsync()


        public async Task<NewInventoryResult> CreateInventoryAsync(
            NewInventory newInventory,
            string apiKey = default,
            CancellationToken cancellationToken = default)
        {
            Dictionary<string, string> formData = _ObjectToFormData(newInventory);

            if (!newInventory.ColorId.HasValue)
            {
                formData.Remove("color_id");
            }

            var url = new Uri(_baseUri, $"inventory/create").ToString();
            NewInventoryResult result = await ExecutePost<NewInventoryResult>(url, formData, apiKey, cancellationToken);
            await _measureRequest(ResourceType.Inventory, cancellationToken);
            return result;
        } // !CreateInventoryAsync()    


        public async Task<bool> UpdateInventoryAsync(
            UpdateInventory updatedInventory,
            string apiKey = default,
            CancellationToken cancellationToken = default)
        {
            Dictionary<string, string> formData = _ObjectToFormData(updatedInventory);

            var url = new Uri(_baseUri, $"inventory/update").ToString();
            BrickOwlResult result = await ExecutePost<BrickOwlResult>(url, formData, apiKey, cancellationToken);
            await _measureRequest(ResourceType.Inventory, cancellationToken);
            return result.Status?.Equals("success", StringComparison.OrdinalIgnoreCase) == true;
        } // !UpdateInventoryAsync()


        public async Task<List<Inventory>> GetInventoryAsync(
            string filter = null, bool? activeOnly = null, string externalId = null, int? lotId = null,
            string apiKey = default,
            CancellationToken cancellationToken = default)
        {
            var url = new Uri(_baseUri, $"inventory/list").ToString();

            url = AppendOptionalParam(url, "filter", filter);

            if (activeOnly.HasValue)
            {
                url = AppendOptionalParam(url, "active_only", activeOnly.Value == true ? 1 : 0);
            }

            url = AppendOptionalParam(url, "external_id_1", externalId);
            url = AppendOptionalParam(url, "lot_id", lotId);

            List<Inventory> result = await ExecuteGet<List<Inventory>>(url, apiKey, cancellationToken);
            await _measureRequest(ResourceType.Inventory, cancellationToken);
            return result;
        } // !GetInventoryAsync()


        public async Task<bool> DeleteInventoryAsync(
           DeleteInventory deleteInventory,
           string apiKey = default,
           CancellationToken cancellationToken = default)
        {
            Dictionary<string, string> formData = _ObjectToFormData(deleteInventory);

            var url = new Uri(_baseUri, $"inventory/delete").ToString();
            BrickOwlResult result = await ExecutePost<BrickOwlResult>(url, formData, apiKey, cancellationToken);
            await _measureRequest(ResourceType.Inventory, cancellationToken);
            return string.Equals(result?.Status, "success", StringComparison.OrdinalIgnoreCase);
        } // !DeleteInventoryAsync()


        public Task<List<Color>> GetColorListAsyn(string apiKey = default, CancellationToken cancellationToken = default)
        {
            return GetColorListAsync(apiKey, cancellationToken);
        } // !GetColorListAsyn()


        public async Task<List<Color>> GetColorListAsync(string apiKey = default, CancellationToken cancellationToken = default)
        {
            var url = new Uri(_baseUri, $"catalog/color_list").ToString();

            Dictionary<string, Color> result = await ExecuteGet<Dictionary<string, Color>>(url, apiKey, cancellationToken);
            await _measureRequest(ResourceType.Catalog, cancellationToken);
            return result.Values.ToList();
        } // !GetColorListAsync()


        public async Task<List<ItemInventoryItem>> GetItemInventoryAsync(string boid, string apiKey = default, CancellationToken cancellationToken = default)
        {
            var url = new Uri(_baseUri, $"catalog/inventory").ToString();
            url = AppendOptionalParam(url, "boid", boid);

            ItemInventoryItemCollection result = await ExecuteGet<ItemInventoryItemCollection>(url, apiKey, cancellationToken);
            await _measureRequest(ResourceType.Catalog, cancellationToken);
            return result?.Items;
        } // !GetItemInventoryAsync()

        public async Task<bool> UpdateOrderNoteAsync(int orderId, string note, string apiKey = default, CancellationToken cancellationToken = default)
        {
            Dictionary<string, string> formData = new Dictionary<string, string>()
            {
                { "order_id", orderId.ToString() },
                { "note", note }
            };

            var url = new Uri(_baseUri, "order/note").ToString();

            return await _ExecutePostReturningSuccess(url, formData, apiKey, ResourceType.Order, cancellationToken);
        } // !UpdateOrderNoteAsync()


        public async Task<OrderTaxSchemesResponse> GetOrderTaxSchemesAsync(string apiKey = default, CancellationToken cancellationToken = default)
        {
            var url = new Uri(_baseUri, "order/tax_schemes").ToString();
            OrderTaxSchemesResponse result = await ExecuteGet<OrderTaxSchemesResponse>(url, apiKey, cancellationToken);
            await _measureRequest(ResourceType.Order, cancellationToken);
            return result;
        } // !GetOrderTaxSchemesAsync()

        public async Task<bool> SetOrderNotifyAsync(string ipAddress, string apiKey = default, CancellationToken cancellationToken = default)
        {
            Dictionary<string, string> formData = new Dictionary<string, string>()
            {
                { "ip", ipAddress }
            };

            var url = new Uri(_baseUri, "order/notify").ToString();

            return await _ExecutePostReturningSuccess(url, formData, apiKey, ResourceType.Order, cancellationToken);
        }  // !SetOrderNotifyAsync()


        public async Task<bool> RegisterWebhookAsync(string webhookPath, string apiKey = default, CancellationToken cancellationToken = default)
        {
            // BrickOwl cannot resolve a relative path against any host, and every rejected registration still
            // counts against the daily request limit, so anything but an absolute http(s) URL is refused here.
            if (!Uri.TryCreate(webhookPath, UriKind.Absolute, out Uri webhookUri)
                || (webhookUri.Scheme != Uri.UriSchemeHttp && webhookUri.Scheme != Uri.UriSchemeHttps))
            {
                throw new ArgumentException("The webhook path must be an absolute http or https URL, e.g. https://example.com/brickowl/webhook.", nameof(webhookPath));
            }

            Dictionary<string, string> formData = new Dictionary<string, string>()
            {
                { "webhook_path", webhookPath }
            };

            var url = new Uri(_baseUri, "webhook/register").ToString();

            return await _ExecutePostReturningSuccess(url, formData, apiKey, ResourceType.Order, cancellationToken);
        } // !RegisterWebhookAsync()


        public async Task<UserDetailsResponse> GetUserDetailsAsync(string apiKey = default, CancellationToken cancellationToken = default)
        {
            var url = new Uri(_baseUri, "user/details").ToString();
            UserDetailsResponse result = await ExecuteGet<UserDetailsResponse>(url, apiKey, cancellationToken);
            await _measureRequest(ResourceType.Unknown, cancellationToken);
            return result;
        } // !GetUserDetailsAsync()


        public async Task<UserAddressesResponse> GetUserAddressesAsync(string apiKey = default, CancellationToken cancellationToken = default)
        {
            var url = new Uri(_baseUri, "user/addresses").ToString();
            UserAddressesResponse result = await ExecuteGet<UserAddressesResponse>(url, apiKey, cancellationToken);
            await _measureRequest(ResourceType.Unknown, cancellationToken);
            return result;
        } // !GetUserAddressesAsync()


        public async Task<TokenDetailsResponse> GetTokenDetailsAsync(string apiKey = default, CancellationToken cancellationToken = default)
        {
            var url = new Uri(_baseUri, "token/details").ToString();
            TokenDetailsResponse result = await ExecuteGet<TokenDetailsResponse>(url, apiKey, cancellationToken);
            await _measureRequest(ResourceType.Unknown, cancellationToken);
            return result;
        } // !GetTokenDetailsAsync()


        public async Task<InvoiceTransactionsResponse> GetInvoiceTransactionsAsync(string invoiceId, string idType, string apiKey = default, CancellationToken cancellationToken = default)
        {
            var url = new Uri(_baseUri, "invoice/transactions").ToString();
            url = AppendOptionalParam(url, "invoice_id", invoiceId);
            url = AppendOptionalParam(url, "id_type", idType);
            InvoiceTransactionsResponse result = await ExecuteGet<InvoiceTransactionsResponse>(url, apiKey, cancellationToken);
            await _measureRequest(ResourceType.Unknown, cancellationToken);
            return result;
        } // !GetInvoiceTransactionsAsync()


        public async Task<bool> LeaveFeedbackAsync(int orderId, FeedbackRating rating, string comment = null, string apiKey = default, CancellationToken cancellationToken = default)
        {
            Dictionary<string, string> formData = new Dictionary<string, string>()
            {
                { "order_id", orderId.ToString() },
                { "rating", ((int)rating).ToString() },
                { "comment", comment }
            };

            var url = new Uri(_baseUri, $"order/feedback").ToString();

            return await _ExecutePostReturningSuccess(url, formData, apiKey, ResourceType.Order, cancellationToken);
        } // !LeaveFeedbackAsync()


        public async Task<BrickOwlResult> SubmitFeedbackAsync(int orderId, FeedbackRating rating, string comment = null, string apiKey = default, CancellationToken cancellationToken = default)
        {
            Dictionary<string, string> formData = new Dictionary<string, string>()
            {
                { "order_id", orderId.ToString() },
                { "rating", ((int)rating).ToString() }
            };

            if (!String.IsNullOrWhiteSpace(comment))
            {
                formData.Add("comment", comment);
            }

            var url = new Uri(_baseUri, "order/feedback").ToString();

            BrickOwlResult result = await ExecutePost<BrickOwlResult>(url, formData, apiKey, cancellationToken);
            await _measureRequest(ResourceType.Order, cancellationToken);
            return result;
        } // !SubmitFeedbackAsync()


        private string ResolveApiKey(string perCallKey)
        {
            // Trimmed because a key read from a file or a secret store often ends with a newline, which HttpClient
            // refuses in a header value (in the old query parameter it was harmlessly encoded).
            var key = (perCallKey ?? _defaultApiKey ?? BrickOwlClientConfiguration.Instance.ApiKey)?.Trim();
            if (string.IsNullOrEmpty(key))
                throw new InvalidOperationException(
                    "No API key configured. Set BrickOwlClientConfiguration.Instance.ApiKey, " +
                    "pass apiKey to BrickOwlClientFactory.Build(), or pass apiKey directly to the method.");
            return key;
        } // !ResolveApiKey()


        private static string AppendOptionalParam(string url, string key, object value)
        {
            if (value is null)
            {
                return url;
            }

            var uriBuilder = new UriBuilder(url);
            var query = HttpUtility.ParseQueryString(uriBuilder.Query);
            query[key] = Convert.ToString(value, CultureInfo.InvariantCulture);
            uriBuilder.Query = query.ToString();
            return uriBuilder.ToString();
        } // !AppendOptionalParam()


        private void AddHeaders(HttpRequestMessage message, string apiKey)
        {
            message.Headers.TryAddWithoutValidation("User-Agent", BrickOwlClientConfiguration.Instance.UserAgent);
            // The key travels in a header rather than as the "key" query/form parameter, so it never ends up in
            // request URLs logged by HttpClient, proxies or servers, nor in the messages of exceptions thrown here.
            message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", ResolveApiKey(apiKey));
        } // !AddHeaders()


        private async Task<TResponse> ExecuteGet<TResponse>(string url, string apiKey = null, CancellationToken cancellationToken = default)
        {
            using var message = new HttpRequestMessage(HttpMethod.Get, url);
            AddHeaders(message, apiKey);

            return await _SendAndDeserialize<TResponse>(message, $"url {url}", cancellationToken);
        } // !ExecuteGet()


        private async Task<TResponse> ExecutePost<TResponse>(string url, Dictionary<string, string> formData, string apiKey = null, CancellationToken cancellationToken = default)
        {
            using var message = new HttpRequestMessage(HttpMethod.Post, url);
            message.Content = new FormUrlEncodedContent(formData);
            AddHeaders(message, apiKey);

            return await _SendAndDeserialize<TResponse>(message, $"url {url} with form data {JsonSerializer.Serialize(formData)}", cancellationToken);
        } // !ExecutePost()


        private async Task<TResponse> _SendAndDeserialize<TResponse>(HttpRequestMessage message, string requestDescription, CancellationToken cancellationToken)
        {
            // Exceptions from SendAsync (including ones thrown by a DelegatingHandler in the pipeline) are passed on
            // unchanged: on .NET 5+ they can carry HttpRequestException.StatusCode, which a wrapping exception built
            // against netstandard2.0 cannot set, and callers use it to tell e.g. a revoked key (401/403) from an outage.
            HttpResponseMessage response = await _httpClient.SendAsync(message, cancellationToken);

            using (response)
            {
                var contentAsString = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    string responseText = String.IsNullOrEmpty(contentAsString) ? "No response." : $"Response: {TruncateResponseText(contentAsString)}";
                    // The message text is unchanged from the plain HttpRequestException thrown before, as callers parse it.
                    throw new BrickOwlApiException(
                        $"Received status code {response.StatusCode} for {requestDescription}. {responseText}",
                        response.StatusCode,
                        BrickOwlApiException.ParseApiError(contentAsString));
                }

                TResponse responseData;
                try
                {
                    responseData = JsonSerializer.Deserialize<TResponse>(contentAsString);
                }
                catch (JsonException ex)
                {
                    // The body is left out on purpose: successful responses (e.g. orders) contain buyer names and addresses.
                    throw new HttpRequestException($"Invalid response for {requestDescription} ({contentAsString.Length} characters).", ex);
                }

                if (responseData == null)
                {
                    throw new HttpRequestException($"Empty response for {requestDescription}.");
                }

                return responseData;
            }
        } // !_SendAndDeserialize()


        private static string TruncateResponseText(string text)
        {
            const int maxLength = 500;
            return text.Length <= maxLength ? text : text.Substring(0, maxLength) + "... (truncated)";
        } // !TruncateResponseText()


        private async Task<bool> _ExecutePostReturningSuccess(string url, Dictionary<string, string> formData, string apiKey, ResourceType resourceType, CancellationToken cancellationToken)
        {
            BrickOwlResult result;
            try
            {
                result = await ExecutePost<BrickOwlResult>(url, formData, apiKey, cancellationToken);
            }
            catch (HttpRequestException)
            {
                // http and api errors are reported as false, cancellation is passed on to the caller
                return false;
            }

            await _measureRequest(resourceType, cancellationToken);
            return string.Equals(result.Status, "success", StringComparison.OrdinalIgnoreCase);
        } // !_ExecutePostReturningSuccess()


        private static Dictionary<string, string> _ObjectToFormData(object o)
        {
            Dictionary<string, string> result = new Dictionary<string, string>();

            PropertyInfo[] props = o.GetType().GetProperties();
            foreach (PropertyInfo prop in props)
            {
                object[] attrs = prop.GetCustomAttributes(true);

                string name = null;
                object rawValue = null;
                string converterName = null;
                string value = null;

                foreach (object attr in attrs)
                {
                    if (attr.GetType() == typeof(JsonPropertyNameAttribute))
                    {
                        name = ((JsonPropertyNameAttribute)attr).Name;
                        rawValue = o.GetType().GetProperty(prop.Name).GetValue(o);
                    }
                    else if (attr.GetType() == typeof(JsonConverterAttribute))
                    {
                        converterName = ((JsonConverterAttribute)attr).ConverterType.Name;
                    }
                }

                if ((converterName == "ConditionStringConverter") && (rawValue != null))
                {
                    ConditionStringConverter csv = new ConditionStringConverter();
                    value = csv.Write((Condition)rawValue);
                }
                else if ((converterName == "BoolStringConverter") && (rawValue != null))
                {
                    value = ((bool?)rawValue).Value ? "1" : "0";
                }
                else if (String.IsNullOrEmpty(converterName) && (rawValue != null))
                {
                    value = Convert.ToString(rawValue, CultureInfo.InvariantCulture);
                }

                if (value != null)
                {
                    result.Add(name, value);
                }
            }

            return result;
        } // !_ObjectToFormData()


        private Task _measureRequest(ResourceType resourceType, CancellationToken cancellationToken = default)
        {
            if (this._requestHandler == null)
            {
                return Task.CompletedTask;
            }

            return this._requestHandler.OnRequestAsync(resourceType, cancellationToken);
        } // !_measureRequest()
    }
}
