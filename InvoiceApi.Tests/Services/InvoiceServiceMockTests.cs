#nullable enable
using InvoiceApi.Audit.Model;
using InvoiceApi.Audit.Services;
using InvoiceApi.Data;
using InvoiceApi.Dtos;
using InvoiceApi.Exceptions;
using InvoiceApi.Models;
using InvoiceApi.Services;
using InvoiceApi.Tests.Fakes;
using Microsoft.EntityFrameworkCore;
using Moq;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Xunit;

namespace InvoiceApi.Tests.Services
{
    public class InvoiceServiceMockTests
    {
        private static AppDbContext CreateDb()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            return new AppDbContext(options);
        }

        [Fact]
        public async Task CreateAsync_WithValidItems_CallsAuditServiceOnceWithExpectedUser()
        {
            using var db = CreateDb();
            db.Products.Add(new Product { Id = 1, Name = "Pen", Price = 10m });
            await db.SaveChangesAsync();

            var currentUserMock = new Mock<ICurrentUser>();
            currentUserMock.Setup(c => c.GetUserId()).Returns(7);

            var auditMock = new Mock<IInvoiceAuditService>();

            var service = new InvoiceService(db, currentUserMock.Object, auditMock.Object, new FakeCacheService());

            var dto = new CreateInvoiceDto
            {
                CustomerName = "Ali",
                Items = new List<CreateInvoiceItemDto>
                {
                    new CreateInvoiceItemDto { ProductId = 1, Quantity = 3 }
                }
            };

            var id = await service.CreateAsync(dto);

            Assert.True(id > 0);
            auditMock.Verify(
                a => a.CreateAsync(It.Is<InvoiceAuditEvent>(e => e.UserId == 7 && e.InvoiceId == id)),
                Times.Once);
        }

        [Fact]
        public async Task CreateAsync_WithMissingProduct_NeverCallsAuditService()
        {
            using var db = CreateDb();

            var currentUserMock = new Mock<ICurrentUser>();
            currentUserMock.Setup(c => c.GetUserId()).Returns(7);

            var auditMock = new Mock<IInvoiceAuditService>();

            var service = new InvoiceService(db, currentUserMock.Object, auditMock.Object, new FakeCacheService());

            var dto = new CreateInvoiceDto
            {
                CustomerName = "Ali",
                Items = new List<CreateInvoiceItemDto>
                {
                    new CreateInvoiceItemDto { ProductId = 999, Quantity = 1 }
                }
            };

            await Assert.ThrowsAsync<BadRequestException>(() => service.CreateAsync(dto));

            auditMock.Verify(a => a.CreateAsync(It.IsAny<InvoiceAuditEvent>()), Times.Never);
        }

        [Fact]
        public async Task CreateAsync_ReadsUserIdFromCurrentUserClaim()
        {
            using var db = CreateDb();
            db.Products.Add(new Product { Id = 1, Name = "Pen", Price = 10m });
            await db.SaveChangesAsync();

            var currentUserMock = new Mock<ICurrentUser>();
            currentUserMock.Setup(c => c.GetUserId()).Returns(42);

            var auditMock = new Mock<IInvoiceAuditService>();

            var service = new InvoiceService(db, currentUserMock.Object, auditMock.Object, new FakeCacheService());

            var dto = new CreateInvoiceDto
            {
                CustomerName = "Sara",
                Items = new List<CreateInvoiceItemDto>
                {
                    new CreateInvoiceItemDto { ProductId = 1, Quantity = 1 }
                }
            };

            await service.CreateAsync(dto);

            currentUserMock.Verify(c => c.GetUserId(), Times.Once);
            auditMock.Verify(a => a.CreateAsync(It.Is<InvoiceAuditEvent>(e => e.UserId == 42)), Times.Once);
        }

        [Fact]
        public async Task GetAll_WhenCacheHasData_ReturnsCachedWithoutWritingToCache()
        {
            using var db = CreateDb();

            var currentUserMock = new Mock<ICurrentUser>();
            currentUserMock.Setup(c => c.GetUserId()).Returns(7);

            var cacheMock = new Mock<ICacheService>();
            var cachedList = new List<InvoiceDto>
            {
                new InvoiceDto { Id = 99, CustomerName = "FromCache", TotalAmount = 10m }
            };
            cacheMock.Setup(c => c.GetAsync<List<InvoiceDto>>("invoices:user:7"))
                .ReturnsAsync(cachedList);

            var auditMock = new Mock<IInvoiceAuditService>();
            var service = new InvoiceService(db, currentUserMock.Object, auditMock.Object, cacheMock.Object);

            var result = await service.GetAll();

            Assert.Single(result);
            Assert.Equal("FromCache", result[0].CustomerName);
            cacheMock.Verify(
                c => c.SetAsync(It.IsAny<string>(), It.IsAny<List<InvoiceDto>>(), It.IsAny<TimeSpan?>()),
                Times.Never);
        }

        [Fact]
        public async Task GetAll_WhenCacheMiss_ReadsDatabaseAndWritesToCache()
        {
            using var db = CreateDb();
            db.Invoices.Add(new Invoice
            {
                CustomerName = "FromDb",
                Date = DateTime.UtcNow,
                TotalAmount = 25m,
                UserId = 7
            });
            await db.SaveChangesAsync();

            var currentUserMock = new Mock<ICurrentUser>();
            currentUserMock.Setup(c => c.GetUserId()).Returns(7);

            var cacheMock = new Mock<ICacheService>();
            cacheMock.Setup(c => c.GetAsync<List<InvoiceDto>>("invoices:user:7"))
                .ReturnsAsync((List<InvoiceDto>?)null);

            var auditMock = new Mock<IInvoiceAuditService>();
            var service = new InvoiceService(db, currentUserMock.Object, auditMock.Object, cacheMock.Object);

            var result = await service.GetAll();

            Assert.Single(result);
            Assert.Equal("FromDb", result[0].CustomerName);
            cacheMock.Verify(
                c => c.SetAsync("invoices:user:7", It.Is<List<InvoiceDto>>(l => l.Count == 1 && l[0].CustomerName == "FromDb"), It.IsAny<TimeSpan?>()),
                Times.Once);
        }

        [Fact]
        public async Task CreateAsync_WhenSuccessful_RemovesUserListFromCache()
        {
            using var db = CreateDb();
            db.Products.Add(new Product { Id = 1, Name = "Pen", Price = 10m });
            await db.SaveChangesAsync();

            var currentUserMock = new Mock<ICurrentUser>();
            currentUserMock.Setup(c => c.GetUserId()).Returns(7);

            var cacheMock = new Mock<ICacheService>();
            var auditMock = new Mock<IInvoiceAuditService>();

            var service = new InvoiceService(db, currentUserMock.Object, auditMock.Object, cacheMock.Object);

            var dto = new CreateInvoiceDto
            {
                CustomerName = "Ali",
                Items = new List<CreateInvoiceItemDto>
                {
                    new CreateInvoiceItemDto { ProductId = 1, Quantity = 1 }
                }
            };

            await service.CreateAsync(dto);

            cacheMock.Verify(c => c.RemoveAsync("invoices:user:7"), Times.Once);
        }
    }
}
