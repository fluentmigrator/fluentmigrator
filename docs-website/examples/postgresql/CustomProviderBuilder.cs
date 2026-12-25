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

namespace DocsExamples.PostgreSql.CustomProvider;

#region CustomProviderBuilder
using FluentMigrator.Builder.SecurityLabel;

/// <summary>
/// Custom security label builder for SELinux PostgreSQL (sepgsql).
/// </summary>
public class SepgsqlLabelBuilder : SecurityLabelSyntaxBuilderBase
{
    // Required: Define the provider name used in the SECURITY LABEL statement
    public override string ProviderName => "sepgsql";

    // Add strongly-typed methods for common label patterns
    public SepgsqlLabelBuilder SystemObject()
    {
        return WithSecurityLevel("system_u", "sepgsql_table_t", "s0");
    }

    // An SELinux label is user:role:type:level. The role of an object is always object_r
    public SepgsqlLabelBuilder WithSecurityLevel(string user, string type, string level)
    {
        RawLabel($"{user}:object_r:{type}:{level}");
        return this;
    }
}
#endregion CustomProviderBuilder
