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
using FluentMigrator.Runner.Infrastructure;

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
        public void GenericNumericVersionAcceptsIntegralTypesAndRejectsInvalidTypes()
        {
            new GenericVersionMigration().GetMigrationInfos().Select(i => i.Version).ShouldBe(new long[] { 3 });
            Assert.Throws<ArgumentException>(() => new BoolVersionMigration().GetMigrationInfos());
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

        private static ServiceProvider CreateProvider(string dbPath, params Type[] migrationTypes) =>
            ServiceCollectionExtensions.CreateServices(addAssemblySource: false)
                .ConfigureRunner(rb => { rb.AddSQLite().WithTypes(migrationTypes); if (dbPath != null) rb.WithGlobalConnectionString($"Data Source={dbPath};Pooling=False;"); })
                .BuildServiceProvider();

        [InlineMigration(From = 1, To = 5, Description = "Creates tables"), MigrationTrait("env", "test")]
        private sealed class TableMigrations : InlineForwardOnlyMigration
        {
            public override void Up()
            {
                Inline(c => c.Table("Foo").WithColumn("Id").AsInt32().PrimaryKey()).WithMigrationVersion(1).WithTransactionMode(TransactionMode.TransactionPerMigration);
                Inline(e => e.Sql("SELECT 1")).WithMigrationVersion(2).WithTransactionMode(TransactionMode.None);
                Inline(c => c.Table("Baz").WithColumn("Id").AsInt32().PrimaryKey()).WithMigrationVersion(5);
            }
        }

        [InlineMigration(From = 1, To = 5)] private sealed class MissingVersionMigration : InlineForwardOnlyMigration { public override void Up() => Inline(e => e.Sql("SELECT 1")); }
        [InlineMigration(From = 1, To = 5)] private sealed class OutOfRangeMigration : InlineForwardOnlyMigration { public override void Up() => Inline(e => e.Sql("SELECT 1")).WithMigrationVersion(6); }
        [InlineMigration(From = 5, To = 1)] private sealed class InvertedRangeMigration : InlineForwardOnlyMigration { public override void Up() => Inline(e => e.Sql("SELECT 1")).WithMigrationVersion(2); }
        [InlineMigration(From = 1, To = 5)] private sealed class DuplicateVersionMigration : InlineForwardOnlyMigration { public override void Up() { Inline(e => e.Sql("SELECT 1")).WithMigrationVersion(1); Inline(e => e.Sql("SELECT 2")).WithMigrationVersion(1); } }
        [InlineMigration(From = 1, To = 5)] private sealed class GenericVersionMigration : InlineForwardOnlyMigration { public override void Up() => Inline(e => e.Sql("SELECT 1")).WithMigrationVersion<short>(3); }
        [InlineMigration(From = 0, To = 5)] private sealed class BoolVersionMigration : InlineForwardOnlyMigration { public override void Up() => Inline(e => e.Sql("SELECT 1")).WithMigrationVersion(true); }

        [InlineMigration(From = 1, To = 6)]
        private sealed class ReversibleAllRootsMigration : InlineMigration
        {
            public override void Up()
            {
                Inline(c => c.Table("Items").WithColumn("Id").AsInt32().PrimaryKey().WithColumn("Title").AsString(50).NotNullable()).WithMigrationVersion(1);
                Inline(c => c.Table("TempItems").WithColumn("Id").AsInt32().PrimaryKey()).WithMigrationVersion(2);
                Inline(a => a.Table("Items").AddColumn("Note").AsString(100).Nullable()).WithMigrationVersion(3);
                Inline(e => e.Sql("INSERT INTO Items (Id, Title) VALUES (1, 'Initial')")).WithMigrationVersion(4);
                Inline(u => u.Table("Items").Set(new { Title = "Updated" }).Where(new { Id = 1 })).WithMigrationVersion(5);
                Inline((IDeleteExpressionRoot d) => d.Table("TempItems")).WithMigrationVersion(6);
            }
            public override void Down()
            {
                Inline(d => d.Column("Note").FromTable("Items")).WithMigrationVersion(3);
                Inline((IDeleteExpressionRoot d) => d.Table("Items")).WithMigrationVersion(1);
            }
        }

        private sealed class NonAttributedChildMigration : ForwardOnlyMigration { public override void Up() => Create.Table("ChildTable").WithColumn("Id").AsInt32().PrimaryKey(); }
        [InlineMigration("Calls Migration inline.", From = 1, To = 1)] private sealed class AttributedCallerMigration : InlineForwardOnlyMigration { public override void Up() => Inline<NonAttributedChildMigration>().WithMigrationVersion(1); }

        [InlineMigration(From = 1, To = 2)]
        private sealed class PartialFailureMigration : InlineForwardOnlyMigration
        {
            public override void Up()
            {
                Inline(c => c.Table("FirstStep").WithColumn("Id").AsInt32().PrimaryKey()).WithMigrationVersion(1).WithTransactionMode(TransactionMode.TransactionPerMigration);
                Inline(e => e.Sql("SELECT * FROM NonExistentTable_Failure")).WithMigrationVersion(2).WithTransactionMode(TransactionMode.TransactionPerMigration);
            }
        }
    }
}
