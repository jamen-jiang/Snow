using System.Reflection;
using Microsoft.Extensions.DependencyInjection;

namespace Snow.Modularity;

/// <summary>
/// 模块图: 从启动模块出发收集全部依赖、建图、拓扑排序, 并作为 <see cref="IModuleContainer"/> 暴露加载结果。
/// <para>收集(读 <see cref="DependsOnAttribute"/>)、实例化、依赖连线、环检测、排序全在这一个类型里,
/// 不再分加载器与容器两件套。</para>
/// </summary>
public sealed class ModuleGraph : IModuleContainer
{
    /// <inheritdoc />
    public IReadOnlyList<SnowModuleDescriptor> Modules { get; }

    private ModuleGraph(IReadOnlyList<SnowModuleDescriptor> modules)
    {
        Modules = modules;
    }

    /// <summary>
    /// 加载启动模块及其全部依赖, 模块实例以自身类型登记为单例
    /// </summary>
    /// <param name="services">服务集合, 模块实例会以自身类型登记为单例</param>
    /// <param name="startupModuleType">启动模块类型</param>
    /// <returns>模块图, 被依赖者在前、启动模块排在最后</returns>
    public static ModuleGraph Build(IServiceCollection services, Type startupModuleType)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(startupModuleType);

        List<SnowModuleDescriptor> descriptors = [];
        Dictionary<Type, SnowModuleDescriptor> modulesByType = [];

        foreach (Type moduleType in FindAllModuleTypes(startupModuleType))
        {
            ISnowModule instance = CreateInstance(moduleType);

            services.AddSingleton(moduleType, instance);

            SnowModuleDescriptor descriptor = new(moduleType, instance);

            if (!modulesByType.TryAdd(moduleType, descriptor))
            {
                throw new ModuleLoadException("同一个模块类型被加载了两次: " + moduleType.AssemblyQualifiedName);
            }

            descriptors.Add(descriptor);
        }

        foreach (SnowModuleDescriptor descriptor in descriptors)
        {
            foreach (Type dependedModuleType in FindDependedModuleTypes(descriptor.Type))
            {
                if (!modulesByType.TryGetValue(dependedModuleType, out SnowModuleDescriptor? dependedModule))
                {
                    throw new ModuleLoadException(
                        "找不到模块 " + descriptor.Type.AssemblyQualifiedName + " 依赖的模块 " + dependedModuleType.AssemblyQualifiedName);
                }

                descriptor.AddDependency(dependedModule);
            }
        }

        List<SnowModuleDescriptor> sortedModules = new(descriptors.Count);
        Dictionary<Type, int> states = new(descriptors.Count);

        foreach (SnowModuleDescriptor descriptor in descriptors)
        {
            Visit(descriptor, sortedModules, states);
        }

        if (!modulesByType.TryGetValue(startupModuleType, out SnowModuleDescriptor? startupModule))
        {
            throw new ModuleLoadException("启动模块不在已加载的模块列表里: " + startupModuleType.AssemblyQualifiedName);
        }

        sortedModules.Remove(startupModule);
        sortedModules.Add(startupModule);

        return new ModuleGraph(sortedModules);
    }

    /// <summary>
    /// 校验类型是可实例化的模块类型
    /// </summary>
    /// <param name="moduleType">模块类型</param>
    /// <exception cref="ModuleLoadException">类型不是模块类型、为抽象类型或为泛型类型</exception>
    public static void CheckModuleType(Type moduleType)
    {
        ArgumentNullException.ThrowIfNull(moduleType);

        // 判定只看接口, 与 ABP 的 AbpModule.CheckAbpModuleType 判 IAbpModule 一致:
        // 模块不必继承 SnowModule, 自己实现 ISnowModule 也算模块。
        if (!typeof(ISnowModule).IsAssignableFrom(moduleType))
        {
            throw new ModuleLoadException("类型 " + moduleType.FullName + " 未实现 " + nameof(ISnowModule));
        }

        if (moduleType.IsAbstract)
        {
            throw new ModuleLoadException("类型 " + moduleType.FullName + " 是抽象类型,无法实例化");
        }

        if (moduleType.IsGenericType)
        {
            throw new ModuleLoadException("类型 " + moduleType.FullName + " 是泛型类型,无法实例化");
        }
    }

    private static ISnowModule CreateInstance(Type moduleType)
    {
        CheckModuleType(moduleType);

        try
        {
            return (ISnowModule)Activator.CreateInstance(moduleType)!;
        }
        catch (Exception exception)
        {
            throw new ModuleLoadException("模块 " + moduleType.FullName + " 实例化失败,需要提供公共无参构造器", exception);
        }
    }

    // 深度优先收集: 被依赖的模块先进列表, 所以列表本身就是「被依赖者在前」的一段合法顺序。
    private static List<Type> FindAllModuleTypes(Type startupModuleType)
    {
        List<Type> moduleTypes = [];

        Collect(startupModuleType, moduleTypes, []);
        return moduleTypes;
    }

    private static void Collect(Type moduleType, List<Type> moduleTypes, HashSet<Type> visited)
    {
        CheckModuleType(moduleType);

        if (!visited.Add(moduleType))
        {
            return;
        }

        moduleTypes.Add(moduleType);

        foreach (Type dependedModuleType in FindDependedModuleTypes(moduleType))
        {
            Collect(dependedModuleType, moduleTypes, visited);
        }
    }

    private static List<Type> FindDependedModuleTypes(Type moduleType)
    {
        CheckModuleType(moduleType);

        List<Type> dependencies = [];
        HashSet<Type> seen = [];

        foreach (DependsOnAttribute attribute in moduleType.GetCustomAttributes<DependsOnAttribute>(inherit: true))
        {
            foreach (Type dependedModuleType in attribute.DependedTypes)
            {
                if (dependedModuleType != null && seen.Add(dependedModuleType))
                {
                    dependencies.Add(dependedModuleType);
                }
            }
        }

        return dependencies;
    }

    private static void Visit(SnowModuleDescriptor module, List<SnowModuleDescriptor> sortedModules, Dictionary<Type, int> states)
    {
        // 1 = 正在访问(出现在当前路径上), 2 = 已完成
        if (states.TryGetValue(module.Type, out int state))
        {
            if (state == 1)
            {
                throw new ModuleLoadException("模块依赖出现循环: " + module.Type.AssemblyQualifiedName);
            }

            return;
        }

        states[module.Type] = 1;

        foreach (SnowModuleDescriptor dependency in module.Dependencies)
        {
            Visit(dependency, sortedModules, states);
        }

        states[module.Type] = 2;
        sortedModules.Add(module);
    }
}
