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

namespace DocsExamples.ExecuteSql.ValidatedParameters;

using System;
using System.Collections.Generic;
using System.Linq;

using FluentMigrator;

[Migration(1)]
public class ValidatedParametersMigration : Migration
{
    #region ValidatedParameters
    public override void Up()
    {
        // ✅ Good: Validated parameters with clear names
        var environment = ValidateEnvironment(GetCurrentEnvironment());
        var parameters = new Dictionary<string, object>
        {
            ["EnvironmentName"] = environment,
            ["DatabasePrefix"] = GetDatabasePrefix(environment),
            ["RetentionDays"] = GetRetentionDays(environment).ToString(),
            ["BackupEnabled"] = environment == "Production" ? "1" : "0"
        };

        Execute.Sql(@"
            CREATE TABLE $(DatabasePrefix)AuditLog (
                Id BIGINT IDENTITY(1,1) PRIMARY KEY,
                Action NVARCHAR(100) NOT NULL,
                CreatedAt DATETIME DEFAULT GETDATE(),
                RetentionDate DATETIME DEFAULT DATEADD(day, $(RetentionDays), GETDATE()),
                Environment NVARCHAR(50) DEFAULT $[EnvironmentName]
            );

            IF $(BackupEnabled) = 1
            BEGIN
                -- Setup backup job for production
                EXEC CreateBackupJob '$(DatabasePrefix)AuditLog';
            END
        ", "Create audit log table with environment-specific configuration", parameters);
    }

    private string ValidateEnvironment(string env)
    {
        var validEnvironments = new[] { "Development", "Staging", "Production" };
        if (!validEnvironments.Contains(env))
            throw new ArgumentException($"Invalid environment: {env}");
        return env;
    }
    #endregion ValidatedParameters

    public static string CurrentEnvironment { get; set; } = "Staging";

    private static string GetCurrentEnvironment() => CurrentEnvironment;

    private static string GetDatabasePrefix(string environment) => environment + "_";

    private static int GetRetentionDays(string environment) => environment == "Production" ? 365 : 30;

    public override void Down()
    {
    }
}
