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

namespace DocsExamples.AlterTables.TableDescription;

#region TableDescription
using FluentMigrator;

[Migration(20241202100700)]
public class AddTableDocumentation : Migration
{
    public override void Up()
    {
        Alter.Table("Users")
            .WithDescription("Application users with authentication credentials and profile data. " +
                           "Central entity linking to user preferences, roles, and activity logs.");
    }

    public override void Down()
    {
        // Note: Description removal is not directly supported in all databases
        // Consider using Execute.Sql for provider-specific removal if needed
    }
}
#endregion TableDescription
