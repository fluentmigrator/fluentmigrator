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

namespace DocsExamples.PostgreSql.RawAnonLabels;

#region RawAnonLabels
using FluentMigrator;
using FluentMigrator.Postgres;

[Migration(20241207102000)]
public class AddAnonymizerLabels : Migration
{
    public override void Up()
    {
        // Label on a table
        Create.SecurityLabel("anon")
            .OnTable("users")
            .InSchema("public")
            .WithLabel("TABLESAMPLE BERNOULLI(10)");

        // Label on a column
        Create.SecurityLabel("anon")
            .OnColumn("email")
            .OnTable("users")
            .InSchema("public")
            .WithLabel("MASKED WITH FUNCTION anon.fake_email()");

        // Label on a role
        Create.SecurityLabel("anon")
            .OnRole("masked_user")
            .WithLabel("MASKED");
    }

    public override void Down()
    {
        Delete.SecurityLabel("anon")
            .FromRole("masked_user");

        Delete.SecurityLabel("anon")
            .FromColumn("email")
            .OnTable("users")
            .InSchema("public");

        Delete.SecurityLabel("anon")
            .FromTable("users")
            .InSchema("public");
    }
}
#endregion RawAnonLabels
