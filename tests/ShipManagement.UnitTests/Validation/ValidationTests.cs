using System.ComponentModel.DataAnnotations;
using ShipManagement.Core.Models;
using ShipManagement.Core.Requests;
using ShipManagement.Core.Validation;

namespace ShipManagement.UnitTests.Validation;

public class ValidationTests
{
    [Theory]
    [InlineData("0112")]
    [InlineData("0201")]
    [InlineData("0302")]
    [InlineData("0403")]
    [InlineData("0504")]
    [InlineData("0605")]
    [InlineData("0706")]
    [InlineData("0807")]
    [InlineData("0908")]
    [InlineData("1009")]
    [InlineData("1110")]
    [InlineData("1211")]
    public void Every_twelve_month_calendar_is_a_valid_fiscal_year_code(string code) =>
        Assert.True(new FiscalYearCodeAttribute().IsValid(code));

    [Theory]
    [InlineData("")]
    [InlineData("0113")]
    [InlineData("0012")]
    [InlineData("1312")]
    [InlineData("0411")]
    [InlineData("0101")]
    [InlineData("112")]
    [InlineData("01122")]
    [InlineData("01-12")]
    [InlineData("abcd")]
    [InlineData("0112\n")]
    [InlineData("٠١١٢")]
    public void Other_fiscal_year_codes_are_rejected(string code) =>
        Assert.False(new FiscalYearCodeAttribute().IsValid(code));

    [Theory]
    [InlineData("SHIP01")]
    [InlineData("a")]
    [InlineData("ABCDEFGHI9")]
    public void Alphanumeric_ship_codes_up_to_ten_characters_are_valid(string code) =>
        Assert.True(new ShipCodeAttribute().IsValid(code));

    [Theory]
    [InlineData("")]
    [InlineData("ABCDEFGHIJK")]
    [InlineData("SHIP 01")]
    [InlineData("SHIP-01")]
    [InlineData("SHIP01\n")]
    [InlineData("SHIP'--")]
    [InlineData("SHÏP01")]
    public void Other_ship_codes_are_rejected(string code) =>
        Assert.False(new ShipCodeAttribute().IsValid(code));

    [Theory]
    [InlineData("2025-01", 2025, 1)]
    [InlineData("2024-12", 2024, 12)]
    [InlineData("1900-01", 1900, 1)]
    public void Period_text_is_parsed_as_the_first_day_of_the_month(string text, int year, int month)
    {
        Assert.True(AccountPeriod.TryParse(text, out var period));
        Assert.Equal(new DateOnly(year, month, 1), period);
        Assert.Equal(text, AccountPeriod.ToText(period));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("2025-00")]
    [InlineData("2025-13")]
    [InlineData("2025-1")]
    [InlineData("202501")]
    [InlineData("2025/01")]
    [InlineData("2025-01-01")]
    [InlineData("01-2025")]
    [InlineData(" 2025-01")]
    [InlineData("0001-01")]
    public void Other_period_text_is_rejected(string? text)
    {
        Assert.False(AccountPeriod.TryParse(text, out _));
        Assert.Throws<FormatException>(() => AccountPeriod.Parse(text!));
    }

    [Fact]
    public void Missing_values_are_left_to_the_required_attribute()
    {
        Assert.True(new ShipCodeAttribute().IsValid(null));
        Assert.True(new FiscalYearCodeAttribute().IsValid(null));
        Assert.True(new AccountPeriodAttribute().IsValid(null));
    }

    [Theory]
    [InlineData(null, 5, "Name")]
    [InlineData("   ", 5, "Name")]
    [InlineData("Jane", null, "RoleId")]
    [InlineData("Jane", 0, "RoleId")]
    [InlineData("Jane", -1, "RoleId")]
    [InlineData("Jane", 256, "RoleId")]
    public void User_requests_need_a_name_and_a_role_id(string? name, int? roleId, string invalidMember) =>
        Assert.Equal([invalidMember], InvalidMembers(new CreateUserRequest { Name = name, RoleId = roleId }));

    [Theory]
    [InlineData(1)]
    [InlineData(255)]
    public void Role_id_must_fit_the_column(int roleId) =>
        Assert.Empty(InvalidMembers(new CreateUserRequest { Name = "Jane", RoleId = roleId }));

    [Theory]
    [InlineData("Jane2")]
    [InlineData("007")]
    [InlineData("Jane-Doe")]
    [InlineData("O'Brien")]
    [InlineData("J. Smith")]
    [InlineData("Jane@Doe")]
    [InlineData("Jane\tDoe")]
    [InlineData("Jane×Doe")]
    [InlineData("Jane÷Doe")]
    [InlineData("Ελένη")]
    [InlineData("José2")]
    public void User_name_rejects_digits_and_symbols(string name) =>
        Assert.Equal(["Name"], InvalidMembers(new CreateUserRequest { Name = name, RoleId = 5 }));

    [Theory]
    [InlineData(" ")]
    [InlineData("     ")]
    [InlineData("")]
    public void User_name_of_only_spaces_is_rejected(string name) =>
        Assert.Equal(["Name"], InvalidMembers(new CreateUserRequest { Name = name, RoleId = 5 }));

    [Theory]
    [InlineData("Jane")]
    [InlineData("Mary Jane Smith")]
    [InlineData(" Jane ")]
    [InlineData("José Ñúñez")]
    [InlineData("Zoë Müller")]
    [InlineData("Øystein Ærø")]
    [InlineData("Łukasz Żółć")]
    [InlineData("Ștefan Strauß")]
    [InlineData("ÀÖØöøɏ")]
    public void User_name_accepts_letters_and_spaces(string name) =>
        Assert.Empty(InvalidMembers(new CreateUserRequest { Name = name, RoleId = 5 }));

    [Fact]
    public void User_name_is_limited_to_the_column_length()
    {
        Assert.Empty(InvalidMembers(new CreateUserRequest { Name = new string('a', 100), RoleId = 5 }));
        Assert.Contains(
            "Name",
            InvalidMembers(new CreateUserRequest { Name = new string('a', 101), RoleId = 5 }));
    }

    [Fact]
    public void Ship_requests_report_every_invalid_member()
    {
        var invalid = InvalidMembers(new CreateShipRequest
        {
            Code = "BAD CODE",
            Name = null,
            FiscalYear = "0411",
            Status = (ShipStatus)99,
        });

        Assert.Equal(["Code", "FiscalYear", "Name", "Status"], invalid.Order());
    }

    [Theory]
    [InlineData(0, 20, "PageNumber")]
    [InlineData(-1, 20, "PageNumber")]
    [InlineData(1, 0, "PageSize")]
    [InlineData(1, 101, "PageSize")]
    public void Paging_outside_the_limits_is_rejected(int pageNumber, int pageSize, string invalidMember) =>
        Assert.Equal([invalidMember], InvalidMembers(new PageQuery { PageNumber = pageNumber, PageSize = pageSize }));

    [Theory]
    [InlineData(1, 1)]
    [InlineData(int.MaxValue, 100)]
    public void Paging_at_the_limits_is_accepted(int pageNumber, int pageSize) =>
        Assert.Empty(InvalidMembers(new PageQuery { PageNumber = pageNumber, PageSize = pageSize }));

    [Fact]
    public void Crew_query_rejects_unknown_columns_and_long_search_text()
    {
        var query = new CrewListQuery
        {
            SortBy = (CrewSortField)99,
            SortDirection = (SortDirection)99,
            Search = new string('a', 101),
        };

        Assert.Equal(["Search", "SortBy", "SortDirection"], InvalidMembers(query).Order());
    }

    [Theory]
    [InlineData(0, 20, 0)]
    [InlineData(1, 20, 1)]
    [InlineData(20, 20, 1)]
    [InlineData(21, 20, 2)]
    public void Total_pages_rounds_up(int totalCount, int pageSize, int expected) =>
        Assert.Equal(
            expected,
            new PagedResult<int> { Items = [], PageNumber = 1, PageSize = pageSize, TotalCount = totalCount }.TotalPages);

    private static List<string> InvalidMembers(object instance)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(instance, new ValidationContext(instance), results, validateAllProperties: true);
        return [.. results.SelectMany(result => result.MemberNames).Distinct()];
    }
}
