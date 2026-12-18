using RankingUp.Domain.Clubs;
using RankingUp.Application.Common.ViewModels;
using System.ComponentModel.DataAnnotations;

namespace RankingUp.Application.Clubs.ViewModels
{
    public class ClubDetailViewModel : BaseViewModel
    {
        [Required(ErrorMessage = ClubErrors.NameRequired)]
        [StringLength(100, ErrorMessage = ClubErrors.NameTooLong)]
        public string Name { get; set; } = string.Empty;
        [StringLength(200, ErrorMessage = ClubErrors.DescriptionTooLong)]
        public string? Description { get; set; }

        [Required(ErrorMessage = ClubErrors.AddressNumberRequired)]
        [StringLength(10, ErrorMessage = ClubErrors.AddressNumberTooLong)]
        public string AddressNumber { get; set; } = string.Empty;
        [StringLength(100, ErrorMessage = ClubErrors.AddressComplementTooLong)]
        public string? AddressComplement { get; set; }
        [StringLength(100, ErrorMessage = ClubErrors.AddressDistrictTooLong)]
        public string? AddressDistrict { get; set; }
        [Required(ErrorMessage = ClubErrors.AddressRequired)]
        [StringLength(100, ErrorMessage = ClubErrors.AddressTooLong)]
        public string Address { get; set; } = string.Empty;
        [StringLength(50, ErrorMessage = ClubErrors.CityTooLong)]
        public string? City { get; set; }
        [Required(ErrorMessage = ClubErrors.StateRequired)]
        [StringLength(50, ErrorMessage = ClubErrors.StateTooLong)]
        public string State { get; set; } = string.Empty;
        [Required(ErrorMessage = ClubErrors.CountryRequired)]
        [StringLength(50, ErrorMessage = ClubErrors.CountryTooLong)]
        public string Country { get; set; } = string.Empty;
        [Required(ErrorMessage = ClubErrors.PostalCodeRequired)]
        [StringLength(30, ErrorMessage = ClubErrors.PostalCodeTooLong)]
        public string PostalCode { get; set; } = string.Empty;

        [StringLength(50, ErrorMessage = ClubErrors.PhoneTooLong)]
        public string? Phone { get; set; }
        [Required(ErrorMessage = ClubErrors.BusinessHourStartRequired)]
        public TimeOnly BusinessHourStart { get; set; }
        [Required(ErrorMessage = ClubErrors.BusinessHourEndRequired)]
        public TimeOnly BusinessHourEnd { get; set; }
        [StringLength(100, ErrorMessage = ClubErrors.FacebookUrlTooLong)]
        public string? FacebookUrl { get; set; }
        [StringLength(100, ErrorMessage = ClubErrors.InstagramUrlTooLong)]
        public string? InstagramUrl { get; set; }
        [StringLength(100, ErrorMessage = ClubErrors.TwitterUrlTooLong)]
        public string? TwitterUrl { get; set; }

        [StringLength(200, ErrorMessage = ClubErrors.EmailTooLong)]
        public string? Email { get; set; }


        //public IEnumerable<> MyProperty { get; set; }

    }
}
