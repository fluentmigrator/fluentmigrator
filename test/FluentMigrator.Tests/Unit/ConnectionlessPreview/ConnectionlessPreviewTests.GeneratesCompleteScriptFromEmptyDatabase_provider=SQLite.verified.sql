-- Processor: SQLite
-- Generator: SQLiteGenerator

BEGIN TRANSACTION;
CREATE TABLE "VersionInfo" ("Version" INTEGER NOT NULL);
COMMIT;
BEGIN TRANSACTION;
CREATE UNIQUE INDEX "UC_Version" ON "VersionInfo" ("Version" ASC);

ALTER TABLE "VersionInfo" ADD COLUMN "AppliedOn" DATETIME;
COMMIT;
BEGIN TRANSACTION;

ALTER TABLE "VersionInfo" ADD COLUMN "Description" TEXT;
COMMIT;
BEGIN TRANSACTION;
CREATE TABLE "Users" ("Id" INTEGER NOT NULL, "Name" TEXT NOT NULL, CONSTRAINT "PK_Users" PRIMARY KEY ("Id"));
INSERT INTO "VersionInfo" ("Version", "AppliedOn", "Description") VALUES (1, CURRENT_TIMESTAMP, 'CreateTableMigration');
COMMIT;
