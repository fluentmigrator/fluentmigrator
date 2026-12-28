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

using System.Collections.Generic;
using System.Linq;

using FluentMigrator.Exceptions;
using FluentMigrator.Infrastructure.Extensions;
using FluentMigrator.Generation;
using FluentMigrator.Model;
using FluentMigrator.Runner.Generators.Base;
using FluentMigrator.Runner.Processors.Snowflake;
using FluentMigrator.Snowflake;

using JetBrains.Annotations;

namespace FluentMigrator.Runner.Generators.Snowflake
{
    internal class SnowflakeColumn : ColumnBase<ISnowflakeTypeMap>
    {
        public SnowflakeColumn([NotNull] IQuoter quoter) : base(
            new SnowflakeTypeMap(),
            quoter)
        {
        }

        internal string GenerateAlterColumn(ColumnDefinition column)
        {
            var clauses = new List<string>();
            var dropOrSet = column.IsNullable ?? false ? "DROP" : "SET";
            var setNullableClause = $"COLUMN {FormatString(column)} {dropOrSet} NOT NULL";
            clauses.Add(setNullableClause);
            var typeClause = $"COLUMN {FormatString(column)} {FormatType(column)}";
            clauses.Add(typeClause);
            clauses.Add(GenerateCommentClause(column));

            return string.Join(", ", clauses);
        }

        /// <summary>
        /// The <c>ALTER TABLE ... ALTER</c> clause that sets the column's comment.
        /// </summary>
        internal string GenerateCommentClause(ColumnDefinition column) =>
            $"COLUMN {FormatString(column)} COMMENT '{Describe(column).Replace("'", "''")}'";

        /// <summary>
        /// The column's comment: its description, followed by its additional descriptions, labelled as the description
        /// generator labels them in a <c>COMMENT ON COLUMN</c>.
        /// </summary>
        private static string Describe(ColumnDefinition column)
        {
            if (string.IsNullOrEmpty(column.ColumnDescription) || column.AdditionalColumnDescriptions.Count == 0)
            {
                return column.ColumnDescription ?? string.Empty;
            }

            return string.Join(
                "\n",
                new[] { "Description:" + column.ColumnDescription }
                    .Concat(column.AdditionalColumnDescriptions.Select(description => description.Key + ":" + description.Value)));
        }

        /// <inheritdoc />
        protected override string FormatIdentity(ColumnDefinition column)
        {
            return column.IsIdentity ? GetIdentityString(column) : string.Empty;
        }

        /// <inheritdoc />
        protected override string FormatCollation(ColumnDefinition column)
        {
            if (!string.IsNullOrEmpty(column.CollationName))
            {
                throw new DatabaseOperationNotSupportedException("Snowflake database does not support collation.");
            }

            return string.Empty;
        }

        private static string GetIdentityString(ColumnDefinition column)
        {
            // The seed is a boxed int or long, depending on the Identity() overload, so don't unbox it to a fixed type.
            return System.FormattableString.Invariant($"IDENTITY({column.GetAdditionalFeature<object>(SnowflakeExtensions.IdentitySeed, 1)},{column.GetAdditionalFeature(SnowflakeExtensions.IdentityIncrement, 1)})");
        }
    }
}
