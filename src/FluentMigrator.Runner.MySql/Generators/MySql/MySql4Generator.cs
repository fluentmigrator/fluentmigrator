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

using System;
using System.Collections.Generic;
using System.Linq;

using FluentMigrator.Expressions;
using FluentMigrator.Generation;
using FluentMigrator.Model;
using FluentMigrator.Runner.Generators.Generic;

using JetBrains.Annotations;

using Microsoft.Extensions.Options;

namespace FluentMigrator.Runner.Generators.MySql
{
    /// <summary>
    /// The MySQL 4 SQL generator for FluentMigrator.
    /// </summary>
    public class MySql4Generator : GenericGenerator, ICreateTableIfNotExistsGenerator, ITransactionScriptGenerator, ITransactionalDdlSupport
    {
        /// <inheritdoc />
        protected override bool SupportsTableCheckConstraints => false;


        /// <inheritdoc />
        /// <remarks>
        /// MySQL treats NULLs as distinct in a unique index natively and cannot express the
        /// opposite without rewriting the schema, so only that direction is supported.
        /// </remarks>
        protected override bool IsUniqueIndexNullsDistinctSupported(bool nullsDistinct) => nullsDistinct;
        /// <inheritdoc />
        public MySql4Generator()
            : this(new MySqlQuoter())
        {
        }

        /// <inheritdoc />
        public MySql4Generator(
            [NotNull] MySqlQuoter quoter)
            : this(quoter, new OptionsWrapper<GeneratorOptions>(new GeneratorOptions()))
        {
        }

        /// <inheritdoc />
        public MySql4Generator(
            [NotNull] MySqlQuoter quoter,
            [NotNull] IOptions<GeneratorOptions> generatorOptions)
            : this(
                new MySqlColumn(new MySql4TypeMap(), quoter),
                quoter,
                new EmptyDescriptionGenerator(),
                generatorOptions)
        {
        }

        /// <inheritdoc />
        protected MySql4Generator(
            [NotNull] IColumn column,
            [NotNull] IQuoter quoter,
            [NotNull] IDescriptionGenerator descriptionGenerator,
            [NotNull] IOptions<GeneratorOptions> generatorOptions)
            : base(column, quoter, descriptionGenerator, generatorOptions)
        {
        }

        /// <inheritdoc />
        public override string AlterColumn => "ALTER TABLE {0} MODIFY COLUMN {1}";

        /// <inheritdoc />
        public override string DeleteConstraint => "ALTER TABLE {0} DROP {1}{2}";

        /// <inheritdoc />
        public override string GeneratorId => GeneratorIdConstants.MySql4;

        /// <inheritdoc />
        public override List<string> GeneratorIdAliases => [GeneratorIdConstants.MySql4, GeneratorIdConstants.MySql];

        /// <inheritdoc />
        public override string Generate(CreateTableExpression expression)
        {
            if (string.IsNullOrEmpty(expression.TableName)) throw new ArgumentNullException(nameof(expression), @"expression.TableName cannot be empty");
            if (expression.Columns.Count == 0) throw new ArgumentException("You must specify at least one column");

            string errors = ValidateAdditionalFeatureCompatibility(expression.Columns.SelectMany(x => x.AdditionalFeatures));
            if (!string.IsNullOrEmpty(errors)) return errors;

            string quotedTableName = Quoter.QuoteTableName(expression.TableName);

            string tableDescription = string.IsNullOrEmpty(expression.TableDescription)
                ? string.Empty
                : string.Format(" COMMENT {0}", Quoter.QuoteValue(expression.TableDescription));

            var definitions = GenerateTableDefinitions(expression, quotedTableName);
            if (expression.IfNotExists)
            {
                // MySQL has no conditional DDL outside stored programs. Declared in the CREATE TABLE IF NOT EXISTS, the
                // indexes and foreign keys are skipped along with the table.
                foreach (var expressionForNewTable in (expression.ExpressionsForNewTable ?? Enumerable.Empty<IMigrationExpression>()).Where(e => GeneratesWithTable(expression, e)))
                {
                    definitions += ", " + GenerateTableDefinition(expressionForNewTable);
                }
            }

            return FormatStatement(expression.IfNotExists ? "CREATE TABLE IF NOT EXISTS {0} ({1}){2} ENGINE = INNODB" : "CREATE TABLE {0} ({1}){2} ENGINE = INNODB",
                quotedTableName,
                definitions,
                tableDescription);
        }

        /// <inheritdoc />
        /// <remarks>
        /// The indexes of the table itself that have no options, and its own foreign keys. A foreign key from another
        /// table (<c>ReferencedBy(...)</c>) can't be declared in this table's <c>CREATE TABLE</c>, so it runs separately.
        /// </remarks>
        public virtual bool GeneratesWithTable(CreateTableExpression expression, IMigrationExpression expressionForNewTable)
        {
            switch (expressionForNewTable)
            {
                case CreateIndexExpression index:
                    return index.Index.TableName == expression.TableName
                        && index.Index.AdditionalFeatures.Count == 0
                        && index.Index.Columns.All(c => c.AdditionalFeatures.Count == 0);
                case CreateForeignKeyExpression foreignKey:
                    return foreignKey.ForeignKey.ForeignTable == expression.TableName;
                default:
                    return false;
            }
        }

        /// <summary>
        /// An index or foreign key as a definition in <c>CREATE TABLE</c>.
        /// </summary>
        private string GenerateTableDefinition(IMigrationExpression expressionForNewTable)
        {
            if (expressionForNewTable is CreateForeignKeyExpression foreignKey)
            {
                return Column.FormatForeignKey(foreignKey.ForeignKey, GenerateForeignKeyName);
            }

            var index = ((CreateIndexExpression) expressionForNewTable).Index;
            var columns = index.Columns.Select(
                c => Quoter.QuoteColumnName(c.Name) + (c.Direction == Direction.Ascending ? " ASC" : " DESC"));

            return $"{(index.IsUnique ? "UNIQUE " : string.Empty)}INDEX {Quoter.QuoteIndexName(index.Name)} ({string.Join(", ", columns)})";
        }

        /// <inheritdoc />
        public override string Generate(AlterTableExpression expression)
        {
            if (string.IsNullOrEmpty(expression.TableDescription))
                return base.Generate(expression);

            return FormatStatement("ALTER TABLE {0} COMMENT {1}", Quoter.QuoteTableName(expression.TableName), Quoter.QuoteValue(expression.TableDescription));
        }

        /// <inheritdoc />
        public override string Generate(DeleteIndexExpression expression)
        {
            return FormatStatement("DROP INDEX {0} ON {1}", Quoter.QuoteIndexName(expression.Index.Name), Quoter.QuoteTableName(expression.Index.TableName));
        }

        /// <inheritdoc />
        public override string Generate(RenameColumnExpression expression)
        {
            return FormatStatement(GenerateWithoutEndStatement(expression));
        }

        /// <summary>
        /// Generates the SQL for renaming a column without an end statement.
        /// </summary>
        /// <param name="expression">The rename column expression.</param>
        /// <returns>The SQL statement.</returns>
        internal string GenerateWithoutEndStatement(RenameColumnExpression expression)
        {
            return string.Format("ALTER TABLE {0} CHANGE {1} {2}", Quoter.QuoteTableName(expression.TableName), Quoter.QuoteColumnName(expression.OldName), Quoter.QuoteColumnName(expression.NewName));
        }

        /// <inheritdoc />
        public override string Generate(AlterDefaultConstraintExpression expression)
        {
            // Available since MySQL 4.0.22 (2005)
            var defaultValue = ((MySqlColumn)Column).FormatDefaultValue(expression.DefaultValue);
            return FormatStatement(
                "ALTER TABLE {0} ALTER {1} SET {2}",
                Quoter.QuoteTableName(expression.TableName),
                Quoter.QuoteColumnName(expression.ColumnName),
                defaultValue);
        }

        /// <inheritdoc />
        public override string Generate(CreateSequenceExpression expression)
        {
            return CompatibilityMode.HandleCompatibility("Sequences is not supporteed for MySql");
        }

        /// <inheritdoc />
        public override string Generate(DeleteSequenceExpression expression)
        {
            return CompatibilityMode.HandleCompatibility("Sequences is not supporteed for MySql");
        }

        /// <inheritdoc />
        public override string Generate(DeleteConstraintExpression expression)
        {
            if (expression.Constraint.IsPrimaryKeyConstraint)
            {
                return FormatStatement(DeleteConstraint, Quoter.QuoteTableName(expression.Constraint.TableName), "PRIMARY KEY", "");
            }
            return FormatStatement(DeleteConstraint, Quoter.QuoteTableName(expression.Constraint.TableName), "INDEX ", Quoter.Quote(expression.Constraint.ConstraintName));
        }

        /// <inheritdoc />
        public override string Generate(DeleteForeignKeyExpression expression)
        {
            return FormatStatement(DeleteConstraint, Quoter.QuoteTableName(expression.ForeignKey.ForeignTable), "FOREIGN KEY ", Quoter.QuoteColumnName(expression.ForeignKey.Name));
        }

        /// <inheritdoc />
        public override string Generate(DeleteDefaultConstraintExpression expression)
        {
            // Available since MySQL 4.0.22 (2005)
            return FormatStatement(
                "ALTER TABLE {0} ALTER {1} DROP DEFAULT",
                Quoter.QuoteTableName(expression.TableName),
                Quoter.QuoteColumnName(expression.ColumnName));
        }

        /// <inheritdoc />
        public virtual TransactionalDdl TransactionalDdl => TransactionalDdl.No;

        /// <inheritdoc />
        public virtual string StopOnErrorAdvice => "The mysql client stops at the first error unless it is run with --force.";

        /// <inheritdoc />
        public virtual string GenerateScriptPrologue() => null;

        /// <inheritdoc />
        public virtual string GenerateBeginTransaction() => "START TRANSACTION;";

        /// <inheritdoc />
        public virtual string GenerateCommitTransaction() => "COMMIT;";

        /// <inheritdoc />
        public virtual string GenerateRollbackTransaction() => "ROLLBACK;";
    }
}
