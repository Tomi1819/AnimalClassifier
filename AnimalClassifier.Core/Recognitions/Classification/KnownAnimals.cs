namespace AnimalClassifier.Core.Recognitions.Classification
{
    /// <summary>
    /// The animals a model knows, which are the animals it was trained on. A
    /// name is matched to one of them whatever its case, as the database's
    /// collation matches names, so that "cat" is the model's "Cat".
    /// </summary>
    public sealed class KnownAnimals
    {
        // Each animal by its name in any case, to the name as the model writes it.
        private readonly Dictionary<string, string> byName;

        /// <param name="names">The animals as the model writes them, in any order.</param>
        public KnownAnimals(IEnumerable<string> names)
        {
            Names = names
                .DistinctBy(name => name, StringComparer.OrdinalIgnoreCase)
                .Order(StringComparer.OrdinalIgnoreCase)
                .ToList();
            byName = Names.ToDictionary(name => name, StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Each animal once, as the model writes it, in alphabetical order.
        /// </summary>
        public IReadOnlyList<string> Names { get; }

        public int Count => Names.Count;

        /// <returns>
        /// The animal as the model writes it, whatever the case it is named in;
        /// null for one the model does not know, and for none.
        /// </returns>
        public string? Find(string? name) =>
            name is not null && byName.TryGetValue(name, out var known) ? known : null;
    }
}
