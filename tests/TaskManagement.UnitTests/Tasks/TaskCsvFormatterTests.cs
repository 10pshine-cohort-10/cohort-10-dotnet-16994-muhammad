using TaskManagement.Application.Tasks;

namespace TaskManagement.UnitTests.Tasks;

public class TaskCsvFormatterTests
{
    [Theory]
    [InlineData("=SUM(A1)", "'=SUM(A1)")]
    [InlineData("+cmd", "'+cmd")]
    [InlineData("-1+1", "'-1+1")]
    [InlineData("@mention", "'@mention")]
    [InlineData(" =cmd", "' =cmd")]
    [InlineData("\n=HYPERLINK", "\"'\n=HYPERLINK\"")]
    [InlineData("Normal", "Normal")]
    public void Escape_neutralizes_formula_prefixes(string input, string expected)
    {
        Assert.Equal(expected, TaskCsvFormatter.Escape(input));
    }
}
