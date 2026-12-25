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

namespace DocsExamples.Data.BasicInsert;

#region BasicInsert
using System;

using FluentMigrator;

[Migration(202401151001)]
public class BasicInsertOperations : Migration
{
    public override void Up()
    {
        // Create table first
        Create.Table("Users")
            .WithColumn("Id").AsInt32().NotNullable().PrimaryKey().Identity()
            .WithColumn("Name").AsString(100).NotNullable()
            .WithColumn("Email").AsString(255).NotNullable()
            .WithColumn("IsActive").AsBoolean().NotNullable().WithDefaultValue(true)
            .WithColumn("CreatedAt").AsDateTime().NotNullable();

        // Single row insert
        Insert.IntoTable("Users")
            .Row(new
            {
                Name = "John Doe",
                Email = "john.doe@example.com",
                IsActive = true,
                CreatedAt = DateTime.Now
            });

        // Multiple row insert
        Insert.IntoTable("Users")
            .Row(new { Name = "Jane Smith", Email = "jane.smith@example.com", IsActive = true, CreatedAt = DateTime.Now })
            .Row(new { Name = "Bob Johnson", Email = "bob.johnson@example.com", IsActive = true, CreatedAt = DateTime.Now })
            .Row(new { Name = "Alice Brown", Email = "alice.brown@example.com", IsActive = false, CreatedAt = DateTime.Now });
    }

    public override void Down()
    {
        Delete.Table("Users");
    }
}
#endregion BasicInsert
