namespace AnimalClassifier.Infrastructure.Data.Repositories
{
    using AnimalClassifier.Core.Data.Repositories;
    using Microsoft.Data.SqlClient;
    using Microsoft.EntityFrameworkCore;

    public class UnitOfWork : IUnitOfWork
    {
        // SQL Server's errors for a row whose key a unique index holds
        // already, and one a unique or primary key constraint holds.
        private const int DuplicateKeyInIndex = 2601;
        private const int DuplicateKeyInConstraint = 2627;

        private readonly AnimalClassifierDbContext context;

        public UnitOfWork(AnimalClassifierDbContext context)
        {
            this.context = context;
        }

        public async Task SaveChangesAsync()
        {
            try
            {
                await context.SaveChangesAsync();
            }
            catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: DuplicateKeyInIndex or DuplicateKeyInConstraint })
            {
                // What was not saved is dropped, so that the context reads the
                // row the other request added rather than adding it again.
                context.ChangeTracker.Clear();

                throw new DuplicateKeyException(exception);
            }
        }

        // Kept in one place, so that retrying on a transient failure, should
        // the connection ever be set up for it, is a change made here alone.
        public async Task ExecuteInTransactionAsync(Func<Task> work)
        {
            await using var transaction = await context.Database.BeginTransactionAsync();

            await work();

            await transaction.CommitAsync();
        }
    }
}
