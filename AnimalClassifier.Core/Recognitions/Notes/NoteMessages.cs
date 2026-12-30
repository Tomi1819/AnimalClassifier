namespace AnimalClassifier.Core.Recognitions.Notes
{
    /// <summary>
    /// What writing a note tells the user. Each is written to be shown as it
    /// stands.
    /// </summary>
    public static class NoteMessages
    {
        public const string EmptyNote = "There is nothing in the note.";

        /// <summary>
        /// Formatted with the most characters a note can have.
        /// </summary>
        public const string NoteTooLong = "The note can be at most {0} characters.";
    }
}
