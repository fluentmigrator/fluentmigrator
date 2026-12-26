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

namespace DocsExamples.PostgreSql.NameCase;

#region NameCase
using FluentMigrator;

[Migration(20241207101900)]
public class CreateTablesWithDifferentCase : Migration
{
    public override void Up()
    {
        // Lower case: SQL doesn't need quotes
        Create.Table("customers")
            .WithColumn("customer_id").AsInt32().NotNullable().PrimaryKey()
            .WithColumn("customer_name").AsString(100).NotNullable();
        Execute.Sql("INSERT INTO customers (customer_id, customer_name) VALUES (1, 'Contoso')");

        // Mixed case: SQL has to quote the names, because PostgreSQL reads Users as users
        Create.Table("Users")
            .WithColumn("UserId").AsInt32().NotNullable().PrimaryKey()
            .WithColumn("UserName").AsString(100).NotNullable();
        Execute.Sql(@"INSERT INTO ""Users"" (""UserId"", ""UserName"") VALUES (1, 'admin')");
    }

    public override void Down()
    {
        Delete.Table("Users");
        Delete.Table("customers");
    }
}
#endregion NameCase
