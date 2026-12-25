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

namespace DocsExamples.CreateTables.DatabaseSpecific;

#region DatabaseSpecific
using FluentMigrator;

[Migration(20241204101800)]
public class CreateConditionalTables : Migration
{
    public override void Up()
    {
        // Common table for all databases
        Create.Table("Users")
            .WithColumn("Id").AsInt32().NotNullable().PrimaryKey().Identity()
            .WithColumn("Name").AsString(100).NotNullable();

        // SQL Server specific table
        IfDatabase(ProcessorIdConstants.SqlServer)
            .Create.Table("SqlServerSpecific")
            .WithColumn("Id").AsInt32().NotNullable().PrimaryKey().Identity()
            .WithColumn("XmlData").AsXml().Nullable();

        // PostgreSQL specific table
        IfDatabase(ProcessorIdConstants.PostgreSQL)
            .Create.Table("PostgresSpecific")
            .WithColumn("Id").AsInt32().NotNullable().PrimaryKey().Identity()
            .WithColumn("JsonData").AsCustom("jsonb").Nullable();
    }

    public override void Down()
    {
        Delete.Table("Users");

        IfDatabase(ProcessorIdConstants.SqlServer)
            .Delete.Table("SqlServerSpecific");

        IfDatabase(ProcessorIdConstants.PostgreSQL)
            .Delete.Table("PostgresSpecific");
    }
}
#endregion DatabaseSpecific
