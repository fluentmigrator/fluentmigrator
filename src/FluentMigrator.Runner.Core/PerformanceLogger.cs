#region License
//
// Copyright (c) 2026, Fluent Migrator Project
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

namespace FluentMigrator.Runner
{
    // Each scope owns its stopwatch so expression timing cannot restart migration timing.
    internal sealed class PerformanceLogger : IDisposable
    {
        private readonly StopWatch _stopWatch = new StopWatch();
        private readonly Action<TimeSpan> _logElapsedTime;
        private bool _disposed;

        public PerformanceLogger(Action<TimeSpan> logElapsedTime)
        {
            _logElapsedTime = logElapsedTime ?? throw new ArgumentNullException(nameof(logElapsedTime));
            _stopWatch.Start();
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _stopWatch.Stop();
            _logElapsedTime(_stopWatch.ElapsedTime());
        }
    }
}
