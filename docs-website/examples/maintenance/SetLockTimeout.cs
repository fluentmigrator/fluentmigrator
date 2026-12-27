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

namespace DocsExamples.Maintenance.Stages;

#region SetLockTimeout
using FluentMigrator;

[Maintenance(MigrationStage.BeforeAll)]
public class SetLockTimeout : ForwardOnlyMigration
{
    public override void Up()
    {
        // A migration that waits longer than 5 seconds for a lock fails
        IfDatabase(ProcessorIdConstants.SqlServer).Execute.Sql("SET LOCK_TIMEOUT 5000");
        IfDatabase(ProcessorIdConstants.PostgreSQL).Execute.Sql("SET lock_timeout = '5s'");
    }
}
#endregion SetLockTimeout
