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

namespace DocsExamples.Configuration.StartupCheck;

#region StartupCheck
using System;
using System.Linq;

using FluentMigrator.Runner;

using Microsoft.Extensions.DependencyInjection;

public static class MigrationStartup
{
    // In an ASP.NET Core application: app.Services.CheckMigrationDatabase();
    public static void CheckMigrationDatabase(this IServiceProvider services)
    {
        using var scope = services.CreateScope();

        // Test the configuration and the database connection
        try
        {
            var versionLoader = scope.ServiceProvider.GetRequiredService<IVersionLoader>();
            if (versionLoader is ConnectionlessVersionLoader)
            {
                // Without a connection string, FluentMigrator doesn't contact a database
                throw new InvalidOperationException("The connection string is missing");
            }

            var appliedMigrations = versionLoader.VersionInfo.AppliedMigrations();
            Console.WriteLine($"Database connection successful. {appliedMigrations.Count()} migrations applied.");
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"FluentMigrator can't use the database: {ex.Message}", ex);
        }
    }
}
#endregion StartupCheck
