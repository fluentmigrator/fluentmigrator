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

namespace DocsExamples.BrokenModules.FindBrokenModules;

#region FindBrokenModules
using System;
using System.Collections.Generic;
using System.Linq;

using FluentMigrator;
using FluentMigrator.Opinions.SqlServer;

[Migration(20241206100000)]
public class DropMiddleName : Migration
{
    public override void Up()
    {
        IReadOnlyList<ModuleProblem> before = null;
        Execute.WithConnection((connection, transaction) =>
            before = ModuleChecker.Check(connection, transaction).Broken);

        Delete.Column("MiddleName").FromTable("Users");

        Execute.WithConnection((connection, transaction) =>
        {
            // Ignore what was broken before this migration.
            var broken = ModuleChecker.Check(connection, transaction).Broken.Except(before).ToList();
            if (broken.Count > 0)
            {
                throw new InvalidOperationException(string.Join(Environment.NewLine, broken));
            }
        });
    }

    public override void Down()
    {
        Create.Column("MiddleName").OnTable("Users").AsString(50).Nullable();
    }
}
#endregion FindBrokenModules
