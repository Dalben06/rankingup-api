using RankingUp.Domain.Common.Repositories;

namespace RankingUp.Domain.Accounts
{
    public interface IUserRepository : IInsertRepository<User>, IUpdateRepository<User>, IDeleteRepository<User>,
        IGetRepository<User>
    {
        Task<User?> GetByNormalizedEmail(string normalizedEmail);
    }
}
