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

        /// <summary>Initializes an inline migration without a version range.</summary>
        public InlineMigrationAttribute() { }

        /// <summary>Initializes an inline migration with a description.</summary>
        /// <param name="description">The description shared by the inline steps.</param>
        public InlineMigrationAttribute(string description) => Description = description;

        /// <summary>Initializes an inline migration with an inclusive version range.</summary>
        /// <param name="from">The first allowed version.</param>
        /// <param name="to">The last allowed version.</param>
        /// <param name="description">The description shared by the inline steps.</param>
        public InlineMigrationAttribute(long from, long to, string description = null) : this(from, to, TransactionBehavior.Default, description) { }

        /// <summary>Initializes an inline migration with a range and default transaction behavior.</summary>
        /// <param name="from">The first allowed version.</param>
        /// <param name="to">The last allowed version.</param>
        /// <param name="transactionBehavior">The transaction behavior used unless overridden by an Up step.</param>
        /// <param name="description">The description shared by the inline steps.</param>
        public InlineMigrationAttribute(long from, long to, TransactionBehavior transactionBehavior, string description = null)
        {
            _from = from;
            _to = to;
            TransactionBehavior = transactionBehavior;
            Description = description;
        }

        /// <summary>Gets or sets the inclusive lower bound for step versions.</summary>
        public long From { get => _from ?? 0; set => _from = value; }

        /// <summary>Gets or sets the inclusive upper bound for step versions.</summary>
        public long To { get => _to ?? 0; set => _to = value; }

        /// <summary>Gets or sets the transaction behavior inherited by steps without an override.</summary>
        public TransactionBehavior TransactionBehavior { get; set; }

        /// <summary>Gets or sets the description shared by the inline steps.</summary>
        public string Description { get; set; }

        /// <summary>Gets or sets whether the inline migration contains a breaking change.</summary>
        public bool BreakingChange { get; set; }

        /// <summary>Returns whether the configured version range is valid.</summary>
        public bool HasValidRange() => !_from.HasValue || !_to.HasValue || _from.Value <= _to.Value;

        /// <summary>Returns whether a step version is within the configured range.</summary>
        /// <param name="version">The step version to check.</param>
        public bool IsVersionInRange(long version) => (!_from.HasValue || version >= _from.Value) && (!_to.HasValue || version <= _to.Value);
    }
}
