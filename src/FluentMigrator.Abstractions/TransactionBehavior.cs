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

namespace FluentMigrator
{
    /// <summary>
    /// Whether a migration opens a transaction of its own.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The run's transaction mode decides the rest. With transaction per migration, the default, each
    /// <see cref="Default"/> migration runs in its own transaction and each <see cref="None"/> migration runs
    /// without one. With transaction per session (<c>RunnerOptions.TransactionPerSession</c>, <c>-m Session</c>
    /// in dotnet-fm, <c>--transaction-per-session</c> in Migrate.exe), the whole run is one transaction, and every
    /// migration runs inside it, whatever its transaction behavior. That includes maintenance migrations at every
    /// stage.
    /// </para>
    /// <para>
    /// So a statement that the database refuses to run in a transaction needs <see cref="None"/> and a run with
    /// transaction per migration. In a session run it fails, and the whole session rolls back. Which statements
    /// those are, and which databases commit DDL on their own, is recorded for each database in the
    /// <a href="https://github.com/fluentmigrator/fluentmigrator/blob/main/adr/proposed/TransactionalDataDefinitionLanguage.md">transactional DDL ADR</a>.
    /// </para>
    /// </remarks>
    public enum TransactionBehavior
    {
        /// <summary>
        /// The migration runs in a transaction, if the processor supports them: its own with transaction per
        /// migration, the session's with transaction per session.
        /// </summary>
        Default = 0,

        /// <summary>
        /// The migration doesn't open a transaction of its own. With transaction per migration it runs without
        /// one; with transaction per session it runs inside the session's transaction.
        /// </summary>
        None = 1
    }
}
