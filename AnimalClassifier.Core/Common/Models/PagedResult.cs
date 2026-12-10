namespace AnimalClassifier.Core.Common.Models
{
    /// <summary>
    /// One page of a longer list, and what a client needs to page through the
    /// rest of it.
    /// </summary>
    public class PagedResult<T>
    {
        public required IReadOnlyList<T> Items { get; init; }

        /// <summary>
        /// Which page this is, counted from 1.
        /// </summary>
        public required int Page { get; init; }

        public required int PageSize { get; init; }

        /// <summary>
        /// How many items the whole list holds.
        /// </summary>
        public required int TotalCount { get; init; }

        /// <summary>
        /// The same page, with each of its items made into another.
        /// </summary>
        public PagedResult<TResult> Map<TResult>(Func<T, TResult> map) =>
            new()
            {
                Items = Items.Select(map).ToList(),
                Page = Page,
                PageSize = PageSize,
                TotalCount = TotalCount
            };
    }
}
