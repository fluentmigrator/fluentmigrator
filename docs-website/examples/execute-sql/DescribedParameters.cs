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

namespace DocsExamples.ExecuteSql.DescribedParameters;

using System.Collections.Generic;

using FluentMigrator;

[Migration(1)]
public class DescribedParametersMigration : Migration
{
    #region DescribedParameters
    public override void Up()
    {
        var parameters = new Dictionary<string, object>
        {
            ["BatchSize"] = "1000",
            ["TableName"] = "LargeDataTable"
        };

        Execute.Sql(@"
            DECLARE @BatchSize INT = $(BatchSize);

            WHILE EXISTS(SELECT 1 FROM $(TableName) WHERE ProcessedAt IS NULL)
            BEGIN
                UPDATE TOP (@BatchSize) $(TableName)
                SET ProcessedAt = GETDATE()
                WHERE ProcessedAt IS NULL;
            END
        ", "Batch process large data table with parameterized batch size", parameters);
    }
    #endregion DescribedParameters

    public override void Down()
    {
    }
}
