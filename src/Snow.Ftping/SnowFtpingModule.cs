using System.Text;
using Snow.Modularity;
using Snow.Settings;

namespace Snow.Ftping;

/// <summary>
/// FTP 模块: 把 FTP 配置项(<see cref="FtpSettingNames"/>)挂到配置项系统, 值由宿主在 <c>Settings</c> 节或其它来源提供
/// <para>本模块自带 FluentFTP 实现(<see cref="FluentFtpClient"/>)。</para>
/// </summary>
[DependsOn(typeof(SnowSettingsModule))]
public sealed class SnowFtpingModule : SnowModule
{
    /// <inheritdoc />
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

        Configure<SnowSettingOptions>(options => options.DefinitionProviders.Add<FtpSettingProvider>());
    }
}
