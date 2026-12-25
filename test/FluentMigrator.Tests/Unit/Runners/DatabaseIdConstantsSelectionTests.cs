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
using System.Linq;
using System.Reflection;

using FluentMigrator.Runner;
using FluentMigrator.Runner.Generators;
using FluentMigrator.Runner.Processors;

using Microsoft.Extensions.DependencyInjection;

using NUnit.Framework;

namespace FluentMigrator.Tests.Unit.Runners
{
    /// <summary>
    /// Verifies that <b>every</b> constant published in <see cref="ProcessorIdConstants"/> and
    /// <see cref="GeneratorIdConstants"/> can actually be selected via
    /// <c>SelectingProcessorAccessor</c> / <c>SelectingGeneratorAccessor</c> when all providers
    /// are registered.
    /// </summary>
    /// <remarks>
    /// Regression coverage for issue #2305: after #2018, no registered
    /// <c>IMigrationProcessor</c> carried the ID <c>Postgres</c> anymore, so
    /// <c>dotnet fm migrate -p Postgres</c> failed with
    /// <c>ProcessorFactoryNotFoundException</c> even though
    /// <c>ProcessorIdConstants.Postgres</c> exists and the documentation advertises it.
    /// <para>
    /// Unlike the hand-maintained test case lists in <see cref="DatabaseIdentifierTests"/>,
    /// these tests enumerate the constants classes via reflection, so any constant added in the
    /// future is covered automatically; a constant that is published but not selectable is a
    /// bug in either the constant or the alias lists. Reflection also sidesteps the
    /// <see cref="ObsoleteAttribute"/> on the Hana constants.
    /// </para>
    /// </remarks>
    [TestFixture]
    [Category("Runners")]
    public class DatabaseIdConstantsSelectionTests
    {
        private static IEnumerable<TestCaseData> GetConstants(Type constantsClass)
        {
            var fields = constantsClass
                .GetFields(BindingFlags.Public | BindingFlags.Static)
                .Where(f => f.IsLiteral && f.FieldType == typeof(string))
                .OrderBy(f => f.Name, StringComparer.Ordinal);

            foreach (var field in fields)
            {
                var value = (string)field.GetRawConstantValue();
                yield return new TestCaseData(value).SetArgDisplayNames($"{field.Name} (\"{value}\")");
            }
        }

        private static IEnumerable<TestCaseData> ProcessorIdConstantValues()
            => GetConstants(typeof(ProcessorIdConstants));

        private static IEnumerable<TestCaseData> GeneratorIdConstantValues()
            => GetConstants(typeof(GeneratorIdConstants));

        [TestCaseSource(nameof(ProcessorIdConstantValues))]
        public void EveryProcessorIdConstantIsSelectable(string processorId)
        {
            var serviceProvider = GetServiceProvider(processorId, generatorId: null);

            var accessor = serviceProvider.GetRequiredService<IProcessorAccessor>();

            Assert.That(accessor.Processor, Is.Not.Null);

            var matchesId =
                string.Equals(accessor.Processor.DatabaseType, processorId, StringComparison.OrdinalIgnoreCase)
             || accessor.Processor.DatabaseTypeAliases.Any(
                    alias => string.Equals(alias, processorId, StringComparison.OrdinalIgnoreCase));
            Assert.That(
                matchesId,
                Is.True,
                $"Processor {accessor.Processor.GetType().Name} was selected for ID \"{processorId}\" but neither its DatabaseType (\"{accessor.Processor.DatabaseType}\") nor its aliases match.");
        }

        [TestCaseSource(nameof(GeneratorIdConstantValues))]
        public void EveryGeneratorIdConstantIsSelectable(string generatorId)
        {
            var serviceProvider = GetServiceProvider(processorId: null, generatorId);

            var accessor = serviceProvider.GetRequiredService<IGeneratorAccessor>();

            Assert.That(accessor.Generator, Is.Not.Null);

            // Mirrors the three match strategies of SelectingGeneratorAccessor.FindGenerator:
            // GeneratorId, GeneratorIdAliases, and the type name without the "Generator" suffix.
            var matchesId =
                string.Equals(accessor.Generator.GeneratorId, generatorId, StringComparison.OrdinalIgnoreCase)
             || accessor.Generator.GeneratorIdAliases.Any(
                    alias => string.Equals(alias, generatorId, StringComparison.OrdinalIgnoreCase))
             || string.Equals(
                    accessor.Generator.GetType().Name.Replace("Generator", string.Empty),
                    generatorId,
                    StringComparison.OrdinalIgnoreCase);
            Assert.That(
                matchesId,
                Is.True,
                $"Generator {accessor.Generator.GetType().Name} was selected for ID \"{generatorId}\" but neither its GeneratorId (\"{accessor.Generator.GeneratorId}\") nor its aliases match.");
        }

        /// <summary>
        /// The command-line runners select only a processor, so its ID alone must also lead to a generator (#2576).
        /// </summary>
        [Test]
        public void EveryProcessorIdAndAliasSelectsAGenerator()
        {
            var processorIds = GetServiceProvider(processorId: null, generatorId: null)
                .GetServices<IMigrationProcessor>()
                .SelectMany(p => new[] { p.DatabaseType }.Concat(p.DatabaseTypeAliases))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            Assert.That(processorIds, Does.Contain("Oracle12cManaged").And.Contain("DotConnectOracle").And.Contain("IBM DB2"));

            Assert.Multiple(() =>
            {
                foreach (var processorId in processorIds)
                {
                    var serviceProvider = GetServiceProvider(processorId, generatorId: null);
                    Assert.That(
                        () => serviceProvider.GetRequiredService<IGeneratorAccessor>().Generator,
                        Is.Not.Null,
                        processorId);
                }
            });
        }

        [TestCase("Oracle12cManaged", GeneratorIdConstants.Oracle12c)]
        [TestCase("DotConnectOracle12c", GeneratorIdConstants.Oracle12c)]
        [TestCase("DotConnectOracle", GeneratorIdConstants.Oracle)]
        [TestCase("Oracle 12c Managed", GeneratorIdConstants.Oracle12c)]
        [TestCase("IBM DB2", GeneratorIdConstants.DB2)]
        [TestCase("IBM DB2 iSeries", GeneratorIdConstants.Db2ISeries)]
        [TestCase("MySQL 5", GeneratorIdConstants.MySql5)]
        [TestCase("PostgreSQL92", GeneratorIdConstants.Postgres92)]
        public void ProcessorIdThatNoGeneratorHasSelectsTheGeneratorOfTheProcessor(string processorId, string expectedGeneratorId)
        {
            var accessor = GetServiceProvider(processorId, generatorId: null).GetRequiredService<IGeneratorAccessor>();

            Assert.That(accessor.Generator.GeneratorId, Is.EqualTo(expectedGeneratorId));
        }

        [TestCase(null, "Unknown")]
        [TestCase("Oracle12cManaged", "Unknown")]
        // An explicit generator ID must name a generator, not a processor.
        [TestCase("Oracle12cManaged", "Oracle12cManaged")]
        [TestCase("Unknown", null)]
        public void UnknownGeneratorIdIsRejected(string processorId, string generatorId)
        {
            var serviceProvider = GetServiceProvider(processorId, generatorId);

            Assert.That(
                () => serviceProvider.GetRequiredService<IGeneratorAccessor>(),
                Throws.InvalidOperationException.With.Message.Contains($"with the ID {generatorId ?? processorId} couldn't be found"));
        }

        private static IServiceProvider GetServiceProvider(string processorId, string generatorId)
        {
            // Keep the provider list in sync with DatabaseIdentifierTests.GetServiceProvider.
            // AddHana below is obsolete in favour of AddHana8/AddHana10, but the Hana database
            // IDs are still selectable through it and must stay covered. The compiler reports
            // CS0618 against the whole builder lambda, so the pragma has to wrap all of it.
#pragma warning disable CS0618 // Type or member is obsolete
            var serviceProvider = new ServiceCollection()
                .AddFluentMigratorCore()
                .ConfigureRunner(
                    builder => builder
                        .AddDb2()
                        .AddDb2ISeries()
                        .AddDotConnectOracle()
                        .AddDotConnectOracle12C()
                        .AddFirebird()
                        .AddHana()
                        .AddMySql()
                        .AddMySql4()
                        .AddMySql5()
                        .AddMySql8()
                        .AddOracle()
                        .AddOracle12C()
                        .AddOracleManaged()
                        .AddOracle12CManaged()
                        .AddPostgres()
                        .AddPostgres92()
                        .AddPostgres10_0()
                        .AddPostgres11_0()
                        .AddPostgres15_0()
                        .AddRedshift()
                        .AddSnowflake()
                        .AddSQLite()
                        .AddSqlServer()
                        .AddSqlServer2000()
                        .AddSqlServer2005()
                        .AddSqlServer2008()
                        .AddSqlServer2012()
                        .AddSqlServer2014()
                        .AddSqlServer2016()
                )
                .Configure<SelectingProcessorAccessorOptions>(opt => opt.ProcessorId = processorId)
                .Configure<SelectingGeneratorAccessorOptions>(opt => opt.GeneratorId = generatorId)
                .BuildServiceProvider();
#pragma warning restore CS0618 // Type or member is obsolete
            return serviceProvider;
        }
    }
}
