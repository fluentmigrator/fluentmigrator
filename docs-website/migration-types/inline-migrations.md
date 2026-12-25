# Inline Migrations

An inline migration groups independently versioned steps in one migration class. Each step is
loaded and run as a separate migration, so FluentMigrator applies its version, tags, and transaction
behavior through the normal migration runner.

## Declaring steps

Derive from `InlineMigration`, add `[InlineMigration]`, and assign every step a unique `long`
version. The range in the attribute is optional; when provided, it is inclusive.

```csharp
[InlineMigration(From = 20260101, To = 20260102, Description = "Create catalog")]
public class CatalogMigrations : InlineMigration
{
    public override void Up()
    {
        Inline(() => Create.Table("Category")
            .WithColumn("Id").AsInt32().PrimaryKey())
            .WithMigrationVersion(20260101);

        Inline(() => Create.Table("Product")
            .WithColumn("Id").AsInt32().PrimaryKey()
            .WithColumn("CategoryId").AsInt32())
            .WithMigrationVersion(20260102);
    }

    public override void Down()
    {
        Inline(() => Delete.Table("Product")).WithMigrationVersion(20260102);
        Inline(() => Delete.Table("Category")).WithMigrationVersion(20260101);
    }
}
```

`Up()` runs while the runner discovers migration versions. Put all migration expressions inside
`Inline(...)`; expressions placed directly in `Up()` or `Down()` cannot be evaluated because no
execution context is available during discovery.

`Down()` must declare a matching step for every version that may be reverted. If a step has no
rollback operation, declare a no-op step with an empty action (`Inline(() => { })`). A `Down()`
version that is not present in `Up()` is invalid. These checks occur when rolling back, so
applications that only migrate up do not need a `Down()` implementation.

Use `InlineForwardOnlyMigration` when the steps cannot be rolled back.

## Child migrations

An inline step can delegate to another migration:

```csharp
Inline<SeedCatalogMigration>().WithMigrationVersion(20260103);
```

The child migration runs in the current step's context. The same step can be declared with an
existing instance using `Inline(IMigration)`.

## Transaction behavior

Configure a step with `WithTransactionBehavior(TransactionBehavior.None)` or
`WithTransactionBehavior(TransactionBehavior.Default)`. A step without an override inherits the
attribute's `TransactionBehavior`. Configure this on the matching `Up()` step; rollback uses that
same behavior, and setting transaction behavior in `Down()` is rejected.

Per-step behavior is handled by the normal runner. It cannot split an existing transaction-per-
session scope; all steps in that scope remain part of the session transaction.
