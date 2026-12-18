namespace RankingUp.Application.Clubs.ViewModels
{
    public class CreateClubViewModel : ClubDetailViewModel
    {
        public IEnumerable<Guid> SportIds { get; set; } = [];

    }
}
