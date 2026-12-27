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

using FluentMigrator.Runner.Generators.Generic;

namespace FluentMigrator.Runner.Generators.MySql
{
    /// <summary>
    /// The MySQL SQL quoter for FluentMigrator.
    /// </summary>
    public class MySqlQuoter : GenericQuoter
    {
        /// <inheritdoc />
        public override string OpenQuote => "`";

        /// <inheritdoc />
        public override string CloseQuote => "`";

        /// <inheritdoc />
        /// <remarks>
        /// MySQL treats the backslash as an escape character inside string literals, so backslashes
        /// in a quoted value have to be doubled. That escaping must not be applied to
        /// <see cref="RawSql"/>, which <see cref="GenericQuoter.QuoteValue"/> returns verbatim: the
        /// caller has taken responsibility for that SQL and it has to reach the server unmodified.
        /// Escaping it corrupted regex predicates, <c>LIKE</c> patterns and JSON paths.
        /// See https://github.com/fluentmigrator/fluentmigrator/issues/2335.
        /// </remarks>
        public override string QuoteValue(object value)
        {
            if (value is RawSql rawSql)
            {
                return rawSql.Value;
            }

            return base.QuoteValue(value).Replace(@"\", @"\\");
        }

        /// <inheritdoc />
        public override string FromTimeSpan(System.TimeSpan value)
        {
            var duration = value.Duration();
            return string.Format("{0}{1}{2:00}:{3:00}:{4:00}{0}"
                , ValueQuote
                , value < System.TimeSpan.Zero ? "-" : string.Empty
                , duration.Hours + (duration.Days * 24)
                , duration.Minutes
                , duration.Seconds);
        }

        /// <inheritdoc />
        public override string FormatSystemMethods(SystemMethods value)
        {
            switch (value)
            {
                case SystemMethods.NewGuid:
                case SystemMethods.NewSequentialId:
                    return "(UUID())";
                case SystemMethods.CurrentDateTime:
                    return "CURRENT_TIMESTAMP";
                case SystemMethods.CurrentUTCDateTime:
                    return "(UTC_TIMESTAMP)";
                case SystemMethods.CurrentUser:
                    return "CURRENT_USER()";
            }

            return base.FormatSystemMethods(value);
        }

        /// <inheritdoc />
        public override string QuoteSchemaName(string schemaName)
        {
            // This database doesn't support schemata
            return string.Empty;
        }
    }
}
