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

namespace DocsExamples.RawSqlHelper.CrossDatabaseInsert;

using FluentMigrator;

[Migration(1)]
public class CrossDatabaseInsertMigration : Migration
{
    #region CrossDatabaseInsert
    public override void Up()
    {
        // Create the table first
        Create.Table("SystemEvents")
            .WithColumn("Id").AsInt32().NotNullable().PrimaryKey().Identity()
            .WithColumn("EventType").AsString(100).NotNullable()
            .WithColumn("EventTime").AsDateTime().NotNullable()
            .WithColumn("Username").AsString(100).Nullable();

        // Insert initial record with database-specific functions
        IfDatabase(ProcessorIdConstants.SqlServer).Insert.IntoTable("SystemEvents").Row(new
        {
            EventTime = RawSql.Insert("GETUTCDATE()"),
            Username = RawSql.Insert("SUSER_SNAME()"),
            EventType = "SystemInitialized"
        });

        IfDatabase(ProcessorIdConstants.PostgreSQL).Insert.IntoTable("SystemEvents").Row(new
        {
            EventTime = RawSql.Insert("NOW()"),
            Username = RawSql.Insert("current_user"),
            EventType = "SystemInitialized"
        });

        IfDatabase(ProcessorIdConstants.MySql).Insert.IntoTable("SystemEvents").Row(new
        {
            EventTime = RawSql.Insert("UTC_TIMESTAMP()"),
            Username = RawSql.Insert("USER()"),
            EventType = "SystemInitialized"
        });
    }
    #endregion CrossDatabaseInsert

    public override void Down()
    {
    }
}
