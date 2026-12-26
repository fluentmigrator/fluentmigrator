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

namespace DocsExamples.InProcess.Connections;

using FluentMigrator.Runner;

using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;

public interface ITokenProvider
{
    string GetToken();
}

public static class MigrationServices
{
    public static void UseAccessToken(IServiceCollection services)
    {
        #region AccessToken
        // SqlConnection accepts no user name, password or Integrated Security with an access token
        const string connectionString = "Server=example.database.windows.net;Database=MyDb";

        services
            .AddFluentMigratorCore()
            .ConfigureRunner(runner => runner
                .AddSqlServer()
                .WithConnectionFactory(sp => new SqlConnection(connectionString)
                {
                    AccessToken = sp.GetRequiredService<ITokenProvider>().GetToken(),
                })
                .ScanIn(typeof(AddLogTable).Assembly).For.All());
        #endregion AccessToken
    }

    public static void UseConnection(IServiceCollection services, SqlConnection connection)
    {
        #region OwnConnection
        services
            .AddFluentMigratorCore()
            .ConfigureRunner(runner => runner
                .AddSqlServer()
                .WithConnectionFactory(_ => connection, ownsConnection: false)
                .ScanIn(typeof(AddLogTable).Assembly).For.All());
        #endregion OwnConnection
    }
}
