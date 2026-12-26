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
using System.Data;
using System.IO;

using DocsExamples.InProcess;
using DocsExamples.InProcess.Connections;
using DocsExamples.InProcess.ErrorHandling;
using DocsExamples.InProcess.MigrateDatabase;
using DocsExamples.InProcess.Operations;

using FluentMigrator.Exceptions;
using FluentMigrator.Runner;
using FluentMigrator.Runner.Exceptions;
using FluentMigrator.Runner.Initialization;
using FluentMigrator.Runner.Logging;

using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using Moq;

using NUnit.Framework;

using Shouldly;

using Operations = DocsExamples.InProcess.Operations.MigrationOperations;
using ProviderExample = DocsExamples.InProcess.ProviderSetupConnectionString.MigrationServices;
using QuickStartExample = DocsExamples.InProcess.QuickStartConnectionString.Program;
#if NET8_0_OR_GREATER
using DataSourceProviderExample = DocsExamples.InProcess.ProviderSetup.MigrationServices;
using DataSourceQuickStartExample = DocsExamples.InProcess.QuickStart.Program;
#endif

namespace FluentMigrator.Tests.Integration.Documentation;

/// <summary>The examples of <c>docs-website/runners/in-process.md</c>.</summary>
public class InProcessExampleTests : DocumentationExampleTestBase
{
    public InProcessExampleTests(string databaseType)
        : base(databaseType)
    {
    }

#if NET8_0_OR_GREATER
    [Test]
    public void QuickStart()
        => ShouldCreateLogTable(
            services => DataSourceQuickStartExample.AddMigrations(services, ConnectionString),
            DataSourceQuickStartExample.UpdateDatabase);

    [Test]
    public void ProviderSetup()
        => ShouldCreateLogTable(
            services => DataSourceProviderExample.AddMigrations(services, ConnectionString),
            provider => provider.MigrateDatabase());
#endif

    [Test]
    public void QuickStartConnectionString()
        => ShouldCreateLogTable(
            services => QuickStartExample.AddMigrations(services, ConnectionString),
            QuickStartExample.UpdateDatabase);

    [Test]
    public void ProviderSetupConnectionString()
        => ShouldCreateLogTable(
            services => ProviderExample.AddMigrations(services, ConnectionString),
            provider => provider.MigrateDatabase());

    [Test]
    public void OwnConnection()
    {
        RequireSqlServer();

        using var connection = new SqlConnection(ConnectionString);
        connection.Open();
        ShouldCreateLogTable(services => MigrationServices.UseConnection(services, connection), provider => provider.MigrateDatabase());
        connection.State.ShouldBe(ConnectionState.Open, "the application keeps it");
    }

    /// <summary>"By default the migration processor closes and disposes the connection", and asks for one per processor.</summary>
    [Test]
    public void OneConnectionForEachScope()
    {
        RequireSqlServer();

        var disposed = 0;
        var created = 0;
        ShouldCreateLogTable(
            services => services
                .AddFluentMigratorCore()
                .ConfigureRunner(rb => rb
                    .AddSqlServer()
                    .WithConnectionFactory(_ =>
                    {
                        created++;
                        var connection = new SqlConnection(ConnectionString);
                        connection.Disposed += (_, _) => disposed++;
                        return connection;
                    })
                    .ScanIn(typeof(AddLogTable).Assembly).For.All()),
            provider =>
            {
                provider.MigrateDatabase();
                created.ShouldBe(1);
                disposed.ShouldBe(1);

                provider.MigrateDatabase();
                created.ShouldBe(2);
                disposed.ShouldBe(2);
            });
    }

    [Test]
    public void MigrationOperations()
    {
        Run<CreateUsers>((runner, _) => Operations.MigrateToVersion(runner));
        ShouldHaveTables("Users", "Orders");
        ShouldNotHaveTables("Invoices", "Payments");

        Run<CreateUsers>((runner, _) => Operations.MigrateToLatest(runner));
        ShouldHaveTables("Users", "Orders", "Invoices", "Payments");

        Run<CreateUsers>((runner, _) => Operations.RollbackToVersion(runner));
        ShouldHaveTables("Users", "Orders");
        ShouldNotHaveTables("Invoices", "Payments");

        Run<CreateUsers>((runner, _) => Operations.MigrateToLatest(runner));
        Run<CreateUsers>((runner, _) => Operations.RollbackSteps(runner));
        ShouldHaveTables("Users");
        ShouldNotHaveTables("Orders", "Invoices", "Payments");
    }

    [Test]
    public void ListMigrations()
    {
        Run<CreateUsers>((runner, _) => Operations.MigrateToVersion(runner));

        var log = new StringWriter();
        var output = Output(() => Run<CreateUsers>(
            Operations.List,
            services => services.AddSingleton<ILoggerProvider>(new SqlScriptFluentMigratorLoggerProvider(log))));

        // The latest first
        output.ShouldBe($"Applied: 20241211100200{Environment.NewLine}Applied: 20241211100100{Environment.NewLine}");
        log.ToString().ShouldContain("20241211100200: CreateOrders (current)");
        log.ToString().ShouldContain("20241211100300: CreateInvoices (not applied)");
    }

    [Test]
    public void ErrorHandling()
    {
        Exception error = null;
        var output = Output(() => error = Should.Throw<Exception>(() => Run<FailingMigration>((runner, _) => MigrationErrors.Basic(runner))));

        // "it raises an Exception that has the SQL in its message and the database's error as its InnerException"
        error.ShouldNotBeAssignableTo<FluentMigratorException>();
        error.InnerException.ShouldBeAssignableTo<System.Data.Common.DbException>();
        output.ShouldContain("Migration failed: An error occurred executing the following sql:");
        output.ShouldContain("DROP TABLE DoesNotExist");
        output.ShouldContain($"Cause: {error.InnerException.Message}");
        output.ShouldNotContain("completed");

        // FluentMigrator's own errors
        output = Output(() => Should.Throw<MissingMigrationsException>(() => Run<DocumentationExampleTestBase>((runner, _) => MigrationErrors.Basic(runner))));
        output.ShouldStartWith("FluentMigrator can't run the migrations: No migrations found");

        Output(() => Run<CreateUsers>((runner, _) => MigrationErrors.Basic(runner))).ShouldBe($"Migrations completed successfully{Environment.NewLine}");
    }

    [Test]
    public void DatabaseError()
    {
        RequireSqlServer();

        Output(() => Should.Throw<Exception>(() => Run<FailingMigration>((runner, _) => MigrationErrors.Details(runner))))
            .ShouldStartWith("SQL Server error 3701, line 1: Cannot drop the table 'DoesNotExist'");

        // The runner doesn't wrap the error of a migration's own command.
        Output(() => Should.Throw<SqlException>(() => Run<FailingMigration>((runner, _) =>
        {
            var ownCommand = new Mock<IMigrationRunner>();
            ownCommand.Setup(r => r.MigrateUp()).Callback(() => ((MigrationRunner)runner).Up(new FailingCommand()));
            MigrationErrors.Details(ownCommand.Object);
        }))).ShouldStartWith("SQL Server error 3701, line 1: Cannot drop the table 'DoesNotExist'");
    }

    private class FailingCommand : Migration
    {
        public override void Up() => Execute.WithConnection((connection, transaction) =>
        {
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = "DROP TABLE DoesNotExist";
            command.ExecuteNonQuery();
        });

        public override void Down()
        {
        }
    }

    private void ShouldCreateLogTable(Action<IServiceCollection> configure, Action<IServiceProvider> migrate)
    {
        RequireSqlServer();

        var services = new ServiceCollection();
        configure(services);

        // The other examples are in the same assembly.
        services.Configure<TypeFilterOptions>(o => o.Namespace = typeof(AddLogTable).Namespace);
        using var provider = services.BuildServiceProvider(true);
        migrate(provider);
        ShouldHaveTables("Log", "VersionInfo");
        Scalar<int>("SELECT COUNT(*) FROM VersionInfo").ShouldBe(1);
    }

    private void Run<TMigration>(Action<IMigrationRunner, IServiceScope> action, Action<IServiceCollection> configure = null)
    {
        var services = new ServiceCollection()
            .AddFluentMigratorCore()
            .ConfigureRunner(rb => (IsSqlServer ? rb.AddSqlServer() : rb.AddPostgres())
                .WithGlobalConnectionString(ConnectionString)
                .ScanIn(typeof(AddLogTable).Assembly).For.Migrations())
            .Configure<TypeFilterOptions>(o => o.Namespace = typeof(TMigration).Namespace);
        configure?.Invoke(services);
        using var provider = services.BuildServiceProvider(true);
        using var scope = provider.CreateScope();
        action(scope.ServiceProvider.GetRequiredService<IMigrationRunner>(), scope);
    }

    private void ShouldNotHaveTables(params string[] tables)
    {
        foreach (var table in tables)
        {
            Count("TABLES", $"TABLE_NAME = '{table}'").ShouldBe(0, table);
        }
    }

    /// <summary>Returns what <paramref name="action"/> writes to the console.</summary>
    private static string Output(Action action)
    {
        var console = System.Console.Out;
        using var writer = new StringWriter();
        System.Console.SetOut(writer);
        try
        {
            action();
        }
        finally
        {
            System.Console.SetOut(console);
        }

        return writer.ToString();
    }
}
