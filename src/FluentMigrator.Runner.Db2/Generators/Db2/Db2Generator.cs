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
using System.Collections.Generic;
using System.Linq;
using System.Text;

using FluentMigrator.Exceptions;
using FluentMigrator.Model;
using FluentMigrator.Runner.Generators.Generic;
using FluentMigrator.Runner.Helpers;

using Microsoft.Extensions.Options;

namespace FluentMigrator.Runner.Generators.DB2
{
    /// <summary>
    /// The DB2 SQL generator for FluentMigrator.
    /// </summary>
    public class Db2Generator : GenericGenerator, ITransactionalDdlSupport
    {
        /// <inheritdoc />
        public Db2Generator()
            : this(new Db2Quoter())
        {
        }

        /// <inheritdoc />
        public Db2Generator(
            Db2Quoter quoter)
            : this(
                quoter,
                new OptionsWrapper<GeneratorOptions>(new GeneratorOptions()))
        {
        }

        /// <inheritdoc />
        public Db2Generator(
            Db2Quoter quoter,
            IOptions<GeneratorOptions> generatorOptions)
            : this(quoter, generatorOptions, writeUnicodeCcsid: false)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="Db2Generator"/> class for Db2 LUW or, through
        /// <see cref="iSeries.Db2ISeriesGenerator"/>, Db2 for i.
        /// </summary>
        /// <param name="quoter">The quoter.</param>
        /// <param name="generatorOptions">The generator options.</param>
        /// <param name="writeUnicodeCcsid">
        /// Whether Unicode string columns get <c>CCSID 1200</c>: Db2 for i needs it, Db2 LUW rejects it (SQL0622N) in a
        /// Unicode database, where graphic strings are UTF-16 already.
        /// </param>
        private protected Db2Generator(
            Db2Quoter quoter,
            IOptions<GeneratorOptions> generatorOptions,
            bool writeUnicodeCcsid)
            : base(new Db2Column(quoter, writeUnicodeCcsid), quoter, new EmptyDescriptionGenerator(), generatorOptions)
        {
        }

        /// <inheritdoc />
        public override string Generate(Expressions.AlterDefaultConstraintExpression expression)
        {
            return FormatStatement(
                "ALTER TABLE {0} ALTER COLUMN {1} SET DEFAULT {2}",
                Quoter.QuoteTableName(expression.TableName, expression.SchemaName),
                Quoter.QuoteColumnName(expression.ColumnName),
                ((Db2Column)Column).FormatAlterDefaultValue(expression.ColumnName, expression.DefaultValue));
        }

        /// <inheritdoc />
        public override string Generate(Expressions.DeleteDefaultConstraintExpression expression)
        {
            return FormatStatement(
                "ALTER TABLE {0} ALTER COLUMN {1} DROP DEFAULT",
                Quoter.QuoteTableName(expression.TableName, expression.SchemaName),
                Quoter.QuoteColumnName(expression.ColumnName));
        }

        /// <inheritdoc />
        public override string Generate(Expressions.DeleteColumnExpression expression)
        {
            var builder = new StringBuilder();
            if (expression.ColumnNames.Count == 0 || string.IsNullOrEmpty(expression.ColumnNames.First()))
            {
                return string.Empty;
            }

            builder.AppendFormat("ALTER TABLE {0}", Quoter.QuoteTableName(expression.TableName, expression.SchemaName));
            foreach (var column in expression.ColumnNames)
            {
                builder.AppendFormat(" DROP COLUMN {0}", Quoter.QuoteColumnName(column));
            }

            AppendSqlStatementEndToken(builder);

            return builder.ToString();
        }

        /// <inheritdoc />
        public override string Generate(Expressions.CreateColumnExpression expression)
        {
            expression.Column.AdditionalFeatures.Add(new KeyValuePair<string, object>("IsCreateColumn", true));

            return FormatStatement(
                "ALTER TABLE {0} ADD COLUMN {1}",
                Quoter.QuoteTableName(expression.TableName, expression.SchemaName),
                Column.Generate(expression.Column));
        }

        /// <inheritdoc />
        /// <remarks>
        /// As with <c>Create.ForeignKey()</c>, only the DELETE rule is written. Db2 can't cascade or set an UPDATE, so its
        /// default, <c>NO ACTION</c>, is the only rule it takes that a <see cref="System.Data.Rule"/> can say.
        /// </remarks>
        protected override string FormatTableForeignKey(ForeignKeyDefinition foreignKey)
        {
            var withoutUpdateRule = (ForeignKeyDefinition)foreignKey.Clone();
            withoutUpdateRule.OnUpdate = System.Data.Rule.None;
            return base.FormatTableForeignKey(withoutUpdateRule);
        }

        /// <inheritdoc />
        public override string Generate(Expressions.CreateForeignKeyExpression expression)
        {
            if (expression.ForeignKey.PrimaryColumns.Count != expression.ForeignKey.ForeignColumns.Count)
            {
                throw new ArgumentException("Number of primary columns and secondary columns must be equal");
            }

            var keyName = string.IsNullOrEmpty(expression.ForeignKey.Name)
                ? Column.GenerateForeignKeyName(expression.ForeignKey)
                : expression.ForeignKey.Name;
            var keyWithSchema = Quoter.QuoteConstraintName(keyName, expression.ForeignKey.ForeignTableSchema);

            var primaryColumns = expression.ForeignKey.PrimaryColumns.Aggregate(new StringBuilder(), (acc, col) =>
            {
                var separator = acc.Length == 0 ? string.Empty : ", ";
                return acc.AppendFormat("{0}{1}", separator, Quoter.QuoteColumnName(col));
            });

            var foreignColumns = expression.ForeignKey.ForeignColumns.Aggregate(new StringBuilder(), (acc, col) =>
            {
                var separator = acc.Length == 0 ? string.Empty : ", ";
                return acc.AppendFormat("{0}{1}", separator, Quoter.QuoteColumnName(col));
            });

            return FormatStatement(
                "ALTER TABLE {0} ADD CONSTRAINT {1} FOREIGN KEY ({2}) REFERENCES {3} ({4}){5}",
                Quoter.QuoteTableName(expression.ForeignKey.ForeignTable, expression.ForeignKey.ForeignTableSchema),
                keyWithSchema,
                foreignColumns,
                Quoter.QuoteTableName(expression.ForeignKey.PrimaryTable, expression.ForeignKey.PrimaryTableSchema),
                primaryColumns,
                Column.FormatCascade("DELETE", expression.ForeignKey.OnDelete));
        }

        /// <inheritdoc />
        public override string Generate(Expressions.CreateConstraintExpression expression)
        {
            var constraintName = Quoter.QuoteConstraintName(expression.Constraint.ConstraintName, expression.Constraint.SchemaName);

            var constraintType = expression.Constraint.IsPrimaryKeyConstraint ? "PRIMARY KEY" : "UNIQUE";
            var quotedNames = expression.Constraint.Columns.Select(q => Quoter.QuoteColumnName(q));
            var columnList = string.Join(", ", quotedNames.ToArray());

            return FormatStatement(
                "ALTER TABLE {0} ADD CONSTRAINT {1} {2} ({3})",
                Quoter.QuoteTableName(expression.Constraint.TableName, expression.Constraint.SchemaName),
                constraintName,
                constraintType,
                columnList);
        }

        /// <inheritdoc />
        /// <remarks>Db2 treats NULLs as equal in a unique index, so at most one NULL row is permitted natively. This generator emits no NULL-related index clause, so the distinct direction is not supported. <c>EXCLUDE NULL KEYS</c> would not express it either: it only skips keys in which every column is NULL. See <see href="https://fluentmigrator.github.io/basics/indexes.html#provider-notes">NULL handling in unique indexes</see>.</remarks>
        protected override bool IsUniqueIndexNullsDistinctSupported(bool nullsDistinct) => !nullsDistinct;

        /// <inheritdoc />
        public override string Generate(Expressions.CreateIndexExpression expression)
        {
            ValidateUniqueIndexNullsDistinct(expression);

            var indexWithSchema = Quoter.QuoteIndexName(expression.Index.Name, expression.Index.SchemaName);

            var columnList = expression.Index.Columns.Aggregate(new StringBuilder(), (item, itemToo) =>
            {
                var accumulator = item.Length == 0 ? string.Empty : ", ";
                var direction = itemToo.Direction == Direction.Ascending ? string.Empty : " DESC";

                return item.AppendFormat("{0}{1}{2}", accumulator, Quoter.QuoteColumnName(itemToo.Name), direction);
            });

            return FormatStatement(
                "CREATE {0}INDEX {1} ON {2} ({3})",
                expression.Index.IsUnique ? "UNIQUE " : string.Empty,
                indexWithSchema,
                Quoter.QuoteTableName(expression.Index.TableName, expression.Index.SchemaName),
                columnList);
        }

        /// <inheritdoc />
        public override string GeneratorId => GeneratorIdConstants.DB2;

        /// <inheritdoc />
        public override List<string> GeneratorIdAliases => new List<string> { GeneratorIdConstants.DB2 };

        /// <inheritdoc />
        public override string Generate(Expressions.CreateSchemaExpression expression)
        {
            return FormatStatement("CREATE SCHEMA {0}", Quoter.QuoteSchemaName(expression.SchemaName));
        }

        /// <inheritdoc />
        /// <remarks>Db2 requires <c>INCREMENT BY</c>; the generic <c>INCREMENT</c> without <c>BY</c> is PostgreSQL's.</remarks>
        public override string Generate(Expressions.CreateSequenceExpression expression)
        {
            var sql = base.Generate(expression);
            var sequence = expression.Sequence;

            // The increment, when there is one, comes straight after the name.
            var increment = $"CREATE SEQUENCE {Quoter.QuoteSequenceName(sequence.Name, sequence.SchemaName)} INCREMENT ";
            return sequence.Increment.HasValue && sql.StartsWith(increment, StringComparison.Ordinal)
                ? increment + "BY " + sql.Substring(increment.Length)
                : sql;
        }

        /// <inheritdoc />
        public override string Generate(Expressions.DeleteTableExpression expression)
        {
            if (expression.IfExists)
            {
                if (expression.SchemaName == null)
                {
                    return CompatibilityMode.HandleCompatibility("Db2 needs schema name to safely handle if exists");
                }

                return FormatStatement(
                    "IF( EXISTS(SELECT 1 FROM SYSCAT.TABLES WHERE {0} AND {1})) THEN DROP TABLE {2} END IF",
                    BuildCatalogNameComparison("TABSCHEMA", expression.SchemaName),
                    BuildCatalogNameComparison("TABNAME", expression.TableName),
                    Quoter.QuoteTableName(expression.TableName, expression.SchemaName)
                );
            }

            return FormatStatement(DropTable, Quoter.QuoteTableName(expression.TableName, expression.SchemaName));
        }

        private string BuildCatalogNameComparison(string catalogColumn, string identifier)
        {
            var name = FormatHelper.FormatSqlEscape(Quoter.UnQuote(identifier));
            if (Quoter.IsQuoted(identifier))
            {
                return $"{Quoter.QuoteColumnName(catalogColumn)} = '{name}'";
            }

            return $"LCASE({Quoter.QuoteColumnName(catalogColumn)})=LCASE('{name}')";
        }

        /// <inheritdoc />
        public override string Generate(Expressions.DeleteIndexExpression expression)
        {
            var indexWithSchema = Quoter.QuoteIndexName(expression.Index.Name, expression.Index.SchemaName);
            return FormatStatement("DROP INDEX {0}", indexWithSchema);
        }

        /// <inheritdoc />
        public override string Generate(Expressions.DeleteSchemaExpression expression)
        {
            return FormatStatement("DROP SCHEMA {0} RESTRICT", Quoter.QuoteSchemaName(expression.SchemaName));
        }

        /// <inheritdoc />
        public override string Generate(Expressions.DeleteConstraintExpression expression)
        {
            var constraintName = Quoter.QuoteConstraintName(expression.Constraint.ConstraintName, expression.Constraint.SchemaName);

            return FormatStatement(
                "ALTER TABLE {0} DROP CONSTRAINT {1}",
                Quoter.QuoteTableName(expression.Constraint.TableName, expression.Constraint.SchemaName),
                constraintName);
        }

        /// <summary>
        /// Gets a value indicating whether the database can change CHECK constraint enforcement.
        /// </summary>
        protected virtual bool SupportsCheckConstraintEnforcement => true;

        /// <inheritdoc />
        public override string Generate(Expressions.CreateCheckConstraintExpression expression)
        {
            if (SupportsTableCheckConstraints && SupportsCheckConstraintEnforcement
                && !expression.Constraint.Enabled && !expression.Constraint.NoCheck)
            {
                return GenerateCreateCheckConstraint(expression.Constraint);
            }

            return base.Generate(expression);
        }

        /// <inheritdoc />
        public override string Generate(Expressions.AlterCheckConstraintExpression expression)
        {
            if (!SupportsTableCheckConstraints || !SupportsCheckConstraintEnforcement)
            {
                return base.Generate(expression);
            }

            return expression.Action switch
            {
                // Throws in loose mode too: skipping it would leave a disabled check unenforced with nothing ever failing.
                CheckConstraintAction.Enable when expression.Constraint.NoCheck
                    => throw new DatabaseOperationNotSupportedException("Enabling a CHECK constraint without validating existing rows is not supported"),
                CheckConstraintAction.Enable => GenerateCheckConstraintEnforcement(expression.Constraint, "ENFORCED ENABLE QUERY OPTIMIZATION"),
                CheckConstraintAction.Disable => GenerateCheckConstraintEnforcement(expression.Constraint, "NOT ENFORCED DISABLE QUERY OPTIMIZATION"),
                _ => base.Generate(expression),
            };
        }

        /// <inheritdoc />
        protected override string GenerateCreateCheckConstraint(CheckConstraintDefinition constraint)
        {
            // Db2 must not use a disabled constraint to optimise queries.
            var enforcement = constraint.Enabled ? string.Empty : " NOT ENFORCED DISABLE QUERY OPTIMIZATION";
            return FormatStatement(
                "ALTER TABLE {0} ADD CONSTRAINT {1} CHECK ({2}){3}",
                Quoter.QuoteTableName(constraint.TableName, constraint.SchemaName),
                Quoter.QuoteConstraintName(constraint.ConstraintName, constraint.SchemaName),
                constraint.Condition,
                enforcement);
        }

        /// <inheritdoc />
        protected override string GenerateDeleteCheckConstraint(CheckConstraintDefinition constraint)
        {
            return FormatStatement(
                "ALTER TABLE {0} DROP CHECK {1}",
                Quoter.QuoteTableName(constraint.TableName, constraint.SchemaName),
                Quoter.QuoteConstraintName(constraint.ConstraintName, constraint.SchemaName));
        }

        private string GenerateCheckConstraintEnforcement(CheckConstraintDefinition constraint, string enforcement)
        {
            return FormatStatement(
                "ALTER TABLE {0} ALTER CHECK {1} {2}",
                Quoter.QuoteTableName(constraint.TableName, constraint.SchemaName),
                Quoter.QuoteConstraintName(constraint.ConstraintName, constraint.SchemaName),
                enforcement);
        }

        /// <inheritdoc />
        public override string Generate(Expressions.DeleteForeignKeyExpression expression)
        {
            var constraintName = Quoter.QuoteConstraintName(expression.ForeignKey.Name, expression.ForeignKey.ForeignTableSchema);

            return FormatStatement(
                "ALTER TABLE {0} DROP FOREIGN KEY {1}",
                Quoter.QuoteTableName(expression.ForeignKey.ForeignTable, expression.ForeignKey.ForeignTableSchema),
                constraintName);
        }

        /// <inheritdoc />
        public override string Generate(Expressions.RenameColumnExpression expression)
        {
            return CompatibilityMode.HandleCompatibility("This feature not directly supported by most versions of DB2.");
        }

        /// <inheritdoc />
        public override string Generate(Expressions.InsertDataExpression expression)
        {
            var sb = new StringBuilder();
            foreach (var row in expression.Rows)
            {
                var columnList = row.Aggregate(new StringBuilder(), (acc, rowVal) =>
                {
                    var accumulator = acc.Length == 0 ? string.Empty : ", ";
                    return acc.AppendFormat("{0}{1}", accumulator, Quoter.QuoteColumnName(rowVal.Key));
                });

                var dataList = row.Aggregate(new StringBuilder(), (acc, rowVal) =>
                {
                    var accumulator = acc.Length == 0 ? string.Empty : ", ";
                    return acc.AppendFormat("{0}{1}", accumulator, Quoter.QuoteValue(rowVal.Value));
                });

                var separator = sb.Length == 0 ? string.Empty : " ";

                sb.AppendFormat(
                    "{0}INSERT INTO {1} ({2}) VALUES ({3})",
                    separator,
                    Quoter.QuoteTableName(expression.TableName, expression.SchemaName),
                    columnList,
                    dataList);

                AppendSqlStatementEndToken(sb);
            }

            return sb.ToString();
        }

        /// <inheritdoc />
        public override string Generate(Expressions.AlterColumnExpression expression)
        {
            try
            {
                // throws an exception of an attempt is made to alter an identity column, as it is not supported by most version of DB2.
                // Db2 changes the type and the nullability with separate ALTER COLUMN clauses, and a statement can name
                // a column in one of them only, so they are two statements.
                var table = Quoter.QuoteTableName(expression.TableName, expression.SchemaName);
                var column = (Db2Column)Column;
                return FormatStatement("ALTER TABLE {0} {1}", table, column.GenerateAlterClause(expression.Column))
                    + FormatStatement("ALTER TABLE {0} {1}", table, column.GenerateAlterNullableClause(expression.Column));
            }
            catch (NotSupportedException e)
            {
                return CompatibilityMode.HandleCompatibility(e.Message);
            }
        }

        /// <inheritdoc />
        public override string Generate(Expressions.AlterSchemaExpression expression)
        {
            return CompatibilityMode.HandleCompatibility("This feature not directly supported by most versions of DB2.");
        }

        /// <inheritdoc />
        public virtual TransactionalDdl TransactionalDdl => TransactionalDdl.Yes;
    }
}
