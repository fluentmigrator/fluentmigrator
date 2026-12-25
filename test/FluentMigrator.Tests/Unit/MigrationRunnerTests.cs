#region License
//
// Copyright (c) 2007-2024, Fluent Migrator Project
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
using System.Data;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

using FluentMigrator.Exceptions;
using FluentMigrator.Expressions;
using FluentMigrator.Infrastructure;
using FluentMigrator.Model;
using FluentMigrator.Runner;
using FluentMigrator.Runner.Conventions;
using FluentMigrator.Runner.Exceptions;
using FluentMigrator.Runner.Generators;
using FluentMigrator.Runner.Generators.Generic;
using FluentMigrator.Runner.Infrastructure;
using FluentMigrator.Runner.Initialization;
using FluentMigrator.Runner.Processors;
using FluentMigrator.Runner.VersionTableInfo;
using FluentMigrator.Tests.Integration.Migrations;
using FluentMigrator.Tests.Integration.Migrations.Constrained.Constraints;
using FluentMigrator.Tests.Integration.Migrations.Constrained.ConstraintsMultiple;
using FluentMigrator.Tests.Integration.Migrations.Constrained.ConstraintsSuccess;
using FluentMigrator.Tests.Logging;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using Moq;

using NUnit.Framework;

using Shouldly;

namespace FluentMigrator.Tests.Unit
{
    [TestFixture]
    [Category("Runner")]
    [Category("MigrationRunner")]
    public class MigrationRunnerTests
    {
        private Mock<IStopWatch> _stopWatch;

        private Mock<IMigrationProcessor> _processorMock;
        private Mock<IMigrationInformationLoader> _migrationLoaderMock;
        private Mock<IProfileLoader> _profileLoaderMock;
        private Mock<IAssemblySource> _assemblySourceMock;
        private Mock<IMigrationScopeManager> _migrationScopeHandlerMock;

        private ICollection<string> _logMessages;
        private SortedList<long, IMigrationInfo> _migrationList;
        private TestVersionLoader _fakeVersionLoader;

        private IServiceCollection _serviceCollection;

        [SetUp]
        [MethodImpl(MethodImplOptions.NoInlining)]
        public void SetUp()
        {
            var asm = Assembly.GetExecutingAssembly();

            _migrationList = new SortedList<long, IMigrationInfo>();
            _processorMock = new Mock<IMigrationProcessor>(MockBehavior.Loose);
            _migrationLoaderMock = new Mock<IMigrationInformationLoader>(MockBehavior.Loose);
            _profileLoaderMock = new Mock<IProfileLoader>(MockBehavior.Loose);
            _migrationScopeHandlerMock = new Mock<IMigrationScopeManager>(MockBehavior.Loose);
            _migrationScopeHandlerMock.Setup(x => x.CreateOrWrapMigrationScope(It.IsAny<bool>())).Returns(new NoOpMigrationScope());

            _stopWatch = new Mock<IStopWatch>();
            _stopWatch.Setup(x => x.Time(It.IsAny<Action>())).Returns(new TimeSpan(1)).Callback((Action a) => a.Invoke());

            _assemblySourceMock = new Mock<IAssemblySource>();
            _assemblySourceMock.SetupGet(x => x.Assemblies).Returns(new[] { asm });

            _migrationLoaderMock.Setup(x => x.LoadMigrations()).Returns(()=> _migrationList);

            var generatorMock = new Mock<IMigrationGenerator>(MockBehavior.Loose);
            generatorMock.SetupGet(x => x.Quoter)
                .Returns(new GenericQuoter());
            var generatorAccessorMock = new Mock<IGeneratorAccessor>(MockBehavior.Loose);

            generatorAccessorMock.SetupGet(x => x.Generator)
                .Returns(generatorMock.Object);

            _logMessages = new List<string>();
            var connectionString = IntegrationTestOptions.SqlServer2008.ConnectionString;
            _serviceCollection = ServiceCollectionExtensions.CreateServices()
                .WithProcessor(_processorMock)
                .AddSingleton<ILoggerProvider>(new TextLineLoggerProvider(_logMessages, new FluentMigratorLoggerOptions() { ShowElapsedTime = true }))
                .AddSingleton(_stopWatch.Object)
                .AddSingleton(_assemblySourceMock.Object)
                .AddSingleton(_migrationLoaderMock.Object)
                .AddSingleton(generatorAccessorMock.Object)
                .AddScoped<IConnectionStringReader>(_ => new PassThroughConnectionStringReader(connectionString))
                .AddScoped(_ => _profileLoaderMock.Object)
                .Configure<ProcessorOptions>(
                    opt => opt.ConnectionString = connectionString)
                .Configure<AssemblySourceOptions>(opt => opt.AssemblyNames = new []{ asm.FullName })
                .Configure<TypeFilterOptions>(
                    opt => opt.Namespace = "FluentMigrator.Tests.Integration.Migrations")
                .ConfigureRunner(builder => builder.WithRunnerConventions(new CustomMigrationConventions()));
        }

        private MigrationRunner CreateRunner(Action<IServiceCollection> initAction = null)
        {
            initAction?.Invoke(_serviceCollection);
            var serviceProvider = _serviceCollection
                .BuildServiceProvider();

            var runner = (MigrationRunner) serviceProvider.GetRequiredService<IMigrationRunner>();
            _fakeVersionLoader = new TestVersionLoader(runner, runner.VersionLoader.VersionTableMetaData);
            runner.VersionLoader = _fakeVersionLoader;

            var readTableDataResult = new DataSet();
            readTableDataResult.Tables.Add(new DataTable());

            _processorMock.Setup(x => x.ReadTableData(It.IsAny<string>(), It.IsAny<string>()))
                .Returns(readTableDataResult);
            _processorMock.Setup(x => x.SchemaExists(It.Is<string>(s => s == runner.VersionLoader.VersionTableMetaData.SchemaName)))
                .Returns(true);

            _processorMock.Setup(x => x.TableExists(It.Is<string>(s => s == runner.VersionLoader.VersionTableMetaData.SchemaName),
                    It.Is<string>(t => t == runner.VersionLoader.VersionTableMetaData.TableName)))
                .Returns(true);

            return runner;
        }

        private void LoadVersionData(params long[] fakeVersions)
        {
            _fakeVersionLoader.Versions.Clear();
            _migrationList.Clear();

            foreach (var version in fakeVersions)
            {
                _fakeVersionLoader.Versions.Add(version);
                _migrationList.Add(version,new MigrationInfo(version, TransactionBehavior.Default, new TestMigration()));
            }

            _fakeVersionLoader.LoadVersionInfo();
        }

        [Test]
        public void ProfilesAreAppliedWhenMigrateUpIsCalledWithNoVersion()
        {
            var runner = CreateRunner();
            runner.MigrateUp();
            _profileLoaderMock.Verify(x => x.ApplyProfiles(runner), Times.Once());
        }

        [Test]
        public void ProfilesAreAppliedWhenMigrateUpIsCalledWithVersionParameter()
        {
            var runner = CreateRunner();
            runner.MigrateUp(2009010101);
            _profileLoaderMock.Verify(x => x.ApplyProfiles(runner), Times.Once());
        }

        [Test]
        public void ProfilesAreAppliedWhenMigrateDownIsCalled()
        {
            var runner = CreateRunner();
            runner.MigrateDown(2009010101);
            _profileLoaderMock.Verify(x => x.ApplyProfiles(runner), Times.Once());
        }

        [Test]
        public void CanPassConnectionString()
        {
            var runner = CreateRunner();

            IMigration migration = new TestEmptyMigration();
            runner.Up(migration);

            Assert.That(migration.ConnectionString, Is.EqualTo(IntegrationTestOptions.SqlServer2008.ConnectionString), "The migration does not have the expected connection string.");
        }

        [Test]
        public void UpExecutesTheIndexReturnedByTheConvention()
        {
            var convention = new Mock<IIndexConvention>();
            convention.Setup(c => c.Apply(It.IsAny<IIndexExpression>()))
                .Returns((IIndexExpression expression) =>
                {
                    if (expression is not CreateIndexExpression || expression.Index.TableName != "items")
                    {
                        return expression;
                    }

                    var index = (IndexDefinition)expression.Index.Clone();
                    index.Name = "ix_from_convention";
                    return new CreateIndexExpression { Index = index };
                });

            var conventions = new ConventionSet { IndexConventions = { convention.Object } };
            var runner = CreateRunner(services => services.AddSingleton<IConventionSet>(conventions));
            var names = new List<string>();
            _processorMock.Setup(p => p.Process(It.Is<CreateIndexExpression>(e => e.Index.TableName == "items")))
                .Callback((CreateIndexExpression e) => names.Add(e.Index.Name));

            runner.Up(new IndexCopyMigration());

            Assert.That(names, Is.EqualTo(new[] { "ix_from_convention" }));
        }

        [Test]
        public void DownExecutesTheIndexReturnedByTheConvention()
        {
            var convention = new Mock<IIndexConvention>();
            convention.Setup(c => c.Apply(It.IsAny<IIndexExpression>()))
                .Returns((IIndexExpression expression) =>
                {
                    if (expression is not DeleteIndexExpression || expression.Index.TableName != "items")
                    {
                        return expression;
                    }

                    var index = (IndexDefinition)expression.Index.Clone();
                    index.Name = "ix_from_convention";
                    return new DeleteIndexExpression { Index = index };
                });

            var conventions = new ConventionSet { IndexConventions = { convention.Object } };
            var runner = CreateRunner(services => services.AddSingleton<IConventionSet>(conventions));
            var names = new List<string>();
            _processorMock.Setup(p => p.Process(It.Is<DeleteIndexExpression>(e => e.Index.TableName == "items")))
                .Callback((DeleteIndexExpression e) => names.Add(e.Index.Name));

            runner.Down(new IndexCopyMigration());

            Assert.That(names, Is.EqualTo(new[] { "ix_from_convention" }));
        }

        [Test]
        public void UpAppliesChainedReplacementConventionsOnce()
        {
            var firstApplyCount = 0;
            var secondApplyCount = 0;

            var firstConvention = new Mock<IIndexConvention>();
            firstConvention.Setup(c => c.Apply(It.IsAny<IIndexExpression>()))
                .Returns((IIndexExpression expression) =>
                {
                    if (expression is not CreateIndexExpression || expression.Index.TableName != "items")
                    {
                        return expression;
                    }

                    firstApplyCount++;
                    var index = (IndexDefinition)expression.Index.Clone();
                    index.SchemaName = "custom_schema";
                    return new CreateIndexExpression { Index = index };
                });

            var secondConvention = new Mock<IIndexConvention>();
            secondConvention.Setup(c => c.Apply(It.IsAny<IIndexExpression>()))
                .Returns((IIndexExpression expression) =>
                {
                    if (expression is not CreateIndexExpression || expression.Index.TableName != "items")
                    {
                        return expression;
                    }

                    secondApplyCount++;
                    var index = (IndexDefinition)expression.Index.Clone();
                    index.Name = "ix_from_convention";
                    return new CreateIndexExpression { Index = index };
                });

            var conventions = new ConventionSet
            {
                IndexConventions = { firstConvention.Object, secondConvention.Object },
            };
            var runner = CreateRunner(services => services.AddSingleton<IConventionSet>(conventions));
            var processed = new List<(string Schema, string Name)>();
            _processorMock.Setup(p => p.Process(It.Is<CreateIndexExpression>(e => e.Index.TableName == "items")))
                .Callback((CreateIndexExpression e) => processed.Add((e.Index.SchemaName, e.Index.Name)));

            runner.Up(new IndexCopyMigration());

            Assert.That(processed, Is.EqualTo(new[] { ("custom_schema", "ix_from_convention") }));
            Assert.That(firstApplyCount, Is.EqualTo(1));
            Assert.That(secondApplyCount, Is.EqualTo(1));
        }

        [Test]
        public void UpValidatesReplacementExpressionReturnedByConvention()
        {
            var convention = new Mock<IIndexConvention>();
            convention.Setup(c => c.Apply(It.IsAny<IIndexExpression>()))
                .Returns((IIndexExpression expression) =>
                {
                    if (expression is not CreateIndexExpression || expression.Index.TableName != "items")
                    {
                        return expression;
                    }

                    // Replacement omits required index name so validation must reject it.
                    return new CreateIndexExpression
                    {
                        Index = new IndexDefinition { TableName = "items" },
                    };
                });

            var conventions = new ConventionSet { IndexConventions = { convention.Object } };
            var runner = CreateRunner(services => services.AddSingleton<IConventionSet>(conventions));

            Assert.Throws<InvalidMigrationException>(() => runner.Up(new IndexCopyMigration()));
            _processorMock.Verify(p => p.Process(It.Is<CreateIndexExpression>(e => e.Index.TableName == "items")), Times.Never());
        }

        private sealed class IndexCopyMigration : AutoReversingMigration
        {
            public override void Up() => Create.Index("ix_original").OnTable("items").OnColumn("qty").Ascending();
        }

        [Test]
        public void CanAnnounceUp()
        {
            var runner = CreateRunner();
            runner.Up(new TestMigration());
            _logMessages.ShouldContain(l => LineContainsAll(l, "Test", "migrating"));
        }

        [Test]
        public void CanAnnounceUpFinish()
        {
            var runner = CreateRunner();
            runner.Up(new TestMigration());
            _logMessages.ShouldContain(l => LineContainsAll(l, "Test", "migrated"));
        }

        [Test]
        public void CanAnnounceDown()
        {
            var runner = CreateRunner();
            runner.Down(new TestMigration());
            _logMessages.ShouldContain(l => LineContainsAll(l, "Test", "reverting"));
        }

        [Test]
        public void CanAnnounceDownFinish()
        {
            var runner = CreateRunner();
            runner.Down(new TestMigration());
            _logMessages.ShouldContain(l => LineContainsAll(l, "Test", "reverted"));
        }

        [Test]
        public void CanAnnounceUpElapsedTime()
        {
            var ts = new TimeSpan(0, 0, 0, 1, 3);

            _stopWatch.Setup(x => x.ElapsedTime()).Returns(ts);

            var runner = CreateRunner();
            runner.Up(new TestMigration());

            _logMessages.ShouldContain(l => l.Equals($"=> {ts.TotalSeconds}s"));
        }

        [Test]
        public void CanAnnounceDownElapsedTime()
        {
            var ts = new TimeSpan(0, 0, 0, 1, 3);

            _stopWatch.Setup(x => x.ElapsedTime()).Returns(ts);

            var runner = CreateRunner();
            runner.Down(new TestMigration());

            _logMessages.ShouldContain(l => l.Equals($"=> {ts.TotalSeconds}s"));
        }

        [TestCase(false, false)]
        [TestCase(false, true)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        public void ReportsTotalMigrationDuration(bool down, bool insert)
        {
            var originalTimeNow = StopWatch.TimeNow;
            var now = new DateTime(2026, 1, 1);
            var executions = 0;
            StopWatch.TimeNow = () => now;
            try
            {
                Action advance = () => now = now.AddSeconds(++executions == 1 ? 2 : 3);
                _processorMock.Setup(p => p.Execute(It.IsAny<string>())).Callback(advance);
                _processorMock.Setup(p => p.Process(It.IsAny<InsertDataExpression>())).Callback(advance);
                var runner = CreateRunner(services => services.AddSingleton<IStopWatch>(new StopWatch()));
                _logMessages.Clear();
                var migration = new TimingMigration(insert);

                if (down)
                {
                    runner.Down(migration);
                }
                else
                {
                    runner.Up(migration);
                }

                TestContext.Out.WriteLine(string.Join(Environment.NewLine, _logMessages));
                executions.ShouldBe(2);
                _logMessages.Where(l => l.StartsWith("=> ", StringComparison.Ordinal)).ShouldBe(
                    insert ? new[] { "=> 5s" } : new[] { "=> 2s", "=> 3s", "=> 5s" });
                if (insert)
                {
                    _logMessages.ShouldContain("[+] -> 2 Insert operations completed in 00:00:05 taking an average of 00:00:02.5000000");
                }
            }
            finally
            {
                StopWatch.TimeNow = originalTimeNow;
            }
        }

        [TestCase(false, false)]
        [TestCase(false, true)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        public void ReportsDurationAfterExpressionFailure(bool down, bool insert)
        {
            var originalTimeNow = StopWatch.TimeNow;
            var now = new DateTime(2026, 1, 1);
            var executions = 0;
            var failure = new InvalidOperationException("expression failed");
            StopWatch.TimeNow = () => now;
            try
            {
                Action execute = () =>
                {
                    now = now.AddSeconds(3);
                    if (++executions == 1)
                    {
                        throw failure;
                    }
                };
                _processorMock.Setup(p => p.Execute(It.IsAny<string>())).Callback(execute);
                _processorMock.Setup(p => p.Process(It.IsAny<InsertDataExpression>())).Callback(execute);
                var runner = CreateRunner(services => services.AddSingleton<IStopWatch>(new StopWatch()));
                Action migrate = () =>
                {
                    if (down)
                    {
                        runner.Down(new TimingMigration(insert));
                    }
                    else
                    {
                        runner.Up(new TimingMigration(insert));
                    }
                };
                _logMessages.Clear();

                Should.Throw<InvalidOperationException>(migrate).ShouldBeSameAs(failure);
                _logMessages.ShouldNotContain(l => l.Contains(" migrated") || l.Contains(" reverted"));
                _logMessages.ShouldNotContain(l => l.Contains("Insert operations completed"));

                var messages = _logMessages.ToList();
                TestContext.Out.WriteLine(string.Join(Environment.NewLine, messages));
                var errorIndex = messages.FindIndex(l => l.Contains(failure.Message));
                errorIndex.ShouldBeGreaterThanOrEqualTo(0);
                messages.Where(l => l.StartsWith("=> ", StringComparison.Ordinal)).ShouldBe(
                    insert ? Array.Empty<string>() : new[] { "=> 3s" });
                if (!insert)
                {
                    messages.IndexOf("=> 3s").ShouldBeLessThan(errorIndex);
                }

                _logMessages.Clear();

                migrate();

                _logMessages.Last().ShouldBe("=> 6s");
                if (insert)
                {
                    _logMessages.ShouldContain("[+] -> 2 Insert operations completed in 00:00:06 taking an average of 00:00:03");
                }
            }
            finally
            {
                StopWatch.TimeNow = originalTimeNow;
            }
        }

        [Test]
        public void ReportsDurationForColumnWithExistingRows()
        {
            var originalTimeNow = StopWatch.TimeNow;
            var now = new DateTime(2026, 1, 1);
            StopWatch.TimeNow = () => now;
            try
            {
                _processorMock.Setup(p => p.Process(It.IsAny<UpdateDataExpression>()))
                    .Callback(() => now = now.AddSeconds(1150));
                _processorMock.Setup(p => p.Process(It.IsAny<AlterColumnExpression>()))
                    .Callback(() => now = now.AddSeconds(230));
                var runner = CreateRunner(services => services.AddSingleton<IStopWatch>(new StopWatch()));
                _logMessages.Clear();

                runner.Up(new ExistingRowsMigration());

                TestContext.Out.WriteLine(string.Join(Environment.NewLine, _logMessages));
                _processorMock.Verify(p => p.Process(It.IsAny<UpdateDataExpression>()), Times.Once());
                _processorMock.Verify(p => p.Process(It.IsAny<AlterColumnExpression>()), Times.Once());
                _logMessages.Last().ShouldBe("=> 1380s");
                _logMessages.ShouldContain("=> 1150s");
                _logMessages.ShouldContain("=> 230s");
            }
            finally
            {
                StopWatch.TimeNow = originalTimeNow;
            }
        }

        private class ExistingRowsMigration : ForwardOnlyMigration
        {
            public override void Up()
            {
                Alter.Table("PASSPORT")
                    .AddColumn("APPLIED_COUNT")
                    .AsInt32()
                    .SetExistingRowsTo(0)
                    .WithDefaultValue(0)
                    .NotNullable();
            }
        }

        private class TimingMigration : Migration
        {
            private readonly bool _insert;

            public TimingMigration(bool insert)
            {
                _insert = insert;
            }

            public override void Up()
            {
                for (var i = 0; i < 2; i++)
                {
                    if (_insert)
                    {
                        Insert.IntoTable("Timed").Row(new { Value = i });
                    }
                    else
                    {
                        Execute.Sql("SELECT 1");
                    }
                }
            }

            public override void Down() => Up();
        }

        [Test]
        public void CanReportExceptions()
        {
            var runner = CreateRunner();

            _processorMock.Setup(x => x.Process(It.IsAny<CreateTableExpression>())).Throws(new Exception("Oops"));

            var exception = Assert.Throws<Exception>(() => runner.Up(new TestMigration()));

            Assert.That(exception.Message, Does.Contain("Oops"));
        }

        [Test]
        public void CanSayExpression()
        {
            _stopWatch.Setup(x => x.ElapsedTime()).Returns(new TimeSpan(0, 0, 0, 1, 3));

            var runner = CreateRunner();
            runner.Up(new TestMigration());

            _logMessages.ShouldContain(l => LineContainsAll(l, "CreateTable"));
        }

        [Test]
        public void PreviewFromNothingCreatesVersionInfoTable()
        {
            var runner = CreateRunner(
                services => services
                    .Configure<RunnerOptions>(
                        options =>
                        {
                            options.NoConnection = true;
                            options.PreviewFromNothing = true;
                        })
                    .Configure<ProcessorOptions>(options => options.PreviewOnly = true));

            runner.MigrateUp();

            _processorMock.Verify(
                processor => processor.Process(
                    It.Is<CreateTableExpression>(
                        expression => expression.TableName == runner.VersionLoader.VersionTableMetaData.TableName)),
                Times.Once);
        }

        [Test]
        public void ConnectionlessPreviewDoesNotCreateVersionInfoTableByDefault()
        {
            var runner = CreateRunner(
                services => services
                    .Configure<RunnerOptions>(options => options.NoConnection = true)
                    .Configure<ProcessorOptions>(options => options.PreviewOnly = true));

            runner.MigrateUp();

            _processorMock.Verify(
                processor => processor.Process(It.IsAny<CreateTableExpression>()),
                Times.Never);
        }

        /// <summary>
        /// <see cref="RunnerOptions.NoConnection"/> replaces only the version loader. With a connection string still
        /// present the processor is a real one, so without preview mode the version table DDL would be executed.
        /// </summary>
        [Test]
        public void PreviewFromNothingWithARealProcessorAndNoPreviewThrows()
        {
            var runner = CreateRunner(
                services => services.Configure<RunnerOptions>(
                    options =>
                    {
                        options.NoConnection = true;
                        options.PreviewFromNothing = true;
                    }));

            var ex = Should.Throw<InvalidOperationException>(() => runner.MigrateUp());

            ex.Message.ShouldContain(nameof(ProcessorOptions.PreviewOnly));
            _processorMock.Verify(processor => processor.Process(It.IsAny<CreateTableExpression>()), Times.Never);
        }

        [Test]
        public void PreviewFromNothingWithAConnectionThrows()
        {
            var runner = CreateRunner(
                services => services.Configure<RunnerOptions>(options => options.PreviewFromNothing = true));

            // With a connection, creating the runner's version loader already processed its own expressions.
            _processorMock.Invocations.Clear();

            var ex = Should.Throw<InvalidOperationException>(() => runner.MigrateUp());

            ex.Message.ShouldContain("connectionless");
            _processorMock.Verify(processor => processor.Process(It.IsAny<CreateTableExpression>()), Times.Never);
        }

        [Test]
        public void PreviewFromNothingWithAStartVersionThrows()
        {
            var runner = CreateRunner(
                services => services.Configure<RunnerOptions>(
                    options =>
                    {
                        options.NoConnection = true;
                        options.PreviewFromNothing = true;
                        options.StartVersion = 2;
                    })
                    .Configure<ProcessorOptions>(options => options.PreviewOnly = true));

            var ex = Should.Throw<InvalidOperationException>(() => runner.MigrateUp());

            ex.Message.ShouldContain(nameof(RunnerOptions.StartVersion));
            _processorMock.Verify(processor => processor.Process(It.IsAny<CreateTableExpression>()), Times.Never);
        }

        [TestCase(true, 1)]
        [TestCase(false, 0)]
        public void PreviewFromNothingCreatesTheVersionSchemaOnlyWhenTheVersionTableOwnsIt(bool ownsSchema, int expectedSchemaCreations)
        {
            var metaData = new SchemaVersionTableMetaData(ownsSchema);
            var runner = CreateRunner(
                services => services
                    .Configure<RunnerOptions>(
                        options =>
                        {
                            options.NoConnection = true;
                            options.PreviewFromNothing = true;
                        })
                    .Configure<ProcessorOptions>(options => options.PreviewOnly = true)
                    .ConfigureRunner(builder => builder.WithVersionTable(metaData)));

            runner.MigrateUp();

            _processorMock.Verify(
                processor => processor.Process(It.Is<CreateSchemaExpression>(expression => expression.SchemaName == metaData.SchemaName)),
                Times.Exactly(expectedSchemaCreations));
            _processorMock.Verify(
                processor => processor.Process(
                    It.Is<CreateTableExpression>(
                        expression => expression.SchemaName == metaData.SchemaName && expression.TableName == metaData.TableName)),
                Times.Once);
        }

        private sealed class SchemaVersionTableMetaData : IVersionTableMetaData
        {
            public SchemaVersionTableMetaData(bool ownsSchema) => OwnsSchema = ownsSchema;

            public bool OwnsSchema { get; }

            public string SchemaName => "audit";

            public string TableName => "VersionInfo";

            public string ColumnName => "Version";

            public string DescriptionColumnName => "Description";

            public string UniqueIndexName => "UC_Version";

            public string AppliedOnColumnName => "AppliedOn";

            public bool CreateWithPrimaryKey => false;
        }

        [Test]
        public void CanTimeExpression()
        {
            var ts = new TimeSpan(0, 0, 0, 1, 3);

            _stopWatch.Setup(x => x.ElapsedTime()).Returns(ts);

            var runner = CreateRunner();
            runner.Up(new TestMigration());

            _logMessages.ShouldContain(l => l.Equals($"=> {ts.TotalSeconds}s"));
        }

        [Test]
        public void HasMigrationsToApplyUpWhenThereAreMigrations()
        {
            var runner = CreateRunner();

            const long fakeMigrationVersion1 = 2009010101;
            const long fakeMigrationVersion2 = 2009010102;
            LoadVersionData(fakeMigrationVersion1, fakeMigrationVersion2);
            _fakeVersionLoader.Versions.Remove(fakeMigrationVersion2);
            _fakeVersionLoader.LoadVersionInfo();

            runner.HasMigrationsToApplyUp().ShouldBeTrue();
        }

        [Test]
        public void HasMigrationsToApplyUpWhenThereAreNoNewMigrations()
        {
            var runner = CreateRunner();

            const long fakeMigrationVersion1 = 2009010101;
            const long fakeMigrationVersion2 = 2009010102;
            LoadVersionData(fakeMigrationVersion1, fakeMigrationVersion2);

            runner.HasMigrationsToApplyUp().ShouldBeFalse();
        }

        [Test]
        public void HasMigrationsToApplyUpToSpecificVersionWhenTheSpecificHasNotBeenApplied()
        {
            var runner = CreateRunner();

            const long fakeMigrationVersion1 = 2009010101;
            const long fakeMigrationVersion2 = 2009010102;
            LoadVersionData(fakeMigrationVersion1, fakeMigrationVersion2);
            _fakeVersionLoader.Versions.Remove(fakeMigrationVersion2);
            _fakeVersionLoader.LoadVersionInfo();

            runner.HasMigrationsToApplyUp(fakeMigrationVersion2).ShouldBeTrue();
        }

        [Test]
        public void HasMigrationsToApplyUpToSpecificVersionWhenTheSpecificHasBeenApplied()
        {
            var runner = CreateRunner();

            const long fakeMigrationVersion1 = 2009010101;
            const long fakeMigrationVersion2 = 2009010102;
            LoadVersionData(fakeMigrationVersion1, fakeMigrationVersion2);
            _fakeVersionLoader.Versions.Remove(fakeMigrationVersion2);
            _fakeVersionLoader.LoadVersionInfo();

            runner.HasMigrationsToApplyUp(fakeMigrationVersion1).ShouldBeFalse();
        }

        [Test]
        public void HasMigrationsToApplyRollbackWithOneMigrationApplied()
        {
            var runner = CreateRunner();

            const long fakeMigrationVersion1 = 2009010101;
            LoadVersionData(fakeMigrationVersion1);

            runner.HasMigrationsToApplyRollback().ShouldBeTrue();
        }

        [Test]
        public void HasMigrationsToApplyRollbackWithNoMigrationsApplied()
        {
            var runner = CreateRunner();
            LoadVersionData();
            runner.HasMigrationsToApplyRollback().ShouldBeFalse();
        }

        [Test]
        public void HasMigrationsToApplyDownWhenTheVersionHasNotBeenApplied()
        {
            var runner = CreateRunner();

            const long fakeMigrationVersion1 = 2009010101;
            const long fakeMigrationVersion2 = 2009010102;
            LoadVersionData(fakeMigrationVersion1, fakeMigrationVersion2);
            _fakeVersionLoader.Versions.Remove(fakeMigrationVersion2);
            _fakeVersionLoader.LoadVersionInfo();

            runner.HasMigrationsToApplyDown(fakeMigrationVersion1).ShouldBeFalse();
        }

        [Test]
        public void HasMigrationsToApplyDownWhenTheVersionHasBeenApplied()
        {
            var runner = CreateRunner();

            const long fakeMigrationVersion1 = 2009010101;
            const long fakeMigrationVersion2 = 2009010102;
            LoadVersionData(fakeMigrationVersion1, fakeMigrationVersion2);

            runner.HasMigrationsToApplyDown(fakeMigrationVersion1).ShouldBeTrue();
        }

        /// <summary>
        /// Loads versions 1 and 2, then records version 3 as applied without reloading, as another instance
        /// would while this one waited for the application lock (review of #2432).
        /// </summary>
        private void LoadVersionDataThenApplyNewerMigrationElsewhere()
        {
            LoadVersionData(2011010101, 2011010102, 2011010103);
            _fakeVersionLoader.Versions.Remove(2011010103);
            _fakeVersionLoader.LoadVersionInfo();
            _fakeVersionLoader.Versions.Add(2011010103);
        }

        [Test]
        public void RollbackRevertsTheLatestMigrationInTheDatabaseRatherThanAStaleOne()
        {
            var runner = CreateRunner();
            LoadVersionDataThenApplyNewerMigrationElsewhere();

            runner.Rollback(1);

            _fakeVersionLoader.Versions.ShouldBe(new long[] { 2011010101, 2011010102 }, ignoreOrder: true);
        }

        [Test]
        public void RollbackToVersionRevertsMigrationsAppliedSinceTheVersionInfoWasLoaded()
        {
            var runner = CreateRunner();
            LoadVersionDataThenApplyNewerMigrationElsewhere();

            runner.RollbackToVersion(2011010101);

            _fakeVersionLoader.Versions.ShouldBe(new long[] { 2011010101 });
        }

        [Test]
        public void MigrateDownRevertsMigrationsAppliedSinceTheVersionInfoWasLoaded()
        {
            var runner = CreateRunner();
            LoadVersionDataThenApplyNewerMigrationElsewhere();

            runner.MigrateDown(2011010101);

            _fakeVersionLoader.Versions.ShouldBe(new long[] { 2011010101 });
        }

        [Test]
        public void RollbackOnlyOneStepsOfTwoShouldNotDeleteVersionInfoTable()
        {
            const long fakeMigrationVersion = 2009010101;
            const long fakeMigrationVersion2 = 2009010102;

            var runner = CreateRunner();
            Assert.That(runner.VersionLoader.VersionTableMetaData.TableName, Is.Not.Null);

            LoadVersionData(fakeMigrationVersion, fakeMigrationVersion2);

            runner.VersionLoader.LoadVersionInfo();
            runner.Rollback(1);

            _fakeVersionLoader.DidRemoveVersionTableGetCalled.ShouldBeFalse();
        }

        [Test]
        public void RollbackLastVersionShouldDeleteVersionInfoTable()
        {
            var runner = CreateRunner();

            const long fakeMigrationVersion = 2009010101;

            LoadVersionData(fakeMigrationVersion);

            Assert.That(runner.VersionLoader.VersionTableMetaData.TableName, Is.Not.Null);

            runner.Rollback(1);

            _fakeVersionLoader.DidRemoveVersionTableGetCalled.ShouldBeTrue();
        }

        [Test]
        public void RollbackToVersionZeroShouldDeleteVersionInfoTable()
        {
            var runner = CreateRunner();

            Assert.That(runner.VersionLoader.VersionTableMetaData.TableName, Is.Not.Null);

            runner.RollbackToVersion(0);

            _fakeVersionLoader.DidRemoveVersionTableGetCalled.ShouldBeTrue();
        }

        [Test]
        public void RollbackToVersionZeroShouldNotCreateVersionInfoTableAfterRemoval()
        {
            var runner = CreateRunner();

            var versionInfoTableName = runner.VersionLoader.VersionTableMetaData.TableName;

            runner.RollbackToVersion(0);

            //Should only be called once in setup
            _processorMock.Verify(
                pm => pm.Process(It.Is<CreateTableExpression>(
                    dte => dte.TableName == versionInfoTableName)
                    ),
                    Times.Once()
                );
        }

        [Test]
        public void RollbackToVersionShouldShouldLimitMigrationsToNamespace()
        {
            const long fakeMigration1 = 2011010101;
            const long fakeMigration2 = 2011010102;
            const long fakeMigration3 = 2011010103;

            var runner = CreateRunner();
            LoadVersionData(fakeMigration1,fakeMigration3);

            _fakeVersionLoader.Versions.Add(fakeMigration2);
            _fakeVersionLoader.LoadVersionInfo();

            runner.RollbackToVersion(2011010101);

            _fakeVersionLoader.Versions.ShouldContain(fakeMigration1);
            _fakeVersionLoader.Versions.ShouldContain(fakeMigration2);
            _fakeVersionLoader.Versions.ShouldNotContain(fakeMigration3);
        }

        [Test]
        public void RollbackToVersionZeroShouldShouldLimitMigrationsToNamespace()
        {
            const long fakeMigration1 = 2011010101;
            const long fakeMigration2 = 2011010102;
            const long fakeMigration3 = 2011010103;

            var runner = CreateRunner();
            LoadVersionData(fakeMigration1, fakeMigration2, fakeMigration3);

            _migrationList.Remove(fakeMigration1);
            _migrationList.Remove(fakeMigration2);
            _fakeVersionLoader.LoadVersionInfo();

            runner.RollbackToVersion(0);

            _fakeVersionLoader.Versions.ShouldContain(fakeMigration1);
            _fakeVersionLoader.Versions.ShouldContain(fakeMigration2);
            _fakeVersionLoader.Versions.ShouldNotContain(fakeMigration3);
        }

        [Test]
        public void RollbackShouldLimitMigrationsToNamespace()
        {
            var runner = CreateRunner();

            const long fakeMigration1 = 2011010101;
            const long fakeMigration2 = 2011010102;
            const long fakeMigration3 = 2011010103;

            LoadVersionData(fakeMigration1, fakeMigration3);

            _fakeVersionLoader.Versions.Add(fakeMigration2);
            _fakeVersionLoader.LoadVersionInfo();

            runner.Rollback(2);

            _fakeVersionLoader.Versions.ShouldNotContain(fakeMigration1);
            _fakeVersionLoader.Versions.ShouldContain(fakeMigration2);
            _fakeVersionLoader.Versions.ShouldNotContain(fakeMigration3);

            _fakeVersionLoader.DidRemoveVersionTableGetCalled.ShouldBeFalse();
        }

        [Test]
        public void RollbackToVersionShouldLoadVersionInfoIfVersionGreaterThanZero()
        {
            var runner = CreateRunner();

            var versionInfoTableName = runner.VersionLoader.VersionTableMetaData.TableName;

            runner.RollbackToVersion(1);

            _fakeVersionLoader.DidRemoveVersionTableGetCalled.ShouldBeFalse();

            //Once in setup
            _processorMock.Verify(
                pm => pm.Process(It.Is<CreateTableExpression>(
                    dte => dte.TableName == versionInfoTableName)
                    ),
                    Times.Exactly(1)
                );

            //After setup is done, fake version loader owns the process
            _fakeVersionLoader.DidLoadVersionInfoGetCalled.ShouldBe(true);
        }

        [Test]
        public void ValidateVersionOrderingShouldReturnNothingIfNoUnappliedMigrations()
        {
            const long version1 = 2011010101;
            const long version2 = 2011010102;

            var mockMigration1 = new Mock<IMigration>();
            var mockMigration2 = new Mock<IMigration>();

            var runner = CreateRunner();
            LoadVersionData(version1, version2);

            _migrationList.Clear();
            _migrationList.Add(version1,new MigrationInfo(version1, TransactionBehavior.Default, mockMigration1.Object));
            _migrationList.Add(version2, new MigrationInfo(version2, TransactionBehavior.Default, mockMigration2.Object));

            Assert.DoesNotThrow(() => runner.ValidateVersionOrder());

            _logMessages.ShouldContain(l => LineContainsAll(l, "Version ordering valid."));

            _fakeVersionLoader.DidRemoveVersionTableGetCalled.ShouldBeFalse();
        }

        [Test]
        public void ValidateVersionOrderingShouldReturnNothingIfUnappliedMigrationVersionIsGreaterThanLatestAppliedMigration()
        {
            const long version1 = 2011010101;
            const long version2 = 2011010102;

            var mockMigration1 = new Mock<IMigration>();
            var mockMigration2 = new Mock<IMigration>();

            var runner = CreateRunner();
            LoadVersionData(version1);

            _migrationList.Clear();
            _migrationList.Add(version1, new MigrationInfo(version1, TransactionBehavior.Default, mockMigration1.Object));
            _migrationList.Add(version2, new MigrationInfo(version2, TransactionBehavior.Default, mockMigration2.Object));

            Assert.DoesNotThrow(() => runner.ValidateVersionOrder());

            _logMessages.ShouldContain(l => LineContainsAll(l, "Version ordering valid."));

            _fakeVersionLoader.DidRemoveVersionTableGetCalled.ShouldBeFalse();
        }

        [Test]
        public void ValidateVersionOrderingShouldThrowExceptionIfUnappliedMigrationVersionIsLessThanGreatestAppliedMigrationVersion()
        {
            var runner = CreateRunner();

            const long version1 = 2011010101;
            const long version2 = 2011010102;
            const long version3 = 2011010103;
            const long version4 = 2011010104;

            var mockMigration1 = new Mock<IMigration>();
            var mockMigration2 = new Mock<IMigration>();
            var mockMigration3 = new Mock<IMigration>();
            var mockMigration4 = new Mock<IMigration>();

            LoadVersionData(version1, version4);

            _migrationList.Clear();
            _migrationList.Add(version1, new MigrationInfo(version1, TransactionBehavior.Default, mockMigration1.Object));
            _migrationList.Add(version2, new MigrationInfo(version2, TransactionBehavior.Default, mockMigration2.Object));
            _migrationList.Add(version3, new MigrationInfo(version3, TransactionBehavior.Default, mockMigration3.Object));
            _migrationList.Add(version4, new MigrationInfo(version4, TransactionBehavior.Default, mockMigration4.Object));

            var exception = Assert.Throws<VersionOrderInvalidException>(() => runner.ValidateVersionOrder());

            var invalidMigrations = exception.InvalidMigrations.ToList();
            invalidMigrations.Count.ShouldBe(2);
            invalidMigrations.Select(x => x.Key).ShouldContain(version2);
            invalidMigrations.Select(x => x.Key).ShouldContain(version3);

            _fakeVersionLoader.DidRemoveVersionTableGetCalled.ShouldBeFalse();
        }

        [Test]
        public void CanListVersions()
        {
            const long version1 = 2011010101;
            const long version2 = 2011010102;
            const long version3 = 2011010103;
            const long version4 = 2011010104;

            var mockMigration1 = new Mock<IMigration>();
            var mockMigration2 = new Mock<IMigration>();
            var mockMigration3 = new Mock<IMigration>();
            var mockMigration4 = new Mock<IMigration>();

            var runner = CreateRunner();

            LoadVersionData(version1, version3);

            _migrationList.Clear();
            _migrationList.Add(version1, new MigrationInfo(version1, TransactionBehavior.Default, mockMigration1.Object));
            _migrationList.Add(version2, new MigrationInfo(version2, TransactionBehavior.Default, mockMigration2.Object));
            _migrationList.Add(version3, new MigrationInfo(version3, TransactionBehavior.Default, mockMigration3.Object));
            _migrationList.Add(version4, new MigrationInfo(version4, TransactionBehavior.Default, true, mockMigration4.Object));

            runner.ListMigrations();

            _logMessages.ShouldContain(l => LineContainsAll(l, "2011010101: IMigrationProxy"));
            _logMessages.ShouldContain(l => LineContainsAll(l, "2011010102: IMigrationProxy (not applied)"));
            _logMessages.ShouldContain(l => LineContainsAll(l, "2011010103: IMigrationProxy (current)"));
            _logMessages.ShouldContain(l => LineContainsAll(l, "2011010104: IMigrationProxy (not applied, BREAKING)"));
        }

        [Test]
        public void IfMigrationHasAnInvalidExpressionDuringUpActionShouldThrowAnExceptionAndAnnounceTheError()
        {
            var invalidMigration = new Mock<IMigration>();
            var invalidExpression = new UpdateDataExpression {TableName = "Test"};
            invalidMigration.Setup(m => m.GetUpExpressions(It.IsAny<IMigrationContext>())).Callback((IMigrationContext mc) => mc.Expressions.Add(invalidExpression));

            var runner = CreateRunner();
            Assert.Throws<InvalidMigrationException>(() => runner.Up(invalidMigration.Object));

            var expectedErrorMessage = ErrorMessages.UpdateDataExpressionMustSpecifyWhereClauseOrAllRows;
            _logMessages.ShouldContain(l => LineContainsAll(l, $"UpdateDataExpression: {expectedErrorMessage}"));
        }

        [Test]
        public void IfMigrationHasAnInvalidExpressionDuringDownActionShouldThrowAnExceptionAndAnnounceTheError()
        {
            var invalidMigration = new Mock<IMigration>();
            var invalidExpression = new UpdateDataExpression { TableName = "Test" };
            invalidMigration.Setup(m => m.GetDownExpressions(It.IsAny<IMigrationContext>())).Callback((IMigrationContext mc) => mc.Expressions.Add(invalidExpression));

            var runner = CreateRunner();
            Assert.Throws<InvalidMigrationException>(() => runner.Down(invalidMigration.Object));

            var expectedErrorMessage = ErrorMessages.UpdateDataExpressionMustSpecifyWhereClauseOrAllRows;
            _logMessages.ShouldContain(l => LineContainsAll(l, $"UpdateDataExpression: {expectedErrorMessage}"));
        }

        [Test]
        public void IfMigrationHasTwoInvalidExpressionsShouldAnnounceBothErrors()
        {
            var invalidMigration = new Mock<IMigration>();
            var invalidExpression = new UpdateDataExpression { TableName = "Test" };
            var secondInvalidExpression = new CreateColumnExpression();
            invalidMigration.Setup(m => m.GetUpExpressions(It.IsAny<IMigrationContext>()))
                .Callback((IMigrationContext mc) => { mc.Expressions.Add(invalidExpression); mc.Expressions.Add(secondInvalidExpression); });

            var runner = CreateRunner();
            Assert.Throws<InvalidMigrationException>(() => runner.Up(invalidMigration.Object));

            _logMessages.ShouldContain(l => LineContainsAll(l, $"UpdateDataExpression: {ErrorMessages.UpdateDataExpressionMustSpecifyWhereClauseOrAllRows}"));
            _logMessages.ShouldContain(l => LineContainsAll(l, $"CreateColumnExpression: {ErrorMessages.TableNameCannotBeNullOrEmpty}"));
        }

        [Test]
        public void CanLoadCustomMigrationConventions()
        {
            var runner = CreateRunner();
            Assert.That(runner.Conventions, Is.TypeOf<CustomMigrationConventions>());
        }

        [Test]
        public void CanLoadDefaultMigrationConventionsIfNoCustomConventionsAreSpecified()
        {
            var processorMock = new Mock<IMigrationProcessor>(MockBehavior.Loose);
            var serviceProvider = ServiceCollectionExtensions.CreateServices(false)
                .WithProcessor(processorMock)
                .BuildServiceProvider();
            var runner = (MigrationRunner) serviceProvider.GetRequiredService<IMigrationRunner>();
            Assert.That(runner.Conventions, Is.TypeOf<DefaultMigrationRunnerConventions>());
        }

        [Test]
        public void CanBlockBreakingChangesByDefault()
        {
            var runner = CreateRunner(sc => sc.Configure<RunnerOptions>(opt => opt.AllowBreakingChange = false));

            InvalidOperationException ex = Assert.Throws<InvalidOperationException>(() =>
                runner.ApplyMigrationUp(
                    new MigrationInfo(7, TransactionBehavior.Default, true, new TestBreakingMigration()), true));

            Assert.That(ex, Is.Not.Null);

            Assert.That(
                ex.Message, Is.EqualTo("The migration 7: TestBreakingMigration is identified as a breaking change, and will not be executed unless the necessary flag (allow-breaking-changes|abc) is passed to the runner."));
        }

        [Test]
        public void CanRunBreakingChangesIfSpecified()
        {
            _serviceCollection
                .Configure<RunnerOptions>(opt => opt.AllowBreakingChange = true);

            var runner = CreateRunner();

            Assert.DoesNotThrow(() =>
                runner.ApplyMigrationUp(
                    new MigrationInfo(7, TransactionBehavior.Default, true, new TestBreakingMigration()), true));
        }

        [Test]
        public void CanRunBreakingChangesInPreview()
        {
            _serviceCollection
                .Configure<RunnerOptions>(opt => opt.AllowBreakingChange = true)
                .Configure<ProcessorOptions>(opt => opt.PreviewOnly = true);

            var runner = CreateRunner();

            Assert.DoesNotThrow(() =>
                runner.ApplyMigrationUp(
                    new MigrationInfo(7, TransactionBehavior.Default, true, new TestBreakingMigration()), true));
        }

        [Test]
        public void TestLoadVersionInfoIfRequired()
        {
            var runner = CreateRunner();

            runner.LoadVersionInfoIfRequired().ShouldBeTrue();
            runner.LoadVersionInfoIfRequired().ShouldBeFalse();
        }

        [Test]
        public void CanLoadCustomMigrationScopeHandler()
        {
            _serviceCollection.AddScoped<IMigrationScopeManager>(scoped => { return _migrationScopeHandlerMock.Object; });
            var runner = CreateRunner();
            runner.BeginScope();
            _migrationScopeHandlerMock.Verify(x => x.BeginScope(), Times.Once());
        }

        [Test]
        public void CanLoadDefaultMigrationScopeHandlerIfNoCustomHandlerIsSpecified()
        {
            var runner = CreateRunner();
            BindingFlags bindFlags = BindingFlags.Instance | BindingFlags.NonPublic;
            FieldInfo field = typeof(MigrationRunner).GetField("_migrationScopeManager", bindFlags);
            Assert.That(field.GetValue(runner), Is.TypeOf<MigrationScopeHandler>());
        }

        [Test]
        public void DoesRunMigrationsThatMeetConstraints()
        {
            _migrationList.Clear();
            _migrationList.Add(1, new MigrationInfo(1, TransactionBehavior.Default, new Step1Migration()));
            _migrationList.Add(2, new MigrationInfo(2, TransactionBehavior.Default, new Step2Migration()));
            _migrationList.Add(3, new MigrationInfo(3, TransactionBehavior.Default, new Step2Migration2()));
            var runner = CreateRunner();
            runner.MigrateUp();
            Assert.That(runner.VersionLoader.VersionInfo.Latest(), Is.EqualTo(1));
        }

        [Test]
        public void DoesRunMigrationsThatDoMeetConstraints()
        {
            _migrationList.Clear();
            _migrationList.Add(1, new MigrationInfo(1, TransactionBehavior.Default, new Step1Migration()));
            _migrationList.Add(2, new MigrationInfo(2, TransactionBehavior.Default, new Step2Migration()));
            _migrationList.Add(3, new MigrationInfo(3, TransactionBehavior.Default, new Step2Migration2()));
            var runner = CreateRunner();
            runner.MigrateUp();
            runner.MigrateUp(); // run migrations second time, this time satisfying constraints
            Assert.That(runner.VersionLoader.VersionInfo.Latest(), Is.EqualTo(3));
        }

        [Test]
        public void MultipleConstraintsEachNeedsToReturnTrue()
        {
            _migrationList.Clear();
            _migrationList.Add(1, new MigrationInfo(1, TransactionBehavior.Default, new MultipleConstraintsMigration()));
            var runner = CreateRunner();
            runner.MigrateUp();
            Assert.That(runner.VersionLoader.VersionInfo.Latest(), Is.EqualTo(0));
        }

        [Test]
        public void DoesRunMigrationWithPositiveConstraint()
        {
            _migrationList.Clear();
            _migrationList.Add(1, new MigrationInfo(1, TransactionBehavior.Default, new ConstrainedMigrationSuccess()));
            var runner = CreateRunner();
            runner.MigrateUp();
            Assert.That(runner.VersionLoader.VersionInfo.Latest(), Is.EqualTo(1));
        }

        [Test]
        public void MigrateUpShouldValidateConnectionAndThrowExceptionForInvalidConnectionString()
        {
            // Arrange
            _migrationList.Clear();
            _migrationList.Add(1, new MigrationInfo(1, TransactionBehavior.Default, new TestMigration()));
            
            var runner = CreateRunner();

            // Setup processor mock to throw exception on BeginTransaction AFTER runner initialization
            // Use SetupSequence to throw on the validation call (which is the first call after initialization)
            _processorMock.Setup(x => x.BeginTransaction())
                .Throws(new ArgumentException("Invalid connection string"));

            // Act & Assert
            var exception = Assert.Throws<UndeterminableConnectionException>(() => runner.MigrateUp());
            Assert.That(exception.Message, Does.Contain("Failed to establish database connection"));
            Assert.That(exception.InnerException, Is.Not.Null);
            Assert.That(exception.InnerException.Message, Does.Contain("Invalid connection string"));
        }

        [Test]
        public void MigrateUpShouldSkipConnectionValidationInPreviewMode()
        {
            // Arrange
            _migrationList.Clear();
            _migrationList.Add(1, new MigrationInfo(1, TransactionBehavior.Default, new TestMigration()));
            
            var runner = CreateRunner(services =>
            {
                services.Configure<ProcessorOptions>(opt => opt.PreviewOnly = true);
            });

            // Setup processor mock to throw exception on BeginTransaction AFTER runner initialization
            _processorMock.Setup(x => x.BeginTransaction())
                .Throws(new ArgumentException("Invalid connection string"));

            // Act & Assert - Should not throw exception in preview mode
            Assert.DoesNotThrow(() => runner.MigrateUp());
        }

        [Test]
        public void MigrateUpShouldValidateConnectionEvenWhenNoMigrationsToApply()
        {
            // Arrange
            _migrationList.Clear(); // No migrations to apply
            
            var runner = CreateRunner();

            // Setup processor mock to throw exception on BeginTransaction AFTER runner initialization
            _processorMock.Setup(x => x.BeginTransaction())
                .Throws(new ArgumentException("Invalid connection string"));

            // Act & Assert - Should still validate connection even with no migrations
            var exception = Assert.Throws<UndeterminableConnectionException>(() => runner.MigrateUp());
            Assert.That(exception.Message, Does.Contain("Failed to establish database connection"));
            Assert.That(exception.InnerException, Is.Not.Null);
            Assert.That(exception.InnerException.Message, Does.Contain("Invalid connection string"));
        }

        [Test]
        public void MigrationsToApplyAreDeterminedAfterBeforeAllMaintenanceMigrationsRun()
        {
            // Regression test for https://github.com/fluentmigrator/fluentmigrator/issues/2220
            //
            // The list of migrations to apply must be computed *after* the BeforeAll maintenance
            // migrations have run, since those migrations may be used (e.g. via a database lock) to
            // coordinate multiple application servers running migrations concurrently. If another
            // process applies a migration while this process is waiting for the lock to be acquired,
            // that migration must not be re-applied once the lock is obtained.
            const long migrationVersion = 2011010101;

            _migrationList.Clear();
            _migrationList.Add(migrationVersion, new MigrationInfo(migrationVersion, TransactionBehavior.Default, new TestMigration()));

            var maintenanceLoaderMock = new Mock<IMaintenanceLoader>(MockBehavior.Loose);
            maintenanceLoaderMock
                .Setup(x => x.LoadMaintenance(MigrationStage.BeforeAll))
                .Returns(() => new List<IMigrationInfo>
                {
                    new NonAttributedMigrationToMigrationInfoAdapter(new AcquireLockAndApplyMigrationsElsewhereMigration(
                        () => _fakeVersionLoader.Versions.Add(migrationVersion)))
                });
            maintenanceLoaderMock
                .Setup(x => x.LoadMaintenance(It.Is<MigrationStage>(s => s != MigrationStage.BeforeAll)))
                .Returns(() => new List<IMigrationInfo>());

            var runner = CreateRunner(services => services.AddSingleton(maintenanceLoaderMock.Object));

            runner.MigrateUp();

            Assert.That(_fakeVersionLoader.Versions, Does.Contain(migrationVersion));
            _logMessages.ShouldNotContain(l => LineContainsAll(l, "Test", "migrating"));
        }

        private static bool LineContainsAll(string line, params string[] words)
        {
            var pattern = string.Join(".*?", words.Select(Regex.Escape));
            return Regex.IsMatch(line, pattern);
        }

        public class CustomMigrationConventions : MigrationRunnerConventions
        {
        }

        private class AcquireLockAndApplyMigrationsElsewhereMigration : Migration
        {
            private readonly Action _onUp;

            public AcquireLockAndApplyMigrationsElsewhereMigration(Action onUp)
            {
                _onUp = onUp;
            }

            public override void Up()
            {
                _onUp();
            }

            public override void Down()
            {
            }
        }
    }
}
