#region License
// Copyright (c) 2026, Fluent Migrator Project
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
using System.Collections.Generic;
using System.IO;

using FluentMigrator.Console;

using Microsoft.Build.Framework;
using Microsoft.Data.Sqlite;

using Moq;

using NUnit.Framework;

using Shouldly;

namespace FluentMigrator.Tests.Unit.Runners
{
    /// <summary>
    /// Migrate.exe and the MSBuild task read a missing version as 0, so <c>rollback:toversion</c> reverted every
    /// migration (#2562). Each test runs the tool against a SQLite database.
    /// </summary>
    [TestFixture]
    [Category("Runner")]
    public class RollbackToVersionTests
    {
        private const string MigrationNamespace = "FluentMigrator.Tests.Unit.Runners.RollbackToVersion";

        private static readonly string _assembly = typeof(RollbackToVersionTests).Assembly.Location;

        private readonly List<string> _buildErrors = new List<string>();

        private string _database;

        private string ConnectionString => $"Data Source={_database}";

        [SetUp]
        public void SetUp()
        {
            _buildErrors.Clear();
            _database = Path.Combine(Path.GetTempPath(), $"fm-rollback-to-version-{Guid.NewGuid():N}.db");
        }

        [TearDown]
        public void TearDown()
        {
            SqliteConnection.ClearAllPools();
            File.Delete(_database);
        }

        [Test]
        public void MigrateExeChangesNothingWithoutAVersion()
        {
            MigrateExe("migrate:up").ShouldBe(0);

            var output = new StringWriter();
            var originalOutput = System.Console.Out;
            System.Console.SetOut(output);
            try
            {
                MigrateExe("rollback:toversion").ShouldBe(1);
            }
            finally
            {
                System.Console.SetOut(originalOutput);
            }

            output.ToString().ShouldContain("Please enter the version to roll back to.");
            Tables().ShouldBe(new[] { "First", "Second", "Third" });
        }

        [Test]
        public void MigrateExeRevertsTheMigrationsAfterTheVersion()
        {
            MigrateExe("migrate:up").ShouldBe(0);

            MigrateExe("rollback:toversion", "/version", "1").ShouldBe(0);
            Tables().ShouldBe(new[] { "First" });
        }

        [Test]
        public void MigrateExeRevertsEverythingForAnExplicitZero()
        {
            MigrateExe("migrate:up").ShouldBe(0);

            MigrateExe("rollback:toversion", "/version", "0").ShouldBe(0);
            Tables().ShouldBeEmpty();
        }

        [Test]
        public void TheMSBuildTaskChangesNothingWithoutAVersion()
        {
            MSBuildTask("migrate:up").ShouldBeTrue();

            MSBuildTask("rollback:toversion").ShouldBeFalse();
            _buildErrors.ShouldHaveSingleItem().ShouldStartWith("You must specify the version to roll back to.");
            Tables().ShouldBe(new[] { "First", "Second", "Third" });
        }

        [Test]
        public void TheMSBuildTaskRevertsTheMigrationsAfterTheVersion()
        {
            MSBuildTask("migrate:up").ShouldBeTrue();

            MSBuildTask("rollback:toversion", version: 1).ShouldBeTrue();
            Tables().ShouldBe(new[] { "First" });
        }

        [Test]
        public void TheMSBuildTaskRevertsEverythingForAnExplicitZero()
        {
            MSBuildTask("migrate:up").ShouldBeTrue();

            MSBuildTask("rollback:toversion", version: 0).ShouldBeTrue();
            Tables().ShouldBeEmpty();
        }

        private int MigrateExe(string task, params string[] options)
        {
            var args = new List<string>
            {
                "/db", ProcessorIdConstants.SQLite, "/connection", ConnectionString, "/target", _assembly, "/namespace", MigrationNamespace, "/task", task,
            };
            args.AddRange(options);
            return new MigratorConsole().Run(args.ToArray());
        }

        private bool MSBuildTask(string task, long? version = null)
        {
            var buildEngine = new Mock<IBuildEngine>();
            buildEngine.Setup(e => e.LogErrorEvent(It.IsAny<BuildErrorEventArgs>()))
                .Callback<BuildErrorEventArgs>(e => _buildErrors.Add(e.Message));

            var migrate = new FluentMigrator.MSBuild.Migrate
            {
                BuildEngine = buildEngine.Object,
                Database = ProcessorIdConstants.SQLite,
                Connection = ConnectionString,
                Target = _assembly,
                Namespace = MigrationNamespace,
                Task = task,
            };

            // MSBuild sets a task property only when the project gives it a value.
            if (version.HasValue)
            {
                migrate.Version = version.Value;
            }

            return migrate.Execute();
        }

        /// <summary>
        /// The tables of the migrations. A rollback to 0 also removes the version table, so that can't be asked.
        /// </summary>
        private List<string> Tables()
        {
            using var connection = new SqliteConnection(ConnectionString);
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT name FROM sqlite_master WHERE type = 'table' AND name IN ('First', 'Second', 'Third') ORDER BY name";
            using var reader = command.ExecuteReader();

            var tables = new List<string>();
            while (reader.Read())
            {
                tables.Add(reader.GetString(0));
            }

            return tables;
        }
    }
}

namespace FluentMigrator.Tests.Unit.Runners.RollbackToVersion
{
    [Migration(1)]
    public class CreateFirst : AutoReversingMigration
    {
        public override void Up() => Create.Table("First").WithColumn("Id").AsInt32().PrimaryKey();
    }

    [Migration(2)]
    public class CreateSecond : AutoReversingMigration
    {
        public override void Up() => Create.Table("Second").WithColumn("Id").AsInt32().PrimaryKey();
    }

    [Migration(3)]
    public class CreateThird : AutoReversingMigration
    {
        public override void Up() => Create.Table("Third").WithColumn("Id").AsInt32().PrimaryKey();
    }
}
