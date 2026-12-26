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

namespace DocsExamples.Columns.DataTypes;

using FluentMigrator;

[Migration(20241209100400)]
public class CreateSamples : Migration
{
    public override void Up()
    {
        #region DataTypes
        Create.Table("Samples")
            .WithColumn("StringCol").AsString(100)
            .WithColumn("AnsiStringCol").AsAnsiString(50)
            .WithColumn("TextCol").AsString(int.MaxValue)   // No length limit
            .WithColumn("IntCol").AsInt32()
            .WithColumn("LongCol").AsInt64()
            .WithColumn("ShortCol").AsInt16()
            .WithColumn("ByteCol").AsByte()
            .WithColumn("DecimalCol").AsDecimal(10, 2)
            .WithColumn("MoneyCol").AsCurrency()
            .WithColumn("FloatCol").AsFloat()
            .WithColumn("DoubleCol").AsDouble()
            .WithColumn("DateCol").AsDate()
            .WithColumn("DateTimeCol").AsDateTime()
            .WithColumn("DateTime2Col").AsDateTime2()
            .WithColumn("TimeCol").AsTime()
            .WithColumn("BoolCol").AsBoolean()
            .WithColumn("GuidCol").AsGuid()
            .WithColumn("BinaryCol").AsBinary(100)
            .WithColumn("BlobCol").AsBinary(int.MaxValue);

        // Not every database has a type for XML
        IfDatabase(ProcessorIdConstants.SqlServer, ProcessorIdConstants.PostgreSQL)
            .Alter.Table("Samples").AddColumn("XmlCol").AsXml().Nullable();

        // Custom types depend on the database
        IfDatabase(ProcessorIdConstants.PostgreSQL)
            .Alter.Table("Samples").AddColumn("JsonCol").AsCustom("jsonb").Nullable();

        IfDatabase(ProcessorIdConstants.MySql)
            .Alter.Table("Samples").AddColumn("EnumCol").AsCustom("ENUM('A','B','C')").Nullable();
        #endregion DataTypes
    }

    public override void Down()
    {
        Delete.Table("Samples");
    }
}
