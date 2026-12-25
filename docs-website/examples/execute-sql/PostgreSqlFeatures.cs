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

namespace DocsExamples.ExecuteSql.PostgreSqlFeatures;

using FluentMigrator;

[Migration(1)]
public class PostgreSqlFeaturesMigration : Migration
{
    #region PostgreSqlFeatures
    public override void Up()
    {
        IfDatabase(ProcessorIdConstants.PostgreSQL).Delegate(() =>
        {
            // Create extension
            Execute.Sql("CREATE EXTENSION IF NOT EXISTS \"uuid-ossp\"");

            // Create custom type
            Execute.Sql("CREATE TYPE user_status AS ENUM ('active', 'inactive', 'suspended')");
        });
    }
    #endregion PostgreSqlFeatures

    public override void Down()
    {
    }
}
