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

namespace DocsExamples.RawSqlHelper.ConditionalLogic;

#region ConditionalLogic
using FluentMigrator;

[Migration(1)]
public class AdvancedRawSqlMigration : Migration
{
    public override void Up()
    {
        // Insert default admin user with appropriate timestamps
        IfDatabase(ProcessorIdConstants.SqlServer).Delegate(() =>
        {
            Insert.IntoTable("Users").Row(new
            {
                Username = "admin",
                Email = "admin@company.com",
                CreatedAt = RawSql.Insert("GETUTCDATE()"),
                SecurityStamp = RawSql.Insert("CONVERT(VARCHAR(36), NEWID())"),
                IsActive = true
            });
        });

        IfDatabase(ProcessorIdConstants.PostgreSQL).Delegate(() =>
        {
            Insert.IntoTable("Users").Row(new
            {
                Username = "admin",
                Email = "admin@company.com",
                CreatedAt = RawSql.Insert("NOW()"),
                SecurityStamp = RawSql.Insert("CAST(gen_random_uuid() AS VARCHAR(36))"),
                IsActive = true
            });
        });
    }

    public override void Down()
    {
        Delete.FromTable("Users").Row(new { Username = "admin" });
    }
}
#endregion ConditionalLogic
