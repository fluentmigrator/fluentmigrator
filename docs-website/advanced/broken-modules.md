# Broken SQL Server Modules

When a migration changes a table, SQL Server doesn't check the stored procedures, views, functions and triggers ("modules") that use it. They stay in the database, and fail later. The package `FluentMigrator.Opinions.SqlServer` finds the ones that refer to something that doesn't exist. The package is a preview, so its version has a suffix:

```xml
<PackageReference Include="FluentMigrator.Opinions.SqlServer" Version="9.0.0-preview.1" />
```

This migration fails if it breaks a module. The transaction is then rolled back, so the column is still there:

<<< @/examples/broken-modules/FindBrokenModules.cs#FindBrokenModules

`ModuleChecker.Check` doesn't change the database. It returns two lists:

- `Broken`: what is wrong, such as `[dbo].[GetUsers] (SQL_STORED_PROCEDURE): Invalid column name 'MiddleName'.` It covers columns, tables, views, procedures, functions, types, synonym targets and databases that don't exist.
- `NotChecked`: references to objects on a linked server, in `tempdb`, or in a database that is offline or that the user can't read.

What to know before you use it:

- It needs SQL Server 2016 SP2 or later, and a user in the role `db_owner`, or with the permissions `VIEW DEFINITION` on the database and `SELECT` on `sys.sql_expression_dependencies`.
- SQL that a module runs as text, for example with `sp_executesql`, isn't checked or reported.
- `EXEC Orders` is reported if `Orders` is a table, but `EXEC dbo.Orders` isn't. SQL Server lists the name `dbo.Orders`, and doesn't say that `EXEC` uses it.
- A module that uses `OPENQUERY` makes SQL Server connect to the linked server during the check. If the server doesn't answer, SQL Server waits, for about 10 seconds by default. Other uses of a linked server don't cause a connection.
- If a view uses `SELECT *`, refresh it with `EXEC sp_refreshsqlmodule 'dbo.MyView'` before the check. SQL Server doesn't update the columns of such a view when the table changes, so a module that reads a dropped column through the view can be missed, and a valid module can be reported.
- Don't refresh views inside a transaction. If `sp_refreshsqlmodule` fails, SQL Server rolls back the whole transaction, even inside `TRY`/`CATCH`.
