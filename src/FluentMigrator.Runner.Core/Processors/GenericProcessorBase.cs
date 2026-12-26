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

using System;
using System.Data;
using System.Data.Common;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;

using FluentMigrator.Runner.Initialization;

using JetBrains.Annotations;
using NotNullAttribute = JetBrains.Annotations.NotNullAttribute;

using Microsoft.Extensions.Logging;

namespace FluentMigrator.Runner.Processors
{
    /// <summary>
    /// Base class for generic database processors in FluentMigrator.
    /// </summary>
    public abstract class GenericProcessorBase : ProcessorBase
    {
        [NotNull, ItemCanBeNull]
        private readonly Lazy<DbProviderFactory> _dbProviderFactory;

        [NotNull, ItemCanBeNull]
        private readonly Lazy<IDbConnection> _lazyConnection;

        [CanBeNull]
        private IDbConnection _connection;

        private readonly bool _ownsFactoryConnection;

        private bool _disposed;

        [CanBeNull]
        private TransactionScriptWriter _transactionScript;

        /// <inheritdoc />
        [Obsolete("Use the constructor that accepts IMigrationConnectionFactory instead.")]
        protected GenericProcessorBase(
            [NotNull] Func<DbProviderFactory> factoryAccessor,
            [NotNull] IMigrationGenerator generator,
            [NotNull] ILogger logger,
            [NotNull] ProcessorOptions options,
            [NotNull] IConnectionStringAccessor connectionStringAccessor)
            : this(factoryAccessor, generator, logger, options, new ConnectionStringMigrationConnectionFactory(connectionStringAccessor))
        {
        }

        /// <inheritdoc />
        protected GenericProcessorBase(
            [NotNull] Func<DbProviderFactory> factoryAccessor,
            [NotNull] IMigrationGenerator generator,
            [NotNull] ILogger logger,
            [NotNull] ProcessorOptions options,
            [NotNull] IMigrationConnectionFactory connectionFactory)
            : base(generator, logger, options)
        {
            if (connectionFactory == null)
            {
                throw new ArgumentNullException(nameof(connectionFactory));
            }

            _dbProviderFactory = new Lazy<DbProviderFactory>(factoryAccessor.Invoke);
            _ownsFactoryConnection = connectionFactory.OwnsConnection;

            _lazyConnection = new Lazy<IDbConnection>(
                () =>
                {
                    if (DbProviderFactory == null)
                        return null;
                    
                    var connection = connectionFactory.CreateConnection(DbProviderFactory);
                    if (connection == null)
                    {
                        throw new InvalidOperationException(
                            $"The connection factory '{connectionFactory.GetType().FullName}' returned null from {nameof(IMigrationConnectionFactory.CreateConnection)}().");
                    }

                    if (connection.State != ConnectionState.Open)
                        connection.Open();
                    return connection;
                });
        }

        /// <summary>
        /// Gets the database connection.
        /// </summary>
        public IDbConnection Connection
        {
            get => _connection ?? _lazyConnection.Value;
            protected set => _connection = value;
        }

        /// <summary>
        /// Gets the current database transaction.
        /// </summary>
        [CanBeNull]
        public IDbTransaction Transaction { get; protected set; }

        /// <summary>
        /// Gets the database provider factory.
        /// </summary>
        [CanBeNull]
        protected DbProviderFactory DbProviderFactory => _dbProviderFactory.Value;

        /// <summary>
        /// Ensures the database connection is open.
        /// </summary>
        protected virtual void EnsureConnectionIsOpen()
        {
            if (Connection != null && Connection.State != ConnectionState.Open)
            {
                Connection.Open();
            }
        }

        /// <summary>
        /// Gets a value indicating whether this processor owns the connection it uses, and
        /// therefore may close and dispose it.
        /// </summary>
        /// <remarks>
        /// This is <c>false</c> when the connection was handed over by an
        /// <see cref="FluentMigrator.Runner.Initialization.IMigrationConnectionFactory"/> whose
        /// <see cref="FluentMigrator.Runner.Initialization.IMigrationConnectionFactory.OwnsConnection"/> is <c>false</c>.
        /// </remarks>
        protected bool OwnsConnection => _ownsFactoryConnection;

        /// <summary>
        /// Ensures the database connection is closed.
        /// </summary>
        /// <remarks>
        /// Connections owned by the caller are never closed.
        /// </remarks>
        protected virtual void EnsureConnectionIsClosed()
        {
            if (!_ownsFactoryConnection)
            {
                return;
            }

            if ((_connection != null || (_lazyConnection.IsValueCreated && Connection != null)) && Connection.State != ConnectionState.Closed)
            {
                Connection.Close();
            }
        }

        /// <summary>
        /// Gets or sets a value indicating whether beginning, committing and rolling back a transaction leave the log
        /// alone. The runner sets it while it tests the connection, because that transaction isn't part of any
        /// migration.
        /// </summary>
        internal bool SuppressTransactionLogging { get; set; }

        [NotNull]
        private TransactionScriptWriter TransactionScript =>
            _transactionScript ??= new TransactionScriptWriter(Generator, Logger, Options, () => DatabaseType);

        /// <inheritdoc />
        /// <remarks>
        /// <c>true</c> when the generator implements <see cref="Generators.ITransactionScriptGenerator"/>, knows whether
        /// DDL is rolled back (<see cref="Generators.ITransactionalDdlSupport"/>), and
        /// <see cref="ProcessorOptions.ScriptTransactions"/> is set: in preview mode this processor then writes the
        /// generator's transaction statements and never opens a connection to begin a transaction.
        /// </remarks>
        public override bool ScriptsTransactions => TransactionScript.Enabled;

        /// <inheritdoc />
        /// <remarks>
        /// In preview mode nothing is executed: the generator's begin statement, if any, is written into the script,
        /// and no connection is opened. Otherwise an ADO.NET transaction begins, and the same statement is logged.
        /// </remarks>
        public override void BeginTransaction()
        {
            if (Options.PreviewOnly)
            {
                TransactionScript.Begin();
                return;
            }

            if (Transaction != null) return;

            EnsureConnectionIsOpen();

            if (!SuppressTransactionLogging)
            {
                Logger.LogSay("Beginning Transaction");
            }

            Transaction = Connection?.BeginTransaction();

            if (!SuppressTransactionLogging)
            {
                TransactionScript.LogBegin();
            }
        }

        /// <inheritdoc />
        public override void RollbackTransaction()
        {
            if (Options.PreviewOnly)
            {
                TransactionScript.Rollback();
                return;
            }

            if (Transaction == null) return;

            if (!SuppressTransactionLogging)
            {
                Logger.LogSay("Rolling back transaction");
            }

            Transaction.Rollback();
            Transaction.Dispose();
            WasCommitted = true;
            Transaction = null;

            if (!SuppressTransactionLogging)
            {
                TransactionScript.LogRollback();
            }
        }

        /// <inheritdoc />
        public override void CommitTransaction()
        {
            if (Options.PreviewOnly)
            {
                TransactionScript.Commit();
                return;
            }

            if (Transaction == null) return;

            if (!SuppressTransactionLogging)
            {
                Logger.LogSay("Committing Transaction");
            }

            Transaction.Commit();
            Transaction.Dispose();
            WasCommitted = true;
            Transaction = null;

            if (!SuppressTransactionLogging)
            {
                TransactionScript.LogCommit();
            }
        }

        /// <inheritdoc />
        public override bool HasTransaction()
        {
            return Transaction is not null;
        }

        /// <summary>
        /// Logs a SQL statement, which is how it gets into a script.
        /// </summary>
        /// <param name="sql">The SQL statement.</param>
        /// <remarks>
        /// In preview mode, a processor that doesn't write transaction statements (<see cref="ScriptsTransactions"/> is
        /// <c>false</c>) says so in a comment before the first statement, unless
        /// <see cref="ProcessorOptions.ScriptTransactions"/> is off. Outside preview mode only the statement is logged.
        /// </remarks>
        protected void LogSql([StringSyntax("sql")] string sql)
        {
            if (Options.PreviewOnly && !ScriptsTransactions && !string.IsNullOrEmpty(sql))
            {
                TransactionScript.WriteNoTransactionsComment();
            }

            Logger.LogSql(sql);
        }

        /// <inheritdoc />
        protected override void Dispose(bool isDisposing)
        {
            if (!isDisposing || _disposed)
                return;

            _disposed = true;

            RollbackTransaction();

            if (!_ownsFactoryConnection)
            {
                // The connection is owned by the caller (for example an application-managed
                // connection handed to the runner), so it must neither be closed nor disposed.
                return;
            }

            EnsureConnectionIsClosed();
            if ((_connection != null || (_lazyConnection.IsValueCreated && Connection != null)))
            {
                Connection.Dispose();
            }
        }

        /// <summary>
        /// Creates a database command for the specified command text.
        /// </summary>
        /// <param name="commandText">The command text.</param>
        /// <returns>The database command.</returns>
        protected virtual IDbCommand CreateCommand(string commandText)
        {
            return CreateCommand(commandText, Connection, Transaction);
        }

        /// <summary>
        /// Creates a database command for the specified command text, connection, and transaction.
        /// </summary>
        /// <param name="commandText">The command text.</param>
        /// <param name="connection">The database connection.</param>
        /// <param name="transaction">The database transaction.</param>
        /// <returns>The database command.</returns>
        protected virtual IDbCommand CreateCommand(string commandText, IDbConnection connection, IDbTransaction transaction)
        {
            var result = CreateCommandCore(connection);

            if (transaction != null)
                result.Transaction = transaction;
            result.CommandText = commandText;

            if (Options.Timeout != null)
            {
                result.CommandTimeout = (int)Options.Timeout.Value.TotalSeconds;
            }

            return result;
        }

        [NotNull]
        private IDbCommand CreateCommandCore([CanBeNull] IDbConnection connection)
        {
            var providerFactory = DbProviderFactory;

            if (providerFactory != null)
            {
                var command = providerFactory.CreateCommand();
                Debug.Assert(command != null, nameof(command) + " != null");

                if (connection == null || TryAssignConnection(command, connection))
                {
                    return command;
                }

                // The connection was created by a custom IMigrationConnectionFactory for a
                // different ADO.NET provider than the one configured for this processor. Fall
                // back to a command created by the connection itself, so that the mismatch
                // doesn't surface as an obscure cast exception.
                command.Dispose();
            }

            if (connection == null)
            {
                throw new InvalidOperationException("DbProviderFactory not initialized.");
            }

            return connection.CreateCommand();
        }

        private static bool TryAssignConnection([NotNull] IDbCommand command, [NotNull] IDbConnection connection)
        {
            try
            {
                command.Connection = connection;
                return true;
            }
            catch (Exception ex) when (ex is InvalidCastException or ArgumentException or NotSupportedException)
            {
                return false;
            }
        }
    }
}
