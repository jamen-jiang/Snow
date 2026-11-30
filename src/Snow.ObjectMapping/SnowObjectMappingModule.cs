using System.Reflection;
using Mapster;
using MapsterMapper;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Snow.DependencyInjection;
using Snow.Modularity;

namespace Snow.ObjectMapping;

/// <summary>
/// 对象映射模块(对应 ABP 的 <c>AbpObjectMappingModule</c>): 建一份 TypeAdapterConfig, 扫描模块程序集里的 IRegister 与 SnowAutoMapAttribute 并应用
/// <para>本模块自带 Mapster 实现(<see cref="MapsterObjectMapper"/>), 不需要宿主再写任何一行。</para>
/// <para>宿主想额外加配置有两个口子: 把自己写的 <see cref="IRegister"/> 放进自己的程序集(会被扫描),
/// 或者在容器里登记 <c>IRegister</c>(<c>services.AddSingleton&lt;IRegister, MyRegister&gt;()</c>)。</para>
/// <para>所有 <see cref="IRegister"/> 应用完之后会镜像一份到 <c>TypeAdapterConfig.GlobalSettings</c>,
/// 这样不带参数的 <c>ProjectToType&lt;T&gt;()</c> 也能用上这些规则。
/// 注意: 镜像只搬 IRegister 里声明的规则, 不搬 SnowAutoMapAttribute 生成的约定映射。</para>
/// <para>对应 ABP 的 <c>AbpAutoMapperModule</c>, 只是引擎从 AutoMapper 换成 Mapster。</para>
/// </summary>
public sealed class SnowObjectMappingModule : SnowModule
{
    /// <summary>
    /// 全局递归深度上限(与 ABP 的默认值一致), 防止自引用对象图无限递归
    /// </summary>
    private const int DefaultMaxDepth = 64;

    /// <summary>
    /// 登记配置与服务
    /// </summary>
    /// <param name="context">服务配置上下文</param>
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        Assembly[] assemblies = [.. context.Services
            .GetSingletonInstance<IModuleContainer>()
            .Modules
            .SelectMany(module => module.AllAssemblies)
            .Distinct()];

        Type[] registerTypes = [.. assemblies
            .SelectMany(GetLoadableTypes)
            .Where(type => !type.IsAbstract && !type.IsInterface && !type.IsGenericTypeDefinition && typeof(IRegister).IsAssignableFrom(type))
            .Distinct()];

        context.Services.TryAddSingleton(serviceProvider =>
        {
            TypeAdapterConfig config = new();
            HashSet<Type> applied = [];
            List<IRegister> registers = [];

            foreach (Type registerType in registerTypes)
            {
                if (applied.Add(registerType))
                {
                    IRegister register = (IRegister)ActivatorUtilities.CreateInstance(serviceProvider, registerType);
                    register.Register(config);
                    registers.Add(register);
                }
            }

            // 扫描之外的口子: 宿主自己登记到容器里的配置(同一类型不会重复应用)
            foreach (IRegister register in serviceProvider.GetServices<IRegister>())
            {
                if (applied.Add(register.GetType()))
                {
                    register.Register(config);
                    registers.Add(register);
                }
            }

            ApplyAutoMaps(config, assemblies);
            config.Default.MaxDepth(DefaultMaxDepth);
            Compile(config);
            MirrorToGlobalSettings(registers);

            return config;
        });

        // 对应 ABP 里直接注入 AutoMapper 的 IMapper: Mapster 这边就是 MapsterMapper.IMapper
        context.Services.TryAddSingleton<IMapper>(serviceProvider => new Mapper(serviceProvider.GetRequiredService<TypeAdapterConfig>()));
    }

    /// <summary>
    /// 应用初始化第一段: 启动即把配置建出来
    /// <para>配置是容器里的单例, 惰性创建 —— 镜像到 <see cref="TypeAdapterConfig.GlobalSettings"/> 这件事也一并被推迟。
    /// 第一个投影查询一旦先于任何一次配置解析跑起来, Mapster 就把「没有规则」的那版编译结果缓存住了, 之后镜像也救不回来。</para>
    /// <para>所以这里主动解析一次, 把建配置 + 校验 + 镜像都提前到第一个请求之前。</para>
    /// </summary>
    /// <param name="context">应用初始化上下文</param>
    public override void OnApplicationInitialization(ApplicationInitializationContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        _ = context.ServiceProvider.GetRequiredService<TypeAdapterConfig>();
    }

    /// <summary>
    /// 把已应用的配置镜像到 <see cref="TypeAdapterConfig.GlobalSettings"/>
    /// <para>Mapster 不带参数的 <c>ProjectToType&lt;T&gt;()</c> 读的是全局静态配置, 与模块建的那份私有实例是两个对象。</para>
    /// <para>不镜像的话, 宿主写了 IRegister 却在调用点忘了传 TypeAdapterConfig, 规则会被静默忽略。</para>
    /// <para>镜像只搬 IRegister 里声明的规则, <c>ApplyAutoMaps</c> 生成的约定映射搬不过去。</para>
    /// </summary>
    /// <param name="registers">已经应用到私有配置上的 IRegister 实例</param>
    private static void MirrorToGlobalSettings(IEnumerable<IRegister> registers)
    {
        foreach (IRegister register in registers)
        {
            TypeAdapterConfig.GlobalSettings.Apply([register]);
        }

        TypeAdapterConfig.GlobalSettings.Default.MaxDepth(DefaultMaxDepth);
    }

    /// <summary>
    /// 启动即编译全部映射: 写错的映射直接让应用起不来, 而不是等到第一次 Map 才炸
    /// </summary>
    private static void Compile(TypeAdapterConfig config)
    {
        try
        {
            config.Compile();
        }
        catch (Exception exception)
        {
            throw new SnowObjectMappingException("映射配置校验失败: " + exception.Message, exception);
        }
    }

    private static void ApplyAutoMaps(TypeAdapterConfig config, IEnumerable<Assembly> assemblies)
    {
        HashSet<(Type Source, Type Destination)> registered = [];

        foreach (Assembly assembly in assemblies)
        {
            foreach (Type type in GetLoadableTypes(assembly))
            {
                if (type.IsAbstract || type.IsInterface || type.IsGenericTypeDefinition)
                {
                    continue;
                }

                foreach (SnowAutoMapAttribute attribute in type.GetCustomAttributes<SnowAutoMapAttribute>())
                {
                    foreach (Type otherType in attribute.Types)
                    {
                        switch (attribute.Direction)
                        {
                            case SnowAutoMapDirection.To:
                                AddMap(config, registered, type, otherType);
                                break;

                            case SnowAutoMapDirection.From:
                                AddMap(config, registered, otherType, type);
                                break;

                            case SnowAutoMapDirection.TwoWays:
                                AddMap(config, registered, type, otherType);
                                AddMap(config, registered, otherType, type);
                                break;

                            default:
                                break;
                        }
                    }
                }
            }
        }
    }

    private static void AddMap(TypeAdapterConfig config, HashSet<(Type Source, Type Destination)> registered, Type sourceType, Type destinationType)
    {
        if (sourceType == destinationType || sourceType.IsGenericTypeDefinition || destinationType.IsGenericTypeDefinition)
        {
            return;
        }

        if (!registered.Add((sourceType, destinationType)))
        {
            return;
        }

        config.ForType(sourceType, destinationType);
    }

    private static Type[] GetLoadableTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetExportedTypes();
        }
        catch (Exception)
        {
            return [];
        }
    }
}