using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Snow.Authorization.Permissions;
using Snow.DependencyInjection;
using Snow.Modularity;
using Snow.Security;

namespace Snow.Authorization;

/// <summary>
/// 授权模块: 权限定义树 + 动态策略 + 校验器
/// <para>权限定义提供器按基类 <see cref="PermissionDefinitionProvider"/> 扫描登记 —— 约定注册只按接口或自身类型登记,
/// 不会登记抽象基类的实现, 所以这里补一遍。</para>
/// <para>判定链路: 注解 <c>[Authorize("权限名")]</c> → <see cref="SnowAuthorizationPolicyProvider"/> →
/// <see cref="PermissionRequirementHandler"/> → <see cref="IPermissionChecker"/> → 身份里的 permission 声明。</para>
/// <para>框架不保存"谁被授予了什么": 授予关系在签发令牌时写成权限声明, 天然没有跨实例同步与重启丢失的问题。</para>
/// </summary>
[DependsOn(typeof(SnowSecurityModule))]
public sealed class SnowAuthorizationModule : SnowModule
{
    /// <inheritdoc />
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        // 授权服务(AddAuthorization)由 Web 模块登记: 它属于 ASP.NET Core 集成件, 与 ABP 把该调用放在 AbpAspNetCoreModule 同理。

        // 动态策略提供器(SnowAuthorizationPolicyProvider 标了 [SingletonService(ReplaceServices = true)])
        // 由约定注册顶掉框架自带的 DefaultAuthorizationPolicyProvider, 这里不用再登记。

        IModuleContainer container = context.Services.GetSingletonInstance<IModuleContainer>();

        foreach (Type providerType in container.Modules
                     .SelectMany(module => module.AllAssemblies)
                     .Distinct()
                     .SelectMany(assembly => assembly.GetExportedTypes())
                     .Where(type => type is { IsClass: true, IsAbstract: false }
                                    && typeof(PermissionDefinitionProvider).IsAssignableFrom(type)))
        {
            context.Services.TryAddEnumerable(ServiceDescriptor.Singleton(typeof(PermissionDefinitionProvider), providerType));
        }

        // 授权处理器必须在这里显式登记, 不能只靠约定注册:
        // 约定注册只扫"各模块 AllAssemblies"里的程序集(SnowApplication 里 CollectCandidates 的唯一调用点),
        // 而模块的 AllAssemblies 收的是依赖模块的程序集, 不含模块自身所在的程序集;
        // 于是 Snow.Authorization.dll 里标了 [ExposeServices(typeof(IAuthorizationHandler))] 的这两个处理器
        // 永远没有机会被登记 —— 动态策略里挂着 PermissionRequirement, 容器里却没有任何 handler 处理它,
        // 结果是认证通过也一律 403, 而编译、启动、日志全都不报错。
        // 用 TryAddEnumerable 按实现类型去重: 将来约定注册真覆盖到这里也不会重复登记。
        context.Services.TryAddEnumerable(new ServiceDescriptor(
            typeof(IAuthorizationHandler),
            typeof(PermissionRequirementHandler),
            ServiceLifetime.Scoped));

        context.Services.TryAddEnumerable(new ServiceDescriptor(
            typeof(IAuthorizationHandler),
            typeof(AnyPermissionRequirementHandler),
            ServiceLifetime.Scoped));
    }
}
