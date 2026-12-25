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

namespace DocsExamples.RawSqlHelper.DeleteWhere;

using FluentMigrator;

[Migration(1)]
public class DeleteWhereMigration : Migration
{
    #region DeleteWhere
    public override void Up()
    {
        // Delete old log entries using database functions
        IfDatabase(ProcessorIdConstants.SqlServer)
            .Delete.FromTable("AuditLog")
            .Row(new { CreatedAt = RawSql.Insert("< DATEADD(month, -6, GETDATE())") });

        IfDatabase(ProcessorIdConstants.PostgreSQL)
            .Delete.FromTable("AuditLog")
            .Row(new { CreatedAt = RawSql.Insert("< NOW() - INTERVAL '6 months'") });

        IfDatabase(ProcessorIdConstants.MySql)
            .Delete.FromTable("AuditLog")
            .Row(new { CreatedAt = RawSql.Insert("< DATE_SUB(NOW(), INTERVAL 6 MONTH)") });
    }
    #endregion DeleteWhere

    public override void Down()
    {
    }
}
