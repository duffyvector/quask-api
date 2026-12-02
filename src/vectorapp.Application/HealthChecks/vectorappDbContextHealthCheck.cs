using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using vectorapp.EntityFrameworkCore;

namespace vectorapp.HealthChecks;

public class vectorappDbContextHealthCheck : IHealthCheck
{
    private readonly DatabaseCheckHelper _checkHelper;

    public vectorappDbContextHealthCheck(DatabaseCheckHelper checkHelper)
    {
        _checkHelper = checkHelper;
    }

    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = new CancellationToken())
    {
        if (_checkHelper.Exist("db"))
        {
            return Task.FromResult(HealthCheckResult.Healthy("vectorappDbContext connected to database."));
        }

        return Task.FromResult(HealthCheckResult.Unhealthy("vectorappDbContext could not connect to database"));
    }
}
