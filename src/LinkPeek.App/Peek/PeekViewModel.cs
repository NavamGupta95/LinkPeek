using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace LinkPeek.App.Peek;

/// <summary>
/// View model for <see cref="PeekWindow"/>.
/// </summary>
public sealed class PeekViewModel : INotifyPropertyChanged
{
    private string _urlText = string.Empty;
    private string _windowTitle = "LinkPeek";
    private bool _canGoBack;
    private bool _canGoForward;
    private bool _isLoading = true;
    private int _blockedCount;
    private bool _hasError;
    private string _errorMessage = string.Empty;
    private bool _showProcessRecovery;
    private bool _showDownloadBanner;

    public event PropertyChangedEventHandler? PropertyChanged;

    public string UrlText
    {
        get => _urlText;
        set => SetField(ref _urlText, value);
    }

    public string WindowTitle
    {
        get => _windowTitle;
        set => SetField(ref _windowTitle, value);
    }

    public bool CanGoBack
    {
        get => _canGoBack;
        set => SetField(ref _canGoBack, value);
    }

    public bool CanGoForward
    {
        get => _canGoForward;
        set => SetField(ref _canGoForward, value);
    }

    public bool IsLoading
    {
        get => _isLoading;
        set => SetField(ref _isLoading, value);
    }

    public int BlockedCount
    {
        get => _blockedCount;
        set => SetField(ref _blockedCount, value);
    }

    public bool HasError
    {
        get => _hasError;
        set => SetField(ref _hasError, value);
    }

    public string ErrorMessage
    {
        get => _errorMessage;
        set => SetField(ref _errorMessage, value);
    }

    public bool ShowProcessRecovery
    {
        get => _showProcessRecovery;
        set => SetField(ref _showProcessRecovery, value);
    }

    public bool ShowDownloadBanner
    {
        get => _showDownloadBanner;
        set => SetField(ref _showDownloadBanner, value);
    }

    private void SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return;
        }

        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
