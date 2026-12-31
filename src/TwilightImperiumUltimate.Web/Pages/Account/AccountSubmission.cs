namespace TwilightImperiumUltimate.Web.Pages.Account;

internal sealed class AccountSubmission
{
    public static string RateLimited => Strings.ResourceManager.GetString("Account_RateLimited", Strings.Culture)!;

    public static string Unavailable => Strings.ResourceManager.GetString("Account_Unavailable", Strings.Culture)!;

    public bool IsBusy { get; private set; }

    public string Message { get; private set; } = string.Empty;

    public void Clear()
    {
        if (!IsBusy)
            Message = string.Empty;
    }

    public async Task RunAsync(Func<Task<string>> submit, string? failure = null)
    {
        if (IsBusy)
            return;

        IsBusy = true;
        Message = string.Empty;
        try
        {
            Message = await submit();
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.TooManyRequests)
        {
            Message = RateLimited;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or TimeoutException or System.Text.Json.JsonException)
        {
            Message = failure ?? Unavailable;
        }
        finally
        {
            IsBusy = false;
        }
    }
}
