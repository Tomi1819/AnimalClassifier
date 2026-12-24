namespace AnimalClassifier.Core.Recognitions.Places
{
    using AnimalClassifier.Core.Common.Exceptions;
    using AnimalClassifier.Core.Data.Entities;
    using AnimalClassifier.Core.Data.Repositories;
    using AnimalClassifier.Core.Recognitions.Places.Models;
    using static AnimalClassifier.Core.Recognitions.Places.PlaceMessages;
    using static AnimalClassifier.Core.Recognitions.RecognitionMessages;

    public class PlaceService : IPlaceService
    {
        private readonly IRecognitionRepository recognitions;

        public PlaceService(IRecognitionRepository recognitions)
        {
            this.recognitions = recognitions;
        }

        public async Task<PlaceDetails> SetPlaceAsync(string userId, int recognitionId, PlaceRequest request)
        {
            var place = Place.TryCreate(request.Latitude, request.Longitude)
                ?? throw new RequestRefusedException(InvalidPlace);

            await SavePlaceAsync(userId, recognitionId, place);

            return PlaceDetails.From(place);
        }

        public Task RemovePlaceAsync(string userId, int recognitionId) =>
            SavePlaceAsync(userId, recognitionId, place: null);

        private async Task SavePlaceAsync(string userId, int recognitionId, Place? place)
        {
            if (!await recognitions.SetPlaceAsync(userId, recognitionId, place))
            {
                throw new NotFoundException(RecognitionNotFound);
            }
        }
    }
}
