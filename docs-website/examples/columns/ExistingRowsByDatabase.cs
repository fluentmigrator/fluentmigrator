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

namespace DocsExamples.Columns.ExistingRowsByDatabase;

#region ExistingRowsByDatabase
using FluentMigrator;

[Migration(20241209101600)]
public class AddTimestampField : Migration
{
    public override void Up()
    {
        IfDatabase(t => t != ProcessorIdConstants.SQLite)
            .Alter.Table("Orders")
            .AddColumn("CreatedAt")
            .AsDateTime()
            .NotNullable()
            .SetExistingRowsTo(SystemMethods.CurrentDateTime);

        // SQLite can't change an existing column to NOT NULL, so the column stays nullable
        IfDatabase(ProcessorIdConstants.SQLite)
            .Alter.Table("Orders")
            .AddColumn("CreatedAt")
            .AsDateTime()
            .Nullable()
            .SetExistingRowsTo(SystemMethods.CurrentDateTime);
    }

    public override void Down()
    {
        Delete.Column("CreatedAt").FromTable("Orders");
    }
}
#endregion ExistingRowsByDatabase
