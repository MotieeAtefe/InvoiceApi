using InvoiceApi.Audit.Model;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace InvoiceApi.Audit.Services
{
    public class AuditBackgroundService : BackgroundService
    {
        private readonly IAuditEventQueue _queue;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<AuditBackgroundService> _logger;

        public AuditBackgroundService(
            IAuditEventQueue queue,
            IServiceScopeFactory scopeFactory,
            ILogger<AuditBackgroundService> logger)
        {
            _queue = queue;
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                InvoiceAuditEvent auditEvent;

                try
                {
                    auditEvent = await _queue.DequeueAsync(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }

                await ProcessEventAsync(auditEvent, stoppingToken);
            }
        }

        private async Task ProcessEventAsync(InvoiceAuditEvent auditEvent, CancellationToken stoppingToken)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var auditService = scope.ServiceProvider.GetRequiredService<IInvoiceAuditService>();

                await auditService.CreateAsync(auditEvent);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogError(
                    ex,
                    "Background worker failed to persist audit event for invoice {InvoiceId}.",
                    auditEvent.InvoiceId);
            }
        }
    }
}
