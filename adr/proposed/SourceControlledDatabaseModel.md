# A source-controlled database model — `FluentMigrator.NET.Sdk`

## Context

FluentMigrator describes *change* extremely well and *state* not at all. A
repository of migrations tells you how the database got where it is; nothing in
the build tells you what is actually declared to exist. Everything downstream
that wants declared state — drift detection, migration testing, an MCP server
diffing source control against a live database, an Aspire dashboard listing
what a deployment will touch — has to either reimplement discovery or read the
database it was supposed to be checking.

Meanwhile the layout question keeps being answered privately. ReadyRoll,
RoundhousE, Flyway and SSDT are all *the same idea* — SQL files in a directory
tree, classified by where they sit — with four incompatible conventions and
four bespoke runners. A team adopting FluentMigrator alongside any of them has
no shared vocabulary for "this file is a view, that one is a versioned
migration."

## Decision

Ship an MSBuild project SDK whose build produces, alongside the ordinary class
library, a deterministic, dialect-neutral manifest of the database object
model: `$(MSBuildProjectName).sourcemodel.json`.

```xml
<Project Sdk="FluentMigrator.NET.Sdk">
  <PropertyGroup>
    <DatabaseDialect>sqlserver</DatabaseDialect>
    <DefaultSchema>dbo</DefaultSchema>
  </PropertyGroup>
</Project>
```

The SDK ships on the FluentMigrator release train and is pinned in
`global.json` under `msbuild-sdks`, the way `Microsoft.NET.Sdk` ships with the
.NET SDK it belongs to. That is not just tidiness: this SDK emits an implicit
`FluentMigrator` package reference, so a separately-versioned SDK would give a
project two numbers to reconcile and a matrix to support. One number, and the
reference it emits lines up by construction.

While the SDKs are previews, both add a prerelease label to that number
(9.0.0-alpha.1 with FluentMigrator 9.0.0), so their early versions are marked
as previews on NuGet without leaving the release train. `NetSdkPackage.props`
sets the label for both, and removing it ships them stable.

The project is a *real* class library: migrations, maintenance migrations and
seed implementations compile into the assembly through the normal `Compile`
glob; scripts and data embed as resources. The manifest classifies rather than
duplicates them.

A companion SDK, `FluentMigrator.NET.Sdk.Host`, composes module projects into a
deployable host and is covered in
[`FluentMigrator-Host-Design.md`](FluentMigrator-Host-Design.md).

## Three levels, named precisely because they are different things

1. **Provider model** — the contract everything plugs into: pivot items
   carrying classification metadata (`ObjectType`, `NamePolicy`, `Execution`,
   `Stage`, `UniqueIdentity`, …), the `CollectSourceModel` hook, and the open
   manifest vocabulary. In the ADO.NET sense of the term.
2. **Provider** — the content kind: `sql` (default), future `dbt`, `lookml`,
   `poco`. *Not* `filesystem` — that names the transport, and everything in an
   MSBuild project lives on the filesystem; what distinguishes this provider is
   that its sources are SQL text.
3. **Convention** — a layout dialect *within* a provider: how paths and
   filenames map to the object model. This is a *source convention*, not the
   runner's `IConventionSet`; [`Conventions.md`](Conventions.md) names the three
   kinds of convention and which of them the project file configures.

The proof that these axes are orthogonal: ReadyRoll/SCA, RoundhousE, Flyway and
SSDT are all the *same provider* with different conventions.

| Tool | Layout signature | As a convention pack |
|---|---|---|
| **fluentmigrator** (default) | `Migrations/`, `Schema/<Type>/<schema>.<object>.sql`, `Tools/` | built-in |
| **flyway** | flat `sql/`, `V__`/`U__`/`R__`/`B__` prefixes, `callback/` | built-in (`NamePolicy=FlywayPrefixed` parses version + description) |
| **readyroll / sca** | `Deploy-Changes/` numbered + `Programmable-Objects/<Type>/dbo.usp_X.sql` | roadmap — `Programmable-Objects` is `SchemaDotObject` verbatim |
| **roundhouse** | folder-per-pipeline-stage (`alterations/`, `views/`, `permissions/`, `runAfterOtherAnyTimeScripts/`) | roadmap — folder → `Execution`/`Stage` metadata map |
| **ssdt** | schema-first tree `dbo/Tables/Users.sql`, everything state-based | roadmap — a `SchemaFromPath` NamePolicy |

The unifying observation across all five: every artifact classifies on a
normalized **execution facet** — `once` (journaled, ordered: V migrations,
`alterations/`, `Deploy-Changes/`, `Migrations/*.cs`), `onChange` (idempotent,
checksum-driven: `R__`, `Programmable-Objects/`, `views|sprocs|functions/`,
`Schema/*`), or `always` (staged: callbacks, `permissions/`, maintenance).
Convention packs declare it per pivot; the manifest carries it in
`properties.execution`/`properties.stage`; the `checksum` field is what makes
`onChange` mechanically real. Two repositories in different conventions
therefore produce *comparable manifests* — which is what lets downstream
tooling stay convention-agnostic.

## Layout pivots

Analogous in spirit to [.NET artifacts-output pivots](https://learn.microsoft.com/en-us/dotnet/core/sdk/artifacts-output),
but for inputs: **one fixed, deterministic layout** — a single glob per role
carrying its own classification metadata — rather than inference over multiple
possible matches. Extension means declaring more pivots, never teaching the SDK
new heuristics. The full table is in the package README; the shape is:

```
Maintenance/**/*.cs                       maintenance migrations   (compiled)
Migrations/**/*.cs                        migrations               (compiled)
Migrations/Data/**/*.csv                  data loaded by migrations (embedded)
Migrations/Scripts/**/*.sql               scripts run by migrations (embedded,
                                          or copied when ContentType=External)
Schema/{Functions,StoredProcedures,Triggers,Views,Types}/<schema>.<object>.sql
                                          programmable objects     (modeled)
Seed/**/*.{cs,csv}                        seed implementations and data
Tools/CreateDatabase.sql                  creates the database container
Tools/DatabaseSchema.sql                  baseline: transitive closure
```

There is deliberately **no `Schema/Tables` pivot**: tables evolve through
migrations; `Schema/` holds idempotently re-creatable programmable objects.

The v0.1 directory-name inference (alias tables, singularization) was deleted,
not deprecated. Classification is pivot metadata; the only parsing the task does
is the `SchemaDotObject` filename policy.

## Consequences and constraints discovered while implementing

Four constraints, three of them about MSBuild's evaluation order, shape the
design. Each one, if ignored, fails *silently* — which for a document whose value
is being committed and diffed is the one unacceptable failure mode.

**A module's settings are a contract, decided by its own project.** A
`Microsoft.NET.Sdk` project's item metadata, such as a `Compile` item's, never
leaves the project. A module's does: its pivots' metadata and properties such
as `$(DatabaseDialect)` and `$(DefaultSchema)` end up in its manifest and in the
names its migrations create. A common module used through `ProjectReference` by
several modules is deployed to all of their databases, so its manifest has to
depend only on its own project file and its own directory tree, never on who
references it or how they were built. That gives one order of precedence: the
SDK's default, then the repository's `Directory.Build.props`, then the module's
own project file, each overriding the one before.

*Why this departs from `Microsoft.NET.Sdk`:* `Microsoft.NET.Sdk` guards against
none of the ways a project's settings can be changed from outside it, and it
doesn't need to, since a `Compile` item's metadata stays in the project. A
module is used in more ways than that. Other modules and hosts reference it
through `ProjectReference`, solutions build it, and other repositories vendor it
as a submodule. Each of those is a way in for a setting the module's project
file doesn't contain. Following `Microsoft.NET.Sdk`'s pattern would leave all of
them open, so closing each one is an acceptance criterion for this SDK:

| Way in | Does `Microsoft.NET.Sdk` guard against it? | What this SDK does |
|---|---|---|
| An `Update` in `Directory.Build.props`, evaluated before the items exist | No; it matches nothing and does nothing, without a warning | Declares the built-in pivots before `Microsoft.NET.Sdk`, so the `Update` finds them (see *Pivots must be declared before `Directory.Build.props`* below) |
| `Directory.Build.targets` overriding the module | No | Documents the order of precedence above, and why `.targets` is the wrong place for repository-wide settings (below) |
| A parent folder's `Directory.Build.props`, picked up when the module is vendored into another repository | No | The module's project file still wins, because it is evaluated after `Directory.Build.props`. A setting the module leaves unset can still be inherited; a committed lock file shows that in its diff, and locked mode fails with `FMSDK004` |
| A global property passed on through `ProjectReference` | No | Warns: `FMSDK106` in a module with references, `FMSDK213` in a host. Import order can't fix this, because a global property overrides even the project file (below) |

*Why not `Directory.Build.targets` for repository-wide settings:* it is imported
after the project body, so the repository would override the module. MSBuild
finds `Directory.Build.*` by walking up from the project's own folder, so a
common module vendored into another repository as a git submodule picks up that
repository's files. With `.targets`, the host repository would replace settings
the module pinned for objects already in production, and the module's next
build would describe different objects than the databases it already deployed.

*Why a warning for global properties, and not stripping them:* a global
property (`-p:`, a solution build, or a parent's `MSBuild` task) overrides even
the project file, and MSBuild passes it on to every referenced project.
`dotnet build Sales.csproj -p:DefaultSchema=sales` also rebuilds the `Core`
module Sales references with that schema. Stripping the contract properties
from `ProjectReference` (`GlobalPropertiesToRemove`) looks like the fix, but in a
solution build the solution also passes the property to `Core` directly, so
`Core` is built twice, with two different manifests, into one output folder,
and whichever build finishes last wins. So a module with references warns
(`FMSDK106`) and so does a host (`FMSDK213`) when one of
`$(SourceModelContractProperties)` arrives as a global property. A `-p:` on a
module without references stays legal; the provenance records it, and locked
mode catches a manifest it changed.

**Pivots must be declared before `Directory.Build.props`; convention selection
and property defaults cannot be.** `<MigrationScript Update="…" ContentType="External" />`
requires the item to already exist, and `Microsoft.NET.Sdk` imports
`Directory.Build.props` from its own props. So the built-in packs are imported
at the top of the SDK's `Sdk.props`, before `Microsoft.NET.Sdk`; an `Update` in
`Directory.Build.props` and then one in the project body both find the items.
`Microsoft.NET.Sdk` declares its default `Compile` items after
`Directory.Build.props`, so a repository-wide `<Compile Update>` silently does
nothing there; the precedence above is why this SDK doesn't copy that.

Only items can come that early. A property default declared before
`Directory.Build.props` would run first, so a default the repository sets with a
`'$(X)' == ''` condition would never apply, and a property derived from another
would capture an empty value. Item includes and conditions, by contrast, are
evaluated after every property, so the packs' items still see the final
`$(EnableDefaultSourceModelItems)` and `$(FlywayLocationRoot)`. Property defaults
therefore stay in the convention props, after `Directory.Build.props`.

`$(SourceModelConvention)` is naturally set *in* the project body, after every
import — so it cannot be an import condition without silently producing an
empty model. Resolution: import every built-in pack, stamp each item with
`Convention` metadata, and filter the unselected packs out at build time. This
is how the .NET SDK handles `EnableDefaultCompileItems`, for exactly the same
reason. Custom packs are imported by path from
`$(CustomSourceModelConventionPacks)`, which — being read at import time — must
be set in `Directory.Build.props`, so they are imported after it; a repository
that wants different metadata on its own pack's items sets it in the pack.

**Properties that derive from other body-settable properties must resolve at
target time.** `$(VersionTableSchema)` falls back to `$(DefaultSchema)`; resolved
in props it captures the empty pre-body value, and the host manifest ends up
with an empty schema. It is resolved in the targets instead.

**A timestamp-based up-to-date check cannot see a deleted input.** Remove a view
from `Schema/` and every surviving input is still older than the manifest, so
the target is skipped and the manifest keeps describing an object that no longer
exists. The manifest target's `Inputs` therefore include a stamp file whose
*content* is the input list, written with `WriteOnlyWhenDifferent`, so the set
changing — additions and removals alike — invalidates the manifest without
giving up incrementality.

## Manifest format (v1)

```json
{
  "manifestVersion": 1,
  "project": "AdventureLite",
  "dialect": "sqlserver",
  "convention": "fluentmigrator",
  "defaultSchema": "dbo",
  "role": "root",
  "providers": ["sql"],
  "objects": [
    {
      "provider": "sql",
      "type": "view",
      "schema": "sales",
      "name": "open_orders",
      "path": "Schema/Views/sales.open_orders.sql",
      "checksum": "sha256:…",
      "properties": {"execution": "onChange"}
    }
  ]
}
```

Determinism is a design requirement: objects sorted (type, schema, name, path),
lowercase hex, `\n` line endings, rewritten only on change. `type` is an open
vocabulary and `properties` an open bag, so future providers need no schema
change. `dependsOn` deliberately does not exist in v1 rather than existing and
lying — populating it is a per-dialect parsing problem (see below).

## Alternatives considered

**A separate `.sqlproj`-style project type.** Rejected: SSDT's model requires
its own project system, its own build, and its own tooling story, and the whole
point here is that a migrations project is already a class library. Layering on
`Microsoft.NET.Sdk` resolves in-box with no `global.json` SDK pinning.

**A compiled MSBuild task assembly.** Rejected for v1 in favour of an inline
task via `RoslynCodeTaskFactory`: no bootstrap problem, and it runs under both
Framework MSBuild (Visual Studio) and the dotnet CLI. The cost is a
conservative dialect — no LINQ, no `System.Text.Json` — to stay inside the
factory's default reference set on both runtimes. It graduates to a compiled
assembly when dependency extraction lands.

**Inferring classification from directory names.** Rejected — this was the v0.1
design. Heuristics are unbounded, undiscoverable and untestable; pivot metadata
is none of those.

## Roadmap

- **New object kinds** (sequences, RLS policies, Snowflake stages/pipes):
  declare a pivot — `<SqlObject Include="Schema/Sequences/**/*.sql"
  ObjectType="sequence" NamePolicy="SchemaDotObject" UniqueIdentity="true" />`
  — no SDK change.
- **dbt** (`FluentMigrator.NET.Sdk.Dbt`): a provider package declaring its own
  pivots (`models/**/*.yml`, `models/**/*.sql` → `type=model|source|seed|test`)
  and a target hooked `BeforeTargets="CollectSourceModel"` mapping them into
  `SourceModelFile` with `Provider=dbt`. The manifest task never changes.
  **LookML** (`…Sdk.LookML`) is the same shape.
- **Dependency extraction**: per-dialect parsing of view/procedure bodies,
  emitting object references, topologically ordered. Requires graduating the
  inline task to a compiled assembly.
- **An `ISchemaProvider` adapter over `.sourcemodel.json`** gives an MCP server
  a declared-state source to diff against live snapshots — drift between
  *source control* and *database*, not just database-to-database.

### The longer arc, in dependency order

1. The source-model and host manifests are a proto-metadata layer — checksummed
   declared state per version.
2. That makes migration testing tractable, because a migration's implicit
   world-state assumption becomes an assertable fixture ("given the manifest at
   version N, applying M yields manifest N+1") instead of a full database.
3. An Atlan-style unified metadata layer is the same idea with an org-wide
   registry as the fixture store, letting tests assert *partial* world-state
   facts.
4. At which point dbt-style declarative models and EasyMigrator-style
   POCO-as-schema are just additional providers — a `Provider=poco` pivot whose
   "source files" are types the Roslyn generator reads, diffed against declared
   state to synthesize migrations.

The open `type` vocabulary, open `properties` bag, and provider seam exist so
none of these require a manifest v2.

## Status

Proposed. Implemented under
[`src/FluentMigrator.NET.Sdk`](../../src/FluentMigrator.NET.Sdk), with samples
under `samples/FluentMigrator.NET.Sdk/` and a build-level test suite at
`test/FluentMigrator.NET.Sdk.SmokeTests/smoke-test.sh`.

Both SDK projects are in `FluentMigrator.slnx` and carry no `<Version>` of their
own, so `VersionPrefix` from `Global.props` and CI's `-p:Version=$(semVer)`
govern them exactly as they govern the runtime libraries. This is the
`Microsoft.NET.Sdk` model — an MSBuild SDK ships with the thing it targets —
and it is the reason the SDK can emit an implicit `FluentMigrator` reference at
all without introducing an SDK-version × runtime-version matrix.

Open questions before this moves to `implemented`:

- The `Seed/**/*.cs` pivot classifies seeds today but nothing enforces
  conformance, because `ISeed` does not exist yet. Its design is settled and
  written up below; the implementation is not in this change.
- `$(DefaultSchema)` is compiler-visible, but no generator reads it yet, so
  the runner's default schema can silently differ from the manifest's. The
  fix is proposed in [`Conventions.md`](Conventions.md), decision 4.
- The manifest's relationship to a committed baseline is settled (see *Lock
  file*) but not implemented.

`AdditionalFiles` metadata was an open question here and is now closed:
moving the `AdditionalFiles` include into `SelectSourceModelConvention` (a
target, so post-body) as part of the convention fix also made body-level
`Update` edits visible to source generators. Verified — an
`<SeedData Update="Seed/seed_customers.csv" ObjectType="reference-data" />` in
the project body lands in the generated editor config as
`build_metadata.AdditionalFiles.ObjectType = reference-data`. That matters
because it means a generator can be *steered per file from the project body*,
which the seed design below depends on.

## `ISeed`

`ISeed` belongs in `FluentMigrator.Abstractions` alongside `IMigration`, so the
contract is available to a source generator and to the runner without dragging
in `FluentMigrator.Runner.Core`.

**`AddData` takes no parameter at all.** Passing something in was the wrong
question.

Every expression-root *interface* already lives in `Abstractions` —
`Builders/{Alter,Create,Delete,Execute,IfDatabase,Insert,Rename,Schema,Update}`.
What does not exist is an interface aggregating them: they are surfaced as
properties on concrete classes, split across two assemblies, with `Alter`,
`Create`, `Rename`, `Insert`, `Schema` and `IfDatabase` on `MigrationBase` and
`Delete`, `Execute` and `Update` on `Migration`. (`IFluentSyntax` is unrelated —
it only hides `Equals`/`GetHashCode`/`GetType`/`ToString` from IntelliSense.)

So the candidate parameters are all wrong in different ways. `IMigration`
carries only `ConnectionString`, `GetUpExpressions` and `GetDownExpressions`, so
a seed handed one has nothing to author against. `IInsertExpressionRoot` is the
opposite error: a seed that truncates and reloads, or upserts, needs `Delete`,
`Update` and `Execute` too, and *how* a seed lands its rows is its own business.
The remaining option — invent an aggregate interface in `Abstractions` for the
seed to receive — adds public API to solve a problem the class hierarchy already
solves.

`Migration.Up()` already solves this by inheritance rather than by parameter.
Seeds do the same:

```csharp
// FluentMigrator.Abstractions — depends only on IMigration
public interface ISeed : IMigration
{
    int TierOrder { get; }    // tiebreak within a topological tier; see Ordering
    string? Source { get; }   // provenance; see Provenance
    void AddData();
}

// FluentMigrator — where the expression roots actually live
public abstract class Seed : Migration, ISeed
{
    public virtual int TierOrder => 0;
    public virtual string? Source => null;
    public abstract void AddData();
    public sealed override void Up() => AddData();
    public sealed override void Down() { }
}
```

Deriving from `Seed` gives an author the full surface — `Insert`, `Delete`,
`Update`, `Execute`, `IfDatabase` — with no new coupling, and `ISeed : IMigration`
lets the runner stage a seed like any other migration instead of needing a
parallel execution path. It also retires the pattern this replaces: a seed no
longer has to be invoked from inside some *other* migration's `Up()` in order to
borrow its expression surface.

### Lifecycle hooks: partial methods, on the generated class

Zero-cost hooks around a seed's work are worth having, and partial methods are
the right mechanism — but **not on the shipped `Seed` base class**. A partial
type cannot span assemblies, so a partial method declared in `FluentMigrator`
can never be implemented in a consumer's project. The hooks belong on the
*generated* seed class, which is emitted into the consumer's own compilation:

```csharp
// generated
public partial class AddressesSeed : Seed
{
    partial void BeforeAddData();
    partial void AfterAddData();

    public override void AddData()
    {
        BeforeAddData();
        Insert.IntoTable("addresses")./* … generated rows … */;
        AfterAddData();
    }
}

// hand-written, same project, optional
public partial class AddressesSeed
{
    partial void AfterAddData() => /* … */;
}
```

Write nothing and the compiler removes the declarations *and every call site*,
including argument evaluation. Write a body and it is an ordinary direct call.

**Never give these hooks a modifier — and note that the compiler enforces it.**
Elision is a property of the classic partial-method form only: implicitly
private, `void`, no `out` parameters, and no `virtual`/`override`/`abstract`/
`extern`/access modifier. Adding any of those opts into the C# 9 *extended*
partial method, which **requires** an implementing declaration — so the moment
someone marks a hook `virtual`, the build breaks for every consumer who did not
implement it, and if they then supply an empty body to fix the build, the call
is now an un-elidable virtual dispatch on every seed. Beyond the cost, `virtual`
would reintroduce the fragile-base-class problem that `Up()` being
`sealed override` in `Seed` exists to prevent: an override that forgets to call
base, or throws, silently changes seeding semantics. The guardrail is not a
convention to remember; it is the language refusing to elide anything it might
have to dispatch.

### Provenance: say which file the rows came from

A seed should be able to announce that it loaded `Seed/AfterAll/Addresses.csv`,
and provenance is compile-time known, so it should not be discovered by
reflection — reading it from an attribute at run time is the same trimming
hazard as the `[Display]` case below. It is an interface member the generator
implements:

```csharp
public interface ISeed : IMigration
{
    int TierOrder { get; }
    string? Source { get; }   // "Seed/AfterAll/Addresses.csv", or null when hand-written
    void AddData();
}
```

The runner logs it once per seed through `ILogger`, rather than every seed
hand-rolling an announcement — which keeps this on the right side of the
`IAnnouncer`-collapsed-into-`ILogger` lesson the Host ADR records.

### Lifecycle: reuse `MigrationStage`, do not invent a scheduler

The established usage is a maintenance migration whose `Up()` resolves
`IEnumerable<ISeed>` and calls each one. dbt generalizes further: seeds are
invocable at an arbitrary point in the lifecycle. FluentMigrator already has the
vocabulary for that in `MigrationStage` (`BeforeAll`, `BeforeEach`, `AfterEach`,
`BeforeProfiles`, `AfterAll`), so the generalization is an attribute, not a
second execution engine:

```csharp
[Seed(MigrationStage.AfterAll, TierOrder = 10)]
public sealed class OrderStatusSeed : ISeed { … }
```

Seeds are then materialized into the *existing* maintenance pipeline rather than
run by anything new. This also gives the pivot metadata somewhere real to land:
the SDK already stamps `Stage=seed` on both seed pivots.

**Seeding must also be invocable on its own.** dbt exposes `dbt seed` as a
first-class command, and the equivalent here is not a new entry point but an
`IMigrationCommand` named `seed` in `FluentMigrator.Runner.Commands` — at which
point `dotnet fm seed` exists, and so does the TUI entry, the Aspire dashboard
button and the MCP tool, because every consumer builds itself from `Discover()`.
This is the clearest case yet for the Host ADR's central claim. Worth carrying
across from dbt: a `--select` argument, and a `--full-refresh` that forces
re-application of seeds the execution facet would otherwise skip.

**Ordering: dependencies, not a global counter.** A single `int Order` is a
local sort key, and under `FluentMigrator.NET.Sdk.Host` several modules
contribute seeds to one database, so two modules independently choosing
`Order = 1` has no answer. Declared dependencies plus a topological sort are the
better semantics — they express the actual constraint (this lookup table must
exist before that one references it) instead of a number whose meaning is a
convention nobody wrote down.

**A typed dependency is intra-module; a named one crosses modules.** The reason
is not a policy an analyzer could enforce — it is that the code does not
compile. A module references its peers with `ReferenceOutputAssembly="false"`,
precisely so a deployment dependency does not become a compile-time one, and
`DependsOn = [typeof(ZipCodeSeed)]` against a module whose assembly is not
referenced is a build error, not a smell. The interesting case is the legitimate
one: a lookup table genuinely shared across module projects. That needs an
expression the compiler is not involved in:

```xml
<SeedData Update="Seed/AfterAll/Addresses.csv" DependsOn="Core:ZipCodes" />
```

Module-qualified, resolved by `FluentMigrator.NET.Sdk.Host` at composition time
against the module manifests it already reads, and diagnosed there (an
`FMSDK2xx`) when the named seed or module is absent. So the two forms are not a
concession to each other — typed is compile-time-checked within a module, named
is manifest-checked across them, and the deploy-time decoupling survives both.

*This* is where an analyzer earns its keep: warn when a typed `DependsOn`
resolves into another module's assembly, which is only reachable if someone
raised `ReferenceOutputAssembly` to `true`, and point them at the named form.
The analyzer catches the case the compiler happily accepts and the architecture
does not want.

So the total order is two-level, and both levels already exist:

- **Between modules** — module index in the target's plan, from the host manifest.
- **Within a module** — topological sort over declared dependencies, ascending;
  ties broken by `TierOrder`, then by type name, so the result is stable and
  reviewable rather than incidentally dependent on file enumeration.

Cycles are a build-time diagnostic, not a runtime failure — the generator sees
the whole graph.

**`TierOrder`, not `Order`.** Renaming it is not cosmetic: `Order` invites
exactly the global-counter reading the graph replaces, and the semantics are
narrower than the old name implies. It is compared **only among seeds in the
same topological tier** and cannot move a seed across tiers — a seed that
depends on another will never precede it however the numbers are set. Documented
that way, it stays a tiebreaker for the real case it exists to serve: several
lookup tables sharing one dependency list, where the author has a preferred
order among equals.

**Do not bake the final order into the assembly.** Lowering the graph to a
single precomputed integer at build time is tempting and is wrong at exactly one
point: a host project can compose *different module sets, in different orders,
per deployment target*, so any number that encodes cross-module position is
correct for one target and wrong for the next. The intra-module tier is
target-independent and may be precomputed; the module dimension has to be
applied after composition. Keeping the graph as the user-visible model is also
simply the more honest documentation — the constraint an author knows is "this
table needs that one first", not "this table is number 40".

**Concurrency: seeding is the right first workload for it, and the graph is the
schedule.** The usual argument against concurrent migration execution does not
apply here. DDL serializes itself — SQL Server takes schema locks on the system
catalog, so `Create.Table` and `Alter.Column` gain nothing from extra
connections — but seeding is DML, and a tier of seeds with no edges between them
is *declared* independent. A topological sort produces the schedule for free:
every seed in tier N may run concurrently, tiers run in sequence. That is the
second thing the dependency graph buys beyond determinism, and it is why the
graph is worth having even for authors who never hit an ordering bug.

The prerequisite is connection-level, not seed-level. Concurrency needs a
connection per worker, which is what `IMigrationConnectionFactory` and
`WithDataSource` provide — landed for 9.0.0 and documented in
[`ConnectionManagement.md`](ConnectionManagement.md). Two details from that
design matter directly here: a factory is asked for a connection *once per
processor*, not once per command, which is exactly the granularity a worker
needs; and `ownsConnection: false` exists for connections the application
retains, which a seed scheduler must not close.

Transaction semantics follow from the facet rather than needing a new decision.
N connections means N transactions, so a whole-seed-set transaction and
concurrency are mutually exclusive; but seeds carrying `onChange` or `always`
are by construction re-appliable, which makes per-seed transactions the honest
default, and `MaintenanceAttribute` already establishes per-item
`TransactionBehavior` as a precedent to follow.

Two consequences worth writing down now, because both are cheap to design in and
expensive to retrofit:

- **`--full-refresh` walks the graph in reverse.** Truncating in insertion order
  hits foreign keys immediately; the reverse topological order is the correct
  teardown order, and it is the same graph. Parallel truncation across
  FK-related tables without it is a deadlock generator.
- **A seed that opts out of concurrency is a per-seed fact**, not a global
  switch — the same shape as `TransactionBehavior`.

dbt is a useful precedent for the schedule but a weak one for the transaction
question, since it loads into warehouses where each seed is an independent bulk
load rather than a participant in a migration transaction.

### `--tasks <N>`: the width knob

Concurrency is the default; the knob bounds it. `--tasks` rather than dbt's
`--threads`, because with async-all-the-way in 10.0.0 the unit of concurrency is
a task, not a thread — and the case that proves the distinction is the REPL,
where WebAssembly gives one thread and any number of pending tasks. A flag named
`threads` would be describing something that isn't there.

- `--tasks 0` (default) — the scheduler decides.
- `--tasks 1` — strictly sequential.
- `--tasks N` — at most N concurrent seeds.

The schedule is the work/span model over the dependency DAG: the toposort's
tiers are the spans, every seed in a tier is a unit of available parallelism,
and a work-stealing deque keeps workers fed as tiers open up unevenly. The graph
authors already write for correctness is the same graph the scheduler consumes,
which is the payoff for having made dependencies explicit rather than an `int`.

**What "the scheduler decides" should decide from — not core count.** Work
stealing is a CPU-parallelism model and the intuition it carries with it is
`Environment.ProcessorCount`; that is the wrong number here. Seeding is I/O
bound against a shared external resource, so the binding constraint is
connections and what the server will tolerate, not local cores. Concretely, the
default should derive from the connection pool's `Max Pool Size` (100 on SQL
Server by default) with a conservative cap, never from processor count. The span
of a seed DAG reinforces this: lookup tables are mostly independent roots, so
the critical path is short and available parallelism is high — the limit will
essentially always be the pool, not the graph.

**The hosting context can lower it, and knows to.** `FluentMigrator.Repl` has a
single in-browser database and cooperative scheduling on the UI thread, so its
effective ceiling is 1 regardless of what the DAG allows. That is a per-context
default rather than something the user should have to know, and the host
manifest already records which contexts a host offers.

**`--tasks 1` is a debugging contract, not just a fallback.** It must reproduce
exactly the documented deterministic order — module index, then tier, then
`TierOrder`, then type name — so "run it sequentially and see" is a reliable way
to reproduce a failure seen under concurrency.

**Report deterministically even when executing concurrently.** Interleaved
per-seed output turns a parallel run into an unreadable log. Buffer per seed and
emit in canonical order once each completes its tier, the way parallel test
runners do; concurrency should change the wall clock, not the transcript.

**Failure semantics: cancel unstarted, drain in-flight, report all.** With
per-seed transactions a failure does not corrupt its neighbours, so the useful
behaviour is to stop scheduling new work, let running seeds finish, and report
every failure rather than only the first — an author fixing seed data wants the
whole list.

`--tasks` is an ordinary `MigrationArgument` on `SeedCommand` (`int?`, default
`0`, with a `Validate` rejecting negatives), which means the Aspire dashboard
gets a numeric prompt and the MCP tool gets an integer schema property with no
per-consumer work — the argument-metadata claim in the Host ADR, doing its job.

**Seeds need an execution facet, and today's pivots omit one.** The seed pivots
declare `Stage` but no `Execution`, so the manifest carries none. That is a gap,
not a neutral default: test-data seeding is `always`, while lookup/reference
tables — the enum case — are `onChange`, re-applied when the checksum moves.
`onChange` for seed data is arguably the single most useful thing the `checksum`
field buys, and it should be the default for `seed-data` with a per-item
override.

### Layout: what belongs in the path, what belongs in metadata

A C# seed can carry its stage in an attribute. A CSV cannot, so the stage has to
come from somewhere — and there is a principled line here, worth stating because
it decides several future questions at once:

> The path expresses **classification** — one value per file, hierarchical.
> Metadata expresses **relations** — many values, cross-cutting.

By that rule `Seed/<Stage>/Addresses.csv` is fine. It is one value per file, and
it is a *declared* pivot rather than a revival of the v0.1 directory inference
this design deleted — you would declare one pivot per stage, or ship it as a
convention pack (`fluentmigrator-staged`) so projects that want a flat `Seed/`
keep it. Path supplies the bulk default and per-item metadata overrides it,
exactly the arrangement `ContentType=Embedded|External` already uses for
migration scripts.

By the same rule, dependencies must **not** be path-encoded. A layout like
`Seed/<Stage>/Addresses/Dependencies/ZipCodes.csv` expresses a graph as a tree,
and the two are not the same shape: the moment a second seed also depends on
`ZipCodes.csv` you need the file in two places, or a link, and the manifest's
duplicate-identity check (`FMSDK001`) is right to complain. Dependencies are
item metadata:

```xml
<SeedData Update="Seed/AfterAll/Addresses.csv" DependsOn="ZipCodes" />
```

with the attribute playing the same role for C# seeds. That is also why the
`AdditionalFiles` finding above matters — a generator reading `DependsOn` off a
CSV needs the project body's `Update` to reach it, which it now does.

The one case this does not *obviously* cover is a lookup table shared across
several module projects, where the dependency has no type to point at and no
file inside this project. That is the module-qualified `DependsOn="Core:ZipCodes"`
form under *Ordering* above — same metadata, resolved by the host against the
module manifests rather than by the compiler.

### Native AOT

Three distinct reflection hazards, each with a compile-time answer:

**Discovery.** `IEnumerable<ISeed>` from DI requires the concrete types to be
registered. `WithMigrationsIn(assembly)` is `[RequiresUnreferencedCode]`; the
AOT-safe seam added in 9.0.0 is `ITypeSource`/`WithTypes(…)`. Seeds must go
through it. The SDK's generator already knows every seed type at compile time —
the `Seed/**/*.cs` pivot told it — so it can emit the registration:
`.WithGeneratedSeeds()`. No `Assembly.GetTypes()`, which is the same conclusion,
for the same reason, that the Host ADR reaches for command discovery.

**CSV seeds.** dbt-style CSV lookup tables become a generated `[Seed]` class per
file, emitting literal `Insert.IntoTable(…).Row(…)` calls. The CSV is already an
`AdditionalFile` carrying `ObjectType`/`Stage`, so the generator has everything
it needs. Runtime CSV parsing is *not* itself an AOT problem, so this stays a
per-file choice — `SeedLoading=Generated|Runtime` metadata, the same idiom as
`ContentType=Embedded|External` on migration scripts — because a large seed file
is better embedded than turned into a million lines of C#.

**The enum + `[Display]` case.** Reading `[Display(Name = …)]` off enum members
with `GetCustomAttribute` is the genuinely trim-unsafe part: attributes can be
trimmed away even when the enum itself is rooted. The compile-time equivalent is
a generator attribute:

```csharp
[SeedFromEnum(typeof(OrderStatus), Table = "order_statuses")]
public sealed partial class OrderStatusSeed;
```

The generator reads the enum's members and their `[Display]` values from the
*compilation* — where attributes always exist — and emits literal rows. No
runtime reflection, and as a bonus the resulting values are declared state the
manifest can checksum, so a renamed enum member shows up as a reviewable diff
rather than as silent drift.

**Getting the enum into the compilation: reference it, or link it.** A normal
assembly reference is enough — a generator reads attributes off referenced
metadata as happily as off source — and it is the right default when the
migrations project may depend on the domain assembly. When it may not, and the
usual reason is wanting migrations to stand alone, `<Compile Include="…/OrderStatus.cs" Link="…" />`
puts the source in this compilation instead. That normally risks a duplicated
type in two assemblies, but it is safe *here* on one condition, which the
generator should enforce: the generated seed emits literal rows and must not
expose the enum type in its own public surface. Nothing then depends on the two
copies being the same type.

**Checksum the extracted data, not the file.** This is the wrinkle in combining
generated seeds with the `onChange` facet. The manifest checksums file bytes, so
a linked enum's checksum moves when a comment or reformat moves — and a seed
that re-applies because someone fixed a typo in a doc comment is exactly the
noise `onChange` exists to avoid. Generated seeds therefore need the generator to
emit a digest over the *extracted rows* — member name, value, `[Display]` text —
which the manifest records in place of the source checksum. This is also what
makes the enum case genuinely incremental rather than approximately so.

### CSV data files and git line-ending conversion

A CSV seed or migration data file holds row values, and FluentMigrator never
converts line breaks in data ([`GeneratorLineEnding.md`](GeneratorLineEnding.md),
§3). So a value is only as deterministic as the file's bytes, and git changes
those bytes. With `text` or `text=auto` in `.gitattributes`, or with no
attribute and `core.autocrlf=true`, which Git for Windows sets when it installs,
git rewrites every line break in the file on checkout, including the ones inside
quoted fields. A multi-line value then stores `\r\n` from a Windows checkout and
`\n` from a Linux one.

**The checksum doesn't catch it.** The manifest hashes a file after replacing
CRLF with LF, so both checkouts get the same checksum, agree that an `onChange`
seed hasn't changed, and store different values. That normalization is right for
SQL objects and wrong for the values in a CSV. For the same reason, the digest
over extracted rows (above) keeps the line breaks inside values as they are.

**`FMSDK109` warns when git would convert a CSV the SDK loads as data.**

- **Which files:** the CSV items of the data and seed pivots
  (`Migrations/Data/**/*.csv`, `Seed/**/*.csv`), not every CSV in the
  repository.
- **How:** one `git check-attr text eol --stdin` call with all their paths. Git
  resolves its own precedence: per-directory `.gitattributes`,
  `.git/info/attributes`, `core.attributesFile` and macros such as `binary`.
- **When:** a file's `text` is `set`, `auto` or `unspecified`, and its `eol` is
  `unspecified`. An unspecified `text` warns whatever this machine's
  `core.autocrlf` is, because the conversion depends on every contributor's
  setting. A Linux CI agent has to warn too, or only Windows developers would
  see it.
- **Silent:** `-text` (or `binary`) keeps the committed bytes, and `eol=lf` or
  `eol=crlf` gives every checkout the same bytes. The message still recommends
  `-text`, because `eol` turns CRLF inside quoted fields into LF when the file
  is committed.
- **The message** is one warning per project, with the number of files and the
  first few paths, and the line to add:

  ```
  *.csv -text
  ```

  It also says that a file already checked out keeps its old bytes until it's
  checked out again, so `git status` may show it as modified on Windows.
- **Skipped**, without a message, when no `.git` directory or file (a worktree
  or a submodule) is above the project, or `git` isn't on the `PATH`. Unlike
  `FMSDK105`, which reports a failed `git status` because the user turned that
  check on, this check is on by default, and a build without git, such as a
  container build that excludes `.git`, isn't a mistake.
- **Replaceable,** like provenance: the git check is one target in
  `CheckSourceModelLineEndingsDependsOn`, so another VCS can replace it.

It's an `FMSDK1xx` warning, so `TreatSourceModelWarningsAsErrors` promotes it,
and `NoWarn` hides it. `SourceModelCheckLineEndings=false` skips the `git` call
as well.

Alternatives considered:

- **Reading `.gitattributes` in the task.** Rejected. It misses the most common
  case, a repository with no `.gitattributes` and a Windows contributor with
  `core.autocrlf=true`. It would also have to reimplement git's precedence across
  four sources, and macros.
- **Normalizing line endings in the generated seed, or in the digest.**
  Rejected. The stored values would still differ between checkouts, and the
  checksum would hide it.
- **Every `*.csv` in the repository.** Rejected. A CSV the SDK doesn't load
  isn't its business, and a warning about one would be noise.

## Lock file

The manifest plays the `project.deps.json` role: a build output describing what
was resolved. What is missing is the `packages.lock.json` role — a *committed*
baseline that a build can be held to. Both should exist, with distinct names and
distinct lifecycles:

| Artifact | Analogue | Location | Committed |
|---|---|---|---|
| `$(MSBuildProjectName).sourcemodel.json` | `project.deps.json` | `bin/` | no |
| `$(MSBuildProjectName).sourcemodel.lock.json` | `packages.lock.json` | next to the project | yes |

NuGet's knobs map across directly, which is the point — the UX is already
understood:

| NuGet | Here |
|---|---|
| `RestorePackagesWithLockFile` | `GenerateSourceModelLockFile` |
| `RestoreLockedMode` (CI: fail if the lock would change) | `SourceModelLockedMode` |
| `--force-evaluate` | `-t:RewriteSourceModelLock` |

This resolves what was the third open question — "commit the manifest or not?"
— as *both, with different jobs*. It also supplies the missing half of the Host
ADR's *Schema versioning, applied* section, which calls for "compare current
against a stored baseline, fail on incompatible removal" applied to the JSON
manifest as a CI gate: the lock file is that stored baseline. And it is where
`onChange` semantics become reviewable — a changed view checksum appears in a
pull request diff instead of only at deploy time.

### Why not commit the manifest itself

Considered and rejected during review of PR #2325: pointing
`SourceModelManifestFileName` into the source tree and committing the build
output. An adversarial review reproduced each of these:

- **A wrong committed manifest is never repaired.** The manifest target's
  up-to-date check asks whether its output is newer than its inputs. Any edit to
  the output, including a hand-resolved merge conflict, makes it the newest
  file, so the build skips and the wrong facets survive (and flow into
  `host.json`).
- **Several writers, one file.** Debug and Release, or several target
  frameworks, each keep their own stamp in `obj/` but write the same file. Add
  a view, build Debug, delete it, build Release: Release is "up to date" and
  the file keeps the deleted view. With a framework-conditional item, the
  committed content depended on which framework built last.
- **CI repairs drift silently.** A fresh clone has no stamp, so CI regenerates
  the file and passes, unless a separate `git diff --exit-code` step exists.
- **Line endings.** Under `core.autocrlf`, the byte comparison saw every
  checkout as a change and rewrote the file, leaving it permanently modified in
  `git status`.
- **The only spelling was `../../../`**, whose depth depends on runtime
  identifiers, artifacts output and `AppendTargetFrameworkToOutputPath`.

These are inherent to an incremental build output that lives in the source
tree. So the manifest stays a file name in `obj/` and `bin/` (a path in
`SourceModelManifestFileName` is `FMSDK003`), and the committed copy is the
lock file, built to the opposite rules.

### Requirements (implemented in PR #2325)

- **No up-to-date check.** The lock is compared with the build's manifest on
  every build, by content. A hand edit or a mis-merge is corrected, or
  reported in locked mode.
- **Line-ending-insensitive.** Both sides are compared without CRLF or a BOM;
  an equal lock is never rewritten, so a CRLF checkout stays clean. The lock is
  written with LF, and `*.sourcemodel.lock.json text eol=lf` is the
  recommended `.gitattributes` line.
- **One writer per project.** With one target framework, the build itself;
  with several, the outer build, after requiring every framework's manifest to
  be identical (`FMSDK005`). The lock has no meaning if its content depends on
  build order.
- **Locked mode never writes.** `SourceModelLockedMode=true` turns a missing or
  different lock into `FMSDK004`, naming the added, removed and changed objects.
  `-t:RewriteSourceModelLock` is the only writer in that mode.
- **Never a build output.** The lock is not in `FileWrites`, so `dotnet clean`
  never deletes a committed file.
- **A dedicated path property**, `SourceModelLockFilePath`, defaulting to next
  to the project, instead of path tricks in a file-name property.

## Provenance

The manifest says what the database model is. A consumer that receives one, a
host build or a deployment pipeline, also needs to know where that claim came
from, and that nothing changed it since. So the build writes a second file
beside the manifest, `$(MSBuildProjectName).sourcemodel.provenance.json`, and
keeps the two separate: the manifest stays a pure description of the model,
comparable across machines and committed as the lock file, while the provenance
describes one production of it.

| Artifact | Answers | Location | Committed |
|---|---|---|---|
| `.sourcemodel.json` | what the model is | `obj/`, `bin/` | no |
| `.sourcemodel.lock.json` | what the model is expected to be | next to the project | yes |
| `.sourcemodel.provenance.json` | how this manifest was produced | `obj/`, `bin/` | no |

### Requirements (implemented in PR #2325)

- **It binds to the manifest by hash.** The provenance records the manifest's
  SHA-256. A manifest without its provenance, or with another hash, is not
  accepted: the Host SDK reports `FMSDK211`/`FMSDK212` (warnings by default,
  errors with `RequireSourceModelProvenance`) and records each module manifest's
  hash in `host.json`, so the chain of hashes runs from the host manifest down.
- **A standard format by default.** An in-toto Statement v1 with a SLSA
  Provenance v1 predicate, so supply-chain tooling can read it and sign it
  (signing is left to that tooling). A flat `simple` format carries the same
  facts for readers who don't want the envelope.
- **Deterministic.** No timestamps, machine names or absolute paths. The same
  commit, inputs and global properties give the same bytes. That is what makes
  verification a byte comparison rather than a parser, and it keeps the file
  from churning on every build.
- **"How it was generated" is the global properties.** MSBuild doesn't expose
  the command line, but the global properties are the `-p:` values plus what a
  parent build passed down. Build-host noise and absolute paths are left out.
- **Source control without a git process.** The commit and branch come from the
  .NET SDK's SourceLink data. Checking the working tree runs `git status`, so it
  is opt-in (`SourceModelProvenanceCheckWorkingTree`). Other VCSs plug in by
  replacing the targets in `CollectSourceModelProvenanceSourceDependsOn`.
- **No up-to-date check.** A new commit changes the provenance without changing
  any manifest input, so it is regenerated on every build (one hash) and written
  only when its content changes.
- **Verifiable.** `-t:VerifySourceModel` checks a manifest and its provenance
  against a checkout: the recorded hash (`FMSDK007`), then regenerating both
  from the checkout and comparing bytes (`FMSDK008`, `FMSDK009`). It doesn't
  build, so it never overwrites what it checks.
