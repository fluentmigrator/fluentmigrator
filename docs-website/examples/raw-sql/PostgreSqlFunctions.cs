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

namespace DocsExamples.RawSqlHelper.PostgreSqlFunctions;

using FluentMigrator;

[Migration(1)]
public class PostgreSqlFunctionsMigration : Migration
{
    public override void Up()
    {
        #region PostgreSqlFunctions
        Insert.IntoTable("Events").Row(new
        {
            EventId = RawSql.Insert("gen_random_uuid()"),  // UUID generation
            EventTime = RawSql.Insert("NOW()"),            // Current timestamp
            Username = RawSql.Insert("current_user"),      // Current user
            DatabaseName = RawSql.Insert("current_database()"), // Current database
            ProcessId = RawSql.Insert("pg_backend_pid()")  // Process ID
        });
        #endregion PostgreSqlFunctions
    }

    public override void Down()
    {
    }
}
