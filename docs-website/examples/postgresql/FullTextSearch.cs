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

namespace DocsExamples.PostgreSql.FullTextSearch;

#region FullTextSearch
using FluentMigrator;
using FluentMigrator.Postgres;

[Migration(20241207101400)]
public class CreateArticles : Migration
{
    public override void Up()
    {
        Create.Table("Articles")
            .WithColumn("Id").AsInt32().NotNullable().PrimaryKey().Identity()
            .WithColumn("Title").AsString(255).NotNullable()
            .WithColumn("Content").AsString().NotNullable()
            .WithColumn("SearchVector").AsCustom("TSVECTOR").Nullable();

        // Create a trigger to automatically update search vector
        Execute.Sql(@"
            CREATE OR REPLACE FUNCTION update_search_vector()
            RETURNS TRIGGER AS $$
            BEGIN
                NEW.""SearchVector"" := to_tsvector('english', coalesce(NEW.""Title"",'') || ' ' || coalesce(NEW.""Content"",''));
                RETURN NEW;
            END;
            $$ LANGUAGE plpgsql;

            CREATE TRIGGER update_articles_search_vector
                BEFORE INSERT OR UPDATE ON ""Articles""
                FOR EACH ROW EXECUTE FUNCTION update_search_vector();
        ");

        // GIN is the preferred index type for text search
        Create.Index("IX_Articles_SearchVector").OnTable("Articles")
            .OnColumn("SearchVector").Ascending()
            .WithOptions().UsingGin();
    }

    public override void Down()
    {
        // Deletes its trigger too, but not the function
        Delete.Table("Articles");
        Execute.Sql("DROP FUNCTION update_search_vector()");
    }
}
#endregion FullTextSearch
