using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;

namespace CricketCreations.Services
{
    /// <summary>
    /// Represent the PasswordResetQueue class.
    /// </summary>
    public class PasswordResetQueue
    {
        private readonly Channel<string> _queue = Channel.CreateBounded<string>(new BoundedChannelOptions(256)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = true,
        });

        /// <summary>
        /// Attempts to enqueue an email address for password reset processing.
        /// </summary>
        /// <param name="emailAddress">The email address to enqueue.</param>
        /// <returns><see langword="true"/> if the address was enqueued; otherwise, <see langword="false"/>.</returns>
        public bool TryEnqueue(string emailAddress)
        {
            return _queue.Writer.TryWrite(emailAddress);
        }

        /// <summary>
        /// Reads the next email address from the queue.
        /// </summary>
        /// <param name="cancellationToken">A token that cancels the read.</param>
        /// <returns>The next email address in the queue.</returns>
        public ValueTask<string> DequeueAsync(CancellationToken cancellationToken)
        {
            return _queue.Reader.ReadAsync(cancellationToken);
        }
    }
}
