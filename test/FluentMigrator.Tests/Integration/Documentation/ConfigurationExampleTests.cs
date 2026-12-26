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
using System.Linq;
using System.Threading.Tasks;

using DocsExamples.Configuration.AssemblyScanning;
using DocsExamples.Configuration.HealthCheck;
using DocsExamples.Configuration.NamedConstraints;
using DocsExamples.Configuration.SnapshotIsolation;
using DocsExamples.Configuration.StartupCheck;
using DocsExamples.Configuration.TenantMigrationRunner;
using DocsExamples.Configuration.TransactionPerSession;

using FluentMigrator.Runner;
using FluentMigrator.Runner.Initialization;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;

using Moq;

using NUnit.Framework;

using Shouldly;

using Conditional = DocsExamples.Configuration.ConditionalConfiguration;
using ConventionSet = DocsExamples.Configuration.ConventionSet;
using Environments = DocsExamples.Configuration.EnvironmentSettings;
using HealthCheck = DocsExamples.Configuration.HealthCheck;
using InheritedVersionTable = DocsExamples.Configuration.InheritedVersionTable;
using ProcessorOptions = DocsExamples.Configuration.ProcessorOptions;
using RunnerBuilder = DocsExamples.Configuration.RunnerBuilder;
using ServiceRegistration = DocsExamples.Configuration.ServiceRegistration;
using Session = DocsExamples.Configuration.TransactionPerSession;
using VersionTable = DocsExamples.Configuration.VersionTable;

namespace FluentMigrator.Tests.Integration.Documentation;

/// <summary>The examples of <c>docs-website/intro/configuration.md</c>.</summary>
public class ConfigurationExampleTests : DocumentationExampleTestBase
{
    public ConfigurationExampleTests(string databaseType)
        : base(databaseType)
    {
    }

    [Test]
    public void ServiceRegistration()
    {
        RequireSqlServer();

        MigrateUp<ServiceRegistration.MyMigration>(
            services => global::DocsExamples.Configuration.ServiceRegistration.MigrationServices.AddMigrations(services, ConnectionString));
        ShouldHaveTables("Registered", "VersionInfo");
    }

    [Test]
    public void RunnerBuilder()
    {
        RequireSqlServer();

        MigrateUp<RunnerBuilder.MyMigration>(services =>
            global::DocsExamples.Configuration.RunnerBuilder.MigrationServices.Configure(services.AddFluentMigratorCore(), ConnectionString));
        ShouldHaveTables("Built", "CustomVersionInfo");
    }

    [TestCase(nameof(Scanning.SingleAssembly), true, true)]
    [TestCase(nameof(Scanning.MultipleAssemblies), true, true)]
    [TestCase(nameof(Scanning.SpecificTypes), true, false)]
    [TestCase(nameof(Scanning.MigrationsOnly), false, false)]
    public void AssemblyScanning(string example, bool findsVersionTableAndConventions, bool findsMaintenance)
    {
        Action<IServiceCollection> scan = example switch
        {
            nameof(Scanning.SingleAssembly) => Scanning.SingleAssembly,
            nameof(Scanning.MultipleAssemblies) => Scanning.MultipleAssemblies,
            nameof(Scanning.SpecificTypes) => Scanning.SpecificTypes,
            _ => Scanning.MigrationsOnly,
        };

        MigrateUp<ScannedProfile>(services =>
        {
            AddRunner(services);
            scan(services);
            services.Configure<RunnerOptions>(o => o.Profile = "Scanning");
        });

        ShouldHaveTables("Scanned", "Parents", "Children", "FromProfile");
        ShouldHaveTables(findsVersionTableAndConventions ? "ScannedVersions" : "VersionInfo");
        Constraint("FOREIGN KEY", "Children").ShouldBe(findsVersionTableAndConventions ? "FK_Children_ParentId" : "FK_Children_ParentId_Parents_Id");
        Count("TABLES", "TABLE_NAME = 'FromMaintenance'").ShouldBe(findsMaintenance ? 1 : 0);
    }

    [Test]
    public void ProviderSwitches()
    {
        RequirePostgreSql();

        MigrateUp<ProcessorOptions.MyMigration>(services =>
        {
            services.AddFluentMigratorCore().ConfigureRunner(rb => rb
                .WithGlobalConnectionString(ConnectionString)
                .ScanIn(typeof(ProcessorOptions.MyMigration).Assembly).For.Migrations());
            global::DocsExamples.Configuration.ProcessorOptions.Options.ConfigureSwitches(services);
        });
        ShouldHaveTables("products", "versioninfo");
    }

    [Test]
    public void PreviewOnly()
    {
        MigrateUp<ProcessorOptions.MyMigration>(services =>
        {
            AddRunner(services).ConfigureRunner(rb => rb.ScanIn(typeof(ProcessorOptions.MyMigration).Assembly).For.Migrations());
            global::DocsExamples.Configuration.ProcessorOptions.Options.ConfigurePreview(services);
        });
        Count("TABLES", "TABLE_NAME = 'Products'").ShouldBe(0);
    }

    [Test]
    public void CustomVersionTable()
    {
        MigrateUp<VersionTable.MyMigration>(services =>
        {
            AddRunner(services).ConfigureRunner(rb => rb.ScanIn(typeof(VersionTable.MyMigration).Assembly).For.Migrations());
            global::DocsExamples.Configuration.VersionTable.MigrationServices.Configure(services);
        });
        ShouldHaveTables("Versioned", "CustomVersionInfo");
        Count("TABLES", "TABLE_NAME = 'VersionInfo'").ShouldBe(0);
        Indexes("CustomVersionInfo").ShouldBe(1, "UniqueIndexName is an index");
    }

    [Test]
    public void InheritedVersionTable()
    {
        MigrateUp<InheritedVersionTable.MyMigration>(services =>
        {
            AddRunner(services).ConfigureRunner(rb => rb.ScanIn(typeof(InheritedVersionTable.MyMigration).Assembly).For.Migrations());
            global::DocsExamples.Configuration.InheritedVersionTable.MigrationServices.Configure(services);
        });
        ShouldHaveTables("Versioned");
        Count("TABLES", "TABLE_NAME = 'CustomVersionInfo' AND TABLE_SCHEMA = 'migrations'").ShouldBe(1);
    }

    [Test]
    public void DefaultNames()
    {
        MigrateUp<ConventionSet.MyMigration>(services =>
            AddRunner(services).ConfigureRunner(rb => rb.ScanIn(typeof(ConventionSet.MyMigration).Assembly).For.Migrations()));

        // The list on the page
        Constraint("PRIMARY KEY", "Customers").ShouldBe("PK_Customers");
        Constraint("FOREIGN KEY", "Orders").ShouldBe("FK_Orders_CustomerId_Customers_Id");
        Constraint("UNIQUE", "Orders").ShouldBe("UC_Orders_Year");
        CheckConstraint("Orders").ShouldBe("CK_Orders_Year");
        HasIndex("IX_Orders_CustomerId").ShouldBeTrue();
        HasIndex("IX_Orders_Number").ShouldBeTrue("Unique() creates an index");
    }

    [Test]
    public void CustomConventionSet()
    {
        MigrateUp<ConventionSet.MyMigration>(services =>
        {
            AddRunner(services).ConfigureRunner(rb => rb.ScanIn(typeof(ConventionSet.MyMigration).Assembly).For.Migrations());
            global::DocsExamples.Configuration.ConventionSet.MigrationServices.Configure(services);
        });
        Constraint("PRIMARY KEY", "Customers").ShouldBe("PK_Customers");
        Constraint("FOREIGN KEY", "Orders").ShouldBe("FK_Orders_CustomerId");
        Constraint("UNIQUE", "Orders").ShouldBe("UC_Orders_Year");
        CheckConstraint("Orders").ShouldBe("ck_orders_year");
        HasIndex("IX_Orders_CustomerId").ShouldBeTrue();
    }

    [Test]
    public void NamedConstraints()
    {
        MigrateUp<CreateOrders>();
        Constraint("PRIMARY KEY", "Customers").ShouldBe("PK_Customers_ID");
        Constraint("FOREIGN KEY", "Orders").ShouldBe("FK_Orders_Customer");
    }

    [Test]
    public void ConnectionStringByEnvironment()
    {
        RequireSqlServer();

        MigrateUp<Environments.MyMigration>(services => global::DocsExamples.Configuration.EnvironmentSettings.MigrationServices.AddMigrations(
            services, Settings(("ConnectionStrings:Staging", ConnectionString)), Environment("Staging")));
        ShouldHaveTables("Deployed");
    }

    [Test]
    public void ConditionalConfiguration()
    {
        RequireSqlServer();

        MigrateUp<Conditional.MyMigration>(services => global::DocsExamples.Configuration.ConditionalConfiguration.MigrationServices.AddMigrations(
            services, Settings(("ConnectionStrings:Default", ConnectionString)), Environment("Production")));
        ShouldHaveTables("Conditional");
    }

    [TestCase(true)]
    [TestCase(false)]
    public void TransactionPerSession(bool perSession)
    {
        Should.Throw<Exception>(() => MigrateUp<FirstMigration>(services =>
        {
            AddRunner(services).ConfigureRunner(rb => rb.ScanIn(typeof(FirstMigration).Assembly).For.Migrations());
            if (perSession)
            {
                global::DocsExamples.Configuration.TransactionPerSession.MigrationServices.Configure(services);
            }
        }));

        // "if any migration fails, all of them are rolled back"
        Count("TABLES", "TABLE_NAME = 'First'").ShouldBe(perSession ? 0 : 1);
    }

    [Test]
    public void SnapshotIsolation()
    {
        RequireSqlServer();

        const string State = "SELECT snapshot_isolation_state FROM sys.databases WHERE database_id = DB_ID()";
        MigrateUp<EnableSnapshotIsolation>();
        Scalar<int>(State).ShouldBe(1);

        Rollback<EnableSnapshotIsolation>();
        Scalar<int>(State).ShouldBe(0);

        // "In a session run it fails"
        Should.Throw<Exception>(() => MigrateUp<EnableSnapshotIsolation>(options => options.TransactionPerSession = true))
            .GetBaseException().Message.ShouldContain("ALTER DATABASE");
    }

    [Test]
    public void TenantMigrationRunner()
    {
        RequireSqlServer();

        new TenantMigrationRunner().MigrateTenant(ConnectionString);
        ShouldHaveTables("TenantSettings");
        Scalar<int>("SELECT COUNT(*) FROM \"VersionInfo\"").ShouldBe(1, "only the migrations for tenants");
    }

    [Test]
    public void StartupCheck()
    {
        using var services = Runner<ProcessorOptions.MyMigration>(ConnectionString);
        services.CheckMigrationDatabase();
        ShouldHaveTables("VersionInfo");

        using var broken = Runner<ProcessorOptions.MyMigration>(MissingDatabase);
        Should.Throw<InvalidOperationException>(() => broken.CheckMigrationDatabase()).Message.ShouldStartWith("FluentMigrator can't use the database: ");
    }

    [Test]
    public async Task HealthCheck()
    {
        using var services = Runner<ProcessorOptions.MyMigration>(ConnectionString);
        using (var scope = services.CreateScope())
        {
            scope.ServiceProvider.GetRequiredService<IMigrationRunner>().MigrateUp();
        }

        var entry = (await services.GetRequiredService<HealthCheckService>().CheckHealthAsync()).Entries["fluentmigrator"];
        entry.Status.ShouldBe(HealthStatus.Healthy);
        entry.Description.ShouldBe("1 migrations applied");

        using var broken = Runner<ProcessorOptions.MyMigration>(MissingDatabase);
        entry = (await broken.GetRequiredService<HealthCheckService>().CheckHealthAsync()).Entries["fluentmigrator"];
        entry.Status.ShouldBe(HealthStatus.Unhealthy);
        entry.Description.ShouldBe("Migration runner unhealthy");
    }

    private string MissingDatabase => ConnectionString.Replace("docs_", "missing_");

    private static IConfiguration Settings(params (string Key, string Value)[] settings)
        => new ConfigurationBuilder().AddInMemoryCollection(settings.ToDictionary(s => s.Key, s => s.Value)).Build();

    private static IHostEnvironment Environment(string name) => Mock.Of<IHostEnvironment>(e => e.EnvironmentName == name);

    private IServiceCollection AddRunner(IServiceCollection services, string connectionString = null)
        => services
            .AddFluentMigratorCore()
            .ConfigureRunner(rb => (IsSqlServer ? rb.AddSqlServer() : rb.AddPostgres())
                .WithGlobalConnectionString(connectionString ?? ConnectionString));

    /// <summary>A runner with the health check of the page.</summary>
    private ServiceProvider Runner<TMigration>(string connectionString)
    {
        var services = AddRunner(new ServiceCollection(), connectionString)
            .ConfigureRunner(rb => rb.ScanIn(typeof(TMigration).Assembly).For.Migrations())
            .Configure<TypeFilterOptions>(o => o.Namespace = typeof(TMigration).Namespace);
        global::DocsExamples.Configuration.HealthCheck.MigrationServices.Configure(services);
        return services.BuildServiceProvider(true);
    }

    /// <summary>Runs the migrations in the namespace of <typeparamref name="TMigration"/> with the services of an example.</summary>
    private static void MigrateUp<TMigration>(Action<IServiceCollection> configure)
    {
        var services = new ServiceCollection();
        configure(services);
        using var provider = services
            .Configure<TypeFilterOptions>(o => o.Namespace = typeof(TMigration).Namespace)
            .BuildServiceProvider(true);
        using var scope = provider.CreateScope();
        scope.ServiceProvider.GetRequiredService<IMigrationRunner>().MigrateUp();
    }

    private void ShouldHaveTables(params string[] tables)
    {
        foreach (var table in tables)
        {
            Count("TABLES", $"TABLE_NAME = '{table}'").ShouldBe(1, table);
        }
    }

    private string Constraint(string type, string table)
        => Scalar<string>($"SELECT CONSTRAINT_NAME FROM INFORMATION_SCHEMA.TABLE_CONSTRAINTS WHERE CONSTRAINT_TYPE = '{type}' AND TABLE_NAME = '{table}'");

    private string CheckConstraint(string table)
        => Scalar<string>(IsSqlServer
            ? $"SELECT name FROM sys.check_constraints WHERE parent_object_id = OBJECT_ID('{table}')"
            : $"SELECT conname FROM pg_constraint WHERE contype = 'c' AND conrelid = '\"{table}\"'::regclass");

    private bool HasIndex(string name)
        => Scalar<int>(IsSqlServer
            ? $"SELECT COUNT(*) FROM sys.indexes WHERE name = '{name}'"
            : $"SELECT COUNT(*) FROM pg_indexes WHERE indexname = '{name}'") == 1;
}
