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

namespace DocsExamples.PostgreSql.PseudoData;

using FluentMigrator;
using FluentMigrator.Builder.SecurityLabel.Provider;
using FluentMigrator.Postgres;

[Migration(20241207102400)]
public class MaskWithPseudoData : Migration
{
    public override void Up()
    {
        #region PseudoData
        // The same username always gives the same email address
        Create.SecurityLabel<AnonSecurityLabelBuilder>()
            .OnColumn("email")
            .OnTable("users")
            .InSchema("public")
            .WithLabel(label => label.MaskedWithPseudoEmail("username"));
        #endregion PseudoData
    }

    public override void Down()
    {
    }
}
