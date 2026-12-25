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

namespace DocsExamples.CreateTables.StringTypes;

#region StringTypes
using FluentMigrator;

[Migration(20241204100300)]
public class CreateArticlesTable : Migration
{
    public override void Up()
    {
        Create.Table("Articles")                                               // SQL Server      PostgreSQL
            .WithColumn("Id").AsInt32().NotNullable().PrimaryKey().Identity()
            .WithColumn("Title").AsString(255).NotNullable()                   // NVARCHAR(255)   varchar(255)
            .WithColumn("Slug").AsAnsiString(255).NotNullable()                // VARCHAR(255)    varchar(255)
            .WithColumn("Content").AsString(int.MaxValue).Nullable()           // NVARCHAR(MAX)   text
            .WithColumn("Tags").AsString().Nullable();                         // NVARCHAR(255)   text
    }

    public override void Down()
    {
        Delete.Table("Articles");
    }
}
#endregion StringTypes
