using Elsa.Extensions;
using Elsa.Features.Services;
using Elsa.Persistence.EFCore.Extensions;
using Elsa.Persistence.EFCore.Modules.Management;
using Elsa.Persistence.EFCore.Modules.Runtime;
using Hangfire;
using Hangfire.Storage.SQLite;
using Snow.Castle;
using Snow.AspNetCore;
using Snow.AspNetCore.Mvc;
using Snow.AspNetCore.RateLimiting;
using Snow.AspNetCore.Serilog;
using Snow.AspNetCore.SignalR;
using Snow.AspNetCore.Authentication;
using Snow.Authorization;
using Snow.Hangfire;
using Snow.Caching.StackExchangeRedis;
using Snow.Validation;
using Snow.Data;
using Medallion.Threading;
using Medallion.Threading.Redis;
using Microsoft.Extensions.DependencyInjection;
using Serilog;
using Serilog.Sinks.MSSqlServer;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Caching.StackExchangeRedis;
using Snow.DistributedLocking;
using StackExchange.Redis;
using Snow.Emailing;
using Snow.EntityFrameworkCore;
using Snow.EventBus;
using Snow.Exceptions;
using Snow.Ftping;
using Snow.Http.Client;
using Snow.Json;
using Snow.Json.Newtonsoft;
using Snow.Localization;
using Snow.Messaging;
using Snow.Modularity;
using Snow.ObjectMapping;
using Snow.OpenApi;
using Snow.Sample.Web.Behaviors;
using Snow.Sample.Web.Workflows;
using Snow.Security;
using Snow.Timing;
using Snow.Tracing;
using Snow.Uow;
using Snow.Validation.FluentValidation;
using Snow.Workflows;

namespace Snow.Sample.Web;

/// <summary>
/// 全模块示例启动模块: 一次性 <c>DependsOn</c> 框架全部能力模块与各实现提供者。
/// <para>按 Snow 约定, 管道由启动模块在 <see cref="OnApplicationInitialization"/> 里手写。</para>
/// </summary>
[DependsOn(
    typeof(SnowCastleCoreModule),
    typeof(SnowAspNetCoreModule),
    typeof(SnowAspNetCoreMvcModule),
    typeof(SnowRateLimitingModule),
    typeof(SnowAspNetCoreSerilogModule),
    typeof(SnowSignalRModule),
    typeof(SnowAuthenticationModule),
    typeof(SnowAuthorizationModule),
    typeof(SnowHangfireModule),
    typeof(SnowCachingStackExchangeRedisModule),
    typeof(SnowDataModule),
    typeof(SnowEmailingModule),
    typeof(SnowEntityFrameworkCoreModule),
    typeof(SnowEntityFrameworkCoreMySqlModule),
    typeof(SnowEntityFrameworkCorePostgreSqlModule),
    typeof(SnowEntityFrameworkCoreSqlServerModule),
    typeof(SnowEntityFrameworkCoreSqliteModule),
    typeof(SnowEventBusModule),
    typeof(SnowFtpingModule),
    typeof(SnowHttpClientModule),
    typeof(SnowJsonModule),
    typeof(SnowJsonNewtonsoftModule),
    typeof(SnowLocalizationModule),
    typeof(SnowMessagingModule),
    typeof(SnowObjectMappingModule),
    typeof(SnowOpenApiModule),
    typeof(SnowSecurityModule),
    typeof(SnowTimingModule),
    typeof(SnowTracingModule),
    typeof(SnowUowModule),
    typeof(SnowValidationFluentValidationModule),
    typeof(SnowWorkflowsModule)
)]
public sealed class SampleModule : SnowModule
{
    /// <inheritdoc />
    public override void PreConfigureServices(ServiceConfigurationContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        // 框架模块不读配置节(与 ABP 一致): 选项由宿主给出。
        // 这些模块在 ConfigureServices 里就要用选项(扫描校验器 / 建映射配置 / 决定端点), 所以必须在这里绑 ——
        // PreConfigureServices 全部跑完才开始执行任何模块的 ConfigureServices。
        Configure<SnowCorrelationIdOptions>(context.Configuration.GetSection("CorrelationId"));
        Configure<SnowFluentValidationOptions>(context.Configuration.GetSection("Validation:FluentValidation"));
        Configure<SnowHttpClientOptions>(context.Configuration.GetSection("HttpClient"));
        Configure<SnowJsonOptions>(context.Configuration.GetSection("Json"));
        Configure<SnowOpenApiOptions>(context.Configuration.GetSection("OpenApi"));
        Configure<SnowValidationOptions>(context.Configuration.GetSection("Validation"));
        Configure<RedisCacheOptions>(context.Configuration.GetSection("Redis"));
        // 认证选项同样由宿主给: 绑 Authentication 节。
        Configure<SnowAuthenticationOptions>(context.Configuration.GetSection("Authentication"));
        // 事件总线同样按显式程序集扫描处理器: 不配就没有任何订阅者。
        Configure<SnowEventBusOptions>(options =>
            options.RegisterServicesFromAssemblyContaining<SampleModule>());
        // 消息模块按显式程序集扫描处理器: 不配就没有 handler, 这里登记示例宿主自身程序集。
        Configure<SnowMessagingOptions>(options =>
        {
            // 处理器扫描范围: 示例宿主自身程序集。
            options.RegisterServicesFromAssemblyContaining<SampleModule>();

            // 管道行为: 一行登记一个开放泛型行为, 对所有命令/查询生效(默认瞬态)。
            options.AddOpenBehavior(typeof(LoggingBehavior<,>));

            // 需要指定生命周期时: options.AddOpenBehavior(typeof(LoggingBehavior<,>), ServiceLifetime.Scoped);
            // 只对某一个封闭类型生效时: options.Behaviors.Add(new SnowMessagingBehavior(typeof(LoggingBehavior<GetUserQuery, string>), ServiceLifetime.Transient));
        });
        // ==== Elsa: 全部配置由宿主通过 PreConfigure<IModule> 给, 模块只保留最小内置特性 ====
        // 存储/HTTP/API/身份/工作流类型都在这里显式配置。
        string sqliteConnectionString = context.Configuration.GetConnectionString("SQLite")
            ?? throw new InvalidOperationException("缺少配置 ConnectionStrings:SQLite: Elsa 需要持久化存储的位置(文件路径或连接串)。");

        context.Services.AddWorkflow<HelloWorldWorkflow>();

        context.Services.PreConfigure<IModule>(elsa =>
        {
            // 持久化: 定义与实例落 SQLite。
            elsa.UseWorkflowManagement(management =>
            {
                management.UseEntityFrameworkCore(ef =>
                {
                    ef.UseSqlite(sqliteConnectionString);
                    ef.RunMigrations = true;
                });
            });

            elsa.UseWorkflowRuntime(runtime =>
            {
                runtime.UseEntityFrameworkCore(ef =>
                {
                    ef.UseSqlite(sqliteConnectionString);
                    ef.RunMigrations = true;
                });
            });

            // 工作流 HTTP 端点。
            elsa.UseHttp(http =>
            {
                http.UseCache(_ => { });
                http.ConfigureHttpOptions = httpOptions => httpOptions.BasePath = "/workflows";
            });

            // 管理 API(/elsa/api): 工作流定义的增删改查与手动触发。
            elsa.UseWorkflowsApi();

            // 身份(Identity): 管理员账号与令牌有效期。
            elsa.UseIdentity(identity =>
            {
                identity.UseAdminUserProvider(admin =>
                {
                    admin.UserId = "admin";
                    admin.UserName = "admin";
                    admin.Password = "ChangeMe!123";
                    admin.Roles = ["admin"];
                });

                identity.TokenOptions = token =>
                {
                    token.AccessTokenLifetime = TimeSpan.FromHours(8);
                    token.RefreshTokenLifetime = TimeSpan.FromDays(7);
                };
            });
        });

        // Hangfire 的配置全由宿主给: 框架不绑定任何存储库(与 ABP 一样), 用 PreConfigure 登记兼容级别、序列化器与存储。
        // 换库换包与 UseXxxStorage 即可: Hangfire.SqlServer / Hangfire.PostgreSql / Hangfire.MySql。
        // 注意: SQLite 提供程序把这个参数当"数据库文件名"; 换成关系库时填真实连接串。
        context.Services.PreConfigure<IGlobalConfiguration>(configuration =>
            configuration
                .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
                .UseSimpleAssemblyNameTypeSerializer()
                .UseRecommendedSerializerSettings()
                .UseSQLiteStorage(sqliteConnectionString)
                .UseFilter(new AutomaticRetryAttribute
                {
                    Attempts = 3,
                    ExceptOn = [typeof(BusinessException)],
                    //OnAttemptsExceeded = AttemptsExceededAction.Fail,
                })
                .UseFilter(new TraceJobFilter()));

        // Hangfire 服务端参数: 队列、心跳、WorkerCount, 由 SnowHangfireModule 的 AddHangfireServer 统一执行。
        context.Services.PreConfigure<BackgroundJobServerOptions>(options =>
        {
            options.HeartbeatInterval = TimeSpan.FromMilliseconds(10000);
            options.WorkerCount = 100;
        });

        // Serilog 的输出目标、级别、Enrich 等全部由宿主给, SnowAspNetCoreSerilogModule 统一执行。
        context.Services.PreConfigure<LoggerConfiguration>(loggerConfiguration =>
        {
            // MSSQL 表名与列结构由宿主决定; 示例沿用 SystemLog 表, 表需预先存在。
            var columnOptions = new ColumnOptions();
            var sinkOptions = new MSSqlServerSinkOptions
            {
                TableName = "SystemLog",
                AutoCreateSqlTable = false,
            };

            loggerConfiguration
                .MinimumLevel.Error()
                .Enrich.FromLogContext()
                .WriteTo.Console()
                .WriteTo.MSSqlServer(
                    connectionString: context.Configuration.GetConnectionString("Default")
                        ?? throw new InvalidOperationException("缺少配置 ConnectionStrings:Default。"),
                    sinkOptions: sinkOptions,
                    columnOptions: columnOptions);
        });
    }

    /// <inheritdoc />
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        // 分布式锁: 与 ABP 一样, 框架包不带任何远程后端 —— 宿主自己引用 DistributedLock.Redis 并注册锁提供者。
        context.Services.TryAddSingleton<IDistributedLockProvider>(provider =>
            new RedisDistributedSynchronizationProvider(provider.GetRequiredService<IConnectionMultiplexer>().GetDatabase()));
    }

    /// <inheritdoc />
    public override void OnApplicationInitialization(ApplicationInitializationContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        // Snow 约定: 模块不铺管道, 整条管道由启动模块在这里按行序手写(对齐 ABP 模板)。
        // 下面把框架各能力包提供的 UseSnowXxx 逐一接上, 书写顺序即中间件的嵌套顺序(先挂的在最外层)。
        IApplicationBuilder app = context.GetApplicationBuilder();

        // 0) 异常处理: 最外层, 把后续管道抛出的所有异常翻译成统一错误信封(JSON)
        app.UseSnowExceptionHandling();

        // 1) 链路标识: 必须最外层 —— 认证失败 / 授权拒绝 / 路由没匹配(404) 的响应也要带回 X-Correlation-Id
        app.UseSnowCorrelationId();

        // 2) 请求级日志上下文增强: 尽量靠外, 让后续中间件与业务日志都带上 用户 / 链路;
        //    要能读到链路标识, 所以排在 UseSnowCorrelationId 之内
        app.UseSnowSerilogEnrichers();

        // 3) 路由: 后续限流与端点映射都依赖它先把 endpoint 解析出来
        app.UseRouting();

        // 4) 限流: 必须在 UseRouting() 之后 —— 限流策略挂在端点元数据上, 路由之前读不到会静默失效
        app.UseSnowRateLimiting();

        // 5) 认证
        app.UseAuthentication();

        // 6) 授权
        app.UseAuthorization();

        // 7) 后台作业仪表盘(/hangfire): 授权之后、端点之前 —— 终端分支, 早于授权就对匿名请求可见
        app.UseSnowHangfireDashboard();

        // 8) 工作流 HTTP 端点(/workflows): 同上, 终端分支, 落点必须在授权之后
        app.UseSnowWorkflows();

        // 9) 端点映射: 管道最后一步, 统一展开各模块登记的端点(含 OpenAPI / Scalar 文档)
        app.UseSnowEndpoints();
    }
}
