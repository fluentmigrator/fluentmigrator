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

namespace DocsExamples.Faq.ColumnBackup;

#region ColumnBackup
using FluentMigrator;

[Migration(20241208100800)]
public class AddPhoneNumber : Migration
{
    public override void Up()
    {
        Alter.Table("Users").AddColumn("PhoneNumber").AsString(50).Nullable();
    }

    public override void Down()
    {
        // Keep the phone numbers that were entered since. This fails if the backup table exists,
        // so a second rollback doesn't overwrite the first backup
        Execute.Sql(@"
            SELECT ""Id"", ""PhoneNumber""
            INTO ""Users_PhoneNumber_Backup""
            FROM ""Users""
            WHERE ""PhoneNumber"" IS NOT NULL");

        Delete.Column("PhoneNumber").FromTable("Users");
    }
}
#endregion ColumnBackup
