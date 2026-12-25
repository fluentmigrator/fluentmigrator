#region License
// Copyright (c) 2007-2026, Fluent Migrator Project
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at http://www.apache.org/licenses/LICENSE-2.0
#endregion

using System;

namespace FluentMigrator
{
    /// <summary>
    /// A forward-only <see cref="InlineMigration"/> that throws on <see cref="Down"/>.
    /// </summary>
    public abstract class InlineForwardOnlyMigration : InlineMigration
    {
        /// <inheritdoc />
        public sealed override void Down() => throw new InvalidOperationException("Only forward migration is supported");
    }
}
