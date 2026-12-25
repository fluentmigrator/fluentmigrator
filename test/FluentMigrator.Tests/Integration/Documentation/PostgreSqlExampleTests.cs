#region License
// Copyright (c) 2024, Fluent Migrator Project
//
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
//
// http://www.apache.org/licenses/LICENSE-2.0
//
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.
#endregion
using System;
using System.Collections.Generic;
using System.Data;

using DocsExamples.PostgreSql.AdvancedTypes;
using DocsExamples.PostgreSql.Arrays;
using DocsExamples.PostgreSql.BasicIndex;
using DocsExamples.PostgreSql.CustomFunction;
using DocsExamples.PostgreSql.CustomProvider;
using DocsExamples.PostgreSql.DataMasking;
using DocsExamples.PostgreSql.EnableExtensions;
using DocsExamples.PostgreSql.Enums;
using DocsExamples.PostgreSql.ExpressionIndexes;
using DocsExamples.PostgreSql.FakeData;
using DocsExamples.PostgreSql.FinancialData;
using DocsExamples.PostgreSql.FullTextSearch;
using DocsExamples.PostgreSql.IdentityInserts;
using DocsExamples.PostgreSql.IndexAlgorithms;
using DocsExamples.PostgreSql.Inheritance;
using DocsExamples.PostgreSql.JsonbData;
using DocsExamples.PostgreSql.JsonbTable;
using DocsExamples.PostgreSql.MaskedRole;
using DocsExamples.PostgreSql.NameCase;
using DocsExamples.PostgreSql.PartialIndexes;
using DocsExamples.PostgreSql.PartialScrambling;
using DocsExamples.PostgreSql.PseudoData;
using DocsExamples.PostgreSql.RandomData;
using DocsExamples.PostgreSql.RawAnonLabels;
using DocsExamples.PostgreSql.RawSepgsqlLabels;
using DocsExamples.PostgreSql.Sequence;
using DocsExamples.PostgreSql.StaticValue;
using DocsExamples.PostgreSql.UuidKey;
using DocsExamples.PostgreSql.Vacuum;

using FluentMigrator.Runner;
using FluentMigrator.Runner.Initialization;

using Microsoft.Extensions.DependencyInjection;

using Npgsql;

using NUnit.Framework;

using Shouldly;

using Configuration = DocsExamples.PostgreSql.Configuration;
using SharedConnection = DocsExamples.PostgreSql.SharedConnection;
#if !NETFRAMEWORK
using DynamicPassword = DocsExamples.PostgreSql.DynamicPassword;
#endif

namespace FluentMigrator.Tests.Integration.Documentation;

/// <summary>The examples of <c>docs-website/providers/postgresql.md</c>.</summary>
[TestFixture(ProcessorIdConstants.PostgreSQL)]
public class PostgreSqlExampleTests : DocumentationExampleTestBase
{
    public PostgreSqlExampleTests(string databaseType)
        : base(databaseType)
    {
    }

    [Test]
    public void Configuration()
    {
        MigrateUp(
            global::DocsExamples.PostgreSql.Configuration.MigrationServices.AddMigrations(new ServiceCollection(), ConnectionString),
            typeof(Configuration.MyMigration));
        Count("TABLES", "TABLE_NAME = 'Configured'").ShouldBe(1);
    }

#if !NETFRAMEWORK
    [Test]
    public void DynamicPassword()
    {
        var connection = new NpgsqlConnectionStringBuilder(ConnectionString);
        var source = new PasswordSource(connection.Password);
        connection.Password = null;

        MigrateUp(
            global::DocsExamples.PostgreSql.DynamicPassword.MigrationServices.AddMigrations(
                new ServiceCollection().AddSingleton<DynamicPassword.IPasswordSource>(source),
                connection.ConnectionString),
            typeof(DynamicPassword.MyMigration));
        Count("TABLES", "TABLE_NAME = 'Configured'").ShouldBe(1);
        source.Requests.ShouldBeGreaterThan(0);
    }
#endif

    [Test]
    public void SharedConnection()
    {
        using var connection = new NpgsqlConnection(ConnectionString);
        connection.Open();

        MigrateUp(
            global::DocsExamples.PostgreSql.SharedConnection.MigrationServices.AddMigrations(new ServiceCollection(), connection),
            typeof(SharedConnection.MyMigration));
        connection.State.ShouldBe(ConnectionState.Open);
        Count("TABLES", "TABLE_NAME = 'Configured'").ShouldBe(1);
    }

    [Test]
    public void Sequence()
    {
        MigrateUp<CreateUsersWithSequence>();
        Sql("INSERT INTO \"Users\" (\"Username\") VALUES ('first'), ('second')");
        Scalar<string>("SELECT string_agg(\"Username\" || ' ' || \"Id\", ', ' ORDER BY \"Id\") FROM \"Users\"").ShouldBe("first 1000, second 1001");
        Scalar<string>("SELECT concat_ws(' ', start_value, increment_by, min_value, max_value, cache_size) FROM pg_sequences WHERE sequencename = 'user_id_seq'")
            .ShouldBe("1000 1 1000 999999999 50");

        Rollback<CreateUsersWithSequence>();
        Count("TABLES", "TABLE_NAME = 'Users'").ShouldBe(0);
        Count("SEQUENCES", "SEQUENCE_NAME = 'user_id_seq'").ShouldBe(0);
    }

    [Test]
    public void BasicIndex()
    {
        MigrateUp<CreateUsersTable>();
        IndexMethods().ShouldBe("IX_Users_Email btree");

        Rollback<CreateUsersTable>();
        Count("TABLES", "TABLE_NAME = 'Users'").ShouldBe(0);
    }

    [Test]
    public void IndexAlgorithms()
    {
        MigrateUp<CreateUsersTable>();
        Sql("CREATE TABLE \"Locations\" (\"Coordinates\" point)");
        Sql("INSERT INTO \"Users\" VALUES (1, 'a@example.com', 'active', '{\"theme\": \"dark\"}', to_tsvector('chairs'))");

        MigrateUp<AddIndexes>();
        IndexMethods().ShouldBe(
            "IX_Locations_Coordinates gist, IX_Users_Email btree, IX_Users_Email_Btree btree, IX_Users_JsonData gin, IX_Users_SearchVector gin, IX_Users_Status_Hash hash");

        Rollback<AddIndexes>();
        IndexMethods().ShouldBe("IX_Users_Email btree");
        Scalar<int>("SELECT COUNT(*) FROM \"Users\"").ShouldBe(1);
    }

    [Test]
    public void PartialIndexes()
    {
        Sql("CREATE TABLE \"Users\" (\"Email\" text, \"IsActive\" boolean)");
        Sql("CREATE TABLE \"Orders\" (\"CreatedAt\" timestamp, \"Status\" text, \"Total\" numeric)");

        MigrateUp<AddPartialIndexes>();
        Condition("IX_Users_Active").ShouldBe("(\"IsActive\" = true)");
        Condition("IX_Orders_LargePending").ShouldBe("((\"Status\" = 'pending'::text) AND (\"Total\" > (1000)::numeric))");
        Scalar<string>("SELECT indexdef FROM pg_indexes WHERE indexname = 'IX_Orders_LargePending'").ShouldContain("\"CreatedAt\" DESC");

        Rollback<AddPartialIndexes>();
        IndexMethods().ShouldBeNull();

        string Condition(string index) => Scalar<string>($"SELECT pg_get_expr(indpred, indrelid) FROM pg_index WHERE indexrelid = '\"{index}\"'::regclass");
    }

    [Test]
    public void ExpressionIndexes()
    {
        Sql("CREATE TABLE \"Users\" (\"Email\" text, \"FirstName\" text, \"LastName\" text)");
        Sql("CREATE TABLE \"UserPreferences\" (\"Settings\" jsonb)");

        MigrateUp<AddExpressionIndexes>();
        Scalar<string>("SELECT string_agg(pg_get_expr(indexprs, indrelid), ' | ' ORDER BY indexrelid) FROM pg_index WHERE indexrelid::regclass::text LIKE '%IX_User%'")
            .ShouldBe("lower(\"Email\") | lower(((\"FirstName\" || ' '::text) || \"LastName\")) | (\"Settings\" ->> 'theme'::text)");

        Rollback<AddExpressionIndexes>();
        IndexMethods().ShouldBeNull();
    }

    [Test]
    public void EnableExtensions()
    {
        const string installed = "SELECT string_agg(extname, ', ' ORDER BY extname) FROM pg_extension WHERE extname IN ('btree_gin', 'pg_trgm', 'uuid-ossp')";

        MigrateUp<EnableExtensions>();
        Scalar<string>(installed).ShouldBe("btree_gin, pg_trgm, uuid-ossp");

        Rollback<EnableExtensions>();
        Scalar<string>(installed).ShouldBeNull();
    }

    [Test]
    public void UuidKey()
    {
        MigrateUp<CreateDocumentsTable>();
        Sql("INSERT INTO \"Documents\" (\"Title\") VALUES ('first'), ('second')");
        Scalar<int>("SELECT COUNT(DISTINCT \"Id\") FROM \"Documents\"").ShouldBe(2);

        Rollback<CreateDocumentsTable>();
        Count("TABLES", "TABLE_NAME = 'Documents'").ShouldBe(0);
        Scalar<bool>("SELECT uuid_generate_v4() IS NOT NULL").ShouldBeTrue();
    }

    [Test]
    public void IdentityInserts()
    {
        MigrateUp<PostgresIdentityInserts>();
        Scalar<string>("SELECT string_agg(\"Name\" || ' ' || \"Id\", ', ' ORDER BY \"Name\" DESC) FROM \"Users\"").ShouldBe("System Admin 100, Database Admin 200");
        Scalar<string>("SELECT string_agg(\"Name\" || ' ' || \"Id\", ', ' ORDER BY \"Name\") FROM \"Products\"").ShouldBe("Product A 1000, Product B 1, Product C 2");
        Should.Throw<PostgresException>(() => Sql("INSERT INTO \"Users\" (\"Id\", \"Name\") VALUES (300, 'Guest')")).SqlState.ShouldBe("428C9");

        Rollback<PostgresIdentityInserts>();
        Count("TABLES", "TABLE_NAME IN ('Users', 'Products')").ShouldBe(0);
    }

    [Test]
    public void AdvancedTypes()
    {
        MigrateUp<CreateAdvancedTypesTable>();
        Sql(@"INSERT INTO ""AdvancedTypes"" (""JsonData"", ""UuidValue"", ""IpAddress"", ""MacAddress"", ""IntegerRange"", ""TimestampRange"", ""GeometricPoint"",
                  ""GeometricBox"", ""NetworkCidr"", ""BitString"", ""VarBitString"")
              VALUES ('{}', gen_random_uuid(), '192.0.2.1', '00:00:5e:00:53:01', '[1,5)', '[2024-01-01,2024-02-01)', '(1,2)', '((0,0),(1,1))', '192.0.2.0/24', B'10101010', B'101')");
        Scalar<bool>("SELECT \"IntegerRange\" @> 4 AND \"IpAddress\" << \"NetworkCidr\" FROM \"AdvancedTypes\"").ShouldBeTrue();

        Rollback<CreateAdvancedTypesTable>();
        Count("TABLES", "TABLE_NAME = 'AdvancedTypes'").ShouldBe(0);
    }

    [Test]
    public void Jsonb()
    {
        const string languages = "SELECT string_agg(\"UserId\" || ' ' || (\"Settings\"->>'language'), ', ' ORDER BY \"UserId\") FROM \"UserPreferences\"";

        MigrateUp<CreateUserPreferences>();
        IndexMethods().ShouldBe("IX_UserPreferences_Settings_Gin gin, IX_UserPreferences_Theme btree, IX_UserPreferences_UserId btree");
        Sql("INSERT INTO \"UserPreferences\" (\"UserId\", \"Settings\") VALUES (2, '{\"theme\": \"dark\", \"notifications\": true, \"language\": \"de\"}')");

        MigrateUp<AddPreferences>();
        Scalar<string>(languages).ShouldBe("1 fr, 2 de");

        Rollback<AddPreferences>();
        Scalar<string>(languages).ShouldBe("2 de");

        Rollback<CreateUserPreferences>();
        Count("TABLES", "TABLE_NAME = 'UserPreferences'").ShouldBe(0);
    }

    [Test]
    public void JsonbDataLeavesExistingPreferencesAlone()
    {
        MigrateUp<CreateUserPreferences>();
        Sql("INSERT INTO \"UserPreferences\" (\"UserId\", \"Settings\") VALUES (1, '{\"theme\": \"dark\", \"notifications\": true, \"language\": \"de\"}')");

        Should.Throw<Exception>(() => MigrateUp<AddPreferences>());
        Scalar<string>("SELECT string_agg(\"Settings\"->>'language', ', ') FROM \"UserPreferences\"").ShouldBe("de");
    }

    [Test]
    public void FullTextSearch()
    {
        MigrateUp<CreateArticles>();
        IndexMethods().ShouldBe("IX_Articles_SearchVector gin");
        Sql("INSERT INTO \"Articles\" (\"Title\", \"Content\") VALUES ('Chairs', 'They stand on four legs'), ('Lamps', 'They hang')");
        Scalar<string>("SELECT string_agg(\"Title\", ', ') FROM \"Articles\" WHERE \"SearchVector\" @@ to_tsquery('english', 'chair & leg')").ShouldBe("Chairs");

        Rollback<CreateArticles>();
        Count("TABLES", "TABLE_NAME = 'Articles'").ShouldBe(0);
        Count("ROUTINES", "ROUTINE_NAME = 'update_search_vector'").ShouldBe(0);
    }

    [Test]
    public void Arrays()
    {
        MigrateUp<CreateUserPermissions>();
        IndexMethods().ShouldBe("IX_UserPermissions_Permissions gin");
        Sql("INSERT INTO \"UserPermissions\" (\"UserId\", \"Permissions\", \"Tags\") VALUES (1, '{read,write}', '{1,2}'), (2, '{read}', NULL)");
        Scalar<int>("SELECT \"UserId\" FROM \"UserPermissions\" WHERE \"Permissions\" @> '{write}'").ShouldBe(1);

        Rollback<CreateUserPermissions>();
        Count("TABLES", "TABLE_NAME = 'UserPermissions'").ShouldBe(0);
    }

    [Test]
    public void Enums()
    {
        MigrateUp<CreateEnumTypes>();
        Sql("INSERT INTO \"Users\" (\"Username\") VALUES ('admin')");
        Sql("INSERT INTO \"Tasks\" (\"Title\") VALUES ('Clean up')");
        Scalar<string>("SELECT \"Status\"::text || ' ' || \"Priority\"::text FROM \"Users\", \"Tasks\"").ShouldBe("pending medium");
        Should.Throw<PostgresException>(() => Sql("UPDATE \"Users\" SET \"Status\" = 'unknown'")).SqlState.ShouldBe("22P02");

        Rollback<CreateEnumTypes>();
        Count("TABLES", "TABLE_NAME IN ('Users', 'Tasks')").ShouldBe(0);
        Scalar<int>("SELECT COUNT(*) FROM pg_type WHERE typname IN ('user_status', 'priority_level')").ShouldBe(0);
    }

    [Test]
    public void Inheritance()
    {
        MigrateUp<CreateEmployees>();
        Sql("INSERT INTO \"Employees\" (\"Id\", \"Name\", \"Email\", \"DepartmentId\") VALUES (1, 'Ann', 'ann@example.com', 5)");
        Scalar<string>("SELECT \"Name\" FROM \"Users\"").ShouldBe("Ann");
        Should.Throw<PostgresException>(() => Sql("INSERT INTO \"Employees\" (\"Name\", \"Email\", \"DepartmentId\") VALUES ('Bob', 'bob@example.com', 5)"))
            .ColumnName.ShouldBe("Id", "the identity isn't inherited");

        Rollback<CreateEmployees>();
        Count("TABLES", "TABLE_NAME IN ('Users', 'Employees')").ShouldBe(0);
    }

    [Test]
    public void Vacuum()
    {
        MigrateUp<VacuumUsers>();
        ExecutedSql.ShouldContain("VACUUM ANALYZE \"Users\"");
        ExecutedSql.ShouldContain("REINDEX INDEX \"IX_Users_Email\"");
    }

    [Test]
    public void NameCase()
    {
        MigrateUp<CreateTablesWithDifferentCase>();
        Scalar<string>("SELECT customer_name || ' ' || \"UserName\" FROM customers, \"Users\"").ShouldBe("Contoso admin");
        Should.Throw<PostgresException>(() => Sql("SELECT * FROM Users")).SqlState.ShouldBe("42P01");

        Rollback<CreateTablesWithDifferentCase>();
        Count("TABLES", "TABLE_NAME IN ('customers', 'Users')").ShouldBe(0);
    }

    [Test]
    public void RawAnonLabels() => WithRole("masked_user", () =>
    {
        MigrateUp<AddAnonymizerLabels>();
        Scalar<string>("SELECT label FROM pg_seclabel WHERE objoid = 'users'::regclass AND objsubid = 0").ShouldBe("TABLESAMPLE BERNOULLI(10)");
        Masked("email").ShouldContain("@");
        RoleLabel("masked_user").ShouldBe("MASKED");

        Rollback<AddAnonymizerLabels>();
        Labels().ShouldBe(0);
        RoleLabel("masked_user").ShouldBeNull();
    });

    [Test]
    public void FakeData()
    {
        CreateUsers();
        MigrateUp<MaskWithFakeData>();
        Labels().ShouldBe(5);
        Masked("email").ShouldContain("@");
        foreach (var column in new[] { "first_name", "last_name", "company", "city" })
        {
            Masked(column).ShouldNotBeNullOrEmpty(column);
            Masked(column).ShouldNotBe("Zzyzx", column);
        }
    }

    [Test]
    public void StaticValue()
    {
        CreateUsers();
        MigrateUp<MaskWithStaticValue>();
        Masked("ssn").ShouldBe("CONFIDENTIAL");
    }

    [Test]
    public void PseudoData()
    {
        CreateUsers();
        MigrateUp<MaskWithPseudoData>();
        Masked("email").ShouldContain("@");
        Masked("email").ShouldBe(Masked("email"));
    }

    [Test]
    public void RandomData()
    {
        CreateUsers();
        MigrateUp<MaskWithRandomData>();
        Masked("token").Length.ShouldBe(12);
        Masked("code").Length.ShouldBe(8);
        int.Parse(Masked("age")).ShouldBeInRange(18, 65);
        Masked("phone").ShouldStartWith("01");
        int.Parse(Masked("birth_date").Substring(0, 4)).ShouldBeInRange(1970, 2000);
    }

    [Test]
    public void PartialScrambling()
    {
        CreateUsers();
        MigrateUp<MaskPartially>();
        Masked("name").ShouldBe("Jo*oe");
    }

    [Test]
    public void CustomFunction()
    {
        CreateUsers();
        MigrateUp<MaskWithCustomFunction>();
        Masked("name").ShouldBe("Jo***oe");
    }

    [Test]
    public void MaskedRole() => WithRole("analyst", () =>
    {
        MigrateUp<MaskRole>();
        RoleLabel("analyst").ShouldBe("MASKED");
    });

    [Test]
    public void FinancialData()
    {
        CreateUsers();
        Sql("CREATE TABLE bank_accounts (iban text); INSERT INTO bank_accounts VALUES ('Zzyzx')");
        Sql("CREATE TABLE companies (siret text); INSERT INTO companies VALUES ('Zzyzx')");

        MigrateUp<MaskFinancialData>();
        Masked("iban", "bank_accounts").Length.ShouldBeGreaterThan(5);
        Masked("siret", "companies").Length.ShouldBeGreaterThan(5);
    }

    [Test]
    public void DataMasking() => WithRole("analyst", () =>
    {
        MigrateUp<ApplyDataMasking>();
        Labels().ShouldBe(5);
        Masked("email").ShouldContain("@");
        Masked("first_name").ShouldNotBeNullOrEmpty();
        Masked("last_name").ShouldNotBeNullOrEmpty();
        Masked("phone").ShouldStartWith("01");
        Masked("ssn").ShouldBe("XXX-XX-XXXX");
        RoleLabel("analyst").ShouldBe("MASKED");

        Rollback<ApplyDataMasking>();
        Labels().ShouldBe(0);
        RoleLabel("analyst").ShouldBeNull();
        Scalar<string>("SELECT email FROM users").ShouldBe("john@example.com");
    });

    /// <summary>The container doesn't have sepgsql, which needs SELinux, so this compares the SQL.</summary>
    [Test]
    public void SepgsqlLabels()
    {
        PreviewUp<AddSelinuxLabels>().ShouldBe(new[]
        {
            "SECURITY LABEL FOR \"sepgsql\" ON SCHEMA \"public\" IS 'system_u:object_r:sepgsql_schema_t:s0';",
            "SECURITY LABEL FOR \"sepgsql\" ON VIEW \"public\".\"user_view\" IS 'system_u:object_r:sepgsql_view_t:s0';",
        });

        PreviewUp<ApplySepgsqlLabels>().ShouldBe(new[]
        {
            "SECURITY LABEL FOR \"sepgsql\" ON TABLE \"public\".\"users\" IS 'system_u:object_r:sepgsql_table_t:s0';",
            "SECURITY LABEL FOR \"sepgsql\" ON TABLE \"public\".\"audit_logs\" IS 'system_u:object_r:sepgsql_table_t:s0:c0.c1023';",
            "SECURITY LABEL FOR \"sepgsql\" ON COLUMN \"public\".\"users\".\"password_hash\" IS 'system_u:object_r:sepgsql_secret_table_t:s0';",
        });

        PreviewDown<ApplySepgsqlLabels>().ShouldBe(new[]
        {
            "SECURITY LABEL FOR \"sepgsql\" ON TABLE \"public\".\"users\" IS NULL;",
            "SECURITY LABEL FOR \"sepgsql\" ON TABLE \"public\".\"audit_logs\" IS NULL;",
            "SECURITY LABEL FOR \"sepgsql\" ON COLUMN \"public\".\"users\".\"password_hash\" IS NULL;",
        });
    }

    /// <summary>Migrates with services that an example configured.</summary>
    private static void MigrateUp(IServiceCollection services, Type migration)
    {
        using var provider = services
            .Configure<TypeFilterOptions>(o => o.Namespace = migration.Namespace)
            .BuildServiceProvider(true);
        using var scope = provider.CreateScope();
        scope.ServiceProvider.GetRequiredService<IMigrationRunner>().MigrateUp();
    }

    /// <summary>Lists the indexes that aren't for a primary key or the version table, each with its access method.</summary>
    private string IndexMethods()
        => Scalar<string>(
            "SELECT string_agg(c.relname || ' ' || a.amname, ', ' ORDER BY c.relname) FROM pg_index i JOIN pg_class c ON c.oid = i.indexrelid JOIN pg_am a ON a.oid = c.relam "
            + "WHERE c.relnamespace = 'public'::regnamespace AND NOT i.indisprimary AND c.relname LIKE 'IX%'");

    private void CreateUsers()
    {
        Sql("CREATE EXTENSION IF NOT EXISTS anon CASCADE");
        Sql("SELECT anon.init()");
        Sql(@"CREATE TABLE users (email text, username text, first_name text, last_name text, company text, city text, phone text, ssn text,
                  token text, code text, age integer, birth_date date, name text);
              INSERT INTO users VALUES ('john@example.com', 'john', 'Zzyzx', 'Zzyzx', 'Zzyzx', 'Zzyzx', '555', '123', 't', 'c', 5, '1950-01-01', 'John Doe')");
    }

    /// <summary>Runs a test with the users table and a role. Roles belong to the server, so the test database doesn't take them along.</summary>
    private void WithRole(string role, Action test)
    {
        CreateUsers();
        Sql($"DROP ROLE IF EXISTS {role}; CREATE ROLE {role}");
        try
        {
            test();
        }
        finally
        {
            Sql($"DROP ROLE {role}");
        }
    }

    private int Labels() => Scalar<int>("SELECT COUNT(*) FROM pg_seclabel WHERE objoid = 'users'::regclass");

    private string RoleLabel(string role) => Scalar<string>($"SELECT label FROM pg_seclabels WHERE objtype = 'role' AND objname = '{role}'");

    /// <summary>
    /// Runs the masking rule of a column. PostgreSQL accepts a label when its function doesn't exist, so the label alone proves nothing.
    /// </summary>
    private string Masked(string column, string table = "users")
    {
        var rule = Scalar<string>($"SELECT masking_filter FROM anon.pg_masking_rules WHERE attrelid = '{table}'::regclass AND attname = '{column}'");
        rule.ShouldNotBeNull($"no masking rule for {table}.{column}");
        return Scalar<string>($"SELECT ({rule})::text FROM {table}");
    }

#if !NETFRAMEWORK
    private sealed class PasswordSource : DynamicPassword.IPasswordSource
    {
        private readonly string _password;

        public PasswordSource(string password) => _password = password;

        public int Requests { get; private set; }

        public string GetPassword()
        {
            Requests++;
            return _password;
        }

        public System.Threading.Tasks.ValueTask<string> GetPasswordAsync(System.Threading.CancellationToken cancellationToken) => new(GetPassword());
    }
#endif
}
