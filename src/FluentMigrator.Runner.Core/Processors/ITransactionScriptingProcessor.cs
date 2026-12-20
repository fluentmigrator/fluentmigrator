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

namespace FluentMigrator.Runner.Processors
{
    /// <summary>
    /// Implemented by a processor that can write transaction statements into a script.
    /// </summary>
    public interface ITransactionScriptingProcessor
    {
        /// <summary>
        /// Gets a value indicating whether, in preview mode, <see cref="IMigrationProcessor.BeginTransaction"/>,
        /// <see cref="IMigrationProcessor.CommitTransaction"/> and <see cref="IMigrationProcessor.RollbackTransaction"/>
        /// write the generator's transaction statements into the script without touching a connection.
        /// </summary>
        /// <remarks>
        /// <see cref="MigrationScopeHandler"/> gives such a processor real migration scopes in preview mode. Any other
        /// processor gets no-op scopes there, so that a preview never opens a connection to begin a transaction.
        /// </remarks>
        bool ScriptsTransactions { get; }
    }
}
