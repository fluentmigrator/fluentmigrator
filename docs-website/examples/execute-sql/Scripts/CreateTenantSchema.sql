CREATE SCHEMA $(SchemaName);
GO

CREATE TABLE $(SchemaName).$(TablePrefix)Settings (
    Name NVARCHAR(50) PRIMARY KEY,
    Value NVARCHAR(200) NOT NULL,
    CreatedBy NVARCHAR(50) NOT NULL,
    CreatedAt DATETIME NOT NULL
);

INSERT INTO $(SchemaName).$(TablePrefix)Settings (Name, Value, CreatedBy, CreatedAt)
VALUES ('TenantName', $[TenantName], $[CreatedBy], $(CreatedDate));
