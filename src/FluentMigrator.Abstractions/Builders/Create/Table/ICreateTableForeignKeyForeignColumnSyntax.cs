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

using FluentMigrator.Infrastructure;

namespace FluentMigrator.Builders.Create.Table
{
    /// <summary>
    /// Define the columns in the new table of a table-level foreign key
    /// </summary>
    public interface ICreateTableForeignKeyForeignColumnSyntax : IFluentSyntax
    {
        /// <summary>
        /// Define the foreign key's column in this table
        /// </summary>
        /// <param name="column">The column name</param>
        /// <returns>Define the table the foreign key references</returns>
        ICreateTableForeignKeyToTableSyntax ForeignColumn(string column);

        /// <summary>
        /// Define the foreign key's columns in this table, in the order of the referenced columns
        /// </summary>
        /// <param name="columns">The column names</param>
        /// <returns>Define the table the foreign key references</returns>
        ICreateTableForeignKeyToTableSyntax ForeignColumns(params string[] columns);
    }
}
