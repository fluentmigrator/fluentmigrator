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

namespace DocsExamples.Configuration.AssemblyScanning;

using System.Reflection;

using DocsExamples.Configuration.ConventionSet;

using FluentMigrator;
using FluentMigrator.Runner;
using FluentMigrator.Runner.Conventions;
using FluentMigrator.Runner.Initialization;
using FluentMigrator.Runner.VersionTableInfo;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

public static class Scanning
{
    public static void SingleAssembly(IServiceCollection services)
    {
        #region SingleAssembly
        services.ConfigureRunner(rb => rb
            .ScanIn(typeof(MyMigration).Assembly).For.All());
        #endregion SingleAssembly
    }

    public static void MultipleAssemblies(IServiceCollection services)
    {
        #region MultipleAssemblies
        services.ConfigureRunner(rb => rb
            .ScanIn(typeof(Migration1).Assembly, typeof(Migration2).Assembly).For.All());
        #endregion MultipleAssemblies
    }

    public static void SpecificTypes(IServiceCollection services)
    {
        #region SpecificTypes
        services.ConfigureRunner(rb => rb
            .ScanIn(Assembly.GetExecutingAssembly())
                .For.Migrations()              // Migrations and profiles
                .For.VersionTableMetaData()    // A custom version table
                .For.ConventionSet()           // A custom convention set
                .For.EmbeddedResources());     // Scripts for Execute.EmbeddedScript
        #endregion SpecificTypes
    }

    public static void MigrationsOnly(IServiceCollection services)
    {
        #region MigrationsOnly
        services.ConfigureRunner(rb => rb
            .WithMigrationsIn(Assembly.GetExecutingAssembly()));
        #endregion MigrationsOnly
    }

    public static void NamespaceFilter(IServiceCollection services)
    {
        #region NamespaceFilter
        services.Configure<TypeFilterOptions>(opt =>
        {
            opt.Namespace = "MyApp.Migrations";
            opt.NestedNamespaces = true; // Also the namespaces below it
        });
        #endregion NamespaceFilter
    }
}

[Migration(20241210100200)]
public class MyMigration : AutoReversingMigration
{
    public override void Up()
    {
        Create.Table("Scanned").WithColumn("Id").AsInt32().NotNullable();
    }
}

[Migration(20241210100201)]
public class Migration1 : AutoReversingMigration
{
    public override void Up()
    {
        Create.Table("Parents").WithColumn("Id").AsInt32().NotNullable().PrimaryKey();
    }
}

[Migration(20241210100202)]
public class Migration2 : AutoReversingMigration
{
    public override void Up()
    {
        Create.Table("Children").WithColumn("ParentId").AsInt32().NotNullable();
        Create.ForeignKey().FromTable("Children").ForeignColumn("ParentId").ToTable("Parents").PrimaryColumn("Id");
    }
}

[Profile("Scanning")]
public class ScannedProfile : AutoReversingMigration
{
    public override void Up()
    {
        Create.Table("FromProfile").WithColumn("Id").AsInt32().NotNullable();
    }
}

[Maintenance(MigrationStage.AfterAll)]
public class ScannedMaintenance : AutoReversingMigration
{
    public override void Up()
    {
        Create.Table("FromMaintenance").WithColumn("Id").AsInt32().NotNullable();
    }
}

[VersionTableMetaData]
public class ScannedVersionTable : DefaultVersionTableMetaData
{
    public ScannedVersionTable(IConventionSet conventionSet, IOptions<RunnerOptions> runnerOptions)
        : base(conventionSet, runnerOptions)
    {
    }

    public override string TableName => "ScannedVersions";
}

public class ScannedConventionSet : YourConventionSet
{
}
