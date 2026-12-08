using Finervo.Application.Common.Interfaces;
using Finervo.Core.Interfaces.Persistence;
using Finervo.Core.Interfaces.Repositories;
using Finervo.Core.Interfaces.Security;
using Finervo.Infrastructure.Authentication;
using Finervo.Infrastructure.Caching;
using Finervo.Infrastructure.Configuration;
using Finervo.Infrastructure.Persistence;
using Finervo.Infrastructure.Persistence.Interceptors;
using Finervo.Infrastructure.Persistence.Repositories;
using Finervo.Infrastructure.Persistence.Security;
using Finervo.Infrastructure.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;
using System.Text;

namespace Finervo.Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration, IWebHostEnvironment environment)
        {

            services
                .AddDatabase(configuration, environment)
                .AddAuthenticationServices(configuration)
                .AddCaching(configuration)
                .AddRepositories()
                .AddServices()
                .AddConfigurationOptions();

            return services;
        }

        private static IServiceCollection AddDatabase(this IServiceCollection services, IConfiguration configuration, IWebHostEnvironment environment)
        {
            var connectionString = configuration.GetConnectionString("Postgres");

            services.AddScoped<PublishDomainEventsInterceptor>();

            services.AddDbContext<ApplicationDbContext>((sp, options) =>
            {
                options
                    .UseNpgsql(connectionString, npgsql =>
                    {
                        // Retry on transient failures
                        npgsql.EnableRetryOnFailure(
                            maxRetryCount: 3,
                            maxRetryDelay: TimeSpan.FromSeconds(10),
                            errorCodesToAdd: null);

                        // Migration assembly
                        npgsql.MigrationsAssembly(
                            typeof(ApplicationDbContext).Assembly.FullName);
                    });

                options.AddInterceptors(
                    sp.GetRequiredService<PublishDomainEventsInterceptor>());

                // Log SQL queries in development
                if (environment.IsDevelopment())
                {
                    options
                        .EnableSensitiveDataLogging()
                        .EnableDetailedErrors();
                }
            });

            return services;
        }

        private static IServiceCollection AddAuthenticationServices(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddOptions<JwtOptions>().BindConfiguration(JwtOptions.SectionName).ValidateOnStart();

            var jwtOptions = configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()!;

            services
                .AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
                })
                .AddJwtBearer(options =>
                {
                    options.TokenValidationParameters = new Microsoft.IdentityModel.Tokens.TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidIssuer = jwtOptions.Issuer,

                        ValidateAudience = true,
                        ValidAudience = jwtOptions.Audience,

                        ValidateIssuerSigningKey = true,
                        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SecretKey)),

                        ValidateLifetime = true,
                        ClockSkew = TimeSpan.Zero   // no grace period on expiry
                    };

                    // Register custom JWT events
                    options.Events = new JwtBearerEvents
                    {
                        OnChallenge = CustomJwtBearerEvents.OnChallenge,
                        OnForbidden = CustomJwtBearerEvents.OnForbidden
                    };
                });

            services.AddAuthorization();
            services.AddHttpContextAccessor();  // Gets the access to the current HTTP request's HttpContext, By default it is available in controllers which inherits ControllerBase

            services.AddScoped<ITokenService, TokenService>();
            services.AddScoped<IPasswordHasher, PasswordHasher>();

            return services;
        }

        private static IServiceCollection AddRepositories(this IServiceCollection services)
        {

            services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
            services.AddScoped<IUserRepository, UserRepository>();
            services.AddScoped<IRoleRepository, RoleRepository>();
            services.AddScoped<IUnitOfWork, UnitOfWork>();

            return services;
        }

        private static IServiceCollection AddServices(this IServiceCollection services)
        {
            services.AddScoped<IRequestContext, RequestContext>();
            services.AddScoped<ICurrentUserService, CurrentUserService>();
            services.AddScoped<IEmailService, EmailService>();
            services.AddScoped<IClientUrlService, ClientUrlService>();

            return services;
        }

        private static IServiceCollection AddConfigurationOptions(this IServiceCollection services)
        {
            services.AddOptions<DefaultSuperAdminOptions>().BindConfiguration(DefaultSuperAdminOptions.SectionName).ValidateOnStart();
            services.AddOptions<SmtpOptions>().BindConfiguration(SmtpOptions.SectionName).ValidateOnStart();
            services.AddOptions<ClientOptions>().BindConfiguration(ClientOptions.SectionName).ValidateOnStart();

            return services;
        }

        private static IServiceCollection AddCaching(this IServiceCollection services, IConfiguration configuration)
        {
            // L2: Redis. HybridCache automatically picks this up.
            services.AddStackExchangeRedisCache(options =>
            {
                options.Configuration = configuration.GetConnectionString("Redis");
                options.InstanceName = "finervo:";  // Prefix for all Redis keys to avoid collisions
            });

            // L1 + L2 coordinator
            services.AddHybridCache(options =>
            {
                options.DefaultEntryOptions = new HybridCacheEntryOptions
                {
                    Expiration = TimeSpan.FromMinutes(5),
                    LocalCacheExpiration = TimeSpan.FromMinutes(1)
                };
            });

            services.AddSingleton<ICacheService, CacheService>();

            return services;
        }
    }
}
