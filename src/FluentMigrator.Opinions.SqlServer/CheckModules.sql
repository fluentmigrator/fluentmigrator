-- Finds the references of all modules that are broken, or that can't be checked. Changes nothing in the database.
--
-- Neither source of dependencies is enough:
--   sys.sql_expression_dependencies doesn't know about missing columns.
--   sys.dm_sql_referenced_entities doesn't report a missing procedure in EXEC as incomplete. And if one statement is
--   incomplete, it marks everything in the module as incomplete, so it can't tell which name is the problem.

DECLARE @modules TABLE
(
    id int NOT NULL,
    class tinyint NOT NULL,
    schema_name sysname NULL,
    name nvarchar(517) NOT NULL,
    type nvarchar(60) NOT NULL,
    PRIMARY KEY (id, class)
);

INSERT @modules (id, class, schema_name, name, type)
SELECT o.object_id, 1, SCHEMA_NAME(o.schema_id), QUOTENAME(SCHEMA_NAME(o.schema_id)) + N'.' + QUOTENAME(o.name), o.type_desc
FROM sys.sql_modules AS m
INNER JOIN sys.objects AS o ON o.object_id = m.object_id
WHERE o.is_ms_shipped = 0
UNION ALL
SELECT t.object_id, 12, NULL, QUOTENAME(t.name), t.type_desc
FROM sys.sql_modules AS m
INNER JOIN sys.triggers AS t ON t.object_id = m.object_id
WHERE t.is_ms_shipped = 0 AND t.parent_class = 0;

DECLARE @refs TABLE
(
    id int NOT NULL,
    class tinyint NOT NULL,
    server_name sysname NULL,
    database_name sysname NULL,
    schema_name sysname NULL,
    entity_name sysname NOT NULL,
    entity_class tinyint NOT NULL,
    entity_id int NULL,
    is_caller_dependent bit NOT NULL,
    is_ambiguous bit NOT NULL,
    is_incomplete bit NOT NULL,
    -- The name as the module writes it: two dots stand for a schema or database that is left out.
    name AS CONCAT(
        QUOTENAME(server_name) + N'.',
        COALESCE(QUOTENAME(database_name) + N'.', CASE WHEN server_name IS NOT NULL THEN N'.' END),
        COALESCE(QUOTENAME(schema_name) + N'.', CASE WHEN server_name IS NOT NULL OR database_name IS NOT NULL THEN N'.' END),
        QUOTENAME(entity_name))
);

INSERT @refs
-- The schema in Db..Orders is an empty string.
SELECT DISTINCT d.referencing_id, d.referencing_class, d.referenced_server_name, NULLIF(d.referenced_database_name, N''), NULLIF(d.referenced_schema_name, N''),
    d.referenced_entity_name, d.referenced_class, d.referenced_id, d.is_caller_dependent, d.is_ambiguous, 0
FROM sys.sql_expression_dependencies AS d
INNER JOIN @modules AS m ON m.id = d.referencing_id AND m.class = d.referencing_class;

-- SQL Server gives no ID for EXEC with a single name. It looks in the schema of the module, and then in dbo, for
-- something that EXEC can run: a procedure, a scalar function or a synonym. It skips a table or a view with that name.
UPDATE r
SET entity_id = e.object_id
FROM @refs AS r
INNER JOIN @modules AS m ON m.id = r.id AND m.class = r.class
CROSS APPLY
(
    SELECT TOP (1) o.object_id
    FROM (VALUES (1, OBJECT_ID(QUOTENAME(m.schema_name) + N'.' + r.name)), (2, OBJECT_ID(N'dbo.' + r.name))) AS c (position, id)
    INNER JOIN sys.all_objects AS o ON o.object_id = c.id
    WHERE o.type IN ('P', 'PC', 'X', 'RF', 'FN', 'FS', 'SN')
    ORDER BY c.position
) AS e
WHERE r.is_caller_dependent = 1 AND r.server_name IS NULL AND r.database_name IS NULL AND r.entity_id IS NULL;

DECLARE @synonyms TABLE
(
    id int NOT NULL PRIMARY KEY,
    target nvarchar(1035) NOT NULL,
    server_name sysname NULL,
    database_name sysname NULL
);

INSERT @synonyms
SELECT object_id, base_object_name, PARSENAME(base_object_name, 4), PARSENAME(base_object_name, 3)
FROM sys.synonyms;

DECLARE @results TABLE (id int NOT NULL, class tinyint NOT NULL, name nvarchar(1035) NULL, result varchar(20) NOT NULL, detail nvarchar(4000) NULL);

INSERT @results
SELECT id, class, name, 'linked server', NULL
FROM @refs
WHERE server_name IS NOT NULL
UNION ALL
SELECT r.id, r.class, r.name, 'linked server', NULL
FROM @refs AS r
INNER JOIN @synonyms AS s ON s.id = r.entity_id
WHERE r.entity_class = 1 AND s.server_name IS NOT NULL;

-- sys.dm_sql_referenced_entities resolves the statements of a module. To do that, it connects to the linked servers that
-- the module uses, and waits for the ones that don't answer. Those modules are left out. OPENQUERY isn't in the list.
DECLARE @id int, @class tinyint, @name nvarchar(517);
DECLARE module_cursor CURSOR LOCAL STATIC READ_ONLY FORWARD_ONLY FOR
    SELECT id, class, name
    FROM @modules AS m
    WHERE NOT EXISTS (SELECT * FROM @results AS r WHERE r.id = m.id AND r.class = m.class);
OPEN module_cursor;
FETCH NEXT FROM module_cursor INTO @id, @class, @name;
WHILE @@FETCH_STATUS = 0
BEGIN
    -- Outside TRY, the function raises error 2020 for an incomplete module.
    BEGIN TRY
        INSERT @refs
        SELECT @id, @class, referenced_server_name, NULLIF(referenced_database_name, N''), NULLIF(referenced_schema_name, N''),
            referenced_entity_name, referenced_class, referenced_id, is_caller_dependent, is_ambiguous, 1
        FROM sys.dm_sql_referenced_entities(@name, CASE @class WHEN 12 THEN N'DATABASE_DDL_TRIGGER' ELSE N'OBJECT' END)
        WHERE is_incomplete = 1 AND referenced_minor_id = 0 AND referenced_class = 1;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() = -1 THROW;
        INSERT @results VALUES (@id, @class, NULL, 'error', ERROR_MESSAGE());
    END CATCH;
    FETCH NEXT FROM module_cursor INTO @id, @class, @name;
END;
CLOSE module_cursor;
DEALLOCATE module_cursor;

-- Without VIEW DEFINITION on another database, OBJECT_ID returns NULL for objects that exist.
-- Without VIEW ANY DATABASE, DB_ID returns NULL for databases that exist.
DECLARE @databases TABLE (name sysname NOT NULL, result varchar(20) NOT NULL, can_read bit NOT NULL);

INSERT @databases
SELECT name,
    CASE
        WHEN DB_ID(name) = 2 THEN 'temporary'
        WHEN CONVERT(nvarchar(60), DATABASEPROPERTYEX(name, N'Status')) <> N'ONLINE' THEN 'offline'
        WHEN DB_ID(name) IS NULL AND HAS_PERMS_BY_NAME(NULL, NULL, N'VIEW ANY DATABASE') = 1 THEN 'missing'
        WHEN HAS_DBACCESS(name) = 1 AND HAS_PERMS_BY_NAME(QUOTENAME(name), N'DATABASE', N'VIEW DEFINITION') = 1 THEN 'missing'
        ELSE 'no access'
    END,
    CASE WHEN HAS_DBACCESS(name) = 1 THEN 1 ELSE 0 END
FROM
(
    SELECT database_name FROM @refs WHERE server_name IS NULL AND database_name IS NOT NULL
    UNION
    SELECT database_name FROM @synonyms WHERE server_name IS NULL AND database_name IS NOT NULL
) AS d (name);

INSERT @results
-- Another database. A method of an xml column looks like a name with three parts: t.c.value().
SELECT r.id, r.class, r.name, d.result, NULL
FROM @refs AS r
INNER JOIN @databases AS d ON d.name = r.database_name
WHERE r.is_incomplete = 0 AND r.server_name IS NULL AND r.entity_class = 1 AND r.entity_id IS NULL
    AND (r.is_ambiguous = 0
        OR (DB_ID(r.database_name) IS NOT NULL AND r.entity_name NOT IN (N'exist', N'modify', N'nodes', N'query', N'value')))
    AND CASE WHEN d.can_read = 1 THEN OBJECT_ID(r.name) END IS NULL
UNION ALL
-- This database. A single name isn't enough: aliases are listed too.
SELECT r.id, r.class, r.name, 'missing', NULL
FROM @refs AS r
WHERE r.is_incomplete = 0 AND r.server_name IS NULL AND r.database_name IS NULL AND r.entity_id IS NULL
    AND r.is_ambiguous = 0 AND r.is_caller_dependent = 0
    AND (r.schema_name IS NOT NULL OR r.entity_class <> 1)
UNION ALL
-- EXEC with a single name. If the name starts with sp_, SQL Server looks in master too.
SELECT r.id, r.class, r.name, CASE WHEN o.object_id IS NULL THEN 'missing' ELSE 'not executable' END, o.type_desc
FROM @refs AS r
INNER JOIN @modules AS m ON m.id = r.id AND m.class = r.class
LEFT JOIN sys.all_objects AS o ON o.object_id = COALESCE(OBJECT_ID(QUOTENAME(m.schema_name) + N'.' + r.name), OBJECT_ID(N'dbo.' + r.name))
WHERE r.is_incomplete = 0 AND r.server_name IS NULL AND r.database_name IS NULL AND r.entity_id IS NULL
    AND r.is_caller_dependent = 1
    AND (r.entity_name NOT LIKE N'sp[_]%' OR OBJECT_ID(N'master.dbo.' + r.name) IS NULL)
UNION ALL
SELECT r.id, r.class, r.name, CASE COALESCE(d.result, 'missing') WHEN 'missing' THEN 'missing target' ELSE d.result END, s.target
FROM @refs AS r
INNER JOIN @synonyms AS s ON s.id = r.entity_id
LEFT JOIN @databases AS d ON d.name = s.database_name
WHERE r.is_incomplete = 0 AND r.entity_class = 1 AND s.server_name IS NULL
    AND CASE WHEN s.database_name IS NULL OR d.can_read = 1 THEN OBJECT_ID(s.target) END IS NULL
UNION ALL
-- EXEC with a single name, which is a synonym for something that EXEC can't run.
SELECT r.id, r.class, r.name, 'not executable', o.type_desc
FROM @refs AS r
INNER JOIN @synonyms AS s ON s.id = r.entity_id
INNER JOIN sys.all_objects AS o ON o.object_id = OBJECT_ID(s.target)
WHERE r.is_incomplete = 0 AND r.is_caller_dependent = 1 AND s.server_name IS NULL AND s.database_name IS NULL
    AND o.type NOT IN ('P', 'PC', 'X', 'RF', 'FN', 'FS');

-- A function call in a query is ambiguous, because dbo.Name() can also be a method of a column named dbo.
INSERT @results
SELECT r.id, r.class, r.name, 'missing', NULL
FROM @refs AS r
WHERE r.is_incomplete = 1 AND r.is_ambiguous = 1 AND r.entity_id IS NULL
    AND r.database_name IS NULL AND SCHEMA_ID(r.schema_name) IS NOT NULL;

-- A single name without an ID is a missing table or an alias. Aliases aren't always in sys.sql_expression_dependencies.
INSERT @results
SELECT r.id, r.class, r.name, 'single name', NULL
FROM @refs AS r
WHERE r.is_incomplete = 1 AND r.is_ambiguous = 0 AND r.is_caller_dependent = 0 AND r.entity_id IS NULL AND r.schema_name IS NULL AND r.database_name IS NULL
    AND EXISTS (SELECT * FROM @refs AS x WHERE x.id = r.id AND x.class = r.class AND x.is_incomplete = 0 AND x.entity_id IS NULL AND x.name = r.name);

INSERT @results
SELECT DISTINCT id, class, NULL, 'incomplete', NULL
FROM @refs
WHERE is_incomplete = 1;

SELECT DISTINCT m.name, m.type, CASE m.class WHEN 12 THEN N'DATABASE_DDL_TRIGGER' ELSE N'OBJECT' END, r.name, r.result, r.detail
FROM @results AS r
INNER JOIN @modules AS m ON m.id = r.id AND m.class = r.class
ORDER BY m.name, m.type, 3, r.name, r.result, r.detail;
