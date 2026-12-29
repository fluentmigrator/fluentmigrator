# Token substitution matrix - Postgres

See `TokenSubstitutionMatrix.md` for what each column means.

### Postgres(ForceQuote=True)

- generator: `Postgres18_0Generator`
- generator.Quoter: `PostgresQuoter`
- processor.Quoter: `PostgresQuoter`

| value | `$(x)` | `$[x]` w/ quoter | QuoteValue (DML) |
|---|---|---|---|
| null | *(empty)* | `NULL` | `NULL` |
| DBNull | *(empty)* | `NULL` | `NULL` |
| string | `O'Brien` | `'O''Brien'` | `'O''Brien'` |
| NonUnicodeString | `ansi` | `'ansi'` | `'ansi'` |
| char | `x` | `'x'` | `'x'` |
| bool | `True` | `true` | `true` |
| Guid | `11111111-2222-3333-4444-555555555555` | `'11111111-2222-3333-4444-555555555555'` | `'11111111-2222-3333-4444-555555555555'` |
| DateTime | `07/28/2026 13:45:06` | `'2026-07-28T13:45:06'` | `'2026-07-28T13:45:06'` |
| DateTimeOffset | `07/28/2026 13:45:06 -04:00` | `'2026-07-28T13:45:06-04:00'` | `'2026-07-28T13:45:06-04:00'` |
| double | `1234.5678` | `1234.5678` | `1234.5678` |
| float | `1234.5` | `1234.5` | `1234.5` |
| decimal | `1234.5678` | `1234.5678` | `1234.5678` |
| int | `-1234` | `-1234` | `-1234` |
| long | `-1234` | `-1234` | `-1234` |
| short | `-12` | `-12` | `-12` |
| byte | `7` | `7` | `7` |
| sbyte | `-5` | `-5` | `-5` |
| uint | `4000000000` | `4000000000` | `4000000000` |
| ulong | `18000000000000000000` | `18000000000000000000` | `18000000000000000000` |
| ushort | `65000` | `65000` | `65000` |
| SystemMethods | `CurrentDateTime` | `now()` | `now()` |
| Enum | `Tuesday` | `'Tuesday'` | `'Tuesday'` |
| byte[] | `System.Byte[]` | `E'\\xDEAD'` | `E'\\xDEAD'` |
| TimeSpan | `01:02:03` | `'01:02:03'` | `'01:02:03'` |
| RawSql | `CURRENT_TIMESTAMP` | `CURRENT_TIMESTAMP` | `CURRENT_TIMESTAMP` |
| RawSql+backslash | `c REGEXP '\d+'` | `c REGEXP '\d+'` | `c REGEXP '\d+'` |
| RawSql+quote | `name = 'O''Brien'` | `name = 'O''Brien'` | `name = 'O''Brien'` |

### Postgres92(ForceQuote=True)

- generator: `Postgres92Generator`
- generator.Quoter: `PostgresQuoter`
- processor.Quoter: `PostgresQuoter`

| value | `$(x)` | `$[x]` w/ quoter | QuoteValue (DML) |
|---|---|---|---|
| null | *(empty)* | `NULL` | `NULL` |
| DBNull | *(empty)* | `NULL` | `NULL` |
| string | `O'Brien` | `'O''Brien'` | `'O''Brien'` |
| NonUnicodeString | `ansi` | `'ansi'` | `'ansi'` |
| char | `x` | `'x'` | `'x'` |
| bool | `True` | `true` | `true` |
| Guid | `11111111-2222-3333-4444-555555555555` | `'11111111-2222-3333-4444-555555555555'` | `'11111111-2222-3333-4444-555555555555'` |
| DateTime | `07/28/2026 13:45:06` | `'2026-07-28T13:45:06'` | `'2026-07-28T13:45:06'` |
| DateTimeOffset | `07/28/2026 13:45:06 -04:00` | `'2026-07-28T13:45:06-04:00'` | `'2026-07-28T13:45:06-04:00'` |
| double | `1234.5678` | `1234.5678` | `1234.5678` |
| float | `1234.5` | `1234.5` | `1234.5` |
| decimal | `1234.5678` | `1234.5678` | `1234.5678` |
| int | `-1234` | `-1234` | `-1234` |
| long | `-1234` | `-1234` | `-1234` |
| short | `-12` | `-12` | `-12` |
| byte | `7` | `7` | `7` |
| sbyte | `-5` | `-5` | `-5` |
| uint | `4000000000` | `4000000000` | `4000000000` |
| ulong | `18000000000000000000` | `18000000000000000000` | `18000000000000000000` |
| ushort | `65000` | `65000` | `65000` |
| SystemMethods | `CurrentDateTime` | `now()` | `now()` |
| Enum | `Tuesday` | `'Tuesday'` | `'Tuesday'` |
| byte[] | `System.Byte[]` | `E'\\xDEAD'` | `E'\\xDEAD'` |
| TimeSpan | `01:02:03` | `'01:02:03'` | `'01:02:03'` |
| RawSql | `CURRENT_TIMESTAMP` | `CURRENT_TIMESTAMP` | `CURRENT_TIMESTAMP` |
| RawSql+backslash | `c REGEXP '\d+'` | `c REGEXP '\d+'` | `c REGEXP '\d+'` |
| RawSql+quote | `name = 'O''Brien'` | `name = 'O''Brien'` | `name = 'O''Brien'` |

### Postgres10_0(ForceQuote=True)

- generator: `Postgres10_0Generator`
- generator.Quoter: `PostgresQuoter`
- processor.Quoter: `PostgresQuoter`

| value | `$(x)` | `$[x]` w/ quoter | QuoteValue (DML) |
|---|---|---|---|
| null | *(empty)* | `NULL` | `NULL` |
| DBNull | *(empty)* | `NULL` | `NULL` |
| string | `O'Brien` | `'O''Brien'` | `'O''Brien'` |
| NonUnicodeString | `ansi` | `'ansi'` | `'ansi'` |
| char | `x` | `'x'` | `'x'` |
| bool | `True` | `true` | `true` |
| Guid | `11111111-2222-3333-4444-555555555555` | `'11111111-2222-3333-4444-555555555555'` | `'11111111-2222-3333-4444-555555555555'` |
| DateTime | `07/28/2026 13:45:06` | `'2026-07-28T13:45:06'` | `'2026-07-28T13:45:06'` |
| DateTimeOffset | `07/28/2026 13:45:06 -04:00` | `'2026-07-28T13:45:06-04:00'` | `'2026-07-28T13:45:06-04:00'` |
| double | `1234.5678` | `1234.5678` | `1234.5678` |
| float | `1234.5` | `1234.5` | `1234.5` |
| decimal | `1234.5678` | `1234.5678` | `1234.5678` |
| int | `-1234` | `-1234` | `-1234` |
| long | `-1234` | `-1234` | `-1234` |
| short | `-12` | `-12` | `-12` |
| byte | `7` | `7` | `7` |
| sbyte | `-5` | `-5` | `-5` |
| uint | `4000000000` | `4000000000` | `4000000000` |
| ulong | `18000000000000000000` | `18000000000000000000` | `18000000000000000000` |
| ushort | `65000` | `65000` | `65000` |
| SystemMethods | `CurrentDateTime` | `now()` | `now()` |
| Enum | `Tuesday` | `'Tuesday'` | `'Tuesday'` |
| byte[] | `System.Byte[]` | `E'\\xDEAD'` | `E'\\xDEAD'` |
| TimeSpan | `01:02:03` | `'01:02:03'` | `'01:02:03'` |
| RawSql | `CURRENT_TIMESTAMP` | `CURRENT_TIMESTAMP` | `CURRENT_TIMESTAMP` |
| RawSql+backslash | `c REGEXP '\d+'` | `c REGEXP '\d+'` | `c REGEXP '\d+'` |
| RawSql+quote | `name = 'O''Brien'` | `name = 'O''Brien'` | `name = 'O''Brien'` |

### Postgres11_0(ForceQuote=True)

- generator: `Postgres11_0Generator`
- generator.Quoter: `PostgresQuoter`
- processor.Quoter: `PostgresQuoter`

| value | `$(x)` | `$[x]` w/ quoter | QuoteValue (DML) |
|---|---|---|---|
| null | *(empty)* | `NULL` | `NULL` |
| DBNull | *(empty)* | `NULL` | `NULL` |
| string | `O'Brien` | `'O''Brien'` | `'O''Brien'` |
| NonUnicodeString | `ansi` | `'ansi'` | `'ansi'` |
| char | `x` | `'x'` | `'x'` |
| bool | `True` | `true` | `true` |
| Guid | `11111111-2222-3333-4444-555555555555` | `'11111111-2222-3333-4444-555555555555'` | `'11111111-2222-3333-4444-555555555555'` |
| DateTime | `07/28/2026 13:45:06` | `'2026-07-28T13:45:06'` | `'2026-07-28T13:45:06'` |
| DateTimeOffset | `07/28/2026 13:45:06 -04:00` | `'2026-07-28T13:45:06-04:00'` | `'2026-07-28T13:45:06-04:00'` |
| double | `1234.5678` | `1234.5678` | `1234.5678` |
| float | `1234.5` | `1234.5` | `1234.5` |
| decimal | `1234.5678` | `1234.5678` | `1234.5678` |
| int | `-1234` | `-1234` | `-1234` |
| long | `-1234` | `-1234` | `-1234` |
| short | `-12` | `-12` | `-12` |
| byte | `7` | `7` | `7` |
| sbyte | `-5` | `-5` | `-5` |
| uint | `4000000000` | `4000000000` | `4000000000` |
| ulong | `18000000000000000000` | `18000000000000000000` | `18000000000000000000` |
| ushort | `65000` | `65000` | `65000` |
| SystemMethods | `CurrentDateTime` | `now()` | `now()` |
| Enum | `Tuesday` | `'Tuesday'` | `'Tuesday'` |
| byte[] | `System.Byte[]` | `E'\\xDEAD'` | `E'\\xDEAD'` |
| TimeSpan | `01:02:03` | `'01:02:03'` | `'01:02:03'` |
| RawSql | `CURRENT_TIMESTAMP` | `CURRENT_TIMESTAMP` | `CURRENT_TIMESTAMP` |
| RawSql+backslash | `c REGEXP '\d+'` | `c REGEXP '\d+'` | `c REGEXP '\d+'` |
| RawSql+quote | `name = 'O''Brien'` | `name = 'O''Brien'` | `name = 'O''Brien'` |

### Postgres15_0(ForceQuote=True)

- generator: `Postgres15_0Generator`
- generator.Quoter: `PostgresQuoter`
- processor.Quoter: `PostgresQuoter`

| value | `$(x)` | `$[x]` w/ quoter | QuoteValue (DML) |
|---|---|---|---|
| null | *(empty)* | `NULL` | `NULL` |
| DBNull | *(empty)* | `NULL` | `NULL` |
| string | `O'Brien` | `'O''Brien'` | `'O''Brien'` |
| NonUnicodeString | `ansi` | `'ansi'` | `'ansi'` |
| char | `x` | `'x'` | `'x'` |
| bool | `True` | `true` | `true` |
| Guid | `11111111-2222-3333-4444-555555555555` | `'11111111-2222-3333-4444-555555555555'` | `'11111111-2222-3333-4444-555555555555'` |
| DateTime | `07/28/2026 13:45:06` | `'2026-07-28T13:45:06'` | `'2026-07-28T13:45:06'` |
| DateTimeOffset | `07/28/2026 13:45:06 -04:00` | `'2026-07-28T13:45:06-04:00'` | `'2026-07-28T13:45:06-04:00'` |
| double | `1234.5678` | `1234.5678` | `1234.5678` |
| float | `1234.5` | `1234.5` | `1234.5` |
| decimal | `1234.5678` | `1234.5678` | `1234.5678` |
| int | `-1234` | `-1234` | `-1234` |
| long | `-1234` | `-1234` | `-1234` |
| short | `-12` | `-12` | `-12` |
| byte | `7` | `7` | `7` |
| sbyte | `-5` | `-5` | `-5` |
| uint | `4000000000` | `4000000000` | `4000000000` |
| ulong | `18000000000000000000` | `18000000000000000000` | `18000000000000000000` |
| ushort | `65000` | `65000` | `65000` |
| SystemMethods | `CurrentDateTime` | `now()` | `now()` |
| Enum | `Tuesday` | `'Tuesday'` | `'Tuesday'` |
| byte[] | `System.Byte[]` | `E'\\xDEAD'` | `E'\\xDEAD'` |
| TimeSpan | `01:02:03` | `'01:02:03'` | `'01:02:03'` |
| RawSql | `CURRENT_TIMESTAMP` | `CURRENT_TIMESTAMP` | `CURRENT_TIMESTAMP` |
| RawSql+backslash | `c REGEXP '\d+'` | `c REGEXP '\d+'` | `c REGEXP '\d+'` |
| RawSql+quote | `name = 'O''Brien'` | `name = 'O''Brien'` | `name = 'O''Brien'` |

### Postgres18_0(ForceQuote=True)

- generator: `Postgres18_0Generator`
- generator.Quoter: `PostgresQuoter`
- processor.Quoter: `PostgresQuoter`

| value | `$(x)` | `$[x]` w/ quoter | QuoteValue (DML) |
|---|---|---|---|
| null | *(empty)* | `NULL` | `NULL` |
| DBNull | *(empty)* | `NULL` | `NULL` |
| string | `O'Brien` | `'O''Brien'` | `'O''Brien'` |
| NonUnicodeString | `ansi` | `'ansi'` | `'ansi'` |
| char | `x` | `'x'` | `'x'` |
| bool | `True` | `true` | `true` |
| Guid | `11111111-2222-3333-4444-555555555555` | `'11111111-2222-3333-4444-555555555555'` | `'11111111-2222-3333-4444-555555555555'` |
| DateTime | `07/28/2026 13:45:06` | `'2026-07-28T13:45:06'` | `'2026-07-28T13:45:06'` |
| DateTimeOffset | `07/28/2026 13:45:06 -04:00` | `'2026-07-28T13:45:06-04:00'` | `'2026-07-28T13:45:06-04:00'` |
| double | `1234.5678` | `1234.5678` | `1234.5678` |
| float | `1234.5` | `1234.5` | `1234.5` |
| decimal | `1234.5678` | `1234.5678` | `1234.5678` |
| int | `-1234` | `-1234` | `-1234` |
| long | `-1234` | `-1234` | `-1234` |
| short | `-12` | `-12` | `-12` |
| byte | `7` | `7` | `7` |
| sbyte | `-5` | `-5` | `-5` |
| uint | `4000000000` | `4000000000` | `4000000000` |
| ulong | `18000000000000000000` | `18000000000000000000` | `18000000000000000000` |
| ushort | `65000` | `65000` | `65000` |
| SystemMethods | `CurrentDateTime` | `now()` | `now()` |
| Enum | `Tuesday` | `'Tuesday'` | `'Tuesday'` |
| byte[] | `System.Byte[]` | `E'\\xDEAD'` | `E'\\xDEAD'` |
| TimeSpan | `01:02:03` | `'01:02:03'` | `'01:02:03'` |
| RawSql | `CURRENT_TIMESTAMP` | `CURRENT_TIMESTAMP` | `CURRENT_TIMESTAMP` |
| RawSql+backslash | `c REGEXP '\d+'` | `c REGEXP '\d+'` | `c REGEXP '\d+'` |
| RawSql+quote | `name = 'O''Brien'` | `name = 'O''Brien'` | `name = 'O''Brien'` |

### Postgres(ForceQuote=False)

- generator: `Postgres18_0Generator`
- generator.Quoter: `PostgresQuoter`
- processor.Quoter: `PostgresQuoter`

| value | `$(x)` | `$[x]` w/ quoter | QuoteValue (DML) |
|---|---|---|---|
| null | *(empty)* | `NULL` | `NULL` |
| DBNull | *(empty)* | `NULL` | `NULL` |
| string | `O'Brien` | `'O''Brien'` | `'O''Brien'` |
| NonUnicodeString | `ansi` | `'ansi'` | `'ansi'` |
| char | `x` | `'x'` | `'x'` |
| bool | `True` | `true` | `true` |
| Guid | `11111111-2222-3333-4444-555555555555` | `'11111111-2222-3333-4444-555555555555'` | `'11111111-2222-3333-4444-555555555555'` |
| DateTime | `07/28/2026 13:45:06` | `'2026-07-28T13:45:06'` | `'2026-07-28T13:45:06'` |
| DateTimeOffset | `07/28/2026 13:45:06 -04:00` | `'2026-07-28T13:45:06-04:00'` | `'2026-07-28T13:45:06-04:00'` |
| double | `1234.5678` | `1234.5678` | `1234.5678` |
| float | `1234.5` | `1234.5` | `1234.5` |
| decimal | `1234.5678` | `1234.5678` | `1234.5678` |
| int | `-1234` | `-1234` | `-1234` |
| long | `-1234` | `-1234` | `-1234` |
| short | `-12` | `-12` | `-12` |
| byte | `7` | `7` | `7` |
| sbyte | `-5` | `-5` | `-5` |
| uint | `4000000000` | `4000000000` | `4000000000` |
| ulong | `18000000000000000000` | `18000000000000000000` | `18000000000000000000` |
| ushort | `65000` | `65000` | `65000` |
| SystemMethods | `CurrentDateTime` | `now()` | `now()` |
| Enum | `Tuesday` | `'Tuesday'` | `'Tuesday'` |
| byte[] | `System.Byte[]` | `E'\\xDEAD'` | `E'\\xDEAD'` |
| TimeSpan | `01:02:03` | `'01:02:03'` | `'01:02:03'` |
| RawSql | `CURRENT_TIMESTAMP` | `CURRENT_TIMESTAMP` | `CURRENT_TIMESTAMP` |
| RawSql+backslash | `c REGEXP '\d+'` | `c REGEXP '\d+'` | `c REGEXP '\d+'` |
| RawSql+quote | `name = 'O''Brien'` | `name = 'O''Brien'` | `name = 'O''Brien'` |

### Postgres92(ForceQuote=False)

- generator: `Postgres92Generator`
- generator.Quoter: `PostgresQuoter`
- processor.Quoter: `PostgresQuoter`

| value | `$(x)` | `$[x]` w/ quoter | QuoteValue (DML) |
|---|---|---|---|
| null | *(empty)* | `NULL` | `NULL` |
| DBNull | *(empty)* | `NULL` | `NULL` |
| string | `O'Brien` | `'O''Brien'` | `'O''Brien'` |
| NonUnicodeString | `ansi` | `'ansi'` | `'ansi'` |
| char | `x` | `'x'` | `'x'` |
| bool | `True` | `true` | `true` |
| Guid | `11111111-2222-3333-4444-555555555555` | `'11111111-2222-3333-4444-555555555555'` | `'11111111-2222-3333-4444-555555555555'` |
| DateTime | `07/28/2026 13:45:06` | `'2026-07-28T13:45:06'` | `'2026-07-28T13:45:06'` |
| DateTimeOffset | `07/28/2026 13:45:06 -04:00` | `'2026-07-28T13:45:06-04:00'` | `'2026-07-28T13:45:06-04:00'` |
| double | `1234.5678` | `1234.5678` | `1234.5678` |
| float | `1234.5` | `1234.5` | `1234.5` |
| decimal | `1234.5678` | `1234.5678` | `1234.5678` |
| int | `-1234` | `-1234` | `-1234` |
| long | `-1234` | `-1234` | `-1234` |
| short | `-12` | `-12` | `-12` |
| byte | `7` | `7` | `7` |
| sbyte | `-5` | `-5` | `-5` |
| uint | `4000000000` | `4000000000` | `4000000000` |
| ulong | `18000000000000000000` | `18000000000000000000` | `18000000000000000000` |
| ushort | `65000` | `65000` | `65000` |
| SystemMethods | `CurrentDateTime` | `now()` | `now()` |
| Enum | `Tuesday` | `'Tuesday'` | `'Tuesday'` |
| byte[] | `System.Byte[]` | `E'\\xDEAD'` | `E'\\xDEAD'` |
| TimeSpan | `01:02:03` | `'01:02:03'` | `'01:02:03'` |
| RawSql | `CURRENT_TIMESTAMP` | `CURRENT_TIMESTAMP` | `CURRENT_TIMESTAMP` |
| RawSql+backslash | `c REGEXP '\d+'` | `c REGEXP '\d+'` | `c REGEXP '\d+'` |
| RawSql+quote | `name = 'O''Brien'` | `name = 'O''Brien'` | `name = 'O''Brien'` |

### Postgres10_0(ForceQuote=False)

- generator: `Postgres10_0Generator`
- generator.Quoter: `PostgresQuoter`
- processor.Quoter: `PostgresQuoter`

| value | `$(x)` | `$[x]` w/ quoter | QuoteValue (DML) |
|---|---|---|---|
| null | *(empty)* | `NULL` | `NULL` |
| DBNull | *(empty)* | `NULL` | `NULL` |
| string | `O'Brien` | `'O''Brien'` | `'O''Brien'` |
| NonUnicodeString | `ansi` | `'ansi'` | `'ansi'` |
| char | `x` | `'x'` | `'x'` |
| bool | `True` | `true` | `true` |
| Guid | `11111111-2222-3333-4444-555555555555` | `'11111111-2222-3333-4444-555555555555'` | `'11111111-2222-3333-4444-555555555555'` |
| DateTime | `07/28/2026 13:45:06` | `'2026-07-28T13:45:06'` | `'2026-07-28T13:45:06'` |
| DateTimeOffset | `07/28/2026 13:45:06 -04:00` | `'2026-07-28T13:45:06-04:00'` | `'2026-07-28T13:45:06-04:00'` |
| double | `1234.5678` | `1234.5678` | `1234.5678` |
| float | `1234.5` | `1234.5` | `1234.5` |
| decimal | `1234.5678` | `1234.5678` | `1234.5678` |
| int | `-1234` | `-1234` | `-1234` |
| long | `-1234` | `-1234` | `-1234` |
| short | `-12` | `-12` | `-12` |
| byte | `7` | `7` | `7` |
| sbyte | `-5` | `-5` | `-5` |
| uint | `4000000000` | `4000000000` | `4000000000` |
| ulong | `18000000000000000000` | `18000000000000000000` | `18000000000000000000` |
| ushort | `65000` | `65000` | `65000` |
| SystemMethods | `CurrentDateTime` | `now()` | `now()` |
| Enum | `Tuesday` | `'Tuesday'` | `'Tuesday'` |
| byte[] | `System.Byte[]` | `E'\\xDEAD'` | `E'\\xDEAD'` |
| TimeSpan | `01:02:03` | `'01:02:03'` | `'01:02:03'` |
| RawSql | `CURRENT_TIMESTAMP` | `CURRENT_TIMESTAMP` | `CURRENT_TIMESTAMP` |
| RawSql+backslash | `c REGEXP '\d+'` | `c REGEXP '\d+'` | `c REGEXP '\d+'` |
| RawSql+quote | `name = 'O''Brien'` | `name = 'O''Brien'` | `name = 'O''Brien'` |

### Postgres11_0(ForceQuote=False)

- generator: `Postgres11_0Generator`
- generator.Quoter: `PostgresQuoter`
- processor.Quoter: `PostgresQuoter`

| value | `$(x)` | `$[x]` w/ quoter | QuoteValue (DML) |
|---|---|---|---|
| null | *(empty)* | `NULL` | `NULL` |
| DBNull | *(empty)* | `NULL` | `NULL` |
| string | `O'Brien` | `'O''Brien'` | `'O''Brien'` |
| NonUnicodeString | `ansi` | `'ansi'` | `'ansi'` |
| char | `x` | `'x'` | `'x'` |
| bool | `True` | `true` | `true` |
| Guid | `11111111-2222-3333-4444-555555555555` | `'11111111-2222-3333-4444-555555555555'` | `'11111111-2222-3333-4444-555555555555'` |
| DateTime | `07/28/2026 13:45:06` | `'2026-07-28T13:45:06'` | `'2026-07-28T13:45:06'` |
| DateTimeOffset | `07/28/2026 13:45:06 -04:00` | `'2026-07-28T13:45:06-04:00'` | `'2026-07-28T13:45:06-04:00'` |
| double | `1234.5678` | `1234.5678` | `1234.5678` |
| float | `1234.5` | `1234.5` | `1234.5` |
| decimal | `1234.5678` | `1234.5678` | `1234.5678` |
| int | `-1234` | `-1234` | `-1234` |
| long | `-1234` | `-1234` | `-1234` |
| short | `-12` | `-12` | `-12` |
| byte | `7` | `7` | `7` |
| sbyte | `-5` | `-5` | `-5` |
| uint | `4000000000` | `4000000000` | `4000000000` |
| ulong | `18000000000000000000` | `18000000000000000000` | `18000000000000000000` |
| ushort | `65000` | `65000` | `65000` |
| SystemMethods | `CurrentDateTime` | `now()` | `now()` |
| Enum | `Tuesday` | `'Tuesday'` | `'Tuesday'` |
| byte[] | `System.Byte[]` | `E'\\xDEAD'` | `E'\\xDEAD'` |
| TimeSpan | `01:02:03` | `'01:02:03'` | `'01:02:03'` |
| RawSql | `CURRENT_TIMESTAMP` | `CURRENT_TIMESTAMP` | `CURRENT_TIMESTAMP` |
| RawSql+backslash | `c REGEXP '\d+'` | `c REGEXP '\d+'` | `c REGEXP '\d+'` |
| RawSql+quote | `name = 'O''Brien'` | `name = 'O''Brien'` | `name = 'O''Brien'` |

### Postgres15_0(ForceQuote=False)

- generator: `Postgres15_0Generator`
- generator.Quoter: `PostgresQuoter`
- processor.Quoter: `PostgresQuoter`

| value | `$(x)` | `$[x]` w/ quoter | QuoteValue (DML) |
|---|---|---|---|
| null | *(empty)* | `NULL` | `NULL` |
| DBNull | *(empty)* | `NULL` | `NULL` |
| string | `O'Brien` | `'O''Brien'` | `'O''Brien'` |
| NonUnicodeString | `ansi` | `'ansi'` | `'ansi'` |
| char | `x` | `'x'` | `'x'` |
| bool | `True` | `true` | `true` |
| Guid | `11111111-2222-3333-4444-555555555555` | `'11111111-2222-3333-4444-555555555555'` | `'11111111-2222-3333-4444-555555555555'` |
| DateTime | `07/28/2026 13:45:06` | `'2026-07-28T13:45:06'` | `'2026-07-28T13:45:06'` |
| DateTimeOffset | `07/28/2026 13:45:06 -04:00` | `'2026-07-28T13:45:06-04:00'` | `'2026-07-28T13:45:06-04:00'` |
| double | `1234.5678` | `1234.5678` | `1234.5678` |
| float | `1234.5` | `1234.5` | `1234.5` |
| decimal | `1234.5678` | `1234.5678` | `1234.5678` |
| int | `-1234` | `-1234` | `-1234` |
| long | `-1234` | `-1234` | `-1234` |
| short | `-12` | `-12` | `-12` |
| byte | `7` | `7` | `7` |
| sbyte | `-5` | `-5` | `-5` |
| uint | `4000000000` | `4000000000` | `4000000000` |
| ulong | `18000000000000000000` | `18000000000000000000` | `18000000000000000000` |
| ushort | `65000` | `65000` | `65000` |
| SystemMethods | `CurrentDateTime` | `now()` | `now()` |
| Enum | `Tuesday` | `'Tuesday'` | `'Tuesday'` |
| byte[] | `System.Byte[]` | `E'\\xDEAD'` | `E'\\xDEAD'` |
| TimeSpan | `01:02:03` | `'01:02:03'` | `'01:02:03'` |
| RawSql | `CURRENT_TIMESTAMP` | `CURRENT_TIMESTAMP` | `CURRENT_TIMESTAMP` |
| RawSql+backslash | `c REGEXP '\d+'` | `c REGEXP '\d+'` | `c REGEXP '\d+'` |
| RawSql+quote | `name = 'O''Brien'` | `name = 'O''Brien'` | `name = 'O''Brien'` |

### Postgres18_0(ForceQuote=False)

- generator: `Postgres18_0Generator`
- generator.Quoter: `PostgresQuoter`
- processor.Quoter: `PostgresQuoter`

| value | `$(x)` | `$[x]` w/ quoter | QuoteValue (DML) |
|---|---|---|---|
| null | *(empty)* | `NULL` | `NULL` |
| DBNull | *(empty)* | `NULL` | `NULL` |
| string | `O'Brien` | `'O''Brien'` | `'O''Brien'` |
| NonUnicodeString | `ansi` | `'ansi'` | `'ansi'` |
| char | `x` | `'x'` | `'x'` |
| bool | `True` | `true` | `true` |
| Guid | `11111111-2222-3333-4444-555555555555` | `'11111111-2222-3333-4444-555555555555'` | `'11111111-2222-3333-4444-555555555555'` |
| DateTime | `07/28/2026 13:45:06` | `'2026-07-28T13:45:06'` | `'2026-07-28T13:45:06'` |
| DateTimeOffset | `07/28/2026 13:45:06 -04:00` | `'2026-07-28T13:45:06-04:00'` | `'2026-07-28T13:45:06-04:00'` |
| double | `1234.5678` | `1234.5678` | `1234.5678` |
| float | `1234.5` | `1234.5` | `1234.5` |
| decimal | `1234.5678` | `1234.5678` | `1234.5678` |
| int | `-1234` | `-1234` | `-1234` |
| long | `-1234` | `-1234` | `-1234` |
| short | `-12` | `-12` | `-12` |
| byte | `7` | `7` | `7` |
| sbyte | `-5` | `-5` | `-5` |
| uint | `4000000000` | `4000000000` | `4000000000` |
| ulong | `18000000000000000000` | `18000000000000000000` | `18000000000000000000` |
| ushort | `65000` | `65000` | `65000` |
| SystemMethods | `CurrentDateTime` | `now()` | `now()` |
| Enum | `Tuesday` | `'Tuesday'` | `'Tuesday'` |
| byte[] | `System.Byte[]` | `E'\\xDEAD'` | `E'\\xDEAD'` |
| TimeSpan | `01:02:03` | `'01:02:03'` | `'01:02:03'` |
| RawSql | `CURRENT_TIMESTAMP` | `CURRENT_TIMESTAMP` | `CURRENT_TIMESTAMP` |
| RawSql+backslash | `c REGEXP '\d+'` | `c REGEXP '\d+'` | `c REGEXP '\d+'` |
| RawSql+quote | `name = 'O''Brien'` | `name = 'O''Brien'` | `name = 'O''Brien'` |

