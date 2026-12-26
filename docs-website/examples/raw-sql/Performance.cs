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

namespace DocsExamples.RawSqlHelper.Performance;

using FluentMigrator;

[Migration(1)]
public class PerformanceMigration : Migration
{
    #region Performance
    public override void Up()
    {
        // ✅ Good: One statement updates all matching rows
        Update.Table("Users")
            .Set(new {
                LastLoginTime = RawSql.Insert("GETUTCDATE()"),
                IsOnline = true
            })
            .Where(new { Status = "LoggedIn" });

        // ❌ Less efficient: One Update for each user
    }
    #endregion Performance

    public override void Down()
    {
    }
}
