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

namespace DocsExamples.Configuration.ProcessorOptions;

using System;

using FluentMigrator;
using FluentMigrator.Runner;

using Microsoft.Extensions.DependencyInjection;

public static class Options
{
    public static void Configure(IServiceCollection services, string connectionString)
    {
        #region ProcessorOptions
        services.ConfigureRunner(rb => rb
            .ConfigureGlobalProcessorOptions(opt =>
            {
                opt.ConnectionString = connectionString;
                opt.Timeout = TimeSpan.FromMinutes(5);
                opt.StripComments = true;
            }));
        #endregion ProcessorOptions
    }

    public static void ConfigureSwitches(IServiceCollection services)
    {
        #region ProviderSwitches
        services.ConfigureRunner(rb => rb
            .AddPostgres()
            .ConfigureGlobalProcessorOptions(opt => opt.ProviderSwitches = "Force Quote=false"));
        #endregion ProviderSwitches
    }

    public static void ConfigureScripts(IServiceCollection services)
    {
        #region ScriptTransactions
        services.ConfigureRunner(rb => rb
            .ConfigureGlobalProcessorOptions(opt => opt.ScriptTransactions = false));
        #endregion ScriptTransactions
    }

    public static void ConfigurePreview(IServiceCollection services)
    {
        #region PreviewOnly
        services.ConfigureRunner(rb => rb
            .ConfigureGlobalProcessorOptions(opt => opt.PreviewOnly = true));
        #endregion PreviewOnly
    }
}

[Migration(20241210100300)]
public class MyMigration : AutoReversingMigration
{
    public override void Up()
    {
        Create.Table("Products").WithColumn("Id").AsInt32().NotNullable();
    }
}
