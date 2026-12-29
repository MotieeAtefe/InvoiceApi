using InvoiceApi.Audit.Model;
using System.Threading;
using System.Threading.Tasks;

namespace InvoiceApi.Audit.Services
{
    public interface IAuditEventQueue
    {
        ValueTask EnqueueAsync(InvoiceAuditEvent auditEvent, CancellationToken cancellationToken = default);

        ValueTask<InvoiceAuditEvent> DequeueAsync(CancellationToken cancellationToken);
    }
}
