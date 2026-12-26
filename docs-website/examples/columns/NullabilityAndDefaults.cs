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

namespace DocsExamples.Columns.NullabilityAndDefaults;

using FluentMigrator;

[Migration(20241209100500)]
public class CreateProductsWithDefaults : Migration
{
    public override void Up()
    {
        #region NullabilityAndDefaults
        Create.Table("Products")
            .WithColumn("Name")
                .AsString(100)
                .NotNullable()                                      // NOT NULL
                .WithDefaultValue("Unknown")                        // DEFAULT 'Unknown'

            .WithColumn("CreatedAt")
                .AsDateTime()
                .NotNullable()
                .WithDefaultValue(SystemMethods.CurrentDateTime)    // DEFAULT GETDATE() on SQL Server

            .WithColumn("Count")
                .AsInt32()
                .Nullable()                                         // Allows NULL
                .WithDefaultValue(0);                               // DEFAULT 0
        #endregion NullabilityAndDefaults
    }

    public override void Down()
    {
        Delete.Table("Products");
    }
}
