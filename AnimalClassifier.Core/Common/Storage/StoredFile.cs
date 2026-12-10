namespace AnimalClassifier.Core.Common.Storage
{
    /// <summary>
    /// An uploaded file, once it has been stored.
    /// </summary>
    public class StoredFile
    {
        /// <summary>
        /// Where the file is on disk, for the server to read.
        /// </summary>
        public required string PhysicalPath { get; init; }

        /// <summary>
        /// The name it was stored under, in its user's folder.
        /// </summary>
        public required string FileName { get; init; }
    }
}
