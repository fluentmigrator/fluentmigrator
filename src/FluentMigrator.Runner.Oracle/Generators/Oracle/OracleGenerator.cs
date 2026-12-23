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

using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

using FluentMigrator.Expressions;
using FluentMigrator.Model;
using FluentMigrator.Runner.Generators.Generic;
using FluentMigrator.Runner.Helpers;

using JetBrains.Annotations;

using Microsoft.Extensions.Options;

namespace FluentMigrator.Runner.Generators.Oracle
{
    /// <summary>
    /// The Oracle SQL generator for FluentMigrator.
    /// </summary>
    public class OracleGenerator : GenericGenerator, IOracleGenerator, ICreateTableIfNotExistsGenerator, ITransactionScriptGenerator, ITransactionalDdlSupport
    {
        /// <inheritdoc />
        public OracleGenerator()
            : this(false)
        {
        }

        /// <inheritdoc />
        public OracleGenerator(bool useQuotedIdentifiers)
            : this(GetQuoter(useQuotedIdentifiers))
        {
        }

        /// <inheritdoc />
        public OracleGenerator(
            [NotNull] OracleQuoterBase quoter)
            : this(quoter, new OptionsWrapper<GeneratorOptions>(new GeneratorOptions()))
        {
        }

        /// <inheritdoc />
        public OracleGenerator(
            [NotNull] OracleQuoterBase quoter,
            [NotNull] IOptions<GeneratorOptions> generatorOptions)
            : base(new OracleColumn(quoter), quoter, new OracleDescriptionGenerator(quoter), generatorOptions)
        {
        }

        /// <inheritdoc />
        public OracleGenerator(
            [NotNull] IColumn column,
            [NotNull] OracleQuoterBase quoter,
            [NotNull] IOptions<GeneratorOptions> generatorOptions)
            : base(column, quoter, new OracleDescriptionGenerator(quoter), generatorOptions)
        {
        }

        /// <inheritdoc />
        protected OracleGenerator(
            [NotNull] IColumn column,
            [NotNull] OracleQuoterBase quoter,
            [NotNull] IDescriptionGenerator descriptionGenerator,
            [NotNull] IOptions<GeneratorOptions> generatorOptions)
            : base(column, quoter, descriptionGenerator, generatorOptions)
        {
        }

        /// <summary>
        /// Gets the appropriate quoter based on identifier quoting preference.
        /// </summary>
        /// <param name="useQuotedIdentifiers">Whether to use quoted identifiers.</param>
        /// <returns>The <see cref="OracleQuoterBase"/> instance.</returns>
        protected static OracleQuoterBase GetQuoter(bool useQuotedIdentifiers)
        {
            return useQuotedIdentifiers ? new OracleQuoterQuotedIdentifier() : new OracleQuoter();
        }

        /// <inheritdoc />
        public override string Generate(DeleteTableExpression expression)
        {
            if (expression.IfExists)
            {
                return CompatibilityMode.HandleCompatibility("If Exists logic is not supported");
            }

            return FormatStatement(DropTable, ExpandTableName(Quoter.QuoteTableName(expression.SchemaName), Quoter.QuoteTableName(expression.TableName)));
        }

        /// <inheritdoc />
        public override string Generate(CreateSequenceExpression expression)
        {
            var result = new StringBuilder("CREATE SEQUENCE ");
            var seq = expression.Sequence;
            if (string.IsNullOrEmpty(seq.SchemaName))
            {
                result.Append(Quoter.QuoteSequenceName(seq.Name));
            }
            else
            {
                result.AppendFormat("{0}", Quoter.QuoteSequenceName(seq.Name, seq.SchemaName));
            }

            if (seq.Increment.HasValue)
            {
                result.AppendFormat(CultureInfo.InvariantCulture, " INCREMENT BY {0}", seq.Increment);
            }

            if (seq.MinValue.HasValue)
            {
                result.AppendFormat(CultureInfo.InvariantCulture, " MINVALUE {0}", seq.MinValue);
            }

            if (seq.MaxValue.HasValue)
            {
                result.AppendFormat(CultureInfo.InvariantCulture, " MAXVALUE {0}", seq.MaxValue);
            }

            if (seq.StartWith.HasValue)
            {
                result.AppendFormat(CultureInfo.InvariantCulture, " START WITH {0}", seq.StartWith);
            }

            const long MINIMUM_CACHE_VALUE = 2;
            if (seq.Cache.HasValue)
            {
                if (seq.Cache.Value < MINIMUM_CACHE_VALUE)
                {
                    return CompatibilityMode.HandleCompatibility("Oracle does not support Cache value equal to 1; if you intended to disable caching, set Cache to null. For information on Oracle limitations, see: https://docs.oracle.com/en/database/oracle/oracle-database/18/sqlrf/CREATE-SEQUENCE.html#GUID-E9C78A8C-615A-4757-B2A8-5E6EFB130571__GUID-7E390BE1-2F6C-4E5A-9D5C-5A2567D636FB");
                }
                result.AppendFormat(CultureInfo.InvariantCulture, " CACHE {0}", seq.Cache);
            }
            else
            {
                result.Append(" NOCACHE");
            }

            if (seq.Cycle)
            {
                result.Append(" CYCLE");
            }

            AppendSqlStatementEndToken(result);

            return result.ToString();
        }

        /// <inheritdoc />
        public override string AddColumn => "ALTER TABLE {0} ADD {1}";

        /// <inheritdoc />
        public override string AlterColumn => "ALTER TABLE {0} MODIFY {1}";

        /// <inheritdoc />
        public override string RenameTable => "ALTER TABLE {0} RENAME TO {1}";

        /// <inheritdoc />
        public override string InsertData => "INTO {0} ({1}) VALUES ({2})";

        /// <summary>
        /// Expands the table name to include the schema if present.
        /// </summary>
        /// <param name="schema">The schema name.</param>
        /// <param name="table">The table name.</param>
        /// <returns>The expanded table name.</returns>
        private static string ExpandTableName(string schema, string table)
        {
            return string.IsNullOrEmpty(schema) ? table : string.Concat(schema, ".", table);
        }

        /// <summary>
        /// Wraps a statement in an EXECUTE IMMEDIATE block.
        /// </summary>
        /// <param name="statement">The SQL statement.</param>
        /// <returns>The wrapped statement.</returns>
        private string WrapStatementInExecuteImmediateBlock(string statement)
        {
            if (string.IsNullOrEmpty(statement))
            {
                return string.Empty;
            }

            // Dynamic SQL must not carry the statement end token, otherwise Oracle raises ORA-00922/ORA-00911
            statement = statement.TrimEnd();
            if (statement.EndsWith(";"))
            {
                statement = statement.Substring(0, statement.Length - 1);
            }

            return FormatStatement("EXECUTE IMMEDIATE '{0}'", FormatHelper.FormatSqlEscape(statement));
        }

        /// <summary>
        /// Wraps SQL in a BEGIN...END block.
        /// </summary>
        /// <param name="sql">The SQL statement.</param>
        /// <returns>The wrapped SQL.</returns>
        private string WrapInBlock(string sql)
        {
            if (string.IsNullOrEmpty(sql))
            {
                return string.Empty;
            }

            return FormatStatement("BEGIN {0} END", sql);
        }

        /// <summary>
        /// Generates the CREATE TABLE statement for Oracle.
        /// </summary>
        /// <param name="expression">The create table expression.</param>
        /// <returns>The SQL statement.</returns>
        private string InnerGenerate(CreateTableExpression expression)
        {
            var tableName = Quoter.QuoteTableName(expression.TableName);
            var schemaName = Quoter.QuoteSchemaName(expression.SchemaName);

            return FormatStatement("CREATE TABLE {0} ({1})", ExpandTableName(schemaName, tableName), GenerateTableDefinitions(expression, tableName));
        }

        /// <inheritdoc />
        public override string GeneratorId => GeneratorIdConstants.Oracle;

        /// <inheritdoc />
        public override List<string> GeneratorIdAliases => new List<string> { GeneratorIdConstants.Oracle };

        /// <inheritdoc />
        public override string Generate(CreateTableExpression expression)
        {
            if (expression.Columns.Any(x => x.ExpressionStored))
            {
                CompatibilityMode.HandleCompatibility("Stored computed columns are not supported");
            }
            var descriptionStatements = DescriptionGenerator.GenerateDescriptionStatements(expression);
            var statements = descriptionStatements as string[] ?? descriptionStatements.ToArray();

            if (expression.IfNotExists)
            {
                return GenerateCreateTableIfNotExists(expression, statements);
            }

            if (!statements.Any())
            {
                return InnerGenerate(expression);
            }

            var wrappedCreateTableStatement = WrapStatementInExecuteImmediateBlock(InnerGenerate(expression));
            var createTableWithDescriptionsBuilder = new StringBuilder(wrappedCreateTableStatement);

            foreach (var descriptionStatement in statements)
            {
                if (!string.IsNullOrEmpty(descriptionStatement))
                {
                    var wrappedStatement = WrapStatementInExecuteImmediateBlock(descriptionStatement);
                    createTableWithDescriptionsBuilder.Append(wrappedStatement);
                }
            }

            return WrapInBlock(createTableWithDescriptionsBuilder.ToString());
        }

        /// <inheritdoc />
        public virtual bool GeneratesWithTable(CreateTableExpression expression, IMigrationExpression expressionForNewTable) =>
            IsIndexOrForeignKey(expressionForNewTable);

        /// <summary>
        /// Oracle has no <c>CREATE TABLE IF NOT EXISTS</c> before 23ai. The statement, the table's descriptions and its <see cref="CreateTableExpression.ExpressionsForNewTable"/> run as
        /// dynamic SQL in a PL/SQL block, once, when the data dictionary has no table of the name the
        /// <c>CREATE TABLE</c> would store (see <see cref="ToStoredName"/>).
        /// </summary>
        /// <remarks>
        /// <para>
        /// The names are compared exactly. <c>USERS</c> and <c>"Users"</c> are different tables, so a case-insensitive
        /// check, as in <c>OracleProcessorBase.TableExists</c>, would skip the <c>CREATE TABLE</c> for one when the
        /// other exists, and the migration would be recorded without the table.
        /// </para>
        /// <para>
        /// A table without a schema is created in the session's current schema, which <c>ALTER SESSION SET
        /// CURRENT_SCHEMA</c> can make another than the login's. So the guard looks in that schema, not in
        /// <c>USER_TABLES</c>, which lists the login's tables: otherwise an existing table there would be created again
        /// (ORA-00955), and a table of the same name owned by the login would skip the <c>CREATE TABLE</c>.
        /// </para>
        /// <para>
        /// The block has no <c>DECLARE</c>: the loop over a query that returns one row or none needs no variable, and
        /// a <c>DECLARE ... BEGIN</c> would be split into two blocks by <c>OracleSqlParser</c>, which runs scripts.
        /// </para>
        /// </remarks>
        private string GenerateCreateTableIfNotExists(CreateTableExpression expression, IEnumerable<string> descriptionStatements)
        {
            var tableName = FormatHelper.FormatSqlEscape(ToStoredName(expression.TableName));
            var owner = string.IsNullOrEmpty(expression.SchemaName)
                ? "SYS_CONTEXT('USERENV', 'CURRENT_SCHEMA')"
                : $"'{FormatHelper.FormatSqlEscape(ToStoredName(expression.SchemaName))}'";
            var catalogQuery = $"SELECT 1 FROM ALL_TABLES WHERE OWNER = {owner} AND TABLE_NAME = '{tableName}'";

            var builder = new StringBuilder();
            builder.AppendLine("BEGIN");
            builder.AppendLine($"FOR missing_table IN (SELECT 1 FROM DUAL WHERE NOT EXISTS ({catalogQuery})) LOOP");
            builder.AppendLine(WrapStatementInExecuteImmediateBlock(InnerGenerate(expression)));
            foreach (var descriptionStatement in descriptionStatements.Where(s => !string.IsNullOrEmpty(s)))
            {
                builder.AppendLine(WrapStatementInExecuteImmediateBlock(descriptionStatement));
            }

            foreach (var statement in GenerateExpressionsForNewTable(expression, e => GeneratesWithTable(expression, e)))
            {
                builder.AppendLine(WrapStatementInExecuteImmediateBlock(statement));
            }

            builder.AppendLine("END LOOP;");
            builder.Append("END");
            AppendSqlStatementEndToken(builder);
            return builder.ToString();
        }

        /// <summary>
        /// The name as the data dictionary stores it: a name the quoter quotes (because it is quoted already, isn't a
        /// valid unquoted identifier or is a keyword, or because the quoter quotes every name) as written, and any
        /// other name in upper case.
        /// </summary>
        private string ToStoredName(string name)
        {
            if (Quoter.IsQuoted(name))
            {
                return Quoter.UnQuote(name);
            }

            return Quoter.IsQuoted(Quoter.Quote(name)) ? name : name.ToUpperInvariant();
        }

        /// <inheritdoc />
        public override string Generate(AlterTableExpression expression)
        {
            var descriptionStatement = DescriptionGenerator.GenerateDescriptionStatement(expression);

            if (string.IsNullOrEmpty(descriptionStatement))
            {
                return base.Generate(expression);
            }

            // Ended like every other statement, so a script can hold it. Inside EXECUTE IMMEDIATE, where the
            // description generator's statements usually go, there is no ';'.
            return descriptionStatement + ";";
        }

        /// <inheritdoc />
        public override string Generate(CreateColumnExpression expression)
        {
            if (expression.Column.ExpressionStored)
            {
                CompatibilityMode.HandleCompatibility("Stored computed columns are not supported");
            }
            var descriptionStatement = DescriptionGenerator.GenerateDescriptionStatement(expression);

            if (string.IsNullOrEmpty(descriptionStatement))
                return base.Generate(expression);

            var wrappedCreateColumnStatement = WrapStatementInExecuteImmediateBlock(base.Generate(expression));

            var createColumnWithDescriptionBuilder = new StringBuilder(wrappedCreateColumnStatement);
            createColumnWithDescriptionBuilder.Append(WrapStatementInExecuteImmediateBlock(descriptionStatement));

            return WrapInBlock(createColumnWithDescriptionBuilder.ToString());
        }

        /// <inheritdoc />
        public override string Generate(AlterColumnExpression expression)
        {
            if (expression.Column.ExpressionStored)
            {
                CompatibilityMode.HandleCompatibility("Stored computed columns are not supported");
            }
            var descriptionStatement = DescriptionGenerator.GenerateDescriptionStatement(expression);

            // A block when the alter sets the nullability, which can hold the description statement as it is
            var setsNullability = expression.Column.IsNullable.HasValue;
            var alterColumnStatement = setsNullability
                ? GenerateAlterColumnIgnoringSameNullability(expression)
                : base.Generate(expression);

            if (string.IsNullOrEmpty(descriptionStatement))
                return alterColumnStatement;

            var alterColumnWithDescriptionBuilder = new StringBuilder(
                setsNullability ? alterColumnStatement : WrapStatementInExecuteImmediateBlock(alterColumnStatement));
            alterColumnWithDescriptionBuilder.Append(WrapStatementInExecuteImmediateBlock(descriptionStatement));

            return WrapInBlock(alterColumnWithDescriptionBuilder.ToString());
        }

        /// <summary>
        /// Generates a <c>MODIFY</c> that sets the column's nullability, and that still applies the rest of
        /// the column definition when the column already has that nullability.
        /// </summary>
        /// <remarks>
        /// Oracle rejects a <c>MODIFY</c> that restates the current nullability (ORA-01451 for <c>NULL</c>,
        /// ORA-01442 for <c>NOT NULL</c>), and with it the rest of the statement, such as a new type. As the
        /// current nullability isn't known without a connection, the statement runs in a block that runs it
        /// again without the nullability clause when Oracle raises one of these errors.
        /// ORA-01451 is also raised for a column that can't be made nullable, such as a primary key column,
        /// so that error is raised again unless the column is nullable already.
        /// </remarks>
        /// <param name="expression">The alter column expression, which sets the nullability.</param>
        /// <returns>The PL/SQL block.</returns>
        private string GenerateAlterColumnIgnoringSameNullability(AlterColumnExpression expression)
        {
            var alterColumnStatement = base.Generate(expression);

            // Empty when the expression isn't supported and the compatibility mode is loose
            if (string.IsNullOrEmpty(alterColumnStatement))
                return alterColumnStatement;

            var withoutNullability = new AlterColumnExpression
            {
                SchemaName = expression.SchemaName,
                TableName = expression.TableName,
                IfExists = expression.IfExists,
                Column = (ColumnDefinition)expression.Column.Clone(),
            };
            withoutNullability.Column.IsNullable = null;

            var alterWithoutNullabilityStatement = WrapStatementInExecuteImmediateBlock(base.Generate(withoutNullability));

            if (expression.Column.IsNullable == false)
            {
                // ORA-01442 only means that the column is NOT NULL already
                return FormatStatement(
                    "BEGIN {0} EXCEPTION WHEN OTHERS THEN IF SQLCODE = -1442 THEN {1} ELSE RAISE; END IF; END",
                    WrapStatementInExecuteImmediateBlock(alterColumnStatement),
                    alterWithoutNullabilityStatement);
            }

            // A loop instead of a variable, as OracleSqlParser doesn't split a block that starts with DECLARE
            return FormatStatement(
                "BEGIN {0} EXCEPTION WHEN OTHERS THEN IF SQLCODE = -1451 THEN FOR not_nullable IN ({1}) LOOP RAISE; END LOOP; {2} ELSE RAISE; END IF; END",
                WrapStatementInExecuteImmediateBlock(alterColumnStatement),
                GenerateSelectNotNullableColumn(expression),
                alterWithoutNullabilityStatement);
        }

        /// <summary>
        /// Generates a query that returns a row when the column of the expression is <c>NOT NULL</c>.
        /// </summary>
        /// <remarks>
        /// The names are looked up as the guard of <see cref="GenerateCreateTableIfNotExists"/> looks up the table:
        /// stored as the quoter writes them, and in the session's current schema when the expression has none.
        /// </remarks>
        /// <param name="expression">The alter column expression.</param>
        /// <returns>The query.</returns>
        private string GenerateSelectNotNullableColumn(AlterColumnExpression expression)
        {
            var owner = string.IsNullOrEmpty(expression.SchemaName)
                ? "SYS_CONTEXT('USERENV', 'CURRENT_SCHEMA')"
                : $"'{FormatHelper.FormatSqlEscape(ToStoredName(expression.SchemaName))}'";
            var tableName = FormatHelper.FormatSqlEscape(ToStoredName(expression.TableName));
            var columnName = FormatHelper.FormatSqlEscape(ToStoredName(expression.Column.Name));

            return $"SELECT 1 FROM ALL_TAB_COLUMNS WHERE OWNER = {owner} AND TABLE_NAME = '{tableName}' AND COLUMN_NAME = '{columnName}' AND NULLABLE = 'N'";
        }

        /// <inheritdoc />
        /// <remarks>Oracle's unique-index NULL handling is mixed: keys whose indexed columns are all NULL are not indexed at all, while composite keys with only some NULL columns treat those NULLs as equal. Neither portable semantics can be promised.</remarks>
        protected override bool IsUniqueIndexNullsDistinctSupported(bool nullsDistinct) => false;

        /// <inheritdoc />
        public override string Generate(CreateIndexExpression expression)
        {
            ValidateUniqueIndexNullsDistinct(expression);

            var indexColumns = new string[expression.Index.Columns.Count];

            for (var i = 0; i < expression.Index.Columns.Count; i++)
            {
                var columnDef = expression.Index.Columns.ElementAt(i);

                var direction = columnDef.Direction == Direction.Ascending ? "ASC" : "DESC";
                indexColumns[i] = $"{Quoter.QuoteColumnName(columnDef.Name)} {direction}";
            }

            return FormatStatement(CreateIndex
                , GetUniqueString(expression)
                , GetClusterTypeString(expression)
                , Quoter.QuoteIndexName(expression.Index.Name, expression.Index.SchemaName)
                , Quoter.QuoteTableName(expression.Index.TableName, expression.Index.SchemaName)
                , string.Join(", ", indexColumns));
        }

        /// <inheritdoc />
        public override string Generate(InsertDataExpression expression)
        {
            var columnNames = new List<string>();
            var columnValues = new List<string>();
            var insertStrings = new List<string>();

            foreach (InsertionDataDefinition row in expression.Rows)
            {
                columnNames.Clear();
                columnValues.Clear();
                foreach (KeyValuePair<string, object> item in row)
                {
                    columnNames.Add(Quoter.QuoteColumnName(item.Key));
                    columnValues.Add(Quoter.QuoteValue(item.Value));
                }

                string columns = string.Join(", ", columnNames.ToArray());
                string values = string.Join(", ", columnValues.ToArray());
                insertStrings.Add(string.Format(InsertData, ExpandTableName(Quoter.QuoteSchemaName(expression.SchemaName), Quoter.QuoteTableName(expression.TableName)), columns, values));
            }

            return FormatStatement("INSERT ALL {0} SELECT 1 FROM DUAL", string.Join(" ", insertStrings.ToArray()));
        }

        /// <inheritdoc />
        public override string Generate(CreateCheckConstraintExpression expression)
        {
            var constraint = expression.Constraint;
            var state = (constraint.Enabled, constraint.NoCheck) switch
            {
                (false, _) => " DISABLE",
                (true, true) => " ENABLE NOVALIDATE",
                _ => string.Empty,
            };

            return FormatStatement(
                "ALTER TABLE {0} ADD CONSTRAINT {1} CHECK ({2}){3}",
                Quoter.QuoteTableName(constraint.TableName, constraint.SchemaName),
                Quoter.QuoteConstraintName(constraint.ConstraintName),
                constraint.Condition,
                state);
        }

        /// <inheritdoc />
        public override string Generate(AlterCheckConstraintExpression expression)
        {
            var constraint = expression.Constraint;
            var state = expression.Action switch
            {
                CheckConstraintAction.Enable => constraint.NoCheck ? "ENABLE NOVALIDATE" : "ENABLE VALIDATE",
                CheckConstraintAction.Disable => "DISABLE",
                _ => null,
            };

            return state == null
                ? base.Generate(expression)
                : FormatStatement(
                    "ALTER TABLE {0} MODIFY CONSTRAINT {1} {2}",
                    Quoter.QuoteTableName(constraint.TableName, constraint.SchemaName),
                    Quoter.QuoteConstraintName(constraint.ConstraintName),
                    state);
        }

        /// <inheritdoc />
        protected override IReadOnlyList<string> FormatCheckConstraintReplacement(string deleteSql, string createSql)
        {
            var block = WrapInBlock($"{WrapStatementInExecuteImmediateBlock(deleteSql)} {WrapStatementInExecuteImmediateBlock(createSql)}");
            return new[] { block };
        }

        /// <inheritdoc />
        public override string Generate(AlterDefaultConstraintExpression expression)
        {
            return FormatStatement(AlterColumn, Quoter.QuoteTableName(expression.TableName, expression.SchemaName), Column.Generate(new ColumnDefinition
            {
                ModificationType = ColumnModificationType.Alter,
                Name = expression.ColumnName,
                DefaultValue = expression.DefaultValue
            }));
        }

        /// <inheritdoc />
        public override string Generate(DeleteDefaultConstraintExpression expression)
        {
            return Generate(new AlterDefaultConstraintExpression
            {
                SchemaName = expression.SchemaName,
                TableName = expression.TableName,
                ColumnName = expression.ColumnName,
                DefaultValue = null
            });
        }

        /// <inheritdoc />
        public override string Generate(DeleteIndexExpression expression)
        {
            var quotedSchema = Quoter.QuoteSchemaName(expression.Index.SchemaName);
            var quotedIndex = Quoter.QuoteIndexName(expression.Index.Name);
            var indexName = string.IsNullOrEmpty(quotedSchema) ? quotedIndex : $"{quotedSchema}.{quotedIndex}";
            return FormatStatement("DROP INDEX {0}", indexName);
        }

        /// <inheritdoc />
        public virtual TransactionalDdl TransactionalDdl => TransactionalDdl.No;

        /// <inheritdoc />
        public virtual string StopOnErrorAdvice => "In SQL*Plus, start the script with WHENEVER SQLERROR EXIT FAILURE ROLLBACK, so that it stops at the first error and returns a failure status.";

        /// <inheritdoc />
        public virtual string GenerateScriptPrologue() => null;

        /// <inheritdoc />
        public virtual string GenerateBeginTransaction() => null;

        /// <inheritdoc />
        public virtual string GenerateCommitTransaction() => "COMMIT;";

        /// <inheritdoc />
        public virtual string GenerateRollbackTransaction() => "ROLLBACK;";
    }
}
