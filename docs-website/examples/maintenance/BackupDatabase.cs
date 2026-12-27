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

namespace DocsExamples.Maintenance.BackupDatabase;

#region BackupDatabase
using FluentMigrator;

[Maintenance(MigrationStage.BeforeAll, TransactionBehavior.None)]
public class BackupDatabase : ForwardOnlyMigration
{
    public override void Up()
    {
        // SQL Server refuses BACKUP in a transaction. The file is in the server's default backup folder.
        Execute.Sql(@"
            DECLARE @database sysname = DB_NAME();
            DECLARE @file nvarchar(260) = CONCAT(@database, FORMAT(SYSUTCDATETIME(), '_yyyyMMdd_HHmmss_fff'), '.bak');
            BACKUP DATABASE @database TO DISK = @file WITH COPY_ONLY;");
    }
}
#endregion BackupDatabase

[Migration(20241212100300)]
public class CreateOrders : AutoReversingMigration
{
    public override void Up()
    {
        Create.Table("Orders").WithColumn("Id").AsInt32().PrimaryKey("PK_Orders");
    }
}
