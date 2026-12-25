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

namespace DocsExamples.ExecuteSql.EmbeddedScriptParameters;

using System.Collections.Generic;

using FluentMigrator;

[Migration(1)]
public class EmbeddedScriptParametersMigration : Migration
{
    #region EmbeddedScriptParameters
    public override void Up()
    {
        var parameters = new Dictionary<string, object>
        {
            ["SchemaName"] = "Reporting",
            ["DefaultRegion"] = "North"
        };

        // An embedded resource of the migration assembly: MyAssembly.Scripts.CreateReportingSchema.sql
        Execute.EmbeddedScript("CreateReportingSchema.sql", parameters);
    }
    #endregion EmbeddedScriptParameters

    public override void Down()
    {
    }
}
