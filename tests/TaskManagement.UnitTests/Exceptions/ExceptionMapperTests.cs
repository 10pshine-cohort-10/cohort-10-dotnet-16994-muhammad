using TaskManagement.Application.Exceptions;

namespace TaskManagement.UnitTests.Exceptions;

public class ExceptionMapperTests
{
    [Fact]
    public void Map_validation_returns_400_with_stable_message()
    {
        var exception = new ValidationException(new Dictionary<string, string[]>
        {
            ["Title"] = ["Title is required."]
        });

        var mapping = ExceptionMapper.Map(exception);

        Assert.Equal(400, mapping.StatusCode);
        Assert.Equal(ErrorMessages.Validation, mapping.Detail);
        Assert.NotNull(mapping.Errors);
        Assert.Equal(["Title is required."], mapping.Errors["Title"]);
    }

    [Fact]
    public void Map_forbidden_returns_403_with_stable_message()
    {
        var mapping = ExceptionMapper.Map(new ForbiddenException());

        Assert.Equal(403, mapping.StatusCode);
        Assert.Equal(ErrorMessages.Forbidden, mapping.Detail);
    }

    [Fact]
    public void Map_unauthorized_returns_401_with_stable_message()
    {
        var mapping = ExceptionMapper.Map(new UnauthorizedException());

        Assert.Equal(401, mapping.StatusCode);
        Assert.Equal(ErrorMessages.Unauthorized, mapping.Detail);
    }

    [Fact]
    public void Map_not_found_returns_404_with_stable_message()
    {
        var mapping = ExceptionMapper.Map(new NotFoundException());

        Assert.Equal(404, mapping.StatusCode);
        Assert.Equal(ErrorMessages.NotFound, mapping.Detail);
    }

    [Fact]
    public void Map_unexpected_returns_500_without_exception_message()
    {
        var exception = new InvalidOperationException("Secret internal failure with connection string");

        var mapping = ExceptionMapper.Map(exception);

        Assert.Equal(500, mapping.StatusCode);
        Assert.Equal(ErrorMessages.Unexpected, mapping.Detail);
        Assert.DoesNotContain(exception.Message, mapping.Detail, StringComparison.Ordinal);
    }

    [Fact]
    public void Map_database_like_failure_returns_500_without_database_text()
    {
        var databaseText = "Cannot open database \"Anjaam\" requested by the login";
        var exception = new Exception(databaseText);

        var mapping = ExceptionMapper.Map(exception);

        Assert.Equal(500, mapping.StatusCode);
        Assert.Equal(ErrorMessages.Unexpected, mapping.Detail);
        Assert.DoesNotContain(databaseText, mapping.Detail, StringComparison.Ordinal);
        Assert.DoesNotContain("Cannot open database", mapping.Detail, StringComparison.Ordinal);
    }
}
