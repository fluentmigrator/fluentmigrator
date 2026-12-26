#region License
//
// Copyright (c) 2026, Fluent Migrator Project
//
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
//
//   http://www.apache.org/licenses/LICENSE-2.0
//
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.
//
#endregion

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

using FluentMigrator.Runner;
using FluentMigrator.Runner.Generators;
using FluentMigrator.Runner.Generators.DB2;
using FluentMigrator.Runner.Generators.Firebird;
using FluentMigrator.Runner.Generators.Hana;
using FluentMigrator.Runner.Generators.MySql;
using FluentMigrator.Runner.Generators.Oracle;
using FluentMigrator.Runner.Generators.Postgres;
using FluentMigrator.Runner.Generators.Redshift;
using FluentMigrator.Runner.Generators.Snowflake;
using FluentMigrator.Runner.Generators.SQLite;
using FluentMigrator.Runner.Generators.SqlServer;
using FluentMigrator.Runner.Initialization;
using FluentMigrator.Runner.Logging;
using FluentMigrator.Runner.Processors;
using FluentMigrator.Runner.Processors.Firebird;
using FluentMigrator.Runner.Processors.Postgres;
using FluentMigrator.Runner.Processors.Snowflake;
using FluentMigrator.Runner.Processors.SQLite;

using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using Moq;

using NUnit.Framework;

using Shouldly;

namespace FluentMigrator.Tests.Unit.ConnectionlessPreview
{
    /// <summary>
    /// Transaction statements in preview and connectionless scripts (#1047, #2529), and <c>NoConnection</c> selecting
    /// the connectionless processor (#2527).
    /// </summary>
    [TestFixture]
    [Category("ConnectionlessPreview")]
    public class ScriptTransactionTests
    {
        private const string BasicNamespace = "FluentMigrator.Tests.Unit.ConnectionlessPreview.ScriptTransactions.Basic";
        private const string WithoutTransactionNamespace = "FluentMigrator.Tests.Unit.ConnectionlessPreview.ScriptTransactions.WithoutTransaction";
        private const string WithFailingStatementNamespace = "FluentMigrator.Tests.Unit.ConnectionlessPreview.ScriptTransactions.WithFailingStatement";

        // The provider snapshots in ConnectionlessPreviewTests use this one.
        private static readonly string CreateTableNamespace = typeof(ConnectionlessPreviewTests.CreateTableMigration).Namespace;

        private string _directory;

        [SetUp]
        public void SetUp()
        {
            _directory = Path.Combine(Path.GetTempPath(), "fm-script-transactions-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_directory);
        }

        [TearDown]
        public void TearDown()
        {
            SqliteConnection.ClearAllPools();
            Directory.Delete(_directory, recursive: true);
        }

        private static IEnumerable<TestCaseData> GeneratorCases()
        {
            yield return Generator("SqlServer2000", new SqlServer2000Generator(), TransactionalDdl.Yes, "SET XACT_ABORT ON;", "BEGIN TRANSACTION;", "COMMIT TRANSACTION;", "ROLLBACK TRANSACTION;");
            yield return Generator("SqlServer2016", new SqlServer2016Generator(), TransactionalDdl.Yes, "SET XACT_ABORT ON;", "BEGIN TRANSACTION;", "COMMIT TRANSACTION;", "ROLLBACK TRANSACTION;");
            yield return Generator("Postgres", new PostgresGenerator(new PostgresQuoter(new PostgresOptions())), TransactionalDdl.Yes, null, "BEGIN;", "COMMIT;", "ROLLBACK;");
            yield return Generator("Redshift", new RedshiftGenerator(), TransactionalDdl.Yes, null, "BEGIN;", "COMMIT;", "ROLLBACK;");
            yield return Generator("SQLite", new SQLiteGenerator(), TransactionalDdl.Yes, null, "BEGIN TRANSACTION;", "COMMIT;", "ROLLBACK;");
            yield return Generator("MySql4", new MySql4Generator(), TransactionalDdl.No, null, "START TRANSACTION;", "COMMIT;", "ROLLBACK;");
            yield return Generator("MySql8", new MySql8Generator(), TransactionalDdl.No, null, "START TRANSACTION;", "COMMIT;", "ROLLBACK;");
            yield return Generator("Oracle", new OracleGenerator(), TransactionalDdl.No, null, null, "COMMIT;", "ROLLBACK;");
            yield return Generator("Snowflake", new SnowflakeGenerator(SnowflakeOptions.QuotingDisabled()), TransactionalDdl.No, null, "BEGIN TRANSACTION;", "COMMIT;", "ROLLBACK;");
            yield return Generator("Hana", new HanaGenerator(), TransactionalDdl.No, null, null, "COMMIT;", "ROLLBACK;");
        }

        [TestCaseSource(nameof(GeneratorCases))]
        public void EachGeneratorWritesItsDatabasesStatements(
            IMigrationGenerator generator,
            TransactionalDdl transactionalDdl,
            string prologue,
            string begin,
            string commit,
            string rollback)
        {
            var script = generator.ShouldBeAssignableTo<ITransactionScriptGenerator>();

            generator.ShouldBeAssignableTo<ITransactionalDdlSupport>().TransactionalDdl.ShouldBe(transactionalDdl);
            script.GenerateScriptPrologue().ShouldBe(prologue);
            script.GenerateBeginTransaction().ShouldBe(begin);
            script.GenerateCommitTransaction().ShouldBe(commit);
            script.GenerateRollbackTransaction().ShouldBe(rollback);
        }

        /// <summary>
        /// Not implemented yet, so their scripts have no transaction statements, only a comment that says so (#2540):
        /// Firebird needs commit points in the middle of a migration, and the DB2 rows of the ADR are still to be
        /// confirmed.
        /// </summary>
        [Test]
        public void FirebirdAndDb2DoNotScriptTransactionsYet()
        {
            new FirebirdGenerator(FirebirdOptions.StandardBehaviour()).ShouldNotBeAssignableTo<ITransactionScriptGenerator>();
            new Db2Generator().ShouldNotBeAssignableTo<ITransactionScriptGenerator>();
        }

        [Test]
        public void EachMigrationAndItsVersionRowShareOneBlock()
        {
            var run = Run(builder => builder.AddSQLite(), BasicNamespace, previewOnly: true, runner: PreviewFromNothing);

            var blocks = Blocks(run.Sql, "BEGIN TRANSACTION;", "COMMIT;");
            var createA = blocks.Single(b => b.Any(s => s.StartsWith("CREATE TABLE \"A\"")));
            createA.ShouldContain(s => s.StartsWith("INSERT INTO \"VersionInfo\"") && s.Contains("(1,"));
            createA.ShouldNotContain(s => s.Contains("(2,"));

            var insert = blocks.Single(b => b.Any(s => s.StartsWith("INSERT INTO \"A\"")));
            insert.ShouldContain(s => s.StartsWith("INSERT INTO \"VersionInfo\"") && s.Contains("(2,"));

            StatementsOutsideBlocks(run.Sql, "BEGIN TRANSACTION;", "COMMIT;").ShouldBeEmpty();
        }

        [Test]
        public void TransactionPerSessionWrapsTheWholeScriptInOneBlock()
        {
            var run = Run(
                builder => builder.AddSQLite(),
                BasicNamespace,
                previewOnly: true,
                runner: options =>
                {
                    PreviewFromNothing(options);
                    options.TransactionPerSession = true;
                });

            run.Sql.Count(s => s == "BEGIN TRANSACTION;").ShouldBe(1);
            run.Sql.Count(s => s == "COMMIT;").ShouldBe(1);
            run.Sql.First().ShouldBe("BEGIN TRANSACTION;");
            run.Sql.Last().ShouldBe("COMMIT;");
        }

        [Test]
        public void AMigrationWithoutTransactionStaysOutsideTheBlocks()
        {
            var run = Run(builder => builder.AddSQLite(), WithoutTransactionNamespace, previewOnly: true, runner: PreviewFromNothing);

            var outside = StatementsOutsideBlocks(run.Sql, "BEGIN TRANSACTION;", "COMMIT;");
            outside.ShouldContain("VACUUM");
            outside.ShouldContain(s => s.StartsWith("INSERT INTO \"VersionInfo\"") && s.Contains("(2,"));
            outside.ShouldNotContain(s => s.StartsWith("CREATE TABLE \"A\"") || s.StartsWith("CREATE TABLE \"B\""));
        }

        [Test]
        public void ScriptTransactionsOffGivesTheScriptOfEarlierVersions()
        {
            var with = Run(builder => builder.AddSQLite(), BasicNamespace, previewOnly: true, runner: PreviewFromNothing);
            var without = Run(builder => builder.AddSQLite(), BasicNamespace, previewOnly: true, runner: PreviewFromNothing, scriptTransactions: false);

            without.Sql.ShouldNotContain("BEGIN TRANSACTION;");
            without.Sql.ShouldNotContain("COMMIT;");
            without.Sql.ShouldBe(with.Sql.Where(s => s != "BEGIN TRANSACTION;" && s != "COMMIT;").ToList());
        }

        [Test]
        public void SqlServerScriptsStartWithXactAbortAndSayHowToStopAtTheFirstError()
        {
            var run = Run(builder => builder.AddSqlServer2016(), BasicNamespace, previewOnly: true, runner: PreviewFromNothing);

            run.Sql.First().ShouldBe("SET XACT_ABORT ON;");
            run.Sql.Count(s => s == "SET XACT_ABORT ON;").ShouldBe(1);
            run.Sql[1].ShouldBe("BEGIN TRANSACTION;");
            run.Say.ShouldContain(s => s.Contains("sqlcmd -b"));
        }

        [Test]
        public void ADatabaseWhoseDdlCommitsGetsACommentInsteadOfBlocks()
        {
            var run = Run(builder => builder.AddMySql5(), BasicNamespace, previewOnly: true, runner: PreviewFromNothing);

            run.Sql.ShouldNotContain("START TRANSACTION;");
            run.Sql.ShouldNotContain("COMMIT;");
            run.Say.Count(s => s.Contains("commits each DDL statement on its own")).ShouldBe(1);
        }

        /// <summary>
        /// The same comment through the connectionless processor and through SAP HANA's own (#2540). No SAP HANA database
        /// has run the script.
        /// </summary>
        [Test]
        public void HanaScriptsSayThatDdlCommitsOnItsOwn()
        {
            const string comment = "Hana commits each DDL statement on its own, so the migrations in this script are not wrapped in transactions.";

            var connectionless = Run(builder => builder.AddHana8(), BasicNamespace, previewOnly: true, runner: PreviewFromNothing);
            connectionless.Script.First().ShouldBe(comment);
            connectionless.Script.Skip(1).ShouldBe(connectionless.Sql);
            connectionless.Sql.ShouldNotContain("COMMIT;");

            var off = Run(builder => builder.AddHana8(), BasicNamespace, previewOnly: true, runner: PreviewFromNothing, scriptTransactions: false);
            off.Script.ShouldBe(connectionless.Sql);

            PreviewThroughTheProcessor(builder => builder.AddHana8(), scriptTransactions: true).ShouldBe(new[] { comment, "FIRST", "SECOND" });
            PreviewThroughTheProcessor(builder => builder.AddHana8(), scriptTransactions: false).ShouldBe(new[] { "FIRST", "SECOND" });
        }

        /// <summary>
        /// SQL*Plus returns 0 after an error without <c>FAILURE</c>, and commits without <c>ROLLBACK</c>.
        /// </summary>
        [Test]
        public void OracleScriptsSayHowToStopWithAFailureStatus()
        {
            var run = Run(builder => builder.AddOracleManaged(), BasicNamespace, previewOnly: true, runner: PreviewFromNothing);

            run.Say.ShouldContain(s => s.Contains("WHENEVER SQLERROR EXIT FAILURE ROLLBACK"));
        }

        [Test]
        public void FirebirdScriptsStayAsTheyWere()
        {
            var run = Run(builder => builder.AddFirebird(), BasicNamespace, previewOnly: true, runner: PreviewFromNothing);

            run.Sql.ShouldNotContain(s => s.StartsWith("COMMIT") || s.StartsWith("SET TRANSACTION"));
        }

        private static IEnumerable<TestCaseData> ProvidersWithoutScriptedTransactions()
        {
            yield return Provider(
                "DB2",
                builder => builder.AddDb2(),
                "CREATE TABLE Users (Id INTEGER NOT NULL, Name VARGRAPHIC(100) NOT NULL, CONSTRAINT PK_Users PRIMARY KEY (Id));",
                "INSERT INTO VersionInfo (Version, AppliedOn, Description) VALUES (1, (CURRENT_TIMESTAMP - CURRENT_TIMEZONE), 'CreateTableMigration');");
            yield return Provider(
                "DB2 iSeries",
                builder => builder.AddDb2ISeries(),
                "CREATE TABLE Users (Id INTEGER NOT NULL, Name VARGRAPHIC(100) CCSID 1200 NOT NULL, CONSTRAINT PK_Users PRIMARY KEY (Id));",
                "INSERT INTO VersionInfo (Version, AppliedOn, Description) VALUES (1, (CURRENT_TIMESTAMP - CURRENT_TIMEZONE), 'CreateTableMigration');");
            yield return Provider(
                "Firebird",
                builder => builder.AddFirebird(),
                "CREATE TABLE Users (Id INTEGER NOT NULL, Name VARCHAR(100) NOT NULL, CONSTRAINT PK_Users PRIMARY KEY (Id));",
                "INSERT INTO VersionInfo (Version, AppliedOn, Description) VALUES (1, CURRENT_TIMESTAMP, 'CreateTableMigration');");

            static TestCaseData Provider(string databaseType, Action<IMigrationRunnerBuilder> configure, params string[] statements) =>
                new TestCaseData(configure, databaseType, statements).SetArgDisplayNames(databaseType);
        }

        /// <summary>
        /// A script that FluentMigrator can't write transaction statements for says so, once, before its first statement
        /// (#2540).
        /// </summary>
        [TestCaseSource(nameof(ProvidersWithoutScriptedTransactions))]
        public void AScriptWithoutTransactionStatementsSaysSo(
            Action<IMigrationRunnerBuilder> configureProvider,
            string databaseType,
            string[] statements)
        {
            var expected = new[] { NoTransactionsComment(databaseType) }.Concat(statements).ToList();

            var preview = Run(configureProvider, CreateTableNamespace, previewOnly: true, runner: options => options.NoConnection = true);
            preview.Script.ShouldBe(expected);

            // Without preview mode the connectionless processor still executes nothing.
            var connectionless = Run(configureProvider, CreateTableNamespace, previewOnly: false, runner: options => options.NoConnection = true);
            connectionless.Script.ShouldBe(expected);
        }

        /// <summary>
        /// The user asked for no transactions, so there is nothing to point out.
        /// </summary>
        [TestCaseSource(nameof(ProvidersWithoutScriptedTransactions))]
        public void ScriptTransactionsOffLeavesTheCommentOut(
            Action<IMigrationRunnerBuilder> configureProvider,
            string databaseType,
            string[] statements)
        {
            var run = Run(
                configureProvider,
                CreateTableNamespace,
                previewOnly: true,
                runner: options => options.NoConnection = true,
                scriptTransactions: false);

            run.Script.ShouldBe(statements);
        }

        [TestCaseSource(nameof(ProvidersWithoutScriptedTransactions))]
        public void TheCommentAppearsOnceInAScriptWithMoreMigrations(
            Action<IMigrationRunnerBuilder> configureProvider,
            string databaseType,
            string[] statements)
        {
            var run = Run(configureProvider, BasicNamespace, previewOnly: true, runner: PreviewFromNothing);

            run.Script.First().ShouldBe(NoTransactionsComment(databaseType));
            run.Script.Skip(1).ShouldBe(run.Sql);
        }

        /// <summary>
        /// A preview through the database's own processor says the same, and opens no connection to do so.
        /// </summary>
        [TestCaseSource(nameof(ProvidersWithoutScriptedTransactions))]
        public void APreviewThroughTheDatabasesProcessorSaysSoToo(
            Action<IMigrationRunnerBuilder> configureProvider,
            string databaseType,
            string[] statements)
        {
            PreviewThroughTheProcessor(configureProvider, scriptTransactions: true).ShouldBe(new[] { NoTransactionsComment(databaseType), "FIRST", "SECOND" });
            PreviewThroughTheProcessor(configureProvider, scriptTransactions: false).ShouldBe(new[] { "FIRST", "SECOND" });
        }

        [Test]
        public void AScriptWithTransactionStatementsOrItsOwnCommentDoesNotSaySo()
        {
            var sqlite = Run(builder => builder.AddSQLite(), BasicNamespace, previewOnly: true, runner: PreviewFromNothing);
            var mySql = Run(builder => builder.AddMySql5(), BasicNamespace, previewOnly: true, runner: PreviewFromNothing);

            sqlite.Script.ShouldBe(sqlite.Sql);
            mySql.Script.ShouldNotContain(NoTransactionsComment("MySql5"));
            mySql.Script.Skip(1).ShouldBe(mySql.Sql);
        }

        /// <summary>
        /// #2527: with <c>NoConnection</c> and a connection string, and without preview mode, the runner used the real
        /// processor and ran every migration again. Now nothing touches the database.
        /// </summary>
        [Test]
        public void NoConnectionWithAConnectionStringUsesTheConnectionlessProcessor()
        {
            var database = Path.Combine(_directory, "untouched.db");

            var run = Run(
                builder => builder.AddSQLite(),
                BasicNamespace,
                previewOnly: false,
                runner: options => options.NoConnection = true,
                connectionString: $"Data Source={database}");

            run.Processor.ShouldBeOfType<ConnectionlessProcessor>();
            File.Exists(database).ShouldBeFalse();
            run.Sql.ShouldContain(s => s.StartsWith("CREATE TABLE \"A\""));
            run.Sql.ShouldContain("BEGIN TRANSACTION;");
        }

        /// <summary>
        /// The title of #1047: a preview through the real processor, with a connection to an empty database, writes the
        /// same script as a connectionless preview from nothing.
        /// </summary>
        [Test]
        public void PreviewWithAConnectionWritesTheSameScriptAsWithout()
        {
            var connectionless = Run(builder => builder.AddSQLite(), BasicNamespace, previewOnly: true, runner: PreviewFromNothing);
            var database = Path.Combine(_directory, "preview.db");

            var connected = Run(builder => builder.AddSQLite(), BasicNamespace, previewOnly: true, connectionString: $"Data Source={database}");

            connected.Processor.ShouldBeOfType<SQLiteProcessor>();
            connected.Sql.ShouldBe(connectionless.Sql);
        }

        /// <summary>
        /// A connected run logs the statements of the transactions it begins and commits through ADO.NET, and not the
        /// connection test, so its output is the script a connectionless preview from nothing writes.
        /// </summary>
        [Test]
        public void ARunAgainstAnEmptyDatabaseLogsTheSameScript()
        {
            var connectionless = Run(builder => builder.AddSQLite(), BasicNamespace, previewOnly: true, runner: PreviewFromNothing);
            var database = Path.Combine(_directory, "run.db");

            var connected = Run(builder => builder.AddSQLite(), BasicNamespace, previewOnly: false, connectionString: $"Data Source={database}");

            connected.Processor.ShouldBeOfType<SQLiteProcessor>();
            connected.Sql.ShouldBe(connectionless.Sql);
            Query(database, "SELECT COUNT(*) FROM \"A\"").ShouldBe(1L);
        }

        [Test]
        public void TheScriptRuns()
        {
            var script = Run(builder => builder.AddSQLite(), BasicNamespace, previewOnly: true, runner: PreviewFromNothing);
            var database = Path.Combine(_directory, "script.db");

            Execute(database, script.Sql);

            Query(database, "SELECT COUNT(*) FROM \"A\"").ShouldBe(1L);
            Query(database, "SELECT COUNT(*) FROM \"VersionInfo\" WHERE \"Version\" IN (1, 2)").ShouldBe(2L);
        }

        /// <summary>
        /// Run so that it stops at the first error, as <c>sqlite3 -bail</c> does, the script leaves nothing of the
        /// migration that failed: its block never reaches <c>COMMIT</c>.
        /// </summary>
        [Test]
        public void AMigrationThatFailsInTheScriptLeavesNothingBehind()
        {
            var script = Run(builder => builder.AddSQLite(), WithFailingStatementNamespace, previewOnly: true, runner: PreviewFromNothing);
            var database = Path.Combine(_directory, "failing.db");

            Should.Throw<SqliteException>(() => Execute(database, script.Sql));

            Query(database, "SELECT COUNT(*) FROM sqlite_master WHERE name = 'A'").ShouldBe(1L);
            Query(database, "SELECT COUNT(*) FROM sqlite_master WHERE name = 'B'").ShouldBe(0L);
            Query(database, "SELECT COUNT(*) FROM \"VersionInfo\" WHERE \"Version\" = 2").ShouldBe(0L);
        }

        private static IEnumerable<TestCaseData> HeaderCases()
        {
            yield return new TestCaseData(new SqlServer2016Generator()).SetArgDisplayNames("SqlServer2016");
            yield return new TestCaseData(new PostgresGenerator(new PostgresQuoter(new PostgresOptions()))).SetArgDisplayNames("Postgres");
            yield return new TestCaseData(new SQLiteGenerator()).SetArgDisplayNames("SQLite");
            yield return new TestCaseData(new MySql5Generator()).SetArgDisplayNames("MySql5");
        }

        /// <summary>
        /// A connected run logs what a preview writes, header included: the stop-on-error advice, the prologue
        /// (<c>SET XACT_ABORT ON;</c> on SQL Server) or, where DDL commits on its own, the comment saying so. Without the
        /// prologue, the output of a connected SQL Server run could commit half a migration when it is run again.
        /// The header messages have their own event id there, so that the console can leave them out (#2563).
        /// </summary>
        [TestCaseSource(nameof(HeaderCases))]
        public void AConnectedRunLogsTheScriptAPreviewWrites(IMigrationGenerator generator)
        {
            var preview = new Captured();
            var previewWriter = new TransactionScriptWriter(
                generator, new CaptureLoggerProvider(preview).CreateLogger("preview"), new ProcessorOptions(), () => "Db");
            previewWriter.Begin();
            previewWriter.Commit();
            previewWriter.Begin();
            previewWriter.Rollback();

            var connected = new Captured();
            var connectedWriter = new TransactionScriptWriter(
                generator, new CaptureLoggerProvider(connected).CreateLogger("connected"), new ProcessorOptions(), () => "Db");
            connectedWriter.LogBegin();
            connectedWriter.LogCommit();
            connectedWriter.LogBegin();
            connectedWriter.LogRollback();

            connected.Sql.ShouldBe(preview.Sql);
            connected.ScriptHeader.ShouldBe(preview.Say);
            connected.ScriptHeader.ShouldNotBeEmpty();
            connected.Say.ShouldBeEmpty();
            preview.ScriptHeader.ShouldBeEmpty();
        }

        /// <summary>
        /// The advice on running the script belongs in the output file of a connected run, and in a preview. On the console
        /// of a live run there is no script to run (#2563).
        /// </summary>
        [TestCaseSource(nameof(HeaderCases))]
        public void AConnectedRunWritesTheHeaderToTheScriptAndNotToTheConsole(IMigrationGenerator generator)
        {
            var advice = ((ITransactionScriptGenerator)generator).StopOnErrorAdvice;

            var connected = WriteWithRealLoggers(generator, writer => writer.LogBegin());
            connected.Script.ShouldContain(advice);
            connected.Console.ShouldBeEmpty();

            var preview = WriteWithRealLoggers(generator, writer => writer.Begin());
            preview.Script.ShouldBe(connected.Script);
            preview.Console.ShouldContain(advice);
        }

        [Test]
        public void AConnectedSqlServerRunStartsWithXactAbort()
        {
            var connected = new Captured();
            var writer = new TransactionScriptWriter(
                new SqlServer2016Generator(), new CaptureLoggerProvider(connected).CreateLogger("connected"), new ProcessorOptions(), () => "SqlServer2016");

            writer.LogBegin();
            writer.LogCommit();
            writer.LogBegin();
            writer.LogCommit();

            connected.Sql.ShouldBe(new[] { "SET XACT_ABORT ON;", "BEGIN TRANSACTION;", "COMMIT TRANSACTION;", "BEGIN TRANSACTION;", "COMMIT TRANSACTION;" });
        }

        [Test]
        public void ScriptTransactionsOffLeavesTheConnectedLogAlone()
        {
            var connected = new Captured();
            var writer = new TransactionScriptWriter(
                new SqlServer2016Generator(),
                new CaptureLoggerProvider(connected).CreateLogger("connected"),
                new ProcessorOptions { ScriptTransactions = false },
                () => "SqlServer2016");

            writer.LogBegin();
            writer.LogCommit();

            connected.Sql.ShouldBeEmpty();
            connected.Say.ShouldBeEmpty();
            connected.ScriptHeader.ShouldBeEmpty();
        }

        [Test]
        public void InPreviewTheScopeHandlerBeginsTransactionsOnlyForAProcessorThatScriptsThem()
        {
            var options = new ProcessorOptions { PreviewOnly = true };

            var scripting = new Mock<IMigrationProcessor>();
            scripting.As<ITransactionScriptingProcessor>().Setup(p => p.ScriptsTransactions).Returns(true);
            using (new MigrationScopeHandler(scripting.Object, options).CreateOrWrapMigrationScope())
            {
            }

            scripting.Verify(p => p.BeginTransaction(), Times.Once);

            var other = new Mock<IMigrationProcessor>();
            using (new MigrationScopeHandler(other.Object, options).CreateOrWrapMigrationScope())
            {
            }

            other.Verify(p => p.BeginTransaction(), Times.Never);
        }

        private static void PreviewFromNothing(RunnerOptions options)
        {
            options.NoConnection = true;
            options.PreviewFromNothing = true;
        }

        private static List<string> PreviewThroughTheProcessor(Action<IMigrationRunnerBuilder> configureProvider, bool scriptTransactions)
        {
            var captured = new Captured();
            using var serviceProvider = new ServiceCollection()
                .AddFluentMigratorCore()
                .AddSingleton<ILoggerProvider>(new CaptureLoggerProvider(captured))
                .Configure<ProcessorOptions>(
                    options =>
                    {
                        options.PreviewOnly = true;
                        options.ScriptTransactions = scriptTransactions;
                        options.ConnectionString = "No connection is opened";
                    })
                .ConfigureRunner(configureProvider)
                .BuildServiceProvider();
            using var scope = serviceProvider.CreateScope();
            var processor = scope.ServiceProvider.GetRequiredService<IMigrationProcessor>();

            processor.ShouldNotBeOfType<ConnectionlessProcessor>();
            processor.BeginTransaction();
            processor.Execute("FIRST");
            processor.Execute("SECOND");
            processor.CommitTransaction();

            return captured.Script;
        }

        private static string NoTransactionsComment(string databaseType)
        {
            return $"This script has no transaction statements for {databaseType}. An error partway can leave the earlier statements in place, so run it with a client that stops at the first error.";
        }

        private static List<List<string>> Blocks(IReadOnlyList<string> sql, string begin, string commit)
        {
            var blocks = new List<List<string>>();
            List<string> current = null;
            foreach (var statement in sql)
            {
                if (statement == begin)
                {
                    current.ShouldBeNull("a block began inside another");
                    current = new List<string>();
                }
                else if (statement == commit)
                {
                    current.ShouldNotBeNull("a commit without a block");
                    blocks.Add(current);
                    current = null;
                }
                else
                {
                    current?.Add(statement);
                }
            }

            current.ShouldBeNull("a block was never committed");
            return blocks;
        }

        private static List<string> StatementsOutsideBlocks(IReadOnlyList<string> sql, string begin, string commit)
        {
            var outside = new List<string>();
            var inBlock = false;
            foreach (var statement in sql)
            {
                if (statement == begin)
                {
                    inBlock = true;
                }
                else if (statement == commit)
                {
                    inBlock = false;
                }
                else if (!inBlock && !string.IsNullOrWhiteSpace(statement))
                {
                    outside.Add(statement);
                }
            }

            return outside;
        }

        private static void Execute(string database, IEnumerable<string> statements)
        {
            using var connection = new SqliteConnection($"Data Source={database};Pooling=False");
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = string.Join(Environment.NewLine, statements);
            command.ExecuteNonQuery();
        }

        private static object Query(string database, string sql)
        {
            using var connection = new SqliteConnection($"Data Source={database};Pooling=False");
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = sql;
            return command.ExecuteScalar();
        }

        private static Captured Run(
            Action<IMigrationRunnerBuilder> configureProvider,
            string migrationNamespace,
            bool previewOnly,
            Action<RunnerOptions> runner = null,
            string connectionString = null,
            bool scriptTransactions = true)
        {
            var captured = new Captured();
            var services = new ServiceCollection()
                .AddFluentMigratorCore()
                .AddSingleton<ILoggerProvider>(new CaptureLoggerProvider(captured))
                .Configure<RunnerOptions>(options => runner?.Invoke(options))
                .Configure<ProcessorOptions>(
                    options =>
                    {
                        options.PreviewOnly = previewOnly;
                        options.ScriptTransactions = scriptTransactions;
                        options.ConnectionString = connectionString;
                    })
                .Configure<TypeFilterOptions>(options => options.Namespace = migrationNamespace)
                .ConfigureRunner(
                    builder =>
                    {
                        configureProvider(builder);
                        builder.WithMigrationsIn(typeof(ScriptTransactionTests).Assembly);
                    });

            using var serviceProvider = services.BuildServiceProvider();
            using (var scope = serviceProvider.CreateScope())
            {
                captured.Processor = scope.ServiceProvider.GetRequiredService<IProcessorAccessor>().Processor;
                scope.ServiceProvider.GetRequiredService<IMigrationRunner>().MigrateUp();
            }

            return captured;
        }

        private static (string Script, string Console) WriteWithRealLoggers(
            IMigrationGenerator generator,
            Action<TransactionScriptWriter> write)
        {
            using var script = new StringWriter();
            using var console = new StringWriter();
            using var scriptProvider = new SqlScriptFluentMigratorLoggerProvider(script, disposeWriter: false);
            using var loggerFactory = new LoggerFactory();
            loggerFactory.AddProvider(scriptProvider);
            loggerFactory.AddProvider(new RunnerLoggerProvider(console));

            write(new TransactionScriptWriter(generator, loggerFactory.CreateLogger("test"), new ProcessorOptions(), () => "Db"));

            return (script.ToString(), console.ToString());
        }

        private static TestCaseData Generator(
            string name,
            IMigrationGenerator generator,
            TransactionalDdl transactionalDdl,
            string prologue,
            string begin,
            string commit,
            string rollback)
        {
            return new TestCaseData(generator, transactionalDdl, prologue, begin, commit, rollback).SetArgDisplayNames(name);
        }

        private sealed class Captured
        {
            public IMigrationProcessor Processor { get; set; }

            public List<string> Sql { get; } = new List<string>();

            public List<string> Say { get; } = new List<string>();

            public List<string> ScriptHeader { get; } = new List<string>();

            /// <summary>
            /// Gets the statements and the comment on why there are no transaction statements, in the order of the script.
            /// </summary>
            public List<string> Script { get; } = new List<string>();
        }

        // What FluentMigratorConsoleLogger does, without the colors and the process-wide console.
        private sealed class RunnerLoggerProvider : ILoggerProvider
        {
            private readonly ILogger _logger;

            public RunnerLoggerProvider(TextWriter output)
            {
                _logger = new FluentMigratorRunnerLogger(output, output, new FluentMigratorLoggerOptions());
            }

            public ILogger CreateLogger(string categoryName) => _logger;

            public void Dispose()
            {
            }
        }

        private sealed class CaptureLoggerProvider : ILoggerProvider
        {
            private readonly ILogger _logger;

            public CaptureLoggerProvider(Captured captured)
            {
                _logger = new CaptureLogger(captured);
            }

            public ILogger CreateLogger(string categoryName) => _logger;

            public void Dispose()
            {
            }

            private sealed class CaptureLogger : ILogger
            {
                private readonly Captured _captured;

                public CaptureLogger(Captured captured)
                {
                    _captured = captured;
                }

                public IDisposable BeginScope<TState>(TState state) => null;

                public bool IsEnabled(LogLevel logLevel) => true;

                public void Log<TState>(
                    LogLevel logLevel,
                    EventId eventId,
                    TState state,
                    Exception exception,
                    Func<TState, Exception, string> formatter)
                {
                    var message = formatter(state, exception);
                    if (eventId == RunnerEventIds.Sql)
                    {
                        if (!string.IsNullOrWhiteSpace(message))
                        {
                            _captured.Sql.Add(message.Trim());
                            _captured.Script.Add(message.Trim());
                        }
                    }
                    else if (eventId == RunnerEventIds.Say)
                    {
                        _captured.Say.Add(message);
                        if (message.Contains("no transaction statements") || message.Contains("commits each DDL statement on its own"))
                        {
                            _captured.Script.Add(message);
                        }
                    }
                    else if (eventId == RunnerEventIds.ScriptHeader)
                    {
                        _captured.ScriptHeader.Add(message);
                    }
                }
            }
        }
    }
}

namespace FluentMigrator.Tests.Unit.ConnectionlessPreview.ScriptTransactions.Basic
{
    // Separate namespaces, so the provider snapshots in ConnectionlessPreviewTests don't pick these up.
    [Migration(1)]
    public class CreateA : Migration
    {
        public override void Up() => Create.Table("A").WithColumn("Id").AsInt32().PrimaryKey();

        public override void Down() => Delete.Table("A");
    }

    [Migration(2)]
    public class InsertIntoA : Migration
    {
        public override void Up() => Insert.IntoTable("A").Row(new { Id = 1 });

        public override void Down() => Delete.FromTable("A").Row(new { Id = 1 });
    }
}

namespace FluentMigrator.Tests.Unit.ConnectionlessPreview.ScriptTransactions.WithoutTransaction
{
    [Migration(1)]
    public class CreateA : Migration
    {
        public override void Up() => Create.Table("A").WithColumn("Id").AsInt32().PrimaryKey();

        public override void Down() => Delete.Table("A");
    }

    // SQLite refuses VACUUM inside a transaction.
    [Migration(2, TransactionBehavior.None)]
    public class Vacuum : Migration
    {
        public override void Up() => Execute.Sql("VACUUM");

        public override void Down()
        {
        }
    }

    [Migration(3)]
    public class CreateB : Migration
    {
        public override void Up() => Create.Table("B").WithColumn("Id").AsInt32().PrimaryKey();

        public override void Down() => Delete.Table("B");
    }
}

namespace FluentMigrator.Tests.Unit.ConnectionlessPreview.ScriptTransactions.WithFailingStatement
{
    [Migration(1)]
    public class CreateA : Migration
    {
        public override void Up() => Create.Table("A").WithColumn("Id").AsInt32().PrimaryKey();

        public override void Down() => Delete.Table("A");
    }

    // Creates B, then fails: a script that stops at the error must not leave B behind.
    [Migration(2)]
    public class CreateBThenFail : Migration
    {
        public override void Up()
        {
            Create.Table("B").WithColumn("Id").AsInt32().PrimaryKey();
            Execute.Sql("INSERT INTO \"Missing\" VALUES (1);");
        }

        public override void Down() => Delete.Table("B");
    }
}
