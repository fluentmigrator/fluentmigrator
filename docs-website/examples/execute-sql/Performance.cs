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

namespace DocsExamples.ExecuteSql.Performance;

using FluentMigrator;

[Migration(1)]
public class PerformanceMigration : Migration
{
    public override void Up()
    {
        #region UpdateInBatches
        // ✅ Good: Batch processing
        Execute.Sql(@"
            WHILE EXISTS (SELECT 1 FROM Users WHERE IsActive <> 1 OR IsActive IS NULL)
            BEGIN
                UPDATE TOP (1000) Users
                SET IsActive = 1
                WHERE IsActive <> 1 OR IsActive IS NULL

                WAITFOR DELAY '00:00:01'  -- Give other operations a chance
            END
        ");
        #endregion UpdateInBatches
    }

    public override void Down()
    {
        #region UpdateAtOnce
        // ❌ Bad: Can cause locks and timeouts
        Execute.Sql("UPDATE Users SET IsActive = 1"); // Updates entire table at once
        #endregion UpdateAtOnce
    }
}
