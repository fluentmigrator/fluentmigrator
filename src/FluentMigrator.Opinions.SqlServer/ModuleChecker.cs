#region License
// Copyright (c) 2024, Fluent Migrator Project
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
using System.Data;
using System.Data.Common;
using System.IO;
using System.Linq;

namespace FluentMigrator.Opinions.SqlServer
{
    /// <summary>
    /// Finds the stored procedures, views, functions and triggers that refer to something that doesn't exist.
    /// </summary>
    public static class ModuleChecker
    {
        private const string RequirementsSql = @"SELECT CASE
    WHEN NOT EXISTS (SELECT * FROM sys.all_columns WHERE object_id = OBJECT_ID(N'sys.dm_sql_referenced_entities') AND name = N'is_incomplete') THEN 1
    WHEN HAS_PERMS_BY_NAME(QUOTENAME(DB_NAME()), N'DATABASE', N'VIEW DEFINITION') = 0 THEN 2
    ELSE 0
END";

        /// <summary>
        /// The last message when the server has described all errors of a module.
        /// </summary>
        private const string ErrorsAreComplete = "FluentMigrator: these are all errors of the module";

        // Error 2020 only says that there are other errors. Its text depends on the language of the session.
        // With XACT_ABORT ON, it would end the batch. The setting changes back afterwards, because parameters make this sp_executesql.
        private const string ErrorsSql = "SET XACT_ABORT OFF; "
            + "SELECT referenced_id FROM sys.dm_sql_referenced_entities(@module, @class); "
            + "IF @@ERROR = 2020 RAISERROR(N'" + ErrorsAreComplete + "', 16, 1);";

        private static readonly Lazy<string> s_sql = new Lazy<string>(ReadSql);

        /// <summary>
        /// Checks all modules in the current database. This doesn't change the database.
        /// </summary>
        /// <param name="connection">An open connection to SQL Server 2016 SP2 or later</param>
        /// <param name="transaction">The transaction of the connection, if there is one. It stays usable.</param>
        /// <param name="commandTimeout">The time in seconds to wait for each command, or <c>null</c> for the connection's default</param>
        /// <returns>The broken modules, and what can't be checked</returns>
        /// <remarks>
        /// <para>
        /// The user needs the permission <c>VIEW DEFINITION</c> on the database, and <c>SELECT</c> on
        /// <c>sys.sql_expression_dependencies</c>. Members of <c>db_owner</c> have both.
        /// </para>
        /// <para>
        /// SQL that a module runs as text can't be checked, and isn't reported. A module that uses <c>OPENQUERY</c>
        /// makes SQL Server connect to the linked server.
        /// </para>
        /// <para>
        /// Refresh the views that use <c>SELECT *</c> first, with <c>sp_refreshsqlmodule</c>. SQL Server stores the columns of
        /// a view, and doesn't update them when the table changes. Until the view is refreshed, a module that reads a dropped
        /// column through the view can be missing from the result, and a module that is valid can be reported.
        /// </para>
        /// </remarks>
        /// <exception cref="NotSupportedException">The server is older than SQL Server 2016 SP2</exception>
        /// <exception cref="InvalidOperationException">The user doesn't have the permission <c>VIEW DEFINITION</c> on the database</exception>
        public static ModuleCheckResult Check(IDbConnection connection, IDbTransaction transaction = null, int? commandTimeout = null)
        {
            if (connection == null)
            {
                throw new ArgumentNullException(nameof(connection));
            }

            using (var command = CreateCommand(connection, transaction, commandTimeout))
            {
                command.CommandText = RequirementsSql;
                switch (Convert.ToInt32(command.ExecuteScalar()))
                {
                    case 1:
                        throw new NotSupportedException("Checking modules needs SQL Server 2016 SP2 or later.");
                    case 2:
                        throw new InvalidOperationException("Checking modules needs the permission VIEW DEFINITION on the database. Without it, SQL Server hides modules.");
                }
            }

            var findings = new List<Finding>();
            using (var command = CreateCommand(connection, transaction, commandTimeout))
            {
                command.CommandText = s_sql.Value;
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        findings.Add(new Finding(reader));
                    }
                }
            }

            // GroupBy keeps the order.
            return new ModuleCheckResult(findings
                .GroupBy(f => (f.Module, f.ModuleType, f.ModuleClass))
                .SelectMany(module => GetProblems(
                    module.ToList(),
                    () => GetErrors(connection, transaction, commandTimeout, module.Key.Module, module.Key.ModuleClass))));
        }

        private static IEnumerable<ModuleProblem> GetProblems(IReadOnlyList<Finding> findings, Func<IReadOnlyList<string>> getErrors)
        {
            var problems = findings.Where(f => f.Problem != null).Select(f => f.Problem).ToList();
            var isIncomplete = findings.Any(f => f.Result == "incomplete");

            // SQL Server can't resolve the statements that use an unavailable database. That says nothing about the module.
            if (!isIncomplete || findings.Any(f => f.Result == "offline"))
            {
                return problems;
            }

            var first = findings[0];
            var errors = getErrors();
            var isExplained = errors.Count > 0 || problems.Any(p => p.Kind == ModuleProblemKind.MissingObject);
            problems.AddRange(errors.Select(e => first.CreateProblem(ModuleProblemKind.UnresolvedStatement, null, e)));
            if (findings.Any(f => f.Result == "temporary"))
            {
                return problems;
            }

            // A single name is a missing table if nothing else explains why the module is incomplete.
            // Otherwise it can also be an alias: UPDATE o SET ... FROM dbo.Orders AS o.
            var names = findings.Where(f => f.Result == "single name").Select(f => f.ReferencedName).ToList();
            if (names.Count == 1 && !isExplained)
            {
                problems.Add(first.CreateProblem(ModuleProblemKind.MissingObject, names[0], $"{names[0]} doesn't exist"));
            }
            else if (names.Count > 0)
            {
                problems.AddRange(names.Select(n => first.CreateProblem(
                    ModuleProblemKind.UnresolvedStatement,
                    n,
                    $"{n} doesn't exist, or is an alias in a statement that SQL Server can't resolve")));
            }
            else if (!isExplained)
            {
                problems.Add(first.CreateProblem(ModuleProblemKind.UnresolvedStatement, null, "SQL Server can't resolve a statement, and doesn't say why"));
            }

            return problems;
        }

        /// <summary>
        /// Gets SQL Server's own messages, such as <c>Invalid column name 'Total'.</c>
        /// </summary>
        /// <remarks>
        /// Outside <c>TRY</c>, the function raises these errors. They don't end the transaction.
        /// </remarks>
        private static IReadOnlyList<string> GetErrors(
            IDbConnection connection,
            IDbTransaction transaction,
            int? commandTimeout,
            string module,
            string moduleClass)
        {
            using (var command = CreateCommand(connection, transaction, commandTimeout))
            {
                command.CommandText = ErrorsSql;
                AddParameter(command, "@module", module);
                AddParameter(command, "@class", moduleClass);
                try
                {
                    command.ExecuteNonQuery();
                    return Array.Empty<string>();
                }
                catch (DbException exception) when (exception.Message.EndsWith(ErrorsAreComplete, StringComparison.Ordinal))
                {
                    // Each error is a line. The last two are error 2020 and ErrorsAreComplete.
                    var lines = exception.Message.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                    return lines.Take(lines.Length - 2).Distinct().ToList();
                }
            }
        }

        private static IDbCommand CreateCommand(IDbConnection connection, IDbTransaction transaction, int? commandTimeout)
        {
            var command = connection.CreateCommand();
            command.Transaction = transaction;
            if (commandTimeout.HasValue)
            {
                command.CommandTimeout = commandTimeout.Value;
            }

            return command;
        }

        private static void AddParameter(IDbCommand command, string name, string value)
        {
            var parameter = command.CreateParameter();
            parameter.ParameterName = name;
            parameter.Value = value;
            command.Parameters.Add(parameter);
        }

        private static string ReadSql()
        {
            using (var stream = typeof(ModuleChecker).Assembly.GetManifestResourceStream("CheckModules.sql"))
            using (var reader = new StreamReader(stream ?? throw new InvalidOperationException("CheckModules.sql is missing")))
            {
                return reader.ReadToEnd();
            }
        }

        /// <summary>
        /// A row of the result of CheckModules.sql.
        /// </summary>
        private sealed class Finding
        {
            public Finding(IDataRecord record)
            {
                Module = record.GetString(0);
                ModuleType = record.GetString(1);
                ModuleClass = record.GetString(2);
                ReferencedName = record.IsDBNull(3) ? null : record.GetString(3);
                Result = record.GetString(4);
                Problem = CreateProblem(record.IsDBNull(5) ? null : record.GetString(5));
            }

            public string Module { get; }

            public string ModuleType { get; }

            public string ModuleClass { get; }

            public string ReferencedName { get; }

            public string Result { get; }

            /// <summary>
            /// Gets the problem, or <c>null</c> if it takes more than this row to describe it.
            /// </summary>
            public ModuleProblem Problem { get; }

            public ModuleProblem CreateProblem(ModuleProblemKind kind, string referencedName, string message)
                => new ModuleProblem(Module, ModuleType, kind, referencedName, message);

            private ModuleProblem CreateProblem(string detail)
            {
                switch (Result)
                {
                    case "missing":
                        return CreateProblem(ModuleProblemKind.MissingObject, ReferencedName, $"{ReferencedName} doesn't exist");
                    case "missing target":
                        return CreateProblem(ModuleProblemKind.MissingObject, ReferencedName, $"{ReferencedName} is a synonym for {detail}, which doesn't exist");
                    case "not executable":
                        return CreateProblem(ModuleProblemKind.UnresolvedStatement, ReferencedName, $"EXEC can't run {ReferencedName}, because it isn't a procedure ({detail})");
                    case "linked server":
                        return CreateProblem(ModuleProblemKind.NotChecked, ReferencedName, $"{ReferencedName} is on a linked server");
                    case "no access":
                        return CreateProblem(ModuleProblemKind.NotChecked, ReferencedName, $"{ReferencedName} is in another database, where the current user can't see whether it exists");
                    case "offline":
                        return CreateProblem(ModuleProblemKind.NotChecked, ReferencedName, $"{ReferencedName} is in a database that isn't online");
                    case "temporary":
                        return CreateProblem(ModuleProblemKind.NotChecked, ReferencedName, $"{ReferencedName} is in tempdb");
                    case "error":
                        return CreateProblem(ModuleProblemKind.NotChecked, null, detail);
                    case "incomplete":
                    case "single name":
                        return null;
                    default:
                        throw new InvalidOperationException($"Unknown result: {Result}");
                }
            }
        }
    }
}
