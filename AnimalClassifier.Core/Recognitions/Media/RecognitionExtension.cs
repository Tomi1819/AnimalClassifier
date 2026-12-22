namespace AnimalClassifier.Core.Recognitions.Media
{
    using AnimalClassifier.Core.Data.Entities;

    public static class RecognitionExtension
    {
        /// <summary>
        /// The recognition as every answer shows one, with a fresh link to its
        /// file. Its feedback is shown when it was read with the recognition.
        /// </summary>
        public static RecognitionDetails ToDetails(this Recognition recognition, IMediaLinkService mediaLinks) =>
            RecognitionDetails.From(recognition, mediaLinks.CreateLink(recognition.UserId, recognition.FileName));
    }
}
