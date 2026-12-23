#region License
// Copyright (c) 2007-2026, Fluent Migrator Project
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at http://www.apache.org/licenses/LICENSE-2.0
#endregion

using FluentMigrator.Infrastructure;

namespace FluentMigrator
{
    /// <summary>Fluent builder syntax for configuring an inline migration step.</summary>
    public interface IInlineMigrationSyntax : IFluentSyntax
    {
        /// <summary>Sets the unique migration version for this step.</summary>
        /// <param name="id">The step's migration version.</param>
        /// <returns>This builder.</returns>
        IInlineMigrationSyntax WithMigrationVersion(long id);

        /// <summary>Sets the transaction behavior for this step in both migration directions.</summary>
        /// <param name="transactionBehavior">The transaction behavior used by the runner.</param>
        /// <returns>This builder.</returns>
        IInlineMigrationSyntax WithTransactionBehavior(TransactionBehavior transactionBehavior);
    }
}
