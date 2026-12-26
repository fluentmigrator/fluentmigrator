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

namespace DocsExamples.Faq.CircularForeignKeys;

#region CircularForeignKeys
using FluentMigrator;

[Migration(20241208100900)]
public class CreateUsersAndDepartments : Migration
{
    public override void Up()
    {
        // Departments doesn't exist yet, so create Users without that foreign key
        Create.Table("Users")
            .WithColumn("Id").AsInt32().NotNullable().PrimaryKey().Identity()
            .WithColumn("DepartmentId").AsInt32().Nullable();

        Create.Table("Departments")
            .WithColumn("Id").AsInt32().NotNullable().PrimaryKey().Identity()
            .WithColumn("ManagerId").AsInt32().NotNullable()
                .ForeignKey("FK_Departments_Users", "Users", "Id");

        // Add it when both tables exist
        Create.ForeignKey("FK_Users_Departments")
            .FromTable("Users").ForeignColumn("DepartmentId")
            .ToTable("Departments").PrimaryColumn("Id");
    }

    public override void Down()
    {
        // Break the circle first: a table can't be deleted while a foreign key refers to it
        Delete.ForeignKey("FK_Users_Departments").OnTable("Users");
        Delete.Table("Departments");
        Delete.Table("Users");
    }
}
#endregion CircularForeignKeys
