using ShipManagement.Core.Exceptions;
using ShipManagement.Infrastructure.Data;

namespace ShipManagement.UnitTests.Infrastructure;

public class SqlErrorTranslatorTests
{
    private static readonly Exception Source = new("source");

    [Theory]
    [InlineData(50400, typeof(InvalidInputException))]
    [InlineData(50404, typeof(NotFoundException))]
    [InlineData(50409, typeof(ConflictException))]
    public void Errors_raised_by_procedures_keep_their_message(int number, Type expected)
    {
        var translated = SqlErrorTranslator.Translate(new SqlErrorInfo(number, Severity: 16, "Readable message."), Source);

        Assert.IsType(expected, translated);
        Assert.Equal("Readable message.", translated!.Message);
        Assert.Same(Source, translated.InnerException);
    }

    [Theory]
    [InlineData(-2)]
    [InlineData(53)]
    [InlineData(4060)]
    [InlineData(18456)]
    [InlineData(40613)]
    public void Connection_errors_become_unavailable_without_leaking_details(int number)
    {
        var translated = SqlErrorTranslator.Translate(
            new SqlErrorInfo(number, Severity: 11, "Login failed for user 'secret'."), Source);

        Assert.IsType<DatabaseUnavailableException>(translated);
        Assert.DoesNotContain("secret", translated.Message);
    }

    [Fact]
    public void Fatal_severity_becomes_unavailable() =>
        Assert.IsType<DatabaseUnavailableException>(
            SqlErrorTranslator.Translate(new SqlErrorInfo(Number: 12345, Severity: 20, "Broken."), Source));

    [Theory]
    [InlineData(208)]
    [InlineData(229)]
    [InlineData(547)]
    [InlineData(2627)]
    [InlineData(8134)]
    public void Other_errors_are_not_translated(int number) =>
        Assert.Null(SqlErrorTranslator.Translate(new SqlErrorInfo(number, Severity: 16, "Internal detail."), Source));
}
