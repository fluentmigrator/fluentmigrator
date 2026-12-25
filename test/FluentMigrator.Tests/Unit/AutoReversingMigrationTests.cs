#region License
//
// Copyright (c) 2018, Fluent Migrator Project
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
using System.Collections.ObjectModel;
using System.Linq;

using FluentMigrator.Expressions;
using FluentMigrator.Infrastructure;
using FluentMigrator.Runner;
using FluentMigrator.Runner.Conventions;

using Moq;

using NUnit.Framework;

using Shouldly;

namespace FluentMigrator.Tests.Unit
{
    [TestFixture]
    [Category("Migration")]
    public class AutoReversingMigrationTests
    {
        private Mock<IMigrationContext> _context;

        [SetUp]
        public void SetUp()
        {
            _context = new Mock<IMigrationContext>();
            _context.SetupAllProperties();
        }

        [TestCase(false, "CK_Bookings_Start_End")]
        [TestCase(true, "custom_window_End_gt_Start")]
        public void DownDropsTheCheckNamedByTheCreateConvention(bool custom, string expected)
        {
            var conventions = new DefaultConventionSet();
            if (custom)
            {
                conventions.CheckConstraintConventions.Clear();
                conventions.CheckConstraintConventions.Add(new ConditionNameConvention());
            }

            var migration = new CheckMigration();
            _context.Object.Expressions = new Collection<IMigrationExpression>();
            migration.GetUpExpressions(_context.Object);
            var create = (CreateCheckConstraintExpression)_context.Object.Expressions.Single().Apply(conventions);

            _context.Object.Expressions = new Collection<IMigrationExpression>();
            migration.GetDownExpressions(_context.Object);
            var delete = (DeleteCheckConstraintExpression)_context.Object.Expressions.Single().Apply(conventions);

            Assert.That(create.Constraint.ConstraintName, Is.EqualTo(expected));
            Assert.That(delete.Constraint.ConstraintName, Is.EqualTo(expected));
            Assert.That(delete.Constraint.Condition, Is.Null);
            Assert.That(delete.Constraint.AdditionalFeatures, Is.Empty);
        }

        private sealed class CheckMigration : AutoReversingMigration
        {
            public override void Up()
            {
                var options = Create.Check().OnTable("Bookings").Columns("Start", "End").Condition("End > Start");
                ((ISupportAdditionalFeatures)options).AdditionalFeatures["NamingGroup"] = "window";
            }
        }

        private sealed class ConditionNameConvention : ICheckConstraintConvention
        {
            public ICheckConstraintExpression Apply(ICheckConstraintExpression expression)
            {
                expression.Constraint.ConstraintName = "custom_" + expression.Constraint.AdditionalFeatures["NamingGroup"]
                    + "_" + expression.Constraint.Condition.Replace(" > ", "_gt_");
                return expression;
            }
        }

        [Test]
        public void CreateTableUpAutoReversingMigrationGivesDeleteTableDown()
        {
            var autoReversibleMigration = new TestAutoReversingMigration();
            _context.Object.Expressions = new Collection<IMigrationExpression>();
            autoReversibleMigration.GetDownExpressions(_context.Object);

            Assert.That(_context.Object.Expressions.Any(me => me is DeleteTableExpression expression && expression.TableName == "Foo"));
        }

        [Test]
        public void DownMigrationsAreInReverseOrderOfUpMigrations()
        {
            var autoReversibleMigration = new TestAutoReversingMigration();
            _context.Object.Expressions = new Collection<IMigrationExpression>();
            autoReversibleMigration.GetDownExpressions(_context.Object);

            Assert.That(_context.Object.Expressions.ToList()[0], Is.AssignableFrom(typeof(RenameTableExpression)));
            Assert.That(_context.Object.Expressions.ToList()[1], Is.AssignableFrom(typeof(DeleteTableExpression)));
        }

        /// <summary>
        /// A migration can delegate its down direction to several auto-reversing migrations. The second one tried to
        /// reverse the first one's <c>DROP TABLE</c>, which can't be reversed.
        /// </summary>
        [Test]
        public void DownOfTwoMigrationsInTheSameContextReversesEachOne()
        {
            _context.Object.Expressions = new Collection<IMigrationExpression>();

            new TestInsertDataAutoReversingMigration().GetDownExpressions(_context.Object);
            var first = _context.Object.Expressions.ToList();
            new TestAutoReversingMigration().GetDownExpressions(_context.Object);
            var all = _context.Object.Expressions.ToList();

            all.Take(first.Count).ShouldBe(first);
            all.Skip(first.Count).Select(e => e.GetType()).ShouldBe(
                new[] { typeof(RenameTableExpression), typeof(DeleteTableExpression) });
        }

        /// <summary>
        /// Reversing an expression that was already in the context would silently turn an insert into a delete.
        /// </summary>
        [Test]
        public void DownKeepsTheExpressionsThatWereAlreadyInTheContext()
        {
            var insert = new InsertDataExpression { TableName = "Settings" };
            _context.Object.Expressions = new Collection<IMigrationExpression> { insert };

            new TestAutoReversingMigration().GetDownExpressions(_context.Object);

            var all = _context.Object.Expressions.ToList();
            all[0].ShouldBeSameAs(insert);
            all.Skip(1).Select(e => e.GetType()).ShouldBe(
                new[] { typeof(RenameTableExpression), typeof(DeleteTableExpression) });
        }

        /// <summary>
        /// A caller that catches the failure must not lose what it collected before, or be left with this migration's
        /// up expressions.
        /// </summary>
        [TestCase(typeof(TestAlterTableDescriptionAutoReversingMigration), typeof(NotSupportedException))]
        [TestCase(typeof(TestFailingUpAutoReversingMigration), typeof(InvalidOperationException))]
        public void FailedDownLeavesTheContextAsItWas(Type migrationType, Type exceptionType)
        {
            var insert = new InsertDataExpression { TableName = "Settings" };
            _context.Object.Expressions = new Collection<IMigrationExpression> { insert };
            var migration = (AutoReversingMigration)Activator.CreateInstance(migrationType);

            Should.Throw(() => migration.GetDownExpressions(_context.Object), exceptionType);

            _context.Object.Expressions.ShouldHaveSingleItem().ShouldBeSameAs(insert);
        }

        [Test]
        public void DownMigrationsWithInsertDataGeneratesTheDeleteInInverseOrderOfUpMigrations()
        {
            var autoReversibleMigration = new TestInsertDataAutoReversingMigration();
            _context.Object.Expressions = new Collection<IMigrationExpression>();
            autoReversibleMigration.GetDownExpressions(_context.Object);

            Assert.That(_context.Object.Expressions.ToList()[0], Is.AssignableFrom(typeof(DeleteDataExpression)));

            var deleteExpression = (_context.Object.Expressions.ToList()[0] as DeleteDataExpression);

            deleteExpression.Rows.Count.ShouldBe(2);

            deleteExpression.Rows[0][0].Key.ShouldBe("Id");
            deleteExpression.Rows[0][0].Value.ShouldBe(2);

            deleteExpression.Rows[0][1].Key.ShouldBe("ParentId");
            deleteExpression.Rows[0][1].Value.ShouldBe(1);

            deleteExpression.Rows[1][0].Key.ShouldBe("Id");
            deleteExpression.Rows[1][0].Value.ShouldBe(1);
            deleteExpression.Rows[1].Count.ShouldBe(1, "Id 1 doesn't have a ParentId reference");
        }

        [Test]
        public void DownMigrationWithTableDescriptionCannotBeAutoReversed()
        {
            var autoReversibleMigration = new TestAlterTableDescriptionAutoReversingMigration();
            _context.Object.Expressions = new Collection<IMigrationExpression>();

            Should.Throw<System.NotSupportedException>(() => autoReversibleMigration.GetDownExpressions(_context.Object));
        }

        [Test]
        public void AlterTableAddColumnAutoReversingMigrationGivesDeleteColumnDown()
        {
            var autoReversibleMigration = new TestAlterTableAddColumnAutoReversingMigration();
            _context.Object.Expressions = new Collection<IMigrationExpression>();
            autoReversibleMigration.GetDownExpressions(_context.Object);

            var expressions = _context.Object.Expressions.ToList();

            var deleteColumnExpressions = expressions.OfType<DeleteColumnExpression>().ToList();
            deleteColumnExpressions.Count.ShouldBe(3);

            deleteColumnExpressions.ShouldContain(e => e.TableName == "Library" && e.ColumnNames.Contains("address_ar"));
            deleteColumnExpressions.ShouldContain(e => e.TableName == "Library" && e.ColumnNames.Contains("details_ar"));
            deleteColumnExpressions.ShouldContain(e => e.TableName == "Library" && e.ColumnNames.Contains("organization_details_ar"));
        }
    }

    internal class TestAutoReversingMigration : AutoReversingMigration
    {
        public override void Up()
        {
            Create.Table("Foo");
            Rename.Table("Foo").InSchema("FooSchema").To("Bar");
        }
    }

    internal class TestInsertDataAutoReversingMigration : AutoReversingMigration
    {
        public override void Up()
        {
            Create.Table("Foo")
                .WithColumn("Id").AsInt32().PrimaryKey()
                .WithColumn("ParentId").AsInt32().Nullable()
                    .ForeignKey("Foo", "Id");

            Insert.IntoTable("Foo")
                .Row(new { Id = 1 })
                .Row(new { Id = 2, ParentId = 1 });
        }
    }

    internal class TestAlterTableAddColumnAutoReversingMigration : AutoReversingMigration
    {
        public override void Up()
        {
            Alter.Table("Library")
                .AddColumn("organization_details_ar").AsString(2000).Nullable()
                .AddColumn("details_ar").AsString(2000).Nullable()
                .AddColumn("address_ar").AsString(250).Nullable();
        }
    }

    internal class TestFailingUpAutoReversingMigration : AutoReversingMigration
    {
        public override void Up()
        {
            Create.Table("Foo");
            throw new InvalidOperationException("Up failed");
        }
    }

    internal class TestAlterTableDescriptionAutoReversingMigration : AutoReversingMigration
    {
        public override void Up()
        {
            Alter.Table("Foo").WithDescription("Stores test data");
        }
    }
}
