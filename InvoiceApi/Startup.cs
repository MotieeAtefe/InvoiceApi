using InvoiceApi.Audit;
using InvoiceApi.Audit.Services;
using InvoiceApi.Data;
using InvoiceApi.Middleware;
using InvoiceApi.Security;
using InvoiceApi.Services;
using InvoiceApi.Settings;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using MongoDB.Driver;
using System.Text;
using StackExchange.Redis;

namespace InvoiceApi
{
    public class Startup
    {
        public Startup(IConfiguration configuration)
        {
            Configuration = configuration;
        }

        public IConfiguration Configuration { get; }

        public void ConfigureServices(IServiceCollection services)
        {
            services.AddDbContext<AppDbContext>(options =>
                options.UseSqlServer(
                    Configuration.GetConnectionString("DefaultConnection")));

            services.AddScoped<IProductService, ProductService>();
            services.AddScoped<IInvoiceService, InvoiceService>();
            services.AddScoped<IPasswordHasher, BCryptPasswordHasher>();
            services.AddScoped<IAuthService, AuthService>();
            services.AddScoped<ITokenService, TokenService>();

            services.AddHttpContextAccessor();
            services.AddScoped<ICurrentUser, CurrentUser>();

            services.AddScoped<IInvoiceAuditService, InvoiceAuditService>();

            services.AddSingleton<IMongoClient>(serviceProvider =>
            {
                var settings = serviceProvider
                    .GetRequiredService<IOptions<MongoSettings>>()
                    .Value;

                return new MongoClient(settings.ConnectionString);
            });

            services.AddSingleton<IConnectionMultiplexer>(serviceProvider =>
            {
                var settings = serviceProvider
                    .GetRequiredService<IOptions<RedisSettings>>()
                    .Value;

                return ConnectionMultiplexer.Connect(settings.ConnectionString);
            });



            services.Configure<MongoSettings>(
                Configuration.GetSection("MongoSettings"));

            services.Configure<JwtSettings>(
                Configuration.GetSection(JwtSettings.SectionName));

            services.Configure<RedisSettings>(
                Configuration.GetSection("RedisSettings"));

            var bytesOutput = Encoding.UTF8.GetBytes(
                Configuration["JwtSettings:SecretKey"]);

            var secret = new SymmetricSecurityKey(bytesOutput);

            services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(jwtOptions =>
                {
                    jwtOptions.TokenValidationParameters =
                        new TokenValidationParameters
                        {
                            ValidateAudience = true,
                            ValidAudience = Configuration["JwtSettings:Audience"],
                            ValidateIssuer = true,
                            ValidIssuer = Configuration["JwtSettings:Issuer"],
                            ValidateIssuerSigningKey = true,
                            ValidateLifetime = true,
                            IssuerSigningKey = secret
                        };
                });

            services.AddSwaggerGen(options =>
            {
                options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Name = "Authorization",
                    Type = SecuritySchemeType.Http,
                    Scheme = "Bearer",
                    BearerFormat = "JWT",
                    In = ParameterLocation.Header,
                    Description = "Enter JWT Bearer token"
                });

                options.AddSecurityRequirement(new OpenApiSecurityRequirement
                {
                    {
                        new OpenApiSecurityScheme
                        {
                            Reference = new OpenApiReference
                            {
                                Type = ReferenceType.SecurityScheme,
                                Id = "Bearer"
                            }
                        },
                        new string[] { }
                    }
                });
            });

            services.AddControllers();
        }

        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
            app.UseExceptionMiddleware();

            if (env.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            app.UseHttpsRedirection();

            app.UseRouting();

            app.UseAuthentication();

            app.UseAuthorization();

            app.UseEndpoints(endpoints =>
            {
                endpoints.MapControllers();
            });
        }
    }
}