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
using System.Data;
using System.Linq;

using FluentMigrator.Expressions;
using FluentMigrator.Generation;
using FluentMigrator.Runner;
using FluentMigrator.Runner.Generators.SQLite;
using FluentMigrator.Runner.Initialization;
using FluentMigrator.Runner.Processors;

using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FluentMigrator.Tests.Unit.ConnectionlessPreview
{
    /// <summary>
    /// A provider from outside FluentMigrator, written against the required interfaces only. Its database is SQLite, so
    /// that it can run.
    /// </summary>
    internal static class ThirdPartyProvider
    {
        public const string Id = "ThirdParty";

        public static IMigrationRunnerBuilder AddThirdParty(this IMigrationRunnerBuilder builder)
        {
            builder.Services
                .AddScoped<ThirdPartyGenerator>()
                .AddScoped<IMigrationGenerator>(sp => sp.GetRequiredService<ThirdPartyGenerator>())
                .AddScoped<IMigrationProcessor, ThirdPartyProcessor>();
            return builder;
        }
    }

    /// <summary>
    /// Implements <see cref="IMigrationGenerator"/> and none of the optional interfaces. Deriving from
    /// <c>GenericGenerator</c> would give it <c>IScriptGenerator</c>, so it only calls such a generator.
    /// </summary>
    internal sealed class ThirdPartyGenerator : IMigrationGenerator
    {
        private readonly SQLiteGenerator _sql = new SQLiteGenerator();

        public IQuoter Quoter => _sql.Quoter;

        public string GeneratorId => ThirdPartyProvider.Id;

        public List<string> GeneratorIdAliases { get; } = new List<string>();

        public string Generate(CreateSchemaExpression expression) => _sql.Generate(expression);

        public string Generate(DeleteSchemaExpression expression) => _sql.Generate(expression);

        public string Generate(CreateTableExpression expression) => _sql.Generate(expression);

        public string Generate(AlterTableExpression expression) => _sql.Generate(expression);

        public string Generate(AlterColumnExpression expression) => _sql.Generate(expression);

        public string Generate(CreateColumnExpression expression) => _sql.Generate(expression);

        public string Generate(DeleteTableExpression expression) => _sql.Generate(expression);

        public string Generate(DeleteColumnExpression expression) => _sql.Generate(expression);

        public string Generate(CreateForeignKeyExpression expression) => _sql.Generate(expression);

        public string Generate(DeleteForeignKeyExpression expression) => _sql.Generate(expression);

        public string Generate(CreateIndexExpression expression) => _sql.Generate(expression);

        public string Generate(DeleteIndexExpression expression) => _sql.Generate(expression);

        public string Generate(RenameTableExpression expression) => _sql.Generate(expression);

        public string Generate(RenameColumnExpression expression) => _sql.Generate(expression);

        public string Generate(InsertDataExpression expression) => _sql.Generate(expression);

        public string Generate(AlterDefaultConstraintExpression expression) => _sql.Generate(expression);

        public string Generate(DeleteDataExpression expression) => _sql.Generate(expression);

        public string Generate(UpdateDataExpression expression) => _sql.Generate(expression);

        public string Generate(AlterSchemaExpression expression) => _sql.Generate(expression);

        public string Generate(CreateSequenceExpression expression) => _sql.Generate(expression);

        public string Generate(DeleteSequenceExpression expression) => _sql.Generate(expression);

        public string Generate(CreateConstraintExpression expression) => _sql.Generate(expression);

        public string Generate(DeleteConstraintExpression expression) => _sql.Generate(expression);

        public string Generate(CreateCheckConstraintExpression expression) => _sql.Generate(expression);

        public string Generate(AlterCheckConstraintExpression expression) => _sql.Generate(expression);

        public string Generate(DeleteCheckConstraintExpression expression) => _sql.Generate(expression);

        public string Generate(DeleteDefaultConstraintExpression expression) => _sql.Generate(expression);
    }

    internal sealed class ThirdPartyProcessor : GenericProcessorBase
    {
        public ThirdPartyProcessor(
            ThirdPartyGenerator generator,
            ILogger<ThirdPartyProcessor> logger,
            IOptionsSnapshot<ProcessorOptions> options,
            IMigrationConnectionFactory connectionFactory)
            : base(() => SqliteFactory.Instance, generator, logger, options.Value, connectionFactory)
        {
        }

        public override string DatabaseType => ThirdPartyProvider.Id;

        public override IList<string> DatabaseTypeAliases { get; } = new List<string>();

        public override bool SchemaExists(string schemaName) => true;

        public override bool TableExists(string schemaName, string tableName) =>
            Exists("SELECT 1 FROM sqlite_master WHERE type = 'table' AND name = '{0}'", tableName);

        public override bool ColumnExists(string schemaName, string tableName, string columnName) =>
            Exists("SELECT 1 FROM pragma_table_info('{0}') WHERE name = '{1}'", tableName, columnName);

        public override bool ConstraintExists(string schemaName, string tableName, string constraintName) =>
            IndexExists(schemaName, tableName, constraintName);

        public override bool IndexExists(string schemaName, string tableName, string indexName) =>
            Exists("SELECT 1 FROM sqlite_master WHERE type = 'index' AND name = '{0}'", indexName);

        public override bool SequenceExists(string schemaName, string sequenceName) => false;

        public override bool DefaultValueExists(string schemaName, string tableName, string columnName, object defaultValue) => false;

        public override DataSet ReadTableData(string schemaName, string tableName) => Read("SELECT * FROM \"{0}\"", tableName);

        public override DataSet Read(string template, params object[] args)
        {
            EnsureConnectionIsOpen();
            using var command = CreateCommand(string.Format(template, args));
            using var reader = command.ExecuteReader();
            return reader.ReadDataSet();
        }

        public override bool Exists(string template, params object[] args) =>
            Read(template, args).Tables.Cast<DataTable>().Any(table => table.Rows.Count > 0);

        public override void Execute(string template, params object[] args) => Process(string.Format(template, args));

        public override void Process(PerformDBOperationExpression expression)
        {
            if (!Options.PreviewOnly)
            {
                EnsureConnectionIsOpen();
                expression.Operation?.Invoke(Connection, Transaction);
            }
        }

        protected override void Process(string sql)
        {
            if (string.IsNullOrEmpty(sql))
            {
                return;
            }

            Logger.LogSql(sql);
            if (Options.PreviewOnly)
            {
                return;
            }

            EnsureConnectionIsOpen();
            using var command = CreateCommand(sql);
            command.ExecuteNonQuery();
        }
    }
}
