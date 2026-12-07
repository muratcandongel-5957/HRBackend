using HR.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace HR.Infrastructure.Health;

public sealed class DatabaseHealthCheck(HRDbContext db) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        // Sadece bağlantıyı değil, migration ile oluşturulmuş tabloyu da kontrol et.
        _ = await db.ReceivedMessages.AsNoTracking().Take(1).ToListAsync(cancellationToken);
        return HealthCheckResult.Healthy();
    }
}
