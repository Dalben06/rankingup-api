using RankingUp.Domain.Sessions;
using RankingUp.Application.Common.ViewModels;
using RankingUp.Application.Matches.ViewModels;
using System.ComponentModel.DataAnnotations;

namespace RankingUp.Application.Sessions.ViewModels
{
    public class RankingDetailViewModel : BaseViewModel
    {
        [Required(ErrorMessage = SessionErrors.NameRequired)]
        [StringLength(100, ErrorMessage = SessionErrors.NameTooLong)]
        public string? Name { get; set; }
        [Required(ErrorMessage = SessionErrors.DescriptionRequired)]
        [StringLength(250, ErrorMessage = SessionErrors.DescriptionTooLong)]
        public string? Description { get; set; }
        [Required(ErrorMessage = SessionErrors.SameInformationClubRequired)]
        public bool SameInformationClub { get; set; }
        public string? Address { get; set; }
        public string? AddressNumber { get; set; }
        public string? AddressComplement { get; set; }
        public string? AddressDistrict { get; set; }
        public string? City { get; set; }
        public string? State { get; set; }
        public string? Country { get; set; }
        public string? PostalCode { get; set; }
        public string? Phone { get; set; }
        [StringLength(200, ErrorMessage = SessionErrors.EmailTooLong)]
        public string? Email { get; set; }
        [Required(ErrorMessage = SessionErrors.EventDateRequired)]
        public DateTime EventDate { get; set; }
        [Required(ErrorMessage = SessionErrors.EventHourStartRequired)]
        public string? EventHourStart { get; set; }
        [Required(ErrorMessage = SessionErrors.EventHourEndRequired)]
        public string? EventHourEnd { get; set; }
        [Required(ErrorMessage = SessionErrors.ClubRequired)]
        public Guid ClubUUId { get; set; }
        [Required(ErrorMessage = SessionErrors.OnlyClubMembersRequired)]
        public bool OnlyClubMembers { get; set; }
        [Required(ErrorMessage = SessionErrors.PriceRequired)]
        public decimal Price { get; set; }
        [Required(ErrorMessage = SessionErrors.MemberPriceRequired)]
        public decimal MemberPrice { get; set; }
        [Required(ErrorMessage = SessionErrors.MatchSameTimeRequired)]
        public int MatchSameTime { get; set; }
        public decimal Latitude { get; set; }
        public decimal Longitude { get; set; }
        public bool AutoQueue { get; set; }
        public bool HasNotificationToPlayer { get; set; }
        public bool IsStart { get; set; }
        public bool IsFinish { get; set; }
        public decimal? Distance { get; set; }

        public string? ClubName { get; set; }

        public IEnumerable<RankingPlayerViewModel>? Teams { get; set; }
        public IEnumerable<RankingGameDetailViewModel>? Games { get; set; }
        public IEnumerable<RankingTeamViewModel>? Rankings { get; set; }

    }
}
