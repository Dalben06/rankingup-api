namespace RankingUp.Domain.Common.Repositories
{
    public interface IInsertRepository<T> where T : Entity
    {
        Task<T> InsertAsync(T entity);

    }
}
