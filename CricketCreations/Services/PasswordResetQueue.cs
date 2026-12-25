using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;

namespace CricketCreations.Services
{
    public class PasswordResetQueue
    {
        private readonly Channel<string> _queue = Channel.CreateBounded<string>(new BoundedChannelOptions(256)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = true,
        });

        public bool TryEnqueue(string emailAddress)
        {
            return _queue.Writer.TryWrite(emailAddress);
        }

        public ValueTask<string> DequeueAsync(CancellationToken cancellationToken)
        {
            return _queue.Reader.ReadAsync(cancellationToken);
        }
    }
}
