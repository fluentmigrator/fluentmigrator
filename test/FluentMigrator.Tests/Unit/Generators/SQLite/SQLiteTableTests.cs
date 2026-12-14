using System;
using System.Collections.Generic;
using System.Data;

using FluentMigrator.Builders.Create.Table;
using FluentMigrator.Exceptions;
using FluentMigrator.Expressions;
using FluentMigrator.Infrastructure;
using FluentMigrator.Model;
using FluentMigrator.Runner;
using FluentMigrator.Runner.Generators.SQLite;
using FluentMigrator.SQLite;

using Microsoft.Extensions.DependencyInjection;

using Moq;

using NUnit.Framework;

using Shouldly;

namespace FluentMigrator.Tests.Unit.Generators.SQLite
{
    [TestFixture]
    // ReSharper disable once InconsistentNaming
    public class SQLiteTableTests : BaseTableTests
    {
        protected SQLiteGenerator Generator;

        [SetUp]
        public void Setup()
        {
            Generator = new SQLiteGenerator();
        }

        [Test]
        public override void CanCreateTableWithCustomColumnTypeWithCustomSchema()
        {
            var expression = GeneratorTestHelper.GetCreateTableExpression();
            expression.Columns[0].IsPrimaryKey = true;
            expression.Columns[1].Type = null;
            expression.Columns[1].CustomType = "timestamp";
            expression.SchemaName = "TestSchema";

            var result = Generator.Generate(expression);
            result.ShouldBe("CREATE TABLE \"TestSchema\".\"TestTable1\" (\"TestColumn1\" TEXT NOT NULL, \"TestColumn2\" timestamp NOT NULL, PRIMARY KEY (\"TestColumn1\"));");
        }

        [Test]
        public override void CanCreateTableWithCustomColumnTypeWithDefaultSchema()
        {
            var expression = GeneratorTestHelper.GetCreateTableExpression();
            expression.Columns[0].IsPrimaryKey = true;
            expression.Columns[1].Type = null;
            expression.Columns[1].CustomType = "timestamp";

            var result = Generator.Generate(expression);
            result.ShouldBe("CREATE TABLE \"TestTable1\" (\"TestColumn1\" TEXT NOT NULL, \"TestColumn2\" timestamp NOT NULL, PRIMARY KEY (\"TestColumn1\"));");
        }

        [Test]
        public override void CanCreateTableWithCustomSchema()
        {
            var expression = GeneratorTestHelper.GetCreateTableExpression();
            expression.SchemaName = "TestSchema";

            var result = Generator.Generate(expression);
            result.ShouldBe("CREATE TABLE \"TestSchema\".\"TestTable1\" (\"TestColumn1\" TEXT NOT NULL, \"TestColumn2\" INTEGER NOT NULL);");
        }

        [Test]
        public override void CanCreateTableWithDefaultSchema()
        {
            var expression = GeneratorTestHelper.GetCreateTableExpression();

            var result = Generator.Generate(expression);
            result.ShouldBe("CREATE TABLE \"TestTable1\" (\"TestColumn1\" TEXT NOT NULL, \"TestColumn2\" INTEGER NOT NULL);");
        }

        [Test]
        public void CanCreateTableIfNotExistsWithIndexAndForeignKey()
        {
            var expression = GeneratorTestHelper.GetCreateTableIfNotExistsWithIndexAndForeignKey();

            var result = Generator.Generate(expression);

            // The foreign key is in the CREATE TABLE; SQLite has no block, so the index is IF NOT EXISTS.
            result.ShouldBe(
                "CREATE TABLE IF NOT EXISTS \"TestTable1\" (\"TestColumn1\" TEXT NOT NULL, \"TestColumn2\" INTEGER NOT NULL, CONSTRAINT \"FK_TestTable1_TestTable2\" FOREIGN KEY (\"TestColumn2\") REFERENCES \"TestTable2\" (\"TestColumn2\"));" + Environment.NewLine +
                "CREATE UNIQUE INDEX IF NOT EXISTS \"UX_TestTable1_TestColumn1\" ON \"TestTable1\" (\"TestColumn1\" ASC);");
        }

        [Test]
        public void CanCreateTableIfNotExistsWithDefaultSchema()
        {
            var expression = GeneratorTestHelper.GetCreateTableExpression();
            expression.IfNotExists = true;

            var result = Generator.Generate(expression);
            result.ShouldBe("CREATE TABLE IF NOT EXISTS \"TestTable1\" (\"TestColumn1\" TEXT NOT NULL, \"TestColumn2\" INTEGER NOT NULL);");
        }

        [Test]
        public override void CanCreateTableWithDefaultValueExplicitlySetToNullWithCustomSchema()
        {
            var expression = GeneratorTestHelper.GetCreateTableWithDefaultValue();
            expression.Columns[0].DefaultValue = null;
            expression.Columns[0].TableName = expression.TableName;
            expression.SchemaName = "TestSchema";

            var result = Generator.Generate(expression);
            result.ShouldBe("CREATE TABLE \"TestSchema\".\"TestTable1\" (\"TestColumn1\" TEXT NOT NULL DEFAULT NULL, \"TestColumn2\" INTEGER NOT NULL DEFAULT 0);");
        }

        [Test]
        public override void CanCreateTableWithDefaultValueExplicitlySetToNullWithDefaultSchema()
        {
            var expression = GeneratorTestHelper.GetCreateTableWithDefaultValue();
            expression.Columns[0].DefaultValue = null;
            expression.Columns[0].TableName = expression.TableName;

            var result = Generator.Generate(expression);
            result.ShouldBe("CREATE TABLE \"TestTable1\" (\"TestColumn1\" TEXT NOT NULL DEFAULT NULL, \"TestColumn2\" INTEGER NOT NULL DEFAULT 0);");
        }

        [Test]
        public override void CanCreateTableWithDefaultValueWithCustomSchema()
        {
            var expression = GeneratorTestHelper.GetCreateTableWithDefaultValue();
            expression.SchemaName = "TestSchema";

            var result = Generator.Generate(expression);
            result.ShouldBe("CREATE TABLE \"TestSchema\".\"TestTable1\" (\"TestColumn1\" TEXT NOT NULL DEFAULT 'Default', \"TestColumn2\" INTEGER NOT NULL DEFAULT 0);");
        }

        [Test]
        public override void CanCreateTableWithDefaultValueWithDefaultSchema()
        {
            var expression = GeneratorTestHelper.GetCreateTableWithDefaultValue();

            var result = Generator.Generate(expression);
            result.ShouldBe("CREATE TABLE \"TestTable1\" (\"TestColumn1\" TEXT NOT NULL DEFAULT 'Default', \"TestColumn2\" INTEGER NOT NULL DEFAULT 0);");
        }

        [Test]
        public override void CanCreateTableWithIdentityWithCustomSchema()
        {
            var expression = GeneratorTestHelper.GetCreateTableWithAutoIncrementExpression();
            //Have to force it to primary key for SQLite
            expression.Columns[0].IsPrimaryKey = true;
            expression.SchemaName = "TestSchema";

            var result = Generator.Generate(expression);
            result.ShouldBe("CREATE TABLE \"TestSchema\".\"TestTable1\" (\"TestColumn1\" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, \"TestColumn2\" INTEGER NOT NULL);");
        }

        [Test]
        public override void CanCreateTableWithIdentityWithDefaultSchema()
        {
            var expression = GeneratorTestHelper.GetCreateTableWithAutoIncrementExpression();
            //Have to force it to primary key for SQLite
            expression.Columns[0].IsPrimaryKey = true;

            var result = Generator.Generate(expression);
            result.ShouldBe("CREATE TABLE \"TestTable1\" (\"TestColumn1\" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, \"TestColumn2\" INTEGER NOT NULL);");
        }

        [Test]
        public override void CanCreateTableWithMultiColumnPrimaryKeyWithCustomSchema()
        {
            var expression = GeneratorTestHelper.GetCreateTableWithMultiColumnPrimaryKeyExpression();
            expression.SchemaName = "TestSchema";

            var result = Generator.Generate(expression);
            result.ShouldBe("CREATE TABLE \"TestSchema\".\"TestTable1\" (\"TestColumn1\" TEXT NOT NULL, \"TestColumn2\" INTEGER NOT NULL, PRIMARY KEY (\"TestColumn1\", \"TestColumn2\"));");
        }

        [Test]
        public override void CanCreateTableWithMultiColumnPrimaryKeyWithDefaultSchema([Values] CompatibilityMode compatibilityMode)
        {
            var expression = GeneratorTestHelper.GetCreateTableWithMultiColumnPrimaryKeyExpression();

            Generator.CompatibilityMode = compatibilityMode;
            var result = Generator.Generate(expression);
            result.ShouldBe("CREATE TABLE \"TestTable1\" (\"TestColumn1\" TEXT NOT NULL, \"TestColumn2\" INTEGER NOT NULL, PRIMARY KEY (\"TestColumn1\", \"TestColumn2\"));");
        }

        [Test]
        public override void CanCreateTableWithNamedMultiColumnPrimaryKeyWithCustomSchema()
        {
            var expression = GeneratorTestHelper.GetCreateTableWithNamedMultiColumnPrimaryKeyExpression();
            expression.SchemaName = "TestSchema";

            var result = Generator.Generate(expression);
            result.ShouldBe("CREATE TABLE \"TestSchema\".\"TestTable1\" (\"TestColumn1\" TEXT NOT NULL, \"TestColumn2\" INTEGER NOT NULL, CONSTRAINT \"TestKey\" PRIMARY KEY (\"TestColumn1\", \"TestColumn2\"));");
        }

        [Test]
        public override void CanCreateTableWithNamedMultiColumnPrimaryKeyWithDefaultSchema()
        {
            var expression = GeneratorTestHelper.GetCreateTableWithNamedMultiColumnPrimaryKeyExpression();

            var result = Generator.Generate(expression);
            result.ShouldBe("CREATE TABLE \"TestTable1\" (\"TestColumn1\" TEXT NOT NULL, \"TestColumn2\" INTEGER NOT NULL, CONSTRAINT \"TestKey\" PRIMARY KEY (\"TestColumn1\", \"TestColumn2\"));");
        }

        [Test]
        public override void CanCreateTableWithNamedPrimaryKeyWithCustomSchema()
        {
            var expression = GeneratorTestHelper.GetCreateTableWithNamedPrimaryKeyExpression();
            expression.SchemaName = "TestSchema";

            var result = Generator.Generate(expression);
            result.ShouldBe("CREATE TABLE \"TestSchema\".\"TestTable1\" (\"TestColumn1\" TEXT NOT NULL, \"TestColumn2\" INTEGER NOT NULL, CONSTRAINT \"TestKey\" PRIMARY KEY (\"TestColumn1\"));");
        }

        [Test]
        public override void CanCreateTableWithNamedPrimaryKeyWithDefaultSchema()
        {
            var expression = GeneratorTestHelper.GetCreateTableWithNamedPrimaryKeyExpression();

            var result = Generator.Generate(expression);
            result.ShouldBe("CREATE TABLE \"TestTable1\" (\"TestColumn1\" TEXT NOT NULL, \"TestColumn2\" INTEGER NOT NULL, CONSTRAINT \"TestKey\" PRIMARY KEY (\"TestColumn1\"));");
        }

        [Test]
        public override void CanCreateTableWithNullableFieldWithCustomSchema()
        {
            var expression = GeneratorTestHelper.GetCreateTableWithNullableColumn();
            expression.SchemaName = "TestSchema";

            var result = Generator.Generate(expression);
            result.ShouldBe("CREATE TABLE \"TestSchema\".\"TestTable1\" (\"TestColumn1\" TEXT, \"TestColumn2\" INTEGER NOT NULL);");
        }

        [Test]
        public override void CanCreateTableWithNullableFieldWithDefaultSchema()
        {
            var expression = GeneratorTestHelper.GetCreateTableWithNullableColumn();

            var result = Generator.Generate(expression);
            result.ShouldBe("CREATE TABLE \"TestTable1\" (\"TestColumn1\" TEXT, \"TestColumn2\" INTEGER NOT NULL);");
        }

        [Test]
        public override void CanCreateTableWithPrimaryKeyWithCustomSchema()
        {
            var expression = GeneratorTestHelper.GetCreateTableWithPrimaryKeyExpression();
            expression.SchemaName = "TestSchema";

            var result = Generator.Generate(expression);
            result.ShouldBe("CREATE TABLE \"TestSchema\".\"TestTable1\" (\"TestColumn1\" TEXT NOT NULL, \"TestColumn2\" INTEGER NOT NULL, PRIMARY KEY (\"TestColumn1\"));");
        }

        [Test]
        public override void CanCreateTableWithPrimaryKeyWithDefaultSchema()
        {
            var expression = GeneratorTestHelper.GetCreateTableWithPrimaryKeyExpression();

            var result = Generator.Generate(expression);
            result.ShouldBe("CREATE TABLE \"TestTable1\" (\"TestColumn1\" TEXT NOT NULL, \"TestColumn2\" INTEGER NOT NULL, PRIMARY KEY (\"TestColumn1\"));");
        }

        [Test]
        public void CanCreateTableWithForeignKey()
        {
            var expression = GeneratorTestHelper.GetCreateTableWithForeignKey();

            var result = Generator.Generate(expression);
            result.ShouldBe("CREATE TABLE \"TestTable1\" (\"TestColumn1\" TEXT NOT NULL, \"TestColumn2\" INTEGER NOT NULL, CONSTRAINT \"FK_TestT_TestT\" FOREIGN KEY (\"TestColumn1\") REFERENCES \"TestTable2\" (\"TestColumn2\"));");
        }

        [Test]
        public void CanCreateTableWithMultiColumnForeignKey()
        {
            var expression = GeneratorTestHelper.GetCreateTableWithMultiColumnForeignKey();

            var result = Generator.Generate(expression);
            result.ShouldBe("CREATE TABLE \"TestTable1\" (\"TestColumn1\" TEXT NOT NULL, \"TestColumn2\" INTEGER NOT NULL, CONSTRAINT \"FK_TestT_TestT\" FOREIGN KEY (\"TestColumn1\", \"TestColumn3\") REFERENCES \"TestTable2\" (\"TestColumn2\", \"TestColumn4\"));");
        }

        [Test]
        public void CanCreateTableWithNameForeignKey()
        {
            var expression = GeneratorTestHelper.GetCreateTableWithNameForeignKey();

            var result = Generator.Generate(expression);
            result.ShouldBe("CREATE TABLE \"TestTable1\" (\"TestColumn1\" TEXT NOT NULL, \"TestColumn2\" INTEGER NOT NULL, CONSTRAINT \"FK_Test\" FOREIGN KEY (\"TestColumn1\") REFERENCES \"TestTable2\" (\"TestColumn2\"));");
        }

        [Test]
        public void CanCreateTableWithNameMultiColumnForeignKey()
        {
            var expression = GeneratorTestHelper.GetCreateTableWithNameMultiColumnForeignKey();

            var result = Generator.Generate(expression);
            result.ShouldBe("CREATE TABLE \"TestTable1\" (\"TestColumn1\" TEXT NOT NULL, \"TestColumn2\" INTEGER NOT NULL, CONSTRAINT \"FK_Test\" FOREIGN KEY (\"TestColumn1\", \"TestColumn3\") REFERENCES \"TestTable2\" (\"TestColumn2\", \"TestColumn4\"));");
        }

        [Test]
        public void CanCreateTableWithColumnLevelAndTableLevelForeignKeys()
        {
            // The column-level key is written as it was before table-level keys existed, and its separate
            // CREATE FOREIGN KEY is still skipped; the table-level key follows it.
            var expression = GeneratorTestHelper.GetCreateTableWithNameForeignKey();
            var columnLevelForeignKey = expression.Columns[1].ForeignKey;
            expression.ForeignKeys.Add(new ForeignKeyDefinition
            {
                ForeignTable = "TestTable1",
                PrimaryTable = "TestTable3",
                ForeignColumns = new List<string> { "TestColumn1", "TestColumn2" },
                PrimaryColumns = new List<string> { "Id1", "Id2" },
                OnDelete = Rule.Cascade,
            });

            var result = Generator.Generate(expression);
            result.ShouldBe("CREATE TABLE \"TestTable1\" (\"TestColumn1\" TEXT NOT NULL, \"TestColumn2\" INTEGER NOT NULL, CONSTRAINT \"FK_Test\" FOREIGN KEY (\"TestColumn1\") REFERENCES \"TestTable2\" (\"TestColumn2\"), FOREIGN KEY (\"TestColumn1\", \"TestColumn2\") REFERENCES \"TestTable3\" (\"Id1\", \"Id2\") ON DELETE CASCADE);");
            columnLevelForeignKey.Name.ShouldBe("$$IGNORE$$_FK_Test");
            expression.ForeignKeys[0].Name.ShouldBeNull();
        }

        [Test]
        public void CanCreateTableWithoutRowId()
        {
            var serviceProvider = new ServiceCollection().BuildServiceProvider();
            var querySchema = new Mock<IQuerySchema>();
            var context = new MigrationContext(querySchema.Object, serviceProvider, null);

            var expression = new CreateTableExpression { TableName = "TestTable1" };
            var builder = new CreateTableExpressionBuilder(expression, context);
            builder
                .WithColumn("word").AsString().NotNullable().PrimaryKey()
                .WithColumn("idx").AsInt64().NotNullable().PrimaryKey()
                .WithoutRowId();

            var result = Generator.Generate(expression);
            result.ShouldBe("CREATE TABLE \"TestTable1\" (\"word\" TEXT NOT NULL, \"idx\" INTEGER NOT NULL, PRIMARY KEY (\"word\", \"idx\")) WITHOUT ROWID;");
        }

        [Test]
        public void CanCreateTableWithoutRowIdWithCustomSchema()
        {
            var serviceProvider = new ServiceCollection().BuildServiceProvider();
            var querySchema = new Mock<IQuerySchema>();
            var context = new MigrationContext(querySchema.Object, serviceProvider, null);

            var expression = new CreateTableExpression { TableName = "TestTable1", SchemaName = "TestSchema" };
            var builder = new CreateTableExpressionBuilder(expression, context);
            builder
                .WithColumn("word").AsString().NotNullable().PrimaryKey()
                .WithColumn("idx").AsInt64().NotNullable().PrimaryKey()
                .WithoutRowId();

            var result = Generator.Generate(expression);
            result.ShouldBe("CREATE TABLE \"TestSchema\".\"TestTable1\" (\"word\" TEXT NOT NULL, \"idx\" INTEGER NOT NULL, PRIMARY KEY (\"word\", \"idx\")) WITHOUT ROWID;");
        }

        [Test]
        public void CanCreateTableWithoutRowIdBeforeColumns()
        {
            var serviceProvider = new ServiceCollection().BuildServiceProvider();
            var querySchema = new Mock<IQuerySchema>();
            var context = new MigrationContext(querySchema.Object, serviceProvider, null);

            var expression = new CreateTableExpression { TableName = "TestTable1" };
            var builder = new CreateTableExpressionBuilder(expression, context);
            ((ICreateTableWithColumnOrSchemaOrDescriptionSyntax)builder)
                .WithoutRowId()
                .WithColumn("word").AsString().NotNullable().PrimaryKey()
                .WithColumn("idx").AsInt64().NotNullable().PrimaryKey();

            var result = Generator.Generate(expression);
            result.ShouldBe("CREATE TABLE \"TestTable1\" (\"word\" TEXT NOT NULL, \"idx\" INTEGER NOT NULL, PRIMARY KEY (\"word\", \"idx\")) WITHOUT ROWID;");
        }

        [Test]
        public void CreateTableWithoutRowIdAndNoPrimaryKeyThrowsInStrictMode()
        {
            var serviceProvider = new ServiceCollection().BuildServiceProvider();
            var querySchema = new Mock<IQuerySchema>();
            var context = new MigrationContext(querySchema.Object, serviceProvider, null);

            var expression = new CreateTableExpression { TableName = "TestTable1" };
            var builder = new CreateTableExpressionBuilder(expression, context);
            builder
                .WithColumn("word").AsString().NotNullable()
                .WithoutRowId();

            Should.Throw<DatabaseOperationNotSupportedException>(() => Generator.Generate(expression));
        }

        [Test]
        public void CreateTableWithoutRowIdAndIdentityColumnThrowsInStrictMode()
        {
            var serviceProvider = new ServiceCollection().BuildServiceProvider();
            var querySchema = new Mock<IQuerySchema>();
            var context = new MigrationContext(querySchema.Object, serviceProvider, null);

            var expression = new CreateTableExpression { TableName = "TestTable1" };
            var builder = new CreateTableExpressionBuilder(expression, context);
            builder
                .WithColumn("Id").AsInt32().NotNullable().PrimaryKey().Identity()
                .WithoutRowId();

            Should.Throw<DatabaseOperationNotSupportedException>(() => Generator.Generate(expression));
        }

        [Test]
        public override void CanDropTableWithCustomSchema()
        {
            var expression = GeneratorTestHelper.GetDeleteTableExpression();
            expression.SchemaName = "TestSchema";

            var result = Generator.Generate(expression);
            result.ShouldBe("DROP TABLE \"TestSchema\".\"TestTable1\";");
        }

        [Test]
        public override void CanDropTableWithDefaultSchema()
        {
            var expression = GeneratorTestHelper.GetDeleteTableExpression();

            var result = Generator.Generate(expression);
            result.ShouldBe("DROP TABLE \"TestTable1\";");
        }

        [Test]
        public override void CanDropTableIfExistsWithDefaultSchema()
        {
            var expression = GeneratorTestHelper.GetDeleteTableIfExistsExpression();

            var result = Generator.Generate(expression);
            result.ShouldBe("DROP TABLE IF EXISTS \"TestTable1\";");
        }

        [Test]
        public void CanDropTableIfExistsWithCustomSchema()
        {
            var expression = GeneratorTestHelper.GetDeleteTableIfExistsExpression();
            expression.SchemaName = "TestSchema";

            var result = Generator.Generate(expression);
            result.ShouldBe("DROP TABLE IF EXISTS \"TestSchema\".\"TestTable1\";");
        }

        [Test]
        public override void CanRenameTableWithCustomSchema()
        {
            var expression = GeneratorTestHelper.GetRenameTableExpression();
            expression.SchemaName = "TestSchema";

            var result = Generator.Generate(expression);
            result.ShouldBe("ALTER TABLE \"TestSchema\".\"TestTable1\" RENAME TO \"TestTable2\";");
        }

        [Test]
        public override void CanRenameTableWithDefaultSchema()
        {
            var expression = GeneratorTestHelper.GetRenameTableExpression();

            var result = Generator.Generate(expression);
            result.ShouldBe("ALTER TABLE \"TestTable1\" RENAME TO \"TestTable2\";");
        }

        [Test]
        public void Issue804()
        {
            var serviceProvider = new ServiceCollection().BuildServiceProvider();
            var querySchema = new Mock<IQuerySchema>();
            var context = new MigrationContext(querySchema.Object, serviceProvider, null);

            var expression = new CreateTableExpression()
            {
                TableName = "Contact",
            };

            var builder = new CreateTableExpressionBuilder(expression, context);
            builder
                .WithColumn("Id").AsInt32().NotNullable().PrimaryKey().Identity()
                .WithColumn("FirstName").AsString(30).Nullable()
                .WithColumn("FamilyName").AsString(50).NotNullable()
                .WithColumn("Whatever1").AsString()
                .WithColumn("Whatever2").AsString(50).Nullable()
                .WithColumn("Whatever3").AsString();

            var result = Generator.Generate(expression);
            result.ShouldBe("CREATE TABLE \"Contact\" (\"Id\" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, \"FirstName\" TEXT, \"FamilyName\" TEXT NOT NULL, \"Whatever1\" TEXT NOT NULL, \"Whatever2\" TEXT, \"Whatever3\" TEXT NOT NULL);");
        }

        [Test]
        public override void CanCreateTableWithTableLevelForeignKeyWithDefaultSchema()
        {
            var expression = GeneratorTestHelper.GetCreateTableWithTableLevelForeignKey();

            var result = Generator.Generate(expression);
            result.ShouldBe("CREATE TABLE \"Area\" (\"ArticleId\" TEXT NOT NULL, \"AreaGroupIndex\" INTEGER NOT NULL, \"Index\" INTEGER NOT NULL, PRIMARY KEY (\"ArticleId\", \"AreaGroupIndex\", \"Index\"), CONSTRAINT \"FK_Area_AreaGroup\" FOREIGN KEY (\"ArticleId\", \"AreaGroupIndex\") REFERENCES \"AreaGroup\" (\"ArticleId\", \"Index\") ON DELETE CASCADE);");
        }

        [Test]
        public override void CanCreateTableWithUnnamedTableLevelForeignKeyWithCustomSchema()
        {
            var expression = GeneratorTestHelper.GetCreateTableWithUnnamedTableLevelForeignKeyInSchema();

            var result = Generator.Generate(expression);
            result.ShouldBe("CREATE TABLE \"TestSchema\".\"Area\" (\"ArticleId\" TEXT NOT NULL, \"AreaGroupIndex\" INTEGER NOT NULL, \"Index\" INTEGER NOT NULL, PRIMARY KEY (\"ArticleId\", \"AreaGroupIndex\", \"Index\"), FOREIGN KEY (\"ArticleId\", \"AreaGroupIndex\") REFERENCES \"AreaGroup\" (\"ArticleId\", \"Index\") ON DELETE CASCADE ON UPDATE CASCADE);");
        }
    }
}
