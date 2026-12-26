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

using DocsExamples.InProcess.Connections;
using DocsExamples.InProcess.ProviderSetupConnectionString;

using FluentMigrator.Runner;
using FluentMigrator.Runner.Initialization;

using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;

using Moq;

using NUnit.Framework;

using Shouldly;

using Connections = DocsExamples.InProcess.Connections;

namespace FluentMigrator.Tests.Unit.Documentation;

/// <summary>The examples of <c>docs-website/runners/in-process.md</c> that don't need a database.</summary>
[TestFixture]
[Category("Documentation")]
public class InProcessExampleTests
{
    [Test]
    public void AccessToken()
    {
        var tokens = new Mock<ITokenProvider>();
        tokens.SetupSequence(t => t.GetToken()).Returns("first").Returns("second");
        var services = new ServiceCollection().AddSingleton(tokens.Object);
        Connections.MigrationServices.UseAccessToken(services);
        using var provider = services.BuildServiceProvider(true);

        // "each migration scope observes the credential that is current at that moment"
        Connection(provider).AccessToken.ShouldBe("first");
        Connection(provider).AccessToken.ShouldBe("second");

        // The comment in the example
        Should.Throw<InvalidOperationException>(() => new SqlConnection("Server=.;Integrated Security=true") { AccessToken = "x" });
        Should.Throw<InvalidOperationException>(() => new SqlConnection("Server=.;User ID=x;Password=x") { AccessToken = "x" });
    }

    [Test]
    public void OwnConnection()
    {
        using var connection = new SqlConnection("Server=own");
        var services = new ServiceCollection();
        Connections.MigrationServices.UseConnection(services, connection);
        using var provider = services.BuildServiceProvider(true);
        Connection(provider).ShouldBeSameAs(connection);
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase(" ")]
    public void MissingConnectionString(string connectionString)
        => Should.Throw<ArgumentException>(() => new ServiceCollection().AddMigrations(connectionString))
            .Message.ShouldStartWith("The connection string is missing");

    /// <summary>"take precedence over WithGlobalConnectionString(...) regardless of the order", and "the last configured factory wins"</summary>
    [Test]
    public void ConnectionPrecedence()
    {
        ServerOf(rb => rb.WithGlobalConnectionString("Server=string").WithConnectionFactory(_ => new SqlConnection("Server=factory"))).ShouldBe("factory");
        ServerOf(rb => rb.WithConnectionFactory(_ => new SqlConnection("Server=factory")).WithGlobalConnectionString("Server=string")).ShouldBe("factory");
        ServerOf(rb => rb
            .WithConnectionFactory(_ => new SqlConnection("Server=first"))
            .WithConnectionFactory(_ => new SqlConnection("Server=last"))).ShouldBe("last");
#if NET8_0_OR_GREATER
        ServerOf(rb => rb.WithDataSource(_ => SqlClientFactory.Instance.CreateDataSource("Server=source")).WithGlobalConnectionString("Server=string"))
            .ShouldBe("source");
#endif
    }

    private static string ServerOf(Action<IMigrationRunnerBuilder> configure)
    {
        using var provider = new ServiceCollection()
            .AddFluentMigratorCore()
            .ConfigureRunner(rb => configure(rb.AddSqlServer()))
            .BuildServiceProvider(true);
        return Connection(provider).DataSource;
    }

    /// <summary>The connection that a migration processor gets.</summary>
    private static SqlConnection Connection(IServiceProvider provider)
    {
        using var scope = provider.CreateScope();
        return (SqlConnection)scope.ServiceProvider.GetRequiredService<IMigrationConnectionFactory>().CreateConnection(SqlClientFactory.Instance);
    }
}
