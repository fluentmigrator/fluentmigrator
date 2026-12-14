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
    /// Define the columns a table-level foreign key references
    /// </summary>
    public interface ICreateTableForeignKeyPrimaryColumnSyntax : IFluentSyntax
    {
        /// <summary>
        /// Define the referenced column
        /// </summary>
        /// <param name="column">The column name</param>
        /// <returns>Define the foreign key's rules, a new column or another foreign key</returns>
        ICreateTableForeignKeyCascadeOrWithColumnSyntax PrimaryColumn(string column);

        /// <summary>
        /// Define the referenced columns, as many as the foreign key's columns and in the same order
        /// </summary>
        /// <param name="columns">The column names</param>
        /// <returns>Define the foreign key's rules, a new column or another foreign key</returns>
        ICreateTableForeignKeyCascadeOrWithColumnSyntax PrimaryColumns(params string[] columns);
    }
}
