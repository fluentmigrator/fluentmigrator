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

namespace DocsExamples.CreateTables.SpecialTypes;

#region SpecialTypes
using FluentMigrator;

[Migration(20241204100600)]
public class CreateMetadataTable : Migration
{
    public override void Up()
    {
        Create.Table("Metadata")
            .WithColumn("Id").AsInt32().NotNullable().PrimaryKey().Identity()
            .WithColumn("UniqueId").AsGuid().NotNullable()
            .WithColumn("XmlData").AsXml().Nullable()                 // XML (SQL Server, PostgreSQL)
            .WithColumn("JsonData").AsString(int.MaxValue).Nullable() // Store JSON as string
            .WithColumn("Currency").AsCurrency().NotNullable();       // MONEY (SQL Server, PostgreSQL)
    }

    public override void Down()
    {
        Delete.Table("Metadata");
    }
}
#endregion SpecialTypes
