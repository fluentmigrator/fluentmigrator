#region License
//
// Copyright (c) 2026, Fluent Migrator Project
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

using FluentMigrator.Runner.Generators;

using JetBrains.Annotations;

using Microsoft.Extensions.Logging;

namespace FluentMigrator.Runner.Processors
{
    /// <summary>
    /// Writes what a SQL script needs around the statements of its migrations: the header, and the transaction statements
    /// if the database has them. It writes into the script in preview and connectionless mode, and into the log of a
    /// connected run.
    /// </summary>
    /// <remarks>
    /// Shared by <see cref="GenericProcessorBase"/> and <see cref="ConnectionlessProcessor"/>, so that both write the same
    /// script. The processors log the statements of the migrations themselves.
    /// </remarks>
    internal sealed class SqlScriptWriter
    {
        [CanBeNull] private readonly IScriptGenerator _generator;
        private readonly TransactionalDdl _transactionalDdl;
        [NotNull] private readonly ILogger _logger;
        [NotNull] private readonly ILogger _scriptHeaderLogger;
        [NotNull] private readonly Func<string> _databaseType;
        private readonly bool _enabled;
        private bool _headerWritten;

        public SqlScriptWriter(
            [NotNull] IMigrationGenerator generator,
            [NotNull] ILogger logger,
            [CanBeNull] ProcessorOptions options,
            [NotNull] Func<string> databaseType,
            [CanBeNull] ILogger scriptHeaderLogger = null)
        {
            _transactionalDdl = (generator as ITransactionalDdlSupport)?.TransactionalDdl ?? TransactionalDdl.Unknown;

            // The interface is optional for a generator from outside FluentMigrator, so this can be null.
            _enabled = options?.ScriptTransactions != false;
            _generator = _enabled ? generator as IScriptGenerator : null;
            _logger = logger;
            _scriptHeaderLogger = scriptHeaderLogger ?? logger;
            _databaseType = databaseType;
        }

        /// <summary>
        /// Gets a value indicating whether a scripted transaction is open.
        /// </summary>
        public bool IsTransactionOpen { get; private set; }

        /// <summary>
        /// Gets a value indicating whether transactions are written as begin and commit statements: the generator has them,
        /// and the database rolls DDL back with the transaction.
        /// </summary>
        /// <remarks>
        /// It decides both what a script contains and what a connected run logs. On a database whose DDL commits on its
        /// own (MySQL, Oracle, Snowflake, SAP HANA), a connected run still opens a real ADO.NET transaction, but logs
        /// no begin or commit statement for it, only the header's note that migrations aren't wrapped in transactions.
        /// That keeps the output of a connected run the same as the preview script, which has no blocks on such a
        /// database.
        /// </remarks>
        public bool WritesTransactions =>
            _transactionalDdl == TransactionalDdl.Yes && !string.IsNullOrEmpty(_generator?.GenerateCommitTransaction());

        /// <summary>
        /// Starts a transaction in the script, after its header: with transaction per session, the transaction begins before
        /// the runner reaches the first migration.
        /// </summary>
        public void BeginTransaction()
        {
            if (IsTransactionOpen)
            {
                return;
            }

            WriteHeader(executes: false);

            if (!WritesTransactions)
            {
                return;
            }

            WriteSql(_generator.GenerateBeginTransaction());
            IsTransactionOpen = true;
        }

        /// <summary>
        /// Commits the open scripted transaction.
        /// </summary>
        public void CommitTransaction()
        {
            if (!IsTransactionOpen)
            {
                return;
            }

            WriteSql(_generator.GenerateCommitTransaction());
            IsTransactionOpen = false;
        }

        /// <summary>
        /// Rolls the open scripted transaction back, when generating the script failed after it began.
        /// </summary>
        public void RollbackTransaction()
        {
            if (!IsTransactionOpen)
            {
                return;
            }

            WriteSql(_generator.GenerateRollbackTransaction());
            IsTransactionOpen = false;
        }

        /// <summary>
        /// Logs the begin statement for a transaction that a connected run began through ADO.NET, after the script's header,
        /// as <see cref="BeginTransaction"/> does, so that the output of a connected run is the script a preview writes.
        /// </summary>
        public void LogBeginTransaction()
        {
            WriteHeader(executes: true);

            if (WritesTransactions)
            {
                WriteSql(_generator.GenerateBeginTransaction());
            }
        }

        /// <summary>
        /// Logs the commit statement for a transaction that a connected run committed through ADO.NET.
        /// </summary>
        public void LogCommitTransaction()
        {
            if (WritesTransactions)
            {
                WriteSql(_generator.GenerateCommitTransaction());
            }
        }

        /// <summary>
        /// Logs the rollback statement for a transaction that a connected run rolled back through ADO.NET.
        /// </summary>
        public void LogRollbackTransaction()
        {
            if (WritesTransactions)
            {
                WriteSql(_generator.GenerateRollbackTransaction());
            }
        }

        /// <summary>
        /// Writes the script's header, the first time that it is called: the comments on running the script, then the
        /// generator's prologue, such as <c>SET XACT_ABORT ON;</c> on SQL Server.
        /// </summary>
        /// <param name="executes">
        /// <c>true</c> in a connected run. Its comments are logged as <see cref="RunnerEventIds.ScriptHeader"/>, so that they
        /// reach the output file and not the console.
        /// </param>
        /// <remarks>
        /// A preview script that has no transaction statements says so, and why if the generator doesn't implement
        /// <see cref="IScriptGenerator"/>. A connected run says nothing about either, because it has a real transaction and
        /// doesn't need the interface.
        /// </remarks>
        public void WriteHeader(bool executes)
        {
            if (!_enabled || _headerWritten)
            {
                return;
            }

            _headerWritten = true;

            Action<string> writeMessage = executes
                ? message =>
                {
                    if (_logger.IsEnabled(LogLevel.Information))
                    {
                        _scriptHeaderLogger.LogDebug(RunnerEventIds.ScriptHeader, message);
                    }
                }
                : message => _logger.LogSay(message);

            if (_transactionalDdl == TransactionalDdl.No)
            {
                writeMessage(
                    $"{_databaseType()} commits each DDL statement on its own, so the migrations in this script are not wrapped in transactions.");
            }
            else if (!WritesTransactions && !executes)
            {
                var noTransactions = _generator == null
                    ? $"This script has no transaction statements, because the SQL generator for {_databaseType()} doesn't implement {nameof(IScriptGenerator)}."
                    : $"This script has no transaction statements for {_databaseType()}.";
                writeMessage(
                    $"{noTransactions} An error partway can leave the earlier statements in place, so run it with a client that stops at the first error.");
            }

            if (!string.IsNullOrEmpty(_generator?.StopOnErrorAdvice))
            {
                writeMessage(_generator.StopOnErrorAdvice);
            }

            WriteSql(_generator?.GenerateScriptPrologue());
        }

        private void WriteSql([CanBeNull] string sql)
        {
            if (!string.IsNullOrEmpty(sql))
            {
                _logger.LogSql(sql);
            }
        }
    }
}
