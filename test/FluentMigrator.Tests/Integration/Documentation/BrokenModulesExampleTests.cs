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

using DocsExamples.BrokenModules.FindBrokenModules;

using NUnit.Framework;

using Shouldly;

namespace FluentMigrator.Tests.Integration.Documentation;

/// <summary>The examples of <c>docs-website/advanced/broken-modules.md</c>.</summary>
public class BrokenModulesExampleTests : DocumentationExampleTestBase
{
    public BrokenModulesExampleTests(string databaseType)
        : base(databaseType)
    {
    }

    [SetUp]
    public void CreateUsers()
    {
        RequireSqlServer();
        Sql("CREATE TABLE Users (Id int, MiddleName nvarchar(50))");
        Sql("CREATE PROCEDURE OldProblem AS SELECT Id FROM dbo.NoSuch");
    }

    [Test]
    public void FindBrokenModules()
    {
        MigrateUp<DropMiddleName>();
        Count("COLUMNS", "COLUMN_NAME = 'MiddleName'").ShouldBe(0);

        Rollback<DropMiddleName>();
        Count("COLUMNS", "COLUMN_NAME = 'MiddleName'").ShouldBe(1);
    }

    [Test]
    public void FindBrokenModulesFails()
    {
        Sql("CREATE PROCEDURE NewProblem AS SELECT MiddleName FROM dbo.Users");

        var error = Should.Throw<Exception>(() => MigrateUp<DropMiddleName>()).ToString();

        error.ShouldContain("[dbo].[NewProblem] (SQL_STORED_PROCEDURE): Invalid column name 'MiddleName'.");
        error.ShouldNotContain("OldProblem");
        Count("COLUMNS", "COLUMN_NAME = 'MiddleName'").ShouldBe(1);
    }
}
