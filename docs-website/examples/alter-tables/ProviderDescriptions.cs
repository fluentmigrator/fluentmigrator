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

namespace DocsExamples.AlterTables.ProviderDescriptions;

#region ProviderDescriptions
using FluentMigrator;

[Migration(20241202100800)]
public class ProviderSpecificDocumentation : Migration
{
    public override void Up()
    {
        // Standard approach works for most providers
        Alter.Table("Analytics")
            .WithDescription("Performance metrics and usage statistics for business intelligence");

        // For complex description removal (if needed)
        IfDatabase(ProcessorIdConstants.SqlServer)
            .Execute.Sql(@"
                IF EXISTS (SELECT * FROM fn_listextendedproperty(N'MS_Description', N'SCHEMA', N'dbo', N'TABLE', N'OldTable', NULL, NULL))
                    EXEC sys.sp_dropextendedproperty @name=N'MS_Description', @level0type=N'SCHEMA', @level0name='dbo', @level1type=N'TABLE', @level1name='OldTable'
            ");

        IfDatabase(ProcessorIdConstants.PostgreSQL)
            .Execute.Sql("COMMENT ON TABLE \"OldTable\" IS NULL");
    }

    public override void Down()
    {
        // Rollback if needed for your use case
    }
}
#endregion ProviderDescriptions
