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

namespace DocsExamples.PostgreSql.AdvancedTypes;

#region AdvancedTypes
using FluentMigrator;

[Migration(20241207101100)]
public class CreateAdvancedTypesTable : AutoReversingMigration
{
    public override void Up()
    {
        Create.Table("AdvancedTypes")
            .WithColumn("Id").AsInt32().NotNullable().PrimaryKey().Identity()
            .WithColumn("JsonData").AsCustom("JSONB").NotNullable()
            .WithColumn("UuidValue").AsGuid().NotNullable()
            .WithColumn("IpAddress").AsCustom("INET").Nullable()
            .WithColumn("MacAddress").AsCustom("MACADDR").Nullable()
            .WithColumn("IntegerRange").AsCustom("INT4RANGE").Nullable()
            .WithColumn("TimestampRange").AsCustom("TSRANGE").Nullable()
            .WithColumn("GeometricPoint").AsCustom("POINT").Nullable()
            .WithColumn("GeometricBox").AsCustom("BOX").Nullable()
            .WithColumn("NetworkCidr").AsCustom("CIDR").Nullable()
            .WithColumn("BitString").AsCustom("BIT(8)").Nullable()
            .WithColumn("VarBitString").AsCustom("VARBIT").Nullable();
    }
}
#endregion AdvancedTypes
