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

using JetBrains.Annotations;

using Microsoft.Extensions.Options;

namespace FluentMigrator.Runner.Generators.Hana
{
    /// <summary>
    /// The SAP Hana SQL generator for FluentMigrator.
    /// </summary>
    public class HanaGenerator : GenericGenerator, ITransactionScriptGenerator, ITransactionalDdlSupport
    {
        /// <inheritdoc />
        public HanaGenerator()
            : this(new HanaQuoter())
        {
        }

        /// <inheritdoc />
        public HanaGenerator(
            [NotNull] HanaQuoter quoter)
            : this(quoter, new OptionsWrapper<GeneratorOptions>(new GeneratorOptions()))
        {
        }

        /// <inheritdoc />
        public HanaGenerator(
            [NotNull] HanaQuoter quoter,
            [NotNull] IOptions<GeneratorOptions> generatorOptions)
            : base(new HanaColumn(quoter), quoter, new HanaDescriptionGenerator(quoter), generatorOptions)
        {
        }

        /// <inheritdoc />
        public override string Generate(DeleteTableExpression expression)
        {
            if (expression.IfExists)
            {
                return CompatibilityMode.HandleCompatibility("If exists syntax is not supported");
            }
            return base.Generate(expression);
        }

        /// <inheritdoc />
        public override string Generate(CreateSequenceExpression expression)
        {
            var result = new StringBuilder("CREATE SEQUENCE ");
            var seq = expression.Sequence;

            result.Append(Quoter.QuoteSequenceName(seq.Name));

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
                    return CompatibilityMode.HandleCompatibility("Cache size must be greater than 1; if you intended to disable caching, set Cache to null.");
                }
                result.AppendFormat(CultureInfo.InvariantCulture, " CACHE {0}", seq.Cache);
            }
            else
            {
                result.Append(" NO CACHE");
            }

            if (seq.Cycle)
            {
                result.Append(" CYCLE");
            }

            AppendSqlStatementEndToken(result);

            return result.ToString();
        }

        /// <inheritdoc />
        public override string AddColumn => "ALTER TABLE {0} ADD ({1})";
        /// <inheritdoc />
        public override string AlterColumn => "ALTER TABLE {0} ALTER ({1})";
        /// <inheritdoc />
        public override string DropColumn => "ALTER TABLE {0} DROP ({1})";
        /// <inheritdoc />
        public override string RenameColumn => "RENAME COLUMN {0}.{1} TO {2}";

        private string InnerGenerate(CreateTableExpression expression)
        {
            var tableName = Quoter.QuoteTableName(expression.TableName);
            var createTable = expression.IfNotExists ? "CREATE COLUMN TABLE IF NOT EXISTS {0} ({1})" : "CREATE COLUMN TABLE {0} ({1})";
            return FormatStatement(createTable, tableName, GenerateTableDefinitions(expression, tableName));
        }

        /// <inheritdoc />
        public override string GeneratorId => GeneratorIdConstants.Hana;

        /// <inheritdoc />
        public override List<string> GeneratorIdAliases => new List<string> { GeneratorIdConstants.Hana };

        /// <inheritdoc />
        public override string Generate(CreateTableExpression expression)
        {
            var descriptionStatements = DescriptionGenerator.GenerateDescriptionStatements(expression);

            return JoinStatements(new[] { InnerGenerate(expression) }.Concat(descriptionStatements));
        }

        /// <inheritdoc />
        public override string Generate(AlterTableExpression expression)
        {
            var descriptionStatement = DescriptionGenerator.GenerateDescriptionStatement(expression);

            return string.IsNullOrEmpty(descriptionStatement) ? base.Generate(expression) : descriptionStatement;
        }

        /// <inheritdoc />
        public override string Generate(CreateColumnExpression expression)
        {
            var descriptionStatement = DescriptionGenerator.GenerateDescriptionStatement(expression);

            return JoinStatements(new[] { base.Generate(expression), descriptionStatement });
        }

        /// <inheritdoc />
        public override string Generate(AlterColumnExpression expression)
        {
            var descriptionStatement = DescriptionGenerator.GenerateDescriptionStatement(expression);

            return JoinStatements(new[] { base.Generate(expression), descriptionStatement });
        }

        /// <inheritdoc />
        public override string Generate(DeleteConstraintExpression expression)
        {
            if (expression.Constraint.IsPrimaryKeyConstraint)
            {
                return FormatStatement("ALTER TABLE {0} DROP PRIMARY KEY", Quoter.QuoteTableName(expression.Constraint.TableName));
            }

            return base.Generate(expression);
        }

        /// <inheritdoc />
        /// <remarks>
        /// Replacing the condition writes the drop and the add as separate commands (see <see cref="JoinStatements"/>).
        /// Running them in one anonymous block would need DDL in dynamic SQL (<c>EXECUTE IMMEDIATE</c>), which SAP HANA
        /// reports as a "not recommended feature" and can be configured to reject.
        /// </remarks>
        public override string Generate(AlterCheckConstraintExpression expression)
        {
            if (expression.Action != CheckConstraintAction.ChangeCondition)
            {
                return base.Generate(expression);
            }

            return JoinStatements(GenerateCheckConstraintReplacement(expression));
        }

        /// <summary>
        /// The drop and the add that replace a CHECK constraint's condition, one statement each, for
        /// <c>HanaProcessor</c> to run as separate commands.
        /// </summary>
        /// <param name="expression">The expression that changes the condition</param>
        /// <returns>The drop, then the add</returns>
        internal IReadOnlyList<string> GenerateCheckConstraintReplacementCommands(AlterCheckConstraintExpression expression)
        {
            return GenerateCheckConstraintReplacement(expression);
        }

        /// <inheritdoc />
        public override string Generate(AlterDefaultConstraintExpression expression)
        {
            return CompatibilityMode.HandleCompatibility("Default constraints are not supported");
        }

        /// <inheritdoc />
        public override string Generate(DeleteDefaultConstraintExpression expression)
        {
            return CompatibilityMode.HandleCompatibility("Default constraints are not supported");
        }

        /// <inheritdoc />
        /// <remarks>
        /// HANA commits after each DDL statement unless the session sets <c>AUTOCOMMIT DDL OFF</c>, which FluentMigrator
        /// doesn't do.
        /// </remarks>
        public virtual TransactionalDdl TransactionalDdl => TransactionalDdl.No;

        /// <inheritdoc />
        public virtual string StopOnErrorAdvice => null;

        /// <inheritdoc />
        public virtual string GenerateScriptPrologue() => null;

        /// <inheritdoc />
        /// <remarks>HANA has no such statement: a transaction starts with the first statement.</remarks>
        public virtual string GenerateBeginTransaction() => null;

        /// <inheritdoc />
        public virtual string GenerateCommitTransaction() => "COMMIT;";

        /// <inheritdoc />
        public virtual string GenerateRollbackTransaction() => "ROLLBACK;";

        /// <summary>
        /// Puts a line that holds only <c>;</c> between statements, where <c>HanaProcessor</c> splits them into separate
        /// commands, since HANA runs one statement per command. They can't share an anonymous block
        /// (<c>DO BEGIN … END</c>) either: HANA allows no DDL in one other than <c>CREATE TABLE</c> and <c>DROP TABLE</c>,
        /// so it rejects <c>COMMENT ON</c> and <c>ALTER TABLE</c> there, and running them through <c>EXECUTE IMMEDIATE</c>
        /// is DDL in dynamic SQL, which HANA reports as not recommended. HANA commits each DDL statement anyway.
        /// </summary>
        private static string JoinStatements(IEnumerable<string> statements)
        {
            return string.Join("\n;\n", statements.Where(statement => !string.IsNullOrEmpty(statement)));
        }
    }
}
