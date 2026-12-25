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

namespace DocsExamples.ExecuteSql.EscapedParameters;

using System.Collections.Generic;

using FluentMigrator;

[Migration(1)]
public class EscapedParametersMigration : Migration
{
    #region EscapedParameters
    public override void Up()
    {
        var parameters = new Dictionary<string, object>
        {
            ["ActualTableName"] = "Users",
            ["ActualColumnName"] = "Username"
        };

        Execute.Sql(@"
            -- This will be replaced: $(ActualTableName) becomes 'Users'
            SELECT * FROM $(ActualTableName);

            -- This will NOT be replaced: $$((ParameterName)) becomes '$(ParameterName)' literally
            INSERT INTO DocumentationTable (Description)
            VALUES ('Use $$((ParameterName)) syntax to include literal parameter syntax');

            -- Likewise, $$[[ParameterName]] becomes '$[ParameterName]' literally
            INSERT INTO DocumentationTable (Description)
            VALUES ('Use $$[[ParameterName]] syntax to include literal safe-parameter syntax');

            -- Mixed example:
            COMMENT ON COLUMN $(ActualTableName).$(ActualColumnName)
            IS 'This column was created using parameter $$((ActualTableName))';
        ", parameters);
    }
    #endregion EscapedParameters

    public override void Down()
    {
    }
}
