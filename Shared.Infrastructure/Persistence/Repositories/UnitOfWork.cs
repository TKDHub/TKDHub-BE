using Microsoft.EntityFrameworkCore;
using Npgsql;
using Shared.Domain.Exceptions;
using Shared.Domain.Repositories;

namespace Shared.Infrastructure.Persistence.Repositories
{
    public sealed class UnitOfWork<TDbContext> : IUnitOfWork
        where TDbContext : DbContext
    {
        private readonly TDbContext _dbContext;

        public UnitOfWork(TDbContext dbContext)
            => _dbContext = dbContext;

        public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                return await _dbContext.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException ex)
            {
                // A concurrency token (e.g. a counter's xmin) changed under us.
                throw new ConcurrencyConflictException("The data changed while it was being saved.", ex);
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation or PostgresErrorCodes.SerializationFailure })
            {
                // Two requests took the same number at once (the unique index refused the second).
                throw new ConcurrencyConflictException("Another request saved the same data first.", ex);
            }
        }
    }
}
