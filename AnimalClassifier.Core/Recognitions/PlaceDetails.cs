namespace AnimalClassifier.Core.Recognitions
{
    using AnimalClassifier.Core.Data.Entities;

    /// <summary>
    /// Where a user found the animal of one of their recognitions, in degrees.
    /// </summary>
    public class PlaceDetails
    {
        public required double Latitude { get; init; }

        public required double Longitude { get; init; }

        public static PlaceDetails From(Place place) => new()
        {
            Latitude = place.Latitude,
            Longitude = place.Longitude
        };
    }
}
