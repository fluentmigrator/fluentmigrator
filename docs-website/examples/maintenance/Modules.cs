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

#region Modules
using FluentMigrator;

namespace MyApp.Identity
{
    [Migration(20241212100500)]
    public class CreateLogins : AutoReversingMigration
    {
        public override void Up()
        {
            Create.Table("Logins")
                .WithColumn("Token").AsString(100).PrimaryKey()
                .WithColumn("ExpiresAt").AsDateTime().NotNullable();
        }
    }
}

namespace MyApp.Identity.Maintenance
{
    [Maintenance(MigrationStage.AfterAll)]
    public class DeleteExpiredLogins : ForwardOnlyMigration
    {
        public override void Up()
        {
            Execute.Sql("DELETE FROM \"Logins\" WHERE \"ExpiresAt\" < CURRENT_TIMESTAMP");
        }
    }
}

namespace MyApp.Reporting
{
    [Migration(20241212100600)]
    public class CreateReports : AutoReversingMigration
    {
        public override void Up()
        {
            Create.Table("Reports").WithColumn("Id").AsInt32().PrimaryKey();
        }
    }
}
#endregion Modules
