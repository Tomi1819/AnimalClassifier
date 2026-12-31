namespace AnimalClassifier.Core.Recognitions.Notes
{
    using AnimalClassifier.Core.Common.Exceptions;
    using AnimalClassifier.Core.Data.Entities;
    using AnimalClassifier.Core.Data.Repositories;
    using AnimalClassifier.Core.Recognitions.Notes.Models;
    using System.Globalization;
    using static AnimalClassifier.Core.Recognitions.Notes.NoteMessages;
    using static AnimalClassifier.Core.Recognitions.RecognitionMessages;

    public class NoteService : INoteService
    {
        private readonly IRecognitionRepository recognitions;

        public NoteService(IRecognitionRepository recognitions)
        {
            this.recognitions = recognitions;
        }

        public async Task<NoteResponse> SetNoteAsync(string userId, int recognitionId, NoteRequest request)
        {
            var note = Tidy(request.Note);

            await SaveNoteAsync(userId, recognitionId, note);

            return new NoteResponse { Note = note };
        }

        public Task RemoveNoteAsync(string userId, int recognitionId) =>
            SaveNoteAsync(userId, recognitionId, note: null);

        private async Task SaveNoteAsync(string userId, int recognitionId, string? note)
        {
            if (!await recognitions.SetNoteAsync(userId, recognitionId, note))
            {
                throw new NotFoundException(RecognitionNotFound);
            }
        }

        // The lines inside the note are the user's own, so only the space
        // around it goes.
        private static string Tidy(string? note)
        {
            if (string.IsNullOrWhiteSpace(note))
            {
                throw new RequestRefusedException(EmptyNote);
            }

            var tidied = note.Trim();

            return tidied.Length <= Recognition.MaxNoteLength
                ? tidied
                : throw new RequestRefusedException(string.Format(CultureInfo.InvariantCulture, NoteTooLong, Recognition.MaxNoteLength));
        }
    }
}
