using System.Reflection;

namespace Erp.Domain.Tests;

public class PermissionKeyTests
{
    [Theory]
    [InlineData("security", true)]
    [InlineData("reset_password", true)]
    [InlineData("Bad", false)]
    [InlineData("a.b", false)]
    [InlineData("", false)]
    [InlineData("a-1", false)]
    public void Codes_are_lowercase_ascii_segments(string code, bool expected)
    {
        var rules = Assembly.Load("Erp.Domain").GetType("Erp.Domain.Security.PermissionKey");
        Assert.NotNull(rules);
        Assert.Equal(expected, rules.GetMethod("IsValidCode")!.Invoke(null, [code]));
    }
}
