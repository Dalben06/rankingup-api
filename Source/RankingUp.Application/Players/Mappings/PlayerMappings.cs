using RankingUp.Application.Clubs.Mappings;
using RankingUp.Application.Players.ViewModels;
using RankingUp.Application.Sports.Mappings;
using RankingUp.Domain.Players;

namespace RankingUp.Application.Players.Mappings
{
    /// <summary>Maps players to and from their view models (tech plan decision 6).</summary>
    public static class PlayerMappings
    {
        /// <remarks>Clubs and sports not loaded by the query come out as empty lists.</remarks>
        public static PlayerViewModel ToViewModel(this Player player) => new()
        {
            Id = player.UUId,
            UserId = player.UserId,
            Name = player.Name,
            Description = player.Description,
            Phone = player.Phone,
            Clubs = player.Clubs?.ToViewModels() ?? [],
            Sports = player.Sports?.ToViewModels() ?? [],
        };

        public static IEnumerable<PlayerViewModel> ToViewModels(this IEnumerable<Player> players)
            => players.Select(ToViewModel).ToList();

        /// <remarks>An empty <c>Id</c> gets a new one.</remarks>
        public static Player ToEntity(this PlayerCreateViewModel model)
            => new(model.UserId, model.Name, model.Description, model.Phone)
            {
                UUId = model.Id == Guid.Empty ? Guid.NewGuid() : model.Id,
            };

        /// <remarks>The player, sport and club are not loaded by the query, so their ids come out empty.</remarks>
        public static PlayerSportViewModel ToViewModel(this PlayerSport playerSport) => new()
        {
            Id = playerSport.UUId,
            PlayerId = playerSport.Player?.UUId ?? Guid.Empty,
            SportId = playerSport.Sport?.UUId ?? Guid.Empty,
        };

        public static PlayerClubViewModel ToViewModel(this PlayerClub playerClub) => new()
        {
            Id = playerClub.UUId,
            PlayerId = playerClub.Player?.UUId ?? Guid.Empty,
            ClubId = playerClub.Club?.UUId ?? Guid.Empty,
        };
    }
}
