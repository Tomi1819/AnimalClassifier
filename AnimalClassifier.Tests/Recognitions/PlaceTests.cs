namespace AnimalClassifier.Tests.Recognitions
{
    using AnimalClassifier.Core.Data.Entities;

    public class PlaceTests
    {
        [Theory]
        [InlineData(42.6977, 23.3219)]
        [InlineData(-33.8568, 151.2153)]
        [InlineData(90, 180)]
        [InlineData(-90, -180)]
        [InlineData(0, 23.3219)]
        [InlineData(51.4779, 0)]
        public void TryCreate_OnEarth_IsThatPlace(double latitude, double longitude)
        {
            var place = Place.TryCreate(latitude, longitude);

            Assert.NotNull(place);
            Assert.Equal(latitude, place.Latitude);
            Assert.Equal(longitude, place.Longitude);
        }

        [Theory]
        [InlineData(90.000001, 0)]
        [InlineData(-90.000001, 0)]
        [InlineData(0, 180.000001)]
        [InlineData(0, -180.000001)]
        [InlineData(double.NaN, 23.3219)]
        [InlineData(42.6977, double.NaN)]
        [InlineData(double.PositiveInfinity, 23.3219)]
        public void TryCreate_OffTheEarth_IsNoPlace(double latitude, double longitude) =>
            Assert.Null(Place.TryCreate(latitude, longitude));

        // What a device writes when it does not know where it is.
        [Theory]
        [InlineData(0, 0)]
        [InlineData(0.0000001, -0.0000001)]
        public void TryCreate_AtZeroZero_IsNoPlace(double latitude, double longitude) =>
            Assert.Null(Place.TryCreate(latitude, longitude));

        [Fact]
        public void TryCreate_FinerThanAPhoneCanTell_IsRounded()
        {
            var place = Place.TryCreate(42.69771234567, 23.32189876543);

            Assert.Equal(Place.TryCreate(42.697712, 23.321899), place);
        }
    }
}
