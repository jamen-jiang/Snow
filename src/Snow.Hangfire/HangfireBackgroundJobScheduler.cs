using System;
using System.Linq.Expressions;
using System.Threading.Tasks;
using global::Hangfire;
using global::Hangfire.Common;
using global::Hangfire.States;
using Snow.DependencyInjection;

namespace Snow.Hangfire;

/// <summary>
/// Hangfire 调度实现: 周期任务与一次性任务都直接传 lambda
/// </summary>
[SingletonService(ReplaceServices = true)]
public sealed class HangfireBackgroundJobScheduler : IBackgroundJobScheduler
{
    private readonly IRecurringJobManager _recurringJobManager;

    private readonly IBackgroundJobClient _backgroundJobClient;

    /// <summary>
    /// 构造器
    /// </summary>
    /// <param name="recurringJobManager">周期任务管理器</param>
    /// <param name="backgroundJobClient">入队客户端</param>
    public HangfireBackgroundJobScheduler(
        IRecurringJobManager recurringJobManager,
        IBackgroundJobClient backgroundJobClient)
    {
        _recurringJobManager = recurringJobManager;
        _backgroundJobClient = backgroundJobClient;
    }

    /// <inheritdoc />
    public void ScheduleRecurring<TService>(string id, string cron, Expression<Action<TService>> job, TimeZoneInfo? timeZone = null)
    {
        AddOrUpdate(id, cron, Job.FromExpression(job), timeZone);
    }

    /// <inheritdoc />
    public void ScheduleRecurring<TService>(string id, string cron, Expression<Func<TService, Task>> job, TimeZoneInfo? timeZone = null)
    {
        AddOrUpdate(id, cron, Job.FromExpression(job), timeZone);
    }

    /// <inheritdoc />
    public void DeleteRecurring(string id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);

        _recurringJobManager.RemoveIfExists(id);
    }

    /// <inheritdoc />
    public void TriggerOnce<TService>(Expression<Action<TService>> job)
    {
        _backgroundJobClient.Create(Job.FromExpression(job), new EnqueuedState());
    }

    /// <inheritdoc />
    public void TriggerOnce<TService>(Expression<Func<TService, Task>> job)
    {
        _backgroundJobClient.Create(Job.FromExpression(job), new EnqueuedState());
    }

    private void AddOrUpdate(string id, string cron, Job job, TimeZoneInfo? timeZone)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(cron);

        _recurringJobManager.AddOrUpdate(id, job, cron, new RecurringJobOptions { TimeZone = timeZone ?? TimeZoneInfo.Utc });
    }
}