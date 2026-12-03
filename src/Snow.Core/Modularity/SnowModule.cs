using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Snow.Modularity;

/// <summary>
/// 模块基类(对应 ABP 的 AbpModule)。一个模块代表一个可复用的功能单元(通常对应一个程序集)。
/// <para>生命周期只有四个可重写的方法: 服务注册阶段的 <see cref="PreConfigureServices"/> 与 <see cref="ConfigureServices"/>,
/// 容器构建之后的 <see cref="OnApplicationInitialization"/>, 以及应用关停时的 <see cref="OnApplicationShutdown"/>。</para>
/// <para>四个都是同步方法: 需要异步准备(数据库迁移、缓存预热)时在方法内自行等待, 或改用 <c>IHostedService</c>。</para>
/// <para>模块不铺管道: 整条管道由宿主在启动模块的 <c>OnApplicationInitialization</c> 里按行序手写(对齐 ABP 模板)。
/// 能力包要加中间件只提供 <c>UseXxx()</c> 扩展方法, 挂不挂、挂在哪一行由宿主决定。</para>
/// <para>加载顺序由 <see cref="DependsOnAttribute"/> 描述, 加载器负责拓扑排序; 同一阶段内的先后 = 拓扑序。</para>
/// </summary>
public abstract class SnowModule : ISnowModule
{
    private ServiceConfigurationContext? _serviceConfigurationContext;

    /// <summary>
    /// 为 true 时本模块所在程序集不做约定扫描,服务全部由模块自己显式登记
    /// </summary>
    protected internal bool SkipAutoServiceRegistration { get; protected set; }

    /// <summary>
    /// 当前的服务配置上下文,只在服务注册阶段(前 / 中两段)可用
    /// </summary>
    /// <exception cref="SnowInitializationException">在服务注册阶段之外访问</exception>
    [System.Diagnostics.CodeAnalysis.AllowNull]
    protected internal ServiceConfigurationContext ServiceConfigurationContext
    {
        get
        {
            if (_serviceConfigurationContext is null)
            {
                throw new SnowInitializationException(
                    nameof(ServiceConfigurationContext) + " 只在 " + nameof(ConfigureServices) + " 阶段可用。");
            }

            return _serviceConfigurationContext;
        }

        internal set => _serviceConfigurationContext = value;
    }

    /// <summary>
    /// 服务注册前段: 在所有模块的 <see cref="ConfigureServices"/> 之前执行。
    /// <para>适合放"必须在别人注册之前就位"的东西, 例如给宿主或依赖模块预留的占位登记。
    /// 这个阶段不做约定扫描, 写在这里的登记一定排在约定登记之前。</para>
    /// </summary>
    /// <param name="context">服务配置上下文</param>
    public virtual void PreConfigureServices(ServiceConfigurationContext context) { }

    /// <summary>
    /// 服务注册中段: 全部模块的前段跑完之后执行。
    /// <para>约定扫描在这之后统一进行, 所以这里显式登记的服务压得住约定注册;
    /// 拦截器登记动作(<c>services.OnRegistered(...)</c>)也必须在这一段挂上, 扫描时才问得到。</para>
    /// </summary>
    /// <param name="context">服务配置上下文</param>
    public virtual void ConfigureServices(ServiceConfigurationContext context) { }

    /// <summary>
    /// 应用初始化: 容器已构建, HTTP 管道还没展开。
    /// <para>适合订阅事件、预热缓存等需要容器的动作; 要往管道里加中间件也可以在这里写
    /// <c>context.GetApplicationBuilder().UseXxx()</c> —— 这时骨架还没展开, 落点在最外层(链路标识、路由、认证、授权都被它包在里面)。</para>
    /// </summary>
    /// <param name="context">应用初始化上下文</param>
    public virtual void OnApplicationInitialization(ApplicationInitializationContext context) { }

    /// <summary>
    /// 应用关停: Web 宿主在 <c>IHostApplicationLifetime.ApplicationStopping</c> 时触发, 非 Web 宿主调
    /// <c>IServiceProvider.Shutdown()</c> 触发。
    /// <para>适合冲刷缓冲、注销注册、停止自建的后台循环。容器还没释放, 服务仍然可用。</para>
    /// </summary>
    /// <param name="context">应用关停上下文</param>
    public virtual void OnApplicationShutdown(ApplicationShutdownContext context) { }

    /// <summary>
    /// 按配置节绑定选项(对应 ABP 的 AbpModule.Configure)。
    /// <para>节名直接写字面量,不另设常量,与 ABP 一致。</para>
    /// </summary>
    /// <typeparam name="TOptions">选项类型</typeparam>
    /// <param name="configuration">配置(通常是 context.Configuration.GetSection("Xxx"))</param>
    protected void Configure<TOptions>(IConfiguration configuration) where TOptions : class
    {
        ServiceConfigurationContext.Services.Configure<TOptions>(configuration);
    }

    /// <summary>
    /// 用代码给选项赋值(对应 ABP 的 AbpModule.Configure)。
    /// </summary>
    /// <typeparam name="TOptions">选项类型</typeparam>
    /// <param name="configureOptions">配置动作</param>
    protected void Configure<TOptions>(Action<TOptions> configureOptions) where TOptions : class
    {
        ServiceConfigurationContext.Services.Configure(configureOptions);
    }
}