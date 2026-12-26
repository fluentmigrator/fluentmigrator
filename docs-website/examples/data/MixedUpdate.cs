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

namespace DocsExamples.Data.MixedUpdate;

#region MixedUpdate
using System;
using System.Collections.Generic;

using FluentMigrator;

[Migration(202401151004)]
public class MixedUpdateOperations : Migration
{
    public override void Up()
    {
        // Use anonymous object for known, static values
        Update.Table("Users")
            .Set(new { Status = "Active" })
            .Where(BuildDynamicCriteria());  // Use dictionary for dynamic criteria
    }

    public override void Down() { }

    private Dictionary<string, object> BuildDynamicCriteria()
    {
        var criteria = new Dictionary<string, object>();

        // Add criteria based on runtime conditions
        if (DateTime.Now.DayOfWeek == DayOfWeek.Monday)
        {
            criteria["Department"] = "Sales";
        }
        else
        {
            criteria["Department"] = "Marketing";
        }

        return criteria;
    }
}
#endregion MixedUpdate
