namespace AnimalClassifier.Core.Recognitions.Notes.Models
{
    /// <summary>
    /// What a user notes about one of their recognitions, which replaces
    /// whatever they noted before.
    /// </summary>
    public class NoteRequest
    {
        public string? Note { get; init; }
    }
}
