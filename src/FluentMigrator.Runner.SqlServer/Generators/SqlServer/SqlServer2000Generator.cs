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
using System.Text;

using FluentMigrator.Expressions;
using FluentMigrator.Generation;
using FluentMigrator.Model;
using FluentMigrator.Runner.Generators;
using FluentMigrator.Runner.Generators.Generic;
using FluentMigrator.Runner.Helpers;
using FluentMigrator.SqlServer;

using JetBrains.Annotations;

using Microsoft.Extensions.Options;

namespace FluentMigrator.Runner.Generators.SqlServer
{
    /// <summary>
    /// The SQL Server 2000 SQL generator for FluentMigrator.
    /// </summary>
    public class SqlServer2000Generator : GenericGenerator, ICreateTableIfNotExistsGenerator, ITransactionalDdlSupport
    {
        /// <inheritdoc />
        public SqlServer2000Generator()
            : this(new SqlServer2000Quoter())
        {
        }

        /// <inheritdoc />
        public SqlServer2000Generator(
            [NotNull] SqlServer2000Quoter quoter)
            : this(quoter, new OptionsWrapper<GeneratorOptions>(new GeneratorOptions()))
        {
        }

        /// <inheritdoc />
        public SqlServer2000Generator(
            [NotNull] SqlServer2000Quoter quoter,
            [NotNull] IOptions<GeneratorOptions> generatorOptions)
            : this(new SqlServer2000Column(new SqlServer2000TypeMap(), quoter), quoter, new EmptyDescriptionGenerator(), generatorOptions)
        {
        }

        /// <inheritdoc />
        protected SqlServer2000Generator(
            [NotNull] IColumn column,
            [NotNull] IQuoter quoter,
            [NotNull] IDescriptionGenerator descriptionGenerator,
            [NotNull] IOptions<GeneratorOptions> generatorOptions)
            : base(column, quoter, descriptionGenerator, generatorOptions)
        {
        }

        /// <inheritdoc />
        public override string DropTableIfExists => "IF OBJECT_ID('{0}') IS NOT NULL DROP TABLE {0}";

        /// <inheritdoc />
        public override string RenameTable => "sp_rename {0}, {1}";

        /// <inheritdoc />
        public override string RenameColumn => "sp_rename {0}, {1}";

        /// <inheritdoc />
        public override string DropIndex => "DROP INDEX {1}.{0}";

        /// <inheritdoc />
        public override string AddColumn => "ALTER TABLE {0} ADD {1}";

        /// <summary>
        /// Gets the SQL for identity insert.
        /// </summary>
        public virtual string IdentityInsert => "SET IDENTITY_INSERT {0} {1}";

        /// <inheritdoc />
        public override string CreateConstraint => "ALTER TABLE {0} ADD CONSTRAINT {1} {2}{3} ({4})";

        /// <inheritdoc />
        /// <remarks>
        /// SQL Server has no <c>CREATE TABLE IF NOT EXISTS</c>. With <see cref="CreateTableExpression.IfNotExists"/>, the
        /// statement, and the statements that belong to the new table (see
        /// <see cref="GenerateStatementsForNewTable"/>), run in one batch guarded by <see cref="GetTableIsMissingCondition"/>.
        /// </remarks>
        public override string Generate(CreateTableExpression expression)
        {
            if (!expression.IfNotExists)
            {
                return base.Generate(expression);
            }

            var createTable = base.Generate(CopyWithoutIfNotExists(expression));
            if (string.IsNullOrEmpty(createTable))
            {
                return createTable;
            }

            // A temporary table (#Name or ##Name) is in tempdb, whatever the schema, so OBJECT_ID in the current database
            // never finds it.
            var condition = Quoter.UnQuote(expression.TableName).StartsWith("#", StringComparison.Ordinal)
                ? GetTemporaryTableIsMissingCondition(Quoter.Quote(expression.TableName))
                : GetTableIsMissingCondition(Quoter.QuoteTableName(expression.TableName, expression.SchemaName));

            var builder = new StringBuilder();
            builder.Append("IF ").AppendLine(condition);
            builder.AppendLine("BEGIN");
            builder.AppendLine(createTable);
            foreach (var statement in GenerateStatementsForNewTable(expression).Where(s => !string.IsNullOrEmpty(s)))
            {
                builder.AppendLine(statement);
            }

            foreach (var statement in GenerateExpressionsForNewTable(expression, e => GeneratesWithTable(expression, e)))
            {
                builder.AppendLine(statement);
            }

            builder.Append("END");
            AppendSqlStatementEndToken(builder);
            return builder.ToString();
        }

        /// <inheritdoc />
        public virtual bool GeneratesWithTable(CreateTableExpression expression, IMigrationExpression expressionForNewTable) =>
            IsIndexOrForeignKey(expressionForNewTable);

        /// <summary>
        /// The condition, for an <c>IF</c>, that no user table has the given name.
        /// </summary>
        /// <param name="quotedTableName">The table name as the quoter writes it, with its schema.</param>
        protected virtual string GetTableIsMissingCondition(string quotedTableName)
        {
            return $"NOT EXISTS (SELECT 1 FROM dbo.sysobjects WHERE id = OBJECT_ID(N'{FormatHelper.FormatSqlEscape(quotedTableName)}') AND OBJECTPROPERTY(id, N'IsUserTable') = 1)";
        }

        /// <summary>
        /// The condition, for an <c>IF</c>, that the session has no temporary table of the given name. Temporary tables
        /// are in <c>tempdb</c>, and <c>OBJECT_ID(N'tempdb..#Name')</c> finds the one this session sees.
        /// </summary>
        /// <param name="quotedTableName">The table name as the quoter writes it, without a schema.</param>
        protected virtual string GetTemporaryTableIsMissingCondition(string quotedTableName)
        {
            return $"OBJECT_ID(N'tempdb..{FormatHelper.FormatSqlEscape(quotedTableName)}') IS NULL";
        }

        /// <summary>
        /// Statements that run after <c>CREATE TABLE</c>, and only when it does, such as the descriptions.
        /// </summary>
        protected virtual IEnumerable<string> GenerateStatementsForNewTable(CreateTableExpression expression)
        {
            return Enumerable.Empty<string>();
        }

        private static CreateTableExpression CopyWithoutIfNotExists(CreateTableExpression expression)
        {
            var copy = new CreateTableExpression
            {
                SchemaName = expression.SchemaName,
                TableName = expression.TableName,
                Columns = expression.Columns,
                ForeignKeys = expression.ForeignKeys,
                TableDescription = expression.TableDescription,
            };

            foreach (var feature in expression.AdditionalFeatures)
            {
                copy.AdditionalFeatures[feature.Key] = feature.Value;
            }

            return copy;
        }

        /// <inheritdoc />
        public override string GetClusterTypeString(CreateIndexExpression column)
        {
            return column.Index.IsClustered ? "CLUSTERED " : string.Empty;
        }

        /// <summary>
        /// Gets the constraint clustering string for the constraint expression.
        /// </summary>
        /// <param name="constraint">The constraint expression.</param>
        /// <returns>The clustering string.</returns>
        protected virtual string GetConstraintClusteringString(CreateConstraintExpression constraint)
        {
            object indexType;

            if (!constraint.Constraint.AdditionalFeatures.TryGetValue(
                SqlServerExtensions.ConstraintType, out indexType)) return string.Empty;

            return (indexType.Equals(SqlServerConstraintType.Clustered)) ? " CLUSTERED" : " NONCLUSTERED";
        }

        /// <summary>
        /// Generates the SQL part for creating a constraint.
        /// </summary>
        /// <param name="expression">The constraint expression.</param>
        /// <returns>The SQL string builder.</returns>
        protected StringBuilder GenerateCreateConstraintPart(CreateConstraintExpression expression)
        {
            var constraintType = (expression.Constraint.IsPrimaryKeyConstraint) ? "PRIMARY KEY" : "UNIQUE";

            var constraintClustering = GetConstraintClusteringString(expression);

            string columns = string.Join(", ", expression.Constraint.Columns.Select(x => Quoter.QuoteColumnName(x)).ToArray());

            return new StringBuilder().AppendFormat(
                CreateConstraint,
                Quoter.QuoteTableName(expression.Constraint.TableName, expression.Constraint.SchemaName),
                Quoter.Quote(expression.Constraint.ConstraintName),
                constraintType,
                constraintClustering,
                columns);
        }

        /// <inheritdoc />
        public override string Generate(CreateConstraintExpression expression)
        {
            var statement = GenerateCreateConstraintPart(expression);

            return AppendSqlStatementEndToken(statement).ToString();
        }

        /// <inheritdoc />
        public override string Generate(CreateCheckConstraintExpression expression)
        {
            var constraint = expression.Constraint;
            if (constraint.Enabled && !constraint.NoCheck)
            {
                return base.Generate(expression);
            }

            var table = Quoter.QuoteTableName(constraint.TableName, constraint.SchemaName);
            var name = Quoter.QuoteConstraintName(constraint.ConstraintName);
            var add = FormatStatement("ALTER TABLE {0} WITH NOCHECK ADD CONSTRAINT {1} CHECK ({2})", table, name, constraint.Condition);
            return constraint.Enabled ? add : add + Environment.NewLine + FormatStatement("ALTER TABLE {0} NOCHECK CONSTRAINT {1}", table, name);
        }

        /// <inheritdoc />
        public override string Generate(AlterCheckConstraintExpression expression)
        {
            var constraint = expression.Constraint;
            string operation;
            switch (expression.Action)
            {
                case CheckConstraintAction.Enable:
                    operation = constraint.NoCheck ? "CHECK" : "WITH CHECK CHECK";
                    break;
                case CheckConstraintAction.Disable:
                    operation = "NOCHECK";
                    break;
                default:
                    return base.Generate(expression);
            }

            return FormatStatement("ALTER TABLE {0} {1} CONSTRAINT {2}", Quoter.QuoteTableName(constraint.TableName, constraint.SchemaName),
                operation, Quoter.QuoteConstraintName(constraint.ConstraintName));
        }

        /// <inheritdoc />
        public override string Generate(RenameTableExpression expression)
        {
            var sourceParam = Quoter.QuoteValue(Quoter.QuoteTableName(expression.OldName, expression.SchemaName));
            var destinationParam = Quoter.QuoteValue(expression.NewName);
            return FormatStatement(RenameTable, sourceParam, destinationParam);
        }

        /// <inheritdoc />
        public override string Generate(RenameColumnExpression expression)
        {
            var tableName = Quoter.QuoteTableName(expression.TableName, expression.SchemaName);
            var columnName = Quoter.QuoteColumnName(expression.OldName);
            var sourceParam = Quoter.QuoteValue($"{tableName}.{columnName}");
            var destinationParam = Quoter.QuoteValue(expression.NewName);
            return FormatStatement(RenameColumn, sourceParam, destinationParam);
        }

        /// <inheritdoc />
        public override string Generate(AlterColumnExpression expression)
        {
            if (expression.Column.Expression is null || expression.IfExists)
            {
                return base.Generate(expression);
            }

            var errors = ValidateAdditionalFeatureCompatibility(expression.Column.AdditionalFeatures);
            if (!string.IsNullOrEmpty(errors))
            {
                return errors;
            }

            return GenerateAlterComputedColumn(expression);
        }

        /// <summary>
        /// Drops a computed column and adds it again with the new expression, because <c>ALTER COLUMN</c> can't change one.
        /// </summary>
        /// <remarks>
        /// A column that isn't computed holds values that dropping it would delete, so the statement raises an error instead.
        /// It is a single <c>IF ... ELSE</c>, so a condition can be put in front of it.
        /// </remarks>
        private protected string GenerateAlterComputedColumn(AlterColumnExpression expression)
        {
            CompatibilityMode.HandleCompatibility("SQL Server can't alter a computed column, or make an existing column computed. Delete the column and create it again");

            var tableName = Quoter.QuoteTableName(expression.TableName, expression.SchemaName);
            var columnName = Quoter.QuoteColumnName(expression.Column.Name);
            var tableLiteral = FormatHelper.FormatSqlEscape(tableName);

            var builder = new StringBuilder();
            builder.AppendLine($"IF COLUMNPROPERTY(OBJECT_ID(N'{tableLiteral}'), N'{FormatHelper.FormatSqlEscape(Quoter.UnQuote(expression.Column.Name))}', 'IsComputed') = 1");
            builder.AppendLine("BEGIN");
            builder.AppendLine(FormatStatement(DropColumn, tableName, columnName));
            builder.AppendLine(FormatStatement(AddColumn, tableName, Column.Generate(expression.Column)));
            builder.AppendLine("END");
            builder.AppendLine("ELSE");
            builder.Append(FormatStatement(
                "RAISERROR(N'%s is not a computed column of %s. Delete the column and create it again to make it computed.', 16, 1, N'{0}', N'{1}')",
                FormatHelper.FormatSqlEscape(columnName),
                tableLiteral));
            return builder.ToString();
        }

        /// <inheritdoc />
        public override string GeneratorId => GeneratorIdConstants.SqlServer2000;

        /// <inheritdoc />
        public override List<string> GeneratorIdAliases =>
            [GeneratorIdConstants.SqlServer2000, GeneratorIdConstants.SqlServer];

        /// <inheritdoc />
        public override string Generate(DeleteColumnExpression expression)
        {
            // before we drop a column, we have to drop any default value constraints in SQL Server
            var builder = new StringBuilder();

            foreach (string column in expression.ColumnNames)
            {
                if (expression.ColumnNames.First() != column) builder.AppendLine("GO");
                BuildDelete(expression, column, builder);
            }

            return builder.ToString();
        }

        /// <summary>
        /// Builds the SQL for deleting a column, including dropping default constraints.
        /// </summary>
        /// <param name="expression">The delete column expression.</param>
        /// <param name="columnName">The column name.</param>
        /// <param name="builder">The string builder.</param>
        protected virtual void BuildDelete(DeleteColumnExpression expression, string columnName, StringBuilder builder)
        {
            builder.AppendLine(
                Generate(
                    new DeleteDefaultConstraintExpression
                    {
                        ColumnName = columnName,
                        SchemaName = expression.SchemaName,
                        TableName = expression.TableName
                    }));

            builder.AppendLine();

            builder.AppendLine(FormatStatement("-- now we can finally drop column" + Environment.NewLine + "ALTER TABLE {0} DROP COLUMN {1}",
                                         Quoter.QuoteTableName(expression.TableName, expression.SchemaName),
                                         Quoter.QuoteColumnName(columnName)));
        }

        /// <inheritdoc />
        public override string Generate(AlterDefaultConstraintExpression expression)
        {
            // before we alter a default constraint on a column, we have to drop any default value constraints in SQL Server
            var builder = new StringBuilder();

            builder.AppendLine(Generate(new DeleteDefaultConstraintExpression
                                            {
                                                ColumnName = expression.ColumnName,
                                                SchemaName = expression.SchemaName,
                                                TableName = expression.TableName
                                            }));

            builder.AppendLine();

            builder.AppendFormat("-- create alter table command to create new default constraint as string and run it" + Environment.NewLine +"ALTER TABLE {0} WITH NOCHECK ADD CONSTRAINT {3} DEFAULT({2}) FOR {1}",
                Quoter.QuoteTableName(expression.TableName, expression.SchemaName),
                Quoter.QuoteColumnName(expression.ColumnName),
                SqlServer2000Column.FormatDefaultValue(expression.DefaultValue, Quoter),
                Quoter.QuoteConstraintName(SqlServer2000Column.GetDefaultConstraintName(expression.TableName, expression.ColumnName)));

            AppendSqlStatementEndToken(builder);

            return builder.ToString();
        }

        /// <inheritdoc />
        public override string Generate(InsertDataExpression expression)
        {
            if (IsUsingIdentityInsert(expression))
            {
                return
                    FormatStatement(IdentityInsert, Quoter.QuoteTableName(expression.TableName, expression.SchemaName), "ON") +
                    base.Generate(expression) +
                    FormatStatement(IdentityInsert, Quoter.QuoteTableName(expression.TableName, expression.SchemaName), "OFF");
            }

            return base.Generate(expression);
        }

        /// <summary>
        /// Determines if identity insert is being used for the expression.
        /// </summary>
        /// <param name="expression">The insert data expression.</param>
        /// <returns>True if identity insert is used; otherwise, false.</returns>
        protected static bool IsUsingIdentityInsert(InsertDataExpression expression)
        {
            if (expression.AdditionalFeatures.ContainsKey(SqlServerExtensions.IdentityInsert))
            {
                return (bool)expression.AdditionalFeatures[SqlServerExtensions.IdentityInsert];
            }

            return false;
        }

        /// <inheritdoc />
        public override string Generate(CreateSequenceExpression expression)
        {
            return CompatibilityMode.HandleCompatibility("Sequences are not supported in SqlServer2000");
        }

        /// <inheritdoc />
        public override string Generate(DeleteSequenceExpression expression)
        {
            return CompatibilityMode.HandleCompatibility("Sequences are not supported in SqlServer2000");
        }

        /// <inheritdoc />
        public override string Generate(DeleteDefaultConstraintExpression expression)
        {
            string sql =
                "DECLARE @default sysname, @sql nvarchar(4000);" + Environment.NewLine + Environment.NewLine +
                "-- get name of default constraint" + Environment.NewLine +
                "SELECT @default = name" + Environment.NewLine +
                "FROM sys.default_constraints" + Environment.NewLine +
                "WHERE parent_object_id = object_id('{0}')" + Environment.NewLine +
                "AND type = 'D'" + Environment.NewLine +
                "AND parent_column_id = (" + Environment.NewLine +
                "SELECT column_id" + Environment.NewLine +
                "FROM sys.columns" + Environment.NewLine +
                "WHERE object_id = object_id('{0}')" + Environment.NewLine +
                "AND name = '{1}'" + Environment.NewLine +
                ");" + Environment.NewLine + Environment.NewLine +
                "-- create alter table command to drop constraint as string and run it" + Environment.NewLine +
                "SET @sql = N'ALTER TABLE {0} DROP CONSTRAINT ' + QUOTENAME(@default);" + Environment.NewLine +
                "EXEC sp_executesql @sql;";

            return string.Format(sql, Quoter.QuoteTableName(expression.TableName, expression.SchemaName), expression.ColumnName);
        }

        /// <inheritdoc />
        public override bool IsAdditionalFeatureSupported(string feature)
        {
            return _supportedAdditionalFeatures.Any(x => x == feature);
        }

        private readonly IEnumerable<string> _supportedAdditionalFeatures = new List<string>
        {
            SqlServerExtensions.IdentityInsert,
            SqlServerExtensions.IdentitySeed,
            SqlServerExtensions.IdentityIncrement,
            SqlServerExtensions.ConstraintType
        };

        /// <inheritdoc />
        public virtual TransactionalDdl TransactionalDdl => TransactionalDdl.Yes;

        /// <inheritdoc />
        public override string StopOnErrorAdvice => "Run this script with sqlcmd -b, or with :on error exit in SQLCMD mode, so that it stops at the first error. SET XACT_ABORT ON rolls the open transaction back on an error, but SSMS and sqlcmd without -b go on with the next batch, outside any transaction.";

        /// <inheritdoc />
        public override string GenerateScriptPrologue() => "SET XACT_ABORT ON;";

        /// <inheritdoc />
        public override string GenerateBeginTransaction() => "BEGIN TRANSACTION;";

        /// <inheritdoc />
        public override string GenerateCommitTransaction() => "COMMIT TRANSACTION;";

        /// <inheritdoc />
        public override string GenerateRollbackTransaction() => "ROLLBACK TRANSACTION;";
    }
}
