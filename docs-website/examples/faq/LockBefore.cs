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

namespace DocsExamples.Faq.MaintenanceLock;

#region LockBefore
using System;

using FluentMigrator;

[Maintenance(MigrationStage.BeforeAll, TransactionBehavior.None)]
public class DbMigrationLockBefore : Migration
{
    public override void Up()
    {
        Execute.Sql(@"
            DECLARE @result INT;
            EXEC @result = sp_getapplock 'MyApp', 'Exclusive', 'Session';

            IF @result < 0
            BEGIN
                DECLARE @msg NVARCHAR(1000) = 'Received error code ' +
                    CAST(@result AS VARCHAR(10)) + ' from sp_getapplock during migrations';
                THROW 99999, @msg, 1;
            END
        ");
    }

    public override void Down()
    {
        throw new NotImplementedException("Down migrations not supported for sp_getapplock");
    }
}
#endregion LockBefore

[Migration(20241208100200)]
public class MigrationWithLock : Migration
{
    public override void Up()
    {
        Execute.Sql("SELECT APPLOCK_MODE('public', 'MyApp', 'Session') AS Mode INTO LockDuringMigration");
    }

    public override void Down()
    {
        Delete.Table("LockDuringMigration");
    }
}
