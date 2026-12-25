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

namespace DocsExamples.PostgreSql.RandomData;

using FluentMigrator;
using FluentMigrator.Builder.SecurityLabel.Provider;
using FluentMigrator.Postgres;

[Migration(20241207102500)]
public class MaskWithRandomData : Migration
{
    public override void Up()
    {
        #region RandomData
        // Random string (default 12 characters)
        Create.SecurityLabel<AnonSecurityLabelBuilder>()
            .OnColumn("token")
            .OnTable("users")
            .InSchema("public")
            .WithLabel(label => label.MaskedWithRandomString());

        // Random string of specific length
        Create.SecurityLabel<AnonSecurityLabelBuilder>()
            .OnColumn("code")
            .OnTable("users")
            .InSchema("public")
            .WithLabel(label => label.MaskedWithRandomString(8));

        // Random integer in range
        Create.SecurityLabel<AnonSecurityLabelBuilder>()
            .OnColumn("age")
            .OnTable("users")
            .InSchema("public")
            .WithLabel(label => label.MaskedWithRandomIntBetween(18, 65));

        // Random phone number. The prefix is a SQL expression, so text needs quotes
        Create.SecurityLabel<AnonSecurityLabelBuilder>()
            .OnColumn("phone")
            .OnTable("users")
            .InSchema("public")
            .WithLabel(label => label.MaskedWithRandomPhone("'01'"));

        // Random date in range. The dates are SQL expressions too
        Create.SecurityLabel<AnonSecurityLabelBuilder>()
            .OnColumn("birth_date")
            .OnTable("users")
            .InSchema("public")
            .WithLabel(label => label.MaskedWithRandomDateBetween("'1970-01-01'", "'2000-12-31'"));
        #endregion RandomData
    }

    public override void Down()
    {
    }
}
