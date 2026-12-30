namespace AnimalClassifier.Extensions
{
    using AnimalClassifier.Core.Recognitions.Achievements;
    using AnimalClassifier.Core.Recognitions.Classification;
    using AnimalClassifier.Core.Recognitions.Collection;
    using AnimalClassifier.Core.Recognitions.Feedback;
    using AnimalClassifier.Core.Recognitions.History;
    using AnimalClassifier.Core.Recognitions.Media;
    using AnimalClassifier.Core.Recognitions.Notes;
    using AnimalClassifier.Core.Recognitions.Places;
    using AnimalClassifier.Core.Recognitions.Search;
    using AnimalClassifier.Core.Recognitions.Statistics;
    using AnimalClassifier.Core.Recognitions.Training;
    using AnimalClassifier.Core.Recognitions.Uploads;
    using AnimalClassifier.Infrastructure.Classification;
    using AnimalClassifier.Infrastructure.Classification.Models;
    using AnimalClassifier.Infrastructure.Imaging;
    using Microsoft.Extensions.ML;

    /// <summary>
    /// Recognising animals in what users upload, and everything read back from
    /// those recognitions: a user's history, the feedback they give on it, where
    /// they found the animals, their notes, the search, the statistics, the
    /// collection and the achievements, and the review of that feedback for
    /// training.
    /// </summary>
    public static class RecognitionsServiceCollectionExtension
    {
        public static IServiceCollection AddApplicationRecognitions(this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
        {
            services.AddScoped<IMediaLinkService, MediaLinkService>();
            services.AddScoped<IUploadService, UploadService>();
            services.AddScoped<IUploadClassifier, UploadClassifier>();
            services.AddScoped<IRecognitionHistoryService, RecognitionHistoryService>();
            services.AddScoped<IFeedbackService, FeedbackService>();
            services.AddScoped<IPlaceService, PlaceService>();
            services.AddScoped<INoteService, NoteService>();
            services.AddScoped<IStatisticsService, StatisticsService>();
            services.AddScoped<IAnimalSearchService, AnimalSearchService>();
            services.AddScoped<IAnimalCollectionService, AnimalCollectionService>();
            services.AddSettings<CollectionSettings>();
            services.AddScoped<IAchievementService, AchievementService>();
            services.AddScoped<IFeedbackReviewService, FeedbackReviewService>();
            services.AddScoped<IFeedbackSummaryService, FeedbackSummaryService>();
            services.AddScoped<ITrainingDataExporter, TrainingDataExporter>();

            // All three are safe to share: the classifier takes an engine from
            // the pool for each image, and the sanitizer and the sampler keep
            // nothing between uploads.
            services.AddSingleton<IImageClassifier, MLImageClassifier>();
            services.AddSingleton<IImageSanitizer, ImageSanitizer>();
            services.AddSingleton<IVideoFrameSampler, VideoFrameSampler>();

            // Kept for as long as the app runs, since it is what counts the
            // uploads at work.
            services.AddSettings<ClassificationLimitSettings>();
            services.AddSingleton<IClassificationLimiter, ClassificationLimiter>();

            // The pool is built from the model's path, so the settings are read
            // here rather than once the app starts.
            var modelSettings = configuration.GetValidatedSettings<MLModelSettings>();

            // Relative to the content root, as the uploads are, rather than to
            // whichever folder the app happened to be started from.
            services.AddPredictionEnginePool<ImageData, ImagePrediction>()
                .FromFile(Path.GetFullPath(modelSettings.Path, environment.ContentRootPath));

            return services;
        }
    }
}
