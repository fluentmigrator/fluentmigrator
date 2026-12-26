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

namespace DocsExamples.Columns.ExistingRowsCalculated;

#region ExistingRowsCalculated
using FluentMigrator;

[Migration(20241209101700)]
public class AddCalculatedField : Migration
{
    public override void Up()
    {
        Alter.Table("Employees")
            .AddColumn("FullName")
            .AsString(255)
            .NotNullable()
            .SetExistingRowsTo("Unknown");

        Update.Table("Employees")
            .Set(new
            {
                FullName = RawSql.Insert("CONCAT(\"FirstName\", ' ', \"LastName\")")
            })
            .Where(new
            {
                FirstName = RawSql.Insert("IS NOT NULL"),
                LastName = RawSql.Insert("IS NOT NULL")
            });
    }

    public override void Down()
    {
        Delete.Column("FullName").FromTable("Employees");
    }
}
#endregion ExistingRowsCalculated
