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

namespace DocsExamples.Configuration.InheritedVersionTable;

using FluentMigrator;

using Microsoft.Extensions.DependencyInjection;

#region InheritedVersionTable
using FluentMigrator.Runner.Conventions;
using FluentMigrator.Runner.Initialization;
using FluentMigrator.Runner.VersionTableInfo;

using Microsoft.Extensions.Options;

[VersionTableMetaData]
public class CustomVersionTable : DefaultVersionTableMetaData
{
    public CustomVersionTable(IConventionSet conventionSet, IOptions<RunnerOptions> runnerOptions)
        : base(conventionSet, runnerOptions)
    {
    }

    public override string TableName => "CustomVersionInfo";
    public override string SchemaName => "migrations";
}
#endregion InheritedVersionTable

public static class MigrationServices
{
    public static void Configure(IServiceCollection services)
    {
        #region UseInheritedVersionTable
        services.AddScoped<IVersionTableMetaData, CustomVersionTable>();
        #endregion UseInheritedVersionTable
    }
}

[Migration(20241210100500)]
public class MyMigration : AutoReversingMigration
{
    public override void Up()
    {
        Create.Table("Versioned").WithColumn("Id").AsInt32().NotNullable();
    }
}
