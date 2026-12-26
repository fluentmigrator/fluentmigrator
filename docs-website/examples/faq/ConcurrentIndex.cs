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

namespace DocsExamples.Faq.ConcurrentIndex;

#region ConcurrentIndex
using FluentMigrator;

[Migration(20240115120000, TransactionBehavior.None)]
public class AddUsersEmailIndex : Migration
{
    public override void Up()
    {
        IfDatabase(ProcessorIdConstants.PostgreSQL)
            .Execute.Sql(@"CREATE INDEX CONCURRENTLY ""IX_Users_Email"" ON ""Users"" (""Email"")");

        IfDatabase(ProcessorIdConstants.SqlServer)
            .Create.Index("IX_Users_Email").OnTable("Users").OnColumn("Email");
    }

    public override void Down()
    {
        IfDatabase(ProcessorIdConstants.PostgreSQL, ProcessorIdConstants.SqlServer)
            .Delete.Index("IX_Users_Email").OnTable("Users");
    }
}
#endregion ConcurrentIndex
