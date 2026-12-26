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

namespace DocsExamples.PostgreSql.CustomFunction;

using FluentMigrator;
using FluentMigrator.Builder.SecurityLabel.Provider;
using FluentMigrator.Postgres;

[Migration(20241207102700)]
public class MaskWithCustomFunction : Migration
{
    public override void Up()
    {
        #region CustomFunction
        // "John Doe" becomes "Jo***oe"
        Create.SecurityLabel<AnonSecurityLabelBuilder>()
            .OnColumn("name")
            .OnTable("users")
            .InSchema("public")
            .WithLabel(label => label.MaskedWithFunction("anon.partial(name, 2, '***', 2)"));
        #endregion CustomFunction
    }

    public override void Down()
    {
    }
}
