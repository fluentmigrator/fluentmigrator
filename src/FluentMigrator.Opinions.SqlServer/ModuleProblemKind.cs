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

namespace FluentMigrator.Opinions.SqlServer
{
    /// <summary>
    /// The kinds of problems that <see cref="ModuleChecker"/> finds.
    /// </summary>
    public enum ModuleProblemKind
    {
        /// <summary>
        /// The module refers to an object that doesn't exist, or to a synonym for an object that doesn't exist.
        /// </summary>
        MissingObject,

        /// <summary>
        /// SQL Server can't resolve a statement of the module. The usual cause is a missing column.
        /// </summary>
        UnresolvedStatement,

        /// <summary>
        /// The module, or something that it refers to, can't be checked. For example, it refers to a linked server.
        /// </summary>
        NotChecked,
    }
}
