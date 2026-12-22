#region License
// Copyright (c) 2007-2026, Fluent Migrator Project
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at http://www.apache.org/licenses/LICENSE-2.0
#endregion

using System;

using FluentMigrator.Infrastructure;

namespace FluentMigrator
{
    /// <summary>The desired transaction mode for an inline migration step.</summary>
    public enum TransactionMode
    {
        Default = 0,
        TransactionPerMigration = 1,
        None = 2
    }

    /// <summary>Fluent builder syntax for configuring an inline migration step.</summary>
    public interface IInlineMigrationSyntax : IFluentSyntax
    {
        IInlineMigrationSyntax WithMigrationVersion(long id);
        IInlineMigrationSyntax WithMigrationVersion<TVersionId>(TVersionId id) where TVersionId : struct, IConvertible;
        IInlineMigrationSyntax WithTransactionMode(TransactionMode transactionMode);
    }
}
