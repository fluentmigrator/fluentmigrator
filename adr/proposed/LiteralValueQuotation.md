# Literal value quotation: how date and time values are written

## Status

Proposed, with [#2559](https://github.com/fluentmigrator/fluentmigrator/pull/2559).

## Context

`Insert`, `Update`, `Delete` and column defaults write values into the SQL text through `IQuoter.QuoteValue`; they
don't bind parameters. Whether a driver maps `DateOnly` or `TimeOnly` therefore doesn't change this SQL. It matters to
code that passes such values to the driver itself, so the table records it too.

Without a rule for these types, the quoter wrote them unquoted in the current culture. `12/24/2026` is a division.

## Decision

1. `DateOnly` is written as `'yyyy-MM-dd'` and `TimeOnly` as `'HH:mm:ss'`, with seven fraction digits if the value has a
   fraction. Both are independent of the culture. A database session can still change how some databases read them; the
   table says where.
2. A quoter overrides `FormatDateOnly` or `FormatTimeOnly` where the database documents a different form for the column
   type that `AsDate()` or `AsTime()` creates. The quoters for Db2, Firebird, MySQL, Oracle, SAP HANA and SQL Server
   2000 and 2005 drop the fraction digits they don't write.
3. Both types exist [since .NET 6](https://learn.microsoft.com/en-us/dotnet/api/system.dateonly), so the code is inside
   `#if NET`. The `net48` and `netstandard2.0` builds can't name the types, so their quoting is unchanged. A .NET 6 or 7
   application that gets a `netstandard2.0` build still has the old behavior.
4. `Json` and `Vector`, added to `SqlDbType` in [.NET 9][json] and [.NET 10][vector], are not covered:
   JSON passed as a string is already quoted, and objects for these types would need their own change.

| Database | Date | Time | Session setting that changes how they are read | Driver maps `DateOnly` and `TimeOnly` |
| --- | --- | --- | --- | --- |
| SQL Server 2008+ | `'2026-12-24T00:00:00'`, the form [`SET DATEFORMAT` doesn't affect][ms-datetime] | [`'18:04:05.1234567'`][ms-time] | None for this form. With `SET DATEFORMAT dmy`, a plain `'2026-12-04'` in a `datetime` column becomes 12 April | Microsoft.Data.SqlClient, [since 5.1][sqlclient] |
| SQL Server 2000, 2005 | as above | `'18:04:05.123'`: `DATETIME` reads [three digits][ms-datetime] | as above | as above |
| PostgreSQL | [ISO 8601][pg] | [ISO 8601][pg]; a seventh digit is [rounded][pg-src] | None found on 15 and 18 | Npgsql, [since 6.0][npgsql] |
| Redshift | [ISO 8601][rs] | [ISO 8601][rs]; `TIME` stores [six digits][rs-types], nothing found on a seventh | Not checked | Npgsql, as above |
| MySQL | [`'2026-12-24'`][my] | `'18:04:05'`: `TIME` has [no fraction by default][my-frac] | None found on 8.0 | MySqlConnector, [since 2.0][mysqlconnector]. MySql.Data accepts them with an explicit `MySqlDbType`, since 8.0.30 ([date][mysqldata-date], [time][mysqldata-time]) |
| SQLite | [`'2026-12-24'`][sqlite], as text | [`'18:04:05.1234567'`][sqlite], as text | None: stored as the text itself | Microsoft.Data.Sqlite, [since 6.0][mssqlite], as text |
| Oracle | `to_date(...)`: a plain string is read in the [session's format][oracle] | `to_date(...)` on 1900-01-01: there is no `TIME`, and without a date Oracle takes the [current month][oracle] | `NLS_CALENDAR`: with `THAI BUDDHA`, `to_date` reads 2026 as a Buddhist year and stores 1483. `NLS_DATE_FORMAT` doesn't apply, because `to_date` gets the format | Not in ODP.NET 23.26 ([open request][odp]) |
| Db2 | [`'2026-12-24'`][db2-date] | [`'18:04:05'`][db2-time]: no format has a fraction | None found on 12.1 | No reference to either type in Net.IBM.Data.Db2 9.0.0.300, and no documentation found |
| Firebird | [`'2026-12-24'`][fb] | `'18:04:05.1234'`: [four digits at most][fb] | None found on 4 | FirebirdSql.Data.FirebirdClient, [since 9.0][fbclient] |
| Snowflake | [`'2026-12-24'`][snow] | [`'18:04:05.1234567'`][snow] | [`DATE_INPUT_FORMAT` and `TIME_INPUT_FORMAT`][snow]. The default, `AUTO`, accepts these forms | No reference to either type in Snowflake.Data 6.6.0 |
| SAP HANA | [`'2026-12-24'`][hana] for `DATE` | [`'18:04:05'`][hana] for `TIME`, which has whole seconds | [`DATE_FORMAT` and `TIME_FORMAT`][hana-session]. The defaults are these forms | No documentation found for Sap.Data.Hana |

Notes on the table:

- On SQL Server 2000 and 2005, `DATETIME` rounds to .000, .003 or .007 seconds, so `23:59:59.999` is stored as the next
  day (from the manual, not run).
- Other drivers that FluentMigrator can load, such as System.Data.SqlClient, System.Data.SQLite and Devart's, were not
  checked.
- Run against a database: `DateOnly` on SQLite and PostgreSQL. In the review of #2559 a maintainer also ran the date
  literals on SQL Server, Oracle, PostgreSQL 15 and 18, MySQL 8.0, Db2 12.1 and Firebird 4 under different session
  settings; "none found" means that every setting tried there read the date correctly. `TimeOnly` was run with one
  changed setting each on SQL Server 2022 (`LANGUAGE French`), PostgreSQL 15 (`DateStyle` `SQL, DMY`) and Oracle 21
  (`NLS_DATE_FORMAT` `YYYY-DD-MM`), and with the default settings on MySQL 8.0, Firebird 4 and SQLite; each time was
  stored as the table describes. Everything else comes from the linked pages or was not checked.
- A date string in a Db2 `TIMESTAMP` column: Db2 for i [accepts it][db2i], with a time of zero. The LUW manual says so
  for [comparisons][db2-compare], and an insert on Db2 12.1 did the same.
- On SAP HANA `AsTime()` creates `TIME`; before #2559 it created `DATETIME`. `AsDate()` still creates `DATETIME`, which
  the manual's list of types doesn't have, so what a `DateOnly` literal does in such a column is unknown.
- On SAP HANA a `TimeSpan` with a fraction of a second is still written with seven digits, which the formats for `TIME`
  don't have. The manual does show a [`time'11:00:00.001'`][hana-constant] constant, with the result `11:00:00 AM`.
- SAP HANA stays untested: running it means accepting its EULA, which the project doesn't do.
- On Redshift `AsDate()` and `AsTime()` throw `NotSupportedException`: its type map has neither type. The literals are
  for columns created another way, such as with `AsCustom("date")`.

[json]: https://github.com/dotnet/runtime/blob/v9.0.0/src/libraries/System.Data.Common/src/System/Data/SqlDbType.cs
[vector]: https://github.com/dotnet/runtime/blob/v10.0.0/src/libraries/System.Data.Common/src/System/Data/SqlDbType.cs
[ms-datetime]: https://learn.microsoft.com/en-us/sql/t-sql/data-types/datetime-transact-sql
[ms-time]: https://learn.microsoft.com/en-us/sql/t-sql/data-types/time-transact-sql
[sqlclient]: https://github.com/dotnet/SqlClient/blob/main/release-notes/5.1/5.1.0.md
[pg]: https://www.postgresql.org/docs/current/datatype-datetime.html
[pg-src]: https://github.com/postgres/postgres/blob/REL_17_0/src/backend/utils/adt/datetime.c#L709-L719
[npgsql]: https://www.npgsql.org/doc/types/datetime.html
[rs]: https://docs.aws.amazon.com/redshift/latest/dg/r_Date_and_time_literals.html
[rs-types]: https://docs.aws.amazon.com/redshift/latest/dg/r_Datetime_types.html
[my]: https://dev.mysql.com/doc/refman/8.4/en/date-and-time-literals.html
[my-frac]: https://dev.mysql.com/doc/refman/8.4/en/fractional-seconds.html
[mysqlconnector]: https://mysqlconnector.net/overview/version-history/
[mysqldata-date]: https://github.com/mysql/mysql-connector-net/blob/8.0.30/MySQL.Data/src/Types/MySqlDateTime.cs
[mysqldata-time]: https://github.com/mysql/mysql-connector-net/blob/8.0.30/MySQL.Data/src/Types/MySqlTime.cs
[sqlite]: https://www.sqlite.org/lang_datefunc.html
[mssqlite]: https://github.com/dotnet/efcore/blob/v6.0.0/src/Microsoft.Data.Sqlite.Core/SqliteValueBinder.cs
[oracle]: https://docs.oracle.com/en/database/oracle/oracle-database/19/sqlrf/Literals.html
[odp]: https://github.com/oracle/dotnet-db-samples/issues/248
[db2-date]: https://public.dhe.ibm.com/ps/products/db2/info/vr115/pdf/en_US/db2_sql_reference_115.pdf#page=71
[db2-time]: https://public.dhe.ibm.com/ps/products/db2/info/vr115/pdf/en_US/db2_sql_reference_115.pdf#page=72
[db2-compare]: https://public.dhe.ibm.com/ps/products/db2/info/vr115/pdf/en_US/db2_sql_reference_115.pdf#page=101
[db2i]: https://www.ibm.com/docs/en/ssw_ibm_i_75/pdf/rbafzpdf.pdf#page=120
[fb]: https://firebirdsql.org/file/documentation/html/en/refdocs/fblangref50/firebird-50-language-reference.html#fblangref50-commons-datetime-format-syntax
[fbclient]: https://github.com/FirebirdSQL/NETProvider/blob/9.0.0.0/src/FirebirdSql.Data.FirebirdClient/Common/TypeHelper.cs#L477-L483
[snow]: https://docs.snowflake.com/en/sql-reference/date-time-input-output
[hana]: https://help.sap.com/docs/SAP_HANA_PLATFORM/4fe29514fd584807ac9f2a04f6754767/3f81ccc7e35d44cbbc595c7d552c202a.html
[hana-session]: https://help.sap.com/doc/9b40bf74f8644b898fb07dabdd2a36ad/2.0.07/en-US/SAP_HANA_SQL_Reference_Guide_en.pdf#page=41
[hana-constant]: https://help.sap.com/doc/9b40bf74f8644b898fb07dabdd2a36ad/2.0.07/en-US/SAP_HANA_SQL_Reference_Guide_en.pdf#page=34
