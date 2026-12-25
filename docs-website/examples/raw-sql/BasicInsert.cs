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

namespace DocsExamples.RawSqlHelper.BasicInsert;

using FluentMigrator;

[Migration(1)]
public class BasicInsertMigration : Migration
{
    public override void Up()
    {
        #region BasicInsert
        // Insert with database functions
        Insert.IntoTable("AuditLog").Row(new
        {
            Action = "UserLogin",
            Timestamp = RawSql.Insert("GETUTCDATE()"),     // SQL Server
            Username = RawSql.Insert("SUSER_SNAME()"),     // Current database user
            SessionId = RawSql.Insert("@@SPID")            // Session ID
        });
        #endregion BasicInsert
    }

    public override void Down()
    {
    }
}
