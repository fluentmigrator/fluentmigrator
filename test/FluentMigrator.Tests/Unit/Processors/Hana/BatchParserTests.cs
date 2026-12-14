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

using FluentMigrator.Runner.Generators.Hana;
using FluentMigrator.Runner.Initialization;
using FluentMigrator.Runner.Processors;
using FluentMigrator.Runner.Processors.Hana;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Moq;
using Moq.Protected;

using NUnit.Framework;

using Shouldly;

namespace FluentMigrator.Tests.Unit.Processors.Hana
{
    /// <summary>
    /// The commands <see cref="HanaProcessor"/> splits a script into, with a mocked connection (#2503).
    /// </summary>
    [TestFixture]
    [Category("BatchParser")]
    [Category("Hana")]
    public class BatchParserTests
    {
        [TestCase("SELECT 1\n;\nSELECT 2")]
        [TestCase("SELECT 1;\n;\nSELECT 2;")]
        [TestCase("SELECT 1\r\n;\r\nSELECT 2;\r\n")]
        [TestCase("\n;\nSELECT 1\n \t; \t\n\n;\n\nSELECT 2\n;\n")]
        [TestCase("SELECT 1 --\n;\nSELECT 2")]
        [TestCase("SELECT 1\n--\n;\nSELECT 2")]
        public void LineHoldingOnlyASemicolonSeparatesStatements(string sql)
        {
            var commands = Run(sql);

            commands.Count.ShouldBe(2);
            commands[0].ShouldStartWith("SELECT 1");
            commands[1].ShouldStartWith("SELECT 2");
        }

        [TestCase("SELECT 'first\n;\nlast' FROM DUMMY")]
        [TestCase("SELECT 'it''s\n;\nlast' FROM DUMMY")]
        [TestCase("SELECT 1 AS \"first\n;\nlast\" FROM DUMMY")]
        [TestCase("SELECT 1 /* first\n;\nlast */ FROM DUMMY")]
        [TestCase("SELECT 1 --\n/* first\n;\nlast */ FROM DUMMY")]
        [TestCase("SELECT 1 FROM DUMMY -- don't\n-- ; done")]
        [TestCase("SELECT 1 FROM DUMMY --")]
        [TestCase("DO BEGIN\n    SELECT 1 FROM DUMMY;\n    SELECT 2 FROM DUMMY;\nEND")]
        public void ScriptWithoutASeparatorLineIsOneCommand(string sql)
        {
            Run(sql).ShouldBe(new[] { sql });
        }

        [TestCase("\n")]
        [TestCase("\r\n")]
        public void LineEndingsInsideAStatementAreKept(string newLine)
        {
            var second = $"SELECT 'a{newLine}{newLine};{newLine}b\nc\r\nd' FROM DUMMY";

            var commands = Run($"SELECT 1{newLine};{newLine}{second}{newLine};{newLine}{second};");

            commands.ShouldBe(new[] { "SELECT 1", second, second });
        }

        private static List<string> Run(string sql)
        {
            var commandTexts = new List<string>();
            var state = ConnectionState.Closed;

            var connection = new Mock<DbConnection>(MockBehavior.Loose);
            connection.SetupGet(c => c.State).Returns(() => state);
            connection.Setup(c => c.Open()).Callback(() => state = ConnectionState.Open);
            connection.SetupProperty(c => c.ConnectionString);

            var providerFactory = new Mock<DbProviderFactory>(MockBehavior.Loose);
            providerFactory.Setup(f => f.CreateCommand()).Returns(() =>
            {
                var command = new Mock<DbCommand>(MockBehavior.Loose);
                command.SetupSet(c => c.CommandText = It.IsAny<string>()).Callback<string>(commandTexts.Add);
                command.Protected().SetupSet<DbConnection>("DbConnection", ItExpr.IsAny<DbConnection>());
                return command.Object;
            });

            var dbFactory = new Mock<HanaDbFactory>(new ServiceCollection().BuildServiceProvider());
            dbFactory.SetupGet(f => f.Factory).Returns(providerFactory.Object);

            var connectionFactory = new Mock<IMigrationConnectionFactory>(MockBehavior.Loose);
            connectionFactory.SetupGet(f => f.HasConnection).Returns(true);
            connectionFactory.SetupGet(f => f.OwnsConnection).Returns(true);
            connectionFactory.Setup(f => f.CreateConnection(It.IsAny<DbProviderFactory>())).Returns(connection.Object);

            var options = new Mock<IOptionsSnapshot<ProcessorOptions>>();
            options.SetupGet(o => o.Value).Returns(new ProcessorOptions());

            using (var processor = new HanaProcessor(
                       dbFactory.Object,
                       new HanaGenerator(),
                       NullLogger<HanaProcessor>.Instance,
                       options.Object,
                       connectionFactory.Object))
            {
                processor.Execute(sql);
            }

            return commandTexts;
        }
    }
}
