namespace AnimalClassifier.Core.Recognitions.Notes
{
    using AnimalClassifier.Core.Common.Exceptions;
    using AnimalClassifier.Core.Recognitions.Notes.Models;

    /// <summary>
    /// What users write down about their images and videos, for themselves.
    /// Each recognition can have one note, which its owner alone sees, and
    /// which they can change or remove.
    /// </summary>
    public interface INoteService
    {
        /// <summary>
        /// Keeps a note on one of the user's recognitions, in place of any it
        /// had before.
        /// </summary>
        /// <returns>The note as it is kept, without the space around it.</returns>
        /// <exception cref="RequestRefusedException">
        /// When there is nothing in the note, or it is too long.
        /// </exception>
        /// <exception cref="NotFoundException">
        /// When the recognition does not exist or is not the user's.
        /// </exception>
        Task<NoteResponse> SetNoteAsync(string userId, int recognitionId, NoteRequest request);

        /// <summary>
        /// Forgets the note on one of the user's recognitions. One without a
        /// note is left as it is.
        /// </summary>
        /// <exception cref="NotFoundException">
        /// When the recognition does not exist or is not the user's.
        /// </exception>
        Task RemoveNoteAsync(string userId, int recognitionId);
    }
}
