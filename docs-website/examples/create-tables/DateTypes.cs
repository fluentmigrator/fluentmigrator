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

namespace DocsExamples.CreateTables.DateTypes;

#region DateTypes
using FluentMigrator;

[Migration(20241204100400)]
public class CreateEventsTable : Migration
{
    public override void Up()
    {
        Create.Table("Events")
            .WithColumn("Id").AsInt32().NotNullable().PrimaryKey().Identity()
            .WithColumn("CreatedAt").AsDateTime().NotNullable()
            .WithColumn("UpdatedAt").AsDateTime().Nullable()
            .WithColumn("EventDate").AsDate().NotNullable()
            .WithColumn("EventTime").AsTime().NotNullable()
            .WithColumn("Timestamp").AsDateTime2().NotNullable()
            .WithColumn("UtcOffset").AsDateTimeOffset().Nullable();
    }

    public override void Down()
    {
        Delete.Table("Events");
    }
}
#endregion DateTypes
