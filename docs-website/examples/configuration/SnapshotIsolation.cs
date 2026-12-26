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

namespace DocsExamples.Configuration.SnapshotIsolation;

#region SnapshotIsolation
using FluentMigrator;

[Migration(20241210101000, TransactionBehavior.None)]
public class EnableSnapshotIsolation : Migration
{
    public override void Up()
    {
        // SQL Server refuses ALTER DATABASE in a transaction, so run this
        // migration with transaction per migration, not per session.
        Execute.Sql("ALTER DATABASE CURRENT SET ALLOW_SNAPSHOT_ISOLATION ON");
    }

    public override void Down()
    {
        Execute.Sql("ALTER DATABASE CURRENT SET ALLOW_SNAPSHOT_ISOLATION OFF");
    }
}
#endregion SnapshotIsolation
