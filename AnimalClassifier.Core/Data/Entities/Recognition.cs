namespace AnimalClassifier.Core.Data.Entities
{
    /// <summary>
    /// The animal the model named in one image or video a user uploaded.
    /// </summary>
    public class Recognition
    {
        /// <summary>
        /// The longest <see cref="Note"/> kept.
        /// </summary>
        public const int MaxNoteLength = 500;

        public Recognition(string userId, string fileName, string animalName, float predictionScore, int? framesProcessed, DateTime dateRecognized)
        {
            UserId = userId;
            FileName = fileName;
            AnimalName = animalName;
            PredictionScore = predictionScore;
            FramesProcessed = framesProcessed;
            DateRecognized = dateRecognized;
        }

        // For EF Core, which sets each property from the database itself.
        private Recognition()
        {
        }

        public int Id { get; private set; }
        public string AnimalName { get; private set; } = string.Empty;

        /// <summary>
        /// The name of the image or video it was made from, among the files
        /// its user uploaded.
        /// </summary>
        public string FileName { get; private set; } = string.Empty;

        public DateTime DateRecognized { get; private set; }
        public string UserId { get; private set; } = string.Empty;
        public ApplicationUser User { get; private set; } = null!;

        /// <summary>
        /// The model's confidence in <see cref="AnimalName"/>. For a video this
        /// is the average score of its strongest animal.
        /// </summary>
        public float PredictionScore { get; private set; }

        /// <summary>
        /// The number of frames examined, which only a video has.
        /// </summary>
        public int? FramesProcessed { get; private set; }

        /// <summary>
        /// Set when the user clears their history. The recognition still
        /// happened, so the statistics keep counting it; the owner's history
        /// and the search leave it out. Its place and its note, which count
        /// for nothing, are forgotten.
        /// </summary>
        public bool IsCleared { get; private set; }

        /// <summary>
        /// What its user said of it, if they said anything.
        /// </summary>
        public RecognitionFeedback? Feedback { get; private set; }

        /// <summary>
        /// Where its user found the animal, if that is known. Only its user is
        /// ever told, since it can show where they live.
        /// </summary>
        public Place? Place { get; private set; }

        /// <summary>
        /// What its user wrote down about it for themselves, if anything. Only
        /// they are ever told. What they tell the administrators of it is its
        /// <see cref="Feedback"/>.
        /// </summary>
        public string? Note { get; private set; }
    }
}
