using Dapper.Contrib.Extensions;
using RankingUp.Domain.Common;

namespace RankingUp.Domain.Sports
{
    [Table("Sports")]
    public class Sport : BaseEntity
    {
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;

        public override void Disable(long IdUsuario) { }


        public override void Validate()
        {

        }
    }
}
