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

namespace DocsExamples.AutoReversing.ConditionalReversal;

#region ConditionalReversal
using FluentMigrator;

[Migration(20241201101200)]
public class ConditionalOperations : AutoReversingMigration
{
    public override void Up()
    {
        Create.Table("PlatformSpecificTable")
            .WithColumn("Id").AsInt32().NotNullable().PrimaryKey().Identity();

        // Database-specific operations - both auto-reversible
        IfDatabase(ProcessorIdConstants.SqlServer)
            .Create.Index("IX_PlatformSpecific").OnTable("PlatformSpecificTable")
                .OnColumn("Id").Ascending()
                .WithOptions().NonClustered();

        IfDatabase(ProcessorIdConstants.PostgreSQL)
            .Create.Index("IX_PlatformSpecific").OnTable("PlatformSpecificTable")
                .OnColumn("Id").Ascending();
    }

    // Auto-reversal will handle database-specific operations correctly
}
#endregion ConditionalReversal
