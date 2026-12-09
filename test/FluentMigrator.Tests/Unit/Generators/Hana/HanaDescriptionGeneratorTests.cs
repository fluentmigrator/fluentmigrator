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

using System.Linq;

using FluentMigrator.Runner.Generators.Hana;

using NUnit.Framework;

using Shouldly;

namespace FluentMigrator.Tests.Unit.Generators.Hana
{
    [TestFixture]
    public class HanaDescriptionGeneratorTests : BaseDescriptionGeneratorTests
    {
        [SetUp]
        public void Setup()
        {
            DescriptionGenerator = new HanaDescriptionGenerator(new HanaQuoter());
        }

        [Test]
        public override void GenerateDescriptionStatementsForCreateTableReturnTableDescriptionStatement()
        {
            var createTableExpression = GeneratorTestHelper.GetCreateTableWithTableDescription();
            var statements = DescriptionGenerator.GenerateDescriptionStatements(createTableExpression);

            var result = statements.First();
            result.ShouldBe("COMMENT ON TABLE \"TestTable1\" IS 'TestDescription';");
        }

        [Test]
        public override void GenerateDescriptionStatementsForCreateTableReturnTableDescriptionAndColumnDescriptionsStatements()
        {
            var createTableExpression = GeneratorTestHelper.GetCreateTableWithTableDescriptionAndColumnDescriptions();
            var statements = DescriptionGenerator.GenerateDescriptionStatements(createTableExpression).ToArray();

            var result = string.Join("", statements);
            result.ShouldBe(
                "COMMENT ON TABLE \"TestTable1\" IS 'TestDescription';" +
                "COMMENT ON COLUMN \"TestTable1\".\"TestColumn1\" IS 'TestColumn1Description';" +
                "COMMENT ON COLUMN \"TestTable1\".\"TestColumn2\" IS 'TestColumn2Description';");
        }

        [Test]
        public override void GenerateDescriptionStatementsForCreateTableReturnTableDescriptionAndColumnDescriptionsWithAdditionalDescriptionsStatements()
        {
            var createTableExpression = GeneratorTestHelper.GetCreateTableWithTableDescriptionAndColumnDescriptionsAndAdditionalDescriptions();
            var statements = DescriptionGenerator.GenerateDescriptionStatements(createTableExpression).ToArray();

            var result = string.Join("", statements);
            result.ShouldBe(
                "COMMENT ON TABLE \"TestTable1\" IS 'TestDescription';" +
                "COMMENT ON COLUMN \"TestTable1\".\"TestColumn1\" IS 'Description:TestColumn1Description\n" +
                "AdditionalColumnDescriptionKey1:AdditionalColumnDescriptionValue1';" +
                "COMMENT ON COLUMN \"TestTable1\".\"TestColumn2\" IS 'Description:TestColumn2Description\n" +
                "AdditionalColumnDescriptionKey2:AdditionalColumnDescriptionValue2';");
        }

        [Test]
        public override void GenerateDescriptionStatementForAlterTableReturnTableDescriptionStatement()
        {
            var alterTableExpression = GeneratorTestHelper.GetAlterTableWithDescriptionExpression();
            var statement = DescriptionGenerator.GenerateDescriptionStatement(alterTableExpression);

            statement.ShouldBe("COMMENT ON TABLE \"TestTable1\" IS 'TestDescription';");
        }

        [Test]
        public override void GenerateDescriptionStatementForCreateColumnReturnColumnDescriptionStatement()
        {
            var createColumnExpression = GeneratorTestHelper.GetCreateColumnExpressionWithDescription();
            var statement = DescriptionGenerator.GenerateDescriptionStatement(createColumnExpression);

            statement.ShouldBe("COMMENT ON COLUMN \"TestTable1\".\"TestColumn1\" IS 'TestColumn1Description';");
        }

        [Test]
        public override void GenerateDescriptionStatementForCreateColumnReturnColumnDescriptionStatementWithAdditionalDescriptions()
        {
            var createColumnExpression = GeneratorTestHelper.GetCreateColumnExpressionWithDescriptionWithAdditionalDescriptions();
            var statement = DescriptionGenerator.GenerateDescriptionStatement(createColumnExpression);

            statement.ShouldBe("COMMENT ON COLUMN \"TestTable1\".\"TestColumn1\" IS 'Description:TestColumn1Description\n" +
                "AdditionalColumnDescriptionKey1:AdditionalColumnDescriptionValue1';");
        }

        [Test]
        public override void GenerateDescriptionStatementForAlterColumnReturnColumnDescriptionStatement()
        {
            var alterColumnExpression = GeneratorTestHelper.GetAlterColumnExpressionWithDescription();
            var statement = DescriptionGenerator.GenerateDescriptionStatement(alterColumnExpression);

            statement.ShouldBe("COMMENT ON COLUMN \"TestTable1\".\"TestColumn1\" IS 'TestColumn1Description';");
        }

        [Test]
        public override void GenerateDescriptionStatementForAlterColumnReturnColumnDescriptionStatementWithAdditionalDescriptions()
        {
            var alterColumnExpression = GeneratorTestHelper.GetAlterColumnExpressionWithDescriptionWithAdditionalDescriptions();
            var statement = DescriptionGenerator.GenerateDescriptionStatement(alterColumnExpression);

            statement.ShouldBe("COMMENT ON COLUMN \"TestTable1\".\"TestColumn1\" IS 'Description:TestColumn1Description\n" +
                "AdditionalColumnDescriptionKey1:AdditionalColumnDescriptionValue1';");
        }

        [Test]
        public void GenerateDescriptionStatementsWithSchemaNameTheTableAsTheGeneratorDoes()
        {
            var createTableExpression = GeneratorTestHelper.GetCreateTableWithTableDescriptionAndColumnDescriptions();
            createTableExpression.SchemaName = "TestSchema";
            var statements = DescriptionGenerator.GenerateDescriptionStatements(createTableExpression).ToArray();

            // HanaQuoter leaves schema names out, as in the CREATE TABLE statement
            statements[0].ShouldBe("COMMENT ON TABLE \"TestTable1\" IS 'TestDescription';");
            statements[1].ShouldBe("COMMENT ON COLUMN \"TestTable1\".\"TestColumn1\" IS 'TestColumn1Description';");
        }

        [Test]
        public void GenerateDescriptionStatementsWithSingleQuoteEscapeTheQuote()
        {
            var createTableExpression = GeneratorTestHelper.GetCreateTableWithTableDescriptionAndColumnDescriptions();
            createTableExpression.TableDescription = "O'Brien's table";
            createTableExpression.Columns[0].ColumnDescription = "It's a column";
            var statements = DescriptionGenerator.GenerateDescriptionStatements(createTableExpression).ToArray();

            statements[0].ShouldBe("COMMENT ON TABLE \"TestTable1\" IS 'O''Brien''s table';");
            statements[1].ShouldBe("COMMENT ON COLUMN \"TestTable1\".\"TestColumn1\" IS 'It''s a column';");
        }
    }
}
