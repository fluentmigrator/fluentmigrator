#region License
// Copyright (c) 2007-2026, Fluent Migrator Project
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at http://www.apache.org/licenses/LICENSE-2.0
#endregion

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;

using FluentMigrator.Builders.Alter;
using FluentMigrator.Builders.Create;
using FluentMigrator.Builders.Delete;
using FluentMigrator.Builders.Execute;
using FluentMigrator.Builders.Update;
using FluentMigrator.Exceptions;
using FluentMigrator.Infrastructure;

using Microsoft.Extensions.DependencyInjection;

namespace FluentMigrator
{
    /// <summary>Provides the declaring migration type for an inline migration step.</summary>
    public interface IInlineMigrationInfo : IMigrationInfo
    {
        Type MigrationType { get; }
    }

    /// <summary>Base class for migrations that declare multiple independently versioned inline steps.</summary>
    public abstract class InlineMigration : Migration
    {
        private readonly object _inlineMutex = new();
        private IList<InlineStep> _recordingSteps;
        private IReadOnlyDictionary<long, InlineStep> _downStepsByVersion;

        public IInlineMigrationSyntax Inline(Action<ICreateExpressionRoot> action) => AddStep((m, _, __) => (action ?? throw new ArgumentNullException(nameof(action)))(m.Create));
        public IInlineMigrationSyntax Inline(Action<IUpdateExpressionRoot> action) => AddStep((m, _, __) => (action ?? throw new ArgumentNullException(nameof(action)))(m.Update));
        public IInlineMigrationSyntax Inline(Action<IDeleteExpressionRoot> action) => AddStep((m, _, __) => (action ?? throw new ArgumentNullException(nameof(action)))(m.Delete));
        public IInlineMigrationSyntax Inline(Action<IAlterExpressionRoot> action) => AddStep((m, _, __) => (action ?? throw new ArgumentNullException(nameof(action)))(m.Alter));
        public IInlineMigrationSyntax Inline(Action<IExecuteExpressionRoot> action) => AddStep((m, _, __) => (action ?? throw new ArgumentNullException(nameof(action)))(m.Execute));

        public IInlineMigrationSyntax Inline<
#if NET
            [System.Diagnostics.CodeAnalysis.DynamicallyAccessedMembers(System.Diagnostics.CodeAnalysis.DynamicallyAccessedMemberTypes.PublicConstructors)]
#endif
            TMigration>() where TMigration : IMigration =>
            AddStep((_, ctx, isUp) =>
            {
                var child = ctx.ServiceProvider != null
                    ? (IMigration)ActivatorUtilities.CreateInstance(ctx.ServiceProvider, typeof(TMigration))
                    : (IMigration)Activator.CreateInstance(typeof(TMigration));
                if (isUp) child.GetUpExpressions(ctx); else child.GetDownExpressions(ctx);
            });

        public IInlineMigrationSyntax Inline(IMigration migration)
        {
            if (migration == null) throw new ArgumentNullException(nameof(migration));
            return AddStep((_, ctx, isUp) => { if (isUp) migration.GetUpExpressions(ctx); else migration.GetDownExpressions(ctx); });
        }

        public override void GetUpExpressions(IMigrationContext context)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            foreach (var step in RecordSteps(Up)) ExecuteStep(step, context, isUp: true);
        }

        public override void GetDownExpressions(IMigrationContext context)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            foreach (var step in RecordSteps(Down)) ExecuteStep(step, context, isUp: false);
        }

        public IReadOnlyList<IMigrationInfo> GetMigrationInfos()
        {
            var migrationType = GetType();
            var attribute = migrationType.GetCustomAttribute<InlineMigrationAttribute>();
            var steps = RecordSteps(Up);
            var traits = migrationType.GetCustomAttributes<MigrationTraitAttribute>(true);
            var infos = new List<IMigrationInfo>(steps.Count);
            foreach (var step in steps)
            {
                var behavior = step.TransactionMode switch
                {
                    TransactionMode.None => TransactionBehavior.None,
                    TransactionMode.TransactionPerMigration => TransactionBehavior.Default,
                    _ => attribute?.TransactionBehavior ?? TransactionBehavior.Default,
                };
                var info = new InlineMigrationInfo(step.Version, attribute?.Description, behavior, attribute?.BreakingChange ?? false, migrationType, new InlineStepMigration(this, step));
                foreach (var trait in traits) info.AddTrait(trait.Name, trait.Value);
                infos.Add(info);
            }
            return infos;
        }

        private InlineStep AddStep(Action<InlineMigration, IMigrationContext, bool> execute)
        {
            if (_recordingSteps == null) throw new InvalidOperationException($"{nameof(Inline)} can only be called within {nameof(Up)}() or {nameof(Down)}().");
            var step = new InlineStep(execute);
            _recordingSteps.Add(step);
            return step;
        }

        private IReadOnlyList<InlineStep> RecordSteps(Action collect)
        {
            var attribute = GetType().GetCustomAttribute<InlineMigrationAttribute>();
            if (attribute != null && !attribute.HasValidRange())
                throw new InvalidOperationException($"Invalid inline migration range in {GetType().Name}: From ({attribute.From}) cannot exceed To ({attribute.To}).");
            lock (_inlineMutex)
            {
                var steps = new List<InlineStep>();
                _recordingSteps = steps;
                try { collect(); } finally { _recordingSteps = null; }
                var seen = new HashSet<long>();
                foreach (var step in steps)
                {
                    if (!step.HasVersion) throw new InvalidOperationException($"An inline migration step in {GetType().Name} must call {nameof(IInlineMigrationSyntax.WithMigrationVersion)}.");
                    if (!seen.Add(step.Version)) throw new DuplicateMigrationException($"Duplicate migration version {step.Version} in {GetType().Name}.");
                    if (attribute != null && !attribute.IsVersionInRange(step.Version))
                        throw new InvalidOperationException($"Inline migration version {step.Version} in {GetType().Name} is outside the declared range [{attribute.From}, {attribute.To}].");
                }
                return steps;
            }
        }

        private void ExecuteStep(InlineStep step, IMigrationContext context, bool isUp)
        {
            lock (_inlineMutex)
            {
                SetExecutionContext(context);
                try { step.Execute(this, context, isUp); } finally { SetExecutionContext(null); }
            }
        }

        private void ExecuteDownStep(long version, IMigrationContext context)
        {
            if (this is InlineForwardOnlyMigration) { Down(); return; }
            lock (_inlineMutex)
            {
                if (_downStepsByVersion == null)
                {
                    var map = new Dictionary<long, InlineStep>();
                    foreach (var step in RecordSteps(Down)) map[step.Version] = step;
                    _downStepsByVersion = map;
                }
                if (_downStepsByVersion.TryGetValue(version, out var downStep)) ExecuteStep(downStep, context, isUp: false);
            }
        }

        private sealed class InlineStep : IInlineMigrationSyntax
        {
            public InlineStep(Action<InlineMigration, IMigrationContext, bool> execute) => Execute = execute;
            public Action<InlineMigration, IMigrationContext, bool> Execute { get; }
            public long Version { get; private set; }
            public bool HasVersion { get; private set; }
            public TransactionMode TransactionMode { get; private set; }
            public IInlineMigrationSyntax WithMigrationVersion(long id) { Version = id; HasVersion = true; return this; }
            public IInlineMigrationSyntax WithMigrationVersion<TVersionId>(TVersionId id) where TVersionId : struct, IConvertible =>
                id is bool or char or DateTime ? throw new ArgumentException($"Unsupported version type '{typeof(TVersionId).Name}'.", nameof(id)) : WithMigrationVersion(Convert.ToInt64(id, CultureInfo.InvariantCulture));
            public IInlineMigrationSyntax WithTransactionMode(TransactionMode transactionMode) { TransactionMode = transactionMode; return this; }
        }

        private sealed class InlineStepMigration : IMigration
        {
            private readonly InlineMigration _owner;
            private readonly InlineStep _step;
            public InlineStepMigration(InlineMigration owner, InlineStep step) { _owner = owner; _step = step; }
            public string ConnectionString => _owner.ConnectionString;
            public void GetUpExpressions(IMigrationContext context) => _owner.ExecuteStep(_step, context, isUp: true);
            public void GetDownExpressions(IMigrationContext context) => _owner.ExecuteDownStep(_step.Version, context);
        }

        private sealed class InlineMigrationInfo : IInlineMigrationInfo
        {
            private readonly Dictionary<string, object> _traits = new();
            public InlineMigrationInfo(long version, string description, TransactionBehavior transactionBehavior, bool isBreakingChange, Type migrationType, IMigration migration)
            { Version = version; Description = description; TransactionBehavior = transactionBehavior; IsBreakingChange = isBreakingChange; MigrationType = migrationType; Migration = migration; }
            public long Version { get; }
            public string Description { get; }
            public TransactionBehavior TransactionBehavior { get; }
            public IMigration Migration { get; }
            public bool IsBreakingChange { get; }
            public Type MigrationType { get; }
            public object Trait(string name) => _traits.TryGetValue(name, out var value) ? value : null;
            public bool HasTrait(string name) => _traits.ContainsKey(name);
            public string GetName() => $"{Version}: {MigrationType.Name}";
            public void AddTrait(string name, object value) => _traits.Add(name, value);
        }
    }
}
