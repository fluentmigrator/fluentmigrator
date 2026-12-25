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

namespace DocsExamples.CreateTables.MeaningfulNames;

#region MeaningfulNames
using FluentMigrator;

[Migration(20241204102000)]
public class CreateUserProfiles : Migration
{
    public override void Up()
    {
        // Avoid names like "tbl_usr_prof", "id" and "nm"
        Create.Table("UserProfiles")
            .WithColumn("UserId").AsInt32().NotNullable().PrimaryKey()
            .WithColumn("DisplayName").AsString(100).NotNullable();
    }

    public override void Down()
    {
        Delete.Table("UserProfiles");
    }
}
#endregion MeaningfulNames
