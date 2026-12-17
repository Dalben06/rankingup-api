using RankingUp.Domain.Common.DataAnnotations;

namespace RankingUp.Domain.Common
{
    public abstract class AuditEntity : BaseEntity
    {
        [OnlyInsert]
        public DateTimeOffset CreateDate { get; set; }
        [OnlyInsert]
        public int CreatePersonId { get; set; }
        public DateTimeOffset UpdateDate { get; set; }
        public int UpdatePersonId { get; set; }
        [OnlyUpdate]
        public bool IsDeleted { get; set; }
        [OnlyUpdate]
        public DateTimeOffset? DeleteDate { get; set; }
        [OnlyUpdate]
        public int? DeletePersonId { get; set; }


        /// <remarks>
        /// The audit dates are set by the repository when the entity is written, from the injected
        /// <see cref="TimeProvider"/>.
        /// </remarks>
        public AuditEntity(int UserId) : base()
        {
            CreatePersonId = UpdatePersonId = UserId;
        }
    }
}
