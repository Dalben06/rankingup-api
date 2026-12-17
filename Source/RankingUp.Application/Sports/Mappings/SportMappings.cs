using RankingUp.Application.Sports.ViewModels;
using RankingUp.Domain.Sports;

namespace RankingUp.Application.Sports.Mappings
{
    /// <summary>Maps sports to their view models (tech plan decision 6).</summary>
    public static class SportMappings
    {
        public static SportViewModel ToViewModel(this Sport sport) => new()
        {
            UUId = sport.UUId,
            Name = sport.Name,
            Description = sport.Description,
        };

        public static IEnumerable<SportViewModel> ToViewModels(this IEnumerable<Sport> sports)
            => sports.Select(ToViewModel).ToList();
    }
}
