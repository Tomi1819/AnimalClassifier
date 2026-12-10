namespace AnimalClassifier.Infrastructure.Data.Repositories
{
    using AnimalClassifier.Core.Common.Models;
    using AnimalClassifier.Core.Data.Entities;
    using AnimalClassifier.Core.Data.Repositories;
    using Microsoft.EntityFrameworkCore;

    public class UserRepository : IUserRepository
    {
        private readonly AnimalClassifierDbContext context;

        public UserRepository(AnimalClassifierDbContext context)
        {
            this.context = context;
        }

        public Task<PagedResult<ApplicationUser>> GetPageAsync(string? search, int page, int pageSize, CancellationToken cancellationToken)
        {
            var users = context.Users.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(search))
            {
                users = users.Where(u => u.Email!.Contains(search) || u.FullName.Contains(search));
            }

            return users
                .OrderByDescending(u => u.DateRegistered)
                .ToPageAsync(page, pageSize, cancellationToken);
        }
    }
}
