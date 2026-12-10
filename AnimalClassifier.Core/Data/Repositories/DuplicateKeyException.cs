namespace AnimalClassifier.Core.Data.Repositories
{
    /// <summary>
    /// A save would have added a row with a key that another row has, as
    /// happens when two requests add the same thing at once. Nothing of the
    /// save was kept, so the work can be read afresh and done again.
    /// </summary>
    public class DuplicateKeyException : Exception
    {
        public DuplicateKeyException(Exception innerException)
            : base("A save would have added a row with a key that another row has.", innerException)
        {
        }
    }
}
