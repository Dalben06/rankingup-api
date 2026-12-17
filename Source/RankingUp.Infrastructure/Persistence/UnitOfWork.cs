using RankingUp.Domain.Common.Repositories;
using System.Data;
using System.Data.Common;

namespace RankingUp.Infrastructure.Persistence
{
    /// <summary>
    /// Holds the use case's single connection and its explicit transaction. <see cref="DapperRepository"/> runs every
    /// command on <see cref="GetConnectionAsync"/> inside <see cref="Transaction"/>, when one is open.
    /// </summary>
    public sealed class UnitOfWork : IUnitOfWork, IAsyncDisposable, IDisposable
    {
        private readonly DbFactory _dbFactory;
        private DbConnection? _connection;

        public UnitOfWork(DbFactory dbFactory)
        {
            _dbFactory = dbFactory;
        }

        public DbTransaction? Transaction { get; private set; }

        public async Task<DbConnection> GetConnectionAsync(CancellationToken cancellationToken = default)
        {
            _connection ??= _dbFactory.CreateConnection();
            if (_connection.State != ConnectionState.Open)
                await _connection.OpenAsync(cancellationToken);
            return _connection;
        }

        public async Task BeginTransactionAsync(CancellationToken cancellationToken = default)
        {
            if (Transaction is not null)
                throw new InvalidOperationException("A transaction is already open in this unit of work.");

            var connection = await GetConnectionAsync(cancellationToken);
            Transaction = await connection.BeginTransactionAsync(cancellationToken);
        }

        public async Task CommitAsync(CancellationToken cancellationToken = default)
        {
            if (Transaction is null)
                throw new InvalidOperationException("There is no open transaction to commit.");

            await Transaction.CommitAsync(cancellationToken);
            await Transaction.DisposeAsync();
            Transaction = null;
        }

        /// <remarks>Disposing an uncommitted transaction rolls it back.</remarks>
        public async ValueTask DisposeAsync()
        {
            if (Transaction is not null)
                await Transaction.DisposeAsync();
            if (_connection is not null)
                await _connection.DisposeAsync();
        }

        public void Dispose()
        {
            Transaction?.Dispose();
            _connection?.Dispose();
        }
    }
}
