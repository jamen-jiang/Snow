using Microsoft.Extensions.DependencyInjection;
using Snow.Modularity;
using Xunit;

namespace Snow.AspNetCore.Tests;

/// <summary>
/// 模块接口: 只有一个成员, 且「是不是模块」只看接口 —— 不继承 SnowModule 也算模块
/// </summary>
public class SnowModuleInterfaceTests
{
    /// <summary>
    /// 接口只有服务注册中段一个成员
    /// </summary>
    [Fact]
    public void Interface_HasOnlyTheConfigureServicesMember()
    {
        Type interfaceType = typeof(ISnowModule);

        Assert.True(interfaceType.IsInterface);
        Assert.Empty(interfaceType.GetProperties());
        Assert.Empty(interfaceType.GetEvents());

        System.Reflection.MethodInfo method = Assert.Single(interfaceType.GetMethods());
        Assert.Equal(nameof(ISnowModule.ConfigureServices), method.Name);
        Assert.Equal(typeof(void), method.ReturnType);
        Assert.Equal([typeof(ServiceConfigurationContext)], method.GetParameters().Select(parameter => parameter.ParameterType));
    }

    /// <summary>
    /// SnowModule 实现接口那个方法: 重写就生效
    /// </summary>
    [Fact]
    public void SnowModule_ImplementsTheMember()
    {
        ISnowModule module = new SyncOverrideModule();

        module.ConfigureServices(null!);

        Assert.Equal(1, SyncOverrideModule.SyncCalls);
    }

    /// <summary>
    /// 只实现接口、不继承 SnowModule 的类型也能当启动模块: 装配成功且中段被调用一次
    /// </summary>
    [Fact]
    public async Task AddApplicationAsync_AcceptsModuleImplementingOnlyTheInterface()
    {
        ServiceCollection services = new();

        SnowApplication application = await services.AddApplicationAsync<InterfaceOnlyModule>();

        Assert.Single(application.Modules);
        Assert.Equal(typeof(InterfaceOnlyModule), application.Modules[0].Type);
        Assert.Equal(1, InterfaceOnlyModule.SyncCalls);
    }

    /// <summary>
    /// 描述信息按接口暴露实例, 拿到具体类型要自己判
    /// </summary>
    [Fact]
    public void Descriptor_ExposesInstanceAsInterface()
    {
        SnowModuleDescriptor descriptor = new(typeof(SyncOverrideModule), new SyncOverrideModule());

        Assert.IsAssignableFrom<ISnowModule>(descriptor.Instance);
        Assert.IsType<SyncOverrideModule>(descriptor.Instance);
    }

    /// <summary>
    /// 校验只认接口: 没实现的类型被拒, 报错文案说「未实现」
    /// </summary>
    [Fact]
    public void CheckModuleType_RejectsTypeWithoutTheInterface()
    {
        ModuleLoadException exception = Assert.Throws<ModuleLoadException>(() => ModuleGraph.CheckModuleType(typeof(string)));

        Assert.Contains("未实现", exception.Message);
        Assert.Contains(nameof(ISnowModule), exception.Message);
    }

    private sealed class SyncOverrideModule : SnowModule
    {
        public static int SyncCalls { get; private set; }

        public override void ConfigureServices(ServiceConfigurationContext context)
        {
            SyncCalls++;
        }
    }

    private sealed class InterfaceOnlyModule : ISnowModule
    {
        public static int SyncCalls { get; private set; }

        public void ConfigureServices(ServiceConfigurationContext context)
        {
            SyncCalls++;
        }
    }
}