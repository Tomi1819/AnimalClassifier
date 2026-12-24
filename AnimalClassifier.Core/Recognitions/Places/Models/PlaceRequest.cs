namespace AnimalClassifier.Core.Recognitions.Places.Models
{
    /// <summary>
    /// Where a user says they found the animal of one of their recognitions,
    /// in degrees, which replaces wherever it was before.
    /// </summary>
    public class PlaceRequest
    {
        public required double Latitude { get; init; }

        public required double Longitude { get; init; }
    }
}
