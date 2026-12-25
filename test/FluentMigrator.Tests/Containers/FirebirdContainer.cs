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

using DotNet.Testcontainers.Containers;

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
    /// The image is named here so that an update of Testcontainers doesn't change the version of Firebird. It matters to
    /// the tests: Firebird 4 changed the first value of a sequence, for example.
    /// </remarks>
    protected override DockerContainer Build() => new FirebirdSqlBuilder()
        .WithImage("jacobalberty/firebird:v4.0.2")
        .WithReuse(true)
        .Build();
}
