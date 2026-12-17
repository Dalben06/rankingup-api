using RankingUp.Application.Common.ViewModels;
using RankingUp.Application.Matches.Mappings;
using RankingUp.Application.Sessions.ViewModels;
using RankingUp.Domain.Common;
using RankingUp.Domain.Sessions;

namespace RankingUp.Application.Sessions.Mappings
{
    /// <summary>Maps ranking sessions, participants, queue and standings to and from their view models (tech plan decision 6).</summary>
    public static class SessionMappings
    {
        /// <remarks>
        /// Teams and games not loaded by the query come out as empty lists; <c>Rankings</c> is left null for the
        /// caller to fill.
        /// </remarks>
        public static RankingDetailViewModel ToDetailViewModel(this RankingSession session) => new()
        {
            UUId = session.UUId,
            Name = session.Name,
            Description = session.Description,
            Address = session.Address,
            AddressNumber = session.AddressNumber,
            AddressComplement = session.AddressComplement,
            AddressDistrict = session.AddressDistrict,
            City = session.City,
            State = session.State,
            Country = session.Country,
            PostalCode = session.PostalCode,
            Phone = session.Phone,
            Email = session.Email,
            EventDate = session.EventDate,
            EventHourStart = session.EventHourStart.ToString(),
            EventHourEnd = session.EventHourEnd.ToString(),
            ClubUUId = session.Club?.UUId ?? Guid.Empty,
            ClubName = session.Club?.Name,
            OnlyClubMembers = session.OnlyClubMembers,
            Price = session.Price,
            MemberPrice = session.MemberPrice,
            MatchSameTime = session.MatchSameTime,
            Latitude = session.Latitude,
            Longitude = session.Longitude,
            AutoQueue = session.AutoQueue,
            HasNotificationToPlayer = session.HasNotificationToPlayer,
            IsStart = session.IsStart,
            IsFinish = session.IsFinish,
            Distance = session.Distance,
            Teams = session.Teams?.ToViewModels() ?? [],
            Games = session.Games?.ToViewModels() ?? [],
        };

        public static IEnumerable<RankingDetailViewModel> ToDetailViewModels(this IEnumerable<RankingSession> sessions)
            => sessions.Select(ToDetailViewModel).ToList();

        public static PaginationViewModel<RankingDetailViewModel> ToViewModel(this Pagination<RankingSession> page) => new()
        {
            Datasource = page.Datasource.ToDetailViewModels(),
            TotalItens = page.TotalItens,
            CurrentPage = page.CurrentPage,
            ItensPerPage = page.ItensPerPage,
        };

        /// <remarks>Used by create; an empty <c>UUId</c> gets a new one and the event date is taken as UTC.</remarks>
        public static RankingSession ToEntity(this RankingDetailViewModel model) => new(
            model.Name, model.Description, model.Address, model.AddressNumber, model.AddressComplement,
            model.AddressDistrict, model.City, model.State, model.Country, model.PostalCode, model.Phone, model.Email,
            DateTime.SpecifyKind(model.EventDate, DateTimeKind.Utc), model.EventHourStart, model.EventHourEnd, true, true,
            model.OnlyClubMembers, model.Price, model.MemberPrice, model.MatchSameTime, null, model.UserId, model.Latitude,
            model.Longitude, model.AutoQueue, model.HasNotificationToPlayer)
        {
            UUId = model.UUId == Guid.Empty ? Guid.NewGuid() : model.UUId,
        };

        /// <remarks>Used by update: the event hours are kept, as before.</remarks>
        public static void ApplyTo(this RankingDetailViewModel model, RankingSession session) => session.Update(
            model.Name, model.Description, model.Address, model.AddressNumber, model.AddressComplement,
            model.AddressDistrict, model.City, model.State, model.Country, model.PostalCode, model.Phone, model.Email,
            model.EventDate, model.OnlyClubMembers, model.Price, model.MemberPrice, model.MatchSameTime, model.Latitude,
            model.Longitude, model.AutoQueue, model.HasNotificationToPlayer);

        public static RankingPlayerViewModel ToViewModel(this SessionParticipant participant) => new()
        {
            UUId = participant.UUId,
            PlayerUUId = participant.Player?.UUId ?? Guid.Empty,
            TournamentUUId = participant.Tournament?.UUId ?? Guid.Empty,
            PlayerName = participant.Player?.Name,
            IsActive = participant.IsActive,
        };

        public static IEnumerable<RankingPlayerViewModel> ToViewModels(this IEnumerable<SessionParticipant> participants)
            => participants.Select(ToViewModel).ToList();

        public static RankingPlayerQueueViewModel ToViewModel(this SessionQueueEntry entry) => new()
        {
            Player = entry.Team?.Player?.Name ?? "",
            CreateDate = entry.CreateDate,
        };

        public static IEnumerable<RankingPlayerQueueViewModel> ToViewModels(this IEnumerable<SessionQueueEntry> entries)
            => entries.Select(ToViewModel).ToList();

        public static RankingTeamViewModel ToViewModel(this SessionStanding standing) => new()
        {
            Wins = standing.Wins,
            Loses = standing.Loses,
            Games = standing.Games,
            BalancePoints = standing.BalancePoints,
            PlayerName = standing.Team.Player?.Name ?? "",
        };

        public static IEnumerable<RankingTeamViewModel> ToViewModels(this IEnumerable<SessionStanding> standings)
            => standings.Select(ToViewModel).ToList();
    }
}
