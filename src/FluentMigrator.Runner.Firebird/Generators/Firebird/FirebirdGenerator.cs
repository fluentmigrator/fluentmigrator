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
using System.Globalization;
using System.Linq;
using System.Text;

using FluentMigrator.Expressions;
using FluentMigrator.Model;
using FluentMigrator.Runner.Generators.Generic;
using FluentMigrator.Runner.Helpers;
using FluentMigrator.Runner.Processors.Firebird;

using JetBrains.Annotations;

using Microsoft.Extensions.Options;

namespace FluentMigrator.Runner.Generators.Firebird
{
    /// <summary>
    /// The Firebird SQL generator for FluentMigrator.
    /// </summary>
    public class FirebirdGenerator : GenericGenerator, ICreateTableIfNotExistsGenerator
    {
        private readonly FirebirdQuoter _quoter;

        /// <inheritdoc />
        [Obsolete("Use the Truncator property")]
        protected readonly FirebirdTruncator truncator;

        /// <inheritdoc />
        public FirebirdGenerator(
            [NotNull] FirebirdOptions fbOptions)
            : this(fbOptions, new OptionsWrapper<GeneratorOptions>(new GeneratorOptions()))
        {
        }

        /// <inheritdoc />
        public FirebirdGenerator(
            [NotNull] FirebirdOptions fbOptions,
            [NotNull] IOptions<GeneratorOptions> generatorOptions)
            : this(new FirebirdQuoter(fbOptions.ForceQuote), fbOptions, generatorOptions)
        {
        }

        /// <inheritdoc />
        public FirebirdGenerator(
            [NotNull] FirebirdQuoter quoter,
            [NotNull] FirebirdOptions fbOptions,
            [NotNull] IOptions<GeneratorOptions> generatorOptions)
            : base(new FirebirdColumn(fbOptions, quoter), quoter, new EmptyDescriptionGenerator(), generatorOptions)
        {
            _quoter = quoter;
            FBOptions = fbOptions ?? throw new ArgumentNullException(nameof(fbOptions));
#pragma warning disable 618
            truncator = new FirebirdTruncator(FBOptions.TruncateLongNames, FBOptions.PackKeyNames);
#pragma warning restore 618
        }

        //It's kind of a hack to mess with system tables, but this is the cleanest and time-tested method to alter the nullable constraint.
        // It's even mentioned in the firebird official FAQ.
        // Currently the only drawback is that the integrity is not checked by the engine, you have to ensure it manually
        /// <summary>
        /// Gets the SQL for altering a column's nullable constraint in Firebird pre-3.0.
        /// </summary>
        public string AlterColumnSetNullablePre3 => "UPDATE RDB$RELATION_FIELDS SET RDB$NULL_FLAG = {0} WHERE lower(rdb$relation_name) = lower({1}) AND lower(RDB$FIELD_NAME) = lower({2})";

        /// <summary>
        /// Gets the SQL for altering a column's nullable constraint in Firebird 3.0+.
        /// </summary>
        /// <remarks>
        /// ALTER TABLE table_name ALTER column_name { DROP | SET } [NOT] NULL
        /// </remarks>
        public string AlterColumnSetNullable3 => "ALTER TABLE {0} ALTER {1} {2} {3}";

        /// <summary>
        /// Gets the SQL for altering a column's type.
        /// </summary>
        /// <remarks>
        /// Altering a column's nullable constraint is supported in Firebird 3.0+.
        /// </remarks>
        public string AlterColumnSetType => "ALTER TABLE {0} ALTER COLUMN {1} TYPE {2}";

        /// <inheritdoc />
        public override string AddColumn => "ALTER TABLE {0} ADD {1}";

        /// <inheritdoc />
        public override string DropColumn => "ALTER TABLE {0} DROP {1}";

        /// <inheritdoc />
        public override string RenameColumn => "ALTER TABLE {0} ALTER COLUMN {1} TO {2}";

        /// <inheritdoc />
        public override string DropTableIfExists => "IF( EXISTS( SELECT 1 FROM RDB$RELATIONS WHERE (rdb$flags IS NOT NULL) AND LOWER(RDB$RELATION_NAME) = LOWER('{0}'))) THEN EXECUTE STATEMENT 'DROP TABLE {0}')";

        /// <summary>
        /// Gets the Firebird options.
        /// </summary>
        protected FirebirdOptions FBOptions { get; }

        /// <inheritdoc />
#pragma warning disable 618
        public FirebirdTruncator Truncator => truncator;
#pragma warning restore 618

        /// <inheritdoc />
        public override string Generate(AlterDefaultConstraintExpression expression)
        {
            Truncator.Truncate(expression);
            return FormatStatement("ALTER TABLE {0} ALTER COLUMN {1} SET DEFAULT {2}",
                Quoter.QuoteTableName(expression.TableName),
                Quoter.QuoteColumnName(expression.ColumnName),
                Quoter.QuoteValue(expression.DefaultValue)
                );
        }

        /// <inheritdoc />
        public override string Generate(DeleteDefaultConstraintExpression expression)
        {
            Truncator.Truncate(expression);
            return FormatStatement("ALTER TABLE {0} ALTER COLUMN {1} DROP DEFAULT",
                Quoter.QuoteTableName(expression.TableName),
                Quoter.QuoteColumnName(expression.ColumnName)
                );
        }

        /// <inheritdoc />
        /// <remarks>Firebird treats NULLs as distinct in a unique index natively and cannot express the opposite.</remarks>
        protected override bool IsUniqueIndexNullsDistinctSupported(bool nullsDistinct) => nullsDistinct;

        /// <inheritdoc />
        public override string Generate(CreateIndexExpression expression)
        {
            ValidateUniqueIndexNullsDistinct(expression);

            //Firebird doesn't have particular asc or desc order per column, only per the whole index
            // CREATE [UNIQUE] [ASC[ENDING] | [DESC[ENDING]] INDEX indexname
            //  ON tablename  { (<col> [, <col> ...]) | COMPUTED BY (expression) }
            //  <col>  ::=  a column not of type ARRAY, BLOB or COMPUTED BY
            //
            // Assuming the first column's direction for the index's direction.

            Truncator.Truncate(expression);

            StringBuilder indexColumns = new StringBuilder("");
            Direction indexDirection = Direction.Ascending;
            int columnCount = expression.Index.Columns.Count;
            for (int i = 0; i < columnCount; i++)
            {
                IndexColumnDefinition columnDef = expression.Index.Columns.ElementAt(i);

                if (i > 0)
                    indexColumns.Append(", ");
                else indexDirection = columnDef.Direction;

                indexColumns.Append(Quoter.QuoteColumnName(columnDef.Name));
            }

            return FormatStatement(CreateIndex,
                GetUniqueString(expression),
                indexDirection == Direction.Ascending ? "ASC " : "DESC ",
                Quoter.QuoteIndexName(expression.Index.Name),
                Quoter.QuoteTableName(expression.Index.TableName),
                indexColumns);
        }

        /// <inheritdoc />
        public override string Generate(AlterColumnExpression expression)
        {
            Truncator.Truncate(expression);
            if (expression.Column.ExpressionStored)
            {
                CompatibilityMode.HandleCompatibility("Stored computed columns are not supported");
            }
            return CompatibilityMode.HandleCompatibility("Alter column is not supported as expected");
        }

        /// <inheritdoc />
        public override string Generate(CreateSequenceExpression expression)
        {
            Truncator.Truncate(expression);
            return FormatStatement("CREATE SEQUENCE {0}", Quoter.QuoteSequenceName(expression.Sequence.Name));
        }

        /// <inheritdoc />
        public override string Generate(DeleteSequenceExpression expression)
        {
            Truncator.Truncate(expression);
            return FormatStatement("DROP SEQUENCE {0}", Quoter.QuoteSequenceName(expression.SequenceName));
        }

        /// <summary>
        /// Generates SQL to alter a sequence's starting value.
        /// </summary>
        /// <param name="sequence">The sequence definition.</param>
        /// <returns>The SQL statement.</returns>
        public string GenerateAlterSequence(SequenceDefinition sequence)
        {
            Truncator.Truncate(sequence);
            if (sequence.StartWith != null)
                return FormatStatement("ALTER SEQUENCE {0} RESTART WITH {1}", Quoter.QuoteSequenceName(sequence.Name), sequence.StartWith.Value.ToString(CultureInfo.InvariantCulture));

            return string.Empty;
        }

        /// <inheritdoc />
        public override string GeneratorId => GeneratorIdConstants.Firebird;

        /// <inheritdoc />
        public override List<string> GeneratorIdAliases => new List<string> { GeneratorIdConstants.Firebird };

        /// <inheritdoc />
        public override string Generate(CreateTableExpression expression)
        {
            Truncator.Truncate(expression);
            if (expression.Columns.Any(x => x.ExpressionStored))
            {
                CompatibilityMode.HandleCompatibility("Stored computed columns are not supported");
            }

            if (expression.IfNotExists)
            {
                return GenerateCreateTableIfNotExists(expression);
            }

            return WithIdentityStatements(base.Generate(expression), expression.TableName, expression.Columns);
        }

        /// <summary>
        /// Generates the <c>CREATE TABLE</c> statement alone, without the sequences and triggers of its identity columns,
        /// for a caller that creates those itself, as <see cref="FirebirdProcessor"/> does.
        /// </summary>
        /// <param name="expression">The expression, without <see cref="CreateTableExpression.IfNotExists"/>.</param>
        /// <returns>The SQL statement.</returns>
        public string GenerateCreateTableStatement(CreateTableExpression expression)
        {
            Truncator.Truncate(expression);
            if (expression.Columns.Any(x => x.ExpressionStored))
            {
                CompatibilityMode.HandleCompatibility("Stored computed columns are not supported");
            }

            return base.Generate(expression);
        }

        /// <inheritdoc />
        public virtual bool GeneratesWithTable(CreateTableExpression expression, IMigrationExpression expressionForNewTable) =>
            IsIndexOrForeignKey(expressionForNewTable);

        /// <summary>
        /// Firebird has no <c>CREATE TABLE IF NOT EXISTS</c> before 6.0. The statement and the table's
        /// <see cref="CreateTableExpression.ExpressionsForNewTable"/> run through <c>EXECUTE STATEMENT</c> in an
        /// <c>EXECUTE BLOCK</c>, when <c>RDB$RELATIONS</c> has no table of the name the statement stores, compared exactly, as
        /// <c>FirebirdProcessor</c> checks before it creates the table.
        /// </summary>
        /// <remarks>
        /// Each statement runs in its own autonomous transaction, which commits it, as isql's AUTODDL does: the indexes
        /// and foreign keys are created on a committed table. The block is wrapped in <c>SET TERM</c>, as isql and other
        /// script tools need for a block whose body has <c>;</c> in it. This is the form for a script:
        /// <c>FirebirdProcessor</c> checks for the table itself and runs a plain <c>CREATE TABLE</c>, because it also
        /// creates the identity columns' sequences and triggers.
        /// </remarks>
        private string GenerateCreateTableIfNotExists(CreateTableExpression expression)
        {
            var createTable = base.Generate(CopyWithoutIfNotExists(expression));
            if (string.IsNullOrEmpty(createTable))
            {
                return createTable;
            }

            var statements = new[] { createTable }
                .Concat(expression.Columns.Where(c => c.IsIdentity).SelectMany(c => GenerateIdentityStatements(expression.TableName, c.Name)))
                .Concat(GenerateExpressionsForNewTable(expression, e => GeneratesWithTable(expression, e)));

            // The name as the CREATE TABLE stores it: as written when quoted (by the migration, or by the quoter for a
            // keyword or with ForceQuote), otherwise in upper case. Compared exactly, since USERS and "Users" are
            // different tables.
            var tableName = _quoter.ToFbObjectName(expression.TableName);

            var builder = new StringBuilder();
            builder.AppendLine("SET TERM ^ ;");
            builder.AppendLine("EXECUTE BLOCK AS");
            builder.AppendLine("BEGIN");
            builder.AppendLine(
                "IF (NOT EXISTS (SELECT 1 FROM RDB$RELATIONS WHERE (RDB$FLAGS IS NOT NULL) AND "
              + $"(RDB$RELATION_NAME = '{FormatHelper.FormatSqlEscape(tableName)}'))) THEN");
            builder.AppendLine("BEGIN");
            foreach (var statement in statements)
            {
                builder.AppendLine($"IN AUTONOMOUS TRANSACTION DO EXECUTE STATEMENT '{FormatHelper.FormatSqlEscape(WithoutEndToken(statement))}';");
            }

            builder.AppendLine("END");
            builder.AppendLine("END^");
            builder.Append("SET TERM ; ^");
            return builder.ToString();
        }

        private static string WithoutEndToken(string statement)
        {
            statement = statement.TrimEnd();
            return statement.EndsWith(";") ? statement.Substring(0, statement.Length - 1) : statement;
        }

        /// <summary>
        /// The expression as a plain <c>CREATE TABLE</c>, for when the caller has checked that the table is missing.
        /// </summary>
        internal static CreateTableExpression CopyWithoutIfNotExists(CreateTableExpression expression)
        {
            var copy = new CreateTableExpression
            {
                SchemaName = expression.SchemaName,
                TableName = expression.TableName,
                Columns = expression.Columns,
                TableDescription = expression.TableDescription,
            };

            foreach (var feature in expression.AdditionalFeatures)
            {
                copy.AdditionalFeatures[feature.Key] = feature.Value;
            }

            return copy;
        }

        /// <inheritdoc />
        public override string Generate(DeleteTableExpression expression)
        {
            Truncator.Truncate(expression);
            return base.Generate(expression);
        }

        /// <inheritdoc />
        public override string Generate(RenameTableExpression expression)
        {
            Truncator.Truncate(expression);
            return CompatibilityMode.HandleCompatibility("Rename table is not supported");
        }

        /// <inheritdoc />
        public override string Generate(CreateColumnExpression expression)
        {
            Truncator.Truncate(expression);
            if (expression.Column.ExpressionStored)
            {
                CompatibilityMode.HandleCompatibility("Stored computed columns are not supported");
            }
            return WithIdentityStatements(base.Generate(expression), expression.TableName, new[] { expression.Column });
        }

        /// <summary>
        /// Generates the <c>ALTER TABLE ... ADD</c> statement alone, without the sequence and trigger of an identity
        /// column, for a caller that creates those itself, as <see cref="FirebirdProcessor"/> does.
        /// </summary>
        /// <param name="expression">The expression.</param>
        /// <returns>The SQL statement.</returns>
        public string GenerateCreateColumnStatement(CreateColumnExpression expression)
        {
            Truncator.Truncate(expression);
            if (expression.Column.ExpressionStored)
            {
                CompatibilityMode.HandleCompatibility("Stored computed columns are not supported");
            }
            return base.Generate(expression);
        }

        /// <summary>
        /// The statement, followed by what makes each identity column an identity: Firebird's identity is a sequence and
        /// a <c>BEFORE INSERT</c> trigger that takes a value from it, which <see cref="FirebirdProcessor"/> creates after
        /// the table or column. The trigger is wrapped in <c>SET TERM</c>, as script tools need for a body with <c>;</c>.
        /// </summary>
        private string WithIdentityStatements(string sql, string tableName, IEnumerable<ColumnDefinition> columns)
        {
            var identityColumns = columns.Where(c => c.IsIdentity).ToList();
            if (string.IsNullOrEmpty(sql) || identityColumns.Count == 0)
            {
                return sql;
            }

            var builder = new StringBuilder(sql);
            foreach (var column in identityColumns)
            {
                var statements = GenerateIdentityStatements(tableName, column.Name).ToList();
                builder.AppendLine();
                builder.AppendLine(statements[0]);
                builder.AppendLine("SET TERM ^ ;");
                builder.AppendLine(statements[1] + "^");
                builder.Append("SET TERM ; ^");
            }

            return builder.ToString();
        }

        /// <summary>
        /// The <c>CREATE SEQUENCE</c> statement, with its terminator, and the <c>CREATE TRIGGER</c> statement, without
        /// one, of an identity column.
        /// </summary>
        private IEnumerable<string> GenerateIdentityStatements(string tableName, string columnName)
        {
            var sequenceName = GetIdentitySequenceName(tableName, columnName);
            yield return FormatStatement("CREATE SEQUENCE {0}", Quoter.QuoteSequenceName(sequenceName));
            yield return FormatCreateTrigger(
                Truncator.Truncate(tableName),
                GetIdentityTriggerName(tableName, columnName),
                true,
                TriggerEvent.Insert,
                GetIdentityTriggerBody(sequenceName, columnName));
        }

        /// <summary>
        /// The name of the sequence that numbers an identity column.
        /// </summary>
        internal string GetIdentitySequenceName(string tableName, string columnName)
        {
            return Truncator.Truncate($"gen_{tableName}_{columnName}");
        }

        /// <summary>
        /// The name of the trigger that numbers an identity column.
        /// </summary>
        internal string GetIdentityTriggerName(string tableName, string columnName)
        {
            return Truncator.Truncate($"gen_id_{tableName}_{columnName}");
        }

        /// <summary>
        /// The body of the trigger that numbers an identity column from its sequence, when an insert leaves it out.
        /// </summary>
        internal string GetIdentityTriggerBody(string sequenceName, string columnName)
        {
            var quotedColumn = _quoter.Quote(columnName);
            return $"as begin if (NEW.{quotedColumn} is NULL) then NEW.{quotedColumn} = GEN_ID({_quoter.QuoteSequenceName(sequenceName, string.Empty)}, 1); end";
        }

        /// <summary>
        /// A <c>CREATE TRIGGER</c> statement, without a terminator.
        /// </summary>
        internal string FormatCreateTrigger(string tableName, string triggerName, bool onBefore, TriggerEvent onEvent, string triggerBody)
        {
            return string.Format(
                "CREATE TRIGGER {0} FOR {1} ACTIVE {2} {3} POSITION 0 {4}",
                _quoter.Quote(triggerName),
                _quoter.Quote(tableName),
                onBefore ? "before" : "after",
                onEvent.ToString().ToLowerInvariant(),
                triggerBody);
        }

        /// <inheritdoc />
        public override string Generate(DeleteColumnExpression expression)
        {
            Truncator.Truncate(expression);
            return base.Generate(expression);
        }

        /// <inheritdoc />
        public override string Generate(RenameColumnExpression expression)
        {
            Truncator.Truncate(expression);
            return base.Generate(expression);
        }

        /// <inheritdoc />
        public override string Generate(DeleteIndexExpression expression)
        {
            Truncator.Truncate(expression);
            return base.Generate(expression);
        }

        /// <inheritdoc />
        public override string Generate(CreateConstraintExpression expression)
        {
            Truncator.Truncate(expression);
            return base.Generate(expression);
        }

        /// <inheritdoc />
        public override string Generate(DeleteConstraintExpression expression)
        {
            Truncator.Truncate(expression);
            return base.Generate(expression);
        }

        /// <inheritdoc />
        public override string Generate(CreateCheckConstraintExpression expression)
        {
            if (SupportsTableCheckConstraints && expression.Constraint.NoCheck && expression.Constraint.Enabled)
            {
                // Firebird never validates existing rows when adding a CHECK constraint.
                return GenerateCreateCheckConstraint(expression.Constraint);
            }

            return base.Generate(expression);
        }

        /// <inheritdoc />
        protected override string GenerateCreateCheckConstraint(CheckConstraintDefinition constraint)
        {
            return base.GenerateCreateCheckConstraint(TruncateCheckConstraintNames(constraint));
        }

        /// <inheritdoc />
        protected override string GenerateDeleteCheckConstraint(CheckConstraintDefinition constraint)
        {
            return base.GenerateDeleteCheckConstraint(TruncateCheckConstraintNames(constraint));
        }

        private CheckConstraintDefinition TruncateCheckConstraintNames(CheckConstraintDefinition constraint)
        {
            var definition = constraint.Clone();
            definition.TableName = Truncator.Truncate(definition.TableName);
            definition.ConstraintName = FBOptions.PackKeyNames ? Truncator.Pack(definition.ConstraintName) : Truncator.Truncate(definition.ConstraintName);
            return definition;
        }

        /// <inheritdoc />
        public override string Generate(CreateForeignKeyExpression expression)
        {
            Truncator.Truncate(expression);
            return base.Generate(expression);
        }

        /// <inheritdoc />
        public override string GenerateForeignKeyName(ForeignKeyDefinition foreignKey)
        {
            Truncator.Truncate(foreignKey);
            return Truncator.Truncate(base.GenerateForeignKeyName(foreignKey));
        }

        /// <inheritdoc />
        public override string Generate(DeleteForeignKeyExpression expression)
        {
            Truncator.Truncate(expression);
            return base.Generate(expression);
        }

        /// <inheritdoc />
        public override string Generate(InsertDataExpression expression)
        {
            Truncator.Truncate(expression);
            return base.Generate(expression);
        }

        /// <inheritdoc />
        public override string Generate(UpdateDataExpression expression)
        {
            Truncator.Truncate(expression);
            return base.Generate(expression);
        }

        /// <inheritdoc />
        public override string Generate(DeleteDataExpression expression)
        {
            Truncator.Truncate(expression);
            return base.Generate(expression);
        }

        /// <summary>
        /// Generates SQL to set or drop the nullable constraint for Firebird pre-3.0.
        /// </summary>
        /// <param name="tableName">The table name.</param>
        /// <param name="column">The column definition.</param>
        /// <returns>The SQL statement.</returns>
        public virtual string GenerateSetNullPre3(string tableName, ColumnDefinition column)
        {
            Truncator.Truncate(column);
            return FormatStatement(AlterColumnSetNullablePre3,
                !column.IsNullable.HasValue || !column.IsNullable.Value ? "1" : "NULL",
                Quoter.QuoteValue(tableName),
                Quoter.QuoteValue(column.Name)
                );
        }

        /// <summary>
        /// Generates SQL to set or drop the nullable constraint for Firebird 3.0+.
        /// </summary>
        /// <param name="tableName">The table name.</param>
        /// <param name="column">The column definition.</param>
        /// <returns>The SQL statement.</returns>
        public virtual string GenerateSetNull3(string tableName, ColumnDefinition column)
        {
            Truncator.Truncate(column);
            // Firebird 3+ has only SET NOT NULL and DROP NOT NULL; there is no SET NULL.
            var dropSet = column.IsNullable == false ? "SET" : "DROP";
            return FormatStatement(AlterColumnSetNullable3,
                Quoter.QuoteTableName(tableName),
                Quoter.QuoteColumnName(column.Name),
                dropSet,
                "NOT NULL"
            );
        }

        /// <summary>
        /// Generates SQL to alter a column's type.
        /// </summary>
        /// <param name="tableName">The table name.</param>
        /// <param name="column">The column definition.</param>
        /// <returns>The SQL statement.</returns>
        public virtual string GenerateSetType(string tableName, ColumnDefinition column)
        {
            Truncator.Truncate(column);
            return FormatStatement(AlterColumnSetType,
                Quoter.QuoteTableName(tableName),
                Quoter.QuoteColumnName(column.Name),
                ((FirebirdColumn)Column).GenerateForTypeAlter(column)
                );
        }

        /// <summary>
        /// Checks if two column definitions have matching types.
        /// </summary>
        /// <param name="col1">First column definition.</param>
        /// <param name="col2">Second column definition.</param>
        /// <returns>True if types match; otherwise, false.</returns>
        public static bool ColumnTypesMatch(ColumnDefinition col1, ColumnDefinition col2)
        {
            var options = new FirebirdOptions();
            FirebirdColumn column = new FirebirdColumn(options, new FirebirdQuoter(options.ForceQuote));
            string colDef1 = column.GenerateForTypeAlter(col1);
            string colDef2 = column.GenerateForTypeAlter(col2);
            return colDef1 == colDef2;
        }

        /// <summary>
        /// Checks if two column definitions have matching default values.
        /// </summary>
        /// <param name="col1">First column definition.</param>
        /// <param name="col2">Second column definition.</param>
        /// <returns>True if default values match; otherwise, false.</returns>
        public static bool DefaultValuesMatch(ColumnDefinition col1, ColumnDefinition col2)
        {
            if (col1.DefaultValue is ColumnDefinition.UndefinedDefaultValue && col2.DefaultValue is ColumnDefinition.UndefinedDefaultValue)
                return true;
            if (col1.DefaultValue is ColumnDefinition.UndefinedDefaultValue || col2.DefaultValue is ColumnDefinition.UndefinedDefaultValue)
                return true;
            var options = new FirebirdOptions();
            FirebirdColumn column = new FirebirdColumn(options, new FirebirdQuoter(options.ForceQuote));
            string col1Value = column.GenerateForDefaultAlter(col1);
            string col2Value = column.GenerateForDefaultAlter(col2);
            return col1Value != col2Value;
        }
    }
}
