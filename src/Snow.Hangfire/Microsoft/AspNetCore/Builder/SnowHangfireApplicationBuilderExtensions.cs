using Microsoft.AspNetCore.Builder;
using global::Hangfire;
using global::Hangfire.Dashboard;

namespace Microsoft.AspNetCore.Builder;

/// <summary>
/// 仪表盘中间件: 把 Hangfire 面板挂到管道上
/// <para>由宿主在管道里调用(不调用就不挂), 落点是授权之后、端点之前 —— 面板是终端分支(命中路径自己写完响应),
/// 早于授权挂就对匿名请求可见。</para>
/// </summary>
public static class SnowHangfireApplicationBuilderExtensions
{
    /// <summary>
    /// 挂上 Hangfire 仪表盘(默认路径 /hangfire)
    /// </summary>
    /// <param name="app">应用构建器</param>
    /// <param name="configure">可选: 追加仪表盘配置(标题、授权过滤器等)</param>
    /// <returns>同一个应用构建器, 便于链式调用</returns>
    public static IApplicationBuilder UseSnowHangfireDashboard(this IApplicationBuilder app, Action<DashboardOptions>? configure = null)
    {
        return app.UseSnowHangfireDashboard("/hangfire", configure);
    }

    /// <summary>
    /// 挂上 Hangfire 仪表盘并指定路径
    /// </summary>
    /// <param name="app">应用构建器</param>
    /// <param name="path">仪表盘路径</param>
    /// <param name="configure">可选: 追加仪表盘配置(标题、授权过滤器等)</param>
    /// <returns>同一个应用构建器, 便于链式调用</returns>
    public static IApplicationBuilder UseSnowHangfireDashboard(this IApplicationBuilder app, string path, Action<DashboardOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(app);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        DashboardOptions dashboardOptions = new();
        configure?.Invoke(dashboardOptions);

        return app.UseHangfireDashboard(path, dashboardOptions);
    }
}
