using Dapper;
using Dapper.Contrib.Extensions;
using RankingUp.Domain.Common;
using System.Data;
using System.Reflection;
using static Dapper.SqlMapper;

namespace RankingUp.Infrastructure.Persistence
{
    /// <summary>
    /// The only place that touches Dapper and Dapper.Contrib (tech plan decision 12). Every command runs on the
    /// <see cref="UnitOfWork"/> connection, inside its transaction when one is open.
    /// </summary>
    public class DapperRepository : IBaseRepository
    {
        private readonly UnitOfWork _unitOfWork;
        private readonly TimeProvider _timeProvider;
        public DapperRepository(UnitOfWork unitOfWork, TimeProvider timeProvider)
        {
            this._unitOfWork = unitOfWork;
            this._timeProvider = timeProvider;
        }

        private IDbTransaction? Transaction => this._unitOfWork.Transaction;
        private string GetTableName<T>()
        {
            var tableName = typeof(T)?.GetCustomAttribute<TableAttribute>()?.Name;
            if (tableName == null)
                tableName = typeof(T).Name;

            if (tableName.Substring(tableName.Length - 1, 1)[0].ToString().ToLower() != "s")
                tableName += "s";

            return tableName;
        }

        private string GetPaginationSQL<T>(Pagination<T> pag, string sql)
        {
            // (CURRENT PAGE - 1) * NUMBER OF RECORDS PER PAGE;
            sql += @$"
                LIMIT {pag.ItensPerPage}
                OFFSET {((pag.CurrentPage - 1) * pag.ItensPerPage)} 
            ";
            return sql;
        }

        private async Task<int> SelectCountPaginacaoAsync<T>(string sql, object? param)
        {
            var fromIndex = sql.IndexOf("FROM", StringComparison.OrdinalIgnoreCase);
            if (fromIndex < 0)
                throw new ArgumentException("A consulta de paginação deve conter uma cláusula FROM.", nameof(sql));

            var orderByIndex = sql.LastIndexOf("ORDER BY", StringComparison.OrdinalIgnoreCase);
            var fromClause = orderByIndex > fromIndex
                ? sql[fromIndex..orderByIndex]
                : sql[fromIndex..];

            var sqlCount = @$"
                SELECT COUNT(DISTINCT {GetTableName<T>()}.{DapperHelper.GetPropertyKeyName<T>()}) {fromClause}
            ";
            var con = await this._unitOfWork.GetConnectionAsync();
            return await con.QueryFirstAsync<int>(sqlCount, param, this.Transaction);
        }

        #region GetById

        public async Task<T> GetByIdAsync<T>(string SQL, long Id) where T : BaseEntity
        {
            var con = await this._unitOfWork.GetConnectionAsync();
            return await con.QueryFirstAsync<T>(SQL + $" AND {GetTableName<T>()}.Id = @Id", new { Id }, this.Transaction);
        }
        public async Task<T1?> GetByIdAsync<T1, T2>(string SQL, long Id, Func<T1, T2, T1> map, string splitOn = "Id") where T1 : BaseEntity
        {
            var con = await this._unitOfWork.GetConnectionAsync();
            return (await con.QueryAsync<T1, T2, T1>(SQL + $" AND {GetTableName<T1>()}.Id = @Id", map, splitOn: splitOn, param: new { Id }, transaction: this.Transaction)).FirstOrDefault();
        }
        public async Task<T1?> GetByIdAsync<T1, T2, T3>(string SQL, long Id, Func<T1, T2, T3, T1> map, string splitOn = "Id") where T1 : BaseEntity
        {
            var con = await this._unitOfWork.GetConnectionAsync();
            return (await con.QueryAsync<T1, T2, T3, T1>(SQL + $" AND {GetTableName<T1>()}.Id = @Id", map, splitOn: splitOn, param: new { Id }, transaction: this.Transaction)).FirstOrDefault();
        }
        public async Task<T1?> GetByIdAsync<T1, T2, T3, T4>(string SQL, long Id, Func<T1, T2, T3, T4, T1> map, string splitOn = "Id") where T1 : BaseEntity
        {
            var con = await this._unitOfWork.GetConnectionAsync();
            return (await con.QueryAsync<T1, T2, T3, T4, T1>(SQL + $" AND {GetTableName<T1>()}.Id = @Id", map, splitOn: splitOn, param: new { Id }, transaction: this.Transaction)).FirstOrDefault();
        }
        public async Task<T1?> GetByIdAsync<T1, T2, T3, T4, T5>(string SQL, long Id, Func<T1, T2, T3, T4, T5, T1> map, string splitOn = "Id") where T1 : BaseEntity
        {
            var con = await this._unitOfWork.GetConnectionAsync();
            return (await con.QueryAsync<T1, T2, T3, T4, T5, T1>(SQL + $" AND {GetTableName<T1>()}.Id = @Id", map, splitOn: splitOn, param: new { Id }, transaction: this.Transaction)).FirstOrDefault();
        }
        public async Task<T1?> GetByIdAsync<T1, T2, T3, T4, T5, T6>(string SQL, long Id, Func<T1, T2, T3, T4, T5, T6, T1> map, string splitOn = "Id") where T1 : BaseEntity
        {
            var con = await this._unitOfWork.GetConnectionAsync();
            return (await con.QueryAsync<T1, T2, T3, T4, T5, T6, T1>(SQL + $" AND {GetTableName<T1>()}.Id = @Id", map, splitOn: splitOn, param: new { Id }, transaction: this.Transaction)).FirstOrDefault();
        }

        public async Task<T?> GetByIdAsync<T>(string SQL, Guid UUId) where T : BaseEntity
        {
            var con = await this._unitOfWork.GetConnectionAsync();
            return (await con.QueryAsync<T>(SQL + $" AND {GetTableName<T>()}.UUId = @UUId", new { UUId }, this.Transaction))?.FirstOrDefault();
        }
        public async Task<T1?> GetByIdAsync<T1, T2>(string SQL, Guid UUId, Func<T1, T2, T1> map, string splitOn = "Id") where T1 : BaseEntity
        {
            var con = await this._unitOfWork.GetConnectionAsync();
            return (await con.QueryAsync<T1, T2, T1>(SQL + $" AND {GetTableName<T1>()}.UUId = @UUId", map, splitOn: splitOn, param: new { UUId }, transaction: this.Transaction))?.FirstOrDefault();
        }
        public async Task<T1?> GetByIdAsync<T1, T2, T3>(string SQL, Guid UUId, Func<T1, T2, T3, T1> map, string splitOn = "Id") where T1 : BaseEntity
        {
            var con = await this._unitOfWork.GetConnectionAsync();
            return (await con.QueryAsync<T1, T2, T3, T1>(SQL + $" AND {GetTableName<T1>()}.UUId = @UUId", map, splitOn: splitOn, param: new { UUId }, transaction: this.Transaction)).FirstOrDefault();
        }
        public async Task<T1?> GetByIdAsync<T1, T2, T3, T4>(string SQL, Guid UUId, Func<T1, T2, T3, T4, T1> map, string splitOn = "Id") where T1 : BaseEntity
        {
            var con = await this._unitOfWork.GetConnectionAsync();
            return (await con.QueryAsync<T1, T2, T3, T4, T1>(SQL + $" AND {GetTableName<T1>()}.UUId = @UUId", map, splitOn: splitOn, param: new { UUId }, transaction: this.Transaction)).FirstOrDefault();
        }
        public async Task<T1?> GetByIdAsync<T1, T2, T3, T4, T5>(string SQL, Guid UUId, Func<T1, T2, T3, T4, T5, T1> map, string splitOn = "Id") where T1 : BaseEntity
        {
            var con = await this._unitOfWork.GetConnectionAsync();
            return (await con.QueryAsync<T1, T2, T3, T4, T5, T1>(SQL + $" AND {GetTableName<T1>()}.UUId = @UUId", map, splitOn: splitOn, param: new { UUId }, transaction: this.Transaction)).FirstOrDefault();
        }
        public async Task<T1?> GetByIdAsync<T1, T2, T3, T4, T5, T6>(string SQL, Guid UUId, Func<T1, T2, T3, T4, T5, T6, T1> map, string splitOn = "Id") where T1 : BaseEntity
        {
            var con = await this._unitOfWork.GetConnectionAsync();
            return (await con.QueryAsync<T1, T2, T3, T4, T5, T6, T1>(SQL + $" AND {GetTableName<T1>()}.UUId = @UUId", map, splitOn: splitOn, param: new { UUId }, transaction: this.Transaction)).FirstOrDefault();
        }

        #endregion

        #region Get
        public async Task<IEnumerable<T>> GetAsync<T>(string SQL, object? param = null) where T : BaseEntity
        {
            var con = await this._unitOfWork.GetConnectionAsync();
            return await con.QueryAsync<T>(SQL, param, this.Transaction);
        }

        public async Task<IEnumerable<T1>> GetAsync<T1, T2>(string SQL, Func<T1, T2, T1> map, object? param = null, string splitOn = "Id") where T1 : BaseEntity
        {
            var con = await this._unitOfWork.GetConnectionAsync();
            return (await con.QueryAsync<T1, T2, T1>(SQL, map, splitOn: splitOn, param: param, transaction: this.Transaction)).Distinct().ToList();
        }
        public async Task<IEnumerable<T1>> GetAsync<T1, T2, T3>(string SQL, Func<T1, T2, T3, T1> map, object? param = null, string splitOn = "Id") where T1 : BaseEntity
        {
            var con = await this._unitOfWork.GetConnectionAsync();
            return (await con.QueryAsync<T1, T2, T3, T1>(SQL, map, splitOn: splitOn, param: param, transaction: this.Transaction)).Distinct().ToList();
        }
        public async Task<IEnumerable<T1>> GetAsync<T1, T2, T3, T4>(string SQL, Func<T1, T2, T3, T4, T1> map, object? param = null, string splitOn = "Id") where T1 : BaseEntity
        {
            var con = await this._unitOfWork.GetConnectionAsync();
            return (await con.QueryAsync<T1, T2, T3, T4, T1>(SQL, map, splitOn: splitOn, param: param, transaction: this.Transaction)).Distinct().ToList();
        }
        public async Task<IEnumerable<T1>> GetAsync<T1, T2, T3, T4, T5>(string SQL, Func<T1, T2, T3, T4, T5, T1> map, object? param = null, string splitOn = "Id") where T1 : BaseEntity
        {
            var con = await this._unitOfWork.GetConnectionAsync();
            return (await con.QueryAsync<T1, T2, T3, T4, T5, T1>(SQL, map, splitOn: splitOn, param: param, transaction: this.Transaction)).Distinct().ToList();
        }
        public async Task<IEnumerable<T1>> GetAsync<T1, T2, T3, T4, T5, T6>(string SQL, Func<T1, T2, T3, T4, T5, T6, T1> map, object? param = null, string splitOn = "Id") where T1 : BaseEntity
        {
            var con = await this._unitOfWork.GetConnectionAsync();
            return (await con.QueryAsync<T1, T2, T3, T4, T5, T6, T1>(SQL, map, splitOn: splitOn, param: param, transaction: this.Transaction)).Distinct().ToList();
        }


        #endregion

        #region Action
        public async Task<T> InsertAsync<T>(T entity) where T : BaseEntity
        {
            if (entity is AuditEntity audit)
                audit.CreateDate = audit.UpdateDate = this._timeProvider.GetUtcNow();
            var con = await this._unitOfWork.GetConnectionAsync();
            return await con.CoreInsertAsync<T>(entity, this.Transaction);
        }

        public async Task<bool> UpdateAsync<T>(T entity) where T : BaseEntity
        {
            if (entity is AuditEntity audit)
                audit.UpdateDate = this._timeProvider.GetUtcNow();
            var con = await this._unitOfWork.GetConnectionAsync();
            return await con.CoreUpdateAsync<T>(entity, this.Transaction);
        }

        public async Task<bool> DeleteAsync<T>(T entity) where T : BaseEntity
        {
            if (entity is AuditEntity audit)
                audit.DeleteDate = audit.UpdateDate = this._timeProvider.GetUtcNow();
            var con = await this._unitOfWork.GetConnectionAsync();
            return await con.CoreUpdateAsync<T>(entity, this.Transaction);
        }
        #endregion


        #region Pagination

        public async Task<Pagination<T>> GetPagination<T>(Filter filter, string sql, object? param = null) where T : BaseEntity
        {
            var result = new Pagination<T>();

            result.TotalItens = await SelectCountPaginacaoAsync<T>(sql, param);

            if (!filter.Ignore)
            {
                result.CurrentPage = Math.Max(1, filter.CurrentPage);
                result.ItensPerPage = Math.Max(1, filter.ItensPerPage);
            }
            else
            {
                result.ItensPerPage = result.TotalItens;
                result.CurrentPage = 1;
            }

            if (result.TotalItens > 0)
            {
                var con = await this._unitOfWork.GetConnectionAsync();
                result.Datasource = (await con.QueryAsync<T>(GetPaginationSQL<T>(result, sql), param, this.Transaction)).ToList();
            }
            return result;

        }

        public async Task<Pagination<T1>> GetPagination<T1, T2>(Filter filter, string sql, Func<T1, T2, T1> map, object? param = null, string splitOn = "Id") where T1 : BaseEntity
        {
            var result = new Pagination<T1>();

            result.TotalItens = await SelectCountPaginacaoAsync<T1>(sql, param);

            if (!filter.Ignore)
            {
                result.CurrentPage = Math.Max(1, filter.CurrentPage);
                result.ItensPerPage = Math.Max(1, filter.ItensPerPage);
            }
            else
            {
                result.ItensPerPage = result.TotalItens;
                result.CurrentPage = 1;
            }

            if (result.TotalItens > 0)
            {
                var con = await this._unitOfWork.GetConnectionAsync();
                result.Datasource = (await con.QueryAsync<T1, T2, T1>(GetPaginationSQL<T1>(result, sql), map, param, this.Transaction)).Distinct().ToList();
            }
            return result;

        }


        #endregion
    }
}
