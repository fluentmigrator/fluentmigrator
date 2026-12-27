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

namespace FluentMigrator.Opinions.SqlServer
{
    /// <summary>
    /// A problem in a module: a stored procedure, view, function or trigger.
    /// </summary>
    /// <remarks>
    /// Two instances are equal if they describe the same problem, so <c>after.Broken.Except(before.Broken)</c> returns
    /// what broke between two checks.
    /// </remarks>
    public sealed class ModuleProblem : IEquatable<ModuleProblem>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="ModuleProblem"/> class.
        /// </summary>
        /// <param name="module">The quoted name of the module</param>
        /// <param name="moduleType">The type of the module, as in <c>sys.objects.type_desc</c></param>
        /// <param name="kind">The kind of the problem</param>
        /// <param name="referencedName">The quoted name that the module refers to, or <c>null</c> if it isn't known</param>
        /// <param name="message">The description of the problem</param>
        public ModuleProblem(string module, string moduleType, ModuleProblemKind kind, string referencedName, string message)
        {
            Module = module ?? throw new ArgumentNullException(nameof(module));
            ModuleType = moduleType ?? throw new ArgumentNullException(nameof(moduleType));
            Kind = kind;
            ReferencedName = referencedName;
            Message = message ?? throw new ArgumentNullException(nameof(message));
        }

        /// <summary>
        /// Gets the quoted name of the module, such as <c>[dbo].[GetOrders]</c>. A database trigger has no schema.
        /// </summary>
        public string Module { get; }

        /// <summary>
        /// Gets the type of the module, such as <c>SQL_STORED_PROCEDURE</c>.
        /// </summary>
        public string ModuleType { get; }

        /// <summary>
        /// Gets the kind of the problem.
        /// </summary>
        public ModuleProblemKind Kind { get; }

        /// <summary>
        /// Gets the quoted name that the module refers to, with the parts that the module uses, such as <c>[dbo].[Orders]</c>.
        /// It is <c>null</c> if the problem isn't about a single object, or if SQL Server describes it only in the message.
        /// </summary>
        public string ReferencedName { get; }

        /// <summary>
        /// Gets the description of the problem, such as <c>[dbo].[Orders] doesn't exist</c> or <c>Invalid column name 'Total'.</c>
        /// </summary>
        public string Message { get; }

        /// <inheritdoc />
        public bool Equals(ModuleProblem other)
            => other != null
                && Module == other.Module
                && ModuleType == other.ModuleType
                && Kind == other.Kind
                && ReferencedName == other.ReferencedName
                && Message == other.Message;

        /// <inheritdoc />
        public override bool Equals(object obj) => Equals(obj as ModuleProblem);

        /// <inheritdoc />
        public override int GetHashCode()
        {
            unchecked
            {
                return (Module.GetHashCode() * 397) ^ Message.GetHashCode();
            }
        }

        /// <inheritdoc />
        public override string ToString() => $"{Module} ({ModuleType}): {Message}";
    }
}
