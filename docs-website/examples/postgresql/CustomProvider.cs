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

namespace DocsExamples.PostgreSql.CustomProvider;

#region CustomProvider
using FluentMigrator;
using FluentMigrator.Postgres;

[Migration(20241207103000)]
public class ApplySepgsqlLabels : Migration
{
    public override void Up()
    {
        // Create security labels using the typed builder
        Create.SecurityLabel<SepgsqlLabelBuilder>()
            .OnTable("users")
            .InSchema("public")
            .WithLabel(label => label.SystemObject());

        Create.SecurityLabel<SepgsqlLabelBuilder>()
            .OnTable("audit_logs")
            .InSchema("public")
            .WithLabel(label => label.WithSecurityLevel("system_u", "sepgsql_table_t", "s0:c0.c1023"));

        // You can also use raw labels when needed
        Create.SecurityLabel<SepgsqlLabelBuilder>()
            .OnColumn("password_hash")
            .OnTable("users")
            .InSchema("public")
            .WithLabel("system_u:object_r:sepgsql_secret_table_t:s0");
    }

    public override void Down()
    {
        // Delete using the same typed builder
        Delete.SecurityLabel<SepgsqlLabelBuilder>()
            .FromTable("users")
            .InSchema("public");

        Delete.SecurityLabel<SepgsqlLabelBuilder>()
            .FromTable("audit_logs")
            .InSchema("public");

        Delete.SecurityLabel<SepgsqlLabelBuilder>()
            .FromColumn("password_hash")
            .OnTable("users")
            .InSchema("public");
    }
}
#endregion CustomProvider
