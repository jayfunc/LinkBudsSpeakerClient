using System.Windows;
using Wpf.Ui.Abstractions;

namespace LinkBudsSpeaker;

/// <summary>Creates the navigation pages and hands them the window's view model.</summary>
public sealed class AppPageProvider : INavigationViewPageProvider
{
    private readonly Func<object?> _dataContext;

    public AppPageProvider(Func<object?> dataContext) => _dataContext = dataContext;

    public object? GetPage(Type pageType)
    {
        FrameworkElement? page = pageType == typeof(Views.DevicePage) ? new Views.DevicePage()
            : pageType == typeof(Views.SettingsPage) ? new Views.SettingsPage()
            : null;

        if (page is null) return null;
        page.DataContext = _dataContext();
        return page;
    }
}
