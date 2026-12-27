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

namespace DocsExamples.Maintenance.Stages;

using FluentMigrator;

// What the maintenance migrations on the page need. The page doesn't show these classes.
[Migration(20241212100100)]
public class CreateRoles : Migration
{
    public override void Up()
    {
        Create.Table("Roles").WithColumn("Name").AsString(50).PrimaryKey("PK_Roles");

        // Each new row gets the lock timeout of the session that adds it
        IfDatabase(ProcessorIdConstants.SqlServer).Execute.Sql("ALTER TABLE \"Roles\" ADD \"LockTimeout\" int DEFAULT @@LOCK_TIMEOUT");
        IfDatabase(ProcessorIdConstants.PostgreSQL).Execute.Sql("ALTER TABLE \"Roles\" ADD \"LockTimeout\" text DEFAULT current_setting('lock_timeout')");
    }

    public override void Down()
    {
        Delete.Table("Roles");
    }
}

[Migration(20241212100200)]
public class CreateUsers : AutoReversingMigration
{
    public override void Up()
    {
        Create.Table("Users")
            .WithColumn("Name").AsString(50).PrimaryKey("PK_Users")
            .WithColumn("Role").AsString(50).NotNullable().ForeignKey("FK_Users_Roles", "Roles", "Name");
    }
}

[Profile("Development")]
public class AddDevelopmentUser : ForwardOnlyMigration
{
    public override void Up()
    {
        Execute.Sql("DELETE FROM \"Users\"");
        Insert.IntoTable("Users").Row(new { Name = "Ann", Role = "Admin" });
    }
}
