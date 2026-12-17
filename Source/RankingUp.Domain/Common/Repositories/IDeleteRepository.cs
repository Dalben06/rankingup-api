namespace RankingUp.Domain.Common.Repositories
{
    public interface IDeleteRepository<T> where T : Entity
    {
        Task<bool> DeleteAsync(T entity);

    }
}
