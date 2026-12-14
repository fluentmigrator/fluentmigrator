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

using System;
using System.Data;

using FluentMigrator.Model;

namespace FluentMigrator.Builders.Create.Table
{
    /// <summary>
    /// Builds a table-level foreign key of <c>Create.Table(...)</c>, declared with <c>WithForeignKey()</c>
    /// </summary>
    public class CreateTableForeignKeyBuilder :
        ICreateTableForeignKeyForeignColumnSyntax,
        ICreateTableForeignKeyToTableSyntax,
        ICreateTableForeignKeyPrimaryColumnOrInSchemaSyntax,
        ICreateTableForeignKeyCascadeOrWithColumnSyntax
    {
        private readonly ICreateTableWithColumnSyntax _table;

        /// <summary>
        /// Initializes a new instance of the <see cref="CreateTableForeignKeyBuilder"/> class.
        /// </summary>
        /// <param name="table">The table's builder, which defines the next column or foreign key</param>
        /// <param name="foreignKey">The foreign key, which the table's expression already has</param>
        public CreateTableForeignKeyBuilder(ICreateTableWithColumnSyntax table, ForeignKeyDefinition foreignKey)
        {
            _table = table ?? throw new ArgumentNullException(nameof(table));
            ForeignKey = foreignKey ?? throw new ArgumentNullException(nameof(foreignKey));
        }

        /// <summary>
        /// Gets the foreign key this builder defines
        /// </summary>
        public ForeignKeyDefinition ForeignKey { get; }

        /// <inheritdoc />
        public ICreateTableForeignKeyToTableSyntax ForeignColumn(string column)
        {
            ForeignKey.ForeignColumns.Add(column);
            return this;
        }

        /// <inheritdoc />
        public ICreateTableForeignKeyToTableSyntax ForeignColumns(params string[] columns)
        {
            foreach (var column in columns)
            {
                ForeignKey.ForeignColumns.Add(column);
            }

            return this;
        }

        /// <inheritdoc />
        public ICreateTableForeignKeyPrimaryColumnOrInSchemaSyntax ToTable(string table)
        {
            ForeignKey.PrimaryTable = table;
            return this;
        }

        /// <inheritdoc />
        public ICreateTableForeignKeyPrimaryColumnSyntax InSchema(string schemaName)
        {
            ForeignKey.PrimaryTableSchema = schemaName;
            return this;
        }

        /// <inheritdoc />
        public ICreateTableForeignKeyCascadeOrWithColumnSyntax PrimaryColumn(string column)
        {
            ForeignKey.PrimaryColumns.Add(column);
            return this;
        }

        /// <inheritdoc />
        public ICreateTableForeignKeyCascadeOrWithColumnSyntax PrimaryColumns(params string[] columns)
        {
            foreach (var column in columns)
            {
                ForeignKey.PrimaryColumns.Add(column);
            }

            return this;
        }

        /// <inheritdoc />
        public ICreateTableForeignKeyCascadeOrWithColumnSyntax OnDelete(Rule rule)
        {
            ForeignKey.OnDelete = rule;
            return this;
        }

        /// <inheritdoc />
        public ICreateTableForeignKeyCascadeOrWithColumnSyntax OnUpdate(Rule rule)
        {
            ForeignKey.OnUpdate = rule;
            return this;
        }

        /// <inheritdoc />
        public ICreateTableWithColumnSyntax OnDeleteOrUpdate(Rule rule)
        {
            ForeignKey.OnDelete = rule;
            ForeignKey.OnUpdate = rule;
            return _table;
        }

        /// <inheritdoc />
        public ICreateTableColumnAsTypeSyntax WithColumn(string name) => _table.WithColumn(name);

        /// <inheritdoc />
        public ICreateTableForeignKeyForeignColumnSyntax WithForeignKey() => _table.WithForeignKey();

        /// <inheritdoc />
        public ICreateTableForeignKeyForeignColumnSyntax WithForeignKey(string foreignKeyName) => _table.WithForeignKey(foreignKeyName);
    }
}
