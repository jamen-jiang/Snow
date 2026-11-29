using Elsa.Extensions;
using Elsa.Features.Services;
using Microsoft.Extensions.DependencyInjection;
using Snow.Modularity;

namespace Snow.Workflows;

/// <summary>
/// 工作流模块: 只加载 Elsa 引擎的最小内置特性, 其余全部由宿主通过 PreConfigure&lt;IModule&gt; 配置。
/// <para>工作流 HTTP 中间件由宿主自己挂: 在启动模块的 OnApplicationInitialization 里调
/// <c>context.GetApplicationBuilder().UseSnowWorkflows()</c>, 放在授权之后: 它是终端分支, 早于授权就对匿名请求可见。</para>
/// </summary>
public sealed class SnowWorkflowsModule : SnowModule
{
    /// <inheritdoc />
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        IServiceCollection services = context.Services;

        var preActions = services.GetPreConfigureActions<IModule>();

        services.AddElsa(elsa =>
        {
            elsa.UseExpressions(_ => { });
            elsa.UseJavaScript((global::Elsa.Expressions.JavaScript.Features.JavaScriptFeature _) => { });
            elsa.UseMemoryCache(_ => { });

            elsa.UseWorkflowManagement(management =>
            {
                management.UseCache(_ => { });
            });

            elsa.UseWorkflowRuntime(runtime =>
            {
                runtime.UseCache(_ => { });
                runtime.UseDefaultRuntime(_ => { });
            });

            preActions.Configure(elsa);
        });
    }
}
