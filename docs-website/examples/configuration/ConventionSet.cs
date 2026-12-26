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

namespace DocsExamples.Configuration.ConventionSet;

using FluentMigrator;

using Microsoft.Extensions.DependencyInjection;

#region ConventionSet
using System.Collections.Generic;

using FluentMigrator.Expressions;
using FluentMigrator.Runner;
using FluentMigrator.Runner.Conventions;

public class YourConventionSet : IConventionSet
{
    public YourConventionSet()
    {
        // Start with the defaults, and replace what you need
        var defaults = new DefaultConventionSet();

        ForeignKeyConventions = new List<IForeignKeyConvention>
        {
            new ShortForeignKeyNameConvention(),
            defaults.SchemaConvention,
        };
        CheckConstraintConventions = new List<ICheckConstraintConvention>
        {
            new LowerCaseCheckNameConvention(),
        };

        ColumnsConventions = defaults.ColumnsConventions;
        ConstraintConventions = defaults.ConstraintConventions;
        IndexConventions = defaults.IndexConventions;
        SequenceConventions = defaults.SequenceConventions;
        AutoNameConventions = defaults.AutoNameConventions;
        SchemaConvention = defaults.SchemaConvention;
        RootPathConvention = defaults.RootPathConvention;
    }

    public IRootPathConvention RootPathConvention { get; }

    public DefaultSchemaConvention SchemaConvention { get; }

    public IList<IColumnsConvention> ColumnsConventions { get; }

    public IList<IConstraintConvention> ConstraintConventions { get; }

    public IList<ICheckConstraintConvention> CheckConstraintConventions { get; }

    public IList<IForeignKeyConvention> ForeignKeyConventions { get; }

    public IList<IIndexConvention> IndexConventions { get; }

    public IList<ISequenceConvention> SequenceConventions { get; }

    public IList<IAutoNameConvention> AutoNameConventions { get; }
}

/// <summary>Leaves the referenced table out: FK_Orders_CustomerId.</summary>
public class ShortForeignKeyNameConvention : IForeignKeyConvention
{
    public IForeignKeyExpression Apply(IForeignKeyExpression expression)
    {
        var foreignKey = expression.ForeignKey;
        if (string.IsNullOrEmpty(foreignKey.Name))
        {
            foreignKey.Name = "FK_" + foreignKey.ForeignTable + "_" + string.Join("_", foreignKey.ForeignColumns);
        }

        return expression;
    }
}
#endregion ConventionSet

#region LowerCaseCheckName
public class LowerCaseCheckNameConvention : ICheckConstraintConvention
{
    public ICheckConstraintExpression Apply(ICheckConstraintExpression expression)
    {
        var constraint = expression.Constraint;
        if (constraint != null && string.IsNullOrEmpty(constraint.ConstraintName) && constraint.Columns.Count > 0)
        {
            constraint.ConstraintName = ("ck_" + constraint.TableName + "_" +
                string.Join("_", constraint.Columns)).ToLowerInvariant();
        }

        return expression;
    }
}
#endregion LowerCaseCheckName

public static class MigrationServices
{
    public static void Configure(IServiceCollection services)
    {
        #region RegisterConventionSet
        services.AddSingleton<IConventionSet, YourConventionSet>();
        #endregion RegisterConventionSet
    }
}

[Migration(20241210100600)]
public class MyMigration : AutoReversingMigration
{
    public override void Up()
    {
        Create.Table("Customers").WithColumn("Id").AsInt32().NotNullable().PrimaryKey();
        Create.Table("Orders")
            .WithColumn("CustomerId").AsInt32().NotNullable().Indexed()
            .WithColumn("Number").AsInt32().NotNullable().Unique()
            .WithColumn("Year").AsInt32().NotNullable();
        Create.ForeignKey().FromTable("Orders").ForeignColumn("CustomerId").ToTable("Customers").PrimaryColumn("Id");
        Create.UniqueConstraint().OnTable("Orders").Column("Year");
        Create.Check().OnTable("Orders").Columns("Year").Condition("\"Year\" > 2000");
    }
}
