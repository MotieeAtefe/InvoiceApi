using InvoiceApi.Audit.Model;
using InvoiceApi.Audit.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace InvoiceApi.Tests.Services
{
    public class AuditEventQueueTests
    {
        [Fact]
        public async Task DequeueAsync_ReturnsItemsInFifoOrder()
        {
            var queue = new AuditEventQueue(capacity: 10);
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));

            await queue.EnqueueAsync(new InvoiceAuditEvent { InvoiceId = 1 }, cts.Token);
            await queue.EnqueueAsync(new InvoiceAuditEvent { InvoiceId = 2 }, cts.Token);
            await queue.EnqueueAsync(new InvoiceAuditEvent { InvoiceId = 3 }, cts.Token);

            var first = await queue.DequeueAsync(cts.Token);
            var second = await queue.DequeueAsync(cts.Token);
            var third = await queue.DequeueAsync(cts.Token);

            Assert.Equal(1, first.InvoiceId);
            Assert.Equal(2, second.InvoiceId);
            Assert.Equal(3, third.InvoiceId);
        }

        [Fact]
        public async Task EnqueueAsync_WithConcurrentProducers_DoesNotLoseOrDuplicateItems()
        {
            var queue = new AuditEventQueue(capacity: 2000);
            const int producerCount = 8;
            const int itemsPerProducer = 200;

            var producerTasks = Enumerable.Range(0, producerCount)
                .Select(p => Task.Run(async () =>
                {
                    for (int i = 0; i < itemsPerProducer; i++)
                    {
                        await queue.EnqueueAsync(new InvoiceAuditEvent
                        {
                            InvoiceId = (p * itemsPerProducer) + i
                        });
                    }
                }))
                .ToArray();

            await Task.WhenAll(producerTasks);

            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            var receivedIds = new List<int>();

            for (int i = 0; i < producerCount * itemsPerProducer; i++)
            {
                var item = await queue.DequeueAsync(cts.Token);
                receivedIds.Add(item.InvoiceId);
            }

            Assert.Equal(producerCount * itemsPerProducer, receivedIds.Count);
            Assert.Equal(producerCount * itemsPerProducer, receivedIds.Distinct().Count());
        }

        [Fact]
        public async Task EnqueueAsync_WhenBoundedQueueIsFull_AppliesBackpressureUntilItemIsConsumed()
        {
            var queue = new AuditEventQueue(capacity: 1);
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));

            await queue.EnqueueAsync(new InvoiceAuditEvent { InvoiceId = 1 }, cts.Token);

            var blockedProducer = queue.EnqueueAsync(new InvoiceAuditEvent { InvoiceId = 2 }, cts.Token).AsTask();

            await Task.Delay(100);
            Assert.False(blockedProducer.IsCompleted);

            var first = await queue.DequeueAsync(cts.Token);
            Assert.Equal(1, first.InvoiceId);

            await blockedProducer;

            var second = await queue.DequeueAsync(cts.Token);
            Assert.Equal(2, second.InvoiceId);
        }
    }
}
