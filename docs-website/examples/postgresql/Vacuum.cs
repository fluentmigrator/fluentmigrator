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

namespace DocsExamples.PostgreSql.Vacuum;

#region Vacuum
using FluentMigrator;

// VACUUM can't run inside a transaction
[Maintenance(MigrationStage.AfterAll, TransactionBehavior.None)]
public class VacuumUsers : Migration
{
    public override void Up()
    {
        // Perform maintenance after large data operations
        Execute.Sql(@"VACUUM ANALYZE ""Users""");
        Execute.Sql(@"REINDEX INDEX ""IX_Users_Email""");
    }

    public override void Down()
    {
        // Nothing to do
    }
}
#endregion Vacuum

[Migration(20241207101800)]
public class CreateUsers : AutoReversingMigration
{
    public override void Up()
    {
        Create.Table("Users").WithColumn("Email").AsString(255).NotNullable().Indexed("IX_Users_Email");
    }
}
