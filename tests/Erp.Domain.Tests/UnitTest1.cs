namespace Erp.Domain.Tests;

public class SkeletonTests
{
    [Fact]
    public void DomainAssembly_HasExpectedName()
    {
        var assembly = System.Reflection.Assembly.Load("Erp.Domain");
        Assert.Equal("Erp.Domain", assembly.GetName().Name);
    }
}
