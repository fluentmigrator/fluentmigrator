#region License
// Copyright (c) 2018, Fluent Migrator Project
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
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

using FluentMigrator.Runner.Generators.Generic;

namespace FluentMigrator.Runner.Generators.Oracle
{
    /// <summary>
    /// Provides a base implementation for quoting and formatting Oracle-specific SQL expressions.
    /// </summary>
    /// <remarks>
    /// This class extends the functionality of <see cref="FluentMigrator.Runner.Generators.Generic.GenericQuoter"/> 
    /// to handle Oracle-specific requirements, such as escaping characters, splitting strings into chunks, 
    /// and formatting various data types like dates, GUIDs, and time spans.
    /// </remarks>
    public class OracleQuoterBase : GenericQuoter
    {

        /// <summary>
        /// The maximum chunk length for Oracle string literals, in bytes.
        /// </summary>
        /// <remarks>
        /// Oracle limits a string literal to 4000 bytes, not 4000 characters, so a chunk is measured in
        /// UTF-8 bytes, where a character takes up to four.
        /// See http://www.dba-oracle.com/t_ora_01704_string_literal_too_long.htm
        /// </remarks>
        public const int MaxChunkLength = 3900;

        /// <summary>
        /// The escape characters for Oracle string literals.
        /// </summary>
        public static readonly char[] EscapeCharacters = new[] { '\'', '\t', '\r', '\n' };

        /// <summary>
        /// Splits a string into chunks of the specified maximum length, considering escape characters.
        /// </summary>
        /// <remarks>
        /// <para>
        /// The length of a chunk is its length in UTF-8 bytes, with one more byte for every escape character.
        /// A chunk ends between two Unicode scalars, never inside a surrogate pair: half a pair in a literal is not
        /// valid text, and would be stored as a replacement character.
        /// </para>
        /// <para>
        /// A chunk can end inside a text element, such as a combining sequence, an emoji sequence or CRLF. The chunks
        /// are joined with <c>||</c>, so the stored value is the same wherever they end. Text element boundaries also
        /// depend on the runtime (.NET Framework and .NET 5+ segment text differently), and the generated SQL must not.
        /// </para>
        /// </remarks>
        /// <param name="str">The string to split.</param>
        /// <param name="maxChunkLength">The maximum chunk length, in bytes.</param>
        /// <returns>An enumerable of string chunks.</returns>
        public static IEnumerable<string> SplitBy(string str, int maxChunkLength)
        {
            if (string.IsNullOrEmpty(str))
                throw new ArgumentNullException(nameof(str));

            // Having escape characters the chunk length less than 2 does not make a sense.
            if (maxChunkLength < 2)
                throw new ArgumentException($"'{nameof(maxChunkLength)}' must be greater than 1.");

            return SplitByScalars(str, maxChunkLength);
        }

        private static IEnumerable<string> SplitByScalars(string str, int maxChunkLength)
        {
            var chunkStart = 0;
            var chunkLength = 0;

            for (var i = 0; i < str.Length;)
            {
                var isSurrogatePair = char.IsSurrogatePair(str, i);
                var scalarLength = isSurrogatePair ? 4 : GetLiteralLength(str[i]);

                if (i > chunkStart && chunkLength + scalarLength > maxChunkLength)
                {
                    yield return str.Substring(chunkStart, i - chunkStart);
                    chunkStart = i;
                    chunkLength = 0;
                }

                chunkLength += scalarLength;
                i += isSurrogatePair ? 2 : 1;
            }

            yield return str.Substring(chunkStart);
        }

        /// <summary>
        /// Gets the length of a character outside a surrogate pair in a literal, in UTF-8 bytes, with one more
        /// byte for an escape character. A lone surrogate is encoded as U+FFFD, three bytes.
        /// </summary>
        private static int GetLiteralLength(char ch)
        {
            if (ch < 0x80)
                return EscapeCharacters.Contains(ch) ? 2 : 1;

            return ch < 0x800 ? 2 : 3;
        }

        /// <summary>
        /// Gets the length of a string in a literal, in UTF-8 bytes, with one more byte for every escape character.
        /// </summary>
        private static int GetLiteralLength(string value)
        {
            var length = Encoding.UTF8.GetByteCount(value);

            foreach (var ch in value)
            {
                if (EscapeCharacters.Contains(ch))
                    length++;
            }

            return length;
        }

        /// <summary>
        /// Returns <c>true</c> when the value fits into one string literal.
        /// </summary>
        private static bool FitsInOneLiteral(string value)
        {
            // No character takes more than four bytes, escapes included, so a short string needs no byte count.
            return value.Length * 4 <= MaxChunkLength || GetLiteralLength(value) <= MaxChunkLength;
        }

        /// <inheritdoc />
        public override string FormatDateTime(DateTime value)
        {
            var result = string.Format("to_date({0}{1}{0}, {0}yyyy-mm-dd hh24:mi:ss{0})", ValueQuote, value.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)); //ISO 8601 DATETIME FORMAT (EXCEPT 'T' CHAR)
            return result;
        }

#if NET
        /// <inheritdoc />
        /// <remarks>Oracle reads a plain string according to <c>NLS_DATE_FORMAT</c>, so this uses <c>to_date</c>.</remarks>
        public override string FormatDateOnly(DateOnly value)
        {
            return FormatDateTime(value.ToDateTime(TimeOnly.MinValue));
        }

        /// <inheritdoc />
        /// <remarks>
        /// <c>AsTime()</c> creates a <c>DATE</c> column, which always has a day too. Without one, Oracle takes the first day
        /// of the current month, so this always writes 1900-01-01, the day SQL Server uses for a time in a <c>DATETIME</c> column.
        /// </remarks>
        public override string FormatTimeOnly(TimeOnly value)
        {
            return FormatDateTime(new DateOnly(1900, 1, 1).ToDateTime(value));
        }
#endif

        /// <inheritdoc />
        public override string QuoteIndexName(string indexName, string schemaName)
        {
            return CreateSchemaPrefixedQuotedIdentifier(QuoteSchemaName(schemaName), IsQuoted(indexName) ? indexName : Quote(indexName));
        }

        /// <inheritdoc />
        public override string FromTimeSpan(TimeSpan value)
        {
            return string.Format("{0}{1} {2}:{3}:{4}.{5}{0}"
                , ValueQuote
                , value.Days
                , value.Hours
                , value.Minutes
                , value.Seconds
                , value.Milliseconds.ToString("000", CultureInfo.InvariantCulture));
        }

        /// <inheritdoc />
        /// <remarks>Oracle has no <c>0x</c> literal; <c>hextoraw</c> turns a hex string into RAW or BLOB.</remarks>
        protected override string FormatByteArray(byte[] value)
        {
            return "hextoraw(" + ValueQuote + BitConverter.ToString(value).Replace("-", string.Empty) + ValueQuote + ")";
        }

        /// <inheritdoc />
        public override string FormatGuid(Guid value)
        {
            return string.Format("{0}{1}{0}", ValueQuote, BitConverter.ToString(value.ToByteArray()).Replace("-", string.Empty));
        }

        /// <inheritdoc />
        public override string FormatSystemMethods(SystemMethods value)
        {
            switch (value)
            {
                case SystemMethods.NewGuid:
                case SystemMethods.NewSequentialId:
                    return "sys_guid()";
                case SystemMethods.CurrentDateTime:
                    return "LOCALTIMESTAMP";
                case SystemMethods.CurrentDateTimeOffset:
                    return "CURRENT_TIMESTAMP";
                case SystemMethods.CurrentUTCDateTime:
                    return "sys_extract_utc(SYSTIMESTAMP)";
                case SystemMethods.CurrentUser:
                    return "USER";
            }

            return base.FormatSystemMethods(value);
        }

        /// <summary>
        /// Formats a string value using the specified Oracle function and formatter, splitting into chunks if necessary.
        /// </summary>
        /// <param name="value">The string value to format.</param>
        /// <param name="oracleFunction">The Oracle function to use.</param>
        /// <param name="formatter">The formatter function.</param>
        /// <returns>The formatted string.</returns>
        private static string FormatString(string value, string oracleFunction, Func<string, string> formatter)
        {
            if (FitsInOneLiteral(value))
            {
                return formatter(value);
            }

            var chunks = SplitBy(value, MaxChunkLength)
                .Select(v => $"{oracleFunction}({formatter(v)})");

            return string.Join(" || ", chunks);
        }

        /// <inheritdoc />
        public override string FormatAnsiString(string value)
        {
            if (FitsInOneLiteral(value))
            {
                return base.FormatAnsiString(value);
            }

            return FormatString(value, "TO_CLOB", base.FormatAnsiString);
        }

        /// <inheritdoc />
        public override string FormatNationalString(string value)
        {
            if (FitsInOneLiteral(value))
            {
                return base.FormatAnsiString(value);
            }

            return FormatString(value, "TO_NCLOB", base.FormatNationalString);
        }
    }
}
