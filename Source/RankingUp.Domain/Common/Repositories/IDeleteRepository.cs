namespace RankingUp.Domain.Common.Repositories
{
    public interface IDeleteRepository<T> where T : BaseEntity
    {
        Task<bool> DeleteAsync(T entity);

    }
}
