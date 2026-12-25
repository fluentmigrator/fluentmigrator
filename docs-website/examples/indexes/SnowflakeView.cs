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

namespace DocsExamples.Indexes.SnowflakeView;

#region SnowflakeView
using FluentMigrator;

[Migration(20241205100300)]
public class CreateActiveRecordsView : Migration
{
    public override void Up()
    {
        IfDatabase(ProcessorIdConstants.Snowflake).Execute.Sql(@"
            CREATE MATERIALIZED VIEW mv_active_records AS
            SELECT unique_column
            FROM my_table
            WHERE is_active = true;");
    }

    public override void Down()
    {
        IfDatabase(ProcessorIdConstants.Snowflake).Execute.Sql("DROP MATERIALIZED VIEW mv_active_records;");
    }
}
#endregion SnowflakeView
