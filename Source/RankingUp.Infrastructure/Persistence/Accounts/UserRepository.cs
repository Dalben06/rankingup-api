using RankingUp.Domain.Accounts;

namespace RankingUp.Infrastructure.Persistence.Accounts
{
    public sealed class UserRepository : IUserRepository
    {
        private readonly IBaseRepository _baseRepository;

        public UserRepository(IBaseRepository baseRepository)
        {
            _baseRepository = baseRepository;
        }

        private static string GetDefaultSql()
        {
            return @"
             SELECT Users.*
             FROM Users
             WHERE 1 = 1
             AND Users.IsDeleted = FALSE
             ";
        }

        public Task<User?> GetById(Guid Id) => _baseRepository.GetByIdAsync<User>(GetDefaultSql(), Id);

        public async Task<User?> GetById(int Id)
            => (await _baseRepository.GetAsync<User>(GetDefaultSql() + " AND Users.Id = @Id", new { Id })).FirstOrDefault();

        public async Task<User?> GetByNormalizedEmail(string normalizedEmail)
            => (await _baseRepository.GetAsync<User>(GetDefaultSql() + " AND Users.NormalizedEmail = @normalizedEmail", new { normalizedEmail })).FirstOrDefault();

        public Task<User> InsertAsync(User entity) => _baseRepository.InsertAsync(entity);
        public Task<bool> UpdateAsync(User entity) => _baseRepository.UpdateAsync(entity);
        public Task<bool> DeleteAsync(User entity) => _baseRepository.DeleteAsync(entity);
    }
}
