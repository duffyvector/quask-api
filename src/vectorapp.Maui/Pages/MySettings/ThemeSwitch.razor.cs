using Microsoft.AspNetCore.Components;
using vectorapp.Maui.Core.Components;
using vectorapp.Maui.Core.Threading;
using vectorapp.Maui.Services.UI;


namespace vectorapp.Maui.Pages.MySettings;

public partial class ThemeSwitch : vectorappComponentBase
{
    private string _selectedTheme = ThemeService.GetUserTheme();

    private string[] _themes = ThemeService.GetAllThemes();

    public string SelectedTheme
    {
        get => _selectedTheme;
        set
        {
            _selectedTheme = value;
            AsyncRunner.Run(ThemeService.SetUserTheme(JS, SelectedTheme));
        }
    }
}