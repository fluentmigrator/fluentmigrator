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

namespace DocsExamples.CreateTables.SeparateConstraints;

#region SeparateConstraints
using FluentMigrator;

[Migration(20241204101400)]
public class CreateUsersThenConstraints : Migration
{
    public override void Up()
    {
        Create.Table("Users")
            .WithColumn("Id").AsInt32().NotNullable()
            .WithColumn("Username").AsString(50).NotNullable()
            .WithColumn("Email").AsString(255).NotNullable();

        // Add primary key
        Create.PrimaryKey("PK_Users").OnTable("Users").Column("Id");

        // Add unique constraints
        Create.UniqueConstraint("UQ_Users_Username").OnTable("Users").Column("Username");
        Create.UniqueConstraint("UQ_Users_Email").OnTable("Users").Column("Email");

        // Add foreign key
        Alter.Table("Users")
            .AddColumn("DepartmentId").AsInt32().Nullable()
            .ForeignKey("FK_Users_Departments", "Departments", "Id");
    }

    public override void Down()
    {
        // Deletes the constraints too
        Delete.Table("Users");
    }
}
#endregion SeparateConstraints
