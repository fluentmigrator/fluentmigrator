# Auto-Reversing Migrations

FluentMigrator supports automatic reversal of many migration operations through its auto-reversing capability. When a migration inherits from `AutoReversingMigration`, you write only the `Up()` method, and FluentMigrator generates the operations that reverse it.

## How Auto-Reversing Works

FluentMigrator tracks the operations performed in your `Up()` method and can reverse many of them automatically when rolling back migrations. This feature reduces boilerplate code and ensures consistency between forward and backward migrations.

### Supported Auto-Reversing Operations

The following operations support automatic reversal:

#### Table Operations
```csharp
public class CreateUserTable : AutoReversingMigration
{
    public override void Up()
    {
        // ✅ Auto-reversible: CREATE TABLE → DROP TABLE
        Create.Table("Users")
            .WithColumn("Id").AsInt32().NotNullable().PrimaryKey().Identity()
            .WithColumn("Username").AsString(50).NotNullable()
            .WithColumn("Email").AsString(255).NotNullable()
            .WithColumn("CreatedAt").AsDateTime().NotNullable();
    }

    // Down() method not needed - FluentMigrator will generate:
    // Delete.Table("Users");
}
```

#### Column Operations
```csharp
public class AddUserColumns : AutoReversingMigration
{
    public override void Up()
    {
        // ✅ Auto-reversible: ADD COLUMN → DROP COLUMN
        Alter.Table("Users")
            .AddColumn("FirstName").AsString(100).Nullable()
            .AddColumn("LastName").AsString(100).Nullable()
            .AddColumn("PhoneNumber").AsString(20).Nullable();
    }

    // Automatically generates:
    // Delete.Column("PhoneNumber").FromTable("Users");
    // Delete.Column("LastName").FromTable("Users");
    // Delete.Column("FirstName").FromTable("Users");
}
```

#### Index Operations
```csharp
public class AddUserIndexes : AutoReversingMigration
{
    public override void Up()
    {
        // ✅ Auto-reversible: CREATE INDEX → DROP INDEX
        Create.Index("IX_Users_Username").OnTable("Users")
            .OnColumn("Username").Ascending()
            .WithOptions().Unique();

        Create.Index("IX_Users_Email").OnTable("Users")
            .OnColumn("Email").Ascending();
    }

    // Automatically generates:
    // Delete.Index("IX_Users_Email").OnTable("Users");
    // Delete.Index("IX_Users_Username").OnTable("Users");
}
```

#### Foreign Key Constraints
```csharp
public class AddOrderForeignKeys : AutoReversingMigration
{
    public override void Up()
    {
        // ✅ Auto-reversible: ADD CONSTRAINT → DROP CONSTRAINT
        Create.ForeignKey("FK_Orders_Users")
            .FromTable("Orders").ForeignColumn("UserId")
            .ToTable("Users").PrimaryColumn("Id")
            .OnDelete(Rule.Cascade);
    }

    // Automatically generates:
    // Delete.ForeignKey("FK_Orders_Users").OnTable("Orders");
}
```

#### Schema Operations
```csharp
public class CreateReportingSchema : AutoReversingMigration
{
    public override void Up()
    {
        // ✅ Auto-reversible: CREATE SCHEMA → DROP SCHEMA
        Create.Schema("Reporting");

        Create.Table("Reports")
            .InSchema("Reporting")
            .WithColumn("Id").AsInt32().NotNullable().PrimaryKey()
            .WithColumn("Name").AsString(200).NotNullable();
    }

    // Automatically generates:
    // Delete.Table("Reports").InSchema("Reporting");
    // Delete.Schema("Reporting");
}
```

### Complete Auto-Reversible Example

```csharp
[Migration(20241201120000)]
public class CreateOrdersSystem : AutoReversingMigration
{
    public override void Up()
    {
        // Create tables
        Create.Table("Categories")
            .WithColumn("Id").AsInt32().NotNullable().PrimaryKey().Identity()
            .WithColumn("Name").AsString(100).NotNullable()
            .WithColumn("Description").AsString(500).Nullable();

        Create.Table("Products")
            .WithColumn("Id").AsInt32().NotNullable().PrimaryKey().Identity()
            .WithColumn("Name").AsString(200).NotNullable()
            .WithColumn("CategoryId").AsInt32().NotNullable()
            .WithColumn("Price").AsDecimal(10, 2).NotNullable()
            .WithColumn("SKU").AsString(50).NotNullable();

        Create.Table("Orders")
            .WithColumn("Id").AsInt32().NotNullable().PrimaryKey().Identity()
            .WithColumn("UserId").AsInt32().NotNullable()
            .WithColumn("OrderDate").AsDateTime().NotNullable()
            .WithColumn("TotalAmount").AsDecimal(12, 2).NotNullable();

        // Create indexes
        Create.Index("IX_Products_CategoryId").OnTable("Products")
            .OnColumn("CategoryId").Ascending();

        Create.Index("IX_Products_SKU").OnTable("Products")
            .OnColumn("SKU").Ascending()
            .WithOptions().Unique();

        Create.Index("IX_Orders_UserId").OnTable("Orders")
            .OnColumn("UserId").Ascending();

        // Create foreign keys
        Create.ForeignKey("FK_Products_Categories")
            .FromTable("Products").ForeignColumn("CategoryId")
            .ToTable("Categories").PrimaryColumn("Id");

        Create.ForeignKey("FK_Orders_Users")
            .FromTable("Orders").ForeignColumn("UserId")
            .ToTable("Users").PrimaryColumn("Id");
    }

    // No Down() method needed!
    // FluentMigrator will automatically generate the reverse operations
}
```

## Operations That Don't Auto-Reverse

Some operations cannot be automatically reversed because they might result in data loss or require custom logic. `AutoReversingMigration` has no `Execute`, `Update` or `Delete` of its own, so the compiler rejects those. Others, such as `Alter.Column`, `Create.Sequence` and `IfDatabase(...).Execute.Sql`, compile and run, and fail only when you roll the migration back.

### Data Operations
`Insert.IntoTable` can be used in an `AutoReversingMigration`. A rollback deletes every row that has the inserted values, including rows that were there before the migration, so insert a unique key too. Updates and deletes need your own `Down()`:

```csharp
public class UpdateSettings : Migration
{
    public override void Up()
    {
        // ❌ Not auto-reversible: Updates and deletes
        Update.Table("Settings").Set(new { Value = "30" }).Where(new { Name = "SessionTimeout" });

        Delete.FromTable("Settings").Row(new { Name = "LegacyLogin" });
    }

    // Must provide explicit Down() method
    public override void Down()
    {
        // Only you know the previous values
        Insert.IntoTable("Settings").Row(new { Name = "LegacyLogin", Value = "false" });

        Update.Table("Settings").Set(new { Value = "20" }).Where(new { Name = "SessionTimeout" });
    }
}
```

### Execute.Sql Operations
```csharp
public class CustomSqlOperations : Migration
{
    public override void Up()
    {
        // ❌ Not auto-reversible: Custom SQL
        Execute.Sql("CREATE VIEW UserOrderSummary AS SELECT...");
        Execute.Sql("UPDATE Users SET Status = 'Active' WHERE Status IS NULL");
        Execute.Sql("CREATE TRIGGER tr_Users_Audit...");
    }

    // Must provide explicit Down() method
    public override void Down()
    {
        Execute.Sql("DROP TRIGGER tr_Users_Audit");
        // Leave Status alone: clearing it would also affect users who were active before the migration
        Execute.Sql("DROP VIEW UserOrderSummary");
    }
}
```

### Column Modifications
```csharp
public class ModifyUserColumns : Migration
{
    public override void Up()
    {
        // ❌ Not auto-reversible: Column modifications might cause data loss
        Alter.Column("Username").OnTable("Users").AsString(100).NotNullable(); // Was 50
        Alter.Column("Email").OnTable("Users").AsString(320).NotNullable();    // Was 255
    }

    // Must provide explicit Down() method
    public override void Down()
    {
        Alter.Column("Email").OnTable("Users").AsString(255).NotNullable();
        Alter.Column("Username").OnTable("Users").AsString(50).NotNullable();
    }
}
```

## Auto-Reversal Order

FluentMigrator reverses operations in the opposite order they were created, respecting dependency relationships:

```csharp
public override void Up()
{
    // Step 1: Create table
    Create.Table("Orders");

    // Step 2: Create index
    Create.Index("IX_Orders_Date").OnTable("Orders");

    // Step 3: Create foreign key
    Create.ForeignKey("FK_Orders_Users").FromTable("Orders");
}

// Auto-generated Down() equivalent:
public override void Down()
{
    // Step 3 reversed first: Drop foreign key
    Delete.ForeignKey("FK_Orders_Users").OnTable("Orders");

    // Step 2 reversed: Drop index
    Delete.Index("IX_Orders_Date").OnTable("Orders");

    // Step 1 reversed last: Drop table
    Delete.Table("Orders");
}
```

## Writing Your Own Down()

`AutoReversingMigration` seals `Down()`, so a migration can't combine automatic reversal with its own `Down()`. When you need one, inherit from `Migration` and reverse every operation yourself:

```csharp
public class CreateAuditLog : Migration
{
    public override void Up()
    {
        Create.Table("AuditLog")
            .WithColumn("Id").AsInt32().NotNullable().PrimaryKey().Identity()
            .WithColumn("Action").AsString(100).NotNullable()
            .WithColumn("Timestamp").AsDateTime().NotNullable();
    }

    public override void Down()
    {
        // Custom logic: Archive audit data before dropping table
        Execute.Sql(@"
            INSERT INTO ArchivedAuditLog (Action, Timestamp, ArchivedAt)
            SELECT Action, Timestamp, GETDATE()
            FROM AuditLog");

        Delete.Table("AuditLog");
    }
}
```

You can also split the work: put the operations that reverse automatically in an `AutoReversingMigration`, and the rest in a `Migration`. See [Schema Evolution with Auto-Reversal](#schema-evolution-with-auto-reversal).

## Best Practices

### ✅ Recommended Practices

1. **Use auto-reversal for simple structural changes** (tables, columns, indexes, constraints)
2. **Test rollback operations** in development environments
3. **Provide explicit Down() methods for data operations** and complex logic
4. **Document any data loss implications** in migration comments
5. **Use auto-reversal to reduce code duplication** and maintain consistency

### ❌ Avoid

1. **Don't rely on auto-reversal for data migrations** - always provide explicit Down() methods
2. **Don't assume auto-reversal works for custom SQL** - it only applies to fluent API operations
3. **Don't forget to test rollback scenarios** even with auto-reversible migrations
4. **Don't use operations that can't be reversed**, such as `Alter.Column`, in an `AutoReversingMigration`: the rollback fails
5. **Don't use conditional DDL such as `IfNotExists()` or `IfExists()`** because FluentMigrator cannot know whether the database applied or skipped the operation

## Complex Scenarios

### Conditional Auto-Reversal
```csharp
public class ConditionalOperations : AutoReversingMigration
{
    public override void Up()
    {
        Create.Table("PlatformSpecificTable")
            .WithColumn("Id").AsInt32().NotNullable().PrimaryKey().Identity();

        // Database-specific operations - both auto-reversible
        IfDatabase(ProcessorIdConstants.SqlServer)
            .Create.Index("IX_PlatformSpecific").OnTable("PlatformSpecificTable")
                .OnColumn("Id").Ascending()
                .WithOptions().NonClustered();

        IfDatabase(ProcessorIdConstants.PostgreSQL)
            .Create.Index("IX_PlatformSpecific").OnTable("PlatformSpecificTable")
                .OnColumn("Id").Ascending();
    }

    // Auto-reversal will handle database-specific operations correctly
}
```

### Schema Evolution with Auto-Reversal
Create the new structure in one migration, which reverses automatically, and copy the data in a second one with its own `Down()`. The SQL in this example is for SQL Server:

```csharp
[Migration(20241201130000)]
public class CreateV2Users : AutoReversingMigration
{
    public override void Up()
    {
        Create.Schema("V2");

        Create.Table("NewUsers")
            .InSchema("V2")
            .WithColumn("Id").AsInt32().NotNullable().PrimaryKey().Identity()
            .WithColumn("LegacyUserId").AsInt32().Nullable()
            .WithColumn("FullName").AsString(200).NotNullable()
            .WithColumn("EmailAddress").AsString(320).NotNullable();
    }
}

[Migration(20241201130100)]
public class CopyUsersToV2 : Migration
{
    public override void Up()
    {
        Execute.Sql(@"
            INSERT INTO V2.NewUsers (LegacyUserId, FullName, EmailAddress)
            SELECT Id, FirstName + ' ' + LastName, Email
            FROM Users");
    }

    public override void Down()
    {
        // Keep the users that were added after the copy
        Execute.Sql("DELETE FROM V2.NewUsers WHERE LegacyUserId IS NOT NULL");
    }
}
```

## Error Handling in Auto-Reversible Migrations

If a rollback fails, the runner rolls back its transaction, and the migration stays recorded as applied. On some databases, the operations that were already reversed stay reversed: see [What a Failed Migration Leaves Behind](../intro/configuration.md#what-a-failed-migration-leaves-behind).

A `try`/`catch` in `Up()` can't handle an error from the migration's operations, in an auto-reversing migration or any other. `Up()` only collects them, and the runner executes them after it returns. Only checks such as `Schema.Table("Users").Exists()` query the database during `Up()`.

Auto-reversing migrations in FluentMigrator provide a powerful way to reduce boilerplate code while maintaining clean rollback capabilities. Use them for structural changes, and use `Migration` with your own `Down()` for data changes and complex business logic.
