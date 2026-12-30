using Microsoft.Extensions.Logging;
using Quartz;
using Quartz.Spi;

namespace SmashArena.BusinessLogic.Schedulers
{
    public interface IScheduleService
    {
        Task<bool> ScheduleJob<T>(string id, string cronExpression, DateTimeOffset? endAt = null, Dictionary<string, string>? jobData = null, TimeZoneInfo? timeZone = null)
            where T : IJob;

        Task<bool> ScheduleJob<T>(string id, DateTimeOffset startAt, Dictionary<string, string>? jobData = null)
            where T : IJob;

        // Last and next fire time of a scheduled job; null/null when it is not scheduled.
        Task<(DateTimeOffset? LastFiredAt, DateTimeOffset? NextFireAt)> GetTriggerTimes(string id);
    }

    public class ScheduleService(
        ILogger<ScheduleService> logger,
        ISchedulerFactory schedulerFactory,
        IJobFactory jobFactory) : IScheduleService
    {
        // Static so a fire time can be checked without a running scheduler.
        public static ITrigger BuildCronTrigger(string cronExpression, TimeZoneInfo? timeZone, TriggerKey? triggerKey = null, JobKey? jobKey = null, DateTimeOffset? endAt = null)
        {
            var builder = TriggerBuilder.Create();

            if (triggerKey != null)
            {
                builder = builder.WithIdentity(triggerKey);
            }

            if (jobKey != null)
            {
                builder = builder.ForJob(jobKey);
            }

            return builder
                // A fixed past start: the cron expression, not the start time, drives the
                // fires (DateTimeOffset.MinValue overflows Quartz's own arithmetic).
                .StartAt(new DateTimeOffset(2000, 1, 1, 0, 0, 0, TimeSpan.Zero))
                .WithCronSchedule(cronExpression, b =>
                {
                    b.InTimeZone(timeZone ?? TimeZoneInfo.Utc);
                    b.WithMisfireHandlingInstructionFireAndProceed();
                })
                .EndAt(endAt)
                .Build();
        }

        public async Task<bool> ScheduleJob<T>(string id, string cronExpression, DateTimeOffset? endAt = null, Dictionary<string, string>? jobData = null, TimeZoneInfo? timeZone = null)
            where T : IJob
        {
            try
            {
                logger.LogInformation("Scheduling job {id} with cron expression ({cronExpression}): {typeName}",
                    id, cronExpression, typeof(T).Name);

                var scheduler = await schedulerFactory.GetScheduler();
                scheduler.JobFactory = jobFactory;

                var jobKey = new JobKey($"{id}.jobKey");
                var triggerKey = new TriggerKey($"{id}.triggerKey");

                var jobDetailBuilder = JobBuilder.Create<T>()
                    .WithIdentity(jobKey);

                if (jobData != null)
                {
                    foreach (var data in jobData)
                    {
                        jobDetailBuilder.UsingJobData(data.Key, data.Value);
                    }
                }

                var jobDetail = jobDetailBuilder.Build();

                var newTrigger = BuildCronTrigger(cronExpression, timeZone, triggerKey, jobKey, endAt);

                // Schedule only when missing or changed: delete-then-recreate races between
                // cluster nodes and drops the persisted trigger, so a fire missed while all
                // nodes were down would never be made up.
                if (await scheduler.CheckExists(triggerKey))
                {
                    var existingTrigger = await scheduler.GetTrigger(triggerKey);
                    if (existingTrigger is ICronTrigger existingCronTrigger
                        && newTrigger is ICronTrigger newCronTrigger
                        && existingCronTrigger.CronExpressionString == newCronTrigger.CronExpressionString
                        && string.Equals(existingCronTrigger.TimeZone.Id, newCronTrigger.TimeZone.Id, StringComparison.Ordinal))
                    {
                        logger.LogInformation("Trigger unchanged, keeping existing schedule: {id}", id);
                        await scheduler.Start();
                        return true;
                    }
                }

                await scheduler.ScheduleJob(jobDetail, [newTrigger], replace: true);
                await scheduler.Start();

                logger.LogInformation("Scheduling complete for: {id}", id);

                return true;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Schedule job error");
                return false;
            }
        }

        public async Task<bool> ScheduleJob<T>(string id, DateTimeOffset startAt, Dictionary<string, string>? jobData = null)
            where T : IJob
        {
            try
            {
                logger.LogInformation("Scheduling job {id} at {startAt}: {typeName}",
                    id, startAt, typeof(T).Name);

                var scheduler = await schedulerFactory.GetScheduler();
                scheduler.JobFactory = jobFactory;

                var jobKey = new JobKey($"{id}.jobKey");
                var triggerKey = new TriggerKey($"{id}.triggerKey");

                if (await scheduler.CheckExists(jobKey))
                {
                    logger.LogInformation("Delete previous job: {jobKey}", jobKey);
                    await scheduler.DeleteJob(jobKey);
                }

                var jobDetailBuilder = JobBuilder.Create<T>()
                    .WithIdentity(jobKey)
                    .RequestRecovery();

                if (jobData != null)
                {
                    foreach (var data in jobData)
                    {
                        jobDetailBuilder.UsingJobData(data.Key, data.Value);
                    }
                }

                var jobDetail = jobDetailBuilder.Build();

                var trigger = TriggerBuilder.Create()
                    .ForJob(jobDetail)
                    .WithIdentity(triggerKey)
                    .StartAt(startAt)
                    .Build();

                await scheduler.ScheduleJob(jobDetail, trigger);
                await scheduler.Start();

                logger.LogInformation("Scheduling complete for: {id}", id);

                return true;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Schedule job error");
                return false;
            }
        }

        public async Task<(DateTimeOffset? LastFiredAt, DateTimeOffset? NextFireAt)> GetTriggerTimes(string id)
        {
            try
            {
                var scheduler = await schedulerFactory.GetScheduler();
                var triggerKey = new TriggerKey($"{id}.triggerKey");
                var trigger = await scheduler.GetTrigger(triggerKey);

                if (trigger == null)
                {
                    return (null, null);
                }

                return (trigger.GetPreviousFireTimeUtc(), trigger.GetNextFireTimeUtc());
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Get trigger times error");
                return (null, null);
            }
        }
    }
}
