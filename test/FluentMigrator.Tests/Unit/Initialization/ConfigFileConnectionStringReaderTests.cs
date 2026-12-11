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
using System.IO;
using System.Reflection;

using FluentMigrator.Runner.Initialization;
using FluentMigrator.Runner.Processors;

using Microsoft.Extensions.DependencyInjection;

using Moq;

using NUnit.Framework;

using Shouldly;

namespace FluentMigrator.Tests.Unit.Initialization
{
    /// <summary>
    /// Resolves named connection strings from <c>.config</c> files through the <see cref="IConnectionStringAccessor"/>,
    /// as Migrate.exe and the MSBuild task do with <c>/configPath</c> (Issue: named connection string from
    /// external config file no longer resolved since 8.0)
    /// </summary>
    [Category("Initialization")]
    public class ConfigFileConnectionStringReaderTests
    {
        private const string ConnectionString = "Data Source=SERVER;Initial Catalog=DB;User ID=sa;Password=pwd;Encrypt=False";

        private string _directory;

        [SetUp]
        public void SetUp()
        {
            _directory = Path.Combine(Path.GetTempPath(), "fm-config-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_directory);
        }

        [TearDown]
        public void TearDown()
        {
            Directory.Delete(_directory, true);
        }

        [Test]
        public void NamedConnectionStringIsReadFromConfigPath()
        {
            var configPath = WriteConfig(
                "test-minimal.config",
                $@"<connectionStrings>
    <add name=""myConnection"" connectionString=""{ConnectionString}"" />
  </connectionStrings>");

            Resolve("myConnection", configPath).ShouldBe(ConnectionString);
        }

        [Test]
        public void NamedConnectionStringIsReadFromConfigPathWithNamespacedRoot()
        {
            var configPath = Path.Combine(_directory, "Web.config");
            File.WriteAllText(
                configPath,
                $@"<?xml version=""1.0"" encoding=""utf-8""?>
<configuration xmlns=""http://schemas.microsoft.com/.NetConfiguration/v2.0"">
  <connectionStrings>
    <add name=""myConnection"" connectionString=""{ConnectionString}"" />
  </connectionStrings>
</configuration>");

            Resolve("myConnection", configPath).ShouldBe(ConnectionString);
        }

        [Test]
        public void NamedConnectionStringIsReadFromConfigSource()
        {
            File.WriteAllText(
                Path.Combine(_directory, "connections.config"),
                $@"<?xml version=""1.0"" encoding=""utf-8""?>
<connectionStrings>
  <add name=""myConnection"" connectionString=""{ConnectionString}"" />
</connectionStrings>");
            var configPath = WriteConfig("Web.config", @"<connectionStrings configSource=""connections.config"" />");

            Resolve("myConnection", configPath).ShouldBe(ConnectionString);
        }

        [Test]
        public void RemovedAndClearedConnectionStringsAreNotUsed()
        {
            var configPath = WriteConfig(
                "Web.config",
                $@"<connectionStrings>
    <add name=""cleared"" connectionString=""Data Source=cleared"" />
    <clear />
    <add name=""removed"" connectionString=""Data Source=removed"" />
    <remove name=""removed"" />
    <add name=""myConnection"" connectionString=""{ConnectionString}"" />
  </connectionStrings>");

            Resolve("cleared", configPath).ShouldBe("cleared");
            Resolve("removed", configPath).ShouldBe("removed");
            Resolve("myConnection", configPath).ShouldBe(ConnectionString);
        }

        [Test]
        public void UnknownNameIsUsedAsConnectionString()
        {
            var configPath = WriteConfig(
                "Web.config",
                @"<connectionStrings>
    <add name=""myConnection"" connectionString=""Data Source=other"" />
  </connectionStrings>");

            Resolve(ConnectionString, configPath).ShouldBe(ConnectionString);
        }

        [Test]
        public void MissingConfigPathIsReported()
        {
            var configPath = Path.Combine(_directory, "missing.config");

            var ex = Should.Throw<FileNotFoundException>(() => Resolve("myConnection", configPath));
            ex.Message.ShouldContain(configPath);
        }

        [Test]
        public void NamedConnectionStringIsReadFromMigrationAssemblyConfig()
        {
            var assemblyLocation = Path.Combine(_directory, "Migrations.dll");
            File.WriteAllBytes(assemblyLocation, Array.Empty<byte>());
            WriteConfig(
                "Migrations.dll.config",
                $@"<connectionStrings>
    <add name=""myConnection"" connectionString=""{ConnectionString}"" />
  </connectionStrings>");

            var assembly = new Mock<Assembly>();
            assembly.SetupGet(a => a.Location).Returns(assemblyLocation);
            var assemblySource = new Mock<IAssemblySource>();
            assemblySource.SetupGet(s => s.Assemblies).Returns(new[] { assembly.Object });

            Resolve("myConnection", null, assemblySource.Object).ShouldBe(ConnectionString);
        }

        private string WriteConfig(string fileName, string connectionStringsSection)
        {
            var path = Path.Combine(_directory, fileName);
            File.WriteAllText(
                path,
                $@"<?xml version=""1.0"" encoding=""utf-8""?>
<configuration>
  {connectionStringsSection}
</configuration>");
            return path;
        }

        private static string Resolve(string connectionStringOrName, string configPath, IAssemblySource assemblySource = null)
        {
            var services = ServiceCollectionExtensions.CreateServices(false)
                .Configure<ProcessorOptions>(opt => opt.ConnectionString = connectionStringOrName)
                .Configure<ConfigFileConnectionStringReaderOptions>(opt => opt.ConnectionStringConfigPath = configPath)
                .AddScoped<IConnectionStringReader, ConfigFileConnectionStringReader>();

            if (assemblySource != null)
            {
                services.AddSingleton(assemblySource);
            }

            using (var serviceProvider = services.BuildServiceProvider(true))
            using (var scope = serviceProvider.CreateScope())
            {
                return scope.ServiceProvider.GetRequiredService<IConnectionStringAccessor>().ConnectionString;
            }
        }
    }
}
