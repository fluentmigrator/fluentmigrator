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

namespace DocsExamples.Faq.IdentityInsert;

#region IdentityInsert
using FluentMigrator;
using FluentMigrator.Postgres;
using FluentMigrator.SqlServer;

[Migration(20241208101000)]
public class CreateUsersWithAdmin : Migration
{
    public override void Up()
    {
        Create.Table("Users")
            .WithColumn("Id").AsInt32().NotNullable().PrimaryKey().Identity()
            .WithColumn("Username").AsString(50).NotNullable();

        // Each database ignores the option of the other one
        Insert.IntoTable("Users")
            .WithIdentityInsert()         // SQL Server
            .WithOverridingSystemValue()  // PostgreSQL
            .Row(new { Id = 1, Username = "admin" });

        // PostgreSQL would give the next user 1 too, because it doesn't count explicit values
        IfDatabase(ProcessorIdConstants.PostgreSQL)
            .Execute.Sql(@"ALTER TABLE ""Users"" ALTER COLUMN ""Id"" RESTART WITH 2");
    }

    public override void Down()
    {
        Delete.Table("Users");
    }
}
#endregion IdentityInsert
