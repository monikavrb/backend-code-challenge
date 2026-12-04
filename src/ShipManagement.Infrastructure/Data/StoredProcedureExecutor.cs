using System.Data;
using Dapper;
using Microsoft.Data.SqlClient;
using ShipManagement.Core.Models;

namespace ShipManagement.Infrastructure.Data;

/// <summary>
/// The only way the application reaches the database. Every command is a stored procedure
/// with typed parameters; no SQL text is ever sent.
/// </summary>
public sealed class StoredProcedureExecutor(SqlConnectionFactory connectionFactory)
{
    static StoredProcedureExecutor() => SqlMapper.AddTypeHandler(new DateOnlyTypeHandler());

    public Task<T> QuerySingleAsync<T>(string procedure, object parameters, CancellationToken cancellationToken) =>
        RunAsync(
            connection => connection.QuerySingleAsync<T>(Command(procedure, parameters, cancellationToken)),
            cancellationToken);

    public Task<IReadOnlyList<T>> QueryListAsync<T>(
        string procedure, object? parameters, CancellationToken cancellationToken) =>
        RunAsync<IReadOnlyList<T>>(
            async connection => (await connection.QueryAsync<T>(Command(procedure, parameters, cancellationToken))).AsList(),
            cancellationToken);

    public Task ExecuteAsync(string procedure, object parameters, CancellationToken cancellationToken) =>
        RunAsync(
            connection => connection.ExecuteAsync(Command(procedure, parameters, cancellationToken)),
            cancellationToken);

    public Task<PagedResult<T>> QueryPageAsync<T>(
        string procedure, object? parameters, PageRequest page, CancellationToken cancellationToken)
    {
        var allParameters = new DynamicParameters(parameters);
        allParameters.Add(StoredProcedures.Parameters.PageNumber, page.PageNumber, DbType.Int32);
        allParameters.Add(StoredProcedures.Parameters.PageSize, page.PageSize, DbType.Int32);
        allParameters.Add(
            StoredProcedures.Parameters.TotalCount, dbType: DbType.Int32, direction: ParameterDirection.Output);

        return RunAsync(
            async connection =>
            {
                var rows = await connection.QueryAsync<T>(Command(procedure, allParameters, cancellationToken));
                return new PagedResult<T>
                {
                    Items = rows.AsList(),
                    PageNumber = page.PageNumber,
                    PageSize = page.PageSize,
                    TotalCount = allParameters.Get<int>(StoredProcedures.Parameters.TotalCount),
                };
            },
            cancellationToken);
    }

    public Task<(THeader Header, IReadOnlyList<TRow> Rows)> QueryHeaderAndRowsAsync<THeader, TRow>(
        string procedure, object parameters, CancellationToken cancellationToken) =>
        RunAsync(
            async connection =>
            {
                await using var results = await connection.QueryMultipleAsync(
                    Command(procedure, parameters, cancellationToken));

                var header = await results.ReadSingleAsync<THeader>();
                IReadOnlyList<TRow> rows = (await results.ReadAsync<TRow>()).AsList();
                return (header, rows);
            },
            cancellationToken);

    private static CommandDefinition Command(string procedure, object? parameters, CancellationToken cancellationToken) =>
        new(procedure, parameters, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken);

    private async Task<TResult> RunAsync<TResult>(
        Func<SqlConnection, Task<TResult>> operation, CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = connectionFactory.Create();
            await connection.OpenAsync(cancellationToken);
            return await operation(connection);
        }
        catch (SqlException exception) when (cancellationToken.IsCancellationRequested)
        {
            throw new OperationCanceledException("The database call was cancelled.", exception, cancellationToken);
        }
        catch (SqlException exception)
        {
            var translated = SqlErrorTranslator.Translate(
                new SqlErrorInfo(exception.Number, exception.Class, exception.Message), exception);

            if (translated is null)
            {
                throw;
            }

            throw translated;
        }
    }

    private sealed class DateOnlyTypeHandler : SqlMapper.TypeHandler<DateOnly>
    {
        public override DateOnly Parse(object value) => value switch
        {
            DateOnly date => date,
            DateTime dateTime => DateOnly.FromDateTime(dateTime),
            _ => throw new DataException($"Cannot convert {value.GetType().Name} to a date."),
        };

        public override void SetValue(IDbDataParameter parameter, DateOnly value)
        {
            parameter.DbType = DbType.Date;
            parameter.Value = value.ToDateTime(TimeOnly.MinValue);
        }
    }
}
