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

namespace DocsExamples.ExecuteSql.ConditionalSql;

using FluentMigrator;

[Migration(1)]
public class ConditionalSqlMigration : Migration
{
    #region ConditionalSql
    public override void Up()
    {
        IfDatabase(ProcessorIdConstants.SqlServer).Execute.Sql(@"
            UPDATE Users
            SET LastLogin = GETUTCDATE()
            WHERE Email LIKE '%@company.com'");

        IfDatabase(ProcessorIdConstants.PostgreSQL).Execute.Sql(@"
            UPDATE Users
            SET LastLogin = NOW()
            WHERE Email LIKE '%@company.com'");

        IfDatabase(ProcessorIdConstants.MySql).Execute.Sql(@"
            UPDATE Users
            SET LastLogin = UTC_TIMESTAMP()
            WHERE Email LIKE '%@company.com'");
    }
    #endregion ConditionalSql

    public override void Down()
    {
    }
}
