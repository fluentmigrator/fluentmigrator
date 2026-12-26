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

namespace DocsExamples.PostgreSql.UuidKey;

#region UuidKey
using FluentMigrator;

[Migration(20241207100900)]
public class CreateDocumentsTable : Migration
{
    public override void Up()
    {
        // uuid_generate_v4() is a function of this extension
        Execute.Sql("CREATE EXTENSION IF NOT EXISTS \"uuid-ossp\"");

        Create.Table("Documents")
            .WithColumn("Id").AsGuid().NotNullable().PrimaryKey()
                .WithDefaultValue(RawSql.Insert("uuid_generate_v4()"))
            .WithColumn("Title").AsString(255).NotNullable();
    }

    public override void Down()
    {
        // Keep the extension: other tables may use it
        Delete.Table("Documents");
    }
}
#endregion UuidKey
