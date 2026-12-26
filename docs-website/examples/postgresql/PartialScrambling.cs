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

namespace DocsExamples.PostgreSql.PartialScrambling;

using FluentMigrator;
using FluentMigrator.Builder.SecurityLabel.Provider;
using FluentMigrator.Postgres;

[Migration(20241207102600)]
public class MaskPartially : Migration
{
    public override void Up()
    {
        #region PartialScrambling
        // Keep the first 2 and last 2 characters of the name, and replace the rest with one '*':
        // "John Doe" becomes "Jo*oe"
        Create.SecurityLabel<AnonSecurityLabelBuilder>()
            .OnColumn("name")
            .OnTable("users")
            .InSchema("public")
            .WithLabel(label => label.MaskedWithPartialScrambling("name", 2, '*', 2));
        #endregion PartialScrambling
    }

    public override void Down()
    {
    }
}
