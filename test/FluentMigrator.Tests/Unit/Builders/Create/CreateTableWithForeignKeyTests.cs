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

using System.Collections.Generic;
using System.Data;
using System.Linq;

using FluentMigrator.Builders.Create.Table;
using FluentMigrator.Expressions;
using FluentMigrator.Infrastructure;
using FluentMigrator.Model;
using FluentMigrator.Runner;
using FluentMigrator.Tests.Helpers;

using Moq;

using NUnit.Framework;

using Shouldly;

namespace FluentMigrator.Tests.Unit.Builders.Create
{
    /// <summary>
    /// Table-level foreign keys of <c>Create.Table(...).WithForeignKey()</c> (#2090).
    /// </summary>
    [TestFixture]
    [Category("Builder")]
    [Category("CreateTable")]
    public class CreateTableWithForeignKeyTests
    {
        private List<IMigrationExpression> _contextExpressions;
        private IMigrationContext _context;

        [SetUp]
        public void SetUp()
        {
            _contextExpressions = new List<IMigrationExpression>();
            var contextMock = new Mock<IMigrationContext>();
            contextMock.SetupGet(x => x.Expressions).Returns(_contextExpressions);
            _context = contextMock.Object;
        }

        private CreateTableExpressionBuilder Builder(CreateTableExpression expression) =>
            new CreateTableExpressionBuilder(expression, _context);

        [Test]
        public void TheIssueExampleDeclaresACompositeForeignKeyOnTheTable()
        {
            var expression = new CreateTableExpression { TableName = "Area" };

            Builder(expression)
                .WithColumn("ArticleId").AsString().NotNullable().PrimaryKey()
                .WithColumn("AreaGroupIndex").AsInt32().NotNullable().PrimaryKey()
                .WithColumn("Index").AsInt32().NotNullable().PrimaryKey()
                .WithForeignKey()
                    .ForeignColumns("ArticleId", "AreaGroupIndex")
                    .ToTable("AreaGroup").PrimaryColumns("ArticleId", "Index")
                    .OnDelete(Rule.Cascade);

            expression.Columns.Select(c => c.Name).ShouldBe(["ArticleId", "AreaGroupIndex", "Index"]);
            expression.Columns.ShouldAllBe(c => !c.IsForeignKey && c.ForeignKey == null);

            var foreignKey = expression.ForeignKeys.ShouldHaveSingleItem();
            foreignKey.Name.ShouldBeNull();
            foreignKey.ForeignTable.ShouldBe("Area");
            foreignKey.ForeignTableSchema.ShouldBeNull();
            foreignKey.ForeignColumns.ShouldBe(["ArticleId", "AreaGroupIndex"]);
            foreignKey.PrimaryTable.ShouldBe("AreaGroup");
            foreignKey.PrimaryTableSchema.ShouldBeNull();
            foreignKey.PrimaryColumns.ShouldBe(["ArticleId", "Index"]);
            foreignKey.OnDelete.ShouldBe(Rule.Cascade);
            foreignKey.OnUpdate.ShouldBe(Rule.None);

            // Part of the CREATE TABLE, not a separate expression of the migration.
            _contextExpressions.ShouldBeEmpty();
        }

        [Test]
        public void ColumnsAndForeignKeysCanBeInterleaved()
        {
            var expression = new CreateTableExpression { TableName = "Child" };

            Builder(expression)
                .WithForeignKey("FK_Child_Parent").ForeignColumn("ParentId").ToTable("Parent").PrimaryColumn("Id")
                .WithColumn("ParentId").AsInt32()
                .WithForeignKey().ForeignColumns("A", "B").ToTable("Other").InSchema("other").PrimaryColumns("X", "Y")
                    .OnUpdate(Rule.SetNull).OnDelete(Rule.SetDefault)
                .WithColumn("A").AsInt32()
                .WithColumn("B").AsInt32()
                .WithForeignKey().ForeignColumn("SelfId").ToTable("Child").PrimaryColumn("Id").OnDeleteOrUpdate(Rule.Cascade)
                .WithColumn("SelfId").AsInt32().Nullable()
                .WithColumn("Id").AsInt32().PrimaryKey();

            expression.Columns.Select(c => c.Name).ShouldBe(["ParentId", "A", "B", "SelfId", "Id"]);
            expression.ForeignKeys.Count.ShouldBe(3);

            expression.ForeignKeys[0].Name.ShouldBe("FK_Child_Parent");
            expression.ForeignKeys[0].ForeignColumns.ShouldBe(["ParentId"]);

            expression.ForeignKeys[1].PrimaryTable.ShouldBe("Other");
            expression.ForeignKeys[1].PrimaryTableSchema.ShouldBe("other");
            expression.ForeignKeys[1].OnUpdate.ShouldBe(Rule.SetNull);
            expression.ForeignKeys[1].OnDelete.ShouldBe(Rule.SetDefault);

            expression.ForeignKeys[2].PrimaryTable.ShouldBe("Child");
            expression.ForeignKeys[2].OnUpdate.ShouldBe(Rule.Cascade);
            expression.ForeignKeys[2].OnDelete.ShouldBe(Rule.Cascade);

            _contextExpressions.ShouldBeEmpty();
        }

        [Test]
        public void TheForeignKeyIsOnTheTableInItsSchema()
        {
            var expression = new CreateTableExpression { TableName = "Area" };

            Builder(expression).InSchema("app")
                .WithForeignKey().ForeignColumn("GroupId").ToTable("AreaGroup").PrimaryColumn("Id");

            var foreignKey = expression.ForeignKeys.ShouldHaveSingleItem();
            foreignKey.ForeignTable.ShouldBe("Area");
            foreignKey.ForeignTableSchema.ShouldBe("app");
            foreignKey.PrimaryTableSchema.ShouldBeNull();
        }

        [Test]
        public void WithIfNotExistsTheForeignKeyIsStillPartOfTheCreateTable()
        {
            var expression = new CreateTableExpression { TableName = "Area" };

            Builder(expression).IfNotExists()
                .WithColumn("GroupId").AsInt32()
                .WithForeignKey().ForeignColumn("GroupId").ToTable("AreaGroup").PrimaryColumn("Id");

            expression.ForeignKeys.ShouldHaveSingleItem();
            expression.ExpressionsForNewTable.ShouldBeEmpty();
            _contextExpressions.ShouldBeEmpty();
        }

        [Test]
        public void AColumnLevelForeignKeyIsStillASeparateExpression()
        {
            var expression = new CreateTableExpression { TableName = "Area" };

            Builder(expression)
                .WithColumn("GroupId").AsInt32().ForeignKey("AreaGroup", "Id")
                .WithForeignKey().ForeignColumn("GroupId").ToTable("AreaGroup").PrimaryColumn("Id");

            expression.ForeignKeys.ShouldHaveSingleItem();
            _contextExpressions.ShouldHaveSingleItem().ShouldBeOfType<CreateForeignKeyExpression>();
            expression.Columns.ShouldHaveSingleItem().IsForeignKey.ShouldBeTrue();
        }

        [Test]
        public void ConventionsNameTheForeignKeyAsTheyNameASeparateOne()
        {
            var expression = new CreateTableExpression { TableName = "Area" };
            Builder(expression)
                .WithForeignKey().ForeignColumns("ArticleId", "AreaGroupIndex").ToTable("AreaGroup").PrimaryColumns("ArticleId", "Index")
                .WithForeignKey("FK_Named").ForeignColumn("ArticleId").ToTable("Article").PrimaryColumn("Id");

            var separate = new CreateForeignKeyExpression { ForeignKey = (ForeignKeyDefinition)expression.ForeignKeys[0].Clone() }
                .Apply(ConventionSets.NoSchemaName);

            expression.Apply(ConventionSets.NoSchemaName);

            expression.ForeignKeys[0].Name.ShouldBe("FK_Area_ArticleId_AreaGroupIndex_AreaGroup_ArticleId_Index");
            expression.ForeignKeys[0].Name.ShouldBe(separate.ForeignKey.Name);
            expression.ForeignKeys[1].Name.ShouldBe("FK_Named");
        }

        [Test]
        public void ConventionsGiveTheForeignKeyTheDefaultSchema()
        {
            var expression = new CreateTableExpression { TableName = "Area" };
            Builder(expression)
                .WithForeignKey().ForeignColumn("GroupId").ToTable("AreaGroup").PrimaryColumn("Id")
                .WithForeignKey().ForeignColumn("OtherId").ToTable("Other").InSchema("other").PrimaryColumn("Id");

            expression.Apply(ConventionSets.WithSchemaName);

            expression.SchemaName.ShouldBe("testdefault");
            expression.ForeignKeys[0].ForeignTableSchema.ShouldBe("testdefault");
            expression.ForeignKeys[0].PrimaryTableSchema.ShouldBe("testdefault");
            expression.ForeignKeys[1].PrimaryTableSchema.ShouldBe("other");
        }

        [Test]
        public void AValidForeignKeyHasNoErrors()
        {
            var expression = new CreateTableExpression { TableName = "Area" };
            Builder(expression)
                .WithColumn("ArticleId").AsString()
                .WithColumn("AreaGroupIndex").AsInt32()
                .WithForeignKey("FK_Area_AreaGroup").ForeignColumns("ArticleId", "AreaGroupIndex").ToTable("AreaGroup").PrimaryColumns("ArticleId", "Index");

            ValidationHelper.CollectErrors(expression).ShouldBeEmpty();
        }

        [Test]
        public void ErrorIsReturnedWhenTheColumnCountsDiffer()
        {
            var expression = new CreateTableExpression { TableName = "Area" };
            Builder(expression)
                .WithColumn("ArticleId").AsString()
                .WithForeignKey("FK_Area_AreaGroup").ForeignColumns("ArticleId", "AreaGroupIndex").ToTable("AreaGroup").PrimaryColumn("ArticleId");

            ValidationHelper.CollectErrors(expression).ShouldContain(ErrorMessages.ForeignKeyColumnsCountMustMatchPrimaryKeyColumnsCount);
        }

        [Test]
        public void ErrorIsReturnedWhenTheReferencedTableIsMissing()
        {
            var expression = new CreateTableExpression { TableName = "Area" };
            Builder(expression)
                .WithColumn("ArticleId").AsString()
                .WithForeignKey("FK_Area_AreaGroup").ForeignColumn("ArticleId").ToTable(null).PrimaryColumn("ArticleId");

            ValidationHelper.CollectErrors(expression).ShouldContain(ErrorMessages.PrimaryTableNameCannotBeNullOrEmpty);
        }

        [Test]
        public void ErrorIsReturnedWhenTheColumnsAreMissing()
        {
            var expression = new CreateTableExpression { TableName = "Area" };
            Builder(expression)
                .WithColumn("ArticleId").AsString()
                .WithForeignKey("FK_Area_AreaGroup").ForeignColumns().ToTable("AreaGroup").PrimaryColumns();

            var errors = ValidationHelper.CollectErrors(expression);
            errors.ShouldContain(ErrorMessages.ForeignKeyMustHaveOneOrMoreForeignColumns);
            errors.ShouldContain(ErrorMessages.ForeignKeyMustHaveOneOrMorePrimaryColumns);
        }

        [Test]
        public void AnUnnamedForeignKeyWithoutConventionsIsAnError()
        {
            // The runner applies the conventions, which name it, before it validates.
            var expression = new CreateTableExpression { TableName = "Area" };
            Builder(expression)
                .WithColumn("GroupId").AsInt32()
                .WithForeignKey().ForeignColumn("GroupId").ToTable("AreaGroup").PrimaryColumn("Id");

            ValidationHelper.CollectErrors(expression).ShouldContain(ErrorMessages.ForeignKeyNameCannotBeNullOrEmpty);
        }
    }
}
