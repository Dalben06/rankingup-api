namespace RankingUp.Domain.Common.Repositories
{
    public interface IUpdateRepository<T> where T : Entity
    {
        Task<bool> UpdateAsync(T entity);
    }
}
