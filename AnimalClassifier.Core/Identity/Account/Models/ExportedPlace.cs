namespace AnimalClassifier.Core.Identity.Account.Models
{
    /// <summary>
    /// Where the owner found the animal of one recognition, in degrees, in
    /// their copy of their data.
    /// </summary>
    public class ExportedPlace
    {
        public required double Latitude { get; init; }

        public required double Longitude { get; init; }
    }
}
