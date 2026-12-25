CREATE SCHEMA $(SchemaName);
GO

CREATE TABLE $(SchemaName).Regions (
    Name NVARCHAR(50) PRIMARY KEY
);

INSERT INTO $(SchemaName).Regions (Name)
VALUES ($[DefaultRegion]);
