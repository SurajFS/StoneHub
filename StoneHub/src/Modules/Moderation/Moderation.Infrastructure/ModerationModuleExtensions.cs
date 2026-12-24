using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moderation.Application;
using Moderation.Domain;
using Moderation.Infrastructure.Persistence;
using SharedKernel;
using SharedKernel.Infrastructure;

namespace Moderation.Infrastructure;

public static class ModerationModuleExtensions
{
    public static IServiceCollection AddModerationModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDomainEventDispatch();
        services.AddDbContext<ModerationDbContext>((sp, options) =>
            options
                .UseNpgsql(
                    configuration.GetConnectionString("StoneHub"),
                    npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory", "moderation"))
                .AddInterceptors(sp.GetRequiredService<DomainEventDispatchInterceptor>()));

        services.AddScoped<IUserBlockRepository, UserBlockRepository>();
        services.AddScoped<IReportRepository, ReportRepository>();
        services.AddScoped<IReportQueryService, ReportQueryService>();
        services.AddScoped<IBlockList, BlockList>();
        services.AddScoped<IUserDataEraser, ModerationUserDataEraser>();

        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(IReportQueryService).Assembly));
        services.AddValidatorsFromAssembly(typeof(IReportQueryService).Assembly);

        return services;
    }
}
