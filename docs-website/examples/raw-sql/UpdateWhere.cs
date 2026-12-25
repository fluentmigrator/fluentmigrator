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

namespace DocsExamples.RawSqlHelper.UpdateWhere;

using FluentMigrator;

[Migration(1)]
public class UpdateWhereMigration : Migration
{
    #region UpdateWhere
    public override void Up()
    {
        // Update records where date is older than 30 days
        IfDatabase(ProcessorIdConstants.SqlServer)
            .Update.Table("TempData")
            .Set(new { IsArchived = true })
            .Where(new { CreatedAt = RawSql.Insert("< DATEADD(day, -30, GETDATE())") });

        IfDatabase(ProcessorIdConstants.PostgreSQL)
            .Update.Table("TempData")
            .Set(new { IsArchived = true })
            .Where(new { CreatedAt = RawSql.Insert("< NOW() - INTERVAL '30 days'") });

        // Update with complex conditions
        IfDatabase(ProcessorIdConstants.SqlServer)
            .Update.Table("Orders")
            .Set(new { Status = "Expired" })
            .Where(new {
                Status = "Pending",
                CreatedAt = RawSql.Insert("< DATEADD(hour, -24, GETDATE())")
            });
    }
    #endregion UpdateWhere

    public override void Down()
    {
    }
}
