#region License
// Copyright (c) 2024, Fluent Migrator Project
//
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
//
// http://www.apache.org/licenses/LICENSE-2.0
//
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.
#endregion

using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

using DocsExamples.Configuration.AssemblyScanning;
using DocsExamples.Configuration.Logging;
using DocsExamples.Configuration.StartupCheck;

using FluentMigrator.Infrastructure;
using FluentMigrator.Runner;
using FluentMigrator.Runner.Initialization;
using FluentMigrator.Runner.Logging;
using FluentMigrator.Runner.Processors;
using FluentMigrator.Tests.Integration.Migrations;
using FluentMigrator.Tests.SyntaxRoots;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using Moq;

using NUnit.Framework;

using Shouldly;

using Conditional = DocsExamples.Configuration.ConditionalConfiguration;
using Environments = DocsExamples.Configuration.EnvironmentSettings;
using Options = DocsExamples.Configuration.ProcessorOptions;
using RunnerBuilder = DocsExamples.Configuration.RunnerBuilder;

namespace FluentMigrator.Tests.Unit.Documentation;

/// <summary>The examples of <c>docs-website/intro/configuration.md</c> that don't need a database.</summary>
[TestFixture]
[Category("Documentation")]
public class ConfigurationExampleTests
{
    private const string Page = "intro/configuration.md";

    [Test]
    public void ProcessorOptions()
    {
        var options = Configured(services => Options.Options.Configure(services, "Server=example"));
        options.ConnectionString.ShouldBe("Server=example");
        options.Timeout.ShouldBe(TimeSpan.FromMinutes(5));
        options.StripComments.ShouldBeTrue();

        // The table of defaults
        var defaults = Configured(_ => { });
        defaults.ConnectionString.ShouldBeNull();
        defaults.Timeout.ShouldBeNull();
        defaults.ProviderSwitches.ShouldBeNull();
        defaults.PreviewOnly.ShouldBeFalse();
        defaults.StripComments.ShouldBeFalse();
        defaults.ScriptTransactions.ShouldBeTrue();
    }

    [Test]
    public void SingleProvider()
        => Configured(RunnerBuilder.MigrationServices.ConfigureSingleProvider).ConnectionString.ShouldStartWith("Server=.;");

    [Test]
    public void NamespaceFilter()
    {
        var services = new ServiceCollection();
        Scanning.NamespaceFilter(services);
        using var provider = services.BuildServiceProvider(true);
        var filter = provider.GetRequiredService<IOptions<TypeFilterOptions>>().Value;
        filter.Namespace.ShouldBe("MyApp.Migrations");
        filter.NestedNamespaces.ShouldBeTrue();
    }

    [Test]
    public void EmbeddedResourcesAreFoundOnlyWhenAsked()
    {
        FindsScripts(Scanning.SpecificTypes).ShouldBeTrue();
        FindsScripts(Scanning.SingleAssembly).ShouldBeTrue();
        FindsScripts(Scanning.MigrationsOnly).ShouldBeFalse();
    }

    /// <summary>The example's types are in one assembly, so this checks that it passes two, and that a runner scans both.</summary>
    [Test]
    public void MultipleAssemblies()
    {
        ScannedAssemblies(Scanning.MultipleAssemblies).Length.ShouldBe(2);

        Type[] expected = [typeof(Migration1), typeof(TestMigration)];
        using var provider = new ServiceCollection()
            .AddFluentMigratorCore()
            .ConfigureRunner(rb => rb
                .AddSqlServer()
                .ScanIn(expected[0].Assembly, expected[1].Assembly).For.All())
            .BuildServiceProvider(true);
        using var scope = provider.CreateScope();
        scope.ServiceProvider.GetRequiredService<IFilteringMigrationSource>().GetMigrations(expected.Contains)
            .Select(m => m.GetType()).ShouldBe(expected, ignoreOrder: true);
    }

    /// <summary>Without a connection string, FluentMigrator doesn't contact a database, so the checks have to fail.</summary>
    [TestCase(null, false)]
    [TestCase("", false)]
    [TestCase("Server=example", true)]
    public async Task ChecksFailWithoutConnection(string connectionString, bool noConnection)
    {
        var services = new ServiceCollection()
            .AddFluentMigratorCore()
            .ConfigureRunner(rb => rb
                .AddSqlServer()
                .WithGlobalConnectionString(connectionString)
                .ScanIn(typeof(Options.MyMigration).Assembly).For.Migrations())
            .Configure<TypeFilterOptions>(o => o.Namespace = typeof(Options.MyMigration).Namespace)
            .Configure<RunnerOptions>(o => o.NoConnection = noConnection);
        DocsExamples.Configuration.HealthCheck.MigrationServices.Configure(services);
        using var provider = services.BuildServiceProvider(true);

        Should.Throw<InvalidOperationException>(() => provider.CheckMigrationDatabase())
            .Message.ShouldBe("FluentMigrator can't use the database: The connection string is missing");

        var entry = (await provider.GetRequiredService<HealthCheckService>().CheckHealthAsync()).Entries["fluentmigrator"];
        entry.Status.ShouldBe(HealthStatus.Unhealthy);
        entry.Description.ShouldBe("The connection string is missing");
    }

    [Test]
    public void ProviderSwitches()
    {
        Script(Options.Options.ConfigureSwitches).ShouldContain("CREATE TABLE public.Products (Id integer NOT NULL)");
        Script(services => services.ConfigureRunner(rb => rb.AddPostgres()))
            .ShouldContain("CREATE TABLE \"public\".\"Products\" (\"Id\" integer NOT NULL)");

        // The other rows of the table
        Script(services => services.ConfigureRunner(rb => rb.AddFirebird().ConfigureGlobalProcessorOptions(o => o.ProviderSwitches = "Force Quote=true")))
            .ShouldContain("CREATE TABLE \"Products\"");
        Script(services => services.ConfigureRunner(rb => rb.AddFirebird())).ShouldContain("CREATE TABLE Products");
        Script(services => services.ConfigureRunner(rb => rb.AddOracle12CManaged().ConfigureGlobalProcessorOptions(o => o.ProviderSwitches = "QuotedIdentifiers=true")))
            .ShouldContain("CREATE TABLE \"Products\"");
        Script(services => services.ConfigureRunner(rb => rb.AddOracle12CManaged())).ShouldContain("CREATE TABLE Products");
    }

    [Test]
    public void ScriptTransactions()
    {
        Script(services => services.ConfigureRunner(rb => rb.AddSqlServer())).ShouldContain("BEGIN TRANSACTION");
        Script(services => Options.Options.ConfigureScripts(services.ConfigureRunner(rb => rb.AddSqlServer()))).ShouldNotContain("BEGIN TRANSACTION");
    }

    [Test]
    public void Logging()
    {
        Loggers(MigrationLogging.Console).ShouldBe(["FluentMigratorConsoleLoggerProvider"]);
        Loggers(MigrationLogging.Providers).ShouldBe(["ConsoleLoggerProvider", "DebugLoggerProvider"], ignoreOrder: true);
        Loggers(MigrationLogging.ShowSql).ShouldBe(["FluentMigratorConsoleLoggerProvider"]);

        var services = new ServiceCollection();
        MigrationLogging.ShowSql(services);
        using var provider = services.BuildServiceProvider(true);
        var options = provider.GetRequiredService<IOptions<FluentMigratorLoggerOptions>>().Value;
        options.ShowSql.ShouldBeTrue();
        options.ShowElapsedTime.ShouldBeTrue();
        new FluentMigratorLoggerOptions().ShowSql.ShouldBeFalse("the page says that it is off by default");
    }

    /// <summary>"SQL included": FluentMigrator logs its SQL as information.</summary>
    [Test]
    public void SqlIsLoggedAsInformation()
    {
        var capture = new SqlCaptureLoggerProvider();
        Script(services => services
            .ConfigureRunner(rb => rb.AddSqlServer())
            .AddLogging(lb => lb.AddProvider(capture).SetMinimumLevel(LogLevel.Information)));
        capture.Sql.ShouldContain(sql => sql.Contains("CREATE TABLE"));
    }

    [TestCase("Development", "Server=.;Database=MyApp_Dev")]
    [TestCase("Staging", "Server=staging;")]
    [TestCase("Production", "Server=prod;")]
    public void AppSettings(string environment, string connectionString)
    {
        var settings = AppSettingsOfThePage();
        var options = Configured(services =>
        {
            Environments.MigrationServices.AddMigrations(services, settings, Environment(environment));
            Environments.MigrationOptions.Configure(services, settings);
        });
        options.ConnectionString.ShouldStartWith(connectionString);
        options.Timeout.ShouldBe(TimeSpan.FromMinutes(5));
        options.StripComments.ShouldBeTrue();
    }

    [Test]
    public void MissingSettings()
    {
        Should.Throw<InvalidOperationException>(() => Environments.MigrationServices.AddMigrations(
            new ServiceCollection(), AppSettingsOfThePage(), Environment("Test"))).Message.ShouldBe("No connection string for Test");
        Should.Throw<InvalidOperationException>(() => Environments.MigrationServices.AddMigrations(
            new ServiceCollection(), Settings(("ConnectionStrings:Test", "")), Environment("Test"))).Message.ShouldBe("No connection string for Test");

        var options = Configured(services => Environments.MigrationOptions.Configure(services, Settings()));
        options.Timeout.ShouldBeNull();
        options.StripComments.ShouldBeFalse();

        // "Without a connection string, the runner only generates SQL"
        using var provider = new ServiceCollection()
            .AddFluentMigratorCore()
            .ConfigureRunner(rb => rb.AddSqlServer().WithGlobalConnectionString((string)null))
            .BuildServiceProvider(true);
        using var scope = provider.CreateScope();
        scope.ServiceProvider.GetRequiredService<IProcessorAccessor>().Processor.ShouldBeOfType<ConnectionlessProcessor>();
    }

    [TestCase("Development", 1, "FluentMigratorConsoleLoggerProvider")]
    [TestCase("Production", 10, "ConsoleLoggerProvider")]
    public void ConditionalConfiguration(string environment, int minutes, string logger)
    {
        var settings = Settings(("ConnectionStrings:Default", "Server=example"));
        Action<IServiceCollection> configure = services => Conditional.MigrationServices.AddMigrations(services, settings, Environment(environment));
        Configured(configure).Timeout.ShouldBe(TimeSpan.FromMinutes(minutes));
        Loggers(configure).ShouldBe([logger]);
    }

    /// <summary>The page quotes these errors under "Common Configuration Problems".</summary>
    [Test]
    public void CommonProblems()
    {
        ThePageShouldQuote(_ => { });
        ThePageShouldQuote(services => services.ConfigureRunner(rb => rb.AddSqlServer().AddPostgres()));
        ThePageShouldQuote(services => services
            .ConfigureRunner(rb => rb.AddSQLite().WithGlobalConnectionString("Data Source=:memory:"))
            .Configure<TypeFilterOptions>(o => o.Namespace = "Nothing"));
        ThePageShouldQuote(services => services.ConfigureRunner(rb => rb.AddPostgres()
            .WithGlobalConnectionString("Host=127.0.0.1;Port=1;Username=x;Password=x;Database=x;Timeout=5")));
    }

    /// <summary>"Register one provider, or choose one"</summary>
    [Test]
    public void ChooseOneOfSeveralProviders()
        => Script(services => services
                .ConfigureRunner(rb => rb.AddSqlServer().AddPostgres())
                .Configure<SelectingProcessorAccessorOptions>(opt => opt.ProcessorId = ProcessorIdConstants.Postgres))
            .ShouldContain("CREATE TABLE \"public\".\"Products\"");

    private static void ThePageShouldQuote(Action<IServiceCollection> configure)
    {
        var error = Should.Throw<Exception>(() => Run(configure, _ => { }));
        var quote = $"`{error.GetType().Name}: {error.Message.Split([". "], StringSplitOptions.None)[0].TrimEnd('.')}";
        File.ReadAllText(PagePath).ShouldContain(quote);
    }

    /// <summary>Returns the SQL of the example's migration, without a database.</summary>
    private static string Script(Action<IServiceCollection> configure)
    {
        var capture = new StringBuilder();
        using var writer = new StringWriter(capture);
        Run(configure, services => services
            .Configure<RunnerOptions>(o => o.NoConnection = true)
            .AddSingleton<ILoggerProvider>(new SqlScriptFluentMigratorLoggerProvider(writer, new SqlScriptFluentMigratorLoggerOptions())));
        return capture.ToString();
    }

    private static void Run(Action<IServiceCollection> configure, Action<IServiceCollection> more)
    {
        var services = new ServiceCollection()
            .AddFluentMigratorCore()
            .ConfigureRunner(rb => rb.ScanIn(typeof(Options.MyMigration).Assembly).For.Migrations())
            .Configure<TypeFilterOptions>(o => o.Namespace = typeof(Options.MyMigration).Namespace);
        configure(services);
        more(services);
        using var provider = services.BuildServiceProvider(true);
        using var scope = provider.CreateScope();
        scope.ServiceProvider.GetRequiredService<IMigrationRunner>().MigrateUp();
    }

    private static ProcessorOptions Configured(Action<IServiceCollection> configure)
    {
        var services = new ServiceCollection().AddOptions();
        configure(services);
        using var provider = services.BuildServiceProvider(true);
        return provider.GetRequiredService<IOptions<ProcessorOptions>>().Value;
    }

    private static string[] Loggers(Action<IServiceCollection> configure)
    {
        var services = new ServiceCollection();
        configure(services);
        using var provider = services.BuildServiceProvider(true);
        return provider.GetServices<ILoggerProvider>().Select(p => p.GetType().Name).ToArray();
    }

    private static Assembly[] ScannedAssemblies(Action<IServiceCollection> scan)
    {
        var services = new ServiceCollection().AddFluentMigratorCore();
        scan(services);
        using var provider = services.BuildServiceProvider(true);
        return provider.GetServices<IAssemblySourceItem>().SelectMany(item => item.Assemblies).ToArray();
    }

    private static bool FindsScripts(Action<IServiceCollection> scan)
    {
        var services = new ServiceCollection().AddFluentMigratorCore();
        scan(services);
        using var provider = services.BuildServiceProvider(true);
        return provider.GetServices<IEmbeddedResourceProvider>()
            .SelectMany(p => p.GetEmbeddedResources())
            .Any(r => r.name.EndsWith("CreateReportingSchema.sql", StringComparison.Ordinal));
    }

    private static IConfiguration Settings(params (string Key, string Value)[] settings)
        => new ConfigurationBuilder().AddInMemoryCollection(settings.ToDictionary(s => s.Key, s => s.Value)).Build();

    private static IHostEnvironment Environment(string name) => Mock.Of<IHostEnvironment>(e => e.EnvironmentName == name);

    private static IConfiguration AppSettingsOfThePage()
    {
        var json = Regex.Match(File.ReadAllText(PagePath), "```json\\s+(?<json>\\{.*?)```", RegexOptions.Singleline);
        json.Success.ShouldBeTrue();
        return new ConfigurationBuilder().AddJsonStream(new MemoryStream(Encoding.UTF8.GetBytes(json.Groups["json"].Value))).Build();
    }

    private static string PagePath
    {
        get
        {
            for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory != null; directory = directory.Parent)
            {
                var page = Path.Combine(directory.FullName, "docs-website", Page);
                if (File.Exists(page))
                {
                    return page;
                }
            }

            throw new FileNotFoundException(Page);
        }
    }
}
