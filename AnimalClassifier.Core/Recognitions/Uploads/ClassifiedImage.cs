namespace AnimalClassifier.Core.Recognitions.Uploads
{
    using AnimalClassifier.Core.Recognitions.Classification.Models;

    /// <summary>
    /// An uploaded image as encoded afresh, which is what is stored, and the
    /// animal the model saw in it.
    /// </summary>
    public sealed record ClassifiedImage(byte[] Image, Prediction Prediction);
}
