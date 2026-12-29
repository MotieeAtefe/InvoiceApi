using InvoiceApi.Audit.Model;
using InvoiceApi.Audit.Services;
using InvoiceApi.Data;
using InvoiceApi.Dtos;
using InvoiceApi.Exceptions;
using InvoiceApi.Models;
using InvoiceApi.Services;
using InvoiceApi.Tests.Fakes;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace InvoiceApi.Tests.Services
{
    public class InvoiceServiceTests
    {
        public class FakeCurrentUser : ICurrentUser
        {
            private readonly int _userId;
            public FakeCurrentUser(int userId)
            {
                _userId = userId;
            }

            public int GetUserId() => _userId;
        }

        private class FakeAuditEventQueue : IAuditEventQueue
        {
            public List<InvoiceAuditEvent> Events { get; } = new List<InvoiceAuditEvent>();

            public ValueTask EnqueueAsync(InvoiceAuditEvent auditEvent, CancellationToken cancellationToken = default)
            {
                Events.Add(auditEvent);
                return ValueTask.CompletedTask;
            }

            public ValueTask<InvoiceAuditEvent> DequeueAsync(CancellationToken cancellationToken)
            {
                throw new NotSupportedException();
            }
        }

        public static AppDbContext CreateDb()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            return new AppDbContext(options);
        }

        [Fact]
        public async Task CreateAsync_WithValidItems_CalculatesTotalAndReturnsId()
        {
            using var db = CreateDb();
            db.Products.Add(new Product { Id = 1, Name = "Pencil", Price = 120 });
            db.Products.Add(new Product { Id = 2, Name = "Book", Price = 10m });
            db.Products.Add(new Product { Id = 3, Name = "Pen", Price = 2.5m });

            await db.SaveChangesAsync();


            var servise = new InvoiceService(db, new FakeCurrentUser(1), new FakeAuditService(), new FakeCacheService());


            var dto = new CreateInvoiceDto()
            {
                CustomerName = "Mahla",
                Items = new List<CreateInvoiceItemDto>
                {
                    new CreateInvoiceItemDto { ProductId = 1, Quantity = 2 },
                    new CreateInvoiceItemDto { ProductId = 2, Quantity = 4 }
                }

            };

            var id = await servise.CreateAsync(dto);

            var saved = await db.Invoices.Include(i => i.Items).FirstAsync(i => i.Id == id);

            Assert.True(id > 0);
            Assert.Equal(280m, saved.TotalAmount);
            Assert.Equal(1, saved.UserId);
            Assert.Equal(2, saved.Items.Count);




        }
        [Fact]
        public async Task CreateAsync_WithNonExistingProduct_ThrowsBadRequestException()
        {
            using var db = CreateDb();
            db.Products.Add(new Product { Id = 1, Name = "Pencil", Price = 120 });
            db.Products.Add(new Product { Id = 2, Name = "Book", Price = 10m });
            db.Products.Add(new Product { Id = 3, Name = "Pen", Price = 2.5m });

            await db.SaveChangesAsync();

            var service = new InvoiceService(db, new FakeCurrentUser(1), new FakeAuditService(), new FakeCacheService());


            var dto = new CreateInvoiceDto()
            {
                CustomerName = "Mahla",
                Items = new List<CreateInvoiceItemDto>
                {
                    new CreateInvoiceItemDto { ProductId = 999, Quantity = 1 }
                }
            };

            await Assert.ThrowsAsync<BadRequestException>(() => service.CreateAsync(dto));
            Assert.Empty(await db.Invoices.ToListAsync());
        }
        [Fact]
        public async Task CreateAsync_WithEmptyItems_ThrowsBadRequestException()
        {
            using var db = CreateDb();

            var service = new InvoiceService(db, new FakeCurrentUser(1), new FakeAuditService(), new FakeCacheService());

            var dto = new CreateInvoiceDto()
            {
                CustomerName = "Mahla",
                Items = new List<CreateInvoiceItemDto>()

            };

            await Assert.ThrowsAsync<BadRequestException>(() => service.CreateAsync(dto));
            Assert.Empty(await db.Invoices.ToListAsync());

        }

        [Fact]
        public async Task GetById_WhenInvoiceBelongsToAnotherUser_ReturnsNull()
        {
            using var db = CreateDb();
            db.Invoices.Add(new Invoice
            {
                CustomerName = "mobina",
                Date = DateTime.UtcNow,
                TotalAmount = 50,
                UserId = 2,
                Items = new List<InvoiceItem>()
            });

            await db.SaveChangesAsync();
            var service = new InvoiceService(db, new FakeCurrentUser(1), new FakeAuditService(), new FakeCacheService());

            Assert.Null(result);
        }


        [Fact]
        public async Task GetAll_ReturnsOnlyCurrentUserInvoices()
        {
            using var db = CreateDb();
            db.Invoices.Add(new Invoice
            {
                CustomerName = "mahdieh",
                Date = DateTime.UtcNow,
                TotalAmount = 20,
                UserId = 1,
                Items = new List<InvoiceItem>()
            });

            db.Invoices.Add(new Invoice
            {
                CustomerName = "fafa",
                Date = DateTime.UtcNow,
                TotalAmount = 10,
                UserId = 2,
                Items = new List<InvoiceItem>()
            });

            await db.SaveChangesAsync();
            var service = new InvoiceService(db, new FakeCurrentUser(1), new FakeAuditService(), new FakeCacheService());

            var result = await service.GetAll();

            Assert.Single(result);
            Assert.Equal("mahdieh", result[0].CustomerName);
            Assert.Equal(1, result[0].Id == 1 ? 1 : 0); 
        }

        [Fact]
        public async Task CreateAsync_WithValidItems_EnqueuesAuditEvent()
        {
            using var db = CreateDb();
            db.Products.Add(new Product { Id = 1, Name = "Pen", Price = 5m });
            await db.SaveChangesAsync();

            var queue = new FakeAuditEventQueue();
            var service = new InvoiceService(db, new FakeCurrentUser(1), queue);

            var dto = new CreateInvoiceDto
            {
                CustomerName = "Mahla",
                Items = new List<CreateInvoiceItemDto>
                {
                    new CreateInvoiceItemDto { ProductId = 1, Quantity = 3 }
                }
            };

            var invoiceId = await service.CreateAsync(dto);

            var auditEvent = Assert.Single(queue.Events);
            Assert.Equal(invoiceId, auditEvent.InvoiceId);
            Assert.Equal(1, auditEvent.UserId);
            Assert.NotEmpty(auditEvent.Changes);
        }
    }
}
