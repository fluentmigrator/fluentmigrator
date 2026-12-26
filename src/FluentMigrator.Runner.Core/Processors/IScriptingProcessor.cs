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
    /// Implemented by a processor that writes what a script needs besides the SQL of its migrations: a header, and
    /// transaction statements.
    /// </summary>
    /// <remarks>
    /// The interface is optional. The runner asks nothing of a processor that doesn't implement it: its scripts have no
    /// header and no transaction statements, and its live runs are not affected.
    /// </remarks>
    public interface IScriptingProcessor
    {
        /// <summary>
        /// Writes the header of the script: the comments on running it, and the generator's prologue. The runner calls this
        /// before every migration and before it removes the version table, and only the first call writes anything.
        /// </summary>
        /// <remarks>
        /// This is separate from <see cref="IMigrationProcessor.BeginTransaction"/>, because a script needs its header even
        /// when none of its migrations runs in a transaction. An implementation must not open a connection. In a live run,
        /// it logs the header for the output file and executes nothing.
        /// </remarks>
        void WriteScriptHeader();

        /// <summary>
        /// Gets a value indicating whether, in preview mode, <see cref="IMigrationProcessor.BeginTransaction"/>,
        /// <see cref="IMigrationProcessor.CommitTransaction"/> and <see cref="IMigrationProcessor.RollbackTransaction"/>
        /// write the generator's transaction statements into the script without touching a connection.
        /// </summary>
        /// <remarks>
        /// <para>
        /// In preview mode the runner executes nothing; it only writes the SQL it would run into a script. The runner
        /// still asks <see cref="MigrationScopeHandler"/> for a transaction around each migration, and this property
        /// decides what it gets. When it is <c>true</c>, the handler gives the processor a real migration scope, which
        /// calls <see cref="IMigrationProcessor.BeginTransaction"/>, <see cref="IMigrationProcessor.CommitTransaction"/>
        /// and <see cref="IMigrationProcessor.RollbackTransaction"/>, and the processor answers by writing statements such
        /// as <c>BEGIN TRANSACTION;</c> and <c>COMMIT TRANSACTION;</c> into the script. When it is <c>false</c>, the
        /// handler gives a no-op scope, the processor's transaction methods are never called, and the script has no
        /// transaction statements, as before version 9.0.
        /// </para>
        /// <para>
        /// The property answers <c>true</c> only when two separate facts both hold:
        /// </para>
        /// <list type="bullet">
        /// <item><description>
        /// The processor's transaction methods are safe to call in preview mode: they write the statements and never
        /// open a connection. This is a property of the processor class. <see cref="GenericProcessorBase"/> and
        /// <see cref="ConnectionlessProcessor"/> are safe. A processor whose own overrides touch the connection is not:
        /// the Firebird processor, for example, closes its connection when it commits, so it returns <c>false</c>.
        /// Opening a connection here would bring back the failure that the no-op scope was introduced to prevent: a
        /// preview without a database stopping with a connection error.
        /// </description></item>
        /// <item><description>
        /// There is something to write: the processor's SQL generator implements
        /// <see cref="Generators.IScriptGenerator"/> and supplies the begin, commit and rollback statements for its
        /// database; its answer to <see cref="Generators.ITransactionalDdlSupport"/> is
        /// <see cref="Generators.TransactionalDdl.Yes"/>, so that a block protects something; and
        /// <see cref="ProcessorOptions.ScriptTransactions"/> is <c>true</c>, which it is unless the user asked for scripts
        /// without transaction statements. This is a property of the configuration.
        /// </description></item>
        /// </list>
        /// <para>
        /// The two facts are combined in one property on purpose. If the processor answered <c>true</c> while there was
        /// nothing to write, preview would get real scopes whose calls write nothing: harmless, but a change in behavior
        /// with no benefit. Combining them keeps preview exactly as it was for every processor and generator that hasn't
        /// opted in, so an implementation outside FluentMigrator should return <c>true</c> only when both facts hold.
        /// </para>
        /// </remarks>
        bool ScriptsTransactions { get; }
    }
}
