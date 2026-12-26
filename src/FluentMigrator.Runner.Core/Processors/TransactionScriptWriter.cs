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
    /// Writes a generator's transaction statements: into a script in preview and connectionless mode, and into the log
    /// of a connected run. Shared by <see cref="GenericProcessorBase"/> and <see cref="ConnectionlessProcessor"/>, so
    /// that both write the same script.
    /// </summary>
    internal sealed class TransactionScriptWriter
    {
        [CanBeNull] private readonly ITransactionScriptGenerator _generator;
        private readonly bool _transactionsRequested;
        private readonly TransactionalDdl _transactionalDdl;
        [NotNull] private readonly ILogger _logger;
        [NotNull] private readonly Func<string> _databaseType;
        private bool _headerWritten;

        public TransactionScriptWriter(
            [NotNull] IMigrationGenerator generator,
            [NotNull] ILogger logger,
            [CanBeNull] ProcessorOptions options,
            [NotNull] Func<string> databaseType)
        {
            _transactionalDdl = (generator as ITransactionalDdlSupport)?.TransactionalDdl ?? TransactionalDdl.Unknown;

            // Without an answer, a script could claim neither that a block protects a migration nor that DDL commits on
            // its own, so it gets no transaction statements at all.
            _transactionsRequested = options?.ScriptTransactions != false;
            _generator = !_transactionsRequested || _transactionalDdl == TransactionalDdl.Unknown
                ? null
                : generator as ITransactionScriptGenerator;
            _logger = logger;
            _databaseType = databaseType;
        }

        /// <summary>
        /// Gets a value indicating whether scripts get anything from the generator: blocks, or the comment that says
        /// why there are none.
        /// </summary>
        public bool Enabled => _generator != null;

        /// <summary>
        /// Gets a value indicating whether a scripted transaction is open.
        /// </summary>
        public bool IsOpen { get; private set; }

        /// <summary>
        /// Gets a value indicating whether transactions are written as begin and commit statements: the writer is
        /// enabled and the database rolls DDL back with the transaction.
        /// </summary>
        /// <remarks>
        /// It decides both what a script contains and what a connected run logs. On a database whose DDL commits on its
        /// own (MySQL, Oracle, Snowflake, SAP HANA), a connected run still opens a real ADO.NET transaction, but logs
        /// no begin or commit statement for it, only the header's note that migrations aren't wrapped in transactions.
        /// That keeps the output of a connected run the same as the preview script, which has no blocks on such a
        /// database.
        /// </remarks>
        private bool WritesBlocks => _generator != null && _transactionalDdl == TransactionalDdl.Yes;

        /// <summary>
        /// Starts a transaction in the script. The first call also writes the script's header.
        /// </summary>
        public void Begin()
        {
            if (_generator == null || IsOpen)
            {
                return;
            }

            WriteHeader(message => _logger.LogSay(message));

            if (!WritesBlocks)
            {
                return;
            }

            WriteSql(_generator.GenerateBeginTransaction());
            IsOpen = true;
        }

        /// <summary>
        /// Commits the open scripted transaction.
        /// </summary>
        public void Commit()
        {
            if (!IsOpen)
            {
                return;
            }

            WriteSql(_generator.GenerateCommitTransaction());
            IsOpen = false;
        }

        /// <summary>
        /// Rolls the open scripted transaction back, when generating the script failed after it began.
        /// </summary>
        public void Rollback()
        {
            if (!IsOpen)
            {
                return;
            }

            WriteSql(_generator.GenerateRollbackTransaction());
            IsOpen = false;
        }

        /// <summary>
        /// Logs the begin statement for a transaction that a connected run began through ADO.NET. The first call also
        /// writes the script's header, as <see cref="Begin"/> does, so that the output of a connected run is the script a
        /// preview writes: on SQL Server, <c>SET XACT_ABORT ON;</c> before the first transaction.
        /// The header's messages are logged as <see cref="RunnerEventIds.ScriptHeader"/>, so that they reach the output file
        /// and not the console.
        /// </summary>
        public void LogBegin()
        {
            if (_generator == null)
            {
                return;
            }

            WriteHeader(message => _logger.LogInformation(RunnerEventIds.ScriptHeader, message));

            if (WritesBlocks)
            {
                WriteSql(_generator.GenerateBeginTransaction());
            }
        }

        /// <summary>
        /// Logs the commit statement for a transaction that a connected run committed through ADO.NET.
        /// </summary>
        public void LogCommit()
        {
            if (WritesBlocks)
            {
                WriteSql(_generator.GenerateCommitTransaction());
            }
        }

        /// <summary>
        /// Logs the rollback statement for a transaction that a connected run rolled back through ADO.NET.
        /// </summary>
        public void LogRollback()
        {
            if (WritesBlocks)
            {
                WriteSql(_generator.GenerateRollbackTransaction());
            }
        }

        /// <summary>
        /// Writes, once per script, the comment that says the script has no transaction statements. A processor that
        /// doesn't script transactions calls it before each statement it writes into a script.
        /// </summary>
        /// <remarks>
        /// It writes nothing when <see cref="ProcessorOptions.ScriptTransactions"/> is off: the user asked for a script
        /// without transaction statements, so there is nothing to point out.
        /// </remarks>
        public void WriteNoTransactionsComment()
        {
            if (!_transactionsRequested || _headerWritten)
            {
                return;
            }

            _headerWritten = true;
            _logger.LogSay(
                $"This script has no transaction statements for {_databaseType()}. An error partway can leave the earlier statements in place, so run it with a client that stops at the first error.");
        }

        private void WriteHeader(Action<string> writeMessage)
        {
            if (_headerWritten)
            {
                return;
            }

            _headerWritten = true;

            if (!WritesBlocks)
            {
                writeMessage(
                    $"{_databaseType()} commits each DDL statement on its own, so the migrations in this script are not wrapped in transactions.");
            }

            if (!string.IsNullOrEmpty(_generator.StopOnErrorAdvice))
            {
                writeMessage(_generator.StopOnErrorAdvice);
            }

            if (WritesBlocks)
            {
                WriteSql(_generator.GenerateScriptPrologue());
            }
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
