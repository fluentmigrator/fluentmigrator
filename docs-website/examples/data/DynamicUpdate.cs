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

namespace DocsExamples.Data.DynamicUpdate;

#region DynamicUpdate
using System.Collections.Generic;

using FluentMigrator;

[Migration(202401151003)]
public class DynamicUpdateOperations : Migration
{
    public override void Up()
    {
        // Dynamic update based on configuration
        var configValues = LoadConfigurationValues();
        var updates = new Dictionary<string, object>();

        foreach (var setting in configValues)
        {
            updates[setting.ColumnName] = setting.Value;
        }

        Update.Table("Configuration")
            .Set(updates)
            .Where(new Dictionary<string, object>
            {
                { "Environment", "Production" },
                { "IsActive", true }
            });
    }

    public override void Down() { }

    private IEnumerable<ConfigSetting> LoadConfigurationValues()
    {
        // Load from external source
        return new[]
        {
            new ConfigSetting { ColumnName = "MaxConnections", Value = 100 },
            new ConfigSetting { ColumnName = "Timeout", Value = 30 }
        };
    }
}

public class ConfigSetting
{
    public string ColumnName { get; set; }
    public object Value { get; set; }
}
#endregion DynamicUpdate
