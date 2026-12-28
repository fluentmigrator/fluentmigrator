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

using FluentMigrator.Exceptions;
using FluentMigrator.Expressions;
using FluentMigrator.Model;
using FluentMigrator.Runner;
using FluentMigrator.Runner.Generators.Postgres;
using FluentMigrator.Runner.Processors.Postgres;

using NUnit.Framework;

using Shouldly;

namespace FluentMigrator.Tests.Unit.Generators.Postgres18_0
{
    [TestFixture]
    public class Postgres18_0CheckConstraintTests
    {
        private const string AddCheck = "ALTER TABLE \"stock\".\"Items\" ADD CONSTRAINT \"ck qty\" CHECK (qty > 0)";

        private Postgres18_0Generator _generator;

        [SetUp]
        public void SetUp()
        {
            _generator = new Postgres18_0Generator(new PostgresQuoter(new PostgresOptions()));
        }

        [Test]
        public void CreatesDisabledCheckWithoutEnforcingIt([Values] CompatibilityMode mode)
        {
            var expression = CreateCheck();
            expression.Constraint.Enabled = false;
            _generator.CompatibilityMode = mode;

            _generator.Generate(expression).ShouldBe(AddCheck + " NOT ENFORCED;");
        }

        [TestCase(false, ";")]
        [TestCase(true, " NOT VALID;")]
        public void KeepsEnabledChecksEnforced(bool noCheck, string suffix)
        {
            var expression = CreateCheck();
            expression.Constraint.NoCheck = noCheck;

            _generator.Generate(expression).ShouldBe(AddCheck + suffix);
        }

        [Test]
        public void ReplacesTheConditionWithADisabledCheck()
        {
            var expression = new AlterCheckConstraintExpression
            {
                Constraint = Check("qty > 0"),
                Action = CheckConstraintAction.ChangeCondition,
            };
            expression.Constraint.Enabled = false;

            _generator.Generate(expression).ShouldBe(
                "ALTER TABLE \"stock\".\"Items\" DROP CONSTRAINT \"ck qty\";"
                + Environment.NewLine + AddCheck + " NOT ENFORCED;");
        }

        [Test]
        public void ValidatesAnEnforcedCheck()
        {
            var expression = new AlterCheckConstraintExpression
            {
                Constraint = Check(),
                Action = CheckConstraintAction.Enable,
            };

            _generator.Generate(expression).ShouldBe("ALTER TABLE \"stock\".\"Items\" VALIDATE CONSTRAINT \"ck qty\";");
        }

        [Test]
        public void CannotEnableWithoutValidationInPlace([Values] CompatibilityMode mode)
        {
            var expression = new AlterCheckConstraintExpression
            {
                Constraint = Check(),
                Action = CheckConstraintAction.Enable,
            };
            expression.Constraint.NoCheck = true;
            _generator.CompatibilityMode = mode;

            Should.Throw<DatabaseOperationNotSupportedException>(() => _generator.Generate(expression));
        }

        [Test]
        public void CannotDisableInPlace()
        {
            var expression = new AlterCheckConstraintExpression
            {
                Constraint = Check(),
                Action = CheckConstraintAction.Disable,
            };

            _generator.CompatibilityMode = CompatibilityMode.STRICT;
            Should.Throw<DatabaseOperationNotSupportedException>(() => _generator.Generate(expression));
            _generator.CompatibilityMode = CompatibilityMode.LOOSE;
            _generator.Generate(expression).ShouldBeEmpty();
        }

        private static CreateCheckConstraintExpression CreateCheck() => new() { Constraint = Check("qty > 0") };

        private static CheckConstraintDefinition Check(string condition = null) => new()
        {
            SchemaName = "stock",
            TableName = "Items",
            ConstraintName = "ck qty",
            Condition = condition,
        };
    }
}
