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
using System.Linq;

namespace FluentMigrator.Opinions.SqlServer
{
    /// <summary>
    /// The result of <see cref="ModuleChecker.Check"/>.
    /// </summary>
    public sealed class ModuleCheckResult
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="ModuleCheckResult"/> class.
        /// </summary>
        /// <param name="problems">The problems of all modules</param>
        public ModuleCheckResult(IEnumerable<ModuleProblem> problems)
        {
            var list = (problems ?? throw new ArgumentNullException(nameof(problems))).ToList();
            Broken = list.Where(p => p.Kind != ModuleProblemKind.NotChecked).ToList().AsReadOnly();
            NotChecked = list.Where(p => p.Kind == ModuleProblemKind.NotChecked).ToList().AsReadOnly();
        }

        /// <summary>
        /// Gets the problems of the broken modules, ordered by module. A module can have more than one.
        /// </summary>
        public IReadOnlyList<ModuleProblem> Broken { get; }

        /// <summary>
        /// Gets what can't be checked, ordered by module.
        /// </summary>
        public IReadOnlyList<ModuleProblem> NotChecked { get; }
    }
}
