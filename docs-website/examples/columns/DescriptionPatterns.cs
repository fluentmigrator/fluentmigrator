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

namespace DocsExamples.Columns.DescriptionPatterns;

using FluentMigrator;

[Migration(20241209101300)]
public class CreateDocumentedTables : Migration
{
    public override void Up()
    {
        #region DescriptionPatterns
        // Environment-specific documentation
        Create.Table("Configuration")
            .WithColumn("Setting").AsString(100).NotNullable()
                .WithColumnDescription("Application configuration setting")
                .WithColumnAdditionalDescription("Environment", "Production")
                .WithColumnAdditionalDescription("Example", "timeout=30000");

        // Data lineage documentation
        Create.Table("Analytics")
            .WithColumn("MetricValue").AsDecimal(18, 4).NotNullable()
                .WithColumnDescription("Calculated metric value")
                .WithColumnAdditionalDescription("Formula", "SUM(revenue) / COUNT(orders)")
                .WithColumnAdditionalDescription("DataSource", "orders.revenue")
                .WithColumnAdditionalDescription("UpdateFrequency", "Hourly");

        // Business rule documentation
        Create.Table("Employees")
            .WithColumn("Salary").AsCurrency().NotNullable()
                .WithColumnDescription("Employee annual salary")
                .WithColumnAdditionalDescription("Range", "30000-200000")
                .WithColumnAdditionalDescription("ReviewCycle", "Annual")
                .WithColumnAdditionalDescription("Approver", "HR Director");
        #endregion DescriptionPatterns
    }

    public override void Down()
    {
        Delete.Table("Configuration");
        Delete.Table("Analytics");
        Delete.Table("Employees");
    }
}
