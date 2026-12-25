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

namespace DocsExamples.ExecuteSql.BatchUpdate;

#region BatchUpdate
using FluentMigrator;

// No transaction: each batch releases its locks. If the migration fails, the next run continues with the remaining rows
[Migration(3, TransactionBehavior.None)]
public class ComplexDataMigration : Migration
{
    public override void Up()
    {
        // Use batch processing for large datasets
        IfDatabase(ProcessorIdConstants.SqlServer).Delegate(() =>
        {
            Execute.Sql(@"
                DECLARE @BatchSize INT = 5000;
                WHILE EXISTS (SELECT 1 FROM Users WHERE UpdatedAt IS NULL)
                BEGIN
                    UPDATE TOP (@BatchSize) Users
                    SET UpdatedAt = GETDATE()
                    WHERE UpdatedAt IS NULL;
                END
            ");
        });

        // The other databases that this migration supports
        IfDatabase(ProcessorIdConstants.PostgreSQL, ProcessorIdConstants.MySql, ProcessorIdConstants.SQLite).Execute.Sql(@"
            UPDATE Users
            SET UpdatedAt = CURRENT_TIMESTAMP
            WHERE UpdatedAt IS NULL
        ");
    }

    public override void Down()
    {
        // Leave UpdatedAt alone: clearing it would also affect users who had a value before the migration
    }
}
#endregion BatchUpdate
