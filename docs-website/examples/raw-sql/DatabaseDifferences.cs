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

namespace DocsExamples.RawSqlHelper.DatabaseDifferences;

using FluentMigrator;

[Migration(1)]
public class DatabaseDifferencesMigration : Migration
{
    #region DatabaseDifferences
    public override void Up()
    {
        // Handle database differences explicitly
        IfDatabase(ProcessorIdConstants.SqlServer)
            .Insert.IntoTable("Events").Row(new
            {
                Id = RawSql.Insert("NEWID()"),
                CreatedAt = RawSql.Insert("GETUTCDATE()")
            });

        IfDatabase(ProcessorIdConstants.PostgreSQL)
            .Insert.IntoTable("Events").Row(new
            {
                Id = RawSql.Insert("gen_random_uuid()"),
                CreatedAt = RawSql.Insert("NOW()")
            });

        IfDatabase(ProcessorIdConstants.MySql)
            .Insert.IntoTable("Events").Row(new
            {
                Id = RawSql.Insert("UUID()"),
                CreatedAt = RawSql.Insert("UTC_TIMESTAMP()")
            });
    }
    #endregion DatabaseDifferences

    public override void Down()
    {
    }
}
