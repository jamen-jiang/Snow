using Elsa.Extensions;
using Elsa.Features.Services;
using Elsa.Persistence.Dapper.Extensions;
using Elsa.Persistence.Dapper.Services;
using FluentMigrator.Runner;
using Microsoft.Data.Sqlite;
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
using Snow.Caching;
using Snow.Caching.StackExchangeRedis;
using Snow.Validation;
using Snow.Data;
using Medallion.Threading;
using Medallion.Threading.Redis;
using Microsoft.EntityFrameworkCore;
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
using Snow.Sample.Web.Books;
using Snow.Sample.Web.Workflows;
using Snow.Security;
using Snow.Timing;
using Snow.Tracing;
using Snow.Uow;
using Snow.Validation.FluentValidation;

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
    typeof(SnowUowModule),
    typeof(SnowValidationFluentValidationModule)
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
        // 缓存选项同样由宿主绑: 值放在 appsettings.json / appsettings.{Environment}.json 的 Caching 节。
        // 环境差异走配置文件叠加, 代码里不写任何环境分支 —— 只有「注册什么随环境变」才需要读 ISnowHostEnvironment。
        Configure<DistributedCacheOptions>(context.Configuration.GetSection("Caching"));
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
        // ==== EF Core: 示例上下文 BookDbContext 用 SQL Server 存示例数据 ====
        // UseSqlServer() 登记的是"所有上下文的默认配置动作": 宿主里只有 BookDbContext 一个 SnowDbContext,
        // 所以默认动作就够用。要多库并存时改用 options.Configure<BookDbContext>(cc => cc.DbContextOptions.UseSqlServer(cc.ConnectionString)),
        // 并按上下文类型分别指定提供程序(MySql / PostgreSql / Sqlite 同理, 各自有 UseXxx 扩展)。
        // 连接串名由 BookDbContext 上的 [ConnectionStringName("Default")] 决定, 即 ConnectionStrings:Default(SQL Server)。
        // 不标 [ConnectionStringName] 时按类名去 DbContext 后缀推成 ConnectionStrings:Book, 找不到再回落到 Default。
        Configure<SnowDbContextOptions>(options => options.UseSqlServer());

        // ==== Elsa: 全部配置由宿主通过 PreConfigure<IModule> 给, 模块只保留最小内置特性 ====
        // 存储/HTTP/API/身份/工作流类型都在这里显式配置。
        string sqliteConnectionString = context.Configuration.GetConnectionString("SQLite")
            ?? throw new InvalidOperationException("缺少配置 ConnectionStrings:SQLite: Elsa 需要持久化存储的位置(文件路径或连接串)。");

        // Elsa 与 Hangfire 共用一个 SQLite 库, 但两个消费方对参数的解析方式不同:
        //   ① Elsa(Dapper + FluentMigrator) 走 Microsoft.Data.Sqlite, 认 "Data Source=..." 连接串;
        //   ② Hangfire.Storage.SQLite 走 sqlite-net-pcl, 把参数当裸文件名, 直接给连接串会 CannotOpen。
        // 两者都把相对路径按"进程工作目录"解析(不是内容根), 从 IIS / 计划任务 / 别的目录启动时库文件会跑到别处,
        // 所以这里统一取出 DataSource 并按内容根补成绝对路径, 再各自拼回需要的形态。
        SqliteConnectionStringBuilder sqliteDatabase = new(sqliteConnectionString);

        if (!Path.IsPathRooted(sqliteDatabase.DataSource))
        {
            sqliteDatabase.DataSource = Path.Combine(
                context.Services.GetHostingEnvironment().ContentRootPath,
                sqliteDatabase.DataSource
            );
        }

        // SQLite 不会自动建目录: 目录不存在时连接直接 CannotOpen。
        _ = Directory.CreateDirectory(Path.GetDirectoryName(sqliteDatabase.DataSource)!);

        context.Services.AddWorkflow<HelloWorldWorkflow>();

        context.Services.PreConfigure<IModule>(elsa =>
        {
            // ① 持久化: 管理与运行时都换成 Dapper 存储(框架默认挂的是 EF Core)。
            // 选 Dapper 而不是 EF Core: Elsa 3.10.3 的 EF 持久化包是针对 EF Core 10 编译的,
            // 仓库的 EF Core 版本更高时会在 ElsaDbContextBase.OnModelCreating 里 MissingMethodException, Dapper 无此绑定。
            elsa.UseWorkflowManagement(management => management.UseDapper(_ => { }));
            elsa.UseWorkflowRuntime(runtime => runtime.UseDapper(_ => { }));

            // ② Dapper 存储: 连接提供者 + 启动即迁移(表结构与包版本对不上时先建/补)。
            elsa.UseDapper(dapper =>
            {
                dapper.DbConnectionProvider = _ => new SqliteDbConnectionProvider(
                    sqliteDatabase.ToString()
                );

                dapper.UseMigrations(migrations =>
                    migrations.ConfigureRunner = runner =>
                        runner
                            .AddSQLite()
                            .WithGlobalConnectionString(sqliteDatabase.ToString())
                            .WithMigrationsIn(
                                typeof(Elsa.Persistence.Dapper.Migrations.Identity.Initial).Assembly
                            )
                );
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
            // 必须用 UseDefaultAdmin 而不是 UseAdminUserProvider: 前者在每个租户激活时把管理员写进用户/角色存储
            // (幂等), 管理 API 才能登录; 后者只声明"管理员是谁", 不落库, 匿名访问 /elsa/api 会一律 401。
            // 认证: Elsa 自己那套 JWT(方案名来自 IdentityAuthenticationSchemes)要注册, 否则 /elsa/api 的端点
            // 会落到 Snow 的默认方案上去验签, 两边签名密钥不同 → 401 "signature key was not found"。
            elsa.UseDefaultAuthentication(_ => { });

            elsa.UseIdentity(identity =>
            {
                // 身份也要持久化: 用户/角色/应用/吊销会话落同一个 SQLite 文件。
                // 不给 Identity 配持久化时它走内存存储, 管理员种子进不了库, /elsa/api/identity/login 永远 isAuthenticated:false。
                identity.UseDapper(_ => { });

                // 四参数顺序是 (用户名, 密码, 角色名, 角色权限), 不是 (用户名, 角色名, 密码, 权限)。
                // 角色权限是"资源/动词"形式的权限名, 动词取自 Elsa.Authorization.CoreVerbs(view/execute/...);
                // 只写资源名(如 "workflows/definitions")能登录成功, 但所有端点 403 —— 端点要的是"资源 + 动词"。
                // 裸通配符 "*" 等于全部权限(Permission.All), 示例直接用通配符; 生产环境按角色拆细。
                identity.UseDefaultAdmin("admin", "ChangeMe!123", "admin", ["*"]);

                identity.TokenOptions = token =>
                {
                    // 签发 JWT 必须有密钥: 不给就抛 "No signing key configured", 登录端点直接 500。
                    token.SigningKey = "snow-sample-elsa-signing-key-please-change-0123456789";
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
                // Hangfire.Storage.SQLite 只认裸文件名(它按 sqlite-net-pcl 打开), 给连接串会 CannotOpen。
                .UseSQLiteStorage(sqliteDatabase.DataSource)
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

        // Elsa 引擎: 宿主自己 AddElsa 并挑特性 —— 框架不再包一层工作流模块, 用不用 Elsa 由宿主决定。
        // PreConfigure<IModule>(...) 是 Elsa 的配置入口(在 PreConfigureServices 里登记), 特性的先后即覆盖顺序。
        var elsaActions = context.Services.GetPreConfigureActions<IModule>();

        context.Services.AddElsa(elsa =>
        {
            elsa.UseExpressions(_ => { });
            elsa.UseJavaScript((global::Elsa.Expressions.JavaScript.Features.JavaScriptFeature _) => { });
            elsa.UseMemoryCache(_ => { });

            elsa.UseWorkflowManagement(management =>
            {
                management.UseCache(_ => { });
            });

            elsa.UseWorkflowRuntime(runtime =>
            {
                runtime.UseCache(_ => { });
                runtime.UseDefaultRuntime(_ => { });
            });

            elsaActions.Configure(elsa);
        });

        // 分布式锁: 与 ABP 一样, 框架包不带任何远程后端 —— 宿主自己引用 DistributedLock.Redis 并注册锁提供者。
        context.Services.TryAddSingleton<IDistributedLockProvider>(provider =>
            new RedisDistributedSynchronizationProvider(provider.GetRequiredService<IConnectionMultiplexer>().GetDatabase()));
    }

    /// <summary>
    /// 建库建表: 示例用 <c>EnsureCreated</c>, 没有迁移目录也能一键跑起来。
    /// <para>上下文必须由容器创建 —— <c>SnowDbContext</c> 依赖框架注入的当前用户、数据过滤器与工作单元,
    /// 直接 <c>new</c> 会抛异常, 所以这里开一个作用域从容器取。</para>
    /// <para>真实项目把 <c>EnsureCreated</c> 换成 <c>Database.MigrateAsync()</c>, 迁移文件放在独立的迁移工程里。</para>
    /// </summary>
    /// <param name="context">应用初始化上下文</param>
    private static void EnsureSampleDatabase(ApplicationInitializationContext context)
    {
        using IServiceScope scope = context.ServiceProvider.CreateScope();
        BookDbContext dbContext = scope.ServiceProvider.GetRequiredService<BookDbContext>();

        // SQLite 只会建文件、不建目录: 目录不存在时连接直接 CannotOpen, 所以先补目录。
        // 换成 SQL Server / PostgreSQL / MySQL 时库由服务端建(EnsureCreated 会 CREATE DATABASE), 这段自动跳过。
        if (dbContext.Database.IsSqlite())
        {
            string? directory = Path.GetDirectoryName(Path.GetFullPath(dbContext.Database.GetConnectionString() ?? string.Empty));
            if (!directory.IsNullOrWhiteSpace())
            {
                _ = Directory.CreateDirectory(directory);
            }
        }

        if (dbContext.Database.EnsureCreated())
        {
            Console.WriteLine("[Sample] 已创建示例数据库与 Books 表。");
        }
    }

    /// <inheritdoc />
    public override void OnApplicationInitialization(ApplicationInitializationContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        // ==== EF Core 示例: 建库建表 ====
        // 示例用 EnsureCreated 而不是迁移: 没有 Migrations 目录也能一键跑起来。
        // 真实项目把这里换成 context.Database.MigrateAsync(), 并把迁移放进宿主或独立的迁移工程。
        EnsureSampleDatabase(context);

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

        // 8) 工作流 HTTP 端点(/workflows): 同上, 终端分支, 落点必须在授权之后(Elsa 自己的扩展)
        app.UseWorkflows();

        // 8.1) 工作流管理 API(/elsa/api): Elsa 的 FastEndpoints 端点集, 同样要挂在授权之后。
        //      不挂这一行 /elsa/api 下全部 401 —— 端点根本没映射, 落到 fallback 授权策略上被质询。
        app.UseWorkflowsApi();

        // 9) 端点映射: 管道最后一步, 统一展开各模块登记的端点(含 OpenAPI / Scalar 文档)
        app.UseSnowEndpoints();
    }
}