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

namespace DocsExamples.PostgreSql.FakeData;

using FluentMigrator;
using FluentMigrator.Builder.SecurityLabel.Provider;
using FluentMigrator.Postgres;

[Migration(20241207102200)]
public class MaskWithFakeData : Migration
{
    public override void Up()
    {
        #region FakeData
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

        // The dummy functions also take a locale
        Create.SecurityLabel<AnonSecurityLabelBuilder>()
            .OnColumn("last_name")
            .OnTable("users")
            .InSchema("public")
            .WithLabel(label => label.MaskedWithDummyLastName("fr_FR"));

        Create.SecurityLabel<AnonSecurityLabelBuilder>()
            .OnColumn("company")
            .OnTable("users")
            .InSchema("public")
            .WithLabel(label => label.MaskedWithFakeCompany());

        Create.SecurityLabel<AnonSecurityLabelBuilder>()
            .OnColumn("city")
            .OnTable("users")
            .InSchema("public")
            .WithLabel(label => label.MaskedWithFakeCity());
        #endregion FakeData
    }

    public override void Down()
    {
    }
}
