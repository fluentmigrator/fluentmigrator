// Copyright (c) 2024, Fluent Migrator Project
//
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
//
// http://www.apache.org/licenses/LICENSE-2.0
//
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.

namespace DocsExamples.Configuration.HealthCheck;

#region HealthCheck
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using FluentMigrator.Runner;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

public class FluentMigratorHealthCheck : IHealthCheck
{
    private readonly IServiceProvider _serviceProvider;

    public FluentMigratorHealthCheck(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            var versionLoader = _serviceProvider.GetRequiredService<IVersionLoader>();
            if (versionLoader is ConnectionlessVersionLoader)
            {
                // Without a connection string, FluentMigrator doesn't contact a database
                return Task.FromResult(HealthCheckResult.Unhealthy("The connection string is missing"));
            }

            var appliedMigrations = versionLoader.VersionInfo.AppliedMigrations();
            return Task.FromResult(HealthCheckResult.Healthy($"{appliedMigrations.Count()} migrations applied"));
        }
        catch (Exception ex)
        {
            return Task.FromResult(HealthCheckResult.Unhealthy("Migration runner unhealthy", ex));
        }
    }
}
#endregion HealthCheck

public static class MigrationServices
{
    public static void Configure(IServiceCollection services)
    {
        #region RegisterHealthCheck
        services.AddHealthChecks()
            .AddCheck<FluentMigratorHealthCheck>("fluentmigrator");
        #endregion RegisterHealthCheck
    }
}
