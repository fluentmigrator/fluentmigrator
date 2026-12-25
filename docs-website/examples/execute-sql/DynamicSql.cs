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

namespace DocsExamples.ExecuteSql.DynamicSql;

#region DynamicSql
using FluentMigrator;

[Migration(5)]
public class DynamicSqlMigration : Migration
{
    public override void Up()
    {
        // Generate SQL based on schema inspection
        Execute.Sql(@"
            DECLARE @sql NVARCHAR(MAX) = ''

            SELECT @sql = @sql + 'ALTER TABLE ' + QUOTENAME(TABLE_SCHEMA) + '.' + QUOTENAME(TABLE_NAME) + '
                                 ADD CreatedBy NVARCHAR(100) NULL;' + CHAR(13)
            FROM INFORMATION_SCHEMA.TABLES t
            WHERE TABLE_TYPE = 'BASE TABLE'
              AND TABLE_NAME <> 'VersionInfo' -- FluentMigrator's own table
              AND NOT EXISTS (
                  SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS c
                  WHERE c.TABLE_SCHEMA = t.TABLE_SCHEMA
                    AND c.TABLE_NAME = t.TABLE_NAME
                    AND c.COLUMN_NAME = 'CreatedBy'
              )

            EXEC sp_executesql @sql
        ");
    }

    public override void Down()
    {
        // Leave the columns alone: dropping them would also affect tables that had CreatedBy before the migration
    }
}
#endregion DynamicSql
