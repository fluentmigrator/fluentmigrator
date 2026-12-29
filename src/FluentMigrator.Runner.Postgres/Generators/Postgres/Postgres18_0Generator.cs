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

using System.Collections.Generic;

using FluentMigrator.Exceptions;
using FluentMigrator.Expressions;
using FluentMigrator.Model;

using JetBrains.Annotations;

using Microsoft.Extensions.Options;

namespace FluentMigrator.Runner.Generators.Postgres
{
    /// <summary>
    /// Generates SQL for PostgreSQL 18, including CHECK constraints created NOT ENFORCED.
    /// </summary>
    public class Postgres18_0Generator : Postgres15_0Generator
    {
        /// <inheritdoc />
        public Postgres18_0Generator([NotNull] PostgresQuoter quoter)
            : base(quoter)
        {
        }

        /// <inheritdoc />
        public Postgres18_0Generator([NotNull] PostgresQuoter quoter, [NotNull] IOptions<GeneratorOptions> generatorOptions)
            : base(quoter, generatorOptions)
        {
        }

        /// <inheritdoc />
        public Postgres18_0Generator(
            [NotNull] PostgresQuoter quoter,
            [NotNull] IOptions<GeneratorOptions> generatorOptions,
            [NotNull] IPostgresTypeMap typeMap)
            : base(quoter, generatorOptions, typeMap)
        {
        }

        /// <inheritdoc />
        protected Postgres18_0Generator(
            [NotNull] IColumn column,
            [NotNull] PostgresQuoter quoter,
            [NotNull] IOptions<GeneratorOptions> generatorOptions)
            : base(column, quoter, generatorOptions)
        {
        }

        /// <inheritdoc />
        public override string GeneratorId => GeneratorIdConstants.PostgreSQL18_0;

        /// <inheritdoc />
        public override List<string> GeneratorIdAliases =>
            [GeneratorIdConstants.PostgreSQL18_0, GeneratorIdConstants.PostgreSQL, GeneratorIdConstants.Postgres];

        /// <inheritdoc />
        public override string Generate(CreateCheckConstraintExpression expression)
        {
            var constraint = expression.Constraint;
            if (!SupportsTableCheckConstraints || constraint.Enabled)
            {
                return base.Generate(expression);
            }

            return FormatStatement(
                "ALTER TABLE {0} ADD CONSTRAINT {1} CHECK ({2}) NOT ENFORCED",
                Quoter.QuoteTableName(constraint.TableName, constraint.SchemaName),
                Quoter.QuoteConstraintName(constraint.ConstraintName),
                constraint.Condition);
        }

        /// <inheritdoc />
        public override string Generate(AlterCheckConstraintExpression expression)
        {
            // Skipping this in loose mode could silently leave a NOT ENFORCED check disabled.
            if (expression.Action == CheckConstraintAction.Enable && expression.Constraint.NoCheck)
            {
                throw new DatabaseOperationNotSupportedException(
                    "PostgreSQL cannot enable a CHECK constraint in place without validation. Supply the condition to replace it.");
            }

            return base.Generate(expression);
        }
    }
}
