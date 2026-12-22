using System.ComponentModel.DataAnnotations;

namespace RankingUp.Api.Errors
{
    /// <summary>The body of every error response: codes only, never text (tech plan decision 13).</summary>
    public sealed class ErrorEnvelope
    {
        [Required]
        public bool Success => false;
        public required IReadOnlyList<ApiError> Errors { get; init; }
    }

    /// <summary>One error: a code of <c>doc/error-codes.md</c> and the values its message needs.</summary>
    public sealed class ApiError
    {
        public required string Code { get; init; }
        public required IReadOnlyDictionary<string, object> Args { get; init; }
    }
}
