#region License
// Copyright (c) 2007-2024, Fluent Migrator Project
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

#if !NETFRAMEWORK
using System.IO;

using FluentMigrator.Builders.Create.Index;
using FluentMigrator.DotNet.Cli;
using FluentMigrator.DotNet.Cli.Commands;
using FluentMigrator.Expressions;
using FluentMigrator.Runner.Generators;
using FluentMigrator.Runner.Generators.Oracle;
using FluentMigrator.Runner.Logging;
using FluentMigrator.Runner.Processors;
using FluentMigrator.Runner.Processors.Oracle;
using FluentMigrator.Runner.Processors.SQLite;

using McMaster.Extensions.CommandLineUtils;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using NUnit.Framework;

using Shouldly;

namespace FluentMigrator.Tests.Unit.Commands
{
    [TestFixture]
    public class GeneratorSelectionTests
    {
        [TestCase("PostgreSQL11_0", "PostgreSQL15_0", true, true)]
        [TestCase("PostgreSQL11_0", "PostgreSQL15_0", false, true)]
        [TestCase("PostgreSQL15_0", "PostgreSQL11_0", true, false)]
        [TestCase("PostgreSQL15_0", "PostgreSQL11_0", false, false)]
        public void ExplicitGeneratorControlsIndexSql(string processorId, string generatorId, bool noConnection, bool nullsNotDistinct)
        {
            using var sql = new StringWriter();
            using var serviceProvider = CreateServices(noConnection
                ? new[] { "-p", processorId, "--generator", generatorId, "--no-connection" }
                : new[] { "-p", processorId, "--generator", generatorId, "-c", "Host=unused", "--preview" });
            serviceProvider.GetRequiredService<ILoggerFactory>().AddProvider(new SqlScriptFluentMigratorLoggerProvider(sql, disposeWriter: false));
            var processor = serviceProvider.GetRequiredService<IProcessorAccessor>().Processor;
            var expression = new CreateIndexExpression { Index = { Name = "uq_items_code" } };
            new CreateIndexExpressionBuilder(expression).OnTable("items").OnColumn("code").Unique().NullsNotDistinct();

            processor.Process(expression);

            processor.DatabaseType.ShouldBe(processorId);
            (processor is ConnectionlessProcessor).ShouldBe(noConnection);
            var statement = sql.ToString();
            statement.ShouldContain("CREATE UNIQUE INDEX");
            statement.Contains("NULLS NOT DISTINCT").ShouldBe(nullsNotDistinct);
        }

        [Test]
        public void ConnectionlessOverrideLeavesTheRegisteredDriverUnchanged()
        {
            using var serviceProvider = CreateServices("-p", "Oracle12cManaged", "--generator", "Oracle", "--no-connection");
            var processor = serviceProvider.GetRequiredService<IProcessorAccessor>().Processor.ShouldBeOfType<ConnectionlessProcessor>();

            processor.Generator.ShouldBeOfType<OracleGenerator>();
            serviceProvider.GetRequiredService<Oracle12CManagedProcessor>().Generator.ShouldBeOfType<Oracle12CGenerator>();
        }

        [TestCase("SqlServer2016", "PostgreSQL15_0", false)]
        [TestCase("SQLite", "SqlServer2016", true)]
        [TestCase("SqlServer2016", null, true)]
        public void OutputSeparatorsFollowTheSqlDialect(string processorId, string generatorId, bool expectedGo)
        {
            using var services = CreateServices(generatorId is null
                ? new[] { "-p", processorId, "--output=script.sql" }
                : new[] { "-p", processorId, "--generator", generatorId, "--output=script.sql" });
            var options = services.GetRequiredService<IOptions<LogFileFluentMigratorLoggerOptions>>().Value;
            options.OutputGoBetweenStatements.ShouldBe(expectedGo);
        }

        [Test]
        public void PreviewUsesTheSelectedDialectAfterReadingDriverTransactionSupport()
        {
            using var sql = new StringWriter();
            using var services = CreateServices("-p", "SQLite", "--generator", "SqlServer2016", "-c", "Data Source=:memory:", "--preview");
            services.GetRequiredService<ILoggerFactory>().AddProvider(new SqlScriptFluentMigratorLoggerProvider(sql, disposeWriter: false));
            var driver = services.GetRequiredService<SQLiteProcessor>();
            _ = driver.ScriptsTransactions;

            var processor = services.GetRequiredService<IProcessorAccessor>().Processor;
            processor.ShouldBeSameAs(driver);
            driver.WriteScriptHeader();

            sql.ToString().ShouldContain("SET XACT_ABORT ON;");
        }

        [TestCase(true)]
        [TestCase(false)]
        public void TransactionAdviceNamesTheDialectWithoutChangingTheProcessorId(bool noConnection)
        {
            using var sql = new StringWriter();
            using var services = CreateServices(noConnection
                ? new[] { "-p", "SQLite", "--generator", "Oracle", "--no-connection" }
                : new[] { "-p", "SQLite", "--generator", "Oracle", "-c", "Data Source=:memory:", "--preview" });
            services.GetRequiredService<ILoggerFactory>().AddProvider(new SqlScriptFluentMigratorLoggerProvider(sql, disposeWriter: false));
            var processor = services.GetRequiredService<IProcessorAccessor>().Processor;

            ((IScriptingProcessor)processor).WriteScriptHeader();

            processor.DatabaseType.ShouldBe("SQLite");
            sql.ToString().ShouldContain("Oracle commits each DDL statement");
        }

        [TestCase(true)]
        [TestCase(false)]
        public void CannotChangeTheDialectDuringATransaction(bool preview)
        {
            using var services = CreateServices(preview
                ? new[] { "-p", "SQLite", "--generator", "SqlServer2016", "-c", "Data Source=:memory:", "--preview" }
                : new[] { "-p", "SQLite", "--generator", "SqlServer2016", "-c", "Data Source=:memory:" });
            var driver = services.GetRequiredService<SQLiteProcessor>();
            driver.BeginTransaction();
            try
            {
                Assert.That(
                    () => services.GetRequiredService<IProcessorAccessor>(),
                    Throws.InvalidOperationException.With.Message.Contains("transaction"));
            }
            finally
            {
                driver.RollbackTransaction();
            }
        }

        [Test]
        public void ProcessorSelectionRejectsAnUnknownGenerator()
        {
            using var services = CreateServices("-p", "SQLite", "--generator", "Unknown", "--no-connection");

            Assert.That(
                () => services.GetRequiredService<IProcessorAccessor>(),
                Throws.InvalidOperationException.With.Message.Contains("with the ID Unknown"));
        }

        private static ServiceProvider CreateServices(params string[] args)
        {
            var app = new CommandLineApplication<Migrate>();
            app.Conventions.UseDefaultConventions();
            app.Parse(args);
            app.Model.TargetAssemblies = new string[0];
            return Setup.BuildServiceProvider(MigratorOptions.CreateMigrateUp(app.Model), PhysicalConsole.Singleton);
        }

        [TestCase("Oracle12cManaged", null, "Oracle12C")]
        [TestCase("Oracle12cManaged", "Oracle", "Oracle")]
        [TestCase("Oracle12cManaged", "Oracle12c", "Oracle12C")]
        [TestCase("Oracle12c", null, "Oracle12C")]
        [TestCase("DotConnectOracle", null, "Oracle")]
        [TestCase("DotConnectOracle12c", null, "Oracle12C")]
        [TestCase("OracleManaged", null, "OracleManaged")]
        [TestCase("SQLite", null, "SQLite")]
        [TestCase("SQLite", "SqlServer2016", "SqlServer2016")]
        public void SelectsTheExpectedGenerator(string processor, string generator, string expectedGeneratorType)
        {
            var command = new Migrate { ProcessorType = processor, GeneratorType = generator, TargetAssemblies = new string[0] };
            var options = MigratorOptions.CreateMigrateUp(command);

            using var serviceProvider = Setup.BuildServiceProvider(options, PhysicalConsole.Singleton);
            var selected = serviceProvider.GetRequiredService<IGeneratorAccessor>().Generator;

            selected.GetType().Name.ShouldBe(expectedGeneratorType + "Generator");
        }
    }
}
#endif
