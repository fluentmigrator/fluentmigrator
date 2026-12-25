-- Settings for the $(Environment) environment
CREATE SCHEMA $(SchemaName);
GO

CREATE TABLE $(SchemaName).AppSettings (
    Name NVARCHAR(50) PRIMARY KEY,
    Value NVARCHAR(200) NOT NULL
);

INSERT INTO $(SchemaName).AppSettings (Name, Value)
VALUES ('Environment', $[Environment]),
       ('LogLevel', $[LogLevel]);
