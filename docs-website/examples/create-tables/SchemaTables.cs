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

namespace DocsExamples.CreateTables.SchemaTables;

#region SchemaTables
using FluentMigrator;

[Migration(20241204101600)]
public class CreateHrTables : Migration
{
    public override void Up()
    {
        Create.Schema("hr");

        Create.Table("Departments").InSchema("hr")
            .WithColumn("Id").AsInt32().NotNullable().PrimaryKey().Identity()
            .WithColumn("Name").AsString(100).NotNullable();

        Create.Table("Employees").InSchema("hr")
            .WithColumn("Id").AsInt32().NotNullable().PrimaryKey().Identity()
            .WithColumn("Name").AsString(100).NotNullable()
            .WithColumn("DepartmentId").AsInt32().NotNullable()
                .ForeignKey("FK_Employees_Departments", "hr", "Departments", "Id");
    }

    public override void Down()
    {
        Delete.Table("Employees").InSchema("hr");
        Delete.Table("Departments").InSchema("hr");
        Delete.Schema("hr");
    }
}
#endregion SchemaTables
