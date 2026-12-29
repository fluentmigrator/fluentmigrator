#region License
// Copyright (c) 2007-2026, Fluent Migrator Project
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

using FluentMigrator.MSBuild;

using Microsoft.Build.Framework;

using Moq;

using NUnit.Framework;

using Shouldly;

namespace FluentMigrator.Tests.Unit.Runners
{
    /// <summary>
    /// Runs the <c>Migrate</c> MSBuild task in-process, with a mocked build engine, against this assembly's
    /// <c>ConnectionlessPreview</c> migration.
    /// </summary>
    [TestFixture]
    [Category("Runner")]
    [Category("MSBuild")]
    public class MSBuildMigrateTaskTests
    {
        [TestCase(true)]
        [TestCase(false)]
        public void PreviewFromNothingWritesTheVersionTableToTheOutputFile(bool previewFromNothing)
        {
            var outputFileName = Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                $"msbuild-previewFromNothing-{previewFromNothing}.sql");
            if (File.Exists(outputFileName))
            {
                File.Delete(outputFileName);
            }

            var messages = new List<string>();
            var buildEngine = new Mock<IBuildEngine>();
            buildEngine.Setup(e => e.LogErrorEvent(It.IsAny<BuildErrorEventArgs>()))
                .Callback<BuildErrorEventArgs>(e => messages.Add("error: " + e.Message));
            buildEngine.Setup(e => e.LogWarningEvent(It.IsAny<BuildWarningEventArgs>()))
                .Callback<BuildWarningEventArgs>(e => messages.Add("warning: " + e.Message));

            var task = new Migrate
            {
                BuildEngine = buildEngine.Object,
                Database = ProcessorIdConstants.SQLite,
                Connection = "Data Source=:memory:",
                Target = typeof(MSBuildMigrateTaskTests).Assembly.Location,
                Namespace = "FluentMigrator.Tests.Unit.ConnectionlessPreview",
                Task = "migrate:up",
                NoConnection = true,
                PreviewOnly = true,
                PreviewFromNothing = previewFromNothing,
                Output = true,
                OutputFilename = outputFileName,
            };

            try
            {
                var succeeded = task.Execute();

                var log = string.Join(Environment.NewLine, messages);
                succeeded.ShouldBeTrue(log);
                var script = File.ReadAllText(outputFileName);
                script.ShouldContain("CREATE TABLE \"Users\"", customMessage: log);
                script.Contains("CREATE TABLE \"VersionInfo\"").ShouldBe(previewFromNothing);
            }
            finally
            {
                File.Delete(outputFileName);
            }
        }

        /// <summary>
        /// <c>NoConnection</c> selects the connectionless processor even when a connection string is given, so nothing
        /// is executed against that database, with or without <c>PreviewOnly</c> (#2527). Before, the real processor
        /// was used and only the version table was skipped, so every migration ran again.
        /// </summary>
        [Test]
        public void NoConnectionExecutesNothingAgainstTheConnectionString()
        {
            var databaseFileName = Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                $"msbuild-noConnection-{Guid.NewGuid():N}.db");
            var outputFileName = Path.ChangeExtension(databaseFileName, ".sql");

            var messages = new List<string>();
            var buildEngine = new Mock<IBuildEngine>();
            buildEngine.Setup(e => e.LogErrorEvent(It.IsAny<BuildErrorEventArgs>()))
                .Callback<BuildErrorEventArgs>(e => messages.Add("error: " + e.Message));

            var task = new Migrate
            {
                BuildEngine = buildEngine.Object,
                Database = ProcessorIdConstants.SQLite,
                Connection = $"Data Source={databaseFileName}",
                Target = typeof(MSBuildMigrateTaskTests).Assembly.Location,
                Namespace = "FluentMigrator.Tests.Unit.ConnectionlessPreview",
                Task = "migrate:up",
                NoConnection = true,
                PreviewFromNothing = true,
                Output = true,
                OutputFilename = outputFileName,
            };

            try
            {
                var succeeded = task.Execute();

                var log = string.Join(Environment.NewLine, messages);
                succeeded.ShouldBeTrue(log);
                File.Exists(databaseFileName).ShouldBeFalse("the database was opened");
                File.ReadAllText(outputFileName).ShouldContain("CREATE TABLE \"Users\"", customMessage: log);
            }
            finally
            {
                File.Delete(databaseFileName);
                File.Delete(outputFileName);
            }
        }

        /// <summary>
        /// The Oracle drivers have no generator with the same ID (#2576). PostgreSQL 15 must remain
        /// selectable when the default PostgreSQL dialect advances to 18 (#2496).
        /// </summary>
        [TestCase("Oracle12cManaged", "CREATE TABLE Users")]
        [TestCase("DotConnectOracle", "CREATE TABLE Users")]
        [TestCase("DotConnectOracle12c", "CREATE TABLE Users")]
        [TestCase(ProcessorIdConstants.PostgreSQL15_0, "CREATE TABLE \"public\".\"Users\"")]
        [TestCase(ProcessorIdConstants.PostgreSQL18_0, "CREATE TABLE \"public\".\"Users\"")]
        public void SelectedProcessorWritesTheScript(string database, string expectedSql)
        {
            var outputFileName = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, $"msbuild-{database}.sql");
            var messages = new List<string>();
            var buildEngine = new Mock<IBuildEngine>();
            buildEngine.Setup(e => e.LogErrorEvent(It.IsAny<BuildErrorEventArgs>()))
                .Callback<BuildErrorEventArgs>(e => messages.Add("error: " + e.Message));

            var task = new Migrate
            {
                BuildEngine = buildEngine.Object,
                Database = database,
                Connection = "unused",
                Target = typeof(MSBuildMigrateTaskTests).Assembly.Location,
                Namespace = "FluentMigrator.Tests.Unit.ConnectionlessPreview",
                Task = "migrate:up",
                NoConnection = true,
                PreviewOnly = true,
                Output = true,
                OutputFilename = outputFileName,
            };

            try
            {
                var succeeded = task.Execute();

                var log = string.Join(Environment.NewLine, messages);
                succeeded.ShouldBeTrue(log);
                File.ReadAllText(outputFileName).ShouldContain(expectedSql, customMessage: log);
            }
            finally
            {
                File.Delete(outputFileName);
            }
        }
    }
}
