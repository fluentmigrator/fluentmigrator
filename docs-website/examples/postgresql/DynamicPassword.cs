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

#if !NETFRAMEWORK // .NET Framework has no WithDataSource
namespace DocsExamples.PostgreSql.DynamicPassword;

using FluentMigrator;

#region DynamicPassword
using System.Threading;
using System.Threading.Tasks;

using FluentMigrator.Runner;

using Microsoft.Extensions.DependencyInjection;

using Npgsql;

public interface IPasswordSource
{
    string GetPassword();

    ValueTask<string> GetPasswordAsync(CancellationToken cancellationToken);
}

public static class MigrationServices
{
    // connectionString: "Host=localhost;Database=myapp;Username=myuser"
    public static IServiceCollection AddMigrations(this IServiceCollection services, string connectionString)
    {
        services.AddSingleton(sp =>
        {
            var source = sp.GetRequiredService<IPasswordSource>();
            var builder = new NpgsqlDataSourceBuilder(connectionString);

            builder.UsePasswordProvider(
                passwordProvider: settings => source.GetPassword(),
                passwordProviderAsync: (settings, cancellationToken) => source.GetPasswordAsync(cancellationToken));

            return builder.Build();
        });

        return services
            .AddFluentMigratorCore()
            .ConfigureRunner(rb => rb
                .AddPostgres()
                .WithDataSource(sp => sp.GetRequiredService<NpgsqlDataSource>())
                .ScanIn(typeof(MyMigration).Assembly).For.Migrations());
    }
}
#endregion DynamicPassword

[Migration(20241207100100)]
public class MyMigration : AutoReversingMigration
{
    public override void Up()
    {
        Create.Table("Configured").WithColumn("Id").AsInt32().NotNullable();
    }
}
#endif
