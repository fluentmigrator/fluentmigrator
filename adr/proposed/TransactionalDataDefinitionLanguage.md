# Transactional DDL: what each database does with DDL in a transaction

## Status

Proposed. Expands the earlier notes in this file (PostgreSQL and SQL Server only) into a record for every database
FluentMigrator supports.

## Context

FluentMigrator runs each migration in a transaction by default, or the whole run in one transaction with transaction
per session. Whether that transaction protects the migration's DDL depends on the database:

- On some databases, DDL is part of the transaction, and a failed migration rolls back completely.
- On others, every DDL statement commits on its own, along with whatever the transaction did before it. A migration
  that fails partway keeps the DDL it already ran.
- Every database refuses some statements inside a transaction. With `TransactionBehavior.None`, a migration doesn't
  open a transaction of its own, but with transaction per session it still runs inside the session's transaction
  (#2528). A refused statement then fails there.

FluentMigrator needs these facts in five places:

1. **Scripts.** Preview and `--no-connection` scripts, and the output file of a connected run, contain the
   transaction statements a live run executes (#2529, PR #2530). A generator says what to write through
   `IScriptGenerator` (the script's prologue, the begin, commit and rollback statements, and advice on stopping at the
   first error), and whether a block protects anything through `ITransactionalDdlSupport`.
2. **Errors.** When the database refuses a statement because it runs in a transaction, its error doesn't say what to
   change in FluentMigrator (#2539). Explaining it takes the error code the database raises, not a list of statements.
3. **Checks before running.** Some of those statements are ones FluentMigrator generates itself. It could report them
   before they reach the database, and in a preview too (#2539). That needs to know which statements each database
   refuses.
4. **After a failure.** Whether a failed migration was rolled back completely, or left some of its DDL behind, depends
   on the database and on the processor's options. FluentMigrator should report which it was (#2544).
5. **Docs**, including the docs for a new provider.

We decided in #2528 not to give migration authors an API to query these facts. FluentMigrator should know them,
generate what works, and explain what doesn't with a helpful error.

## Decision

1. This ADR is the reference for transactional DDL in FluentMigrator. For each database, it records:
   - whether DDL is rolled back with the transaction;
   - the statements the database refuses inside a transaction;
   - the script syntax for transactions;
   - the client setting that stops a script at its first error;
   - what FluentMigrator does today.

   Every fact links to the vendor's documentation.
2. Whether DDL is rolled back, and how to write a transaction in a script, are separate questions with separate
   interfaces (#2543):
   - `ITransactionalDdlSupport` answers `TransactionalDdl.Yes`, `.No` or `.Unknown`. A generator answers for the
     database. A processor answers for a live run, because its options can change what happens there: `ProcessorBase`
     passes on its generator's answer, and `FirebirdProcessor` overrides it. A provider that doesn't implement the
     interface is `Unknown`, and FluentMigrator then makes no claim about it.
   - `IScriptGenerator` says what to write. `GenericGenerator` implements it and returns `null` for everything, so
     every FluentMigrator generator has it, and a provider overrides what its database has. A script gets transaction
     statements only when the answer is `Yes` and the generator has a commit statement. It gets the comment that DDL
     commits on its own when the answer is `No`. Any other script starts with a comment that it has no transaction
     statements, unless the user turned them off (#2540).
   - The header (the comments and the prologue) doesn't depend on a transaction. The runner writes it before the first
     migration, and a transaction per session begins after it.
   - Both interfaces are optional for a generator from outside FluentMigrator, and only scripts need
     `IScriptGenerator`. Without it, a live run says nothing: no error, no warning and no comment. A preview has the
     statements it had before 9.0, without a transaction, and one comment that says why. It isn't an error, because
     these previews worked before.

   Both follow this ADR. When the ADR changes, `TransactionalDdl` and `StopOnErrorAdvice` change with it.
3. A new provider adds its row here before its generator is written. The `fluentmigrator-new-database-provider` skill
   says so: in Phase 1 research, Phase 6, the ADR template, the touchpoints list and the review checklist.
4. These facts stay inside Runner.Core and the providers. Migration authors don't query them.
5. FluentMigrator explains the database's own error first, and predicts a refusal second (#2539):
   - **Explain.** The processor recognizes its database's error code, and the runner logs what to change: mark the
     migration `TransactionBehavior.None`, and run it with transaction per migration. This covers `Execute.Sql` too,
     and it can't be wrong about what the database accepts, because the database has already answered. It needs an
     error code that means this and nothing else, which SQLite doesn't have. The original exception is rethrown.
   - **Predict.** Only for statements FluentMigrator generates itself, and only when a test against the real database
     pins the refusal. A wrong or outdated prediction would stop a migration that works, so the "refused" lists below
     are not enough on their own to stop one. `Execute.Sql` is never parsed.

## Summary

"Refused" means the database raises an error when the statement runs inside a transaction. A statement that commits
the transaction instead, as on MySQL or Oracle, isn't refused: it ends the transaction silently.

An error marked "observed" comes from running the statement in a transaction, not from the vendor's documentation.

`TransactionalDdl` is the generator's answer, for the database. Only Firebird's processor answers differently.

| Database | Processor IDs | Rolled back with the transaction? | `TransactionalDdl` | Transaction statements in `IScriptGenerator` | Script statements | Stop at the first error |
|---|---|---|---|---|---|---|
| SQL Server, Azure SQL | `SqlServer`, `SqlServer2000` to `SqlServer2016` | Yes | `Yes` | Yes (`SqlServer2000Generator` and its subclasses) | `SET XACT_ABORT ON;` once, then `BEGIN TRANSACTION;` … `COMMIT TRANSACTION;` | `sqlcmd -b`, or `:On Error exit` in SQLCMD mode |
| PostgreSQL | `Postgres`, `PostgreSQL`, `Postgres92`, `PostgreSQL92` | Yes, except for databases and tablespaces | `Yes` | Yes | `BEGIN;` … `COMMIT;` | `psql -v ON_ERROR_STOP=1` |
| Amazon Redshift | `Redshift` | Yes, inside `BEGIN` … `END`. `TRUNCATE` commits | `Yes` | Yes | `BEGIN;` … `COMMIT;` | RSQL's `MAXERROR` (see open questions) |
| SQLite | `SQLite` | Yes | `Yes` | Yes | `BEGIN TRANSACTION;` … `COMMIT;` | `sqlite3 -bail` |
| MySQL, MariaDB | `MySql`, `MySql4`, `MySql5`, `MySql8`, `MariaDB` | No: DDL commits before and after itself | `No` | Yes | A comment, no blocks | Stops by default; `--force` continues |
| Oracle | `Oracle`, `OracleManaged`, `Oracle12c`, `Oracle12cManaged` | No: DDL commits before and after itself | `No` | Yes | A comment, no blocks | SQL\*Plus `WHENEVER SQLERROR EXIT FAILURE ROLLBACK` |
| Snowflake | `Snowflake` | No: DDL commits the open transaction | `No` | Yes | A comment, no blocks | SnowSQL `-o exit_on_error=true` |
| Firebird | `Firebird` | Yes, but FluentMigrator commits after DDL (see below) | `Yes`; the processor answers `No` unless its transaction model is `None` | No; the processor also opts out | None; a comment says so | `isql -bail` or `SET BAIL ON` |
| SAP HANA | `Hana` | No by default (`AUTOCOMMIT DDL ON`) | `No` | Yes | A comment, no blocks | Not found |
| Db2 (Linux, Unix, Windows) | `DB2`, `IBM DB2` | Yes | `Yes` | No | None; a comment says so | `db2 -s` |
| Db2 for i | `DB2 iSeries`, `IBM DB2 iSeries` | Yes, under commitment control | `Unknown` | No | None; a comment says so | `RUNSQLSTM` `ERRLVL` |

## Each database

### SQL Server and Azure SQL

DDL is transactional. Microsoft lists the statements that can't run in an explicit transaction; everything else can:

> You can use all Transact-SQL statements in an explicit transaction, except for the following statements:

**Refused:**
- `CREATE DATABASE`, `ALTER DATABASE`, `DROP DATABASE`
- `CREATE`, `ALTER` and `DROP FULLTEXT CATALOG`; `CREATE`, `ALTER` and `DROP FULLTEXT INDEX`
- `BACKUP`, `RESTORE`, `RECONFIGURE`
- the full-text system stored procedures
- `sp_dboption`, and any system procedure that modifies the `master` database

**Errors, observed on SQL Server 2022:** 226 for `CREATE DATABASE`, 574 for `RECONFIGURE` and
`CREATE FULLTEXT CATALOG`, 3021 for `BACKUP DATABASE`.

**Caveats:**
- `UPDATE STATISTICS` is allowed, but "commits independently of the enclosing transaction and can't be rolled back".
- Without `SET XACT_ABORT ON`, an error rolls back only the failing statement, and the transaction goes on. The
  scripts FluentMigrator writes set it once, at the top.
- `GO` is a client command, not T-SQL. In SSMS outside SQLCMD mode, nothing stops the next batch after an error.

The earlier version of this file marked `CREATE VIEW` and `CREATE TYPE` as not atomic on SQL Server. Microsoft's list
doesn't include them, and no source was found for it, so they are recorded as transactional. (`CREATE VIEW` must be
the only statement in its batch, which is a batch rule, not a transaction rule.)

Microsoft's current docs cover SQL Server 2017 and later. No official list was found for 2000 to 2016.

### PostgreSQL

DDL is transactional, except for adding or dropping a database or tablespace. The community wiki says so
("all other catalog operations are reversible"); the manual records the exceptions on each command's page.

**Refused in a transaction block:**

| Statement | Versions |
|---|---|
| `CREATE DATABASE`, `DROP DATABASE`, `ALTER DATABASE … SET TABLESPACE` | all |
| `CREATE TABLESPACE`, `DROP TABLESPACE` | all |
| `CREATE INDEX CONCURRENTLY`, `DROP INDEX CONCURRENTLY` | all, 9.2+ |
| `REINDEX CONCURRENTLY` | 12+ (when it was added) |
| `REINDEX SCHEMA`, `DATABASE`, `SYSTEM`; `REINDEX` on a partitioned table or index | checked on 18 |
| `VACUUM` | all |
| `ALTER SYSTEM` | 9.4+ (when it was added) |
| `CLUSTER` without a table name; `CLUSTER` on a partitioned table | all; checked on 16 and 18 |
| `ALTER TABLE … DETACH PARTITION … CONCURRENTLY` | 14+ (when it was added) |
| `CREATE SUBSCRIPTION` that creates a replication slot; `DROP SUBSCRIPTION` with a slot; some `ALTER SUBSCRIPTION` forms | 10+ |
| `ALTER TYPE … ADD VALUE` | 9.2 to 11 only |

**Error, observed on PostgreSQL 15.20:** SQLSTATE `25001`, for `CREATE INDEX CONCURRENTLY`, `DROP INDEX CONCURRENTLY`,
`REINDEX TABLE CONCURRENTLY`, `VACUUM`, `CREATE DATABASE` and `ALTER SYSTEM`.

**Caveats:**
- From PostgreSQL 12, `ALTER TYPE … ADD VALUE` is allowed in a transaction, but "the new value cannot be used until
  after the transaction has been committed".
- `TRUNCATE` and the table-rewriting forms of `ALTER TABLE` aren't MVCC-safe.
- `psql --single-transaction` fails the whole script when any command can't run in a transaction block.

**FluentMigrator generates:** `CREATE INDEX CONCURRENTLY`, through `AsConcurrently()`. A migration that uses it needs
`TransactionBehavior.None` and a run with transaction per migration. `PostgresGenerator` already keeps such an index
out of the `DO` block it writes for `Create.Table(...).IfNotExists()`. #2470: an index convention that turns on
`CONCURRENTLY` also reaches the version table's index, which always runs in a transaction.

### Amazon Redshift

Each statement commits on its own unless it runs between `BEGIN` and `COMMIT`/`END`. Inside a transaction, DDL can be
rolled back.

**Refused in a transaction block** (each on its own command page):
- `CREATE DATABASE`, `DROP DATABASE`
- `VACUUM`
- `ALTER TABLE APPEND`
- `ALTER TABLE … ALTER COLUMN … TYPE`: "You can't alter columns within a transaction block (BEGIN ... END)". The clause
  only changes the size of a `VARCHAR` column.
- `ALTER TABLE` on an external table, `CREATE EXTERNAL TABLE`, `DROP TABLE` on an external table
- `GRANT` on an external resource

AWS's `SVL_MULTI_STATEMENT_VIOLATIONS` page gives a longer list, which also names `CREATE`/`DROP LIBRARY`,
`CREATE`/`DROP TABLESPACE`, `REINDEX DATABASE`, `GRANT` and `COPY`. The command pages for `GRANT` limit the rule to
external resources, so this ADR treats the rest of that list as unconfirmed.

**Caveat:** `TRUNCATE` "commits the transaction in which it is run", and so may commit other operations with it.

**FluentMigrator generates:** `ALTER TABLE … ALTER COLUMN … TYPE …` for `Alter.Column` (`RedshiftColumn`). Redshift
refuses it in a transaction, so an `Alter.Column` that changes the type fails whenever its migration runs in a
transaction, which is the default.

### SQLite

DDL is transactional. Any statement that writes, `CREATE` and `DROP` included, starts a write transaction, and
`ROLLBACK` can change the schema.

**Refused:**
- `VACUUM`: it fails "if there is an open transaction".
- Changing `journal_mode` to or from WAL, while the transaction hasn't written yet. See the caveat for the other cases.

**Error, observed for both:** the generic code 1, with "cannot VACUUM from within a transaction" or "cannot change into
wal mode from within a transaction". No code separates them from other errors, so FluentMigrator can't recognize them
without matching the message.

**Caveats:**
- `PRAGMA foreign_keys` "is a no-op within a transaction", with no error. SQLite's table-rebuild procedure therefore
  turns foreign keys off before `BEGIN`.
- Once the transaction has written, changing `journal_mode` does nothing and gives no error, to or from WAL included
  (observed on SQLite 3.46.1). The pragma returns the mode that is still in use, so only checking that result shows the
  failure. A migration that changes the mode needs `TransactionBehavior.None`, in a run with a transaction per
  migration (#2528).
- `defer_foreign_keys` switches itself off at each `COMMIT` or `ROLLBACK`.
- With `journal_mode = OFF`, the behaviour of `ROLLBACK` is undefined.
- After most errors, SQLite keeps the transaction open, so a later `COMMIT` in a script commits everything else.
  `sqlite3 -bail` prevents that.

### MySQL and MariaDB

DDL commits implicitly. The commit happens before the statement, which also commits earlier DML in the transaction,
and in most cases after it too. "Atomic DDL is not transactional DDL" (MySQL 8.0): atomic DDL makes each statement
all-or-nothing, but statements still can't be grouped in a transaction.

**Refused:** none. A DDL statement ends the transaction instead. MariaDB raises an error only inside an XA transaction.

**Differences:**
- **MySQL:** `CREATE TEMPORARY TABLE` and `DROP TEMPORARY TABLE` don't commit, but they can't be rolled back either.
  `ALTER TABLE` and `CREATE INDEX` on a temporary table do commit.
- **MariaDB:** DDL on a temporary table doesn't commit. The commit before a statement happens even if the statement
  fails. Atomic DDL arrived in 10.6.1; a multi-table `DROP TABLE` is atomic per table there.

**FluentMigrator:** `MySql4Generator` and its subclasses declare `TransactionalDdl.No`. The `MariaDB` processor ID is
an alias of the MySQL processors.

### Oracle

"The database issues an implicit COMMIT statement before and after every DDL statement." Earlier DML in the
transaction is committed first. The commit before a syntactically valid DDL statement happens even if the statement
fails. There is no `BEGIN` statement: a transaction starts with the first executable statement.

**Refused:** none. DDL commits instead.

**Caveat:** in SQL\*Plus, `EXIT` with no clauses commits. `WHENEVER SQLERROR EXIT FAILURE ROLLBACK` stops at the
first error without committing, and returns a failure status. Without `FAILURE`, the status is 0, even with `ROLLBACK`
(observed on Oracle 21c), so a deployment script would take the failure for a success.

### Snowflake

A DDL statement in an active transaction "implicitly commits the active transaction" and runs as a separate
transaction. A DDL statement can't be rolled back. `CREATE TABLE … AS SELECT` counts as DDL. Snowflake's advice:
"Explicit transactions should contain only DML statements and query statements."

**Refused:** no list was found. A statement in a stored procedure can't commit a transaction that was started at
another scope.

**Caveats:**
- A failed DML statement is rolled back, and the transaction stays active.
- `snow sql --single-transaction` can't make DDL atomic, because of the rule above.

### Firebird

Firebird's DDL is transactional: "When a DDL statement is committed, the metadata for the object are created, changed
or deleted." But an object created in a transaction can't be used by DML until the transaction commits. A Firebird
core developer described this as by design (FirebirdSQL/firebird#3332).

**FluentMigrator:**
- `AddFirebird()` uses `FirebirdOptions.AutoCommitBehaviour()`. The processor then commits (`CommitRetaining`) after
  every statement it processes.
- With any transaction model but `None`, it also commits after creating a table or a column, so that later statements
  can use it.
- So by default a Firebird migration is not rolled back as a unit.
- The generator answers `TransactionalDdl.Yes`, for the database. The processor answers `No` with any transaction
  model but `None`, because its commits end the transaction partway through a migration.
- The generator has no transaction statements for scripts, and the processor returns `ScriptsTransactions => false`. A
  faithful script would need the processor's commit points.

**Client:** `isql` commits DDL by default (`SET AUTODDL ON`). `isql -bail` or `SET BAIL ON` stops a script at its
first error.

### SAP HANA

DDL commits on its own by default. Sourced from SAP's public SQL reference, `SET TRANSACTION AUTOCOMMIT DDL`:

- "The default is ON."
- "If the auto commit property is on, then the transaction commits implicitly after executing each DDL statement."
- With `AUTOCOMMIT DDL OFF`, in a session with autocommit disabled, DDL can be rolled back. "Any failure during an
  AUTOCOMMIT DDL OFF session that contains DDL … triggers a full rollback."
- Some DDL can't be rolled back even then, for example `ALTER TABLE … SET ROW ORDER` and DDL on extended storage.

**FluentMigrator:**
- The processor doesn't change the setting, so each DDL statement commits on its own, and the generator answers
  `TransactionalDdl.No`.
- The generator has the `COMMIT` and `ROLLBACK` statements, but a script doesn't use them: it says that DDL commits on
  its own (#2540). `StopOnErrorAdvice` is `null`, because no client setting was found.

**Client:** no `hdbsql` option to stop at the first error was found.

### Db2 for Linux, Unix and Windows

DDL is transactional. `COMMIT` commits "ALTER, COMMENT, CREATE, DROP, GRANT, LOCK TABLE, REVOKE, SET INTEGRITY"
statements with the rest of the unit of work, and `ROLLBACK` backs them out. There is no `BEGIN` statement: a unit of
work starts after each `COMMIT` or `ROLLBACK`.

**Must be the first statement in a transaction:**
- `TRUNCATE … IMMEDIATE`
- `DROP COLUMN` on a column-organized table, and some `ALTER`s of decimal columns there

**Caveats:**
- `REORG` is a CLP command, not SQL. Its docs say to commit before running it.
- Sequence and identity values aren't under transaction control.
- After some `ALTER TABLE`s, the table must be reorganized before most other operations.

**FluentMigrator:** the generator answers `TransactionalDdl.Yes`. It has no transaction statements for scripts yet. It
would need `COMMIT;` and `ROLLBACK;`, and no begin statement.

**Client:** the `db2` CLP autocommits by default (`-c`); `+c` turns it off. `-s` stops at the first error.

### Db2 for i

DDL is part of the unit of work under commitment control: "all updates, inserts, deletes, and DDL operations made
within the unit of work are backed out". That needs an isolation level other than `COMMIT(*NONE)`, with journaled
tables. An SQL schema gets a journal when it's created.

**Never committed or rolled back:** `DROP SCHEMA`, and `GRANT` or `REVOKE` when an authority holder exists.
`DROP SCHEMA` is only allowed with isolation level No Commit.

**FluentMigrator:** the generator answers `TransactionalDdl.Unknown`, because it isn't confirmed that every migration
runs under commitment control. It has no transaction statements for scripts.

**Client:** `RUNSQLSTM` stops at errors above `ERRLVL` (default 10), and rolls back if it runs under commitment
control.

## Open questions

1. **Redshift `Alter.Column`.** FluentMigrator generates a statement that Redshift refuses in a transaction. The
   processor must not run it outside the transaction by itself: the run's transaction mode and the migration's
   `TransactionBehavior` decide that (#2528). What remains is to explain the error, and to point to
   `TransactionBehavior.None` in a run with a transaction per migration. The refusal comes from the AWS docs and hasn't
   been observed, and neither has its error code, so by Decision 5 it can't be explained or predicted until it is run
   against the real service (#2478).
2. **Redshift stop-on-error advice.** The generator advises `psql -v ON_ERROR_STOP=1`. AWS documents RSQL and its
   `MAXERROR` variable, not psql. Decide whether to name RSQL instead, or both.
3. **Snowflake stop-on-error advice.** `StopOnErrorAdvice` is `null`. SnowSQL documents `exit_on_error`. Whether
   `snow sql` stops at the first error isn't documented.
4. **SAP HANA.** Scripts say that DDL commits on its own. The processor could set `AUTOCOMMIT DDL OFF` and answer
   `TransactionalDdl.Yes` instead. That changes live behaviour and needs its own decision.
5. **Db2.** Override `GenerateCommitTransaction` and `GenerateRollbackTransaction`; Db2 needs no begin statement. For
   Db2 for i, first confirm whether every migration runs under commitment control.
6. **Firebird.** The default `AutoCommitBehaviour()` means migrations are never atomic. Document this on the Firebird
   provider page, or revisit the default.
7. **SQL Server before 2017.** No official list of refused statements was found for 2000 to 2016.

## References

**SQL Server**
- Transaction locking and row versioning guide (explicit transactions): https://learn.microsoft.com/en-us/sql/relational-databases/sql-server-transaction-locking-and-row-versioning-guide
- `SET XACT_ABORT`: https://learn.microsoft.com/en-us/sql/t-sql/statements/set-xact-abort-transact-sql
- `GO`: https://learn.microsoft.com/en-us/sql/t-sql/language-elements/sql-server-utilities-statements-go
- sqlcmd: https://learn.microsoft.com/en-us/sql/tools/sqlcmd/sqlcmd-utility, https://learn.microsoft.com/en-us/sql/tools/sqlcmd/sqlcmd-commands

**PostgreSQL**
- Transactional DDL (community wiki): https://wiki.postgresql.org/wiki/Transactional_DDL_in_PostgreSQL:_A_Competitive_Analysis
- https://www.postgresql.org/docs/18/sql-createindex.html, https://www.postgresql.org/docs/9.2/sql-dropindex.html, https://www.postgresql.org/docs/18/sql-reindex.html
- https://www.postgresql.org/docs/18/sql-vacuum.html, https://www.postgresql.org/docs/18/sql-altersystem.html, https://www.postgresql.org/docs/18/sql-cluster.html
- https://www.postgresql.org/docs/18/sql-createdatabase.html, https://www.postgresql.org/docs/18/sql-createtablespace.html, https://www.postgresql.org/docs/18/sql-alterdatabase.html
- https://www.postgresql.org/docs/18/sql-altertable.html, https://www.postgresql.org/docs/18/sql-createsubscription.html
- `ALTER TYPE`: https://www.postgresql.org/docs/11/sql-altertype.html, https://www.postgresql.org/docs/12/sql-altertype.html, https://www.postgresql.org/docs/12/release-12.html
- https://www.postgresql.org/docs/18/mvcc-caveats.html, https://www.postgresql.org/docs/current/app-psql.html

**Amazon Redshift**
- https://docs.aws.amazon.com/redshift/latest/dg/r_BEGIN.html, https://docs.aws.amazon.com/redshift/latest/dg/r_TRUNCATE.html
- https://docs.aws.amazon.com/redshift/latest/dg/r_ALTER_TABLE.html, https://docs.aws.amazon.com/redshift/latest/dg/r_ALTER_TABLE_APPEND.html, https://docs.aws.amazon.com/redshift/latest/dg/r_VACUUM_command.html
- https://docs.aws.amazon.com/redshift/latest/dg/r_SVL_MULTI_STATEMENT_VIOLATIONS.html
- RSQL: https://docs.aws.amazon.com/redshift/latest/mgmt/rsql-query-tool-variables.html

**SQLite**
- https://www.sqlite.org/lang_transaction.html, https://www.sqlite.org/lang_vacuum.html, https://www.sqlite.org/pragma.html
- https://www.sqlite.org/foreignkeys.html, https://www.sqlite.org/lang_altertable.html, https://www.sqlite.org/cli.html

**MySQL and MariaDB**
- https://dev.mysql.com/doc/refman/8.0/en/implicit-commit.html, https://dev.mysql.com/doc/refman/8.0/en/cannot-roll-back.html, https://dev.mysql.com/doc/refman/8.0/en/atomic-ddl.html
- https://dev.mysql.com/doc/refman/8.0/en/batch-mode.html
- https://mariadb.com/docs/server/reference/sql-statements/transactions/sql-statements-that-cause-an-implicit-commit
- https://mariadb.com/docs/server/reference/sql-statements/data-definition/atomic-ddl
- https://mariadb.com/docs/server/clients-and-utilities/mariadb-client/mariadb-command-line-client

**Oracle**
- https://docs.oracle.com/en/database/oracle/oracle-database/19/cncpt/transactions.html, https://docs.oracle.com/cd/E11882_01/server.112/e40540/transact.htm
- https://docs.oracle.com/en/database/oracle/oracle-database/19/sqlrf/COMMIT.html
- https://docs.oracle.com/en/database/oracle/oracle-database/19/sqpug/WHENEVER-SQLERROR.html, https://docs.oracle.com/en/database/oracle/oracle-database/19/sqpug/EXIT.html

**Snowflake**
- https://docs.snowflake.com/en/sql-reference/transactions
- https://docs.snowflake.com/en/user-guide/snowsql-config, https://docs.snowflake.com/en/developer-guide/snowflake-cli/command-reference/sql-commands/sql

**Firebird**
- Language reference (5.0; 2.5, 3.0 and 4.0 at the same path): https://firebirdsql.org/file/documentation/html/en/refdocs/fblangref50/firebird-50-language-reference.html
- isql: https://firebirdsql.org/file/documentation/html/en/firebirddocs/isql/firebird-isql.html
- https://github.com/FirebirdSQL/firebird/issues/3332

**SAP HANA**
- `SET TRANSACTION AUTOCOMMIT DDL`: https://help.sap.com/docs/SAP_HANA_PLATFORM/4fe29514fd584807ac9f2a04f6754767/d538d11053bd4f3f847ec5ce817a3d4c.html

**Db2**
- https://www.ibm.com/docs/en/db2/11.5.x?topic=statements-commit, https://www.ibm.com/docs/en/db2/12.1.x?topic=statements-rollback
- CLP options: https://www.ibm.com/docs/api/v1/content/SSEPGG_12.1.0/com.ibm.db2.luw.admin.cmd.doc/doc/r0010410.html
- Db2 for i, commitment control: https://www.ibm.com/docs/api/v1/content/ssw_ibm_i_75/sqlp/rbafydicomm.htm
- Db2 for i, `ROLLBACK`: https://www.ibm.com/docs/api/v1/content/ssw_ibm_i_75/db2/rbafzrollbac.htm
- Db2 for i, `RUNSQLSTM`: https://www.ibm.com/docs/api/v1/content/ssw_ibm_i_75/cl/runsqlstm.htm
