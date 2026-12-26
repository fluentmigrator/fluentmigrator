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

#region ApplicationLocker
using System;
using System.Data;
using System.Threading;
using System.Threading.Tasks;

using FluentMigrator.Runner;
using FluentMigrator.Runner.Initialization;

using Microsoft.Data.SqlClient;

public sealed class SqlServerApplicationLocker : IApplicationLocker
{
    private const string Resource = "MyApp.Migrations";
    private readonly string _connectionString;

    public SqlServerApplicationLocker(IConnectionStringAccessor connectionStringAccessor)
        => _connectionString = connectionStringAccessor.ConnectionString;

    public IDisposable AcquireLock(CancellationToken cancellationToken)
    {
        var connection = new SqlConnection(_connectionString);
        try
        {
            connection.Open();
            using var command = CreateGetAppLock(connection);

            // Wait on the server one second at a time and check the token in between. Cancellation (and
            // AcquireTimeout) then takes effect within a second as an OperationCanceledException, without
            // cancelling a running command, which surfaces as a provider-specific exception instead.
            do
            {
                cancellationToken.ThrowIfCancellationRequested();
                command.ExecuteNonQuery();
            }
            while (!IsGranted(command));

            return new Handle(connection);
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    public async ValueTask<IAsyncDisposable> AcquireLockAsync(CancellationToken cancellationToken)
    {
        var connection = new SqlConnection(_connectionString);
        try
        {
            await connection.OpenAsync(cancellationToken);
            using var command = CreateGetAppLock(connection);
            do
            {
                cancellationToken.ThrowIfCancellationRequested();
                await command.ExecuteNonQueryAsync();
            }
            while (!IsGranted(command));

            return new Handle(connection);
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    private static SqlCommand CreateGetAppLock(SqlConnection connection)
    {
        var command = new SqlCommand("sp_getapplock", connection) { CommandType = CommandType.StoredProcedure };
        command.Parameters.AddWithValue("@Resource", Resource);
        command.Parameters.AddWithValue("@LockMode", "Exclusive");
        command.Parameters.AddWithValue("@LockOwner", "Session");
        command.Parameters.AddWithValue("@LockTimeout", 1000);
        command.Parameters.Add(new SqlParameter("@Result", SqlDbType.Int) { Direction = ParameterDirection.ReturnValue });
        return command;
    }

    private static bool IsGranted(SqlCommand command)
    {
        // 0 or 1: granted. -1: timed out, so wait again. Anything else is an error.
        var result = (int)command.Parameters["@Result"].Value;
        if (result == -1)
        {
            return false;
        }

        if (result < 0)
        {
            throw new InvalidOperationException($"sp_getapplock returned {result}.");
        }

        return true;
    }

    private sealed class Handle : IDisposable, IAsyncDisposable
    {
        private SqlConnection _connection;

        public Handle(SqlConnection connection) => _connection = connection;

        public void Dispose()
        {
            var connection = Interlocked.Exchange(ref _connection, null);
            if (connection == null) return;
            using (connection)
            using (var release = new SqlCommand("sp_releaseapplock", connection) { CommandType = CommandType.StoredProcedure })
            {
                release.Parameters.AddWithValue("@Resource", Resource);
                release.Parameters.AddWithValue("@LockOwner", "Session");
                release.ExecuteNonQuery();
            }
        }

        public ValueTask DisposeAsync()
        {
            Dispose();
            return default;
        }
    }
}
#endregion ApplicationLocker
