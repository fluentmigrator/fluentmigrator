#region License
//
// Copyright (c) 2018, Fluent Migrator Project
//
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
//
//   http://www.apache.org/licenses/LICENSE-2.0
//
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.
//
#endregion

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;

using FluentMigrator.Expressions;
using FluentMigrator.Runner.Conventions;
using FluentMigrator.Runner.Exceptions;
using FluentMigrator.Validation;

using JetBrains.Annotations;

using Microsoft.Extensions.Logging;

namespace FluentMigrator.Runner
{
    /// <summary>
    /// Provides functionality to validate migration expressions and apply conventions to them.
    /// This class ensures that all migration expressions implementing the <see cref="IMigrationExpressionValidator"/> interface
    /// are validated according to the specified conventions and validators.
    /// </summary>
    /// <remarks>
    /// <seealso cref="IValidationChildren"/> can be used on properties of migration expressions to validate child objects.
    /// </remarks>
    public class MigrationValidator
    {
        [CanBeNull]
        private readonly ILogger _logger;

        [CanBeNull]
        private readonly IConventionSet _conventions;

        [NotNull]
        private readonly IMigrationExpressionValidator _validator;

        /// <summary>
        /// Initializes a new instance of the <see cref="MigrationValidator"/> class.
        /// </summary>
        /// <param name="logger">The logger used for logging validation messages.</param>
        /// <param name="conventions">The set of conventions to be applied to migration expressions.</param>
        /// <param name="validator">
        /// An optional migration expression validator. If not provided, a default implementation of 
        /// <see cref="IMigrationExpressionValidator"/> will be used.
        /// </param>
        /// <remarks>
        /// This constructor ensures that migration expressions are validated and conventions are applied
        /// according to the provided <paramref name="conventions"/> and <paramref name="validator"/>.
        /// </remarks>
        internal MigrationValidator(
            [NotNull] ILogger logger,
            [NotNull] IConventionSet conventions,
            [CanBeNull] IMigrationExpressionValidator validator = null)
        {
            _logger = logger;
            _conventions = conventions;
            _validator = validator ?? new DefaultMigrationExpressionValidator(serviceProvider: null);
        }

        // ReSharper disable once UnusedMember.Global
        /// <summary>
        /// Initializes a new instance of the <see cref="MigrationValidator"/> class.
        /// </summary>
        /// <param name="logger">
        /// The logger instance used to log validation and convention application details.
        /// </param>
        /// <param name="conventions">
        /// The set of conventions to be applied to migration expressions.
        /// </param>
        /// <param name="validator">
        /// An optional migration expression validator. If not provided, a default validator will be used.
        /// </param>
        public MigrationValidator(
            [NotNull] ILogger<MigrationValidator> logger,
            [NotNull] IConventionSet conventions,
            [CanBeNull] IMigrationExpressionValidator validator = null)
        {
            _logger = logger;
            _conventions = conventions;
            _validator = validator ?? new DefaultMigrationExpressionValidator(serviceProvider: null);
        }

        /// <summary>
        /// Applies conventions to each migration expression and validates each expression that has implemented the ICanBeValidated interface.
        /// It throws an InvalidMigrationException exception if validation fails.
        /// </summary>
        /// <param name="migration">The current migration being run</param>
        /// <param name="expressions">All the expressions contained in the up or down action</param>
        /// <remarks>
        /// The expressions the conventions return are validated, but the caller keeps the original
        /// ones, so a convention that returns a new expression instead of changing the one it gets
        /// is lost when the caller executes them. Apply the conventions with
        /// <c>expressions.Apply(conventions)</c>, then validate and execute the result.
        /// </remarks>
        [Obsolete("The expressions the conventions return are not given back to the caller. Apply the conventions with expressions.Apply(conventions), then pass the result to ValidateExpressions and execute it.")]
        public void ApplyConventionsToAndValidateExpressions(IMigration migration, IEnumerable<IMigrationExpression> expressions)
        {
            ValidateExpressions(migration, expressions.Apply(_conventions));
        }

        /// <summary>
        /// Validates each migration expression that has implemented the ICanBeValidated interface.
        /// It throws an <see cref="InvalidMigrationException"/> exception if validation fails.
        /// </summary>
        /// <param name="migration">The current migration being run</param>
        /// <param name="expressions">All the expressions contained in the up or down action</param>
        public void ValidateExpressions(IMigration migration, IEnumerable<IMigrationExpression> expressions)
        {
            var errorMessageBuilder = new StringBuilder();

            foreach (var expression in expressions)
            {
                var errors = new Collection<string>();
                foreach (var result in _validator.Validate(expression))
                {
                    errors.Add(result.ErrorMessage);
                }

                if (errors.Count > 0)
                {
                    AppendError(errorMessageBuilder, expression.GetType().Name, string.Join(" ", errors.ToArray()));
                }
            }

            if (errorMessageBuilder.Length > 0)
            {
                var errorMessage = errorMessageBuilder.ToString();
                var migrationName = (migration as IInlineStepMigration)?.MigrationType.Name ?? migration.GetType().Name;
                _logger?.LogError("The migration {0} contained the following Validation Error(s): {1}", migrationName, errorMessage);
                throw new InvalidMigrationException(migration, errorMessage);
            }
        }

        private void AppendError(StringBuilder builder, string expressionType, string errors)
        {
            builder.AppendFormat("{0}: {1}{2}", expressionType, errors, Environment.NewLine);
        }
    }
}
