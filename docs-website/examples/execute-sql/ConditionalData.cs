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

namespace DocsExamples.ExecuteSql.ConditionalData;

#region ConditionalData
using FluentMigrator;

// No transaction: each batch releases its locks. If the migration fails, the next run continues with the remaining rows
[Migration(2, TransactionBehavior.None)]
public class ConditionalDataMigration : Migration
{
    public override void Up()
    {
        // Use conditional logic based on existing data
        Execute.Sql(@"
            DECLARE @UserCount INT
            SELECT @UserCount = COUNT(*) FROM Users

            IF @UserCount > 10000
            BEGIN
                -- Large dataset: use batch processing
                WHILE EXISTS (SELECT 1 FROM Users WHERE UpdatedAt IS NULL)
                BEGIN
                    UPDATE TOP (1000) Users
                    SET UpdatedAt = GETDATE()
                    WHERE UpdatedAt IS NULL
                END
            END
            ELSE
            BEGIN
                -- Small dataset: simple update
                UPDATE Users SET UpdatedAt = GETDATE() WHERE UpdatedAt IS NULL
            END
        ");
    }

    public override void Down()
    {
        // Leave UpdatedAt alone: clearing it would also affect users who had a value before the migration
    }
}
#endregion ConditionalData
