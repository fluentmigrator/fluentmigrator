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

namespace FluentMigrator.Runner.Generators
{
    /// <summary>
    /// Implemented by a generator or a processor that knows whether its database rolls DDL statements back with the
    /// transaction they run in.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A generator answers for the database, and scripts use its answer. A processor answers for a live run: its options
    /// can change what happens there, as when the Firebird processor commits after each statement.
    /// <see cref="Processors.ProcessorBase"/> gives its generator's answer unless a processor overrides it.
    /// </para>
    /// <para>
    /// This is separate from <see cref="ITransactionScriptGenerator"/>, which says how to write a transaction: a
    /// generator can know the one without the other. When neither is implemented, the answer is
    /// <see cref="Generators.TransactionalDdl.Unknown"/>.
    /// </para>
    /// </remarks>
    public interface ITransactionalDdlSupport
    {
        /// <summary>
        /// Gets whether DDL statements are rolled back with the transaction they run in.
        /// </summary>
        TransactionalDdl TransactionalDdl { get; }
    }
}
