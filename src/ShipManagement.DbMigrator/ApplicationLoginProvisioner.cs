using Microsoft.Data.SqlClient;

namespace ShipManagement.DbMigrator;

/// <summary>
/// Creates the SQL login the API connects with and adds it to the execute-only role.
/// Needed where Windows authentication is unavailable, such as Docker.
/// </summary>
public static class ApplicationLoginProvisioner
{
    // The parameters ProvisionSql reads.
    private const string LoginNameParameter = "@LoginName";
    private const string PasswordParameter = "@Password";

    // CREATE LOGIN does not accept parameters, so the statement is built in T-SQL with
    // QUOTENAME, which returns NULL for anything it cannot quote safely.
    private const string ProvisionSql = """
        DECLARE @QuotedName NVARCHAR(258) = QUOTENAME(@LoginName);
        DECLARE @QuotedPassword NVARCHAR(258) = QUOTENAME(@Password, '''');
        DECLARE @Sql NVARCHAR(MAX);

        IF @QuotedName IS NULL OR @QuotedPassword IS NULL
            THROW 50400, 'Login name or password cannot be quoted safely.', 1;

        IF SUSER_ID(@LoginName) IS NULL
            SET @Sql = N'CREATE LOGIN ' + @QuotedName + N' WITH PASSWORD = N' + @QuotedPassword + N';';
        ELSE
            SET @Sql = N'ALTER LOGIN ' + @QuotedName + N' WITH PASSWORD = N' + @QuotedPassword + N';';
        EXEC sys.sp_executesql @Sql;

        IF DATABASE_PRINCIPAL_ID(@LoginName) IS NULL
        BEGIN
            SET @Sql = N'CREATE USER ' + @QuotedName + N' FOR LOGIN ' + @QuotedName + N';';
            EXEC sys.sp_executesql @Sql;
        END;

        SET @Sql = N'ALTER ROLE ship_api_executor ADD MEMBER ' + @QuotedName + N';';
        EXEC sys.sp_executesql @Sql;
        """;

    public static void Provision(string connectionString, string loginName, string password)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(loginName);
        ArgumentException.ThrowIfNullOrWhiteSpace(password);

        using var connection = new SqlConnection(connectionString);
        connection.Open();

        using var command = new SqlCommand(ProvisionSql, connection);
        command.Parameters.Add(LoginNameParameter, System.Data.SqlDbType.NVarChar, 128).Value = loginName;
        command.Parameters.Add(PasswordParameter, System.Data.SqlDbType.NVarChar, 128).Value = password;
        command.ExecuteNonQuery();
    }
}
