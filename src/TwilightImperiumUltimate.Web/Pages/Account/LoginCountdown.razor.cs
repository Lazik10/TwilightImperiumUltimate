using System.Globalization;

namespace TwilightImperiumUltimate.Web.Pages.Account;

public sealed partial class LoginCountdown : IDisposable
{
    private int _secondsRemaining;
    private PeriodicTimer? _timer;

    [Parameter]
    [EditorRequired]
    public int Seconds { get; set; }

    [Inject]
    private NavigationManager NavigationManager { get; set; } = default!;

    private string CountdownMessage => _secondsRemaining == 1
        ? Strings.ResourceManager.GetString("Register_RedirectOneSecond", Strings.Culture)!
        : string.Format(CultureInfo.CurrentCulture, Strings.Register_Redirect, _secondsRemaining);

    /// <inheritdoc />
    public void Dispose()
    {
        _timer?.Dispose();
        GC.SuppressFinalize(this);
    }

    protected override void OnInitialized() => _secondsRemaining = Seconds;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender)
            return;

        _timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        while (await _timer.WaitForNextTickAsync())
        {
            _secondsRemaining--;
            if (_secondsRemaining <= 0)
            {
                NavigationManager.NavigateTo(Pages.Login);
                return;
            }

            StateHasChanged();
        }
    }
}
