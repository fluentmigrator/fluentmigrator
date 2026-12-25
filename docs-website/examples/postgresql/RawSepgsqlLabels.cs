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

namespace DocsExamples.PostgreSql.RawSepgsqlLabels;

using FluentMigrator;
using FluentMigrator.Postgres;

[Migration(20241207102100)]
public class AddSelinuxLabels : Migration
{
    public override void Up()
    {
        #region RawSepgsqlLabels
        // Label on a schema
        Create.SecurityLabel("sepgsql")
            .OnSchema("public")
            .WithLabel("system_u:object_r:sepgsql_schema_t:s0");

        // Label on a view
        Create.SecurityLabel("sepgsql")
            .OnView("user_view")
            .InSchema("public")
            .WithLabel("system_u:object_r:sepgsql_view_t:s0");
        #endregion RawSepgsqlLabels
    }

    public override void Down()
    {
    }
}
