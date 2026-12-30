namespace AnimalClassifier.Infrastructure.Data.Repositories
{
    using AnimalClassifier.Core.Common.Models;
    using AnimalClassifier.Core.Data.Entities;
    using AnimalClassifier.Core.Data.Repositories;
    using Microsoft.EntityFrameworkCore;

    // Reads are untracked, since nothing changes what they return and the
    // context need not keep a copy of each row to compare against.
    public class RecognitionRepository : IRecognitionRepository
    {
        private readonly AnimalClassifierDbContext context;

        public RecognitionRepository(AnimalClassifierDbContext context)
        {
            this.context = context;
        }

        private IQueryable<Recognition> Recognitions => context.Recognitions.AsNoTracking();

        public void Add(Recognition recognition) => context.Recognitions.Add(recognition);

        public Task<Recognition?> GetForUserAsync(string userId, int id, CancellationToken cancellationToken) =>
            Recognitions
                .Include(r => r.Feedback)
                .FirstOrDefaultAsync(r => r.Id == id && r.UserId == userId, cancellationToken);

        public Task<PagedResult<Recognition>> GetHistoryPageAsync(string userId, int page, int pageSize, CancellationToken cancellationToken) =>
            Recognitions.Where(r => r.UserId == userId && !r.IsCleared)
                .Include(r => r.Feedback)
                .OrderByDescending(r => r.DateRecognized)
                .ThenByDescending(r => r.Id)
                .ToPageAsync(page, pageSize, cancellationToken);

        public async Task<IReadOnlyList<Recognition>> GetAllForUserAsync(string userId, CancellationToken cancellationToken) =>
            await Recognitions
                .Where(r => r.UserId == userId)
                .Include(r => r.Feedback)
                .OrderByDescending(r => r.DateRecognized)
                .ToListAsync(cancellationToken);

        public Task<Dictionary<string, int>> CountHistoryByUserAsync(IEnumerable<string> userIds, CancellationToken cancellationToken) =>
            Recognitions.Where(r => userIds.Contains(r.UserId) && !r.IsCleared)
                .GroupBy(r => r.UserId)
                .Select(g => new { UserId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(g => g.UserId, g => g.Count, cancellationToken);

        public Task<int> ClearHistoryAsync(string userId) =>
            context.Recognitions
                .Where(r => r.UserId == userId && !r.IsCleared)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(r => r.IsCleared, true)
                    .SetProperty(r => r.Place, (Place?)null)
                    .SetProperty(r => r.Note, (string?)null));

        public async Task<bool> SetPlaceAsync(string userId, int id, Place? place) =>
            await context.Recognitions
                .Where(r => r.Id == id && r.UserId == userId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(r => r.Place, place)) > 0;

        public async Task<bool> SetNoteAsync(string userId, int id, string? note) =>
            await context.Recognitions
                .Where(r => r.Id == id && r.UserId == userId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(r => r.Note, note)) > 0;

        public Task DeleteAsync(int id) =>
            context.Recognitions
                .Where(r => r.Id == id)
                .ExecuteDeleteAsync();

        public Task DeleteAllForUserAsync(string userId) =>
            context.Recognitions
                .Where(r => r.UserId == userId)
                .ExecuteDeleteAsync();
    }
}
