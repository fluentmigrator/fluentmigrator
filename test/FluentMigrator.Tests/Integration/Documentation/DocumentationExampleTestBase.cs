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

using DotNet.Testcontainers.Containers;

using System;
using System.Collections.Generic;
using System.Data.Common;
using System.IO;

using FluentMigrator.Runner;
using FluentMigrator.Runner.Conventions;
using FluentMigrator.Runner.Initialization;
using FluentMigrator.Runner.Processors;
using FluentMigrator.Tests.SyntaxRoots;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using Npgsql;

using NUnit.Framework;

using Shouldly;

namespace FluentMigrator.Tests.Integration.Documentation;

/// <summary>
/// Runs the migrations that the documentation shows, each test in a database of its own.
/// </summary>
[TestFixture(ProcessorIdConstants.SqlServer)]
[TestFixture(ProcessorIdConstants.PostgreSQL)]
[Category("Integration")]
[Category("Documentation")]
public abstract class DocumentationExampleTestBase
{
    private string _database;
    private string _serverConnectionString;

    protected DocumentationExampleTestBase(string databaseType)
    {
        IsSqlServer = databaseType == ProcessorIdConstants.SqlServer;
    }

    protected bool IsSqlServer { get; }

    /// <summary>The connection string of the test's own database.</summary>
    protected string ConnectionString { get; private set; }

    protected string True => IsSqlServer ? "1" : "true";

    protected string False => IsSqlServer ? "0" : "false";

    protected string Boolean => IsSqlServer ? "bit" : "boolean";

    protected string DateTimeType => IsSqlServer ? "datetime" : "timestamp";

    /// <summary>The SQL that the last call of <see cref="MigrateUp{TMigration}"/> or <see cref="Rollback{TMigration}"/> executed.</summary>
    protected IReadOnlyList<string> ExecutedSql { get; private set; }

    [SetUp]
    public void CreateDatabase()
    {
        var options = IsSqlServer ? IntegrationTestOptions.SqlServer2016 : IntegrationTestOptions.Postgres;
        options.IgnoreIfNotEnabled();

        // A name per test: a test that leaves a connection open can't drop its database, and only that test should fail.
        _database = "docs_" + Guid.NewGuid().ToString("N");
        _serverConnectionString = options.ConnectionString;
        ConnectionString = new DbConnectionStringBuilder
        {
            ConnectionString = options.ConnectionString,
            ["Database"] = _database,
            ["Pooling"] = false,
        }.ConnectionString;

        Execute(_serverConnectionString, $"CREATE DATABASE {_database}");
    }

    [TearDown]
    public void DropDatabase()
    {
        if (ConnectionString != null)
        {
            Execute(_serverConnectionString, $"DROP DATABASE {_database}");
        }
    }

    /// <summary>Runs the migrations in the namespace of <typeparamref name="TMigration"/>.</summary>
    protected void MigrateUp<TMigration>(Action<RunnerOptions> options = null)
        => Run<TMigration>(runner => runner.MigrateUp(), options);

    /// <summary>Runs the migrations in the namespace of <typeparamref name="TMigration"/>, up to <paramref name="version"/>.</summary>
    protected void MigrateUp<TMigration>(long version) => Run<TMigration>(runner => runner.MigrateUp(version));

    /// <summary>Rolls back the last migration in the namespace of <typeparamref name="TMigration"/>.</summary>
    protected void Rollback<TMigration>() => Run<TMigration>(runner => runner.Rollback(1));

    /// <summary>Returns the SQL of the migration's <c>Up</c> without executing it.</summary>
    protected IReadOnlyList<string> PreviewUp<TMigration>()
        where TMigration : IMigration, new()
        => Preview<TMigration>(runner => ((MigrationRunner)runner).Up(new TMigration()));

    /// <summary>Returns the SQL of the migration's <c>Down</c> without executing it.</summary>
    protected IReadOnlyList<string> PreviewDown<TMigration>()
        where TMigration : IMigration, new()
        => Preview<TMigration>(runner => ((MigrationRunner)runner).Down(new TMigration()));

    /// <summary>Skips the test on other databases than SQL Server.</summary>
    protected void RequireSqlServer()
    {
        if (!IsSqlServer)
        {
            Assert.Ignore("The SQL in this example is for SQL Server");
        }
    }

    /// <summary>Skips the test on other databases than PostgreSQL.</summary>
    protected void RequirePostgreSql()
    {
        if (IsSqlServer)
        {
            Assert.Ignore("The SQL in this example is for PostgreSQL");
        }
    }

    protected void Sql(string sql) => Execute(ConnectionString, sql);

    protected T Scalar<T>(string sql)
    {
        using var connection = Connect(ConnectionString);
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        var value = command.ExecuteScalar();
        return value is null or DBNull ? default : (T)Convert.ChangeType(value, Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T));
    }

    /// <summary>Counts the rows of a view of <c>INFORMATION_SCHEMA</c>.</summary>
    protected int Count(string view, string condition) => Scalar<int>($"SELECT COUNT(*) FROM INFORMATION_SCHEMA.{view} WHERE {condition}");

    protected void ShouldHaveTables(params string[] tables)
    {
        foreach (var table in tables)
        {
            Count("TABLES", $"TABLE_NAME = '{table}'").ShouldBe(1, table);
        }
    }

    protected int Indexes(string table)
        => Scalar<int>(IsSqlServer
            ? $"SELECT COUNT(*) FROM sys.indexes WHERE object_id = OBJECT_ID('{table}') AND name IS NOT NULL"
            : $"SELECT COUNT(*) FROM pg_indexes WHERE tablename = '{table}'");

    protected int Length(string table, string column)
        => Scalar<int>($"SELECT CHARACTER_MAXIMUM_LENGTH FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = '{table}' AND COLUMN_NAME = '{column}'");

    private IReadOnlyList<string> Preview<TMigration>(Action<IMigrationRunner> action)
    {
        Run<TMigration>(action, preview: true);
        return ExecutedSql;
    }

    private void Run<TMigration>(Action<IMigrationRunner> action, Action<RunnerOptions> options = null, bool preview = false)
    {
        var capture = new SqlCaptureLoggerProvider();
        ExecutedSql = capture.Sql;
        using var services = new ServiceCollection()
            .AddFluentMigratorCore()
            .ConfigureRunner(rb => (IsSqlServer ? rb.AddSqlServer() : rb.AddPostgres())
                .WithGlobalConnectionString(ConnectionString)
                .ScanIn(typeof(TMigration).Assembly).For.All())
            .Configure<TypeFilterOptions>(o => o.Namespace = typeof(TMigration).Namespace)
            .Configure(options ?? (_ => { }))
            .Configure<ProcessorOptions>(o =>
            {
                o.PreviewOnly = preview;
                o.ScriptTransactions = !preview;
            })
            .AddSingleton<ILoggerProvider>(capture)

            // Execute.Script finds the scripts of the examples here.
            .AddSingleton<IConventionSet>(new DefaultConventionSet(null, Path.Combine(AppContext.BaseDirectory, "execute-sql")))
            .BuildServiceProvider(true);
        using var scope = services.CreateScope();
        action(scope.ServiceProvider.GetRequiredService<IMigrationRunner>());
    }

    private void Execute(string connectionString, string sql)
    {
        using var connection = Connect(connectionString);
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    private DbConnection Connect(string connectionString)
    {
        DbConnection connection = IsSqlServer
            ? new Microsoft.Data.SqlClient.SqlConnection(connectionString)
            : new NpgsqlConnection(connectionString);
        connection.Open();
        return connection;
    }
}
