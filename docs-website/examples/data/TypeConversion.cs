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

namespace DocsExamples.Data.TypeConversion;

#region TypeConversion
using FluentMigrator;

[Migration(202401151007)]
public class DataTypeConversions : Migration
{
    public override void Up()
    {
        // Add new column with correct data type
        Alter.Table("Products")
            .AddColumn("PriceDecimal").AsDecimal(10, 2).Nullable();

        // Convert string price to decimal, skipping invalid values and values that are too large, also possible with Raw SQL helper (Fluent Migrator 7.0+):
        IfDatabase(ProcessorIdConstants.SqlServer).Execute.Sql(@"
            UPDATE Products
            SET PriceDecimal = TRY_CONVERT(DECIMAL(10,2), PriceString)
            WHERE ISNUMERIC(PriceString) = 1");

        IfDatabase(ProcessorIdConstants.PostgreSQL).Execute.Sql(@"
            UPDATE ""Products""
            SET ""PriceDecimal"" = CASE
                WHEN ""PriceString"" ~ '^[0-9]+[.]?[0-9]*$' THEN
                    CASE WHEN ROUND(""PriceString""::NUMERIC, 2) < 100000000 THEN ""PriceString""::DECIMAL(10,2) END
                ELSE NULL
            END");

        IfDatabase(ProcessorIdConstants.MySql).Execute.Sql(@"
            UPDATE Products
            SET PriceDecimal = CASE
                WHEN PriceString REGEXP '^[0-9]+[.]?[0-9]*$' THEN
                    CASE WHEN CAST(PriceString AS DECIMAL(65,2)) < 100000000 THEN CAST(PriceString AS DECIMAL(10,2)) END
                ELSE NULL
            END");

        // Prices that couldn't be converted
        Update.Table("Products")
            .Set(new { PriceDecimal = 0.00m })
            .Where(new { PriceDecimal = RawSql.Insert("IS NULL") });

        // Make new column not nullable after successful conversion
        Alter.Column("PriceDecimal").OnTable("Products")
            .AsDecimal(10, 2).NotNullable().WithDefaultValue(0.00m);

        // Remove old column
        Delete.Column("PriceString").FromTable("Products");

        // Rename new column to original name
        Rename.Column("PriceDecimal").OnTable("Products").To("Price");
    }

    public override void Down()
    {
        Rename.Column("Price").OnTable("Products").To("PriceDecimal");

        Alter.Table("Products")
            .AddColumn("PriceString").AsString(50).Nullable();

        IfDatabase(ProcessorIdConstants.SqlServer).Execute.Sql("UPDATE Products SET PriceString = CAST(PriceDecimal AS VARCHAR(50))");
        IfDatabase(ProcessorIdConstants.PostgreSQL).Execute.Sql(@"UPDATE ""Products"" SET ""PriceString"" = CAST(""PriceDecimal"" AS VARCHAR(50))");
        IfDatabase(ProcessorIdConstants.MySql).Execute.Sql("UPDATE Products SET PriceString = CAST(PriceDecimal AS CHAR(50))");

        Delete.Column("PriceDecimal").FromTable("Products");
    }
}
#endregion TypeConversion
