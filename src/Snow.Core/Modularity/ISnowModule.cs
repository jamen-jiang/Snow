namespace Snow.Modularity;

/// <summary>
/// 模块接口(对应 ABP 的 <c>IAbpModule</c>): 只声明服务注册中段一个方法
/// <para>判定「这是不是一个模块」只看这个接口 —— 所以启动模块的泛型约束是
/// <c>where TStartupModule : ISnowModule</c>, 不要求继承 <see cref="SnowModule"/>。</para>
/// <para>其余生命周期钩子(服务注册前段、应用初始化、应用关停)只在 <see cref="SnowModule"/> 基类上:
/// 只实现本接口的模块只参与中段。</para>
/// </summary>
public interface ISnowModule
{
    /// <summary>
    /// 服务注册中段
    /// </summary>
    /// <param name="context">服务配置上下文</param>
    void ConfigureServices(ServiceConfigurationContext context);
}