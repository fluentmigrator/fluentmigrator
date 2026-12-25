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

namespace DocsExamples.RawSqlHelper.UpdateSet;

using FluentMigrator;

[Migration(1)]
public class UpdateSetMigration : Migration
{
    #region UpdateSet
    public override void Up()
    {
        // Update with database functions in SET clause
        IfDatabase(ProcessorIdConstants.SqlServer)
            .Update.Table("Users")
            .Set(new {
                LastLoginTime = RawSql.Insert("GETUTCDATE()"),
                LoginCount = RawSql.Insert("LoginCount + 1")
            })
            .Where(new { Username = "admin" });

        // Cross-database timestamp updates
        IfDatabase(ProcessorIdConstants.SqlServer)
            .Update.Table("Users")
            .Set(new { ModifiedAt = RawSql.Insert("GETUTCDATE()") })
            .Where(new { IsActive = true });

        IfDatabase(ProcessorIdConstants.PostgreSQL)
            .Update.Table("Users")
            .Set(new { ModifiedAt = RawSql.Insert("NOW()") })
            .Where(new { IsActive = true });

        IfDatabase(ProcessorIdConstants.MySql)
            .Update.Table("Users")
            .Set(new { ModifiedAt = RawSql.Insert("UTC_TIMESTAMP()") })
            .Where(new { IsActive = true });
    }
    #endregion UpdateSet

    public override void Down()
    {
    }
}
