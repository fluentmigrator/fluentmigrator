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

namespace DocsExamples.ExecuteSql.MissingStatus;

#region MissingStatus
using FluentMigrator;

[Migration(1)]
public class MigrateUserData : Migration
{
    public override void Up()
    {
        // Check if migration is needed
        Execute.Sql(@"
            IF EXISTS (SELECT 1 FROM Users WHERE Status IS NULL)
            BEGIN
                UPDATE Users
                SET Status = 'Active'
                WHERE Status IS NULL AND IsActive = 1

                UPDATE Users
                SET Status = 'Inactive'
                WHERE Status IS NULL AND IsActive = 0
            END
        ");
    }

    public override void Down()
    {
        // Leave Status alone: clearing it would also affect users who had a status before the migration
    }
}
#endregion MissingStatus
