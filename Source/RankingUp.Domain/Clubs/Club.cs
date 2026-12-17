using Dapper.Contrib.Extensions;
using RankingUp.Domain.Common;
using RankingUp.Domain.Common.Extensions;
using RankingUp.Domain.Sports;

namespace RankingUp.Domain.Clubs
{
    [Table("Clubs")]
    public sealed class Club : AuditEntity
    {
        public string Name { get; private set; } = string.Empty;
        public string? Description { get; private set; }
        public string Address { get; private set; } = string.Empty;
        public string AddressNumber { get; private set; } = string.Empty;
        public string? AddressComplement { get; private set; }
        public string? AddressDistrict { get; private set; }
        public string? City { get; private set; }
        public string State { get; private set; } = string.Empty;
        public string Country { get; private set; } = string.Empty;
        public string PostalCode { get; private set; } = string.Empty;
        public string? Phone { get; private set; }
        public TimeOnly BusinessHourStart { get; private set; }
        public TimeOnly BusinessHourEnd { get; private set; }
        public string? FacebookUrl { get; private set; }
        public string? InstagramUrl { get; private set; }
        public string? TwitterUrl { get; private set; }
        public string? ImageUrl { get; private set; }
        public string? Email { get; private set; }
        public bool IsActive { get; private set; }
        [Computed]
        public string CompleteAddress { get { return $"{Address},{AddressNumber} - {AddressComplement}, {AddressDistrict} {State} - {City}, {PostalCode}. {Country}"; } }

        public Club() : base(0)
        {

        }
        public Club(string name, string? description, string address, string? city, string state,
            string country, string? phone, string postalCode,
            TimeOnly businessHourStart, TimeOnly businessHourEnd,
            string? facebookUrl, string? instagramUrl, string? twitterUrl, string? imageUrl
            , bool isActive, string? email, string addressNumber, string? addressComplement, string? addressDistrict, int UserId) : base(UserId)
        {

            Name = name;
            Description = description;
            Address = address;
            City = city;
            State = state;
            Country = country;
            Phone = phone.OnlyNumbers();
            PostalCode = postalCode;
            BusinessHourStart = businessHourStart;
            BusinessHourEnd = businessHourEnd;
            FacebookUrl = facebookUrl;
            InstagramUrl = instagramUrl;
            TwitterUrl = twitterUrl;
            ImageUrl = imageUrl;
            IsActive = isActive;
            Email = email;
            AddressNumber = addressNumber;
            AddressComplement = addressComplement;
            AddressDistrict = addressDistrict;

            Validate();
        }


        [Computed]
        public ICollection<Sport> Sports { get; set; } = new List<Sport>();

        public override void Disable(long IdUsuario)
        {
            this.IsDeleted = true;
            this.DeletePersonId = this.UpdatePersonId = (int)IdUsuario;
        }

        public override void Validate()
        {
            return;
        }

    }
}
