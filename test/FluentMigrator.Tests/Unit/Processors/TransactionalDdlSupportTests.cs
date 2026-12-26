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

using FluentMigrator.Runner;
using FluentMigrator.Runner.Generators;
using FluentMigrator.Runner.Processors;
using FluentMigrator.Runner.Processors.Firebird;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using Moq;

using NUnit.Framework;

using Shouldly;

namespace FluentMigrator.Tests.Unit.Processors
{
    /// <summary>
    /// Whether DDL is rolled back with the transaction: the generator answers for the database, the processor for a live
    /// run (#2543). <c>ScriptTransactionTests</c> covers the generators.
    /// </summary>
    [TestFixture]
    [Category("Processor")]
    public class TransactionalDdlSupportTests
    {
        private static IEnumerable<TestCaseData> Processors()
        {
            yield return Case("SqlServer2016", b => b.AddSqlServer2016(), TransactionalDdl.Yes);
            yield return Case("Postgres", b => b.AddPostgres(), TransactionalDdl.Yes);
            yield return Case("Redshift", b => b.AddRedshift(), TransactionalDdl.Yes);
            yield return Case("SQLite", b => b.AddSQLite(), TransactionalDdl.Yes);
            yield return Case("MySql8", b => b.AddMySql8(), TransactionalDdl.No);
            yield return Case("OracleManaged", b => b.AddOracleManaged(), TransactionalDdl.No);
            yield return Case("Snowflake", b => b.AddSnowflake(), TransactionalDdl.No);
            yield return Case("Hana", b => b.AddHana8(), TransactionalDdl.No);
            yield return Case("DB2", b => b.AddDb2(), TransactionalDdl.Yes);
            yield return Case("DB2 iSeries", b => b.AddDb2ISeries(), TransactionalDdl.Unknown);
            yield return Case("Firebird, default", b => b.AddFirebird(), TransactionalDdl.No);
            yield return Case("Firebird, AutoCommit", b => b.AddFirebird(FirebirdOptions.AutoCommitBehaviour()), TransactionalDdl.No);
            yield return Case("Firebird, AutoCommitOnCheckFail", b => b.AddFirebird(FirebirdOptions.CommitOnCheckFailBehaviour()), TransactionalDdl.No);
            yield return Case("Firebird, None", b => b.AddFirebird(FirebirdOptions.StandardBehaviour()), TransactionalDdl.Yes);

            static TestCaseData Case(string name, Action<IMigrationRunnerBuilder> configure, TransactionalDdl expected) =>
                new TestCaseData(configure, expected).SetArgDisplayNames(name);
        }

        /// <summary>
        /// A processor gives its generator's answer, except Firebird's, whose options decide when it commits.
        /// </summary>
        [TestCaseSource(nameof(Processors))]
        public void AProcessorAnswersForALiveRun(Action<IMigrationRunnerBuilder> configure, TransactionalDdl expected)
        {
            using var services = new ServiceCollection()
                .AddFluentMigratorCore()
                .Configure<ProcessorOptions>(options => options.ConnectionString = "No connection is opened")
                .ConfigureRunner(configure)
                .BuildServiceProvider();
            using var scope = services.CreateScope();

            var processor = scope.ServiceProvider.GetRequiredService<IMigrationProcessor>();

            processor.ShouldBeAssignableTo<ITransactionalDdlSupport>().TransactionalDdl.ShouldBe(expected);
        }

        /// <summary>
        /// Transaction statements need the answer that DDL is rolled back: otherwise a block would look like protection
        /// that it doesn't give. A script says that DDL commits on its own only when that is the answer. Without an answer
        /// it says only that it has no transaction statements.
        /// </summary>
        [TestCase(null, false, false)]
        [TestCase(TransactionalDdl.Unknown, false, false)]
        [TestCase(TransactionalDdl.No, false, true)]
        [TestCase(TransactionalDdl.Yes, true, false)]
        public void ScriptsNeedToKnowWhetherDdlIsRolledBack(TransactionalDdl? answer, bool scriptsTransactions, bool saysThatDdlCommits)
        {
            var generator = new Mock<IMigrationGenerator>();
            var script = generator.As<IScriptGenerator>();
            script.Setup(g => g.GenerateBeginTransaction()).Returns("BEGIN;");
            script.Setup(g => g.GenerateCommitTransaction()).Returns("COMMIT;");
            if (answer.HasValue)
            {
                generator.As<ITransactionalDdlSupport>().Setup(g => g.TransactionalDdl).Returns(answer.Value);
            }

            var logged = new List<string>();
            var logger = new Mock<ILogger>();
            logger.Setup(l => l.IsEnabled(It.IsAny<LogLevel>())).Returns(true);
            logger.Setup(l => l.Log(It.IsAny<LogLevel>(), It.IsAny<EventId>(), It.IsAny<It.IsAnyType>(), It.IsAny<Exception>(), (Func<It.IsAnyType, Exception, string>)It.IsAny<object>()))
                .Callback(new InvocationAction(invocation => logged.Add(invocation.Arguments[2].ToString())));
            var processor = new ConnectionlessProcessor(
                Mock.Of<IGeneratorAccessor>(a => a.Generator == generator.Object),
                logger.Object,
                Mock.Of<IOptionsSnapshot<ProcessorOptions>>(o => o.Value == new ProcessorOptions()),
                new[] { "Test" });

            processor.BeginTransaction();
            processor.CommitTransaction();

            processor.ScriptsTransactions.ShouldBe(scriptsTransactions);
            logged.ShouldBe(
                scriptsTransactions ? new[] { "BEGIN;", "COMMIT;" }
                : saysThatDdlCommits ? new[] { "Test commits each DDL statement on its own, so the migrations in this script are not wrapped in transactions." }
                : new[] { "This script has no transaction statements for Test. An error partway can leave the earlier statements in place, so run it with a client that stops at the first error." });
        }
    }
}
