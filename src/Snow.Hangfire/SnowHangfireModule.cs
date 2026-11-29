using System;
using global::Hangfire;
using Microsoft.Extensions.DependencyInjection;
using Snow.Modularity;

namespace Snow.Hangfire;

/// <summary>
/// Hangfire 集成模块: 登记 Hangfire(含框架统一的默认设置)、启动服务端, 并用 Hangfire 实现替换入队与调度入口
/// <para>模块做三件事: 统一执行宿主用 <c>PreConfigure&lt;IGlobalConfiguration&gt;(...)</c> 登记的 Hangfire 配置,
/// 启动 Hangfire 服务端并执行宿主用 <c>PreConfigure&lt;BackgroundJobServerOptions&gt;(...)</c> 登记的服务端参数,
/// 以及用 Hangfire 实现替换入队与调度入口。兼容级别、序列化器与存储归宿主:
/// 在启动模块的 <c>ConfigureServices</c> 里登记即可, 模块不预设任何 Hangfire 配置(与 ABP 的
/// <c>AbpHangfireModule</c> 同一套路)。</para>
/// <para>服务端由模块启动, 队列、心跳、WorkerCount 通过 <c>PreConfigure&lt;BackgroundJobServerOptions&gt;(...)</c> 登记。</para>
/// <para>存储提供程序(Hangfire.SqlServer / Hangfire.PostgreSql / Hangfire.Storage.SQLite 等)由宿主自己引, 本包不绑定任何一种库。</para>
/// <para>入队直接用 lambda, 面板里显示的是真实的服务与方法。</para>
/// <para>仪表盘中间件由宿主自己挂: 在启动模块的 OnApplicationInitialization 里调
/// <c>context.GetApplicationBuilder().UseSnowHangfireDashboard()</c>, 放在授权之后: 面板是终端分支, 早于授权就对匿名请求可见。</para>
/// <para>非 Web 宿主不挂即可, 后台任务本身不受影响。</para>
/// </summary>
public sealed class SnowHangfireModule : SnowModule
{
    /// <inheritdoc />
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        IServiceCollection services = context.Services;

        // Hangfire 的配置全部由宿主通过 PreConfigure<IGlobalConfiguration> 登记, 模块只统一执行。
        var preActions = services.GetPreConfigureActions<IGlobalConfiguration>();
        services.AddHangfire(configuration =>
        {
            preActions.Configure(configuration);
        });

        // 服务端由模块启动; 队列、心跳、WorkerCount 等参数由宿主通过
        // PreConfigure<BackgroundJobServerOptions>(...) 登记, 模块只统一执行。
        var serverActions = services.GetPreConfigureActions<BackgroundJobServerOptions>();
        services.AddHangfireServer(options =>
        {
            serverActions.Configure(options);
        });

        // 两个入口的替换由实现类上的 [TransientService(ReplaceServices = true)] /
        // [SingletonService(ReplaceServices = true)] 完成, 约定注册会顶掉默认实现, 这里不写替换代码。
    }

}