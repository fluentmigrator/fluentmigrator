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

namespace DocsExamples.AutoReversing.SchemaEvolution;

#region SchemaEvolution
using FluentMigrator;

[Migration(20241201130000)]
public class CreateV2Users : AutoReversingMigration
{
    public override void Up()
    {
        Create.Schema("V2");

        Create.Table("NewUsers")
            .InSchema("V2")
            .WithColumn("Id").AsInt32().NotNullable().PrimaryKey().Identity()
            .WithColumn("LegacyUserId").AsInt32().Nullable()
            .WithColumn("FullName").AsString(200).NotNullable()
            .WithColumn("EmailAddress").AsString(320).NotNullable();
    }
}

[Migration(20241201130100)]
public class CopyUsersToV2 : Migration
{
    public override void Up()
    {
        Execute.Sql(@"
            INSERT INTO V2.NewUsers (LegacyUserId, FullName, EmailAddress)
            SELECT Id, COALESCE(FirstName + ' ' + LastName, FirstName, LastName, ''), Email
            FROM Users");
    }

    public override void Down()
    {
        // Keep the users that were added after the copy
        Execute.Sql("DELETE FROM V2.NewUsers WHERE LegacyUserId IS NOT NULL");
    }
}
#endregion SchemaEvolution
