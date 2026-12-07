using HR.Infrastructure.Health;
using HR.Infrastructure.Messaging;
using HR.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace HR.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("MainDatabase")
            ?? throw new InvalidOperationException("ConnectionStrings:MainDatabase ayarı gerekli.");

        services.AddDbContext<HRDbContext>(options => options.UseSqlServer(connectionString,
            sql => sql.EnableRetryOnFailure(5)));
        services.AddOptions<KafkaOptions>()
            .Bind(configuration.GetSection(KafkaOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton<ProbePublisher>();
        services.AddHostedService<ProbeConsumer>();
        services.AddHealthChecks()
            .AddCheck<DatabaseHealthCheck>("mssql", tags: ["ready"])
            .AddCheck<KafkaHealthCheck>("kafka", tags: ["ready"]);

        return services;
    }
}
