using RankingUp.Domain.Sports;

namespace RankingUp.Infrastructure.Persistence.Sports
{
    public class SportRepository : ISportRepository
    {
        private readonly IBaseRepository _baseRepository;

        public SportRepository(IBaseRepository baseRepository)
        {
            _baseRepository = baseRepository;
        }

        private string GetDefaultSql()
        {
            return @"
                SELECT sports.* FROM sports WHERE 1 = 1 
            ";
        }

        public Task<IEnumerable<Sport>> GetAll() => _baseRepository.GetAsync<Sport>(GetDefaultSql());
        public Task<IEnumerable<Sport>> GetByIds(Guid[] Id) => _baseRepository.GetAsync<Sport>(GetDefaultSql() + " AND  sports.UUId = ANY(@Id)", new { Id });
        public Task<Sport?> GetById(Guid Id) => _baseRepository.GetByIdAsync<Sport>(GetDefaultSql(), Id);


    }
}
