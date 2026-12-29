using InvoiceApi.Audit.Model;
using InvoiceApi.Audit.Services;
using InvoiceApi.Data;
using InvoiceApi.Services;
using InvoiceApi.Tests.Fakes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace InvoiceApi.Tests.Integration
{
    public class InvoiceApiFactory : WebApplicationFactory<Startup>
    {
        private readonly string _databaseName = Guid.NewGuid().ToString();

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.ConfigureAppConfiguration((context, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string>
                {
                    ["JwtSettings:SecretKey"] = "TestSuperSecretKeyForJwtSigning123456",
                    ["JwtSettings:Issuer"] = "InvoiceApiTest",
                    ["JwtSettings:Audience"] = "InvoiceApiClientTest",
                    ["JwtSettings:ExpiryMinutes"] = "60"
                });
            });

            builder.ConfigureServices(services =>
            {
                services.RemoveAll(typeof(AppDbContext));
                services.RemoveAll(typeof(DbContextOptions<AppDbContext>));

                var efConfigDescriptors = services
                    .Where(d => d.ServiceType.IsGenericType
                        && d.ServiceType.GetGenericTypeDefinition().Name == "IDbContextOptionsConfiguration`1")
                    .ToList();

                foreach (var descriptor in efConfigDescriptors)
                    services.Remove(descriptor);

                services.AddDbContext<AppDbContext>(options =>
                    options.UseInMemoryDatabase(_databaseName));

                services.RemoveAll<IInvoiceAuditService>();
                services.AddScoped<IInvoiceAuditService, FakeAuditService>();

                services.RemoveAll<ICacheService>();
                services.AddScoped<ICacheService, FakeCacheService>();
            });
        }

        private class FakeAuditService : IInvoiceAuditService
        {
            public Task CreateAsync(InvoiceAuditEvent auditEvent) => Task.CompletedTask;
        }
    }
}