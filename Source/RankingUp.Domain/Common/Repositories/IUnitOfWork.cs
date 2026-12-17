namespace RankingUp.Domain.Common.Repositories
{
    /// <summary>
    /// One connection and one explicit transaction per use case, shared by every repository in it (tech plan
    /// decision 22). Scoped per HTTP request; the connection opens on first use. Reads run without a transaction;
    /// a write use case calls <see cref="BeginTransactionAsync"/> before its writes and <see cref="CommitAsync"/>
    /// after them. A transaction that is not committed is rolled back when the scope ends.
    /// </summary>
    public interface IUnitOfWork
    {
        Task BeginTransactionAsync(CancellationToken cancellationToken = default);
        Task CommitAsync(CancellationToken cancellationToken = default);
    }
}
