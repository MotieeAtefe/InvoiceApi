using InvoiceApi.Audit.Model;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;

namespace InvoiceApi.Audit.Services
{
    public class AuditEventQueue : IAuditEventQueue
    {
        private readonly Channel<InvoiceAuditEvent> _channel;

        public AuditEventQueue(int capacity = 1000)
        {
            var options = new BoundedChannelOptions(capacity)
            {
                FullMode = BoundedChannelFullMode.Wait,
                SingleReader = true,
                SingleWriter = false
            };

            _channel = Channel.CreateBounded<InvoiceAuditEvent>(options);
        }

        public ValueTask EnqueueAsync(InvoiceAuditEvent auditEvent, CancellationToken cancellationToken = default)
        {
            return _channel.Writer.WriteAsync(auditEvent, cancellationToken);
        }

        public ValueTask<InvoiceAuditEvent> DequeueAsync(CancellationToken cancellationToken)
        {
            return _channel.Reader.ReadAsync(cancellationToken);
        }
    }
}
