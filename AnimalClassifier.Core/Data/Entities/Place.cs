namespace AnimalClassifier.Core.Data.Entities
{
    /// <summary>
    /// Where on Earth a user found an animal, in degrees, as GPS gives it.
    /// Two at the same position are the same place.
    /// </summary>
    public sealed record Place
    {
        private const double MaxLatitude = 90;
        private const double MaxLongitude = 180;

        // About ten centimetres, which is finer than any phone can tell.
        private const int DecimalPlaces = 6;

        // Made by TryCreate alone, and by EF Core, which reads one it stored.
        private Place(double latitude, double longitude)
        {
            Latitude = latitude;
            Longitude = longitude;
        }

        /// <summary>
        /// From -90 at the South Pole to 90 at the North.
        /// </summary>
        public double Latitude { get; }

        /// <summary>
        /// From -180 to 180, less than 0 being west of Greenwich.
        /// </summary>
        public double Longitude { get; }

        /// <returns>
        /// The place at the position, or null when there is none. None is
        /// taken to be at exactly 0, 0, out in the Atlantic, which is what a
        /// device writes when it does not know where it is.
        /// </returns>
        public static Place? TryCreate(double latitude, double longitude)
        {
            // Asked this way around, so that what is not a number is refused.
            var isOnEarth = Math.Abs(latitude) <= MaxLatitude && Math.Abs(longitude) <= MaxLongitude;

            if (!isOnEarth)
            {
                return null;
            }

            var place = new Place(Math.Round(latitude, DecimalPlaces), Math.Round(longitude, DecimalPlaces));

            return place is { Latitude: 0, Longitude: 0 } ? null : place;
        }
    }
}
