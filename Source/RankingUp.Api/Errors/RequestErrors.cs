namespace RankingUp.Api.Errors
{
    /// <summary>Error codes of a request the API could not read (tech plan decision 15; listed in <c>doc/error-codes.md</c>).</summary>
    public static class RequestErrors
    {
        /// <summary>A field or the body could not be read (wrong type, malformed JSON); <c>args.field</c> names it.</summary>
        public const string FieldInvalid = "request.field_invalid";

        /// <summary>404: no endpoint has this route.</summary>
        public const string RouteNotFound = "request.route_not_found";

        /// <summary>405: the route exists, but not for this HTTP method.</summary>
        public const string MethodNotAllowed = "request.method_not_allowed";

        /// <summary>413: the body is larger than the server accepts.</summary>
        public const string BodyTooLarge = "request.body_too_large";

        /// <summary>415: the body is not JSON (wrong or missing <c>Content-Type</c>).</summary>
        public const string UnsupportedMediaType = "request.unsupported_media_type";

        /// <summary>429: too many requests from this client IP (sign-up and sign-in limits, plan step 4.1a).</summary>
        public const string TooManyRequests = "request.too_many_requests";

        /// <summary>Any other refusal the framework answers by itself (a 4xx without a code of its own).</summary>
        public const string Invalid = "request.invalid";
    }
}
