using Erp.Domain.Common.Auditing;

namespace Erp.Domain.Security;

public static class NodeKindIds
{
    public const int Module = 1;
    public const int SubModule = 2;
    public const int Page = 3;
    public const int PageContent = 4;
    public const int Action = 5;
    public const int MaxDepth = Action;

    public static int FromDepth(int depth) => depth is >= Module and <= MaxDepth
        ? depth
        : throw new ArgumentOutOfRangeException(nameof(depth), "Permission hierarchy depth must be between 1 and 5.");
}
