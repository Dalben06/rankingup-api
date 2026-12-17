namespace RankingUp.Domain.Sports
{
    public interface ISportRepository
    {
        Task<IEnumerable<Sport>> GetAll();
        Task<IEnumerable<Sport>> GetByIds(Guid[] Id);
        Task<Sport?> GetById(Guid Id);

    }
}
