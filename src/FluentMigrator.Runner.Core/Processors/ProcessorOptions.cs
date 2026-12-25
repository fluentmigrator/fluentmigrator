#region License
//
// Copyright (c) 2018, Fluent Migrator Project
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

using FluentMigrator.Runner.Initialization;

namespace FluentMigrator.Runner.Processors
{
    /// <summary>
    /// Options for an <see cref="IMigrationProcessor"/>
    /// </summary>
#pragma warning disable 612
    public sealed class ProcessorOptions : IMigrationProcessorOptions
#pragma warning restore 612
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="ProcessorOptions"/> class.
        /// </summary>
        public ProcessorOptions()
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="ProcessorOptions"/> class.
        /// </summary>
        /// <param name="runnerContext">The runner context to get the values from</param>
        [Obsolete]
        public ProcessorOptions(IRunnerContext runnerContext)
        {
            SetValuesFrom(runnerContext);
        }

        /// <summary>
        /// Gets or sets the connection string (will not be used when <see cref="PreviewOnly"/> is active)
        /// </summary>
        public string ConnectionString { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether a preview-only mode is active
        /// </summary>
        public bool PreviewOnly { get; set; }

        /// <summary>
        /// Gets or sets the default command timeout
        /// </summary>
        public TimeSpan? Timeout { get; set; }

        /// <summary>
        /// Gets or sets the provider switches
        /// </summary>
        public string ProviderSwitches  { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the comments should be stripped
        /// </summary>
        public bool StripComments { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether scripts and the output of connected runs contain the generator's
        /// transaction statements.
        /// </summary>
        /// <remarks>
        /// <para>
        /// This one setting has two effects for a generator that implements
        /// <see cref="Generators.ITransactionScriptGenerator"/> and says, through
        /// <see cref="Generators.ITransactionalDdlSupport"/>, whether its database rolls DDL back:
        /// </para>
        /// <list type="bullet">
        /// <item><description>
        /// Preview and connectionless scripts. When <c>true</c> (the default), each migration, or the whole script with
        /// transaction per session, is wrapped in the database's begin and commit statements, after a header that says
        /// how to stop at the first error (and, on SQL Server, <c>SET XACT_ABORT ON;</c>). When <c>false</c>, scripts have
        /// no transaction statements and no header, as before version 9.0.
        /// </description></item>
        /// <item><description>
        /// The output of a connected run, which logs the same header and statements next to its ADO.NET transactions,
        /// so that the output can be run as a script. When <c>false</c>, a connected run logs only the
        /// <c>Beginning Transaction</c> and <c>Committing Transaction</c> comments. On SQL Server this differs from
        /// earlier versions too: before 9.0 the SQL Server processor always logged <c>BEGIN TRANSACTION</c> and
        /// <c>COMMIT TRANSACTION</c> in a connected run, and with this setting off it logs neither.
        /// </description></item>
        /// </list>
        /// <para>
        /// For any other generator (Firebird, SAP HANA and DB2 among the built-in ones) there are no statements to write.
        /// When <c>true</c>, a preview or connectionless script says so in a comment before its first statement. When
        /// <c>false</c>, it has no such comment.
        /// </para>
        /// </remarks>
        public bool ScriptTransactions { get; set; } = true;

        /// <inheritdoc />
        int? IMigrationProcessorOptions.Timeout => Timeout == null ? null : (int?) Timeout.Value.TotalSeconds;

        /// <summary>
        /// Sets the values from the given runner context
        /// </summary>
        /// <param name="runnerContext">The runner context</param>
        [Obsolete]
        public void SetValuesFrom(IRunnerContext runnerContext)
        {
            PreviewOnly = runnerContext.PreviewOnly;
            Timeout = runnerContext.Timeout == null
                ? null
                : (TimeSpan?)TimeSpan.FromSeconds(runnerContext.Timeout.Value);
            ProviderSwitches = runnerContext.ProviderSwitches;
            StripComments = runnerContext.StripComments;
            ConnectionString = runnerContext.Connection;
            StripComments = runnerContext.StripComments;
        }
    }
}
