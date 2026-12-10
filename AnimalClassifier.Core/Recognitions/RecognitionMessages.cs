namespace AnimalClassifier.Core.Recognitions
{
    /// <summary>
    /// What the parts of recognitions tell the user alike, so that each says
    /// it in the same words. Each is written to be shown as it stands.
    /// </summary>
    public static class RecognitionMessages
    {
        /// <summary>
        /// For a recognition that does not exist, which is also the answer
        /// for another user's, so that ids cannot be tested for by asking.
        /// </summary>
        public const string RecognitionNotFound = "The recognition does not exist.";
    }
}
