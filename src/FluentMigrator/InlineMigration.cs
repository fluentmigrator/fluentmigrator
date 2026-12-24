#region License
// Copyright (c) 2007-2026, Fluent Migrator Project
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at http://www.apache.org/licenses/LICENSE-2.0
#endregion

using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;

using FluentMigrator.Exceptions;
using FluentMigrator.Infrastructure;

using Microsoft.Extensions.DependencyInjection;

[assembly: InternalsVisibleTo("FluentMigrator.Runner.Core, PublicKey=0024000004800000940000000602000000240000525341310004000001000100031BDD3928EB5929BDA0A48FFE9BB72644774B183D64754CD49F9641457D9CEACECEF937AECD45DFB74A728C9F542E076E133483FD5C7B272C1881800AC26CA6D7DCEABF717459466BDA843D5201AEADB3995359363075CAB23B1382D94568CFE53B051B16574ED92F99AA589049D2835B0077969BDA01B3FBF6E549F7C56DB6")]

namespace FluentMigrator
{
    /// <summary>Provides the declaring migration type for an inline migration step.</summary>
    public interface IInlineMigrationInfo : IMigrationInfo
    {
        /// <summary>Gets the migration class that declared this step.</summary>
        Type MigrationType { get; }
    }

    internal interface IInlineStepMigration : IMigration
    {
        Type MigrationType { get; }
    }

    /// <summary>Base class for migrations that declare multiple independently versioned inline steps.</summary>
    /// <remarks>
    /// The runner calls <c>Up()</c> while discovering versions. Declare migration expressions
    /// inside <see cref="Inline(Action)"/> so they are recorded for execution instead of evaluated
    /// during discovery.
    /// </remarks>
    public abstract class InlineMigration : Migration
    {
        private readonly object _inlineMutex = new();
        private IList<InlineStep> _recordingSteps;
        private IReadOnlyDictionary<long, InlineStep> _downStepsByVersion;
        private IReadOnlyList<InlineStep> _downSteps;

        /// <summary>Declares a versioned step using this migration's expression roots.</summary>
        /// <param name="action">Expressions to execute for this step.</param>
        /// <returns>The syntax used to configure the step.</returns>
        public IInlineMigrationSyntax Inline(Action action)
        {
            if (action == null) throw new ArgumentNullException(nameof(action));
            return AddStep((_, __, ___) => action());
        }

        /// <summary>Declares a step by executing a child migration in the current context.</summary>
        /// <typeparam name="TMigration">The child migration type.</typeparam>
        /// <returns>The syntax used to configure the step.</returns>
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

        /// <summary>Declares a step by executing a child migration in the current context.</summary>
        /// <param name="migration">The child migration instance.</param>
        /// <returns>The syntax used to configure the step.</returns>
        public IInlineMigrationSyntax Inline(IMigration migration)
        {
            if (migration == null) throw new ArgumentNullException(nameof(migration));
            return AddStep((_, ctx, isUp) => { if (isUp) migration.GetUpExpressions(ctx); else migration.GetDownExpressions(ctx); });
        }

        /// <inheritdoc />
        public override void GetUpExpressions(IMigrationContext context)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            foreach (var step in RecordSteps(Up)) ExecuteStep(step, context, isUp: true);
        }

        /// <inheritdoc />
        public override void GetDownExpressions(IMigrationContext context)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (this is InlineForwardOnlyMigration) { Down(); return; }
            lock (_inlineMutex)
            {
                var downStepsByVersion = GetDownStepsByVersion();
                foreach (var upStep in RecordSteps(Up))
                {
                    if (!downStepsByVersion.ContainsKey(upStep.Version))
                        throw MissingDownStep(upStep.Version);
                }
                foreach (var step in _downSteps) ExecuteStep(step, context, isUp: false);
            }
        }

        /// <summary>Creates migration metadata for each step declared by <c>Up()</c>.</summary>
        /// <returns>The migration metadata for the declared steps.</returns>
        internal IReadOnlyList<IMigrationInfo> GetMigrationInfos()
        {
            var migrationType = GetType();
            var attribute = migrationType.GetCustomAttribute<InlineMigrationAttribute>();
            var steps = RecordSteps(Up);
            var traits = migrationType.GetCustomAttributes<MigrationTraitAttribute>(true);
            var infos = new List<IMigrationInfo>(steps.Count);
            foreach (var step in steps)
            {
                var behavior = step.TransactionBehavior
                    ?? attribute?.TransactionBehavior
                    ?? TransactionBehavior.Default;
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
                try
                {
                    collect();
                }
                catch (InvalidOperationException exception) when (exception.Message == "The context is not set")
                {
                    throw new InvalidOperationException(
                        $"Do not create migration expressions directly in {GetType().Name}. Declare them inside {nameof(Inline)}(...) instead.",
                        exception);
                }
                finally
                {
                    _recordingSteps = null;
                }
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
                var downStepsByVersion = GetDownStepsByVersion();
                if (!downStepsByVersion.TryGetValue(version, out var downStep))
                    throw MissingDownStep(version);
                ExecuteStep(downStep, context, isUp: false);
            }
        }

        private IReadOnlyDictionary<long, InlineStep> GetDownStepsByVersion()
        {
            if (_downStepsByVersion != null) return _downStepsByVersion;

            var upVersions = new HashSet<long>();
            foreach (var upStep in RecordSteps(Up)) upVersions.Add(upStep.Version);
            var downSteps = RecordSteps(Down);
            var map = new Dictionary<long, InlineStep>();
            foreach (var step in downSteps)
            {
                if (!upVersions.Contains(step.Version))
                    throw new InvalidOperationException($"Down() in {GetType().Name} declares version {step.Version}, which is not declared by Up().");
                if (step.TransactionBehavior.HasValue)
                    throw new InvalidOperationException($"Transaction behavior for version {step.Version} in {GetType().Name} must be configured on the Up() step, not Down().");
                map.Add(step.Version, step);
            }
            _downSteps = downSteps;
            _downStepsByVersion = map;
            return map;
        }

        private InvalidOperationException MissingDownStep(long version) =>
            new($"Down() in {GetType().Name} has no step for version {version}; declare a matching no-op step if no rollback expression is needed.");

        private sealed class InlineStep : IInlineMigrationSyntax
        {
            public InlineStep(Action<InlineMigration, IMigrationContext, bool> execute) => Execute = execute;
            public Action<InlineMigration, IMigrationContext, bool> Execute { get; }
            public long Version { get; private set; }
            public bool HasVersion { get; private set; }
            public TransactionBehavior? TransactionBehavior { get; private set; }
            public IInlineMigrationSyntax WithMigrationVersion(long id) { Version = id; HasVersion = true; return this; }
            public IInlineMigrationSyntax WithTransactionBehavior(TransactionBehavior transactionBehavior) { TransactionBehavior = transactionBehavior; return this; }
        }

        private sealed class InlineStepMigration : IInlineStepMigration
        {
            private readonly InlineMigration _owner;
            private readonly InlineStep _step;
            public InlineStepMigration(InlineMigration owner, InlineStep step) { _owner = owner; _step = step; }
            public Type MigrationType => _owner.GetType();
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
