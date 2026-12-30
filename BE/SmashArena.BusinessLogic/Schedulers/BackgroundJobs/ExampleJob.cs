using SmashArena.DataAccess.Entities;
using SmashArena.Repositories.UoW;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Quartz;

namespace SmashArena.BusinessLogic.Schedulers.BackgroundJobs
{
    // A job runs outside any HTTP request: it opens its own DI scope for scoped
    // services, and UnitOfWork stamps CreatedBy/UpdatedBy as 0 (system).
    [DisallowConcurrentExecution]
    public class ExampleJob(
        ILogger<ExampleJob> logger,
        IServiceScopeFactory scopeFactory) : IJob
    {
        public async Task Execute(IJobExecutionContext context)
        {
            using var scope = scopeFactory.CreateScope();
            var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

            var examples = await unitOfWork.GetRepository<Example>().QueryAll();
            var activeCount = await examples.CountAsync(e => e.IsActive, context.CancellationToken);

            logger.LogInformation("ExampleJob ran at {FireTime}: {ActiveCount} active examples", context.FireTimeUtc, activeCount);
        }
    }
}
