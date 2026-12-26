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

namespace DocsExamples.PostgreSql.DataMasking;

#region DataMasking
using FluentMigrator;
using FluentMigrator.Builder.SecurityLabel.Provider;
using FluentMigrator.Postgres;

[Migration(20241207103100)]
public class ApplyDataMasking : Migration
{
    public override void Up()
    {
        // Create masking rules for sensitive columns
        Create.SecurityLabel<AnonSecurityLabelBuilder>()
            .OnColumn("email")
            .OnTable("users")
            .InSchema("public")
            .WithLabel(label => label.MaskedWithFakeEmail());

        Create.SecurityLabel<AnonSecurityLabelBuilder>()
            .OnColumn("first_name")
            .OnTable("users")
            .InSchema("public")
            .WithLabel(label => label.MaskedWithFakeFirstName());

        Create.SecurityLabel<AnonSecurityLabelBuilder>()
            .OnColumn("last_name")
            .OnTable("users")
            .InSchema("public")
            .WithLabel(label => label.MaskedWithFakeLastName());

        Create.SecurityLabel<AnonSecurityLabelBuilder>()
            .OnColumn("phone")
            .OnTable("users")
            .InSchema("public")
            .WithLabel(label => label.MaskedWithRandomPhone("'01'"));

        Create.SecurityLabel<AnonSecurityLabelBuilder>()
            .OnColumn("ssn")
            .OnTable("users")
            .InSchema("public")
            .WithLabel(label => label.MaskedWithValue("XXX-XX-XXXX"));

        // Mark a role as masked for dynamic masking
        Create.SecurityLabel<AnonSecurityLabelBuilder>()
            .OnRole("analyst")
            .WithLabel(label => label.Masked());
    }

    public override void Down()
    {
        // Remove masking rules using the typed builder
        Delete.SecurityLabel<AnonSecurityLabelBuilder>()
            .FromColumn("email")
            .OnTable("users")
            .InSchema("public");

        Delete.SecurityLabel<AnonSecurityLabelBuilder>()
            .FromColumn("first_name")
            .OnTable("users")
            .InSchema("public");

        Delete.SecurityLabel<AnonSecurityLabelBuilder>()
            .FromColumn("last_name")
            .OnTable("users")
            .InSchema("public");

        Delete.SecurityLabel<AnonSecurityLabelBuilder>()
            .FromColumn("phone")
            .OnTable("users")
            .InSchema("public");

        Delete.SecurityLabel<AnonSecurityLabelBuilder>()
            .FromColumn("ssn")
            .OnTable("users")
            .InSchema("public");

        Delete.SecurityLabel<AnonSecurityLabelBuilder>()
            .FromRole("analyst");
    }
}
#endregion DataMasking
