# FluentMigrator Documentation Website

This directory contains the VitePress documentation website for FluentMigrator.

## Development

### Prerequisites

- Node.js 20+
- npm

### Setup

```bash
cd docs-website
npm install
```

### Development Server

```bash
npm run docs:dev
```

The site will be available at `http://localhost:5173`

### Build

```bash
npm run docs:build
```

The built site will be in `.vitepress/dist/`

### Preview Built Site

```bash
npm run docs:preview
```

### Dependency overrides

VitePress 1.x depends on Vite 5, which (together with its bundled esbuild) has known
security advisories that are only fixed in Vite 6.4.6+. `package.json` therefore uses an
npm `overrides` entry to force a patched Vite 6 release. Remove the override once
VitePress ships a stable release that depends on a patched Vite on its own.

### C# examples

Examples that are complete migrations belong in `examples/`, a C# project that the solution compiles. Put the part to
show in a region, and repeat its name after `#endregion`, or VitePress shows the whole file:

```csharp
namespace DocsExamples.WithConnection.Validation;

#region Validation
using FluentMigrator;

// ...
#endregion Validation
```

Show it on a page with:

```md
<<< @/examples/with-connection/Validation.cs#Validation
```

- Put an empty line or a heading before it. Directly after text, VitePress shows the line itself.
- Use one file and one namespace per example. The `using` lines belong in the region, unless the
  example shows only part of a migration.
- Put a SQL script that an example runs next to it, and show the whole file:
  `<<< @/examples/execute-sql/Scripts/CreateTenantSchema.sql`.
- If the example runs on SQL Server or PostgreSQL, add a test like those in
  `test/FluentMigrator.Tests/Integration/Documentation`. It should migrate up and down, and check the rows that were
  there before.
- Once a page shows an example this way, each C# block left in its Markdown needs a comment on the line before it that
  says why it isn't compiled: `<!-- no-compile: shortened -->`. Readers don't see the comment.

`dotnet test --filter TestCategory=Documentation` checks these rules and runs the examples.

## Contributing

To contribute to the documentation:

1. Make your changes to the markdown files
2. Test locally with `npm run docs:dev`
3. Build to verify: `npm run docs:build`
4. Submit your changes
