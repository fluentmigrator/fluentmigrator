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

namespace DocsExamples.ExecuteSql.ProfileMigration;

#region ProfileMigration
using FluentMigrator;

// No [Migration] attribute: with one, it would also run without the profile
[Profile("DataSeed")]
public class DataSeedingSql : Migration
{
    public override void Up()
    {
        // A profile runs every time, so add only the users that are missing
        Execute.Sql(@"
            INSERT INTO Users (Username, Email, IsActive, CreatedAt)
            SELECT Username, Email, 1, GETDATE()
            FROM (VALUES
                ('admin', 'admin@company.com'),
                ('testuser', 'test@company.com')
            ) AS seed (Username, Email)
            WHERE NOT EXISTS (SELECT 1 FROM Users u WHERE u.Username = seed.Username)
        ");
    }

    public override void Down()
    {
        // A profile is never rolled back
    }
}
#endregion ProfileMigration

[Migration(1)]
public class CreateUsers : Migration
{
    public override void Up()
    {
        Create.Table("Users")
            .WithColumn("Username").AsString(50).NotNullable()
            .WithColumn("Email").AsString(100).NotNullable()
            .WithColumn("IsActive").AsBoolean().NotNullable()
            .WithColumn("CreatedAt").AsDateTime().NotNullable();
    }

    public override void Down()
    {
        Delete.Table("Users");
    }
}
