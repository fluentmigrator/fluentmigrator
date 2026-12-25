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

namespace DocsExamples.ExecuteSql.SqlServerFeatures;

#region SqlServerFeatures
using FluentMigrator;

// SQL Server doesn't allow these statements in a transaction
[Migration(6, TransactionBehavior.None)]
public class SqlServerFeaturesMigration : Migration
{
    public override void Up()
    {
        IfDatabase(ProcessorIdConstants.SqlServer).Delegate(() =>
        {
            // Enable features. READ_COMMITTED_SNAPSHOT waits until no other connection uses the database
            Execute.Sql("ALTER DATABASE CURRENT SET ALLOW_SNAPSHOT_ISOLATION ON");
            Execute.Sql("ALTER DATABASE CURRENT SET READ_COMMITTED_SNAPSHOT ON");

            // Create full-text catalog
            Execute.Sql("CREATE FULLTEXT CATALOG DocumentCatalog AS DEFAULT");
        });
    }

    public override void Down()
    {
        // Leave the settings alone: they could have been on before the migration
        IfDatabase(ProcessorIdConstants.SqlServer).Execute.Sql("DROP FULLTEXT CATALOG DocumentCatalog");
    }
}
#endregion SqlServerFeatures
