using Hangfire.Common;
using Hangfire.Server;

namespace Snow.Sample.Web;

/// <summary>
/// 示例 Hangfire 全局过滤器: 在任务执行前后输出任务标识与异常信息。
/// </summary>
public sealed class TraceJobFilter : JobFilterAttribute, IServerFilter
{
    /// <summary>
    /// 构造过滤器并指定执行顺序。
    /// </summary>
    public TraceJobFilter()
    {
        Order = 1;
    }

    /// <inheritdoc />
    public void OnPerforming(PerformingContext filterContext)
    {
        Console.WriteLine(
            $"[Hangfire] 开始 {filterContext.BackgroundJob.Id} " +
            $"{filterContext.BackgroundJob.Job.Type.Name}.{filterContext.BackgroundJob.Job.Method.Name}");
    }

    /// <inheritdoc />
    public void OnPerformed(PerformedContext filterContext)
    {
        Console.WriteLine(
            $"[Hangfire] 结束 {filterContext.BackgroundJob.Id}, " +
            $"异常={filterContext.Exception?.Message ?? "无"}");
    }
}
