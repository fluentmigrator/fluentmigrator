#region License
//
// Copyright (c) 2018, Fluent Migrator Project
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

using System;
using System.Globalization;

using FluentMigrator.Runner.Generators.Generic;

namespace FluentMigrator.Runner.Generators.SqlServer
{
    /// <summary>
    /// The SQL Server 2000 SQL quoter for FluentMigrator.
    /// </summary>
    public class SqlServer2000Quoter : GenericQuoter
    {
        /// <inheritdoc />
        public override string OpenQuote => "[";

        /// <inheritdoc />
        public override string CloseQuote => "]";

        /// <inheritdoc />
        public override string CloseQuoteEscapeString => "]]";

        /// <inheritdoc />
        public override string OpenQuoteEscapeString => string.Empty;

        /// <inheritdoc />
        public override string QuoteSchemaName(string schemaName)
        {
            return string.Empty;
        }

        /// <inheritdoc />
        public override string FormatNationalString(string value)
        {
            return $"N{FormatAnsiString(value)}";
        }

#if NET
        /// <inheritdoc />
        /// <remarks>For a DATETIME column, SQL Server reads <c>yyyy-MM-dd</c> according to <c>DATEFORMAT</c>, but not the form with a time.</remarks>
        public override string FormatDateOnly(DateOnly value)
        {
            return FormatDateTime(value.ToDateTime(TimeOnly.MinValue));
        }

        /// <inheritdoc />
        /// <remarks>Before SQL Server 2008 a time is stored as DATETIME, which reads at most three digits of a second's fraction; further digits are dropped.</remarks>
        public override string FormatTimeOnly(TimeOnly value)
        {
            return ValueQuote + value.ToString("HH:mm:ss.FFF", CultureInfo.InvariantCulture) + ValueQuote;
        }
#endif

        /// <inheritdoc />
        public override string FormatSystemMethods(SystemMethods value)
        {
            switch (value)
            {
                case SystemMethods.NewGuid:
                    return "NEWID()";
                case SystemMethods.NewSequentialId:
                    return "NEWSEQUENTIALID()";
                case SystemMethods.CurrentDateTime:
                    return "GETDATE()";
                case SystemMethods.CurrentDateTimeOffset:
                case SystemMethods.CurrentUTCDateTime:
                    return "GETUTCDATE()";
                case SystemMethods.CurrentUser:
                    return "CURRENT_USER";
            }

            return base.FormatSystemMethods(value);
        }
    }
}
