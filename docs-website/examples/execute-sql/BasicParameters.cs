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

namespace DocsExamples.ExecuteSql.BasicParameters;

using System.Collections.Generic;

using FluentMigrator;

[Migration(1)]
public class BasicParametersMigration : Migration
{
    #region BasicParameters
    public override void Up()
    {
        var parameters = new Dictionary<string, object>
        {
            ["TablePrefix"] = "App_",
            ["DefaultStatus"] = "Active",
            ["CurrentDate"] = "GETDATE()"
        };

        Execute.Sql(@"
            CREATE TABLE $(TablePrefix)Users (
                Id INT IDENTITY(1,1) PRIMARY KEY,
                Username NVARCHAR(50) NOT NULL,
                Status NVARCHAR(20) DEFAULT $[DefaultStatus],
                CreatedAt DATETIME DEFAULT $(CurrentDate)
            );

            INSERT INTO $(TablePrefix)Users (Username, Status, CreatedAt)
            VALUES ('admin', $[DefaultStatus], $(CurrentDate));
        ", parameters);
    }
    #endregion BasicParameters

    public override void Down()
    {
    }
}
