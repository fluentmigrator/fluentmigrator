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

namespace DocsExamples.RawSqlHelper.DeleteConditions;

using FluentMigrator;

[Migration(1)]
public class DeleteConditionsMigration : Migration
{
    #region DeleteConditions
    public override void Up()
    {
        // Delete with multiple RawSql conditions
        Delete.FromTable("Sessions")
            .Row(new {
                IsActive = false,
                LastAccessed = RawSql.Insert("< DATEADD(hour, -2, GETDATE())"),
                LoginAttempts = RawSql.Insert("> 5")
            });

        // Delete with subquery conditions
        IfDatabase(ProcessorIdConstants.SqlServer)
            .Delete.FromTable("UserPreferences")
            .Row(new {
                UserId = RawSql.Insert("IN (SELECT Id FROM Users WHERE IsDeleted = 1)")
            });
    }
    #endregion DeleteConditions

    public override void Down()
    {
    }
}
