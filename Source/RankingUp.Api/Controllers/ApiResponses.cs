using System.ComponentModel.DataAnnotations;

namespace RankingUp.Api.Controllers
{
    /// <summary>The success envelope of a single resource; <c>data</c> is null when a read finds nothing.</summary>
    public sealed class DataResponse<T> where T : class
    {
        [Required]
        public bool Success => true;
        public required T? Data { get; init; }
    }

    /// <summary>The success envelope of a list; <c>data</c> is empty when there is nothing to list, never null.</summary>
    public sealed class ListResponse<T> where T : class
    {
        [Required]
        public bool Success => true;
        public required IEnumerable<T> Data { get; init; }
    }
}
