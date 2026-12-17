
using RankingUp.Application.Common.ViewModels;

namespace RankingUp.Application.Clubs.ViewModels
{
    public class ClubViewModel : BaseViewModel
    {
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string CompleteAddress { get; set; } = string.Empty;
        public TimeOnly BusinessHourEnd { get; set; }
        public TimeOnly BusinessHourStart { get; set; }
    }
}
