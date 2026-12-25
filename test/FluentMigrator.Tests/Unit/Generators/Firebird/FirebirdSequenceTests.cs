using System;

using FluentMigrator.Expressions;
using FluentMigrator.Model;
using FluentMigrator.Runner.Processors.Firebird;
using FluentMigrator.Runner.Generators.Firebird;
using NUnit.Framework;

using Shouldly;

namespace FluentMigrator.Tests.Unit.Generators.Firebird
{
    [TestFixture]
    public class FirebirdSequenceTests : BaseSequenceTests
    {
        protected FirebirdGenerator Generator;

        [SetUp]
        public void Setup()
        {
            Generator = new FirebirdGenerator(FirebirdOptions.StandardBehaviour());
        }

        [Test]
        public override void CanCreateSequenceWithCustomSchema()
        {
            var expression = GeneratorTestHelper.GetCreateSequenceExpression();
            expression.Sequence.SchemaName = "TestSchema";

            var result = Generator.Generate(expression);
            result.ShouldBe("CREATE SEQUENCE \"Sequence\";" + Environment.NewLine + "ALTER SEQUENCE \"Sequence\" RESTART WITH 2;");
        }

        [Test]
        public override void CanCreateSequenceWithDefaultSchema()
        {
            var expression = GeneratorTestHelper.GetCreateSequenceExpression();

            var result = Generator.Generate(expression);
            result.ShouldBe("CREATE SEQUENCE \"Sequence\";" + Environment.NewLine + "ALTER SEQUENCE \"Sequence\" RESTART WITH 2;");
        }

        [Test]
        public void CanCreateSequenceWithoutStartValue()
        {
            var expression = new CreateSequenceExpression { Sequence = { Name = "Sequence" } };

            var result = Generator.Generate(expression);
            result.ShouldBe("CREATE SEQUENCE \"Sequence\";");
        }

        [Test]
        public void CanCreateSequenceWithoutTheStartValueStatement()
        {
            var expression = GeneratorTestHelper.GetCreateSequenceExpression();

            var result = Generator.GenerateCreateSequence(expression);
            result.ShouldBe("CREATE SEQUENCE \"Sequence\";");
        }

        [Test]
        public override void CanDropSequenceWithCustomSchema()
        {
            var expression = GeneratorTestHelper.GetDeleteSequenceExpression();
            expression.SchemaName = "TestSchema";

            var result = Generator.Generate(expression);
            result.ShouldBe("DROP SEQUENCE \"Sequence\";");
        }

        [Test]
        public override void CanDropSequenceWithDefaultSchema()
        {
            var expression = GeneratorTestHelper.GetDeleteSequenceExpression();

            var result = Generator.Generate(expression);
            result.ShouldBe("DROP SEQUENCE \"Sequence\";");
        }

        [Test, SetCulture("nb-NO")]
        public void CanAlterSequenceStartWithNegativeValueInAnyCulture()
        {
            var sequence = new SequenceDefinition { Name = "Sequence", StartWith = -1 };

            var result = Generator.GenerateAlterSequence(sequence);
            result.ShouldBe("ALTER SEQUENCE \"Sequence\" RESTART WITH -1;");
        }
    }
}
