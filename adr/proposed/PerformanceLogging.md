# ADR: Independent performance logging scopes

## Status

Proposed for [#1667](https://github.com/fluentmigrator/fluentmigrator/issues/1667), following the maintainer's request for an `IDisposable PerformanceLogger`.

## Context

The runner times migrations and expressions with the same `IStopWatch`. Timing an expression restarts the migration's measurement, so the final duration only includes the last expression.

## Decision

Use an internal `PerformanceLogger` that owns a stopwatch per expression and reports its duration through a callback on disposal. Ordinary expressions report to the logger; insert expressions capture the duration for aggregation after successful execution. Keep the injected `IStopWatch` for the enclosing migration measurement.

Changing `StopWatch` to support nested measurements would keep the shared state and would not implement the requested disposable abstraction. No public interface, constructor or service registration needs to change.

## Consequences

Each expression allocates a scope and a stopwatch. Failed ordinary expressions also log their duration when the scope unwinds, without announcing migration success. Failed inserts are excluded from aggregate totals. Existing wall-clock behavior and custom migration-total stopwatch injection remain; expression timing now uses the scope's own stopwatch.
