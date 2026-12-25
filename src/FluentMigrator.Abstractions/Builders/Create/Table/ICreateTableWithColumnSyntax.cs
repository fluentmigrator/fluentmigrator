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
    /// Define a new column or a table-level foreign key
    /// </summary>
    public interface ICreateTableWithColumnSyntax : IFluentSyntax
    {
        /// <summary>
        /// Define a new column
        /// </summary>
        /// <param name="name">The column name</param>
        /// <returns>Define the columns type</returns>
        ICreateTableColumnAsTypeSyntax WithColumn(string name);

        /// <summary>
        /// Declares a table-level foreign key in the <c>CREATE TABLE</c> statement,
        /// <c>CONSTRAINT name FOREIGN KEY (...) REFERENCES ...</c>, named by the foreign key naming convention.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Unlike <c>ForeignKey(...)</c> on a column, the key can have more than one column, and it is part of the
        /// table's <c>CREATE TABLE</c> statement rather than a separate <c>ALTER TABLE</c>. That makes it the way to
        /// declare a composite foreign key on SQLite, which can't add a foreign key to an existing table.
        /// </para>
        /// <para>
        /// The key names its columns, so it can come before or after them, and columns and keys can be interleaved.
        /// </para>
        /// </remarks>
        /// <returns>Define the foreign key's columns in this table</returns>
        ICreateTableForeignKeyForeignColumnSyntax WithForeignKey();

        /// <summary>
        /// Declares a named table-level foreign key in the <c>CREATE TABLE</c> statement,
        /// <c>CONSTRAINT name FOREIGN KEY (...) REFERENCES ...</c>.
        /// </summary>
        /// <remarks>See <see cref="WithForeignKey()"/>.</remarks>
        /// <param name="foreignKeyName">The name of the foreign key constraint</param>
        /// <returns>Define the foreign key's columns in this table</returns>
        ICreateTableForeignKeyForeignColumnSyntax WithForeignKey(string foreignKeyName);
    }
}
