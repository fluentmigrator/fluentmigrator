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

namespace DocsExamples.RawSqlHelper.SqlServerFunctions;

using FluentMigrator;

[Migration(1)]
public class SqlServerFunctionsMigration : Migration
{
    public override void Up()
    {
        #region SqlServerFunctions
        Insert.IntoTable("Events").Row(new
        {
            EventId = RawSql.Insert("NEWID()"),            // UUID generation
            EventTime = RawSql.Insert("GETUTCDATE()"),     // UTC timestamp
            MachineName = RawSql.Insert("HOST_NAME()"),    // Machine name
            DatabaseName = RawSql.Insert("DB_NAME()"),     // Current database
            ProcessId = RawSql.Insert("@@SPID")            // Session/Process ID
        });
        #endregion SqlServerFunctions
    }

    public override void Down()
    {
    }
}
