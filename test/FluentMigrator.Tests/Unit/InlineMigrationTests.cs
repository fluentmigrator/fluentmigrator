#region License
// Copyright (c) 2007-2026, Fluent Migrator Project
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at http://www.apache.org/licenses/LICENSE-2.0
#endregion

using System;
using System.IO;
using System.Linq;

using FluentMigrator.Builders.Delete;
using FluentMigrator.Exceptions;
using FluentMigrator.Infrastructure.Extensions;
using FluentMigrator.Runner;
using FluentMigrator.Runner.Exceptions;
using FluentMigrator.Runner.Infrastructure;
using FluentMigrator.Runner.Initialization;

using Microsoft.Extensions.DependencyInjection;

using NUnit.Framework;

using Shouldly;

namespace FluentMigrator.Tests.Unit
{
    [TestFixture]
    [Category("InlineMigration")]
    public class InlineMigrationTests
    {
        [Test]
        public void ConventionsAndLoaderResolveInlineMigrationStepsAndMetadata()
        {
            DefaultMigrationRunnerConventions.Instance.TypeIsMigration(typeof(TableMigrations)).ShouldBeTrue();
            DefaultMigrationRunnerConventions.Instance.TypeIsMigration(typeof(NonAttributedChildMigration)).ShouldBeFalse();

            var migrations = CreateProvider(null, typeof(TableMigrations)).GetRequiredService<IMigrationInformationLoader>().LoadMigrations();
            migrations.Keys.ShouldBe(new long[] { 1, 2, 5 });
            migrations[1].GetName().ShouldBe("1: TableMigrations");
            migrations[1].Description.ShouldBe("Creates tables");
            migrations[1].TransactionBehavior.ShouldBe(TransactionBehavior.Default);
            migrations[1].IsAttributed().ShouldBeTrue();
            migrations[1].Trait("env").ShouldBe("test");
            migrations[2].TransactionBehavior.ShouldBe(TransactionBehavior.None);
            migrations[5].TransactionBehavior.ShouldBe(TransactionBehavior.Default);
        }

        [Test]
        [TestCase(typeof(MissingVersionMigration), typeof(InvalidOperationException))]
        [TestCase(typeof(OutOfRangeMigration), typeof(InvalidOperationException))]
        [TestCase(typeof(InvertedRangeMigration), typeof(InvalidOperationException))]
        [TestCase(typeof(DuplicateVersionMigration), typeof(DuplicateMigrationException))]
        public void InvalidInlineMigrationDefinitionsThrow(Type migrationType, Type expectedException) =>
            Assert.Throws(expectedException, () => CreateProvider(null, migrationType).GetRequiredService<IMigrationInformationLoader>().LoadMigrations());

        [Test]
        public void InlineMigrationAttributeRequiresInlineMigrationBaseClass()
        {
            var exception = Assert.Throws<InvalidOperationException>(
                () => CreateProvider(null, typeof(IncorrectBaseMigration)).GetRequiredService<IMigrationInformationLoader>().LoadMigrations());
            exception.Message.ShouldContain(nameof(InlineMigration));
        }

        [Test]
        public void ExpressionsMustBeDeclaredInsideInlineDuringDiscovery()
        {
            var exception = Assert.Throws<InvalidOperationException>(
                () => CreateProvider(null, typeof(ExpressionOutsideInlineMigration)).GetRequiredService<IMigrationInformationLoader>().LoadMigrations());
            exception.Message.ShouldContain("inside Inline");
        }

        [Test]
        public void RollbackRequiresMatchingDownVersionsAndUpSideTransactionBehavior()
        {
            AssertRollbackFails(typeof(MissingDownStepMigration), "no step for version 1");
            AssertRollbackFails(typeof(ExtraDownStepMigration), "not declared by Up()");
            AssertRollbackFails(typeof(DownTransactionBehaviorMigration), "must be configured on the Up() step");
        }

        [Test]
        public void RunnerExecutesInlineStepsUpAndDownWithPerStepVersions()
        {
            var dbPath = Path.GetTempFileName();
            try
            {
                using var provider = CreateProvider(dbPath, typeof(ReversibleAllRootsMigration));
                var runner = provider.GetRequiredService<IMigrationRunner>();
                var processor = provider.GetRequiredService<IMigrationProcessor>();

                runner.MigrateUp(2);
                processor.TableExists(null, "Items").ShouldBeTrue();
                processor.ColumnExists(null, "Items", "Note").ShouldBeFalse();

                runner.MigrateUp();
                processor.ColumnExists(null, "Items", "Note").ShouldBeTrue();
                processor.TableExists(null, "TempItems").ShouldBeFalse();
                processor.ReadTableData(null, "Items").Tables[0].Rows[0]["Title"].ShouldBe("Updated");

                runner.MigrateDown(1);
                processor.TableExists(null, "Items").ShouldBeTrue();
                processor.ColumnExists(null, "Items", "Note").ShouldBeFalse();

                runner.MigrateDown(0);
                processor.TableExists(null, "Items").ShouldBeFalse();
            }
            finally { if (File.Exists(dbPath)) File.Delete(dbPath); }
        }

        [Test]
        public void InlineForwardOnlyChildMigrationAndPartialFailureBehaveCorrectly()
        {
            var dbPath = Path.GetTempFileName();
            var dbPath2 = Path.GetTempFileName();
            try
            {
                using var provider = CreateProvider(dbPath, typeof(AttributedCallerMigration));
                var runner = provider.GetRequiredService<IMigrationRunner>();
                runner.MigrateUp();
                provider.GetRequiredService<IMigrationProcessor>().TableExists(null, "ChildTable").ShouldBeTrue();
                Should.Throw<InvalidOperationException>(() => runner.MigrateDown(0));

                using var provider2 = CreateProvider(dbPath2, typeof(PartialFailureMigration));
                Should.Throw<Exception>(() => provider2.GetRequiredService<IMigrationRunner>().MigrateUp());
                var p2 = provider2.GetRequiredService<IMigrationProcessor>();
                p2.TableExists(null, "FirstStep").ShouldBeTrue();
                p2.TableExists(null, "SecondStep").ShouldBeFalse();
            }
            finally { if (File.Exists(dbPath)) File.Delete(dbPath); if (File.Exists(dbPath2)) File.Delete(dbPath2); }
        }

        [Test]
        public void NoneStepRunsInsideSessionTransactionWhenTransactionPerSessionIsEnabled()
        {
            var dbPath = Path.GetTempFileName();
            try
            {
                using var provider = CreateProvider(dbPath, configureRunner: o => o.TransactionPerSession = true, typeof(NoneStepThenFailureMigration));
                Should.Throw<Exception>(() => provider.GetRequiredService<IMigrationRunner>().MigrateUp());
                provider.GetRequiredService<IMigrationProcessor>().TableExists(null, "NoneStepTable").ShouldBeFalse();
            }
            finally { if (File.Exists(dbPath)) File.Delete(dbPath); }
        }

        [Test]
        public void ValidationAndVersionOrderErrorsNameDeclaringInlineMigrationClass()
        {
            var dbPath = Path.GetTempFileName();
            var dbPath2 = Path.GetTempFileName();
            try
            {
                using var provider = CreateProvider(dbPath, typeof(InvalidExpressionStepMigration));
                var validationEx = Assert.Throws<InvalidMigrationException>(() => provider.GetRequiredService<IMigrationRunner>().MigrateUp());
                validationEx.Message.ShouldContain(nameof(InvalidExpressionStepMigration));
                validationEx.Message.ShouldNotContain("InlineStepMigration");

                using (var seedProvider = CreateProvider(dbPath2, typeof(SecondVersionOnlyMigration)))
                    seedProvider.GetRequiredService<IMigrationRunner>().MigrateUp();

                using var orderProvider = CreateProvider(dbPath2, typeof(OutOfOrderInlineMigration), typeof(SecondVersionOnlyMigration));
                var orderEx = Assert.Throws<VersionOrderInvalidException>(() => orderProvider.GetRequiredService<IMigrationRunner>().ValidateVersionOrder());
                orderEx.Message.ShouldContain(nameof(OutOfOrderInlineMigration));
                orderEx.Message.ShouldNotContain("InlineStepMigration");
            }
            finally { if (File.Exists(dbPath)) File.Delete(dbPath); if (File.Exists(dbPath2)) File.Delete(dbPath2); }
        }

        private static ServiceProvider CreateProvider(string dbPath, params Type[] migrationTypes) =>
            CreateProvider(dbPath, null, migrationTypes);

        private static ServiceProvider CreateProvider(string dbPath, Action<RunnerOptions> configureRunner, params Type[] migrationTypes) =>
            ServiceCollectionExtensions.CreateServices(addAssemblySource: false)
                .ConfigureRunner(rb => { rb.AddSQLite().WithTypes(migrationTypes); if (dbPath != null) rb.WithGlobalConnectionString($"Data Source={dbPath};Pooling=False;"); })
                .Configure<RunnerOptions>(o => configureRunner?.Invoke(o))
                .BuildServiceProvider();

        private static void AssertRollbackFails(Type migrationType, string expectedMessage)
        {
            var dbPath = Path.GetTempFileName();
            try
            {
                using var provider = CreateProvider(dbPath, migrationType);
                var runner = provider.GetRequiredService<IMigrationRunner>();
                runner.MigrateUp();
                var exception = Assert.Throws<InvalidOperationException>(() => runner.MigrateDown(0));
                exception.Message.ShouldContain(expectedMessage);
            }
            finally { if (File.Exists(dbPath)) File.Delete(dbPath); }
        }

        [InlineMigration(From = 1, To = 5, Description = "Creates tables"), MigrationTrait("env", "test")]
        private sealed class TableMigrations : InlineForwardOnlyMigration
        {
            public override void Up()
            {
                Inline(() => Create.Table("Foo").WithColumn("Id").AsInt32().PrimaryKey()).WithMigrationVersion(1).WithTransactionBehavior(TransactionBehavior.Default);
                Inline(() => Execute.Sql("SELECT 1")).WithMigrationVersion(2).WithTransactionBehavior(TransactionBehavior.None);
                Inline(() => Create.Table("Baz").WithColumn("Id").AsInt32().PrimaryKey()).WithMigrationVersion(5);
            }
        }

        [InlineMigration(From = 1, To = 5)] private sealed class MissingVersionMigration : InlineForwardOnlyMigration { public override void Up() => Inline(() => Execute.Sql("SELECT 1")); }
        [InlineMigration(From = 1, To = 5)] private sealed class OutOfRangeMigration : InlineForwardOnlyMigration { public override void Up() => Inline(() => Execute.Sql("SELECT 1")).WithMigrationVersion(6); }
        [InlineMigration(From = 5, To = 1)] private sealed class InvertedRangeMigration : InlineForwardOnlyMigration { public override void Up() => Inline(() => Execute.Sql("SELECT 1")).WithMigrationVersion(2); }
        [InlineMigration(From = 1, To = 5)] private sealed class DuplicateVersionMigration : InlineForwardOnlyMigration { public override void Up() { Inline(() => Execute.Sql("SELECT 1")).WithMigrationVersion(1); Inline(() => Execute.Sql("SELECT 2")).WithMigrationVersion(1); } }
        [InlineMigration(From = 1, To = 5)] private sealed class IncorrectBaseMigration : Migration { public override void Up() { } public override void Down() { } }
        [InlineMigration(From = 1, To = 5)] private sealed class ExpressionOutsideInlineMigration : InlineForwardOnlyMigration { public override void Up() => Create.Table("OutsideInline").WithColumn("Id").AsInt32(); }

        [InlineMigration(From = 1, To = 1)]
        private sealed class MissingDownStepMigration : InlineMigration
        {
            public override void Up() => Inline(() => Create.Table("MissingDown").WithColumn("Id").AsInt32()).WithMigrationVersion(1);
            public override void Down() { }
        }

        [InlineMigration(From = 1, To = 2)]
        private sealed class ExtraDownStepMigration : InlineMigration
        {
            public override void Up() => Inline(() => Create.Table("ExtraDown").WithColumn("Id").AsInt32()).WithMigrationVersion(1);
            public override void Down() => Inline(() => Delete.Table("ExtraDown")).WithMigrationVersion(2);
        }

        [InlineMigration(From = 1, To = 1)]
        private sealed class DownTransactionBehaviorMigration : InlineMigration
        {
            public override void Up() => Inline(() => Create.Table("DownTransaction").WithColumn("Id").AsInt32()).WithMigrationVersion(1);
            public override void Down() => Inline(() => Delete.Table("DownTransaction")).WithMigrationVersion(1).WithTransactionBehavior(TransactionBehavior.None);
        }

        [InlineMigration(From = 1, To = 6)]
        private sealed class ReversibleAllRootsMigration : InlineMigration
        {
            public override void Up()
            {
                Inline(() => Create.Table("Items").WithColumn("Id").AsInt32().PrimaryKey().WithColumn("Title").AsString(50).NotNullable()).WithMigrationVersion(1);
                Inline(() => Create.Table("TempItems").WithColumn("Id").AsInt32().PrimaryKey()).WithMigrationVersion(2);
                Inline(() => Alter.Table("Items").AddColumn("Note").AsString(100).Nullable()).WithMigrationVersion(3);
                Inline(() => Execute.Sql("INSERT INTO Items (Id, Title) VALUES (1, 'Initial')")).WithMigrationVersion(4);
                Inline(() => Update.Table("Items").Set(new { Title = "Updated" }).Where(new { Id = 1 })).WithMigrationVersion(5);
                Inline(() => Delete.Table("TempItems")).WithMigrationVersion(6);
            }
            public override void Down()
            {
                Inline(() => Create.Table("TempItems").WithColumn("Id").AsInt32().PrimaryKey()).WithMigrationVersion(6);
                Inline(() => Update.Table("Items").Set(new { Title = "Initial" }).Where(new { Id = 1 })).WithMigrationVersion(5);
                Inline(() => Delete.FromTable("Items").Row(new { Id = 1 })).WithMigrationVersion(4);
                Inline(() => Delete.Column("Note").FromTable("Items")).WithMigrationVersion(3);
                Inline(() => Delete.Table("TempItems")).WithMigrationVersion(2);
                Inline(() => Delete.Table("Items")).WithMigrationVersion(1);
            }
        }

        private sealed class NonAttributedChildMigration : ForwardOnlyMigration { public override void Up() => Create.Table("ChildTable").WithColumn("Id").AsInt32().PrimaryKey(); }
        [InlineMigration("Calls Migration inline.", From = 1, To = 1)] private sealed class AttributedCallerMigration : InlineForwardOnlyMigration { public override void Up() => Inline<NonAttributedChildMigration>().WithMigrationVersion(1); }

        [InlineMigration(From = 1, To = 2)]
        private sealed class PartialFailureMigration : InlineForwardOnlyMigration
        {
            public override void Up()
            {
                Inline(() => Create.Table("FirstStep").WithColumn("Id").AsInt32().PrimaryKey()).WithMigrationVersion(1).WithTransactionBehavior(TransactionBehavior.Default);
                Inline(() => Execute.Sql("SELECT * FROM NonExistentTable_Failure")).WithMigrationVersion(2).WithTransactionBehavior(TransactionBehavior.Default);
            }
        }

        [InlineMigration(From = 1, To = 2)]
        private sealed class NoneStepThenFailureMigration : InlineForwardOnlyMigration
        {
            public override void Up()
            {
                Inline(() => Create.Table("NoneStepTable").WithColumn("Id").AsInt32().PrimaryKey()).WithMigrationVersion(1).WithTransactionBehavior(TransactionBehavior.None);
                Inline(() => Execute.Sql("SELECT * FROM NonExistentTable_Failure")).WithMigrationVersion(2);
            }
        }

        [InlineMigration(From = 1, To = 1)]
        private sealed class InvalidExpressionStepMigration : InlineForwardOnlyMigration
        {
            public override void Up() => Inline(() => Create.Table(string.Empty).WithColumn("Id").AsInt32()).WithMigrationVersion(1);
        }

        [InlineMigration(From = 2, To = 2)]
        private sealed class SecondVersionOnlyMigration : InlineForwardOnlyMigration
        {
            public override void Up() => Inline(() => Create.Table("VersionTwoTable").WithColumn("Id").AsInt32().PrimaryKey()).WithMigrationVersion(2);
        }

        [InlineMigration(From = 1, To = 1)]
        private sealed class OutOfOrderInlineMigration : InlineForwardOnlyMigration
        {
            public override void Up() => Inline(() => Create.Table("OutOfOrderTable").WithColumn("Id").AsInt32().PrimaryKey()).WithMigrationVersion(1);
        }
    }
}
