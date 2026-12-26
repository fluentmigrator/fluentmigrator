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

using JetBrains.Annotations;

namespace FluentMigrator.Runner.Generators
{
    /// <summary>
    /// Implemented by a generator that can write transaction control statements into a script.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The runner decides when a transaction begins and ends; the generator says what to write. In preview mode, and
    /// in connectionless mode, the processor writes these statements into the script instead of opening a
    /// transaction. A connected run keeps using the ADO.NET transaction and only logs them, so that its output and a
    /// preview script contain the same statements.
    /// </para>
    /// <para>
    /// A script has nothing that catches an error and rolls back, so what happens after an error depends on the
    /// database and on the client that runs the script. <see cref="StopOnErrorAdvice"/> names the client setting that
    /// makes it stop at the first error.
    /// </para>
    /// <para>
    /// Whether scripts get these statements also depends on <see cref="ITransactionalDdlSupport"/>. With
    /// <see cref="TransactionalDdl.Yes"/>, each migration is wrapped in a block. With <see cref="TransactionalDdl.No"/>,
    /// it isn't, because a block around DDL that commits on its own would look like protection it doesn't give; the
    /// script says so in a comment.
    /// </para>
    /// <para>
    /// A generator that doesn't implement both interfaces, or answers <see cref="TransactionalDdl.Unknown"/>, keeps the
    /// output it had before, without transaction statements, and a script says so in a comment before its first statement.
    /// </para>
    /// </remarks>
    public interface ITransactionScriptGenerator
    {

        /// <summary>
        /// Gets the advice for the script's header comment on how to make the usual client stop at the first error.
        /// </summary>
        [CanBeNull]
        string StopOnErrorAdvice { get; }

        /// <summary>
        /// Generates the statements a script needs once, before its first transaction.
        /// </summary>
        /// <returns>The statements, or <c>null</c> when none are needed.</returns>
        [CanBeNull]
        string GenerateScriptPrologue();

        /// <summary>
        /// Generates the statement that starts a transaction.
        /// </summary>
        /// <returns>The statement, or <c>null</c> where a transaction starts implicitly.</returns>
        [CanBeNull]
        string GenerateBeginTransaction();

        /// <summary>
        /// Generates the statement that commits a transaction.
        /// </summary>
        /// <returns>The statement.</returns>
        [NotNull]
        string GenerateCommitTransaction();

        /// <summary>
        /// Generates the statement that rolls a transaction back.
        /// </summary>
        /// <returns>The statement.</returns>
        [NotNull]
        string GenerateRollbackTransaction();
    }
}
