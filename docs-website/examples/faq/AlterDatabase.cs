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

namespace DocsExamples.Faq.AlterDatabase;

#region AlterDatabase
using FluentMigrator;

// ALTER DATABASE can't run inside a transaction
[Migration(20241208100400, TransactionBehavior.None)]
public class SetDatabaseOptions : Migration
{
    public override void Up()
    {
        // SQL Server 2012 and later: CURRENT stands for the name
        Execute.Sql("ALTER DATABASE CURRENT SET READ_COMMITTED_SNAPSHOT ON WITH ROLLBACK IMMEDIATE");

        // Where a statement needs the name, build it with DB_NAME()
        Execute.Sql(@"
            DECLARE @sql nvarchar(max) = N'ALTER DATABASE ' + QUOTENAME(DB_NAME()) + N' SET AUTO_UPDATE_STATISTICS_ASYNC ON';
            EXEC (@sql);");
    }

    public override void Down()
    {
        Execute.Sql("ALTER DATABASE CURRENT SET AUTO_UPDATE_STATISTICS_ASYNC OFF");
        Execute.Sql("ALTER DATABASE CURRENT SET READ_COMMITTED_SNAPSHOT OFF WITH ROLLBACK IMMEDIATE");
    }
}
#endregion AlterDatabase
