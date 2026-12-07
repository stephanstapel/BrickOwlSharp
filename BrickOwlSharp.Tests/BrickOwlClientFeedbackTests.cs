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
using System.Web;
using BrickOwlSharp.Client;
using Xunit;

namespace BrickOwlSharp.Tests;

public class BrickOwlClientFeedbackTests
{
    private const string ApiKey = "secret-api-key";

    private sealed class CapturingHandler : HttpMessageHandler
    {
        private readonly HttpStatusCode _statusCode;
        private readonly string _responseBody;

        public CapturingHandler(HttpStatusCode statusCode, string responseBody)
        {
            _statusCode = statusCode;
            _responseBody = responseBody;
        }

        public string? CapturedUrl { get; private set; }
        public string? CapturedBody { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            CapturedUrl = request.RequestUri?.ToString();
            if (request.Content != null)
                CapturedBody = await request.Content.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(_statusCode)
            {
                Content = new StringContent(_responseBody)
            };
        }
    }

    private static (IBrickOwlClient Client, CapturingHandler Handler) BuildClient(HttpStatusCode statusCode, string body)
    {
        var handler = new CapturingHandler(statusCode, body);
        return (BrickOwlClientFactory.Build(new HttpClient(handler)), handler);
    }

    [Fact]
    public async Task SubmitFeedbackAsync_Accepted_PostsFormAndReturnsSuccess()
    {
        var (client, handler) = BuildClient(HttpStatusCode.OK, "{\"status\":\"success\"}");
        using var _ = client;

        BrickOwlResult result = await client.SubmitFeedbackAsync(123, FeedbackRating.Positive, "Great buyer", apiKey: ApiKey);

        Assert.Equal("success", result.Status);
        Assert.Null(result.Error);
        Assert.EndsWith("/order/feedback", handler.CapturedUrl);
        var form = HttpUtility.ParseQueryString(handler.CapturedBody!);
        Assert.Equal("123", form["order_id"]);
        Assert.Equal("1", form["rating"]);
        Assert.Equal("Great buyer", form["comment"]);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task SubmitFeedbackAsync_NoComment_OmitsCommentField(string? comment)
    {
        var (client, handler) = BuildClient(HttpStatusCode.OK, "{\"status\":\"success\"}");
        using var _ = client;

        await client.SubmitFeedbackAsync(123, FeedbackRating.Negative, comment, apiKey: ApiKey);

        var form = HttpUtility.ParseQueryString(handler.CapturedBody!);
        Assert.Null(form["comment"]);
        Assert.Equal("-1", form["rating"]);
    }

    [Fact]
    public async Task SubmitFeedbackAsync_RefusedInSuccessResponse_ReturnsReasonWithoutThrowing()
    {
        var (client, _) = BuildClient(HttpStatusCode.OK, "{\"status\":\"error\",\"error\":\"Feedback already left\"}");
        using var __ = client;

        BrickOwlResult result = await client.SubmitFeedbackAsync(123, FeedbackRating.Positive, apiKey: ApiKey);

        Assert.Equal("error", result.Status);
        Assert.Equal("Feedback already left", result.Error);
    }

    [Fact]
    public async Task SubmitFeedbackAsync_ErrorStatus_ThrowsBrickOwlApiExceptionWithStatusAndReason()
    {
        var (client, _) = BuildClient(HttpStatusCode.BadRequest, "{\"error\":\"Order not found\"}");
        using var __ = client;

        var ex = await Assert.ThrowsAsync<BrickOwlApiException>(() => client.SubmitFeedbackAsync(123, FeedbackRating.Positive, apiKey: ApiKey));

        Assert.Equal(HttpStatusCode.BadRequest, ex.ResponseStatusCode);
        Assert.Equal("Order not found", ex.ApiError);
        Assert.StartsWith("Received status code BadRequest for url https://api.brickowl.com/v1/order/feedback with form data ", ex.Message);
        Assert.EndsWith(". Response: {\"error\":\"Order not found\"}", ex.Message);
        Assert.DoesNotContain(ApiKey, ex.Message);
    }

    [Fact]
    public async Task GetOrdersAsync_ErrorStatus_ThrowsBrickOwlApiExceptionWithUnchangedMessage()
    {
        var (client, _) = BuildClient(HttpStatusCode.Unauthorized, "{\"error\":\"Invalid key\"}");
        using var __ = client;

        HttpRequestException ex = await Assert.ThrowsAsync<BrickOwlApiException>(() => client.GetOrdersAsync(apiKey: ApiKey));

        Assert.Equal("Received status code Unauthorized for url https://api.brickowl.com/v1/order/list. Response: {\"error\":\"Invalid key\"}", ex.Message);
        Assert.Equal(HttpStatusCode.Unauthorized, ((BrickOwlApiException)ex).ResponseStatusCode);
    }

    [Theory]
    [InlineData("", null)]
    [InlineData("<html>oops</html>", null)]
    [InlineData("[\"error\"]", null)]
    [InlineData("{\"error\":{\"code\":1}}", null)]
    [InlineData("{\"message\":\"Rate limited\"}", "Rate limited")]
    [InlineData("{\"error\":\"Bad rating\",\"message\":\"ignored\"}", "Bad rating")]
    public async Task SubmitFeedbackAsync_ErrorStatus_ApiErrorParsedOnlyFromJsonText(string body, string? expectedApiError)
    {
        var (client, _) = BuildClient(HttpStatusCode.InternalServerError, body);
        using var __ = client;

        var ex = await Assert.ThrowsAsync<BrickOwlApiException>(() => client.SubmitFeedbackAsync(123, FeedbackRating.Neutral, apiKey: ApiKey));

        Assert.Equal(HttpStatusCode.InternalServerError, ex.ResponseStatusCode);
        Assert.Equal(expectedApiError, ex.ApiError);
    }

    [Theory]
    [InlineData(HttpStatusCode.OK, "{\"status\":\"success\"}", true)]
    [InlineData(HttpStatusCode.OK, "{\"status\":\"error\",\"error\":\"Feedback already left\"}", false)]
    [InlineData(HttpStatusCode.BadRequest, "{\"error\":\"Order not found\"}", false)]
    public async Task LeaveFeedbackAsync_BehaviourUnchanged_ReturnsBool(HttpStatusCode statusCode, string body, bool expected)
    {
        var (client, handler) = BuildClient(statusCode, body);
        using var _ = client;

        bool result = await client.LeaveFeedbackAsync(123, FeedbackRating.Positive, apiKey: ApiKey);

        Assert.Equal(expected, result);
        Assert.Contains("comment=", handler.CapturedBody);
    }
}
