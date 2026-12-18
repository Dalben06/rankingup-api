namespace RankingUp.Domain.Clubs
{
    /// <summary>Error codes of clubs (tech plan decision 15; listed in <c>doc/error-codes.md</c>).</summary>
    public static class ClubErrors
    {
        public const string NotFound = "club.not_found";
        public const string Required = "club.required";
        public const string SportAlreadyAdded = "club.sport_already_added";
        public const string SportNotAdded = "club.sport_not_added";
        public const string SportRequired = "club.sport_required";
        public const string NameRequired = "club.name_required";
        public const string NameTooLong = "club.name_too_long";
        public const string DescriptionTooLong = "club.description_too_long";
        public const string AddressRequired = "club.address_required";
        public const string AddressTooLong = "club.address_too_long";
        public const string AddressNumberRequired = "club.address_number_required";
        public const string AddressNumberTooLong = "club.address_number_too_long";
        public const string AddressComplementTooLong = "club.address_complement_too_long";
        public const string AddressDistrictTooLong = "club.address_district_too_long";
        public const string CityTooLong = "club.city_too_long";
        public const string StateRequired = "club.state_required";
        public const string StateTooLong = "club.state_too_long";
        public const string CountryRequired = "club.country_required";
        public const string CountryTooLong = "club.country_too_long";
        public const string PostalCodeRequired = "club.postal_code_required";
        public const string PostalCodeTooLong = "club.postal_code_too_long";
        public const string PhoneTooLong = "club.phone_too_long";
        public const string BusinessHourStartRequired = "club.business_hour_start_required";
        public const string BusinessHourEndRequired = "club.business_hour_end_required";
        public const string FacebookUrlTooLong = "club.facebook_url_too_long";
        public const string InstagramUrlTooLong = "club.instagram_url_too_long";
        public const string TwitterUrlTooLong = "club.twitter_url_too_long";
        public const string EmailTooLong = "club.email_too_long";
    }
}
