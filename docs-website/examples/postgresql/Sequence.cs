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

namespace DocsExamples.PostgreSql.Sequence;

#region Sequence
using FluentMigrator;

[Migration(20241207100300)]
public class CreateUsersWithSequence : Migration
{
    public override void Up()
    {
        Create.Sequence("user_id_seq")
            .StartWith(1000)
            .IncrementBy(1)
            .MinValue(1000)
            .MaxValue(999999999)
            .Cache(50);

        Create.Table("Users")
            .WithColumn("Id").AsInt32().NotNullable().PrimaryKey()
                .WithDefaultValue(RawSql.Insert("nextval('user_id_seq')"))
            .WithColumn("Username").AsString(50).NotNullable();
    }

    public override void Down()
    {
        // The table uses the sequence, so delete the table first
        Delete.Table("Users");
        Delete.Sequence("user_id_seq");
    }
}
#endregion Sequence
