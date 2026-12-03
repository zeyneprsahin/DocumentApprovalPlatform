using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DocumentApproval.Infrastructure.Identity;
using DocumentApproval.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using DocumentApproval.Application.Interfaces;
using DocumentApproval.Infrastructure.Storage;
using DocumentApproval.Infrastructure.Services;
using DocumentApproval.Infrastructure.Messaging;
using DocumentApproval.Infrastructure.Processing;

namespace DocumentApproval.Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            var connectionString =
                configuration.GetConnectionString(
                    "DefaultConnection")
                ?? throw new InvalidOperationException(
                    "Database connection is missing.");

            services.AddDbContext<ApplicationDbContext>(
                options =>
                {
                    options.UseNpgsql(connectionString);
                });

            services.AddIdentityCore<ApplicationUser>(
                options =>
                {
                    options.Password.RequiredLength = 8;
                    options.Password.RequireDigit = true;
                    options.Password.RequireUppercase = true;
                    options.Password.RequireLowercase = true;
                    options.Password.RequireNonAlphanumeric = true;

                    options.User.RequireUniqueEmail = true;

                    options.Lockout.AllowedForNewUsers = true;
                    options.Lockout.MaxFailedAccessAttempts = 5;

                    options.Lockout.DefaultLockoutTimeSpan =
                        TimeSpan.FromMinutes(15);
                })

                .AddRoles<IdentityRole>()
                .AddEntityFrameworkStores<ApplicationDbContext>();

            services.Configure<FileStorageSettings>(
               configuration.GetSection("FileStorage"));

            services.AddSingleton<IFileStorage, LocalFileStorage>();

            services.AddScoped<
                IDocumentAccessService,
                DocumentAccessService>();

            services.Configure<RabbitMqSettings>(
                 configuration.GetSection("RabbitMq"));
 
            services.AddSingleton<
                IMessagePublisher,
                RabbitMqPublisher>();

            services.AddScoped<
                IDocumentProcessor,
                DocumentProcessor>();


            return services;
        }
    }

}
