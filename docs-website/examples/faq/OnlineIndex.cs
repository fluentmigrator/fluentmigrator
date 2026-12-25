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

namespace DocsExamples.Faq.OnlineIndex;

#region OnlineIndex
using FluentMigrator;
using FluentMigrator.SqlServer;

[Migration(20241208100500)]
public class AddEmailIndex : Migration
{
    public override void Up()
    {
        // For large tables, create indexes online to avoid blocking
        IfDatabase(ProcessorIdConstants.SqlServer)
            .Create.Index("IX_Users_Email").OnTable("Users")
            .OnColumn("Email").Ascending()
            .WithOptions().Online();

        // Fallback for other databases
        IfDatabase(ProcessorIdConstants.PostgreSQL, ProcessorIdConstants.MySql)
            .Create.Index("IX_Users_Email").OnTable("Users").OnColumn("Email");
    }

    public override void Down()
    {
        IfDatabase(ProcessorIdConstants.SqlServer, ProcessorIdConstants.PostgreSQL, ProcessorIdConstants.MySql)
            .Delete.Index("IX_Users_Email").OnTable("Users");
    }
}
#endregion OnlineIndex
