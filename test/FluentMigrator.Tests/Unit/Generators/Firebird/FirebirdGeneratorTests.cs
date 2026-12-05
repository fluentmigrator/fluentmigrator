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

using System.Data;

using NUnit.Framework;

using FluentMigrator.Runner.Processors.Firebird;
using FluentMigrator.Runner.Generators.Firebird;
using FluentMigrator.Expressions;
using FluentMigrator.Model;

using Shouldly;

namespace FluentMigrator.Tests.Unit.Generators.Firebird
{
    [TestFixture]
    [Category("Generator")]
    [Category("Firebird")]
    [Category("AlterSequence")]
    public class FirebirdGeneratorTests
    {
        protected FirebirdGenerator Generator { get; set; }

        [SetUp]
        public void Setup()
        {
            Generator = new FirebirdGenerator(FirebirdOptions.StandardBehaviour());
        }

        [Test]
        public void CanAlterSequence()
        {
            var expression = new CreateSequenceExpression
            {
                Sequence =
                {
                    Cache = 10,
                    Cycle = true,
                    Increment = 2,
                    MaxValue = 100,
                    MinValue = 0,
                    Name = "Sequence",
                    SchemaName = "Schema",
                    StartWith = 2
                }
            };

            var result = Generator.GenerateAlterSequence(expression.Sequence);
            result.ShouldBe("ALTER SEQUENCE \"Sequence\" RESTART WITH 2;");
        }

        [TestCase(true, "ALTER TABLE TestTable1 ALTER TestColumn1 DROP NOT NULL;")]
        [TestCase(null, "ALTER TABLE TestTable1 ALTER TestColumn1 DROP NOT NULL;")]
        [TestCase(false, "ALTER TABLE TestTable1 ALTER TestColumn1 SET NOT NULL;")]
        public void CanSetNullabilityOnFirebird3(bool? isNullable, string expected)
        {
            var column = new ColumnDefinition
            {
                Name = "TestColumn1",
                TableName = "TestTable1",
                IsNullable = isNullable,
                Type = DbType.String,
                Size = 100
            };

            var result = Generator.GenerateSetNull3("TestTable1", column);
            result.ShouldBe(expected);
        }
    }
}
