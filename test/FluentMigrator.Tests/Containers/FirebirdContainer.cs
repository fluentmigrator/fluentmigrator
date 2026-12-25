#region License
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
#endregion

using System;
using System.Threading.Tasks;

using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Configurations;
using DotNet.Testcontainers.Containers;

using FirebirdSql.Data.FirebirdClient;

using Testcontainers.FirebirdSql;

namespace FluentMigrator.Tests.Containers;

public class FirebirdContainer : ContainerBase
{
    /// <inheritdoc />
    protected override IntegrationTestOptions.DatabaseServerOptions ServerOptions => IntegrationTestOptions.Firebird;

    /// <inheritdoc />
    protected override int Port => 3050;

    /// <inheritdoc />
    /// <remarks>
    /// The version matters to the tests: Firebird 4 changed the first value of a sequence, for example. The image decides
    /// which version starts. The wait strategy checks it, because the tag can move to another image. It replaces the
    /// builder's wait for the container's health check: an answer to the query shows that the server is up.
    /// </remarks>
    protected override DockerContainer Build() => new FirebirdSqlBuilder()
        .WithImage("jacobalberty/firebird:v4.0")
        .WithWaitStrategy(Wait.ForUnixContainer()
            .AddCustomWaitStrategy(new UntilFirebirdMajorVersion(4), s => s.WithTimeout(TimeSpan.FromMinutes(2))))
        .WithReuse(true)
        .Build();

    /// <summary>
    /// Waits until the server answers, and fails at once if it is another version.
    /// </summary>
    private sealed class UntilFirebirdMajorVersion(int majorVersion) : IWaitUntil
    {
        /// <inheritdoc />
        public async Task<bool> UntilAsync(IContainer container)
        {
            string version;
            try
            {
                using var connection = new FbConnection(((FirebirdSqlContainer)container).GetConnectionString() + ";Pooling=false");
                await connection.OpenAsync();
                using var command = connection.CreateCommand();
                command.CommandText = "SELECT rdb$get_context('SYSTEM', 'ENGINE_VERSION') FROM rdb$database";
                version = (string)await command.ExecuteScalarAsync();
            }
            catch (FbException)
            {
                // The server isn't ready.
                return false;
            }

            if (Version.Parse(version).Major != majorVersion)
            {
                throw new InvalidOperationException($"The tests need Firebird {majorVersion}, but {container.Image.FullName} runs Firebird {version}.");
            }

            return true;
        }
    }
}
