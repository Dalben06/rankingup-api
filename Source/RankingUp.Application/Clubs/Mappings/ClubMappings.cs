using RankingUp.Application.Clubs.ViewModels;
using RankingUp.Domain.Clubs;

namespace RankingUp.Application.Clubs.Mappings
{
    /// <summary>Maps clubs to and from their view models (tech plan decision 6).</summary>
    public static class ClubMappings
    {
        public static ClubViewModel ToViewModel(this Club club) => new()
        {
            UUId = club.UUId,
            Name = club.Name,
            Description = club.Description,
            CompleteAddress = club.CompleteAddress,
            BusinessHourStart = club.BusinessHourStart,
            BusinessHourEnd = club.BusinessHourEnd,
        };

        public static IEnumerable<ClubViewModel> ToViewModels(this IEnumerable<Club> clubs)
            => clubs.Select(ToViewModel).ToList();

        public static ClubDetailViewModel ToDetailViewModel(this Club club) => new()
        {
            UUId = club.UUId,
            Name = club.Name,
            Description = club.Description,
            Address = club.Address,
            AddressNumber = club.AddressNumber,
            AddressComplement = club.AddressComplement,
            AddressDistrict = club.AddressDistrict,
            City = club.City,
            State = club.State,
            Country = club.Country,
            PostalCode = club.PostalCode,
            Phone = club.Phone,
            BusinessHourStart = club.BusinessHourStart,
            BusinessHourEnd = club.BusinessHourEnd,
            FacebookUrl = club.FacebookUrl,
            InstagramUrl = club.InstagramUrl,
            TwitterUrl = club.TwitterUrl,
            Email = club.Email,
        };

        /// <remarks>Used by create and update; an empty <c>UUId</c> gets a new one.</remarks>
        public static Club ToEntity(this ClubDetailViewModel model) => new(
            model.Name, model.Description, model.Address, model.City, model.State, model.Country, model.Phone,
            model.PostalCode, model.BusinessHourStart, model.BusinessHourEnd, model.FacebookUrl,
            model.InstagramUrl, model.TwitterUrl, null, true, model.Email, model.AddressNumber,
            model.AddressComplement, model.AddressDistrict, model.UserId)
        {
            UUId = model.UUId == Guid.Empty ? Guid.NewGuid() : model.UUId,
        };

        public static ClubSportViewModel ToViewModel(this ClubSport clubSport) => new()
        {
            UUId = clubSport.UUId,
            ClubUUId = clubSport.Club?.UUId ?? Guid.Empty,
            SportUUId = clubSport.Sport?.UUId ?? Guid.Empty,
        };
    }
}
