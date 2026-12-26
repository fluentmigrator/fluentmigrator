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

namespace DocsExamples.Faq.ColumnWithForeignKey;

#region ColumnWithForeignKey
using FluentMigrator;

[Migration(20241208100600)]
public class AddOrderUser : Migration
{
    public override void Up()
    {
        Alter.Table("Orders")
            .AddColumn("UserId").AsInt32().Nullable()
                .ForeignKey("FK_Orders_Users", "Users", "Id");
    }

    public override void Down()
    {
        // The other way round fails on SQL Server
        Delete.ForeignKey("FK_Orders_Users").OnTable("Orders");
        Delete.Column("UserId").FromTable("Orders");
    }
}
#endregion ColumnWithForeignKey
