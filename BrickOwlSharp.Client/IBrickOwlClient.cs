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
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace BrickOwlSharp.Client
{
    /// <summary>
    /// Client abstraction for interacting with the BrickOwl API.
    /// </summary>
    /// <example>
    /// <code>
    /// BrickOwlClientConfiguration.Instance.ApiKey = "<your api key>";
    ///
    /// using IBrickOwlClient client = BrickOwlClientFactory.Build();
    /// List&lt;Order&gt; allOrders = await client.GetOrdersAsync(orderSortType: OrderSortType.Updated);
    /// </code>
    /// </example>
    public interface IBrickOwlClient : IDisposable
    {
        /// <summary>
        /// Retrieve a list of orders for the authenticated account.
        /// </summary>
        /// <param name="orderStatusFilter">Optional status filter.</param>
        /// <param name="minOrderTime">Optional minimum order time (UTC).</param>
        /// <param name="minUpdateTime">Optional minimum update time (UTC). Filters orders updated at or after this time.</param>
        /// <param name="limit">Optional limit for the number of orders returned.</param>
        /// <param name="orderType">Optional order list type (store vs customer).</param>
        /// <param name="orderSortType">Optional sort order.</param>
        /// <param name="cancellationToken">Token to cancel the request.</param>
        /// <returns>List of orders.</returns>
        public Task<List<Order>> GetOrdersAsync(
            OrderStatus? orderStatusFilter = null,
            DateTime? minOrderTime = null,
            DateTime? minUpdateTime = null,
            int? limit = null,
            OrderType? orderType = null,
            OrderSortType? orderSortType = null,
            string apiKey = default,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieve full order details, including items.
        /// </summary>
        /// <param name="orderId">Order ID.</param>
        /// <param name="cancellationToken">Token to cancel the request.</param>
        /// <returns>Order details and item list.</returns>
        public Task<OrderDetails> GetOrderAsync(int orderId, string apiKey = default, CancellationToken cancellationToken = default);

        /// <summary>
        /// Change the status of an order.
        /// </summary>
        /// <param name="orderId">Order ID.</param>
        /// <param name="status">New status.</param>
        /// <param name="cancellationToken">Token to cancel the request.</param>
        /// <returns>True if the update succeeded.</returns>
        public Task<bool> UpdateOrderStatusAsync(int orderId, OrderStatus status, string apiKey = default, CancellationToken cancellationToken = default);

        /// <summary>
        /// Attach tracking information to an order.
        /// </summary>
        /// <param name="orderId">Order ID.</param>
        /// <param name="trackingIdOrUrl">Tracking ID or URL.</param>
        /// <param name="cancellationToken">Token to cancel the request.</param>
        /// <returns>True if the update succeeded.</returns>
        public Task<bool> UpdateOrderTrackingAsync(int orderId, string trackingIdOrUrl, string apiKey = default, CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieve the wishlists available on the account.
        /// </summary>
        /// <param name="cancellationToken">Token to cancel the request.</param>
        /// <returns>List of wishlists.</returns>
        public Task<List<Wishlist>> GetWishlistsAsync(string apiKey = default, CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieve the full catalog list.
        /// </summary>
        /// <param name="cancellationToken">Token to cancel the request.</param>
        /// <returns>List of catalog items.</returns>
        public Task<List<CatalogItem>> GetCatalogAsync(string apiKey = default, CancellationToken cancellationToken = default);

        /// <summary>
        /// Batch up to 50 requests into a single API call to reduce overhead.
        /// </summary>
        /// <param name="requests">
        /// Batch request definitions as tuples of endpoint, request method, and parameter key/value pairs.
        /// </param>
        /// <param name="cancellationToken">Token to cancel the request.</param>
        /// <returns>Batch response details.</returns>
        public Task<BulkBatchResponse> BulkBatchAsync(
            IEnumerable<(string Endpoint, string RequestMethod, IEnumerable<Dictionary<string, string>> Parameters)> requests,
            string apiKey = default,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieve bulk catalog dumps for a specific bulk type.
        /// </summary>
        /// <param name="type">Bulk type identifier.</param>
        /// <param name="cancellationToken">Token to cancel the request.</param>
        /// <returns>Bulk catalog response details.</returns>
        public Task<CatalogBulkResponse> CatalogBulkAsync(string type, string apiKey = default, CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieve details about multiple catalog items at once.
        /// </summary>
        /// <param name="boids">A comma-separated list of BOIDs (maximum 100).</param>
        /// <param name="cancellationToken">Token to cancel the request.</param>
        /// <returns>Catalog bulk lookup response details.</returns>
        public Task<CatalogBulkLookupResponse> CatalogBulkLookupAsync(IEnumerable<string> boids, string apiKey = default, CancellationToken cancellationToken = default);

        /// <summary>
        /// Search, browse, and filter the catalog.
        /// </summary>
        /// <param name="query">Search term (use "All" to browse).</param>
        /// <param name="page">Optional page number.</param>
        /// <param name="missingData">Optional missing data filter.</param>
        /// <param name="cancellationToken">Token to cancel the request.</param>
        /// <returns>Catalog search response details.</returns>
        public Task<CatalogSearchResponse> CatalogSearchAsync(string query, int? page = null, string missingData = null, string apiKey = default, CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieve a list of lot conditions supported by the catalog.
        /// </summary>
        /// <param name="cancellationToken">Token to cancel the request.</param>
        /// <returns>Catalog condition list response details.</returns>
        public Task<CatalogConditionListResponse> GetCatalogConditionListAsync(string apiKey = default, CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieve a list of options for a given catalog field.
        /// </summary>
        /// <param name="type">Catalog field type (e.g. category_0, eye_color).</param>
        /// <param name="language">Optional language code.</param>
        /// <param name="cancellationToken">Token to cancel the request.</param>
        /// <returns>Catalog field option list response details.</returns>
        public Task<CatalogFieldOptionListResponse> GetCatalogFieldOptionListAsync(string type, string language = null, string apiKey = default, CancellationToken cancellationToken = default);

        /// <summary>
        /// Create a basic catalog cart and return pricing information.
        /// </summary>
        /// <param name="items">Catalog cart items as tuples of design ID, color ID, BOID, and quantity.</param>
        /// <param name="condition">Minimum condition code for items.</param>
        /// <param name="country">2-letter destination country code.</param>
        /// <param name="cancellationToken">Token to cancel the request.</param>
        /// <returns>Cart pricing details.</returns>
        public Task<CatalogCartBasicResponse> CreateCatalogCartBasicAsync(
            IEnumerable<(string DesignId, int? ColorId, string Boid, int Quantity)> items,
            string condition,
            string country,
            string apiKey = default,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieve pricing and availability for a catalog item.
        /// </summary>
        /// <param name="boid">BOID of the item.</param>
        /// <param name="country">2-letter destination country code.</param>
        /// <param name="quantity">Optional minimum quantity.</param>
        /// <param name="storeCountry">Optional store country code.</param>
        /// <param name="cancellationToken">Token to cancel the request.</param>
        /// <returns>Availability information keyed by store ID.</returns>
        public Task<Dictionary<string, CatalogItemAvailability>> CatalogAvailabilityAsync(string boid, string country, int? quantity = null, string storeCountry = null, string apiKey = default, CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieve catalog details for a single BOID.
        /// </summary>
        /// <param name="boid">BOID of the item.</param>
        /// <param name="cancellationToken">Token to cancel the request.</param>
        /// <returns>Catalog item details.</returns>
        public Task<CatalogItem> CatalogLookupAsync(string boid, string apiKey = default, CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieve possible BOIDs for a given external ID.
        /// </summary>
        /// <param name="boid">External ID value.</param>
        /// <param name="type">Item type filter.</param>
        /// <param name="idType">Optional ID type filter.</param>
        /// <param name="cancellationToken">Token to cancel the request.</param>
        /// <returns>List of matching BOIDs.</returns>
        public Task<List<string>> CatalogIdLookupAsync(string boid, ItemType type, IdType? idType = null, string apiKey = default, CancellationToken cancellationToken = default);

        /// <summary>
        /// Create a new lot in store inventory.
        /// </summary>
        /// <param name="newInventory">New inventory details.</param>
        /// <param name="cancellationToken">Token to cancel the request.</param>
        /// <returns>Result containing the new lot ID.</returns>
        public Task<NewInventoryResult> CreateInventoryAsync(NewInventory newInventory, string apiKey = default, CancellationToken cancellationToken = default);

        /// <summary>
        /// Update an existing inventory lot.
        /// </summary>
        /// <param name="updatedInventory">Inventory update payload.</param>
        /// <param name="cancellationToken">Token to cancel the request.</param>
        /// <returns>True if the update succeeded.</returns>
        public Task<bool> UpdateInventoryAsync(
            UpdateInventory updatedInventory,
            string apiKey = default,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieve inventory lots, optionally filtered by status or identifiers.
        /// </summary>
        /// <param name="filter">Optional filter string.</param>
        /// <param name="activeOnly">Optional active-only flag.</param>
        /// <param name="externalId">Optional external ID filter.</param>
        /// <param name="lotId">Optional lot ID filter.</param>
        /// <param name="cancellationToken">Token to cancel the request.</param>
        /// <returns>List of inventory lots.</returns>
        public Task<List<Inventory>> GetInventoryAsync(
            string filter = null, bool? activeOnly = null, string externalId = null, int? lotId = null,
            string apiKey = default,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Delete an inventory lot.
        /// </summary>
        /// <param name="deleteInventory">Deletion payload.</param>
        /// <param name="cancellationToken">Token to cancel the request.</param>
        /// <returns>True if the deletion succeeded.</returns>
        public Task<bool> DeleteInventoryAsync(
           DeleteInventory deleteInventory,
           string apiKey = default,
           CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieve the catalog color list.
        /// </summary>
        /// <param name="cancellationToken">Token to cancel the request.</param>
        /// <returns>List of colors.</returns>
        public Task<List<Color>> GetColorListAsync(string apiKey = default, CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieve the catalog color list.
        /// </summary>
        /// <param name="cancellationToken">Token to cancel the request.</param>
        /// <returns>List of colors.</returns>
        [Obsolete("Use GetColorListAsync instead.")]
        public Task<List<Color>> GetColorListAsyn(string apiKey = default, CancellationToken cancellationToken = default);

        /// <summary>
        /// Returns the item inventory for a given BOID. If you are passing the BOID of a set, the response
        /// will include all parts inside that set.
        /// </summary>
        /// <param name="boid">BOID of the item, e.g. the set</param>
        /// <param name="cancellationToken">Token to cancel the request.</param>
        /// <returns>Inventory items included in the item</returns>
        public Task<List<ItemInventoryItem>> GetItemInventoryAsync(string boid, string apiKey = default, CancellationToken cancellationToken = default);

        /// <summary>
        /// Update the seller note on an order.
        /// </summary>
        /// <param name="orderId">Order ID.</param>
        /// <param name="note">Seller note text.</param>
        /// <param name="cancellationToken">Token to cancel the request.</param>
        /// <returns>True if the update succeeded.</returns>
        public Task<bool> UpdateOrderNoteAsync(int orderId, string note, string apiKey = default, CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieve tax schemes that can be applied to orders.
        /// </summary>
        /// <param name="cancellationToken">Token to cancel the request.</param>
        /// <returns>Raw JSON response from the API.</returns>
        public Task<OrderTaxSchemesResponse> GetOrderTaxSchemesAsync(string apiKey = default, CancellationToken cancellationToken = default);

        /// <summary>
        /// Register or remove an IP address for order notifications.
        /// </summary>
        /// <param name="ipAddress">
        /// IP address to notify. Pass an empty string to remove the notification.
        /// </param>
        /// <param name="cancellationToken">Token to cancel the request.</param>
        /// <returns>True if the update succeeded.</returns>
        public Task<bool> SetOrderNotifyAsync(string ipAddress, string apiKey = default, CancellationToken cancellationToken = default);

        /// <summary>
        /// Register a webhook URL that BrickOwl calls when there is a notification for the store, e.g. a new order.
        /// </summary>
        /// <remarks>
        /// A registration expires after 7 days, so renew it regularly (e.g. once a day); registering the same URL
        /// again extends it. BrickOwl allows only a limited number of registration requests per day (100 at the
        /// time of writing), which is why an invalid <paramref name="webhookPath"/> is rejected before any request is sent.
        /// </remarks>
        /// <param name="webhookPath">
        /// Full absolute http or https URL of the webhook endpoint, including the host (e.g. https://example.com/brickowl/webhook).
        /// </param>
        /// <param name="apiKey">Optional per-call API key; overrides the client's default key.</param>
        /// <param name="cancellationToken">Token to cancel the request.</param>
        /// <returns>True if the registration succeeded.</returns>
        /// <exception cref="ArgumentException"><paramref name="webhookPath"/> is not an absolute http or https URL.</exception>
        public Task<bool> RegisterWebhookAsync(string webhookPath, string apiKey = default, CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieve details for the user associated with the API key.
        /// </summary>
        /// <param name="cancellationToken">Token to cancel the request.</param>
        /// <returns>Raw JSON response from the API.</returns>
        public Task<UserDetailsResponse> GetUserDetailsAsync(string apiKey = default, CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieve the addresses associated with the user account.
        /// </summary>
        /// <param name="cancellationToken">Token to cancel the request.</param>
        /// <returns>Raw JSON response from the API.</returns>
        public Task<UserAddressesResponse> GetUserAddressesAsync(string apiKey = default, CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieve details for the API key owner (deprecated endpoint).
        /// </summary>
        /// <param name="cancellationToken">Token to cancel the request.</param>
        /// <returns>Raw JSON response from the API.</returns>
        public Task<TokenDetailsResponse> GetTokenDetailsAsync(string apiKey = default, CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieve invoice transactions.
        /// </summary>
        /// <param name="invoiceId">Invoice identifier.</param>
        /// <param name="idType">Invoice ID type (e.g. public_invoice_id or stripe_charge_id).</param>
        /// <param name="cancellationToken">Token to cancel the request.</param>
        /// <returns>Raw JSON response from the API.</returns>
        public Task<InvoiceTransactionsResponse> GetInvoiceTransactionsAsync(string invoiceId, string idType, string apiKey = default, CancellationToken cancellationToken = default);

        /// <summary>
        /// Leave feedback for an order.
        /// </summary>
        /// <param name="orderId">Order ID.</param>
        /// <param name="rating">Feedback rating.</param>
        /// <param name="comment">Optional feedback comment.</param>
        /// <param name="cancellationToken">Token to cancel the request.</param>
        /// <returns>True if the feedback was accepted.</returns>
        /// <remarks>
        /// Every refusal, whether an error status code or a refusal in a successful response, is reported as
        /// <c>false</c>. Use <see cref="SubmitFeedbackAsync"/> to learn BrickOwl's reason.
        /// </remarks>
        public Task<bool> LeaveFeedbackAsync(int orderId, FeedbackRating rating, string comment = null, string apiKey = default, CancellationToken cancellationToken = default);

        /// <summary>
        /// Leave feedback for an order and report BrickOwl's reason if it is refused.
        /// </summary>
        /// <param name="orderId">Order ID.</param>
        /// <param name="rating">Feedback rating.</param>
        /// <param name="comment">Optional feedback comment; not sent when null or whitespace.</param>
        /// <param name="apiKey">API key for this call; falls back to the client's default key.</param>
        /// <param name="cancellationToken">Token to cancel the request.</param>
        /// <returns>
        /// BrickOwl's answer. The feedback was accepted when <see cref="BrickOwlResult.Status"/> is <c>success</c>;
        /// a refusal in a successful response carries the reason in <see cref="BrickOwlResult.Error"/>.
        /// </returns>
        /// <exception cref="BrickOwlApiException">BrickOwl answered with an error status code; the reason is in
        /// <see cref="BrickOwlApiException.ApiError"/>.</exception>
        public Task<BrickOwlResult> SubmitFeedbackAsync(int orderId, FeedbackRating rating, string comment = null, string apiKey = default, CancellationToken cancellationToken = default);
    }       
}
