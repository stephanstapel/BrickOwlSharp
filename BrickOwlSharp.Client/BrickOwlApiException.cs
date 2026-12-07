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
using System.Net;
using System.Net.Http;
using System.Text.Json;

namespace BrickOwlSharp.Client
{
    /// <summary>
    /// Thrown when the BrickOwl API answers with a non-success status code.
    /// </summary>
    /// <remarks>
    /// Derives from <see cref="HttpRequestException"/>, so existing <c>catch (HttpRequestException)</c> blocks keep
    /// working. The library targets netstandard2.0 and cannot set <c>HttpRequestException.StatusCode</c> (.NET 5+),
    /// hence the separate <see cref="ResponseStatusCode"/>.
    /// </remarks>
    public class BrickOwlApiException : HttpRequestException
    {
        /// <summary>
        /// Status code of the BrickOwl response.
        /// </summary>
        public HttpStatusCode ResponseStatusCode { get; }

        /// <summary>
        /// BrickOwl's error text (the <c>error</c> or, failing that, the <c>message</c> field of a JSON response body),
        /// or <c>null</c> when the body carries none.
        /// </summary>
        public string ApiError { get; }


        public BrickOwlApiException(string message, HttpStatusCode responseStatusCode, string apiError)
            : base(message)
        {
            ResponseStatusCode = responseStatusCode;
            ApiError = apiError;
        } // !BrickOwlApiException()


        internal static string ParseApiError(string responseBody)
        {
            if (String.IsNullOrWhiteSpace(responseBody))
            {
                return null;
            }

            try
            {
                using (JsonDocument document = JsonDocument.Parse(responseBody))
                {
                    if (document.RootElement.ValueKind != JsonValueKind.Object)
                    {
                        return null;
                    }

                    foreach (string propertyName in new[] { "error", "message" })
                    {
                        if (document.RootElement.TryGetProperty(propertyName, out JsonElement value)
                            && value.ValueKind == JsonValueKind.String
                            && !String.IsNullOrWhiteSpace(value.GetString()))
                        {
                            return value.GetString();
                        }
                    }

                    return null;
                }
            }
            catch (JsonException)
            {
                return null;
            }
        } // !ParseApiError()
    }
}
