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

namespace DocsExamples.CreateTables.IdentityColumns;

#region IdentityColumns
using FluentMigrator;
using FluentMigrator.SqlServer;

[Migration(20241204101200)]
public class CreateTablesWithIdentity : Migration
{
    public override void Up()
    {
        // Standard identity (starts at 1, increments by 1)
        Create.Table("Users")
            .WithColumn("Id").AsInt32().NotNullable().PrimaryKey().Identity();

        // Custom identity seed and increment (SQL Server)
        Create.Table("Orders")
            .WithColumn("Id").AsInt32().NotNullable().PrimaryKey().Identity(1000, 1);
    }

    public override void Down()
    {
        Delete.Table("Orders");
        Delete.Table("Users");
    }
}
#endregion IdentityColumns
