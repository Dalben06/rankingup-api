namespace RankingUp.Domain.Common.Repositories
{
    public interface IUpdateRepository<T> where T : BaseEntity
    {
        Task<bool> UpdateAsync(T entity);
    }
}
