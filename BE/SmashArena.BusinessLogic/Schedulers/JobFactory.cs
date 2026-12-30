using Microsoft.Extensions.Logging;
using Quartz;
using Quartz.Spi;

namespace SmashArena.BusinessLogic.Schedulers
{
    // Jobs are resolved from the root provider: register them as transient and
    // create a scope inside Execute for scoped services (see ExampleJob).
    public class JobFactory(
        ILogger<JobFactory> logger,
        IServiceProvider serviceProvider) : IJobFactory
    {
        public IJob NewJob(TriggerFiredBundle bundle, IScheduler scheduler)
        {
            var job = serviceProvider.GetService(bundle.JobDetail.JobType);
            return (IJob)job!;
        }

        public void ReturnJob(IJob job)
        {
            logger.LogTrace("Job {jobName} complete!", job.GetType());
        }
    }
}
