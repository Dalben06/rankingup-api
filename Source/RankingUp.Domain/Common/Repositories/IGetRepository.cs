namespace RankingUp.Domain.Common.Repositories
{
    public interface IGetRepository<T> where T : BaseEntity
    {
        Task<T?> GetById(Guid Id);
        Task<T?> GetById(int Id);
    }
}
