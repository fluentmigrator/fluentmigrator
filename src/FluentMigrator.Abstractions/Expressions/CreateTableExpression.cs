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

using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;

using FluentMigrator.Infrastructure;
using FluentMigrator.Model;
using FluentMigrator.Validation;

namespace FluentMigrator.Expressions
{
    /// <summary>
    /// Expression to create a table
    /// </summary>
    public class CreateTableExpression : MigrationExpressionBase, ISchemaExpression, IColumnsExpression, ISupportAdditionalFeatures, IValidationChildren
    {
        /// <inheritdoc />
        public virtual string SchemaName { get; set; }

        /// <inheritdoc />
        [Required(ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.TableNameCannotBeNullOrEmpty))]
        public virtual string TableName { get; set; }

        /// <summary>
        /// Gets or sets the column definitions
        /// </summary>
        public virtual IList<ColumnDefinition> Columns { get; set; } = new List<ColumnDefinition>();

        /// <summary>
        /// Gets or sets the table description
        /// </summary>
        public virtual string TableDescription { get; set; }

        /// <summary>
        /// Specifies the command should only be applied if the table does not already exist.
        /// </summary>
        public virtual bool IfNotExists { get; set; }

        /// <summary>
        /// Gets or sets the table-level foreign keys declared with <c>WithForeignKey()</c>, which the <c>CREATE TABLE</c>
        /// statement itself declares as <c>FOREIGN KEY (...) REFERENCES ...</c> clauses.
        /// </summary>
        /// <remarks>
        /// Each key's <see cref="ForeignKeyDefinition.ForeignTable"/> is this table. Unlike the foreign keys declared on
        /// a column with <c>ForeignKey(...)</c>, they are not separate expressions, so they can have more than one
        /// column, and they work on SQLite, which can't add a foreign key to an existing table.
        /// </remarks>
        public virtual IList<ForeignKeyDefinition> ForeignKeys { get; set; } = new List<ForeignKeyDefinition>();

        /// <summary>
        /// With <see cref="IfNotExists"/>, the indexes and foreign keys declared on the table's columns
        /// (<c>Indexed()</c>, <c>Unique()</c>, <c>ForeignKey(...)</c> and <c>ReferencedBy(...)</c>), which are created only
        /// along with the table. Without <see cref="IfNotExists"/> they are separate expressions of the migration.
        /// </summary>
        /// <remarks>
        /// Generators that implement <c>ICreateTableIfNotExistsGenerator</c> write them inside the table's own existence
        /// check. The processor runs the others as separate statements after the table.
        /// </remarks>
        public virtual IList<IMigrationExpression> ExpressionsForNewTable { get; set; } = new List<IMigrationExpression>();

        /// <inheritdoc />
        public IDictionary<string, object> AdditionalFeatures { get; } = new Dictionary<string, object>();

        /// <inheritdoc />
        IEnumerable<ColumnDefinition> IColumnsExpression.Columns => Columns;

        /// <inheritdoc />
        public override void ExecuteWith(IMigrationProcessor processor)
        {
            processor.Process(this);
        }

        /// <inheritdoc />
        public override IMigrationExpression Reverse()
        {
            if (IfNotExists)
            {
                return base.Reverse();
            }

            return new DeleteTableExpression
                    {
                        TableName = TableName,
                        SchemaName = SchemaName
                    };
        }

        /// <inheritdoc />
        public override string ToString()
        {
            return base.ToString() + TableName;
        }

        /// <inheritdoc />
        IEnumerable<object> IValidationChildren.Children => Columns.Cast<object>()
            .Concat(ForeignKeys ?? Enumerable.Empty<ForeignKeyDefinition>())
            .Concat(ExpressionsForNewTable ?? Enumerable.Empty<IMigrationExpression>());
    }
}
