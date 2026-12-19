namespace Erp.UI.Shared;

/// <summary>پیام خطای کاربر: لغو عادی عملیات خطا محسوب نمی‌شود و خطای واقعی همیشه فارسی نمایش داده می‌شود.</summary>
public static class ErpErrorText
{
    public static bool IsCancellation(Exception exception) => exception is OperationCanceledException;

    public static bool HasPersian(string? text) =>
        !string.IsNullOrWhiteSpace(text) && text.Any(c => c is >= '\u0600' and <= '\u06FF');

    public static string? UserMessage(Exception exception)
    {
        if (exception is OperationCanceledException) return null;
        var message = exception.Message?.Trim();
        if (string.IsNullOrWhiteSpace(message)) return "خطای غیرمنتظره رخ داد.";
        return HasPersian(message) ? message : "انجام درخواست ناموفق بود. لطفاً دوباره تلاش کنید.";
    }

    public static string UserMessageOrTimeout(Exception exception) =>
        UserMessage(exception) ?? "زمان انتظار درخواست به پایان رسید.";
}
