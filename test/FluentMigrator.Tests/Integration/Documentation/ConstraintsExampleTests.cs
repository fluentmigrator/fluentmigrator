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

using DocsExamples.Constraints.AddConstraint;
using DocsExamples.Constraints.CompositeUnique;
using DocsExamples.Constraints.DefaultCheckName;
using DocsExamples.Constraints.DefaultValues;
using DocsExamples.Constraints.NamedCheck;
using DocsExamples.Constraints.RemoveConstraint;
using DocsExamples.Constraints.SingleColumnUnique;
using DocsExamples.Constraints.ValidateCheck;

using NUnit.Framework;

using Shouldly;

namespace FluentMigrator.Tests.Integration.Documentation;

/// <summary>The examples of <c>docs-website/basics/constraints.md</c>.</summary>
public class ConstraintsExampleTests : DocumentationExampleTestBase
{
    public ConstraintsExampleTests(string databaseType)
        : base(databaseType)
    {
    }

    [Test]
    public void SingleColumnUnique()
    {
        MigrateUp<SingleColumnUnique>();
        Sql("INSERT INTO \"Users\" (\"Username\", \"Email\") VALUES ('ada', 'ada@example.com')");
        ShouldFail("INSERT INTO \"Users\" (\"Username\", \"Email\") VALUES ('ada', 'other@example.com')", "UQ_Users_Username");
        ShouldFail("INSERT INTO \"Users\" (\"Username\", \"Email\") VALUES ('other', 'ada@example.com')", "UQ_Users_Email");

        Rollback<SingleColumnUnique>();
        Count("TABLES", "TABLE_NAME = 'Users'").ShouldBe(0);
    }

    [Test]
    public void CompositeUnique()
    {
        MigrateUp<CompositeUnique>();
        Sql("INSERT INTO \"OrderItems\" VALUES (1, 1, 1, 1), (1, 2, 1, 1), (2, 1, 1, 1)");
        ShouldFail("INSERT INTO \"OrderItems\" VALUES (1, 1, 5, 5)", "UQ_OrderItems_OrderId_ProductId");

        Rollback<CompositeUnique>();
        Count("TABLES", "TABLE_NAME = 'OrderItems'").ShouldBe(0);
    }

    [Test]
    public void NamedCheck()
    {
        Sql("CREATE SCHEMA sales");
        Sql("CREATE TABLE sales.order_items (quantity int)");

        MigrateUp<NamedCheckMigration>();
        Sql("INSERT INTO sales.order_items VALUES (1)");
        ShouldFail("INSERT INTO sales.order_items VALUES (0)", "ck_order_items_quantity");

        Rollback<NamedCheckMigration>();
        Sql("INSERT INTO sales.order_items VALUES (0)");
    }

    [Test]
    public void DefaultCheckName()
    {
        Sql("CREATE TABLE bookings (starts_at date, ends_at date)");

        MigrateUp<DefaultCheckNameMigration>();
        Sql("INSERT INTO bookings VALUES ('2024-01-01', '2024-01-02')");
        ShouldFail("INSERT INTO bookings VALUES ('2024-01-02', '2024-01-01')", "CK_bookings_starts_at_ends_at");

        Rollback<DefaultCheckNameMigration>();
        Sql("INSERT INTO bookings VALUES ('2024-01-02', '2024-01-01')");
    }

    [Test]
    public void ValidateCheck()
    {
        Sql("CREATE TABLE order_items (id int, quantity int)");
        Sql("INSERT INTO order_items VALUES (1, 5), (2, 0)");

        MigrateUp<AddQuantityCheck>(20241203100500);
        Scalar<int>("SELECT quantity FROM order_items WHERE id = 2").ShouldBe(0);
        ShouldFail("INSERT INTO order_items VALUES (3, 0)", "ck_order_items_quantity");
        IsValidated().ShouldBeFalse();

        MigrateUp<ValidateQuantityCheck>();
        CheckRows();
        IsValidated().ShouldBeTrue();

        Rollback<ValidateQuantityCheck>();
        CheckRows();

        Rollback<AddQuantityCheck>();
        Sql("INSERT INTO order_items VALUES (3, 0)");

        void CheckRows()
        {
            Scalar<int>("SELECT quantity FROM order_items WHERE id = 1").ShouldBe(5);
            Scalar<int>("SELECT quantity FROM order_items WHERE id = 2").ShouldBe(1);
        }

        bool IsValidated()
            => Scalar<int>(IsSqlServer
                ? "SELECT COUNT(*) FROM sys.check_constraints WHERE name = 'ck_order_items_quantity' AND is_not_trusted = 0"
                : "SELECT COUNT(*) FROM pg_constraint WHERE conname = 'ck_order_items_quantity' AND convalidated") == 1;
    }

    [Test]
    public void DefaultValues()
    {
        MigrateUp<DefaultConstraints>();
        Sql("INSERT INTO \"Products\" (\"Name\") VALUES ('Chair')");
        Scalar<int>($"SELECT COUNT(*) FROM \"Products\" WHERE \"IsActive\" = {True} AND \"CreatedAt\" IS NOT NULL AND \"Quantity\" = 0").ShouldBe(1);

        Rollback<DefaultConstraints>();
        Count("TABLES", "TABLE_NAME = 'Products'").ShouldBe(0);
    }

    [Test]
    public void AddConstraint()
    {
        Sql("CREATE TABLE \"Users\" (\"Email\" varchar(50) NOT NULL)");
        Sql("INSERT INTO \"Users\" VALUES ('ada@example.com')");

        MigrateUp<AddConstraintsToExistingTable>();
        ShouldFail("INSERT INTO \"Users\" VALUES ('ada@example.com')", "UQ_Users_Email");

        Rollback<AddConstraintsToExistingTable>();
        Sql("INSERT INTO \"Users\" VALUES ('ada@example.com')");
    }

    [Test]
    public void RemoveConstraint()
    {
        Sql("CREATE TABLE \"Users\" (\"Email\" varchar(50) NOT NULL, CONSTRAINT \"UQ_Users_Email\" UNIQUE (\"Email\"))");
        Sql("INSERT INTO \"Users\" VALUES ('ada@example.com')");

        MigrateUp<RemoveConstraints>();
        Count("TABLE_CONSTRAINTS", "CONSTRAINT_NAME = 'UQ_Users_Email'").ShouldBe(0);

        Rollback<RemoveConstraints>();
        ShouldFail("INSERT INTO \"Users\" VALUES ('ada@example.com')", "UQ_Users_Email");
    }

    private void ShouldFail(string sql, string constraint) => Should.Throw<Exception>(() => Sql(sql)).Message.ShouldContain(constraint);
}
