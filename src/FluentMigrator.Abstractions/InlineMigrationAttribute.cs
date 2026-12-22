#region License
// Copyright (c) 2007-2026, Fluent Migrator Project
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at http://www.apache.org/licenses/LICENSE-2.0
#endregion

using System;

using JetBrains.Annotations;

namespace FluentMigrator
{
    /// <summary>Attribute for a migration class containing multiple inline versioned steps.</summary>
    [AttributeUsage(AttributeTargets.Class, Inherited = false)]
    [MeansImplicitUse]
    public class InlineMigrationAttribute : Attribute
    {
        private long? _from;
        private long? _to;

        public InlineMigrationAttribute() { }
        public InlineMigrationAttribute(string description) => Description = description;
        public InlineMigrationAttribute(long from, long to, string description = null) : this(from, to, TransactionBehavior.Default, description) { }
        public InlineMigrationAttribute(long from, long to, TransactionBehavior transactionBehavior, string description = null)
        {
            _from = from;
            _to = to;
            TransactionBehavior = transactionBehavior;
            Description = description;
        }

        public long From { get => _from ?? 0; set => _from = value; }
        public long To { get => _to ?? 0; set => _to = value; }
        public TransactionBehavior TransactionBehavior { get; set; }
        public string Description { get; set; }
        public bool BreakingChange { get; set; }

        public bool HasValidRange() => !_from.HasValue || !_to.HasValue || _from.Value <= _to.Value;
        public bool IsVersionInRange(long version) => (!_from.HasValue || version >= _from.Value) && (!_to.HasValue || version <= _to.Value);
    }
}
