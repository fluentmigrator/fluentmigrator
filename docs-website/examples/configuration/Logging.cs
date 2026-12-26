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

namespace DocsExamples.Configuration.Logging;

using FluentMigrator.Runner;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

public static class MigrationLogging
{
    public static void Console(IServiceCollection services)
    {
        #region ConsoleLogging
        services.AddLogging(lb => lb.AddFluentMigratorConsole());
        #endregion ConsoleLogging
    }

    public static void Providers(IServiceCollection services)
    {
        #region LoggingProviders
        services.AddLogging(lb => lb
            .AddConsole()
            .AddDebug()
            .SetMinimumLevel(LogLevel.Information)); // SQL included
        #endregion LoggingProviders
    }

    public static void ShowSql(IServiceCollection services)
    {
        #region ShowSql
        services
            .AddLogging(lb => lb.AddFluentMigratorConsole())
            .Configure<FluentMigratorLoggerOptions>(opt =>
            {
                opt.ShowSql = true;
                opt.ShowElapsedTime = true;
            });
        #endregion ShowSql
    }
}
