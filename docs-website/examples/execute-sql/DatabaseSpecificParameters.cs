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

namespace DocsExamples.ExecuteSql.DatabaseSpecificParameters;

using System.Collections.Generic;

using FluentMigrator;

[Migration(1)]
public class DatabaseSpecificParametersMigration : Migration
{
    #region DatabaseSpecificParameters
    public override void Up()
    {
        // SQL Server parameters
        var sqlServerParams = new Dictionary<string, object>
        {
            ["CurrentDateTime"] = "GETDATE()",
            ["StringConcat"] = "+",
            ["TopClause"] = "TOP (100)"
        };

        IfDatabase(ProcessorIdConstants.SqlServer).Execute.Sql(@"
            SELECT $(TopClause) *
            FROM Users
            WHERE CreatedAt > DATEADD(day, -30, $(CurrentDateTime))
            ORDER BY Username $(StringConcat) ' (' $(StringConcat) Email $(StringConcat) ')'
        ", sqlServerParams);

        // PostgreSQL parameters
        var postgresParams = new Dictionary<string, object>
        {
            ["CurrentDateTime"] = "NOW()",
            ["StringConcat"] = "||",
            ["LimitClause"] = "LIMIT 100"
        };

        IfDatabase(ProcessorIdConstants.PostgreSQL).Execute.Sql(@"
            SELECT *
            FROM Users
            WHERE CreatedAt > $(CurrentDateTime) - INTERVAL '30 days'
            ORDER BY Username $(StringConcat) ' (' $(StringConcat) Email $(StringConcat) ')'
            $(LimitClause)
        ", postgresParams);
    }
    #endregion DatabaseSpecificParameters

    public override void Down()
    {
    }
}
