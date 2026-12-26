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

namespace DocsExamples.Configuration.VersionTable;

using FluentMigrator;

using Microsoft.Extensions.DependencyInjection;

#region CustomVersionTable
using FluentMigrator.Runner;
using FluentMigrator.Runner.VersionTableInfo;

[VersionTableMetaData]
public class CustomVersionTable : IVersionTableMetaData
{
    public bool OwnsSchema => true;
    public string SchemaName => null;
    public string TableName => "CustomVersionInfo";
    public string ColumnName => "Version";
    public string DescriptionColumnName => "Description";
    public string UniqueIndexName => "UC_Version";
    public string AppliedOnColumnName => "AppliedOn";
    public bool CreateWithPrimaryKey => false;
}
#endregion CustomVersionTable

public static class MigrationServices
{
    public static void Configure(IServiceCollection services)
    {
        #region UseCustomVersionTable
        services.ConfigureRunner(rb => rb.WithVersionTable(new CustomVersionTable()));
        #endregion UseCustomVersionTable
    }
}

[Migration(20241210100400)]
public class MyMigration : AutoReversingMigration
{
    public override void Up()
    {
        Create.Table("Versioned").WithColumn("Id").AsInt32().NotNullable();
    }
}
