#region License
// Copyright (c) 2007-2024, Fluent Migrator Project
//
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
//
// http://www.apache.org/licenses/LICENSE-2.0
//
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.
#endregion

using System.Collections.Generic;
using System.Text;

using FluentMigrator.Exceptions;
using FluentMigrator.Expressions;
using FluentMigrator.Generation;
using FluentMigrator.Infrastructure.Extensions;
using FluentMigrator.Model;
using FluentMigrator.MySql;

using JetBrains.Annotations;

using Microsoft.Extensions.Options;

namespace FluentMigrator.Runner.Generators.MySql
{
    /// <summary>
    /// The MySQL 8 SQL generator for FluentMigrator.
    /// </summary>
    public class MySql8Generator : MySql5Generator
    {
        /// <inheritdoc />
        protected override bool SupportsTableCheckConstraints => true;

        /// <inheritdoc />
        public override string Generate(CreateCheckConstraintExpression expression)
        {
            var constraint = expression.Constraint;
            if (constraint.NoCheck)
            {
                return base.Generate(expression);
            }

            return FormatStatement("ALTER TABLE {0} {1}", Quoter.QuoteTableName(constraint.TableName, constraint.SchemaName),
                AddCheckClause(constraint));
        }

        /// <inheritdoc />
        public override string Generate(AlterCheckConstraintExpression expression)
        {
            var constraint = expression.Constraint;
            if (constraint.NoCheck && expression.Action == CheckConstraintAction.Enable)
            {
                // Throws in loose mode too: skipping it would leave a disabled check unenforced with nothing ever failing.
                throw new DatabaseOperationNotSupportedException("MySQL cannot enforce a CHECK constraint without validating existing rows.");
            }

            if (constraint.NoCheck)
            {
                return base.Generate(expression);
            }

            var table = Quoter.QuoteTableName(constraint.TableName, constraint.SchemaName);
            var name = Quoter.QuoteConstraintName(constraint.ConstraintName);
            switch (expression.Action)
            {
                case CheckConstraintAction.Enable:
                    return FormatStatement("ALTER TABLE {0} ALTER CHECK {1} ENFORCED", table, name);
                case CheckConstraintAction.Disable:
                    return FormatStatement("ALTER TABLE {0} ALTER CHECK {1} NOT ENFORCED", table, name);
                default:
                    return base.Generate(expression);
            }
        }

        /// <inheritdoc />
        protected override IReadOnlyList<string> GenerateCheckConstraintReplacement(AlterCheckConstraintExpression expression)
        {
            var constraint = expression.Constraint;
            if (constraint.NoCheck)
            {
                return base.GenerateCheckConstraintReplacement(expression);
            }

            var table = Quoter.QuoteTableName(constraint.TableName, constraint.SchemaName);
            var name = Quoter.QuoteConstraintName(constraint.ConstraintName);
            return new[] { FormatStatement("ALTER TABLE {0} DROP CONSTRAINT {1}, {2}", table, name, AddCheckClause(constraint)) };
        }

        private string AddCheckClause(CheckConstraintDefinition constraint)
        {
            var enforcement = constraint.Enabled ? string.Empty : " NOT ENFORCED";
            return $"ADD CONSTRAINT {Quoter.QuoteConstraintName(constraint.ConstraintName)} CHECK ({constraint.Condition}){enforcement}";
        }

        /// <inheritdoc />
        public MySql8Generator()
            : this(new MySqlQuoter())
        {
        }

        /// <inheritdoc />
        public MySql8Generator(
            [NotNull] MySqlQuoter quoter)
            : this(quoter, new OptionsWrapper<GeneratorOptions>(new GeneratorOptions()))
        {
        }

        /// <inheritdoc />
        public MySql8Generator(
            [NotNull] MySqlQuoter quoter,
            [NotNull] IMySqlTypeMap typeMap)
            : this(quoter, typeMap, new OptionsWrapper<GeneratorOptions>(new GeneratorOptions()))
        {
        }

        /// <inheritdoc />
        public MySql8Generator(
            [NotNull] MySqlQuoter quoter,
            [NotNull] IOptions<GeneratorOptions> generatorOptions)
            : this(
                new MySqlColumn(new MySql8TypeMap(), quoter),
                quoter,
                new EmptyDescriptionGenerator(),
                generatorOptions)
        {
        }

        /// <inheritdoc />
        public MySql8Generator(
            [NotNull] MySqlQuoter quoter,
            [NotNull] IMySqlTypeMap typeMap,
            [NotNull] IOptions<GeneratorOptions> generatorOptions)
            : base(new MySqlColumn(typeMap, quoter), quoter, new EmptyDescriptionGenerator(), generatorOptions)
        {
        }

        /// <inheritdoc />
        protected MySql8Generator(
            [NotNull] IColumn column,
            [NotNull] IQuoter quoter,
            [NotNull] IDescriptionGenerator descriptionGenerator,
            [NotNull] IOptions<GeneratorOptions> generatorOptions)
            : base(column, quoter, descriptionGenerator, generatorOptions)
        {
        }

        /// <inheritdoc />
        public override string Generate(CreateIndexExpression expression)
        {
            ValidateUniqueIndexNullsDistinct(expression);

            var query = new StringBuilder("CREATE");

            if (expression.Index.IsUnique)
            {
                query.Append(" UNIQUE");
            }

            var indexMethod = GetIndexType(expression);

            query.AppendFormat(
                " INDEX {0}{1} ON {2}",
                Quoter.QuoteIndexName(expression.Index.Name),
                indexMethod == IndexType.BTree ? string.Empty : $" USING {indexMethod.ToString().ToUpperInvariant()}",
                Quoter.QuoteTableName(expression.Index.TableName, expression.Index.SchemaName)
            );

            query.Append(" (");
            var first = true;
            foreach (var column in expression.Index.Columns)
            {
                if (first)
                {
                    first = false;
                }
                else
                {
                    query.Append(", ");
                }

                query.Append(Quoter.QuoteColumnName(column.Name));

                switch (indexMethod)
                {
                    // Doesn't support ASC/DESC neither nulls sorts
                    case IndexType.Hash:
                        continue;
                }

                query.Append(column.Direction == Direction.Ascending ? " ASC" : " DESC");
            }

            query.Append(")");

            return FormatStatement(query.ToString());
        }

        /// <inheritdoc />
        public override string GeneratorId => GeneratorIdConstants.MySql8;

        /// <inheritdoc />
        public override List<string> GeneratorIdAliases =>
        [
            GeneratorIdConstants.MySql8, GeneratorIdConstants.MySql, GeneratorIdConstants.MariaDB
        ];

        /// <summary>
        /// Gets the index type for the given index expression.
        /// </summary>
        /// <param name="expression">The index expression.</param>
        /// <returns>The index type.</returns>
        protected virtual IndexType GetIndexType(CreateIndexExpression expression)
        {
            var algorithm =
                expression.GetAdditionalFeature<MySqlIndexTypeDefinition>(MySqlExtensions.IndexType);
            if (algorithm == null)
            {
                return IndexType.BTree;
            }

            return algorithm.IndexType;
        }

        /// <inheritdoc />
        public override string Generate(RenameColumnExpression expression)
        {
            return FormatStatement(RenameColumn, Quoter.QuoteTableName(expression.TableName), Quoter.QuoteColumnName(expression.OldName), Quoter.QuoteColumnName(expression.NewName));
        }
    }
}
