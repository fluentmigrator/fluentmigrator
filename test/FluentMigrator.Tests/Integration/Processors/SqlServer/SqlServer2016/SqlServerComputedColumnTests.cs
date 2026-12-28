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

using FluentMigrator.Expressions;
using FluentMigrator.Model;
using FluentMigrator.Tests.Helpers;

using NUnit.Framework;

using Shouldly;

namespace FluentMigrator.Tests.Integration.Processors.SqlServer.SqlServer2016
{
    [TestFixture]
    [Category("Integration")]
    [Category("SqlServer2016")]
    public class SqlServerComputedColumnTests : SqlServerIntegrationTests
    {
        [Test]
        public void CanCreateComputedColumnThatIsNotStored()
        {
            using (var table = new SqlServerTestTable(Processor, null, "Price int NOT NULL"))
            {
                Processor.Process(new CreateColumnExpression { TableName = table.Name, Column = Computed("Price * 2") });
                Processor.Execute($"INSERT INTO {table.Name} (Price) VALUES (5)");

                Total(table).ShouldBe(10);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void CanAlterComputedColumn(bool stored)
        {
            using (var table = new SqlServerTestTable(Processor, null, "Price int NOT NULL", "Total AS (Price * 2)"))
            {
                Processor.Execute($"INSERT INTO {table.Name} (Price) VALUES (5)");

                Processor.Process(new AlterColumnExpression { TableName = table.Name, Column = Computed("Price * 3", stored) });

                Total(table).ShouldBe(15);
            }
        }

        [Test]
        public void AlteringAnOrdinaryColumnToAComputedOneFailsAndKeepsItsValues()
        {
            using (var table = new SqlServerTestTable(Processor, null, "Price int NOT NULL", "Total int NOT NULL"))
            {
                Processor.Execute($"INSERT INTO {table.Name} (Price, Total) VALUES (5, 7)");

                var exception = Assert.Catch(() => Processor.Process(
                    new AlterColumnExpression { TableName = table.Name, Column = Computed("Price * 3") }));

                exception.Message.ShouldContain("[Total] is not a computed column of [dbo].[TestTable]");
                Total(table).ShouldBe(7);
            }
        }

        private int Total(SqlServerTestTable table)
        {
            return Convert.ToInt32(Processor.ReadTableData(null, table.Name).Tables[0].Rows[0]["Total"]);
        }

        private static ColumnDefinition Computed(string expression, bool stored = false)
        {
            return new ColumnDefinition { Name = "Total", Expression = expression, ExpressionStored = stored };
        }
    }
}
