using Dapper.Contrib.Extensions;
using RankingUp.Domain.Clubs;
using RankingUp.Domain.Common;
using RankingUp.Domain.Common.DataAnnotations;
using RankingUp.Domain.Matches;
using RankingUp.Domain.Sessions.Events;

namespace RankingUp.Domain.Sessions
{
    [Table("Tournaments")]
    public sealed class RankingSession : AggregateRoot
    {
        public RankingSession() : base(0)
        {

        }

        public RankingSession(string? name, string? description, string? address, string? addressNumber
            , string? addressComplement, string? addressDistrict, string? city, string? state, string? country
            , string? postalCode, string? phone, string? email, DateTime eventDate, string? eventHourStart, string? eventHourEnd
            , bool isActive, bool isRanking, bool onlyClubMembers, decimal price, decimal memberPrice
            , int matchSameTime, string? category, int ownerId, decimal latitude
            , decimal longitude, bool autoQueue, bool hasNotificationToPlayer) : base(ownerId)
        {

            TimeOnly.TryParse(eventHourStart, out var startHour);
            TimeOnly.TryParse(eventHourEnd, out var endHour);

            Name = name;
            Description = description;
            Address = address;
            AddressNumber = addressNumber;
            AddressComplement = addressComplement;
            AddressDistrict = addressDistrict;
            City = city;
            State = state;
            Country = country;
            PostalCode = postalCode;
            Phone = phone;
            Email = email;
            EventDate = eventDate.Kind == DateTimeKind.Local
                ? eventDate.ToUniversalTime()
                : DateTime.SpecifyKind(eventDate, DateTimeKind.Utc);
            EventHourStart = startHour;
            EventHourEnd = endHour;
            IsActive = isActive;
            IsRanking = isRanking;
            OnlyClubMembers = onlyClubMembers;
            Price = price;
            MemberPrice = memberPrice;
            MatchSameTime = matchSameTime;
            Category = category;
            OwnerId = ownerId;
            Latitude = latitude;
            Longitude = longitude;
            AutoQueue = autoQueue;
            HasNotificationToPlayer = hasNotificationToPlayer;
        }

        public string? Name { get; private set; }
        public string? Description { get; private set; }
        public string? Address { get; private set; }
        public string? AddressNumber { get; private set; }
        public string? AddressComplement { get; private set; }
        public string? AddressDistrict { get; private set; }
        public string? City { get; private set; }
        public string? State { get; private set; }
        public string? Country { get; private set; }
        public string? PostalCode { get; private set; }
        public string? Phone { get; private set; }
        public string? Email { get; private set; }
        public DateTime EventDate { get; private set; }
        public TimeOnly EventHourStart { get; private set; }
        public TimeOnly EventHourEnd { get; private set; }
        public bool IsActive { get; private set; }
        public int ClubId { get; private set; }
        public bool IsRanking { get; private set; }
        public bool OnlyClubMembers { get; private set; }
        public decimal Price { get; private set; }
        public decimal MemberPrice { get; private set; }
        public int MatchSameTime { get; private set; }
        public string? Category { get; private set; }
        public int OwnerId { get; private set; }
        public decimal Latitude { get; private set; }
        public decimal Longitude { get; private set; }
        public bool AutoQueue { get; private set; }
        public bool HasNotificationToPlayer { get; private set; }

        [OnlyUpdate]
        public DateTime? StartDate { get; private set; }
        [OnlyUpdate]
        public DateTime? FinishDate { get; private set; }

        [Computed]
        public bool IsStart { get => StartDate.HasValue; }
        [Computed]
        public bool IsFinish { get => FinishDate.HasValue; }


        // TODO CRIAR NO BD
        [Computed]
        public bool IsSingle { get; private set; }


        [Computed]
        public Club? Club { get; set; }

        [Computed]
        public string CompleteAddress { get { return $"{Address}, {State} - {City}, {PostalCode}. {Country}"; } }

        [Write(false)]
        public decimal? Distance { get; set; }


        [Computed]
        public IEnumerable<Match>? Games { get; set; }
        [Computed]
        public IEnumerable<SessionParticipant>? Teams { get; set; }


        /// <summary>Applies the editable fields of an update; the event hours are not changed by an update.</summary>
        public void Update(string? name, string? description, string? address, string? addressNumber
            , string? addressComplement, string? addressDistrict, string? city, string? state, string? country
            , string? postalCode, string? phone, string? email, DateTime eventDate, bool onlyClubMembers, decimal price
            , decimal memberPrice, int matchSameTime, decimal latitude, decimal longitude, bool autoQueue
            , bool hasNotificationToPlayer)
        {
            Name = name;
            Description = description;
            Address = address;
            AddressNumber = addressNumber;
            AddressComplement = addressComplement;
            AddressDistrict = addressDistrict;
            City = city;
            State = state;
            Country = country;
            PostalCode = postalCode;
            Phone = phone;
            Email = email;
            EventDate = DateTime.SpecifyKind(eventDate, DateTimeKind.Utc);
            OnlyClubMembers = onlyClubMembers;
            Price = price;
            MemberPrice = memberPrice;
            MatchSameTime = matchSameTime;
            Latitude = latitude;
            Longitude = longitude;
            AutoQueue = autoQueue;
            HasNotificationToPlayer = hasNotificationToPlayer;
        }

        public void SetClub(Club? clubs)
        {
            if (clubs is null) return;

            this.Club = clubs;
            this.ClubId = clubs.Id;
        }

        public void StartEvent(int UserId, DateTime now)
        {
            this.StartDate = now;
            this.UpdatePersonId = UserId;
            AddDomainEvent(new RankingStartedEvent(UUId, UserId, now));
        }
        public void FinishEvent(int UserId, DateTime now)
        {
            this.FinishDate = now;
            this.UpdatePersonId = UserId;
            AddDomainEvent(new RankingEndedEvent(UUId, UserId, now));
        }

        public void PlayerJoined(SessionParticipant participant, int UserId, DateTime now)
        {
            AddDomainEvent(new PlayerInRankingEvent(participant.UUId, UUId, UserId, PlayerRankingActionEnum.Added, now));
        }

        public void PlayerLeft(SessionParticipant participant, int UserId, DateTime now)
        {
            AddDomainEvent(new PlayerInRankingEvent(participant.UUId, UUId, UserId, PlayerRankingActionEnum.Deleted, now));
        }

        public void SetClubInfoInRank()
        {
            if (this.Club is null) return;

            this.Address = this.Club.Address;
            this.AddressNumber = this.Club.AddressNumber;
            this.AddressDistrict = this.Club.AddressDistrict;
            this.AddressComplement = this.Club.AddressComplement;
            this.State = this.Club.State;
            this.City = this.Club.City;
            this.Country = this.Club.Country;
            this.PostalCode = this.Club.PostalCode;

            this.Phone = this.Club.Phone;
            this.Email = this.Club.Email;
        }

        public override void Disable(long IdUsuario)
        {
            DeletePersonId = UpdatePersonId = (int)IdUsuario;
            IsDeleted = true;
            IsActive = false;
        }

        public override void Validate()
        {
            if (string.IsNullOrEmpty(Address) || Address.Length > 100) this.AddNotification("session.address_invalid", "O endereço é obrigatorio e deve ter menos de 100 caracteres", MaxLength(100));
            if (string.IsNullOrEmpty(AddressNumber) || AddressNumber.Length > 10) this.AddNotification("session.address_number_invalid", "O numero do endereço é obrigatorio e deve ter menos de 10 caracteres", MaxLength(10));
            if (string.IsNullOrEmpty(State) || State.Length > 50) this.AddNotification("session.state_invalid", "O estado é obrigatorio e deve ter menos de 100 caracteres", MaxLength(50));
            if (string.IsNullOrEmpty(Country) || Country.Length > 50) this.AddNotification("session.country_invalid", "O Pais é obrigatorio e deve ter menos de 50 caracteres", MaxLength(50));
            if (string.IsNullOrEmpty(Phone) || Phone.Length > 50) this.AddNotification("session.phone_invalid", "O telefone é obrigatorio e deve ter menos de 50 caracteres", MaxLength(50));
            if (string.IsNullOrEmpty(PostalCode) || PostalCode.Length > 30) this.AddNotification("session.postal_code_invalid", "O codigo postal é obrigatorio e deve ter menos de 30 caracteres", MaxLength(30));

        }

        private static Dictionary<string, object> MaxLength(int max) => new() { ["max"] = max };
    }
}
