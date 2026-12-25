using System.Collections.Generic;
using System.Threading.Tasks;

namespace CricketCreationsRepository.Interfaces
{
    public interface IRepository<T>
    {
        /// <summary>
        /// Retrieves all items.
        /// </summary>
        /// <returns>All items.</returns>
        public abstract Task<List<T>> Read();

        /// <summary>
        /// Retrieves a page of items.
        /// </summary>
        /// <param name="page">The one-based page number.</param>
        /// <param name="count">The maximum number of items to return.</param>
        /// <returns>The requested page of items.</returns>
        public abstract Task<List<T>> Read(int page, int count);

        /// <summary>
        /// Retrieves a page of items associated with an identifier.
        /// </summary>
        /// <param name="page">The one-based page number.</param>
        /// <param name="count">The maximum number of items to return.</param>
        /// <param name="id">The identifier to filter by.</param>
        /// <returns>The requested page of matching items.</returns>
        public abstract Task<List<T>> Read(int page, int count, int id);

        /// <summary>
        /// Retrieves an item by its identifier.
        /// </summary>
        /// <param name="id">The identifier of the item.</param>
        /// <returns>The matching item, if found.</returns>
        public abstract Task<T> Read(int id);

        /// <summary>
        /// Updates an item associated with an identifier.
        /// </summary>
        /// <param name="t">The item to update.</param>
        /// <param name="id">The identifier to associate with the update.</param>
        /// <returns>The updated item, if the update succeeds.</returns>
        public abstract Task<T> Update(T t, int id);

        /// <summary>
        /// Marks an item as deleted by its identifier.
        /// </summary>
        /// <param name="id">The identifier of the item.</param>
        /// <returns><see langword="true"/> if the item was deleted; otherwise, <see langword="false"/>.</returns>
        public abstract Task<bool> Delete(int id);

        /// <summary>
        /// Gets the total number of items.
        /// </summary>
        /// <returns>The total number of items.</returns>
        public abstract Task<int> GetCount();

        /// <summary>
        /// Gets the number of items associated with an identifier.
        /// </summary>
        /// <param name="id">The identifier to filter by.</param>
        /// <returns>The number of matching items.</returns>
        public abstract Task<int> GetCount(int id);
    }
}
