using InvoiceApi.Data;
using InvoiceApi.Dtos;
using InvoiceApi.Models;
using InvoiceApi.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Xunit;

namespace InvoiceApi.Tests.Integration
{
    public class InvoiceApiIntegrationTests : IClassFixture<InvoiceApiFactory>
    {
        private readonly InvoiceApiFactory _factory;
        private readonly HttpClient _client;

        public InvoiceApiIntegrationTests(InvoiceApiFactory factory)
        {
            _factory = factory;
            _client = factory.CreateClient();
        }

        private string CreateToken(int userId)
        {
            using var scope = _factory.Services.CreateScope();
            var tokenService = scope.ServiceProvider.GetRequiredService<ITokenService>();
            return tokenService.GenerateToken("user" + userId, userId);
        }

        private void SetBearerToken(int userId)
        {
            var token = CreateToken(userId);
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        [Fact]
        public async Task GetAll_WithoutToken_Returns401Unauthorized()
        {
            _client.DefaultRequestHeaders.Authorization = null;

            var response = await _client.GetAsync("/api/invoice");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task CreateInvoice_WithValidToken_Returns200AndSavesInDatabase()
        {
            using (var scope = _factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                db.Products.Add(new Product { Id = 101, Name = "Book", Price = 50m });
                await db.SaveChangesAsync();
            }

            SetBearerToken(userId: 1);

            var dto = new CreateInvoiceDto
            {
                CustomerName = "IntegrationUser",
                Items = new List<CreateInvoiceItemDto>
                {
                    new CreateInvoiceItemDto { ProductId = 101, Quantity = 2 }
                }
            };

            var content = new StringContent(JsonSerializer.Serialize(dto), Encoding.UTF8, "application/json");

            var response = await _client.PostAsync("/api/invoice", content);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            using (var scope = _factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var saved = await db.Invoices.FirstOrDefaultAsync(i => i.CustomerName == "IntegrationUser");

                Assert.NotNull(saved);
                Assert.Equal(100m, saved!.TotalAmount);
                Assert.Equal(1, saved.UserId);
            }
        }

        [Fact]
        public async Task CreateInvoice_WithNonExistingProduct_Returns400ProblemDetails()
        {
            SetBearerToken(userId: 1);

            var dto = new CreateInvoiceDto
            {
                CustomerName = "InvalidProductTest",
                Items = new List<CreateInvoiceItemDto>
                {
                    new CreateInvoiceItemDto { ProductId = 99999, Quantity = 1 }
                }
            };

            var content = new StringContent(JsonSerializer.Serialize(dto), Encoding.UTF8, "application/json");

            var response = await _client.PostAsync("/api/invoice", content);
            var body = await response.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
            Assert.Contains("not found", body);
        }

        [Fact]
        public async Task GetById_WhenInvoiceBelongsToAnotherUser_Returns404NotFound()
        {
            int invoiceId;
            using (var scope = _factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var invoice = new Invoice
                {
                    CustomerName = "AnotherOwner",
                    Date = DateTime.UtcNow,
                    TotalAmount = 20m,
                    UserId = 2
                };
                db.Invoices.Add(invoice);
                await db.SaveChangesAsync();
                invoiceId = invoice.Id;
            }

            SetBearerToken(userId: 1);

            var response = await _client.GetAsync($"/api/invoice/{invoiceId}");

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }
    }
}
