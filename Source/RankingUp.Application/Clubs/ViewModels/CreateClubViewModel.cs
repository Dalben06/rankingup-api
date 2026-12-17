namespace RankingUp.Application.Clubs.ViewModels
{
    public class CreateClubViewModel : ClubDetailViewModel
    {
        public IEnumerable<Guid> SportsUUId { get; set; } = [];

    }
}
