# Creating Tables

Creating tables is one of the most common operations in FluentMigrator. This guide covers all aspects of table creation using the fluent API.

## Basic Table Creation

### Simple Table

<<< @/examples/create-tables/SimpleTable.cs#SimpleTable

## Table Deletion

<<< @/examples/create-tables/DropTables.cs#DropTables

## Column Types

FluentMigrator supports all common column types. The type that a column gets depends on the database, so some examples show the types for SQL Server 2008 and later, and PostgreSQL.

### Numeric Types

<<< @/examples/create-tables/NumericTypes.cs#NumericTypes

### String Types

<<< @/examples/create-tables/StringTypes.cs#StringTypes

Give each string column a length, or `int.MaxValue` for long text. `AsString()` without a length doesn't mean "unlimited": on SQL Server, it is `NVARCHAR(255)`.

### Date and Time Types

<<< @/examples/create-tables/DateTypes.cs#DateTypes

### Binary Types

<<< @/examples/create-tables/BinaryTypes.cs#BinaryTypes

`AsBinary()` without a length is `VARBINARY(8000)` on SQL Server.

### Special Types

<<< @/examples/create-tables/SpecialTypes.cs#SpecialTypes

## Column Constraints

### Nullable and Not Nullable

<<< @/examples/create-tables/Nullability.cs#Nullability

If you call neither `Nullable()` nor `NotNullable()`, the column is `NOT NULL` on most databases. Always say which one you want.

### Primary Keys

<<< @/examples/create-tables/PrimaryKeys.cs#PrimaryKeys

### Unique Constraints

On a column, `Unique()` creates a unique index. For a unique constraint, see [Separate Constraint Definitions](#separate-constraint-definitions).

<<< @/examples/create-tables/UniqueColumns.cs#UniqueColumns

### Default Values

<<< @/examples/create-tables/DefaultValues.cs#DefaultValues

### System Methods for Defaults

<<< @/examples/create-tables/SystemMethodDefaults.cs#SystemMethodDefaults

## Identity Columns

### Auto-increment Identity

<<< @/examples/create-tables/IdentityColumns.cs#IdentityColumns

The seed and the increment are in the package `FluentMigrator.Extensions.SqlServer`. PostgreSQL ignores them, and starts at 1.

## Foreign Keys

### Basic Foreign Key

<<< @/examples/create-tables/ForeignKeyColumn.cs#ForeignKeyColumn

For comprehensive foreign key management, including cascading actions, self-referencing relationships, and complex constraint scenarios, see [Foreign Keys](/basics/foreign-keys.md).

## Table-Level Constraints

### Separate Constraint Definitions

<<< @/examples/create-tables/SeparateConstraints.cs#SeparateConstraints

## Indexes

### Basic Indexes

<<< @/examples/create-tables/BasicIndex.cs#BasicIndex

For comprehensive index management, including composite indexes, unique indexes, performance optimization, and database-specific features, see [Indexes](/basics/indexes.md).

## Schema Support

### Tables in Different Schemas

<<< @/examples/create-tables/SchemaTables.cs#SchemaTables

## Conditional Table Creation

### Create Table If Not Exists

<<< @/examples/create-tables/IfNotExists.cs#IfNotExists

`IfNotExists()` avoids errors when the table might already exist, removing the need for a manual `Schema.Table(...).Exists()` check before creating the table. It works in connectionless and `--preview` scripts too, because the check runs in the database when the script does.

Everything declared in the `Create.Table(...)` is conditional, not only the table: its descriptions, and the indexes and foreign keys declared on its columns with `.Indexed()`, `.Unique()`, `.ForeignKey(...)` and `.ReferencedBy(...)`. When the table already exists, none of them is created, and the existing table is left as it is, except as listed below.

| Provider | SQL generated |
|---|---|
| SQL Server 2005 and later | `IF OBJECT_ID(N'[dbo].[Projects]', N'U') IS NULL BEGIN CREATE TABLE ...; CREATE INDEX ...; ALTER TABLE ... ADD CONSTRAINT ...; END;` |
| SQL Server 2000 | The same, checking `dbo.sysobjects` |
| SQL Server, temporary table (`#Name`) | The same, checking `OBJECT_ID(N'tempdb..[#Name]')`, since temporary tables are in `tempdb` |
| Oracle | The statements through `EXECUTE IMMEDIATE`, in a PL/SQL block that checks `ALL_TABLES` in the table's schema, or without one in the session's current schema |
| Firebird | The statements through `EXECUTE STATEMENT`, in an `EXECUTE BLOCK` that checks `RDB$RELATIONS`, between `SET TERM ^ ;` and `SET TERM ; ^` |
| PostgreSQL | `CREATE TABLE IF NOT EXISTS ...`; with descriptions, indexes or foreign keys, a `DO` block that checks `pg_catalog.pg_class` |
| MySQL | `CREATE TABLE IF NOT EXISTS ...`, with the indexes and foreign keys declared in it |
| SQLite | `CREATE TABLE IF NOT EXISTS ...`, with the `.ForeignKey(...)` foreign keys declared in it, then `CREATE INDEX IF NOT EXISTS ...` |
| Redshift, Snowflake, SAP HANA, Db2 | `CREATE TABLE IF NOT EXISTS ...`, then the indexes and foreign keys as separate statements, and on Redshift, Snowflake and SAP HANA the descriptions as `COMMENT ON` |

The exceptions:

- **SQLite** has no conditional block, so its indexes use `CREATE INDEX IF NOT EXISTS`: an index that the existing table lacks is created. SQLite also can't add a foreign key to a table after it is created, so a `.ReferencedBy(...)` key, even to the same table, is an error in STRICT mode and is not created in LOOSE mode, as without `IfNotExists()`. Declare the key on the referencing column with `.ForeignKey(...)` instead.
- **Redshift, Snowflake, SAP HANA and Db2** run the indexes and foreign keys as separate statements after the table. These run whether or not the table was created: they fail if the existing table already has them, and are created if it doesn't. On MySQL, so does an index with options, such as MySQL 8's index type, and a foreign key from another table (`.ReferencedBy(...)`), which can't be declared in this table's `CREATE TABLE`. On PostgreSQL, so does an index built with `CONCURRENTLY`, which can't run inside the `DO` block; the fluent syntax only offers `AsConcurrently()` on `Create.Index(...)`, but an index convention can set it on an index the table declares. Declare those separately, with your own `Schema.Table(...).Index(...).Exists()` check, when the table may already exist.
- **Redshift, Snowflake and SAP HANA** write the descriptions as `COMMENT ON` statements after the table, so they also replace the existing table's and columns' descriptions. Redshift has no anonymous blocks to make them conditional. Leave `WithDescription(...)` and `WithColumnDescription(...)` out, or set them in a later migration, when the table may already exist.

Conditional table creation cannot be automatically reversed safely. If the table already existed, dropping it during rollback would delete an object the migration did not create. Use a `ForwardOnlyMigration`, or avoid `IfNotExists()` when the migration must support automatic reversal.

### Database-Specific Tables

<<< @/examples/create-tables/DatabaseSpecific.cs#DatabaseSpecific

## Table Documentation

Use `WithDescription` to add documentation metadata to tables. This helps document the purpose, usage, and business context of your database tables.

<<< @/examples/create-tables/TableDescription.cs#TableDescription

### Database Provider Support

Table descriptions are supported differently across database providers:

| Provider      | Storage Method      | Access Method                   |
|---------------|---------------------|---------------------------------|
| SQL Server    | Extended Properties | `sys.fn_listextendedproperty()` |
| PostgreSQL    | Table Comments      | `pg_description` catalog        |
| Oracle        | Table Comments      | `USER_TAB_COMMENTS` view        |
| MySQL         | Table Comments      | `INFORMATION_SCHEMA.TABLES`     |
| Snowflake     | Table Comments      | `INFORMATION_SCHEMA.TABLES`     |
| Redshift      | Table Comments      | `pg_description` catalog        |
| SAP HANA      | Table Comments      | `SYS.TABLES`                    |
| Firebird, Db2 | Not supported       | Descriptions are ignored        |
| SQLite        | Not supported       | Descriptions are ignored        |

`Create.Table(...).WithDescription(...)` and `Alter.Table(...).WithDescription(...)` both set it.

### Querying Table Descriptions

Different databases store and expose table descriptions differently:

```sql
-- SQL Server
SELECT objname, value as description
FROM fn_listextendedproperty('MS_Description', 'SCHEMA', 'dbo', 'TABLE', 'Users', NULL, NULL);

-- PostgreSQL
SELECT description
FROM pg_description
JOIN pg_class ON pg_description.objoid = pg_class.oid
WHERE relname = 'Users' AND objsubid = 0;

-- MySQL
SELECT table_comment as description
FROM information_schema.tables
WHERE table_name = 'Users';

-- Oracle
SELECT comments as description
FROM user_tab_comments
WHERE table_name = 'USERS';
```

## Best Practices

### 1. Always Implement Down Method

A migration that creates a table should delete it in `Down()`, as in [Simple Table](#simple-table).

### 2. Use Meaningful Names

<<< @/examples/create-tables/MeaningfulNames.cs#MeaningfulNames

### 3. Specify String Lengths

<<< @/examples/create-tables/StringLengths.cs#StringLengths

### 4. Consider Performance

<<< @/examples/create-tables/QueryIndexes.cs#QueryIndexes

## Common Patterns

### Audit Columns Pattern

<<< @/examples/create-tables/AuditColumns.cs#AuditColumns

### Lookup Table Pattern

<<< @/examples/create-tables/LookupTable.cs#LookupTable

## Database-Specific Table Features

Different database providers offer specialized table creation features and extensions:

### SQL Server Specific
- **Identity Columns**: Advanced identity seed and increment options - [SQL Server Provider](../providers/sql-server.md#identity-columns)

### PostgreSQL Specific
- **Identity Columns**: GENERATED ALWAYS and BY DEFAULT options - [PostgreSQL Provider](../providers/postgresql.md#overriding-identity-values-extensions)

## Next Steps

- [Altering Tables](./alter-tables.md) - Learn how to modify existing tables
- [Columns](/basics/columns.md) - Deep dive into column operations
- [Indexes](/basics/indexes.md) - Advanced indexing strategies
- [Foreign Keys](/basics/foreign-keys.md) - Relationship management
