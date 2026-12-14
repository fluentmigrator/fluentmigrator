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

using System.Data;

namespace FluentMigrator.Builders.Create.Table
{
    /// <summary>
    /// Define the rules of a table-level foreign key, a new column or another foreign key
    /// </summary>
    public interface ICreateTableForeignKeyCascadeOrWithColumnSyntax : ICreateTableWithColumnSyntax
    {
        /// <summary>
        /// Defines the DELETE rule
        /// </summary>
        /// <param name="rule">The rule to apply to DELETE operations</param>
        /// <returns>Define the UPDATE rule, a new column or another foreign key</returns>
        ICreateTableForeignKeyCascadeOrWithColumnSyntax OnDelete(Rule rule);

        /// <summary>
        /// Defines the UPDATE rule
        /// </summary>
        /// <param name="rule">The rule to apply to UPDATE operations</param>
        /// <returns>Define the DELETE rule, a new column or another foreign key</returns>
        ICreateTableForeignKeyCascadeOrWithColumnSyntax OnUpdate(Rule rule);

        /// <summary>
        /// Defines the same rule for both DELETE and UPDATE operations
        /// </summary>
        /// <param name="rule">The rule to apply to DELETE and UPDATE operations</param>
        /// <returns>Define a new column or another foreign key</returns>
        ICreateTableWithColumnSyntax OnDeleteOrUpdate(Rule rule);
    }
}
