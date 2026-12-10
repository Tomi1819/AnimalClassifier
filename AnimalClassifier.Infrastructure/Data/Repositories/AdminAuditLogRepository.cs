namespace AnimalClassifier.Infrastructure.Data.Repositories
{
    using AnimalClassifier.Core.Common.Models;
    using AnimalClassifier.Core.Data.Entities;
    using AnimalClassifier.Core.Data.Repositories;
    using Microsoft.EntityFrameworkCore;

    public class AdminAuditLogRepository : IAdminAuditLogRepository
    {
        private readonly AnimalClassifierDbContext context;

        public AdminAuditLogRepository(AnimalClassifierDbContext context)
        {
            this.context = context;
        }

        public void Add(AdminAuditLog log) => context.AdminAuditLogs.Add(log);

        public Task<PagedResult<AdminAuditLog>> GetPageAsync(int page, int pageSize, CancellationToken cancellationToken) =>
            context.AdminAuditLogs
                .AsNoTracking()
                .Include(l => l.Admin)
                .Include(l => l.User)
                .OrderByDescending(l => l.Id)
                .ToPageAsync(page, pageSize, cancellationToken);

        public async Task DetachUserAsync(string userId)
        {
            await context.AdminAuditLogs
                .Where(l => l.AdminId == userId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(l => l.AdminId, (string?)null));

            await context.AdminAuditLogs
                .Where(l => l.UserId == userId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(l => l.UserId, (string?)null));
        }
    }
}
