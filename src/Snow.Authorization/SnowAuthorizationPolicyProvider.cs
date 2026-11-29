using System.Collections.Concurrent;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Snow.Authorization.Permissions;
using Snow.DependencyInjection;

namespace Snow.Authorization;

/// <summary>
/// 权限策略提供器: 把"权限名"直接当策略名使用, 动态构造 <see cref="PermissionRequirement"/>
/// <para>对齐 ABP 的 AbpAuthorizationPolicyProvider: 先查显式注册的策略, 再按权限名动态构造。</para>
/// <para>动态策略构造一次后缓存: 同一权限在整条请求链上只会 new 一次 <see cref="AuthorizationPolicy"/>。</para>
/// <para>用法就是 <c>[Authorize("Snow.Orders.Create")]</c>: 策略名就是权限名, 不要求该名字已被某个
/// <see cref="PermissionDefinitionProvider"/> 定义 —— 未定义的名字照样造得出策略, 由
/// <see cref="ClaimsPermissionChecker"/> 判定为不通过(403), 不会抛异常。
/// 这样权限名写错的表现是"没有访问权限", 与 Java 侧 SpEL 求值的语义一致, 宿主也不必为每个端点维护一份权限名册。</para>
/// <para>多个权限有三种写法: <c>[Permission("A","B")]</c>(默认满足其一, 写 <c>Mode = PermissionMatchMode.All</c> 改成都要有)、
/// <c>[Authorize("A,B")]</c>(逗号, 满足其一)、叠两个 <c>[Authorize]</c> 特性(都要有, 那是 ASP.NET Core 合并多个特性的规则, 与本提供器无关)。</para>
/// </summary>
[SingletonService(ReplaceServices = true)]
public sealed class SnowAuthorizationPolicyProvider : IAuthorizationPolicyProvider
{
    private readonly DefaultAuthorizationPolicyProvider _fallbackPolicyProvider;
    private readonly ConcurrentDictionary<string, AuthorizationPolicy> _cache = new(StringComparer.Ordinal);

    /// <summary>
    /// 构造器
    /// </summary>
    /// <param name="options">授权选项</param>
    public SnowAuthorizationPolicyProvider(IOptions<AuthorizationOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);

        _fallbackPolicyProvider = new DefaultAuthorizationPolicyProvider(options);
    }

    /// <inheritdoc />
    public Task<AuthorizationPolicy> GetDefaultPolicyAsync() => _fallbackPolicyProvider.GetDefaultPolicyAsync();

    /// <inheritdoc />
    public Task<AuthorizationPolicy?> GetFallbackPolicyAsync() => _fallbackPolicyProvider.GetFallbackPolicyAsync();

    /// <inheritdoc />
    public async Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
    {
        if (_cache.TryGetValue(policyName, out AuthorizationPolicy? cached))
        {
            return cached;
        }

        // 显式注册的策略优先, 这类策略由 AuthorizationOptions 管理, 不进本提供器的缓存
        AuthorizationPolicy? policy = await _fallbackPolicyProvider.GetPolicyAsync(policyName);
        if (policy != null)
        {
            return policy;
        }

        // 策略名有三种来源: [Permission("A","B")] 编出的 "perm-any:A,B" / "perm-all:A,B",
        // 以及手写 [Authorize("A")] 或 [Authorize("A,B")](逗号 = 满足其一)
        PermissionMatchMode mode = PermissionMatchMode.Any;
        string namesPart = policyName;
        if (policyName.StartsWith(PermissionAttribute.AllPolicyPrefix, StringComparison.Ordinal))
        {
            mode = PermissionMatchMode.All;
            namesPart = policyName[PermissionAttribute.AllPolicyPrefix.Length..];
        }
        else if (policyName.StartsWith(PermissionAttribute.AnyPolicyPrefix, StringComparison.Ordinal))
        {
            namesPart = policyName[PermissionAttribute.AnyPolicyPrefix.Length..];
        }

        string[] permissionNames = namesPart
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        // 这里不校验权限名是否已定义: 未定义的名字照样造出策略, 由 ClaimsPermissionChecker 判成不通过(403)。
        // 名册(PermissionDefinitionManager)只用于权限树展示与 IsEnabled 开关, 不再作为"能不能建策略"的前提 ——
        // 否则权限名写错会变成 500 InvalidOperationException, 宿主每加一个端点都得记着补一行 AddPermission。
        AuthorizationPolicyBuilder builder = new AuthorizationPolicyBuilder().RequireAuthenticatedUser();
        if (mode == PermissionMatchMode.All)
        {
            // 都要有: 每个权限一条要求, 全部通过才放行
            foreach (string permissionName in permissionNames)
            {
                builder.AddRequirements(new PermissionRequirement(permissionName));
            }
        }
        else
        {
            builder.AddRequirements(permissionNames.Length == 1
                ? new PermissionRequirement(permissionNames[0])
                : new AnyPermissionRequirement(permissionNames));
        }

        return _cache.GetOrAdd(policyName, builder.Build());
    }
}
