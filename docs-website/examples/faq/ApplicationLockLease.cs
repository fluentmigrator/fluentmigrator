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

namespace DocsExamples.Faq.ApplicationLocker;

using FluentMigrator.Runner;

using Microsoft.Extensions.DependencyInjection;

public static class LatestVersion
{
    public static long Get(IServiceScope scope)
    {
        #region ApplicationLockLease
        using (scope.ServiceProvider.GetRequiredService<IApplicationLockLease>().Enter())
        {
            // Resolving IVersionLoader creates the version table if it doesn't exist
            var versionLoader = scope.ServiceProvider.GetRequiredService<IVersionLoader>();
            return versionLoader.VersionInfo.Latest();
        }
        #endregion ApplicationLockLease
    }
}
