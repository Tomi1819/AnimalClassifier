namespace AnimalClassifier.Core.Data.Repositories
{
    using AnimalClassifier.Core.Common.Models;
    using AnimalClassifier.Core.Data.Entities;

    /// <summary>
    /// Every recognition made. One a user clears from their history is kept,
    /// marked as cleared, so the statistics, which read every recognition,
    /// still count it.
    ///
    /// Counting them for the statistics is IRecognitionStatisticsQueries' to
    /// do, and searching them IRecognitionSearchQueries'.
    /// </summary>
    public interface IRecognitionRepository
    {
        /// <summary>
        /// Adds a recognition, which is stored on the next save.
        /// </summary>
        void Add(Recognition recognition);

        /// <summary>
        /// One recognition, with any feedback given on it, if it exists and
        /// belongs to the user.
        /// </summary>
        Task<Recognition?> GetForUserAsync(string userId, int id, CancellationToken cancellationToken);

        /// <summary>
        /// One page of the recognitions belonging to one user that they have
        /// not cleared, most recent first, each with any feedback they gave on
        /// it, and how many there are on every page together.
        /// </summary>
        /// <param name="page">Which page, counted from 1.</param>
        Task<PagedResult<Recognition>> GetHistoryPageAsync(string userId, int page, int pageSize, CancellationToken cancellationToken);

        /// <summary>
        /// Every recognition one user made, cleared ones included, most recent
        /// first, each with any feedback they gave on it.
        /// </summary>
        Task<IReadOnlyList<Recognition>> GetAllForUserAsync(string userId, CancellationToken cancellationToken);

        /// <summary>
        /// The number of recognitions in each of the given users' history, so
        /// cleared ones are left out, as are users without any.
        /// </summary>
        Task<Dictionary<string, int>> CountHistoryByUserAsync(IEnumerable<string> userIds, CancellationToken cancellationToken);

        /// <summary>
        /// Marks one user's recognitions as cleared, forgetting the place and
        /// the note of each, and returns how many were affected. The
        /// recognitions themselves stay. Takes effect at once, without a save.
        /// </summary>
        Task<int> ClearHistoryAsync(string userId);

        /// <summary>
        /// Keeps where the animal of one of the user's recognitions was found,
        /// or forgets it when there is no place. Takes effect at once, without
        /// a save.
        /// </summary>
        /// <returns>Whether the user has such a recognition.</returns>
        Task<bool> SetPlaceAsync(string userId, int id, Place? place);

        /// <summary>
        /// Keeps what the user noted about one of their recognitions, or
        /// forgets it when there is no note. Takes effect at once, without a
        /// save.
        /// </summary>
        /// <returns>Whether the user has such a recognition.</returns>
        Task<bool> SetNoteAsync(string userId, int id, string? note);

        /// <summary>
        /// Removes one recognition, and the feedback given on it with it.
        /// Unlike clearing, this cannot be undone, and the statistics no longer
        /// count it. Takes effect at once, without a save.
        /// </summary>
        Task DeleteAsync(int id);

        /// <summary>
        /// Removes every recognition one user made, cleared ones included, and
        /// the feedback given on them with them. Unlike clearing, this cannot
        /// be undone, and is meant for an account that is itself going. Takes
        /// effect at once, without a save.
        /// </summary>
        Task DeleteAllForUserAsync(string userId);
    }
}
