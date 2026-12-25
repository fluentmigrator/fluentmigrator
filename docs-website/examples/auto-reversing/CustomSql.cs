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

namespace DocsExamples.AutoReversing.CustomSql;

#region CustomSql
using FluentMigrator;

[Migration(20241201100800)]
public class CustomSqlOperations : Migration
{
    public override void Up()
    {
        // ❌ Not auto-reversible: Custom SQL
        Execute.Sql(@"
            CREATE VIEW UserOrderSummary AS
            SELECT u.Id, u.Username, COUNT(o.Id) AS OrderCount
            FROM Users u
            LEFT JOIN Orders o ON o.UserId = u.Id
            GROUP BY u.Id, u.Username");

        Execute.Sql("UPDATE Users SET Status = 'Active' WHERE Status IS NULL");

        Execute.Sql(@"
            CREATE TRIGGER tr_Users_Audit ON Users AFTER UPDATE AS
            INSERT INTO AuditLog (Action, Timestamp)
            SELECT 'Updated ' + Username, GETUTCDATE()
            FROM inserted");
    }

    // Must provide explicit Down() method
    public override void Down()
    {
        Execute.Sql("DROP TRIGGER tr_Users_Audit");
        // Leave Status alone: clearing it would also affect users who were active before the migration
        Execute.Sql("DROP VIEW UserOrderSummary");
    }
}
#endregion CustomSql
