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

using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Linq;

using FluentMigrator.Expressions;
using FluentMigrator.Model;
using FluentMigrator.Runner;
using FluentMigrator.Runner.Generators.Hana;
using FluentMigrator.Runner.Initialization;
using FluentMigrator.Runner.Logging;
using FluentMigrator.Runner.Processors;
using FluentMigrator.Runner.Processors.Hana;
using FluentMigrator.Tests.Logging;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using Moq;
using Moq.Protected;

using NUnit.Framework;

using Shouldly;

namespace FluentMigrator.Tests.Unit.Processors.Hana
{
    /// <summary>
    /// How <see cref="HanaProcessor"/> runs and logs a replaced CHECK condition, with a mocked connection (#2499).
    /// </summary>
    [TestFixture]
    [Category("Hana")]
    public class HanaProcessorCheckConstraintTests
    {
        private const string Drop = "ALTER TABLE \"Items\" DROP CONSTRAINT \"CK Items\"";
        private const string Add = "ALTER TABLE \"Items\" ADD CONSTRAINT \"CK Items\" CHECK (\"Code\" <> 'first\n;\nlast')";

        private ConnectionState _connectionState;
        private List<string> _commandTexts;
        private List<string> _logLines;
        private Mock<DbProviderFactory> _providerFactory;

        [SetUp]
        public void SetUp()
        {
            _connectionState = ConnectionState.Closed;
            _commandTexts = new List<string>();
            _logLines = new List<string>();

            var connection = new Mock<DbConnection>(MockBehavior.Loose);
            connection.SetupGet(c => c.State).Returns(() => _connectionState);
            connection.Setup(c => c.Open()).Callback(() => _connectionState = ConnectionState.Open);
            connection.Setup(c => c.Close()).Callback(() => _connectionState = ConnectionState.Closed);
            connection.SetupProperty(c => c.ConnectionString);
            connection.Protected().Setup("Dispose", ItExpr.IsAny<bool>());

            _providerFactory = new Mock<DbProviderFactory>(MockBehavior.Loose);
            _providerFactory.Setup(f => f.CreateConnection()).Returns(connection.Object);
            _providerFactory.Setup(f => f.CreateCommand()).Returns(() =>
            {
                var command = new Mock<DbCommand>(MockBehavior.Loose);
                command.SetupSet(c => c.CommandText = It.IsAny<string>()).Callback<string>(text => _commandTexts.Add(text));
                command.Setup(c => c.ExecuteNonQuery()).Returns(1);
                command.Protected().SetupGet<DbConnection>("DbConnection").Returns(connection.Object);
                command.Protected().SetupSet<DbConnection>("DbConnection", ItExpr.IsAny<DbConnection>());
                command.Protected().Setup("Dispose", ItExpr.IsAny<bool>());
                return command.Object;
            });
        }

        [Test]
        public void LiveRunSendsTheDropAndTheAddAsTwoCommandsWithoutSplittingTheCondition()
        {
            using (var processor = CreateProcessor(previewOnly: false))
            {
                processor.Process(ReplaceCondition());
            }

            // The line holding only ; inside the string literal stays in the add.
            _commandTexts.ShouldBe(new[] { Drop, Add });
        }

        [Test]
        public void LiveRunLogsTheScriptWithTheSeparatorLine()
        {
            using (var processor = CreateProcessor(previewOnly: false))
            {
                processor.Process(ReplaceCondition());
            }

            _logLines.ShouldContain($"{Drop};\n;\n{Add};");
            _logLines.ShouldNotContain(line => line.Contains("no transaction statements"));
        }

        [Test]
        public void PreviewLogsTheScriptWithTheSeparatorLineAndSendsNothing()
        {
            using (var processor = CreateProcessor(previewOnly: true))
            {
                processor.Process(ReplaceCondition());
            }

            _logLines.ShouldContain($"{Drop};\n;\n{Add};");
            _logLines.Count(line => line.Contains("no transaction statements")).ShouldBe(1);
            _commandTexts.ShouldBeEmpty();
        }

        [Test]
        public void ReplacingAndDroppingSendOneStatementPerCommandWithoutItsSemicolon()
        {
            var expression = new AlterCheckConstraintExpression
            {
                Action = CheckConstraintAction.ChangeCondition,
                Constraint = { TableName = "Items", ConstraintName = "CK Items", Condition = "\"Quantity\" >= 0" },
            };

            using (var processor = CreateProcessor(previewOnly: false))
            {
                processor.Process(expression);
                processor.Process(new DeleteCheckConstraintExpression { Constraint = { TableName = "Items", ConstraintName = "CK Items" } });
            }

            _commandTexts.ShouldBe(new[]
            {
                Drop,
                "ALTER TABLE \"Items\" ADD CONSTRAINT \"CK Items\" CHECK (\"Quantity\" >= 0)",
                Drop,
            });
        }

        private static AlterCheckConstraintExpression ReplaceCondition()
        {
            return new AlterCheckConstraintExpression
            {
                Action = CheckConstraintAction.ChangeCondition,
                Constraint = { TableName = "Items", ConstraintName = "CK Items", Condition = "\"Code\" <> 'first\n;\nlast'" },
            };
        }

        private HanaProcessor CreateProcessor(bool previewOnly)
        {
            var serviceProvider = new ServiceCollection()
                .AddLogging()
                .AddSingleton<ILoggerProvider>(new TextLineLoggerProvider(_logLines, new FluentMigratorLoggerOptions { ShowSql = true }))
                .BuildServiceProvider();

            var dbFactory = new Mock<HanaDbFactory>(serviceProvider);
            dbFactory.SetupGet(f => f.Factory).Returns(_providerFactory.Object);

            var connectionFactory = new Mock<IMigrationConnectionFactory>(MockBehavior.Loose);
            connectionFactory.SetupGet(f => f.HasConnection).Returns(true);
            connectionFactory.SetupGet(f => f.OwnsConnection).Returns(true);
            connectionFactory
                .Setup(f => f.CreateConnection(It.IsAny<DbProviderFactory>()))
                .Returns((DbProviderFactory providerFactory) => providerFactory.CreateConnection());

            var options = new Mock<IOptionsSnapshot<ProcessorOptions>>();
            options.SetupGet(o => o.Value).Returns(new ProcessorOptions { PreviewOnly = previewOnly });

            return new HanaProcessor(
                dbFactory.Object,
                new HanaGenerator(),
                serviceProvider.GetRequiredService<ILogger<HanaProcessor>>(),
                options.Object,
                connectionFactory.Object);
        }
    }
}
