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
#if !NETFRAMEWORK
using FluentMigrator.DotNet.Cli.Commands;

using McMaster.Extensions.CommandLineUtils;
#endif

using Microsoft.Build.Framework;
using Microsoft.Data.Sqlite;

using Moq;

using NUnit.Framework;

using Shouldly;

namespace FluentMigrator.Tests.Unit.Runners
{
    /// <summary>
    /// Pins what the archived Migrate.exe documentation says about <c>migrate:down</c>: with a version, it reverts the
    /// migrations after that version, and "if you don't supply <c>--version</c> this will revert <em>all</em>
    /// migrations". Each tool runs against a SQLite database (#2562).
    /// </summary>
    [TestFixture]
    [Category("Runner")]
    public class MigrateDownTargetTests
    {
        private const string MigrationNamespace = "FluentMigrator.Tests.Unit.Runners.MigrateDownTarget";

        private static readonly string _assembly = typeof(MigrateDownTargetTests).Assembly.Location;

        private string _database;

        private string ConnectionString => $"Data Source={_database}";

        [SetUp]
        public void SetUp()
        {
            _database = Path.Combine(Path.GetTempPath(), $"fm-migrate-down-{Guid.NewGuid():N}.db");
        }

        [TearDown]
        public void TearDown()
        {
            SqliteConnection.ClearAllPools();
            File.Delete(_database);
        }

        [Test]
        public void MigrateExeRevertsEverythingWithoutAVersion()
        {
            MigrateExe("migrate:up").ShouldBe(0);
            AppliedVersions().ShouldBe(new long[] { 1, 2, 3 });

            MigrateExe("migrate:down").ShouldBe(0);
            AppliedVersions().ShouldBeEmpty();
        }

        [Test]
        public void MigrateExeRevertsTheMigrationsAfterTheVersion()
        {
            MigrateExe("migrate:up").ShouldBe(0);

            MigrateExe("migrate:down", "/version", "1").ShouldBe(0);
            AppliedVersions().ShouldBe(new long[] { 1 });
        }

        [Test]
        public void TheMSBuildTaskRevertsEverythingWithoutAVersion()
        {
            MSBuildTask("migrate:up").ShouldBeTrue();
            AppliedVersions().ShouldBe(new long[] { 1, 2, 3 });

            MSBuildTask("migrate:down").ShouldBeTrue();
            AppliedVersions().ShouldBeEmpty();
        }

        [Test]
        public void TheMSBuildTaskRevertsTheMigrationsAfterTheVersion()
        {
            MSBuildTask("migrate:up").ShouldBeTrue();

            MSBuildTask("migrate:down", version: 1).ShouldBeTrue();
            AppliedVersions().ShouldBe(new long[] { 1 });
        }

#if !NETFRAMEWORK
        [Test]
        public void DotNetFmRevertsEverythingWithoutATarget()
        {
            DotNetFm("migrate").ShouldBe(0);
            AppliedVersions().ShouldBe(new long[] { 1, 2, 3 });

            DotNetFm("migrate", "down").ShouldBe(0);
            AppliedVersions().ShouldBeEmpty();
        }

        [Test]
        public void DotNetFmRevertsTheMigrationsAfterTheTarget()
        {
            DotNetFm("migrate").ShouldBe(0);

            DotNetFm("migrate", "down", "--target", "1").ShouldBe(0);
            AppliedVersions().ShouldBe(new long[] { 1 });
        }

        /// <summary>
        /// Unlike <c>migrate down</c>, <c>rollback to</c> needs its version, and changes nothing without it.
        /// </summary>
        [Test]
        public void DotNetFmRollbackToChangesNothingWithoutAVersion()
        {
            DotNetFm("migrate").ShouldBe(0);

            DotNetFm("rollback", "to").ShouldNotBe(0);
            AppliedVersions().ShouldBe(new long[] { 1, 2, 3 });
        }

        private int DotNetFm(string command, params string[] subcommand)
        {
            var args = new List<string> { command, "-p", "SQLite", "-c", ConnectionString, "-a", _assembly, "-n", MigrationNamespace };
            args.AddRange(subcommand);
            return CommandLineApplication.Execute<Root>(args.ToArray());
        }
#endif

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
            var migrate = new FluentMigrator.MSBuild.Migrate
            {
                BuildEngine = Mock.Of<IBuildEngine>(),
                Database = ProcessorIdConstants.SQLite,
                Connection = ConnectionString,
                Target = _assembly,
                Namespace = MigrationNamespace,
                Task = task,
            };

            if (version.HasValue)
            {
                migrate.Version = version.Value;
            }

            return migrate.Execute();
        }

        private List<long> AppliedVersions()
        {
            using var connection = new SqliteConnection(ConnectionString);
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT \"Version\" FROM \"VersionInfo\" ORDER BY \"Version\"";
            using var reader = command.ExecuteReader();

            var versions = new List<long>();
            while (reader.Read())
            {
                versions.Add(reader.GetInt64(0));
            }

            return versions;
        }
    }
}

namespace FluentMigrator.Tests.Unit.Runners.MigrateDownTarget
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
