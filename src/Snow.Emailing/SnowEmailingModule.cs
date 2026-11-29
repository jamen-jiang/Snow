using Microsoft.Extensions.DependencyInjection;
using Snow.Modularity;
using Snow.Settings;

namespace Snow.Emailing;

/// <summary>
/// 邮件模块: 把邮件配置项(<see cref="EmailSettingNames"/>)挂到配置项系统, 值由宿主在 <c>Settings</c> 节或其它来源提供
/// <para>本模块自带 MailKit 投递实现(<see cref="MailKitEmailSender"/>), 约定注册会用它顶替静默实现。</para>
/// </summary>
[DependsOn(typeof(SnowSettingsModule))]
public sealed class SnowEmailingModule : SnowModule
{
    /// <inheritdoc />
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        Configure<SnowSettingOptions>(options => options.DefinitionProviders.Add<EmailSettingProvider>());

        // EmailOptions 只剩 Snow 自己的两个开关(超时/正文默认格式), 不绑配置节
        context.Services.AddOptions<EmailOptions>();
    }
}
