namespace RankingUp.Domain.Common.Repositories
{
    public interface IInsertRepository<T> where T : BaseEntity
    {
        Task<T> InsertAsync(T entity);

    }
}
