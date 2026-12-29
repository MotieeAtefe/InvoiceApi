using InvoiceApi.Audit.Model;
using InvoiceApi.Audit.Services;
using InvoiceApi.Data;
using InvoiceApi.Dtos;
using InvoiceApi.Exceptions;
using InvoiceApi.Models;
using InvoiceApi.Services;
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

            var service = new InvoiceService(db, currentUserMock.Object, auditMock.Object);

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

            var service = new InvoiceService(db, currentUserMock.Object, auditMock.Object);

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

            var service = new InvoiceService(db, currentUserMock.Object, auditMock.Object);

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
    }
}
