namespace AnimalClassifier.Core.Recognitions.Places
{
    using AnimalClassifier.Core.Common.Exceptions;
    using AnimalClassifier.Core.Recognitions.Places.Models;

    /// <summary>
    /// Where a user found the animals in their images and videos. Each
    /// recognition can have one place, which its owner alone sees, and which
    /// they can change or remove.
    /// </summary>
    public interface IPlaceService
    {
        /// <summary>
        /// Keeps where the animal of one of the user's recognitions was found,
        /// in place of wherever it was before.
        /// </summary>
        /// <returns>The place as it is kept.</returns>
        /// <exception cref="RequestRefusedException">
        /// When there is no such place on Earth.
        /// </exception>
        /// <exception cref="NotFoundException">
        /// When the recognition does not exist or is not the user's.
        /// </exception>
        Task<PlaceDetails> SetPlaceAsync(string userId, int recognitionId, PlaceRequest request);

        /// <summary>
        /// Forgets where the animal of one of the user's recognitions was
        /// found. One without a place is left as it is.
        /// </summary>
        /// <exception cref="NotFoundException">
        /// When the recognition does not exist or is not the user's.
        /// </exception>
        Task RemovePlaceAsync(string userId, int recognitionId);
    }
}
