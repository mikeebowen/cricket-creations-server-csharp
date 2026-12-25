using System.Collections.Generic;
using System.Threading.Tasks;

namespace CricketCreations.Interfaces
{
    /// <summary>
    /// Represent the IApiService interface.
    /// </summary>
    public interface IApiService<T>
    {
        /// <summary>
        /// Retrieves an item by its identifier.
        /// </summary>
        /// <param name="id">The identifier of the item.</param>
        /// <returns>The matching item, if found.</returns>
        public abstract Task<T> Read(int id);

        /// <summary>
        /// Retrieves a page of items.
        /// </summary>
        /// <param name="page">The one-based page number.</param>
        /// <param name="count">The maximum number of items to return.</param>
        /// <returns>The requested page of items.</returns>
        public abstract Task<List<T>> Read(int page, int count);

        /// <summary>
        /// Retrieves a page of items associated with a user.
        /// </summary>
        /// <param name="page">The one-based page number.</param>
        /// <param name="count">The maximum number of items to return.</param>
        /// <param name="userId">The identifier of the user.</param>
        /// <returns>The requested page of the user's items.</returns>
        public abstract Task<List<T>> Read(int page, int count, int userId);

        /// <summary>
        /// Updates an item for a user.
        /// </summary>
        /// <param name="t">The item to update.</param>
        /// <param name="userId">The identifier of the user.</param>
        /// <returns>The updated item, if the update succeeds.</returns>
        public abstract Task<T> Update(T t, int userId);

        /// <summary>
        /// Creates an item for a user.
        /// </summary>
        /// <param name="t">The item to create.</param>
        /// <param name="userId">The identifier of the user.</param>
        /// <returns>The created item.</returns>
        public abstract Task<T> Create(T t, int userId);

        /// <summary>
        /// Deletes an item by its identifier.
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
        /// Gets the number of items associated with a user.
        /// </summary>
        /// <param name="id">The identifier of the user.</param>
        /// <returns>The number of items associated with the user.</returns>
        public abstract Task<int> GetCount(int id);
    }
}
