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
using System.Data.Common;
using System.Diagnostics;
using System.Linq;

using FluentMigrator.Opinions.SqlServer;

using Microsoft.Data.SqlClient;

using NUnit.Framework;

using Shouldly;

namespace FluentMigrator.Tests.Integration.Opinions;

[TestFixture]
[Category("Integration")]
[Category("SqlServer2016")]
public class ModuleCheckerTests
{
    private const string GoneColumn = "Invalid column name 'Gone'.";
    private const string MissingOrAlias = "doesn't exist, or is an alias in a statement that SQL Server can't resolve";

    private const string DropGone = "ALTER TABLE dbo.Orders DROP COLUMN Gone";

    private string _database;
    private string _otherDatabase;
    private string _serverConnectionString;
    private SqlConnection _connection;

    [SetUp]
    public void SetUp()
    {
        IntegrationTestOptions.SqlServer2016.IgnoreIfNotEnabled();
        _serverConnectionString = IntegrationTestOptions.SqlServer2016.ConnectionString;
        CreateDatabase(string.Empty);
    }

    [TearDown]
    public void TearDown()
    {
        if (_connection != null)
        {
            DropDatabase();
        }
    }

    [TestCase("SELECT Id FROM dbo.NoSuch", "[dbo].[NoSuch] doesn't exist", TestName = "Broken: table")]
    [TestCase("SELECT Id FROM NoSuch", "[NoSuch] doesn't exist", TestName = "Broken: table without a schema name")]
    [TestCase("SELECT Id FROM nowhere.Orders", "[nowhere].[Orders] doesn't exist", TestName = "Broken: schema")]
    [TestCase("EXEC dbo.NoSuch", "[dbo].[NoSuch] doesn't exist", TestName = "Broken: procedure")]
    [TestCase("EXEC NoSuch", "[NoSuch] doesn't exist", TestName = "Broken: procedure without a schema name")]
    [TestCase("EXEC sp_NoSuch", "[sp_NoSuch] doesn't exist", TestName = "Broken: procedure with the prefix of system procedures")]
    [TestCase("EXEC Orders", "EXEC can't run [Orders], because it isn't a procedure (USER_TABLE)", TestName = "Broken: EXEC with the name of a table")]
    [TestCase("EXEC MySynonym", "EXEC can't run [MySynonym], because it isn't a procedure (USER_TABLE)", TestName = "Broken: EXEC with a synonym for a table")]
    [TestCase("SELECT dbo.NoSuch(1)", "[dbo].[NoSuch] doesn't exist", TestName = "Broken: scalar function without a table")]
    [TestCase("SELECT * FROM dbo.NoSuch(1)", "[dbo].[NoSuch] doesn't exist", TestName = "Broken: table-valued function")]
    [TestCase("SELECT Id FROM dbo.MyType", "[dbo].[MyType] doesn't exist", TestName = "Broken: table with the name of a type")]
    [TestCase("SELECT Id FROM inserted", "[inserted] doesn't exist", TestName = "Broken: table named inserted, outside a trigger")]
    [TestCase("EXEC dbo.LostSynonymProcedure", "[dbo].[LostSynonymProcedure] is a synonym for [dbo].[NoSuch], which doesn't exist", TestName = "Broken: synonym for a procedure")]
    [TestCase("EXEC LostSynonymProcedure", "[LostSynonymProcedure] is a synonym for [dbo].[NoSuch], which doesn't exist", TestName = "Broken: synonym for a procedure, without a schema name")]
    [TestCase("SELECT dbo.NoSuch(Id) FROM dbo.Orders", "[dbo].[NoSuch] doesn't exist", TestName = "Broken: function in a query")]
    [TestCase("SELECT Id FROM dbo.Orders WHERE dbo.NoSuch(Id) = 1", "[dbo].[NoSuch] doesn't exist", TestName = "Broken: function in WHERE")]
    [TestCase("SELECT * FROM dbo.LostSynonym", "[dbo].[LostSynonym] is a synonym for [dbo].[NoSuch], which doesn't exist", TestName = "Broken: synonym for a table")]
    [TestCase("SELECT o.Id FROM dbo.Orders o JOIN dbo.NoSuch n ON n.Id = o.Id", "[dbo].[NoSuch] doesn't exist", TestName = "Broken: table in a join")]
    [TestCase("UPDATE o SET Name = n.Name FROM dbo.Orders o JOIN dbo.NoSuch n ON n.Id = o.Id", "[dbo].[NoSuch] doesn't exist", "[o] " + MissingOrAlias, TestName = "Broken: table in UPDATE with an alias")]
    [TestCase("SELECT o.Id FROM NoSuch o JOIN NoSuch2 p ON p.Id = o.Id", "[NoSuch] " + MissingOrAlias, "[NoSuch2] " + MissingOrAlias, TestName = "Broken: two tables without a schema name")]
    [TestCase("SELECT Gone FROM dbo.Orders", GoneColumn, TestName = "Broken: column")]
    [TestCase("UPDATE dbo.Orders SET Gone = 1", GoneColumn, TestName = "Broken: column in UPDATE")]
    [TestCase("UPDATE o SET Gone = 1 FROM dbo.Orders o", GoneColumn, TestName = "Broken: column in UPDATE with an alias")]
    [TestCase("SELECT 1; IF 1 = 0 BEGIN SELECT Gone FROM Orders END", GoneColumn, TestName = "Broken: column in a branch")]
    [TestCase("SELECT Gone, Id FROM dbo.Orders WHERE Gone = 1; SELECT Gone FROM dbo.Orders", GoneColumn, TestName = "Broken: column that is used more than once")]
    [TestCase("SELECT Id FROM dbo.Items; SELECT Gone FROM dbo.Orders; SELECT dbo.MyFunction(Id) FROM dbo.MySynonym", GoneColumn, TestName = "Broken: column, among valid statements")]
    [TestCase("EXEC MyProcedure; EXEC MyProcedureSynonym; SELECT Gone FROM dbo.Orders", GoneColumn, TestName = "Broken: column, and valid procedures without a schema name")]
    [TestCase("EXEC NoSuch; SELECT Gone FROM dbo.Orders", "[NoSuch] doesn't exist", GoneColumn, TestName = "Broken: column, and procedure without a schema name")]
    [TestCase("SELECT Gone FROM dbo.Orders; SELECT Id FROM dbo.NoSuch", "[dbo].[NoSuch] doesn't exist", GoneColumn, TestName = "Broken: column and table")]
    [TestCase("SELECT Gone FROM dbo.Orders; SELECT Id FROM NoSuch", GoneColumn, "[NoSuch] " + MissingOrAlias, TestName = "Broken: column, and table without a schema name")]
    public void ReportsProcedure(string body, params string[] expected)
    {
        Sql($"CREATE PROCEDURE dbo.P AS {body}");
        Sql(DropGone);

        Check().Broken.Select(p => p.ToString()).ShouldBe(expected.Select(e => "[dbo].[P] (SQL_STORED_PROCEDURE): " + e));
    }

    [TestCase("SELECT Id FROM {0}.dbo.NoSuch", "[{0}].[dbo].[NoSuch] doesn't exist", TestName = "Broken: table in another database")]
    [TestCase("SELECT Id FROM {0}..NoSuch", "[{0}]..[NoSuch] doesn't exist", TestName = "Broken: table in another database, without a schema name")]
    [TestCase("EXEC {0}.dbo.NoSuch", "[{0}].[dbo].[NoSuch] doesn't exist", TestName = "Broken: procedure in another database")]
    [TestCase("SELECT Id FROM {0}_gone.dbo.Remote", "[{0}_gone].[dbo].[Remote] doesn't exist", TestName = "Broken: database")]
    [TestCase("SELECT {0}.dbo.NoSuch(Id) FROM dbo.Orders", "[{0}].[dbo].[NoSuch] doesn't exist", TestName = "Broken: function in another database, in a query")]
    [TestCase("SELECT Id FROM {1}.dbo.NoSuch", "[{1}].[dbo].[NoSuch] doesn't exist", TestName = "Broken: table in this database, with the database name")]
    public void ReportsOtherDatabase(string body, string expected)
    {
        CreateOtherDatabase();
        Sql($"CREATE PROCEDURE dbo.P AS {string.Format(body, _otherDatabase, _database)}");

        Check().Broken.Select(p => p.ToString())
            .ShouldBe(["[dbo].[P] (SQL_STORED_PROCEDURE): " + string.Format(expected, _otherDatabase, _database)]);
    }

    [TestCase("CREATE VIEW dbo.M AS SELECT Id, Name FROM dbo.Orders", "VIEW", TestName = "Broken: view")]
    [TestCase("CREATE FUNCTION dbo.M() RETURNS int AS BEGIN RETURN (SELECT MAX(LEN(Name)) FROM dbo.Orders) END", "SQL_SCALAR_FUNCTION", TestName = "Broken: scalar function")]
    [TestCase("CREATE FUNCTION dbo.M() RETURNS TABLE AS RETURN SELECT Name FROM dbo.Orders", "SQL_INLINE_TABLE_VALUED_FUNCTION", TestName = "Broken: inline function")]
    [TestCase("CREATE FUNCTION dbo.M() RETURNS @t TABLE (Name nvarchar(50)) AS BEGIN INSERT @t SELECT Name FROM dbo.Orders; RETURN END", "SQL_TABLE_VALUED_FUNCTION", TestName = "Broken: multi-statement function")]
    [TestCase("CREATE TRIGGER dbo.M ON dbo.Items AFTER INSERT AS SELECT Name FROM dbo.Orders", "SQL_TRIGGER", TestName = "Broken: trigger")]
    [TestCase("CREATE PROCEDURE dbo.M WITH ENCRYPTION AS SELECT Name FROM dbo.Orders", "SQL_STORED_PROCEDURE", TestName = "Broken: encrypted procedure")]
    public void ReportsEveryTypeOfModule(string sql, string type)
    {
        Sql(sql);
        Check().Broken.ShouldBeEmpty();

        Sql("ALTER TABLE dbo.Orders DROP COLUMN Name");

        Check().Broken.ShouldBe([new ModuleProblem("[dbo].[M]", type, ModuleProblemKind.UnresolvedStatement, null, "Invalid column name 'Name'.")]);
    }

    [Test]
    public void ReportsDatabaseTrigger()
    {
        Sql("CREATE TRIGGER OnDdl ON DATABASE FOR CREATE_TABLE AS INSERT dbo.NoSuch VALUES (1)");
        Sql("CREATE TRIGGER OnDdlColumn ON DATABASE FOR CREATE_TABLE AS SELECT Gone FROM dbo.Orders");
        Sql(DropGone);

        Check().Broken.Select(p => p.ToString()).ShouldBe([
            "[OnDdl] (SQL_TRIGGER): [dbo].[NoSuch] doesn't exist",
            "[OnDdlColumn] (SQL_TRIGGER): " + GoneColumn]);
    }

    [TestCase("DECLARE @x dbo.MyType", "DROP TYPE dbo.MyType", "[dbo].[MyType]", TestName = "Broken: type")]
    [TestCase("DECLARE @x MyType", "DROP TYPE dbo.MyType", "[MyType]", TestName = "Broken: type without a schema name")]
    [TestCase("SELECT $PARTITION.MyFunction(1)", "DROP PARTITION FUNCTION MyFunction", "[MyFunction]", TestName = "Broken: partition function")]
    public void ReportsWhatWasDropped(string body, string drop, string expected)
    {
        Sql($"CREATE PROCEDURE dbo.P AS {body}");
        Check().Broken.ShouldBeEmpty();

        Sql(drop);

        Check().Broken.Select(p => p.ToString()).ShouldBe([$"[dbo].[P] (SQL_STORED_PROCEDURE): {expected} doesn't exist"]);
    }

    [TestCase("UPDATE o SET Name = N'' FROM dbo.Orders o", TestName = "Valid: UPDATE with an alias")]
    [TestCase("DELETE o FROM dbo.Orders o JOIN dbo.Items i ON i.Id = o.Id", TestName = "Valid: DELETE with an alias")]
    [TestCase("MERGE dbo.Orders AS t USING dbo.Items AS s ON s.Id = t.Id WHEN MATCHED THEN UPDATE SET Name = N'' WHEN NOT MATCHED THEN INSERT (Id) VALUES (s.Id);", TestName = "Valid: MERGE")]
    [TestCase("BEGIN CREATE TABLE #t (Id int); UPDATE x SET Id = 1 FROM #t x; DELETE x FROM #t x JOIN dbo.Orders o ON o.Id = x.Id; UPDATE o SET Name = N'' FROM dbo.Orders o JOIN #t x ON x.Id = o.Id END", TestName = "Valid: aliases with a temporary table")]
    [TestCase("BEGIN SELECT Id INTO #t FROM dbo.Orders; SELECT Id FROM #t; SELECT Id FROM tempdb..#t; WITH c AS (SELECT Id FROM #t) DELETE c END", TestName = "Valid: SELECT INTO a temporary table")]
    [TestCase("SELECT Id FROM #OfTheCaller", TestName = "Valid: temporary table of the caller")]
    [TestCase("WITH a AS (SELECT Id FROM dbo.Orders), b AS (SELECT Id FROM a UNION ALL SELECT Id + 1 FROM b WHERE Id < 5) SELECT Id FROM b", TestName = "Valid: nested and recursive CTE")]
    [TestCase("WITH c AS (SELECT Id, Name FROM dbo.Orders) UPDATE c SET Name = N''", TestName = "Valid: UPDATE of a CTE")]
    [TestCase("BEGIN DECLARE @t TABLE (Id int); INSERT @t SELECT Id FROM dbo.Orders; DELETE x FROM @t x END", TestName = "Valid: table variable")]
    [TestCase("BEGIN DECLARE @a dbo.MyType, @b dbo.MyTableType, @c xml(dbo.MySchemas); SELECT NEXT VALUE FOR dbo.MySequence, $PARTITION.MyFunction(1) END", TestName = "Valid: types, XML schema collection, sequence and partition function")]
    [TestCase("SELECT t.c.value('@a', 'int') FROM dbo.Orders o CROSS APPLY o.Doc.nodes('/a') t(c) WHERE o.Doc.exist('/a') = 1", TestName = "Valid: XML methods")]
    [TestCase("SELECT {0}.c.value('@a', 'int') FROM dbo.Orders o CROSS APPLY o.Doc.nodes('/a') {0}(c)", TestName = "Valid: XML method, with an alias that is also the name of a database")]
    [TestCase("BEGIN SELECT name FROM sys.objects; SELECT TABLE_NAME FROM INFORMATION_SCHEMA.TABLES; EXEC sp_executesql N'SELECT 1'; EXEC sys.sp_help; EXEC sp_help; EXEC master..xp_msver; SELECT name FROM master.sys.databases END", TestName = "Valid: system objects")]
    [TestCase("SELECT dbo.MyFunction(Id) FROM dbo.Orders", TestName = "Valid: function in a query")]
    [TestCase("EXEC MyFunction 1", TestName = "Valid: EXEC with a scalar function")]
    [TestCase("EXEC MyProcedure", TestName = "Valid: procedure without a schema name")]
    [TestCase("BEGIN SELECT Id FROM dbo.MySynonym; EXEC dbo.MyProcedureSynonym END", TestName = "Valid: synonyms")]
    [TestCase("SELECT Id FROM {0}.dbo.Remote UNION ALL SELECT Id FROM {0}..Remote UNION ALL SELECT Id FROM {1}.dbo.Orders", TestName = "Valid: other database")]
    [TestCase("BEGIN SELECT {0}.dbo.RemoteFunction(Id) FROM dbo.Orders; EXEC {0}.dbo.RemoteProcedure; SELECT Id FROM dbo.RemoteSynonym END", TestName = "Valid: function, procedure and synonym in another database")]
    [TestCase("EXEC (N'SELECT Id FROM dbo.NoSuch')", TestName = "Valid: SQL that runs as text can't be checked")]
    [TestCase("EXEC dbo.Orders", TestName = "Not found: EXEC with the name of a table and a schema name")]
    public void DoesNotReport(string body)
    {
        CreateOtherDatabase();
        Sql($"CREATE PROCEDURE dbo.P AS {string.Format(body, _otherDatabase, _database)}");

        AssertNothingReported();
    }

    [Test]
    public void DoesNotReportOtherValidModules()
    {
        Sql("CREATE TRIGGER dbo.OnOrders ON dbo.Orders AFTER UPDATE AS SELECT i.Id FROM inserted i JOIN deleted d ON d.Id = i.Id");
        Sql("CREATE SCHEMA app");
        Sql("CREATE TABLE app.Own (Id int)");
        Sql("CREATE PROCEDURE app.OwnProcedure AS SELECT Id FROM Own");
        Sql("CREATE PROCEDURE app.Caller AS EXEC OwnProcedure");
        Sql("CREATE PROCEDURE app.CallerOfDbo AS EXEC MyProcedure");
        Sql("CREATE VIEW dbo.Bound WITH SCHEMABINDING AS SELECT Id, Name FROM dbo.Orders");
        Sql("CREATE PROCEDURE dbo.[It's a ]]name.with dots] AS SELECT Id FROM dbo.Orders");
        Sql("CREATE PROCEDURE dbo.BeforeItsTable AS UPDATE l SET Id = 1 FROM dbo.Later l");
        Sql("CREATE TABLE dbo.Later (Id int)");

        AssertNothingReported();
    }

    [Test]
    public void DoesNotReportProcedureWithTheNameOfATable()
    {
        // SQL Server skips the tables, and finds the procedures in dbo and in master.
        Sql("CREATE SCHEMA other");
        Sql("CREATE TABLE other.MyProcedure (Id int)");
        Sql("CREATE TABLE dbo.sp_help (Id int)");
        Sql("CREATE PROCEDURE other.M AS EXEC MyProcedure; EXEC sp_help");
        Sql("EXEC other.M");
        AssertNothingReported();
    }

    [Test]
    public void DoesNotReportProcedureInMaster()
    {
        var procedure = "sp_fm_" + Guid.NewGuid().ToString("N");
        Sql($"CREATE PROCEDURE dbo.P AS EXEC {procedure}");
        Check().Broken.Count.ShouldBe(1);
        Sql("USE master");
        Sql($"CREATE PROCEDURE dbo.{procedure} AS SELECT 1");
        try
        {
            Sql($"USE {_database}");

            AssertNothingReported();
        }
        finally
        {
            Sql($"USE master; DROP PROCEDURE dbo.{procedure}");
        }
    }

    [Test]
    public void ReportsOnlyWhatBrokeBetweenTwoChecks()
    {
        Sql("CREATE PROCEDURE dbo.OldProblem AS SELECT Id FROM dbo.NoSuch");
        Sql("CREATE PROCEDURE dbo.OldAndNewProblem AS SELECT Id FROM dbo.NoSuch; SELECT Name FROM dbo.Orders");
        Sql("CREATE PROCEDURE dbo.NewProblem AS SELECT Name FROM dbo.Orders");
        var before = Check();

        Sql("ALTER TABLE dbo.Orders DROP COLUMN Name");
        var after = Check();

        before.Broken.Select(p => p.Module).ShouldBe(["[dbo].[OldAndNewProblem]", "[dbo].[OldProblem]"]);
        after.Broken.Except(before.Broken).Select(p => p.ToString()).ShouldBe([
            "[dbo].[NewProblem] (SQL_STORED_PROCEDURE): Invalid column name 'Name'.",
            "[dbo].[OldAndNewProblem] (SQL_STORED_PROCEDURE): Invalid column name 'Name'."]);
    }

    [Test]
    public void ReportsColumnThatIsReadThroughAViewOnceTheViewIsRefreshed()
    {
        Sql("CREATE VIEW dbo.Inner1 AS SELECT * FROM dbo.Orders");
        Sql("CREATE VIEW dbo.Outer1 AS SELECT * FROM dbo.Inner1");
        Sql("CREATE PROCEDURE dbo.P AS SELECT Gone FROM dbo.Inner1");
        Check().Broken.ShouldBeEmpty();
        Sql(DropGone);

        // Before this, the result depends on what SQL Server has cached.
        Sql("EXEC sys.sp_refreshsqlmodule N'dbo.Inner1'");

        Check().Broken.Select(p => p.ToString()).ShouldBe(["[dbo].[P] (SQL_STORED_PROCEDURE): " + GoneColumn]);
    }

    [Test]
    public void WorksWithCaseSensitiveCollation()
    {
        DropDatabase();
        CreateDatabase("COLLATE Latin1_General_100_BIN2");
        Sql("CREATE PROCEDURE dbo.P AS SELECT Id FROM dbo.orders");
        Sql("CREATE PROCEDURE dbo.Q AS SELECT Id FROM dbo.Orders");

        Check().Broken.Select(p => p.ToString()).ShouldBe(["[dbo].[P] (SQL_STORED_PROCEDURE): [dbo].[orders] doesn't exist"]);
    }

    [TestCase("ON")]
    [TestCase("OFF")]
    public void KeepsTheTransaction(string xactAbort)
    {
        Sql("CREATE PROCEDURE dbo.MissingTable AS SELECT Id FROM dbo.NoSuch");
        Sql("CREATE PROCEDURE dbo.MissingColumn AS SELECT Gone FROM dbo.Orders");
        Sql(DropGone);
        Sql($"SET XACT_ABORT {xactAbort}");

        using (var transaction = _connection.BeginTransaction())
        {
            Execute("INSERT dbo.Items VALUES (1)", transaction);
            ModuleChecker.Check(_connection, transaction).Broken.Count.ShouldBe(2);
            Execute("INSERT dbo.Items VALUES (2)", transaction);
            Scalar("SELECT @@TRANCOUNT", transaction).ShouldBe(1);
            Scalar("SELECT IIF(@@OPTIONS & 16384 = 0, 0, 1)", transaction).ShouldBe(xactAbort == "ON" ? 1 : 0);
            transaction.Commit();
        }

        Scalar("SELECT COUNT(*) FROM dbo.Items").ShouldBe(2);
    }

    [Test]
    public void DoesNotConnectToLinkedServers()
    {
        // SQL Server connects when a procedure that uses a linked table is created, so the server has to answer at first.
        var server = "fm_" + Guid.NewGuid().ToString("N");
        AddLinkedServer(server, "localhost");
        try
        {
            Sql($"CREATE PROCEDURE dbo.UsesTable AS SELECT Id FROM {server}.{_database}.dbo.Items");
            Sql($"CREATE SYNONYM dbo.LinkedSynonym FOR {server}.{_database}.dbo.Items");
            Sql("CREATE PROCEDURE dbo.UsesSynonym AS SELECT Id FROM dbo.LinkedSynonym");
            Sql("CREATE PROCEDURE dbo.UsesSynonymInExec AS EXEC LinkedSynonym");

            // 192.0.2.1 is reserved for documentation, so nothing answers.
            Sql($"EXEC sys.sp_dropserver N'{server}'");
            AddLinkedServer(server, "192.0.2.1");
            var stopwatch = Stopwatch.StartNew();

            var result = Check();

            stopwatch.Elapsed.ShouldBeLessThan(TimeSpan.FromSeconds(8), "SQL Server waits for 10 seconds");
            result.Broken.ShouldBeEmpty();
            result.NotChecked.Select(p => p.ToString()).ShouldBe([
                "[dbo].[UsesSynonym] (SQL_STORED_PROCEDURE): [dbo].[LinkedSynonym] is on a linked server",
                "[dbo].[UsesSynonymInExec] (SQL_STORED_PROCEDURE): [LinkedSynonym] is on a linked server",
                $"[dbo].[UsesTable] (SQL_STORED_PROCEDURE): [{server}].[{_database}].[dbo].[Items] is on a linked server"]);
        }
        finally
        {
            Sql($"EXEC sys.sp_dropserver N'{server}'");
        }
    }

    [TestCase(true, TestName = "Not checked: other database, for a login")]
    [TestCase(false, TestName = "Not checked: other database, for a user who can't list the databases")]
    public void DoesNotCheckOtherDatabaseWithoutAccess(bool hasLogin)
    {
        CreateOtherDatabase();
        Sql($"CREATE PROCEDURE dbo.P AS SELECT r.Id FROM {_otherDatabase}.dbo.Remote r JOIN dbo.Orders o ON o.Id = r.Id");
        Sql("CREATE PROCEDURE dbo.Q AS SELECT Id FROM dbo.RemoteSynonym");
        Sql("CREATE PROCEDURE dbo.R AS SELECT s.Id FROM tempdb.dbo.Shared s JOIN dbo.Orders o ON o.Id = s.Id");
        Sql($"CREATE PROCEDURE dbo.S AS SELECT Id FROM {_otherDatabase}.dbo.Remote; SELECT Id FROM tempdb.dbo.Shared; SELECT Gone FROM dbo.Orders");
        Sql(DropGone);
        var login = "fm_" + Guid.NewGuid().ToString("N");
        if (hasLogin)
        {
            Sql($"CREATE LOGIN {login} WITH PASSWORD = '{Guid.NewGuid()}Aa1!'");
        }

        try
        {
            Sql($"CREATE USER {login} {(hasLogin ? string.Empty : "WITHOUT LOGIN")}");
            Sql($"ALTER ROLE db_owner ADD MEMBER {login}");
            Sql($"EXECUTE AS {(hasLogin ? "LOGIN" : "USER")} = '{login}'");

            var result = Check();

            Sql("REVERT");
            result.Broken.Select(p => p.ToString()).ShouldBe(["[dbo].[S] (SQL_STORED_PROCEDURE): " + GoneColumn]);
            result.NotChecked.Where(p => p.Module != "[dbo].[S]").Select(r => r.ToString()).ShouldBe([
                $"[dbo].[P] (SQL_STORED_PROCEDURE): [{_otherDatabase}].[dbo].[Remote] is in another database, where the current user can't see whether it exists",
                "[dbo].[Q] (SQL_STORED_PROCEDURE): [dbo].[RemoteSynonym] is in another database, where the current user can't see whether it exists",
                "[dbo].[R] (SQL_STORED_PROCEDURE): [tempdb].[dbo].[Shared] is in tempdb"]);
        }
        finally
        {
            if (hasLogin)
            {
                ExecuteOnServer($"DROP LOGIN {login}");
            }
        }
    }

    [Test]
    public void DoesNotCheckOfflineDatabase()
    {
        CreateOtherDatabase();
        Sql($"CREATE PROCEDURE dbo.P AS SELECT r.Id FROM {_otherDatabase}.dbo.Remote r JOIN dbo.Items i ON i.Id = r.Id");
        Sql("CREATE PROCEDURE dbo.Q AS SELECT r.Id FROM dbo.RemoteSynonym r JOIN dbo.Items i ON i.Id = r.Id");
        ExecuteOnServer($"ALTER DATABASE {_otherDatabase} SET OFFLINE WITH ROLLBACK IMMEDIATE");
        try
        {
            var result = Check();

            result.Broken.ShouldBeEmpty();
            var notChecked = result.NotChecked.Select(p => p.ToString()).ToList();
            notChecked.ShouldContain($"[dbo].[P] (SQL_STORED_PROCEDURE): [{_otherDatabase}].[dbo].[Remote] is in a database that isn't online");
            notChecked.ShouldContain("[dbo].[Q] (SQL_STORED_PROCEDURE): [dbo].[RemoteSynonym] is in a database that isn't online");
        }
        finally
        {
            // SQL Server keeps the files of a database that is dropped while it is offline.
            ExecuteOnServer($"ALTER DATABASE {_otherDatabase} SET ONLINE");
        }
    }

    [Test]
    public void FailsWithoutViewDefinition()
    {
        Sql("CREATE USER Reader WITHOUT LOGIN");
        Sql("GRANT SELECT TO Reader");
        Sql("EXECUTE AS USER = 'Reader'");

        Should.Throw<InvalidOperationException>(() => Check()).Message.ShouldContain("VIEW DEFINITION");

        Sql("REVERT");
    }

    [Test]
    public void NeedsOnlyTheDocumentedPermissions()
    {
        Sql("CREATE PROCEDURE dbo.P AS SELECT Id FROM dbo.NoSuch");
        Sql("CREATE PROCEDURE dbo.Q AS SELECT Gone FROM dbo.Orders");
        Sql(DropGone);
        Sql("CREATE USER Reader WITHOUT LOGIN");
        Sql("GRANT VIEW DEFINITION TO Reader");
        Sql("GRANT SELECT ON sys.sql_expression_dependencies TO Reader");
        Sql("EXECUTE AS USER = 'Reader'");

        var result = Check();

        Sql("REVERT");
        result.Broken.Select(p => p.Module).ShouldBe(["[dbo].[P]", "[dbo].[Q]"]);
        result.NotChecked.ShouldBeEmpty();
    }

    private string ConnectionString => new DbConnectionStringBuilder
    {
        ConnectionString = _serverConnectionString,
        ["Database"] = _database,
        ["Pooling"] = false,
    }.ConnectionString;

    private void AssertNothingReported()
    {
        var result = Check();
        result.Broken.ShouldBeEmpty();
        result.NotChecked.ShouldBeEmpty();
    }

    private ModuleCheckResult Check() => ModuleChecker.Check(_connection);

    private void CreateDatabase(string options)
    {
        _database = "opinions_" + Guid.NewGuid().ToString("N");
        ExecuteOnServer($"CREATE DATABASE {_database} {options}");
        _connection = new SqlConnection(ConnectionString);
        _connection.Open();
        Sql("CREATE TABLE dbo.Orders (Id int, Name nvarchar(50), Doc xml, Gone int)");
        Sql("CREATE TABLE dbo.Items (Id int)");
        Sql("CREATE TYPE dbo.MyType FROM int");
        Sql("CREATE TYPE dbo.MyTableType AS TABLE (Id int)");
        Sql("CREATE XML SCHEMA COLLECTION dbo.MySchemas AS N'<xsd:schema xmlns:xsd=\"http://www.w3.org/2001/XMLSchema\"><xsd:element name=\"a\" /></xsd:schema>'");
        Sql("CREATE SEQUENCE dbo.MySequence AS int");
        Sql("CREATE PARTITION FUNCTION MyFunction (int) AS RANGE LEFT FOR VALUES (1)");
        Sql("CREATE FUNCTION dbo.MyFunction(@id int) RETURNS int AS BEGIN RETURN @id END");
        Sql("CREATE PROCEDURE dbo.MyProcedure AS SELECT 1");
        Sql("CREATE SYNONYM dbo.MySynonym FOR dbo.Orders");
        Sql("CREATE SYNONYM dbo.MyProcedureSynonym FOR dbo.MyProcedure");
        Sql("CREATE SYNONYM dbo.LostSynonym FOR [dbo].[NoSuch]");
        Sql("CREATE SYNONYM dbo.LostSynonymProcedure FOR [dbo].[NoSuch]");
    }

    private void CreateOtherDatabase()
    {
        _otherDatabase = _database + "_other";
        ExecuteOnServer($"CREATE DATABASE {_otherDatabase}");
        Sql($"USE {_otherDatabase}");
        Sql("CREATE TABLE dbo.Remote (Id int)");
        Sql("CREATE PROCEDURE dbo.RemoteProcedure AS SELECT 1");
        Sql("CREATE FUNCTION dbo.RemoteFunction(@id int) RETURNS int AS BEGIN RETURN @id END");
        Sql($"USE {_database}");
        Sql($"CREATE SYNONYM dbo.RemoteSynonym FOR {_otherDatabase}.dbo.Remote");
    }

    private void DropDatabase()
    {
        _connection.Dispose();
        _connection = null;
        ExecuteOnServer($"DROP DATABASE {_database}");
        if (_otherDatabase != null)
        {
            ExecuteOnServer($"DROP DATABASE {_otherDatabase}");
            _otherDatabase = null;
        }
    }

    private void ExecuteOnServer(string sql)
    {
        using var connection = new SqlConnection(_serverConnectionString);
        connection.Open();
        using var command = new SqlCommand(sql, connection);
        command.ExecuteNonQuery();
    }

    private void AddLinkedServer(string name, string address)
        => Sql($"EXEC sys.sp_addlinkedserver @server = N'{name}', @srvproduct = N'', @provider = N'MSOLEDBSQL', @datasrc = N'{address}'");

    private void Sql(string sql) => Execute(sql, null);

    private void Execute(string sql, SqlTransaction transaction)
    {
        using var command = new SqlCommand(sql, _connection, transaction);
        command.ExecuteNonQuery();
    }

    private int Scalar(string sql, SqlTransaction transaction = null)
    {
        using var command = new SqlCommand(sql, _connection, transaction);
        return (int)command.ExecuteScalar();
    }
}
