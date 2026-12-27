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
using System.Data;
using System.Data.Common;

using FluentMigrator.Opinions.SqlServer;

using Moq;

using NUnit.Framework;

using Shouldly;

namespace FluentMigrator.Tests.Unit.Opinions;

[TestFixture]
[Category("Opinions")]
public class ModuleCheckerTests
{
    [Test]
    public void CheckNeedsAConnection()
        => Should.Throw<ArgumentNullException>(() => ModuleChecker.Check(null)).ParamName.ShouldBe("connection");

    [Test]
    public void CheckFailsOnOldServers()
    {
        var command = CreateCommand();
        command.Setup(c => c.ExecuteScalar()).Returns(1);

        Should.Throw<NotSupportedException>(() => ModuleChecker.Check(CreateConnection(command))).Message.ShouldContain("SQL Server 2016 SP2");

        command.Verify(c => c.ExecuteReader(), Times.Never);
    }

    [Test]
    public void CheckUsesTheTransactionAndTheTimeout()
    {
        var transaction = Mock.Of<IDbTransaction>();
        var command = CreateCommand(["[dbo].[P]", "VIEW", "OBJECT", null, "incomplete", null]);

        ModuleChecker.Check(CreateConnection(command), transaction, 123);

        command.VerifySet(c => c.Transaction = transaction, Times.Exactly(3));
        command.VerifySet(c => c.CommandTimeout = 123, Times.Exactly(3));
    }

    [Test]
    public void CheckReportsTheMessagesOfTheServer()
    {
        var command = CreateCommand(["[dbo].[P]", "VIEW", "OBJECT", null, "incomplete", null]);
        command.Setup(c => c.ExecuteNonQuery()).Throws(new ServerException("First.\r\nSecond.\r\nFirst.\r\nThe dependencies might not include all columns.\r\nFluentMigrator: these are all errors of the module"));

        ModuleChecker.Check(CreateConnection(command)).Broken.ShouldBe([
            new ModuleProblem("[dbo].[P]", "VIEW", ModuleProblemKind.UnresolvedStatement, null, "First."),
            new ModuleProblem("[dbo].[P]", "VIEW", ModuleProblemKind.UnresolvedStatement, null, "Second.")]);
    }

    /// <summary>A timeout says nothing about the module.</summary>
    [Test]
    public void CheckFailsIfTheMessagesCannotBeRead()
    {
        var command = CreateCommand(["[dbo].[P]", "VIEW", "OBJECT", null, "incomplete", null]);
        command.Setup(c => c.ExecuteNonQuery()).Throws(new ServerException("Execution Timeout Expired."));

        Should.Throw<ServerException>(() => ModuleChecker.Check(CreateConnection(command))).Message.ShouldBe("Execution Timeout Expired.");
    }

    [Test]
    public void CheckReportsAnIncompleteModuleWithoutAReason()
    {
        var command = CreateCommand(["[dbo].[P]", "VIEW", "OBJECT", null, "incomplete", null]);

        ModuleChecker.Check(CreateConnection(command)).Broken.ShouldBe([
            new ModuleProblem("[dbo].[P]", "VIEW", ModuleProblemKind.UnresolvedStatement, null, "SQL Server can't resolve a statement, and doesn't say why")]);
    }

    [Test]
    public void ResultSeparatesWhatIsNotChecked()
    {
        var missing = new ModuleProblem("[dbo].[P]", "VIEW", ModuleProblemKind.MissingObject, "[a]", "x");
        var unresolved = new ModuleProblem("[dbo].[P]", "VIEW", ModuleProblemKind.UnresolvedStatement, null, "x");
        var notChecked = new ModuleProblem("[dbo].[P]", "VIEW", ModuleProblemKind.NotChecked, null, "x");

        var result = new ModuleCheckResult([missing, notChecked, unresolved]);

        result.Broken.ShouldBe([missing, unresolved]);
        result.NotChecked.ShouldBe([notChecked]);
    }

    [Test]
    public void ProblemsAreEqualIfAllValuesAre()
    {
        var problem = new ModuleProblem("[dbo].[P]", "VIEW", ModuleProblemKind.MissingObject, "[a]", "x");

        problem.ShouldBe(new ModuleProblem("[dbo].[P]", "VIEW", ModuleProblemKind.MissingObject, "[a]", "x"));
        problem.GetHashCode().ShouldBe(new ModuleProblem("[dbo].[P]", "VIEW", ModuleProblemKind.MissingObject, "[a]", "x").GetHashCode());
        problem.ShouldNotBe(new ModuleProblem("[dbo].[Q]", "VIEW", ModuleProblemKind.MissingObject, "[a]", "x"));
        problem.ShouldNotBe(new ModuleProblem("[dbo].[P]", "SQL_TRIGGER", ModuleProblemKind.MissingObject, "[a]", "x"));
        problem.ShouldNotBe(new ModuleProblem("[dbo].[P]", "VIEW", ModuleProblemKind.UnresolvedStatement, "[a]", "x"));
        problem.ShouldNotBe(new ModuleProblem("[dbo].[P]", "VIEW", ModuleProblemKind.MissingObject, null, "x"));
        problem.ShouldNotBe(new ModuleProblem("[dbo].[P]", "VIEW", ModuleProblemKind.MissingObject, "[a]", "y"));
        problem.Equals(null).ShouldBeFalse();
    }

    [Test]
    public void ProblemTextNamesTheModule()
        => new ModuleProblem("[dbo].[P]", "VIEW", ModuleProblemKind.MissingObject, "[a]", "[a] doesn't exist").ToString()
            .ShouldBe("[dbo].[P] (VIEW): [a] doesn't exist");

    /// <param name="rows">What CheckModules.sql returns</param>
    private static Mock<IDbCommand> CreateCommand(params string[][] rows)
    {
        var table = new DataTable();
        for (var i = 0; i < 6; i++)
        {
            table.Columns.Add($"c{i}", typeof(string));
        }

        foreach (var row in rows)
        {
            table.Rows.Add(row);
        }

        var command = new Mock<IDbCommand>();
        command.Setup(c => c.ExecuteScalar()).Returns(0);
        command.Setup(c => c.ExecuteReader()).Returns(() => table.CreateDataReader());
        command.Setup(c => c.CreateParameter()).Returns(() => Mock.Of<IDbDataParameter>());
        command.Setup(c => c.Parameters).Returns(Mock.Of<IDataParameterCollection>());
        return command;
    }

    private static IDbConnection CreateConnection(Mock<IDbCommand> command)
    {
        var connection = new Mock<IDbConnection>();
        connection.Setup(c => c.CreateCommand()).Returns(command.Object);
        return connection.Object;
    }

    private sealed class ServerException(string message) : DbException(message);
}
