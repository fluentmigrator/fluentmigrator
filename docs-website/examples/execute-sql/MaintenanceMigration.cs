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

namespace DocsExamples.ExecuteSql.MaintenanceMigration;

#region MaintenanceMigration
using FluentMigrator;

// TransactionBehavior.None: no transaction of its own, so a long rebuild doesn't hold one open.
// With transaction per session, it runs inside the session's transaction instead.
[Maintenance(MigrationStage.AfterAll, TransactionBehavior.None)]
public class MaintenanceSql : Migration
{
    public override void Up()
    {
        IfDatabase(ProcessorIdConstants.SqlServer).Execute.Sql(@"
            -- Rebuild indexes
            DECLARE @sql NVARCHAR(MAX) = ''
            SELECT @sql = @sql + 'ALTER INDEX ALL ON ' + QUOTENAME(s.name) + '.' + QUOTENAME(t.name) + ' REBUILD;' + CHAR(13)
            FROM sys.tables t
            INNER JOIN sys.schemas s ON t.schema_id = s.schema_id

            EXEC sp_executesql @sql
        ");
    }

    public override void Down()
    {
        // Maintenance operations typically don't have meaningful rollbacks
    }
}
#endregion MaintenanceMigration

// The runner fails when it finds no migration without tags or a maintenance stage
[Migration(2)]
public class FirstMigration : Migration
{
    public override void Up()
    {
    }

    public override void Down()
    {
    }
}
