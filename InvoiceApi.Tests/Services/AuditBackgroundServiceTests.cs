using InvoiceApi.Audit.Model;
using InvoiceApi.Audit.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace InvoiceApi.Tests.Services
{
    public class AuditBackgroundServiceTests
    {
        private class RecordingAuditService : IInvoiceAuditService
        {
            private readonly ConcurrentQueue<InvoiceAuditEvent> _received;
            private readonly Func<InvoiceAuditEvent, bool> _shouldFail;

            public RecordingAuditService(
                ConcurrentQueue<InvoiceAuditEvent> received,
                Func<InvoiceAuditEvent, bool> shouldFail = null)
            {
                _received = received;
                _shouldFail = shouldFail;
            }

            public Task CreateAsync(InvoiceAuditEvent auditEvent)
            {
                if (_shouldFail != null && _shouldFail(auditEvent))
                {
                    throw new InvalidOperationException("Simulated MongoDB failure");
                }

                _received.Enqueue(auditEvent);
                return Task.CompletedTask;
            }
        }

        private static async Task<bool> WaitUntilAsync(Func<bool> condition, TimeSpan timeout)
        {
            var deadline = DateTime.UtcNow + timeout;
            while (DateTime.UtcNow < deadline)
            {
                if (condition())
                    return true;

                await Task.Delay(50);
            }

            return condition();
        }

        [Fact]
        public async Task ExecuteAsync_PersistsEnqueuedEventsInBackgroundScope()
        {
            var queue = new AuditEventQueue();
            var persisted = new ConcurrentQueue<InvoiceAuditEvent>();

            var services = new ServiceCollection();
            services.AddSingleton<IInvoiceAuditService>(_ => new RecordingAuditService(persisted));
            using var provider = services.BuildServiceProvider();

            var worker = new AuditBackgroundService(
                queue,
                provider.GetRequiredService<IServiceScopeFactory>(),
                NullLogger<AuditBackgroundService>.Instance);

            await worker.StartAsync(CancellationToken.None);

            try
            {
                await queue.EnqueueAsync(new InvoiceAuditEvent { InvoiceId = 101, UserId = 7 });

                var completed = await WaitUntilAsync(() => persisted.Count == 1, TimeSpan.FromSeconds(5));

                Assert.True(completed, "Background worker did not persist the queued audit event in time.");
                Assert.Equal(101, persisted.ToArray()[0].InvoiceId);
                Assert.Equal(7, persisted.ToArray()[0].UserId);
            }
            finally
            {
                await worker.StopAsync(CancellationToken.None);
            }
        }

        [Fact]
        public async Task ExecuteAsync_ContinuesProcessingAfterAPersistFailure()
        {
            var queue = new AuditEventQueue();
            var persisted = new ConcurrentQueue<InvoiceAuditEvent>();

            var services = new ServiceCollection();
            services.AddScoped<IInvoiceAuditService>(_ =>
                new RecordingAuditService(persisted, e => e.InvoiceId == 1));
            using var provider = services.BuildServiceProvider();

            var worker = new AuditBackgroundService(
                queue,
                provider.GetRequiredService<IServiceScopeFactory>(),
                NullLogger<AuditBackgroundService>.Instance);

            await worker.StartAsync(CancellationToken.None);

            try
            {
                await queue.EnqueueAsync(new InvoiceAuditEvent { InvoiceId = 1 });
                await queue.EnqueueAsync(new InvoiceAuditEvent { InvoiceId = 2 });

                var completed = await WaitUntilAsync(() => persisted.Count == 1, TimeSpan.FromSeconds(5));

                Assert.True(completed, "Background worker stopped after an exception instead of continuing.");
                Assert.Equal(2, persisted.ToArray()[0].InvoiceId);
            }
            finally
            {
                await worker.StopAsync(CancellationToken.None);
            }
        }
    }
}
