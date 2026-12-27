using System;
using System.Collections.Generic;
using System.Data;

using FluentMigrator.Expressions;
using FluentMigrator.Generation;
using FluentMigrator.Model;
using FluentMigrator.Runner.BatchParser;
using FluentMigrator.Runner.BatchParser.Sources;
using FluentMigrator.Runner.Generators.Hana;
using FluentMigrator.Runner.Helpers;
using FluentMigrator.Runner.Initialization;

using JetBrains.Annotations;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FluentMigrator.Runner.Processors.Hana
{
    /// <summary>
    /// The SAP Hana processor for FluentMigrator.
    /// </summary>
    public class HanaProcessor : GenericProcessorBase
    {
        /// <inheritdoc />
        [Obsolete("Use the constructor that accepts IMigrationConnectionFactory instead.")]
        public HanaProcessor(
            [NotNull] HanaDbFactory factory,
            [NotNull] HanaGenerator generator,
            [NotNull] ILogger<HanaProcessor> logger,
            [NotNull] IOptionsSnapshot<ProcessorOptions> options,
            [NotNull] IConnectionStringAccessor connectionStringAccessor)
            : base(() => factory.Factory, generator, logger, options.Value, connectionStringAccessor)
        {
        }

        /// <inheritdoc />
        [ActivatorUtilitiesConstructor]
        public HanaProcessor(
            [NotNull] HanaDbFactory factory,
            [NotNull] HanaGenerator generator,
            [NotNull] ILogger<HanaProcessor> logger,
            [NotNull] IOptionsSnapshot<ProcessorOptions> options,
            [NotNull] IMigrationConnectionFactory connectionFactory)
            : base(() => factory.Factory, generator, logger, options.Value, connectionFactory)
        {
        }

        /// <inheritdoc />
        public override string DatabaseType => ProcessorIdConstants.Hana;

        /// <inheritdoc />
        public override IList<string> DatabaseTypeAliases { get; } = new List<string>();

        /// <inheritdoc />
        public new IQuoter Quoter => ((HanaGenerator)Generator).Quoter;

        /// <inheritdoc />
        public override bool SchemaExists(string schemaName)
        {
            return false;
        }

        /// <inheritdoc />
        public override bool TableExists(string schemaName, string tableName)
        {
            if (string.IsNullOrEmpty(tableName))
                throw new ArgumentNullException(nameof(tableName));

            return Exists(
                "SELECT 1 FROM TABLES WHERE SCHEMA_NAME = CURRENT_SCHEMA AND TABLE_NAME = '{0}'",
                FormatHelper.FormatSqlEscape(Quoter.UnQuote(tableName)));
        }

        /// <inheritdoc />
        public override bool ColumnExists(string schemaName, string tableName, string columnName)
        {
            if (tableName == null)
                throw new ArgumentNullException(nameof(tableName));
            if (columnName == null)
                throw new ArgumentNullException(nameof(columnName));

            return Exists("SELECT 1 FROM TABLE_COLUMNS WHERE SCHEMA_NAME = CURRENT_SCHEMA AND upper(TABLE_NAME) = '{0}' AND upper(COLUMN_NAME) = '{1}'",
                FormatHelper.FormatSqlEscape(Quoter.UnQuote(tableName).ToUpperInvariant()),
                FormatHelper.FormatSqlEscape(Quoter.UnQuote(columnName).ToUpperInvariant()));
        }

        /// <inheritdoc />
        public override bool ConstraintExists(string schemaName, string tableName, string constraintName)
        {
            if (tableName == null)
                throw new ArgumentNullException(nameof(tableName));
            if (constraintName == null)
                throw new ArgumentNullException(nameof(constraintName));

            if (constraintName.Length == 0)
                return false;

            return Exists("SELECT 1 FROM CONSTRAINTS WHERE SCHEMA_NAME = CURRENT_SCHEMA and upper(CONSTRAINT_NAME) = '{0}'",
                FormatHelper.FormatSqlEscape(Quoter.UnQuote(constraintName).ToUpperInvariant()));
        }

        /// <inheritdoc />
        public override bool IndexExists(string schemaName, string tableName, string indexName)
        {
            if (tableName == null)
                throw new ArgumentNullException(nameof(tableName));
            if (indexName == null)
                throw new ArgumentNullException(nameof(indexName));

            if (indexName.Length == 0)
                return false;

            return Exists("SELECT 1 FROM INDEXES WHERE SCHEMA_NAME = CURRENT_SCHEMA AND upper(INDEX_NAME) = '{0}'",
                    FormatHelper.FormatSqlEscape(Quoter.UnQuote(indexName).ToUpperInvariant()));
        }

        /// <inheritdoc />
        public override bool SequenceExists(string schemaName, string sequenceName)
        {
            if (sequenceName == null)
                throw new ArgumentNullException(nameof(sequenceName));

            if (string.IsNullOrEmpty(sequenceName))
                return false;

            return Exists("SELECT 1 FROM SEQUENCES WHERE SCHEMA_NAME = CURRENT_SCHEMA and upper(SEQUENCE_NAME) = '{0}'",
                FormatHelper.FormatSqlEscape(Quoter.UnQuote(sequenceName).ToUpperInvariant()));
        }

        /// <inheritdoc />
        public override bool DefaultValueExists(string schemaName, string tableName, string columnName, object defaultValue)
        {
            return false;
        }

        /// <inheritdoc />
        public override void Execute(string template, params object[] args)
        {
            Process(string.Format(template, args));
        }

        /// <inheritdoc />
        public override bool Exists(string template, params object[] args)
        {
            if (template == null)
                throw new ArgumentNullException(nameof(template));

            EnsureConnectionIsOpen();

            var querySql = string.Format(template, args);

            Logger.LogSql($"{querySql};");

            using (var command = CreateCommand(string.Format(template, args)))
            using (var reader = command.ExecuteReader())
            {
                return reader.Read();
            }
        }

        /// <inheritdoc />
        public override DataSet ReadTableData(string schemaName, string tableName)
        {
            if (tableName == null)
                throw new ArgumentNullException(nameof(tableName));

            return Read("SELECT * FROM {0}", Quoter.QuoteTableName(tableName, schemaName));
        }

        /// <inheritdoc />
        public override DataSet Read(string template, params object[] args)
        {
            if (template == null)
                throw new ArgumentNullException(nameof(template));

            EnsureConnectionIsOpen();

            using (var command = CreateCommand(string.Format(template, args)))
            using (var reader = command.ExecuteReader())
            {
                return reader.ReadDataSet();
            }
        }

        /// <inheritdoc />
        /// <remarks>
        /// Replacing the condition logs the script the generator writes, with the line holding only <c>;</c> between the
        /// drop and the add, so a script logged in preview or in a live run can be run again through this processor.
        /// A live run then sends the drop and the add as two commands, from the list the generator returns, without
        /// splitting them again: a line holding only <c>;</c> inside a string literal of the condition stays in the add.
        /// </remarks>
        public override void Process(AlterCheckConstraintExpression expression)
        {
            if (expression.Action != CheckConstraintAction.ChangeCondition)
            {
                base.Process(expression);
                return;
            }

            Logger.LogSql(Generator.Generate(expression));

            if (Options.PreviewOnly)
                return;

            EnsureConnectionIsOpen();

            foreach (var statement in ((HanaGenerator)Generator).GenerateCheckConstraintReplacementCommands(expression))
            {
                ExecuteStatement(statement);
            }
        }

        /// <inheritdoc />
        public override void Process(PerformDBOperationExpression expression)
        {
            var message = string.IsNullOrEmpty(expression.Description) 
                ? "Performing DB Operation" 
                : $"Performing DB Operation: {expression.Description}";
            Logger.LogSay(message);

            if (Options.PreviewOnly)
                return;

            EnsureConnectionIsOpen();

            expression.Operation?.Invoke(Connection, Transaction);
        }

        /// <inheritdoc />
        protected override void Process(string sql)
        {
            Logger.LogSql(sql);

            if (Options.PreviewOnly || string.IsNullOrEmpty(sql))
                return;

            EnsureConnectionIsOpen();

            foreach (var batch in SplitIntoBatches(sql))
            {
                ExecuteStatement(batch);
            }
        }

        private static IEnumerable<string> SplitIntoBatches(string sql)
        {
            var batches = new List<string>();
            var parser = new HanaBatchParser("\n");
            parser.SqlText += (sender, args) =>
            {
                if (!string.IsNullOrWhiteSpace(args.SqlText))
                    batches.Add(args.SqlText.Trim());
            };

            // Splitting at '\n' only leaves a '\r' on its line, so line endings inside literals are sent as written.
            parser.Process(new LinesSource(sql.Split('\n')));

            return batches;
        }

        /// <summary>
        /// Runs one statement as one command, without its trailing <c>;</c>, which HANA doesn't accept in a command.
        /// </summary>
        private void ExecuteStatement(string statement)
        {
            var commandText = statement.Trim();
            if (commandText.EndsWith(";"))
            {
                commandText = commandText.Remove(commandText.Length - 1);
            }

            using (var command = CreateCommand(commandText))
                command.ExecuteNonQuery();
        }
    }
}
