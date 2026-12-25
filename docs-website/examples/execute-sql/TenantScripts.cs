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

namespace DocsExamples.ExecuteSql.TenantScripts;

#region TenantScripts
using System.Collections.Generic;

using FluentMigrator;

[Migration(1)]
public class CreateMultiTenantSchema : Migration
{
    public override void Up()
    {
        var tenants = new[] { "TenantA", "TenantB", "TenantC" };

        foreach (var tenant in tenants)
        {
            var parameters = new Dictionary<string, object>
            {
                ["TenantName"] = tenant,
                ["SchemaName"] = $"Tenant_{tenant}",
                ["TablePrefix"] = $"{tenant}_",
                ["CreatedBy"] = "Migration System",
                ["CreatedDate"] = "GETDATE()"
            };

            Execute.Script("Scripts/CreateTenantSchema.sql", parameters);
        }
    }

    public override void Down()
    {
        var tenants = new[] { "TenantA", "TenantB", "TenantC" };

        foreach (var tenant in tenants)
        {
            var parameters = new Dictionary<string, object>
            {
                ["SchemaName"] = $"Tenant_{tenant}",
                ["TablePrefix"] = $"{tenant}_"
            };

            Execute.Script("Scripts/DropTenantSchema.sql", parameters);
        }
    }
}
#endregion TenantScripts
