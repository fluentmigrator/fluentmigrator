#region License
//
// Copyright (c) 2007-2024, Fluent Migrator Project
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
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

using FluentMigrator.Expressions;
using FluentMigrator.Infrastructure;
using FluentMigrator.Runner.Initialization;
using FluentMigrator.Infrastructure.Extensions;
using FluentMigrator.Exceptions;
using FluentMigrator.Runner.Conventions;
using FluentMigrator.Runner.Exceptions;
using FluentMigrator.Runner.Processors;
using FluentMigrator.Runner.Versioning;

using JetBrains.Annotations;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using FluentMigrator.Runner.Constraints;

namespace FluentMigrator.Runner
{
    /// <summary>
    /// The default <see cref="IMigrationRunner"/> implementation
    /// </summary>
    public class MigrationRunner : IMigrationRunner
    {
        [NotNull]
        private readonly ILogger _logger;

        [NotNull]
        private readonly IStopWatch _stopWatch;

        [CanBeNull]
        private readonly IServiceProvider _serviceProvider;

        [NotNull]
        private readonly Lazy<IVersionLoader> _versionLoader;

        [CanBeNull]
        private readonly RunnerOptions _options;

        [NotNull]
        private readonly ProcessorOptions _processorOptions;
        private readonly MigrationValidator _migrationValidator;
        private readonly IMigrationScopeManager _migrationScopeManager;

        private IVersionLoader _currentVersionLoader;

        private bool _alreadyOutputPreviewOnlyModeWarning;

        private List<Exception> _caughtExceptions;

        /// <summary>
        /// Initializes a new instance of the <see cref="MigrationRunner"/> class.
        /// </summary>
        /// <param name="options">The migration runner options</param>
        /// <param name="processorOptions">The migration processor options</param>
        /// <param name="profileLoader">The profile loader</param>
        /// <param name="processorAccessor">The migration processor accessor</param>
        /// <param name="maintenanceLoader">The maintenance loader</param>
        /// <param name="migrationLoader">The migration loader</param>
        /// <param name="logger">The logger</param>
        /// <param name="stopWatch">The stopwatch</param>
        /// <param name="migrationRunnerConventionsAccessor">The accessor for migration runner conventions</param>
        /// <param name="assemblySource">The assemblies to scan for migrations, etc...</param>
        /// <param name="migrationValidator">The validator for migrations</param>
        /// <param name="serviceProvider">The service provider</param>
        [Obsolete]
        public MigrationRunner(
            [NotNull] IOptions<RunnerOptions> options,
            [NotNull] IOptionsSnapshot<ProcessorOptions> processorOptions,
            [NotNull] IProfileLoader profileLoader,
            [NotNull] IProcessorAccessor processorAccessor,
            [NotNull] IMaintenanceLoader maintenanceLoader,
            [NotNull] IMigrationInformationLoader migrationLoader,
            [NotNull] ILogger<MigrationRunner> logger,
            [NotNull] IStopWatch stopWatch,
            [NotNull] IMigrationRunnerConventionsAccessor migrationRunnerConventionsAccessor,
            [NotNull] IAssemblySource assemblySource,
            [NotNull] MigrationValidator migrationValidator,
            [NotNull] IServiceProvider serviceProvider)
            : this(
                options,
                processorOptions,
                profileLoader,
                processorAccessor,
                maintenanceLoader,
                migrationLoader,
                logger,
                stopWatch,
                migrationRunnerConventionsAccessor,
                assemblySource,
                migrationValidator,
                serviceProvider,
                migrationScopeHandler: null)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="MigrationRunner"/> class.
        /// </summary>
        /// <param name="options">The migration runner options</param>
        /// <param name="processorOptions">The migration processor options</param>
        /// <param name="profileLoader">The profile loader</param>
        /// <param name="processorAccessor">The migration processor accessor</param>
        /// <param name="maintenanceLoader">The maintenance loader</param>
        /// <param name="migrationLoader">The migration loader</param>
        /// <param name="logger">The logger</param>
        /// <param name="stopWatch">The stopwatch</param>
        /// <param name="migrationRunnerConventionsAccessor">The accessor for migration runner conventions</param>
        /// <param name="migrationValidator">The validator for migrations</param>
        /// <param name="serviceProvider">The service provider</param>
        /// <param name="migrationScopeHandler">THe migration scope handler</param>
        public MigrationRunner(
            [NotNull] IOptions<RunnerOptions> options,
            [NotNull] IOptionsSnapshot<ProcessorOptions> processorOptions,
            [NotNull] IProfileLoader profileLoader,
            [NotNull] IProcessorAccessor processorAccessor,
            [NotNull] IMaintenanceLoader maintenanceLoader,
            [NotNull] IMigrationInformationLoader migrationLoader,
            [NotNull] ILogger<MigrationRunner> logger,
            [NotNull] IStopWatch stopWatch,
            [NotNull] IMigrationRunnerConventionsAccessor migrationRunnerConventionsAccessor,
            [NotNull] MigrationValidator migrationValidator,
            [NotNull] IServiceProvider serviceProvider,
            [CanBeNull] IMigrationScopeManager migrationScopeHandler)
        {
            Processor = processorAccessor.Processor;
            Conventions = migrationRunnerConventionsAccessor.MigrationRunnerConventions;
            ProfileLoader = profileLoader;
            MaintenanceLoader = maintenanceLoader;
            MigrationLoader = migrationLoader;

            _serviceProvider = serviceProvider;
            _options = options.Value;
            _logger = logger;
            _stopWatch = stopWatch;
            _processorOptions = processorOptions.Value;

            _migrationScopeManager = migrationScopeHandler ?? new MigrationScopeHandler(Processor, processorOptions.Value);
            _migrationValidator = migrationValidator;
            _versionLoader = new Lazy<IVersionLoader>(serviceProvider.GetRequiredService<IVersionLoader>);
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="MigrationRunner"/> class.
        /// </summary>
        /// <param name="options">The migration runner options</param>
        /// <param name="processorOptions">The migration processor options</param>
        /// <param name="profileLoader">The profile loader</param>
        /// <param name="processorAccessor">The migration processor accessor</param>
        /// <param name="maintenanceLoader">The maintenance loader</param>
        /// <param name="migrationLoader">The migration loader</param>
        /// <param name="logger">The logger</param>
        /// <param name="stopWatch">The stopwatch</param>
        /// <param name="migrationRunnerConventionsAccessor">The accessor for migration runner conventions</param>
        /// <param name="assemblySource">The assemblies to scan for migrations, etc...</param>
        /// <param name="migrationValidator">The validator for migrations</param>
        /// <param name="serviceProvider">The service provider</param>
        /// <param name="migrationScopeHandler">The migration scope handler</param>
        [Obsolete]
        public MigrationRunner(
            [NotNull] IOptions<RunnerOptions> options,
            [NotNull] IOptionsSnapshot<ProcessorOptions> processorOptions,
            [NotNull] IProfileLoader profileLoader,
            [NotNull] IProcessorAccessor processorAccessor,
            [NotNull] IMaintenanceLoader maintenanceLoader,
            [NotNull] IMigrationInformationLoader migrationLoader,
            [NotNull] ILogger<MigrationRunner> logger,
            [NotNull] IStopWatch stopWatch,
            [NotNull] IMigrationRunnerConventionsAccessor migrationRunnerConventionsAccessor,
            // ReSharper disable once UnusedParameter.Local
            [NotNull] IAssemblySource assemblySource,
            [NotNull] MigrationValidator migrationValidator,
            [NotNull] IServiceProvider serviceProvider,
            [CanBeNull] IMigrationScopeManager migrationScopeHandler)
        {
            Processor = processorAccessor.Processor;
            Conventions = migrationRunnerConventionsAccessor.MigrationRunnerConventions;
            ProfileLoader = profileLoader;
            MaintenanceLoader = maintenanceLoader;
            MigrationLoader = migrationLoader;

            _serviceProvider = serviceProvider;
            _options = options.Value;
            _logger = logger;
            _stopWatch = stopWatch;
            _processorOptions = processorOptions.Value;

            _migrationScopeManager = migrationScopeHandler ?? new MigrationScopeHandler(Processor, processorOptions.Value);
            _migrationValidator = migrationValidator;
            _versionLoader = new Lazy<IVersionLoader>(serviceProvider.GetRequiredService<IVersionLoader>);
        }

#pragma warning disable 612
        /// <summary>
        /// Gets a value indicating whether a single transaction for the whole session should be used
        /// </summary>
        public bool TransactionPerSession => _options?.TransactionPerSession ?? false;
#pragma warning restore 612

        /// <summary>
        /// Gets a value indicating whether exceptions should be caught
        /// </summary>
        public bool SilentlyFail { get; set; }

        /// <summary>
        /// Gets the caught exceptions when <see cref="SilentlyFail"/> is <c>true</c>
        /// </summary>
        public IReadOnlyList<Exception> CaughtExceptions => _caughtExceptions;

        /// <inheritdoc />
        public IMigrationProcessor Processor { get; }

        /// <inheritdoc />
        public IMigrationInformationLoader MigrationLoader { get; set; }

        /// <summary>
        /// Gets or sets the profile loader
        /// </summary>
        public IProfileLoader ProfileLoader { get; set; }

        /// <summary>
        /// Gets the maintenance loader
        /// </summary>
        public IMaintenanceLoader MaintenanceLoader { get; }

        /// <summary>
        /// Gets the migration runner conventions
        /// </summary>
        public IMigrationRunnerConventions Conventions { get; }

        /// <summary>
        /// Gets or sets the currently active migration scope.
        /// Setter for <see cref="IMigrationScopeManager"/> was removed. Setter for this property will throw exception when custom migration scope handler is used
        /// </summary>
        /// <exception cref="NotSupportedException">Thrown when custom <see cref="IMigrationScopeManager"/> implementation is used</exception>
        public IMigrationScope CurrentScope
        {
            get => _migrationScopeManager.CurrentScope;
            set
            {
                if (_migrationScopeManager is MigrationScopeHandler msh)
                {
                    msh.CurrentScope = value;
                }
                else
                {
                    throw new NotSupportedException();
                }
            }
        }

        /// <inheritdoc />
        [Obsolete]
        public IRunnerContext RunnerContext { get; }

        /// <summary>
        /// Gets or sets the version loader
        /// </summary>
        public IVersionLoader VersionLoader
        {
            get => _currentVersionLoader ?? _versionLoader.Value;
            set => _currentVersionLoader = value;
        }

        /// <summary>
        /// Whether this run only logs SQL: preview mode, or the connectionless processor, which has no database to
        /// run it against.
        /// </summary>
        /// <remarks>
        /// The connectionless processor is selected when <see cref="RunnerOptions.NoConnection"/> is set (#2527) or no
        /// connection string is configured, so in effect this covers <c>--preview</c>, <c>--no-connection</c> and a run
        /// without a connection string. The exception is a custom <see cref="IMigrationProcessor"/> that doesn't derive
        /// from <see cref="Processors.ProcessorBase"/>: it is never swapped for the connectionless processor, so with
        /// <c>NoConnection</c> it still executes, and this is <c>false</c>. The type check is deliberate: it tests what
        /// will happen, not what was asked for. #2532 proposes resolving the run mode once instead.
        /// </remarks>
        private bool ExecutesNothing => _processorOptions.PreviewOnly || Processor is ConnectionlessProcessor;

        private bool AllowBreakingChanges =>
#pragma warning disable 612
            _options?.AllowBreakingChange ?? false;
#pragma warning restore 612

        /// <summary>
        /// Apply all matching profiles
        /// </summary>
        public void ApplyProfiles()
        {

            ProfileLoader.ApplyProfiles(this);
        }

        /// <summary>
        /// Apply maintenance changes
        /// </summary>
        /// <param name="stage">The maintenance stage</param>
        /// <param name="useAutomaticTransactionManagement"><c>true</c> if automatic transaction management should be used</param>
        public void ApplyMaintenance(MigrationStage stage, bool useAutomaticTransactionManagement)
        {
            var maintenanceMigrations = MaintenanceLoader.LoadMaintenance(stage);
            foreach (var maintenanceMigration in maintenanceMigrations)
            {
                ApplyMigrationUp(maintenanceMigration, useAutomaticTransactionManagement && maintenanceMigration.TransactionBehavior == TransactionBehavior.Default);
            }
        }

        /// <inheritdoc />
        public void MigrateUp()
        {
            MigrateUp(true);
        }

        /// <summary>
        /// Apply migrations
        /// </summary>
        /// <param name="useAutomaticTransactionManagement"><c>true</c> if automatic transaction management should be used</param>
        public void MigrateUp(bool useAutomaticTransactionManagement)
        {
            MigrateUp(long.MaxValue, useAutomaticTransactionManagement);
        }

        /// <inheritdoc />
        public void MigrateUp(long targetVersion)
        {
            MigrateUp(targetVersion, true);
        }

        /// <summary>
        /// Apply migrations up to the given <paramref name="targetVersion"/>
        /// </summary>
        /// <param name="targetVersion">The target migration version</param>
        /// <param name="useAutomaticTransactionManagement"><c>true</c> if automatic transaction management should be used</param>
        public void MigrateUp(long targetVersion, bool useAutomaticTransactionManagement)
        {
            var previewFromNothing = IsPreviewFromNothing();

            // Validate connection early to catch invalid connection strings before attempting migrations
            ValidateConnection();

            using (IMigrationScope scope = _migrationScopeManager.CreateOrWrapMigrationScope(useAutomaticTransactionManagement && TransactionPerSession))
            {
                try
                {
                    ApplyMaintenance(MigrationStage.BeforeAll, useAutomaticTransactionManagement);

                    // After BeforeAll, as in a live run, where the version table is created when the version
                    // loader is first used below. A BeforeAll migration may create the schema the table lives in.
                    if (previewFromNothing)
                    {
                        ApplyVersionTableMigrationsFromNothing();
                    }

                    // The list of migrations to apply must be computed after the BeforeAll maintenance
                    // migrations have run (e.g. after acquiring a lock), so that any migrations already
                    // applied by another process in the meantime are correctly excluded. Reload the
                    // version info to reflect any changes made while waiting for the lock.
                    VersionLoader.LoadVersionInfo();

                    var migrationInfos = GetUpMigrationsToApply(targetVersion);

                    foreach (var migrationInfo in migrationInfos)
                    {
                        ApplyMaintenance(MigrationStage.BeforeEach, useAutomaticTransactionManagement);
                        ApplyMigrationUp(migrationInfo, useAutomaticTransactionManagement && migrationInfo.TransactionBehavior == TransactionBehavior.Default);
                        ApplyMaintenance(MigrationStage.AfterEach, useAutomaticTransactionManagement);
                    }

                    ApplyMaintenance(MigrationStage.BeforeProfiles, useAutomaticTransactionManagement);

                    ApplyProfiles();

                    ApplyMaintenance(MigrationStage.AfterAll, useAutomaticTransactionManagement);

                    scope.Complete();
                }
                catch
                {
                    if (scope.IsActive)
                    {
                        scope.Cancel(); // Some Database Providers needs explicit call to rollback transaction
                    }

                    throw;
                }
            }

            VersionLoader.LoadVersionInfo();
        }

        private IEnumerable<IMigrationInfo> GetUpMigrationsToApply(long version)
        {
            var migrations = MigrationLoader.LoadMigrations();

            return from pair in migrations
                   where IsMigrationStepNeededForUpMigration(pair.Value, version)
                   select pair.Value;
        }

        private bool IsMigrationStepNeededForUpMigration(IMigrationInfo migration, long targetVersion)
        {
            bool MeetsMigrationConstraints(Type migrationType)
            {
                return migrationType.GetCustomAttributes().OfType<MigrationConstraintAttribute>()
                    .All(a => a.ShouldRun(new MigrationConstraintContext
                {
                    RunnerOptions = _options,
                    VersionInfo = VersionLoader.VersionInfo
                }));
            }

            if (migration.Version <= targetVersion
                && !VersionLoader.VersionInfo.HasAppliedMigration(migration.Version)
                && MeetsMigrationConstraints(migration.Migration.GetType()))
            {
                return true;
            }
            return false;
        }

        /// <inheritdoc />
        public void MigrateDown(long targetVersion)
        {
            MigrateDown(targetVersion, true);
        }

        /// <summary>
        /// Revert migrations down to the given <paramref name="targetVersion"/>
        /// </summary>
        /// <param name="targetVersion">The target version that should become the last applied migration version</param>
        /// <param name="useAutomaticTransactionManagement"><c>true</c> if automatic transaction management should be used</param>
        public void MigrateDown(long targetVersion, bool useAutomaticTransactionManagement)
        {
            RejectPreviewFromNothing("migrate down");

            // Another process may have applied or reverted migrations since the version info was last loaded,
            // for example while this one waited for the application lock.
            VersionLoader.LoadVersionInfo();

            var migrationInfos = GetDownMigrationsToApply(targetVersion);

            using (IMigrationScope scope = _migrationScopeManager.CreateOrWrapMigrationScope(useAutomaticTransactionManagement && TransactionPerSession))
            {
                try
                {
                    foreach (var migrationInfo in migrationInfos)
                    {
                        ApplyMigrationDown(migrationInfo, useAutomaticTransactionManagement && migrationInfo.TransactionBehavior == TransactionBehavior.Default);
                    }

                    ApplyProfiles();

                    scope.Complete();
                }
                catch
                {
                    if (scope.IsActive)
                    {
                        scope.Cancel(); // Some Database Providers needs explicit call to rollback transaction
                    }

                    throw;
                }
            }

            VersionLoader.LoadVersionInfo();
        }

        private IEnumerable<IMigrationInfo> GetDownMigrationsToApply(long targetVersion)
        {
            var migrations = MigrationLoader.LoadMigrations();

            var migrationsToApply = (from pair in migrations
                                     where IsMigrationStepNeededForDownMigration(pair.Key, targetVersion)
                                     select pair.Value);

            return migrationsToApply.OrderByDescending(x => x.Version);
        }


        private bool IsMigrationStepNeededForDownMigration(long versionOfMigration, long targetVersion)
        {
            if (versionOfMigration > targetVersion && VersionLoader.VersionInfo.HasAppliedMigration(versionOfMigration))
            {
                return true;
            }
            return false;

        }

        /// <inheritdoc />
        public bool HasMigrationsToApplyUp(long? version = null)
        {
            if (version.HasValue)
            {
                return GetUpMigrationsToApply(version.Value).Any();
            }

            return MigrationLoader.LoadMigrations().Any(mi => !VersionLoader.VersionInfo.HasAppliedMigration(mi.Key));
        }

        /// <inheritdoc />
        public bool HasMigrationsToApplyDown(long version)
        {
            return GetDownMigrationsToApply(version).Any();
        }

        /// <inheritdoc />
        public bool HasMigrationsToApplyRollback()
        {
            return VersionLoader.VersionInfo.AppliedMigrations().Any();
        }

        /// <inheritdoc />
        public bool LoadVersionInfoIfRequired()
        {
            // Reading the VersionLoader property below may instantiate the version loader,
            // and the default VersionLoader implementation creates any missing version table
            // from its constructor. Capture whether the loader already existed so a creation
            // triggered by that instantiation can still be reported to the caller (see #2170).
            var versionLoaderWasInstantiated = _currentVersionLoader != null || _versionLoader.IsValueCreated;

            if (VersionLoader.AlreadyCreatedVersionTable && VersionLoader.AlreadyCreatedVersionSchema)
            {
                if (!versionLoaderWasInstantiated && VersionLoader is VersionLoader versionLoader)
                {
                    return versionLoader.HasCreatedVersionTable || versionLoader.HasCreatedVersionSchema;
                }

                return false;
            }

            VersionLoader.LoadVersionInfo();
            return true;
        }

        /// <summary>
        /// Apply the migration using the given migration information
        /// </summary>
        /// <param name="migrationInfo">The migration information</param>
        /// <param name="useTransaction"><c>true</c> when a transaction for this migration should be used</param>
        public virtual void ApplyMigrationUp([NotNull] IMigrationInfo migrationInfo, bool useTransaction)
        {
            if (migrationInfo == null)
            {
                throw new ArgumentNullException(nameof(migrationInfo));
            }

            if (!_alreadyOutputPreviewOnlyModeWarning && _processorOptions.PreviewOnly)
            {
                _logger.LogHeader("PREVIEW-ONLY MODE");
                _alreadyOutputPreviewOnlyModeWarning = true;
            }

            if (!migrationInfo.IsAttributed() || !VersionLoader.VersionInfo.HasAppliedMigration(migrationInfo.Version))
            {
                var name = migrationInfo.GetName();
                _logger.LogHeader($"{name} migrating");
                (Processor as IScriptingProcessor)?.WriteScriptHeader();

                _stopWatch.Start();

                using (var scope = _migrationScopeManager.CreateOrWrapMigrationScope(useTransaction))
                {
                    try
                    {
                        // Scripting a breaking change doesn't break anything.
                        if (migrationInfo.IsAttributed() && migrationInfo.IsBreakingChange &&
                            !ExecutesNothing && !AllowBreakingChanges)
                        {
                            throw new InvalidOperationException(
                                string.Format(
                                    "The migration {0} is identified as a breaking change, and will not be executed unless the necessary flag (allow-breaking-changes|abc) is passed to the runner.",
                                    migrationInfo.GetName()));
                        }

                        ExecuteMigration(migrationInfo.Migration, (m, c) => m.GetUpExpressions(c));

                        if (migrationInfo.IsAttributed())
                        {
                            VersionLoader.UpdateVersionInfo(migrationInfo.Version, migrationInfo.Description ?? migrationInfo.Migration.GetType().Name);
                        }

                        scope.Complete();
                    }
                    catch
                    {
                        if (useTransaction && scope.IsActive)
                        {
                            scope.Cancel(); // Some Database Providers needs explicit call to rollback transaction
                        }

                        throw;
                    }

                    _stopWatch.Stop();

                    _logger.LogSay($"{name} migrated");
                    _logger.LogElapsedTime(_stopWatch.ElapsedTime());
                }
            }
        }

        /// <summary>
        /// Revert the migration using the given migration information
        /// </summary>
        /// <param name="migrationInfo">The migration information</param>
        /// <param name="useTransaction"><c>true</c> when a transaction for this operation should be used</param>
        public virtual void ApplyMigrationDown([NotNull] IMigrationInfo migrationInfo, bool useTransaction)
        {
            if (migrationInfo == null)
            {
                throw new ArgumentNullException(nameof(migrationInfo));
            }

            if (!_alreadyOutputPreviewOnlyModeWarning && _processorOptions.PreviewOnly)
            {
                _logger.LogHeader("PREVIEW-ONLY MODE");
                _alreadyOutputPreviewOnlyModeWarning = true;
            }

            var name = migrationInfo.GetName();
            _logger.LogHeader($"{name} reverting");
            (Processor as IScriptingProcessor)?.WriteScriptHeader();

            _stopWatch.Start();

            using (var scope = _migrationScopeManager.CreateOrWrapMigrationScope(useTransaction))
            {
                try
                {
                    ExecuteMigration(migrationInfo.Migration, (m, c) => m.GetDownExpressions(c));
                    if (migrationInfo.IsAttributed())
                    {
                        VersionLoader.DeleteVersion(migrationInfo.Version);
                    }

                    scope.Complete();
                }
                catch
                {
                    if (useTransaction && scope.IsActive)
                    {
                        scope.Cancel(); // Some Database Providers needs explicit call to rollback transaction
                    }

                    throw;
                }

                _stopWatch.Stop();

                _logger.LogSay($"{name} reverted");
                _logger.LogElapsedTime(_stopWatch.ElapsedTime());
            }
        }

        /// <inheritdoc />
        public void Rollback(int steps)
        {
            Rollback(steps, true);
        }

        /// <summary>
        /// Rollback the last <paramref name="steps"/>
        /// </summary>
        /// <param name="steps">The number of migrations to rollback</param>
        /// <param name="useAutomaticTransactionManagement"><c>true</c> if automatic transaction management should be used</param>
        public void Rollback(int steps, bool useAutomaticTransactionManagement)
        {
            RejectPreviewFromNothing("roll back");

            // Another process may have applied or reverted migrations since the version info was last loaded,
            // for example while this one waited for the application lock.
            VersionLoader.LoadVersionInfo();

            var availableMigrations = MigrationLoader.LoadMigrations();
            var migrationsToRollback = new List<IMigrationInfo>();

            foreach (var version in VersionLoader.VersionInfo.AppliedMigrations())
            {
                if (availableMigrations.TryGetValue(version, out var migrationInfo))
                {
                    migrationsToRollback.Add(migrationInfo);
                }
            }

            using (var scope = _migrationScopeManager.CreateOrWrapMigrationScope(useAutomaticTransactionManagement && TransactionPerSession))
            {
                try
                {
                    foreach (var migrationInfo in migrationsToRollback.Take(steps))
                    {
                        ApplyMigrationDown(migrationInfo, useAutomaticTransactionManagement && migrationInfo.TransactionBehavior == TransactionBehavior.Default);
                    }

                    scope.Complete();
                }
                catch
                {
                    if (scope.IsActive)
                    {
                        scope.Cancel(); // Some Database Providers needs explicit call to rollback transaction
                    }

                    throw;
                }
            }

            VersionLoader.LoadVersionInfo();

            if (!VersionLoader.VersionInfo.AppliedMigrations().Any())
            {
                (Processor as IScriptingProcessor)?.WriteScriptHeader();
                VersionLoader.RemoveVersionTable();
            }
        }

        /// <inheritdoc />
        public void RollbackToVersion(long version)
        {
            RollbackToVersion(version, true);
        }

        /// <summary>
        /// Rollback to a given <paramref name="version"/>
        /// </summary>
        /// <param name="version">The version to rollback to (exclusive)</param>
        /// <param name="useAutomaticTransactionManagement"><c>true</c> if automatic transaction management should be used</param>
        public void RollbackToVersion(long version, bool useAutomaticTransactionManagement)
        {
            RejectPreviewFromNothing("roll back");

            // Another process may have applied or reverted migrations since the version info was last loaded,
            // for example while this one waited for the application lock.
            VersionLoader.LoadVersionInfo();

            var availableMigrations = MigrationLoader.LoadMigrations();
            var migrationsToRollback = new List<IMigrationInfo>();

            foreach (var appliedVersion in VersionLoader.VersionInfo.AppliedMigrations())
            {
                if (availableMigrations.TryGetValue(appliedVersion, out var migrationInfo))
                {
                    migrationsToRollback.Add(migrationInfo);
                }
            }

            using (IMigrationScope scope = _migrationScopeManager.CreateOrWrapMigrationScope(useAutomaticTransactionManagement && TransactionPerSession))
            {
                try
                {
                    foreach (IMigrationInfo migrationInfo in migrationsToRollback)
                    {
                        if (version >= migrationInfo.Version)
                        {
                            continue;
                        }

                        ApplyMigrationDown(migrationInfo, useAutomaticTransactionManagement && migrationInfo.TransactionBehavior == TransactionBehavior.Default);
                    }

                    scope.Complete();
                }
                catch
                {
                    if (scope.IsActive)
                    {
                        scope.Cancel(); // Some Database Providers needs explicit call to rollback transaction
                    }

                    throw;
                }
            }

            VersionLoader.LoadVersionInfo();

            if (version == 0 && !VersionLoader.VersionInfo.AppliedMigrations().Any())
            {
                (Processor as IScriptingProcessor)?.WriteScriptHeader();
                VersionLoader.RemoveVersionTable();
            }
        }

        /// <inheritdoc />
        public void Up(IMigration migration)
        {
            var migrationInfoAdapter = new NonAttributedMigrationToMigrationInfoAdapter(migration);

            ApplyMigrationUp(migrationInfoAdapter, true);
        }

        private void ExecuteMigration(IMigration migration, Action<IMigration, IMigrationContext> getExpressions)
        {
            _caughtExceptions = new List<Exception>();

            MigrationContext context;

            if (_serviceProvider == null)
            {
                throw new InvalidOperationException(
                    $"The caller forgot to configure an {nameof(IServiceProvider)} in the constructor of this class.");
            }

            var connectionStringAccessor = _serviceProvider.GetRequiredService<IConnectionStringAccessor>();
            context = new MigrationContext(
                Processor,
                _serviceProvider,
                connectionStringAccessor.ConnectionString);


            getExpressions(migration, context);

            // Conventions fill in what validation checks, such as default index and key names, so
            // they run first. A convention may return a new expression instead of changing the one
            // it gets, so the runner validates and executes the expressions the conventions return.
            var conventions = _serviceProvider.GetRequiredService<IConventionSet>();
            context.Expressions = context.Expressions.Apply(conventions).ToList();

            _migrationValidator.ValidateExpressions(migration, context.Expressions);
            ExecuteExpressions(context.Expressions);
        }

        /// <inheritdoc />
        public void Down(IMigration migration)
        {
            var migrationInfoAdapter = new NonAttributedMigrationToMigrationInfoAdapter(migration);

            ApplyMigrationDown(migrationInfoAdapter, true);
        }

        /// <summary>
        /// Execute each migration expression in the expression collection
        /// </summary>
        /// <param name="expressions">The expressions to execute</param>
        protected void ExecuteExpressions(ICollection<IMigrationExpression> expressions)
        {
            long insertTicks = 0;
            var insertCount = 0;
            foreach (IMigrationExpression expression in expressions)
            {
                try
                {
                    if (expression is InsertDataExpression)
                    {
                        var elapsedTime = TimeSpan.Zero;
                        using (new PerformanceLogger(time => elapsedTime = time))
                        {
                            expression.ExecuteWith(Processor);
                        }

                        insertTicks += elapsedTime.Ticks;
                        insertCount++;
                    }
                    else
                    {
                        AnnounceTime(expression.ToString(), () => expression.ExecuteWith(Processor));
                    }
                }
                catch (Exception er)
                {
                    _logger.LogError(er, er.Message);

                    //catch the error and move onto the next expression
                    if (SilentlyFail)
                    {
                        _caughtExceptions.Add(er);
                        continue;
                    }
                    throw;
                }
            }

            if (insertCount > 0)
            {
                var avg = new TimeSpan(insertTicks / insertCount);
                var msg = string.Format("-> {0} Insert operations completed in {1} taking an average of {2}", insertCount, new TimeSpan(insertTicks), avg);
                _logger.LogSay(msg);
            }
        }

        private void AnnounceTime(string message, Action action)
        {
            _logger.LogSay(message);
            using (new PerformanceLogger(_logger.LogElapsedTime))
            {
                action();
            }
        }

        /// <inheritdoc />
        public void ValidateVersionOrder()
        {
            RejectPreviewFromNothing("validate the version order");

            var unappliedVersions = MigrationLoader.LoadMigrations().Where(kvp => MigrationVersionLessThanGreatestAppliedMigration(kvp.Key)).ToList();
            if (unappliedVersions.Any())
            {
                throw new VersionOrderInvalidException(unappliedVersions);
            }

            _logger.LogSay("Version ordering valid.");
        }

        /// <inheritdoc />
        public void ListMigrations()
        {
            RejectPreviewFromNothing("list migrations");

            var currentVersionInfo = VersionLoader.VersionInfo;
            var currentVersion = currentVersionInfo.Latest();

            _logger.LogHeader("Migrations");

            foreach (var migration in MigrationLoader.LoadMigrations())
            {
                var migrationName = migration.Value.GetName();
                var status = GetStatus(migration, currentVersion);
                var statusString = string.Join(", ", GetStatusStrings(status));
                var message = $"{migrationName}{(string.IsNullOrEmpty(statusString) ? string.Empty : $" ({statusString})")}";

                var isCurrent = (status & MigrationStatus.AppliedMask) == MigrationStatus.Current;
                var isBreaking = (status & MigrationStatus.Breaking) == MigrationStatus.Breaking;
                if (isBreaking)
                {
                    const string skull = "💀";
                    _logger.LogEmphasized($"{skull} {message}");
                }
                else if (isCurrent)
                {
                    const string placeOfInterestSign = "⌘";
                    _logger.LogSay($"{placeOfInterestSign} {message}");
                }
                else
                {
                    _logger.LogSay(message);
                }
            }
        }

        private IEnumerable<string> GetStatusStrings(MigrationStatus status)
        {
            switch (status & MigrationStatus.AppliedMask)
            {
                case MigrationStatus.Applied:
                    break;
                case MigrationStatus.Current:
                    yield return "current";
                    break;
                default:
                    yield return "not applied";
                    break;
            }

            if ((status & MigrationStatus.Breaking) == MigrationStatus.Breaking)
            {
                yield return "BREAKING";
            }
        }

        private MigrationStatus GetStatus(KeyValuePair<long, IMigrationInfo> migration, long currentVersion)
        {
            MigrationStatus status;

            if (migration.Key == currentVersion)
            {
                status = MigrationStatus.Current;
            }
            else if (VersionLoader.VersionInfo.HasAppliedMigration(migration.Value.Version))
            {
                status = MigrationStatus.Applied;
            }
            else
            {
                status = MigrationStatus.NotApplied;
            }

            if (migration.Value.IsBreakingChange)
            {
                status |= MigrationStatus.Breaking;
            }

            return status;
        }

        private bool MigrationVersionLessThanGreatestAppliedMigration(long version)
        {
            return !VersionLoader.VersionInfo.HasAppliedMigration(version) && version < VersionLoader.VersionInfo.Latest();
        }

        /// <summary>
        /// Validates that the database connection can be established
        /// </summary>
        /// <exception cref="UndeterminableConnectionException">Thrown when the connection string is invalid or the database is unreachable</exception>
        private void ValidateConnection()
        {
            // Skip connection validation when nothing is executed (preview mode, or the connectionless processor), as no
            // actual database connection is needed. The connectionless processor would also write the probe's
            // transaction statements into the script.
            if (ExecutesNothing)
            {
                return;
            }

            // Connection is fine, if we already have a transaction
            if (Processor.HasTransaction())
            {
                return;
            }

            // Beginning and rolling back a transaction only tests the connection. It isn't part of any migration, so
            // turn off transaction logging while it runs: otherwise the output would start with a BEGIN/ROLLBACK pair.
            var genericProcessor = Processor as GenericProcessorBase;

            try
            {
                if (genericProcessor != null)
                {
                    genericProcessor.SuppressTransactionLogging = true;
                }

                // Attempt to begin and immediately rollback a transaction to test the connection
                // This will force the processor to open the connection and validate it
                Processor.BeginTransaction();
                Processor.RollbackTransaction();
            }
            catch (Exception ex)
            {
                // Wrap the exception in UndeterminableConnectionException to provide consistent error handling
                throw new UndeterminableConnectionException($"Failed to establish database connection. Please verify your connection string and ensure the database server is accessible. Error: {ex.Message}", ex);
            }
            finally
            {
                if (genericProcessor != null)
                {
                    genericProcessor.SuppressTransactionLogging = false;
                }
            }
        }

        /// <inheritdoc />
        public IMigrationScope BeginScope()
        {
            return _migrationScopeManager.BeginScope();
        }

        /// <summary>
        /// Gets a value indicating whether <see cref="RunnerOptions.PreviewFromNothing"/> applies to this run.
        /// </summary>
        /// <exception cref="InvalidOperationException">
        /// The option is combined with something that contradicts its assumption of an empty database.
        /// </exception>
        private bool IsPreviewFromNothing()
        {
            if (!_options.PreviewFromNothing)
            {
                return false;
            }

            // Same test as the one that selects the connectionless version loader. With a connection, the version
            // table that the database actually has is used instead.
            var isConnectionless = _options.NoConnection
             || _serviceProvider?.GetService<IMigrationConnectionFactory>()?.HasConnection == false;

            if (!isConnectionless)
            {
                throw new InvalidOperationException(
                    $"{nameof(RunnerOptions.PreviewFromNothing)} previews the script for an empty database, so it requires connectionless mode. "
                  + $"Set {nameof(RunnerOptions.NoConnection)} (--no-connection) or remove the connection string.");
            }

            // NoConnection only replaces the version loader. When a connection string is still present (the console
            // runner falls back to one), the processor is a real one and would run the version table DDL against
            // that database. Only the connectionless processor, or preview mode, guarantees nothing is executed.
            if (!ExecutesNothing)
            {
                throw new InvalidOperationException(
                    $"{nameof(RunnerOptions.PreviewFromNothing)} only previews SQL, but this run would execute it against a database. "
                  + $"Set {nameof(ProcessorOptions.PreviewOnly)} (--preview).");
            }

            if (_options.StartVersion > 0)
            {
                throw new InvalidOperationException(
                    $"{nameof(RunnerOptions.PreviewFromNothing)} previews the script for an empty database, but "
                  + $"{nameof(RunnerOptions.StartVersion)} {_options.StartVersion} treats the migrations before it as applied. Use one or the other.");
            }

            return true;
        }

        /// <summary>
        /// Rejects <see cref="RunnerOptions.PreviewFromNothing"/> for an operation other than migrating up: reverting
        /// migrations, listing them or validating their order.
        /// </summary>
        /// <remarks>
        /// An empty database has nothing to revert, list or validate, and none of the checks in
        /// <see cref="IsPreviewFromNothing"/> run here, so with a connection string and without preview mode the
        /// operation would otherwise run against the database. Called before the version loader is first used,
        /// because a live version loader creates the version table.
        /// </remarks>
        /// <param name="operation">What the caller does, for the message: "roll back", "list migrations".</param>
        /// <exception cref="InvalidOperationException"><see cref="RunnerOptions.PreviewFromNothing"/> is set.</exception>
        private void RejectPreviewFromNothing(string operation)
        {
            if (_options.PreviewFromNothing)
            {
                throw new InvalidOperationException(
                    $"{nameof(RunnerOptions.PreviewFromNothing)} previews migrating an empty database up, so it can't be used to {operation}. "
                  + $"Remove {nameof(RunnerOptions.PreviewFromNothing)} (--preview-from-nothing).");
            }
        }

        /// <summary>
        /// Emits what <see cref="FluentMigrator.Runner.VersionLoader.LoadVersionInfo"/> would create in an empty database: the version
        /// schema (only when the version table owns it and the database doesn't already have it), the table, its unique
        /// index and its extra columns.
        /// </summary>
        /// <remarks>
        /// Goes through <see cref="Up(IMigration)"/>, so no version rows are recorded for these migrations.
        /// </remarks>
        private void ApplyVersionTableMigrationsFromNothing()
        {
            var metaData = VersionLoader.VersionTableMetaData;

            // Without a schema name there is nothing to create, and a live run skips the schema migration
            // (VersionLoader.AlreadyCreatedVersionSchema), so the script mustn't have an empty transaction for it.
            if (metaData.OwnsSchema && !string.IsNullOrEmpty(metaData.SchemaName))
            {
                switch (GetSchemaInANewDatabase(metaData.SchemaName))
                {
                    case SchemaInANewDatabase.Missing:
                        Up(new VersionSchemaMigration(metaData));
                        break;
                    case SchemaInANewDatabase.DboByCollation:
                        Up(new CreateSqlServerSchemaUnlessItExists(metaData.SchemaName, Processor.Quoter));
                        break;
                }
            }

            Up(new VersionMigration(metaData));
            Up(new VersionUniqueMigration(metaData));
            Up(new VersionDescriptionMigration(metaData));
        }

        private enum SchemaInANewDatabase
        {
            /// <summary>The script creates it.</summary>
            Missing,

            /// <summary>Every new database has it, so <c>CREATE SCHEMA</c> would fail.</summary>
            BuiltIn,

            /// <summary>
            /// SQL Server, and <c>dbo</c> in another case: the same schema in a case-insensitive database, a new one in
            /// a case-sensitive database.
            /// </summary>
            DboByCollation,
        }

        /// <summary>
        /// Whether a new database already has <paramref name="schemaName"/>: <c>dbo</c> on SQL Server, <c>public</c>
        /// on PostgreSQL and Redshift, and <c>PUBLIC</c> on Snowflake. A live run checks whether the schema exists; a
        /// run from nothing can't.
        /// </summary>
        /// <remarks>
        /// <para>
        /// <see cref="VersionTableInfo.DefaultVersionTableMetaData"/> claims to own whatever schema the default schema
        /// convention gives it, so setting the default schema to <c>dbo</c> would otherwise emit <c>CREATE SCHEMA [dbo]</c>.
        /// </para>
        /// <para>
        /// The name is compared as the database will read it. A quoted name is case-sensitive; an unquoted one is
        /// folded, to lower case on PostgreSQL and Redshift and to upper case on Snowflake. So with quoting off,
        /// <c>PUBLIC</c> on PostgreSQL and <c>public</c> on Snowflake are the built-in schema, and with quoting on they
        /// are new schemas. SQL Server compares names by the database collation, which the script can't know, so
        /// <c>DBO</c> is left for the database to decide.
        /// </para>
        /// </remarks>
        private SchemaInANewDatabase GetSchemaInANewDatabase(string schemaName)
        {
            if (string.IsNullOrEmpty(schemaName))
            {
                return SchemaInANewDatabase.Missing;
            }

            // The connectionless processor reports the generator's id (SqlServer2016, PostgreSQL15_0, ...) or the
            // selected processor id; live processors report their own (Postgres, Redshift, Snowflake, ...).
            var databaseTypes = new List<string> { Processor.DatabaseType };
            databaseTypes.AddRange(Processor.DatabaseTypeAliases ?? Enumerable.Empty<string>());

            bool Is(string prefix) => databaseTypes.Any(
                t => t != null && t.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));

            // Without a quoter (a mocked processor), take the name as written.
            var quoter = Processor.Quoter;
            var rendered = quoter?.QuoteSchemaName(schemaName);
            var isQuoted = rendered == null || quoter.IsQuoted(rendered);
            var name = rendered == null ? schemaName : quoter.UnQuote(rendered);

            bool isBuiltIn;

            if (Is("SqlServer"))
            {
                if (name == "dbo")
                {
                    return SchemaInANewDatabase.BuiltIn;
                }

                // SQL Server 2000 has neither SCHEMA_ID nor schemas of its own to create; its generator handles
                // CREATE SCHEMA as unsupported.
                return string.Equals(name, "dbo", StringComparison.OrdinalIgnoreCase) && !Is("SqlServer2000")
                    ? SchemaInANewDatabase.DboByCollation
                    : SchemaInANewDatabase.Missing;
            }

            if (Is("Postgres") || Is("Redshift"))
            {
                isBuiltIn = (isQuoted ? name : name.ToLowerInvariant()) == "public";
            }
            else if (Is("Snowflake"))
            {
                isBuiltIn = (isQuoted ? name : name.ToUpperInvariant()) == "PUBLIC";
            }
            else
            {
                isBuiltIn = false;
            }

            return isBuiltIn ? SchemaInANewDatabase.BuiltIn : SchemaInANewDatabase.Missing;
        }

        /// <summary>
        /// <c>CREATE SCHEMA</c> unless the database already has one by that name, as its collation compares names.
        /// </summary>
        private sealed class CreateSqlServerSchemaUnlessItExists : Migration
        {
            private readonly string _sql;

            public CreateSqlServerSchemaUnlessItExists(string schemaName, FluentMigrator.Generation.IQuoter quoter)
            {
                static string Literal(string value) => "N'" + value.Replace("'", "''") + "'";

                var name = quoter?.UnQuote(quoter.QuoteSchemaName(schemaName)) ?? schemaName;
                var create = "CREATE SCHEMA " + (quoter?.QuoteSchemaName(schemaName) ?? schemaName);

                // CREATE SCHEMA must be alone in its batch, hence EXEC.
                _sql = $"IF SCHEMA_ID({Literal(name)}) IS NULL EXEC({Literal(create)});";
            }

            public override void Up()
            {
                Execute.Sql(_sql);
            }

            public override void Down()
            {
            }
        }

        [Flags]
        private enum MigrationStatus
        {
            Applied = 0,
            Current = 1,
            NotApplied = 2,
            AppliedMask = 3,
            Breaking = 4,
        }
    }
}


