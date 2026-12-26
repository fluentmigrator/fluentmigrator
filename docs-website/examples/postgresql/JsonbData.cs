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

namespace DocsExamples.PostgreSql.JsonbData;

#region JsonbData
using FluentMigrator;

[Migration(20241207101300)]
public class AddPreferences : Migration
{
    public override void Up()
    {
        // Insert JSONB data
        Insert.IntoTable("UserPreferences")
            .Row(new
            {
                UserId = 1,
                Settings = RawSql.Insert("'{\"theme\": \"dark\", \"notifications\": true, \"language\": \"en\"}'")
            });

        // Change one key, and use others in the condition
        Execute.Sql(@"
            UPDATE ""UserPreferences""
            SET ""Settings"" = jsonb_set(""Settings"", '{language}', '""fr""')
            WHERE ""Settings""->>'theme' = 'dark'
              AND (""Settings""->>'notifications')::boolean
              AND ""UserId"" = 1");
    }

    public override void Down()
    {
        Delete.FromTable("UserPreferences").Row(new { UserId = 1 });
    }
}
#endregion JsonbData
