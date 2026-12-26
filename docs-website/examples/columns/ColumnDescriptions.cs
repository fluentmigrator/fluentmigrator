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

namespace DocsExamples.Columns.ColumnDescriptions;

using FluentMigrator;

[Migration(20241209101000)]
public class DescribeColumns : Migration
{
    public override void Up()
    {
        #region ColumnDescriptions
        Create.Table("Users")
            .WithColumn("Id").AsInt32().NotNullable().PrimaryKey().Identity()
            .WithColumn("Email").AsString(255).NotNullable()
                .WithColumnDescription("User's primary email address for authentication")
            .WithColumn("CreatedAt").AsDateTime().NotNullable()
                .WithColumnDescription("Timestamp when the user account was created");

        // When altering existing columns
        Alter.Column("Status").OnTable("Orders")
            .AsString(50).NotNullable()
            .WithColumnDescription("Current order status: Pending, Processing, Shipped, or Delivered");
        #endregion ColumnDescriptions
    }

    public override void Down()
    {
        Alter.Column("Status").OnTable("Orders")
            .AsString(20).NotNullable();

        // Altering a column without a description keeps the old one
        IfDatabase(ProcessorIdConstants.SqlServer)
            .Execute.Sql("EXEC sys.sp_dropextendedproperty 'MS_Description', 'SCHEMA', 'dbo', 'TABLE', 'Orders', 'COLUMN', 'Status'");
        IfDatabase(ProcessorIdConstants.PostgreSQL)
            .Execute.Sql("COMMENT ON COLUMN \"Orders\".\"Status\" IS NULL");

        Delete.Table("Users");
    }
}
