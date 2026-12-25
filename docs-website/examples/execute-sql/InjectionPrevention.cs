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

namespace DocsExamples.ExecuteSql.InjectionPrevention;

using System.Linq;

using FluentMigrator;

[Migration(1)]
public class InjectionPreventionMigration : Migration
{
    public static string TableName { get; set; }

    public override void Up()
    {
        #region InjectionPrevention
        // ✅ Good: Validate input or use safer approaches
        var tableName = GetTableNameFromSomewhere();
        var allowedTables = new[] { "TempTable1", "TempTable2" };
        if (allowedTables.Contains(tableName))
        {
            Execute.Sql($"DROP TABLE {tableName}");
        }
        #endregion InjectionPrevention
    }

    public override void Down()
    {
        #region InjectionRisk
        // ❌ Bad: Potential SQL injection if value comes from external source
        var tableName = GetTableNameFromSomewhere();
        Execute.Sql($"DROP TABLE {tableName}");
        #endregion InjectionRisk
    }

    private static string GetTableNameFromSomewhere() => TableName;
}
