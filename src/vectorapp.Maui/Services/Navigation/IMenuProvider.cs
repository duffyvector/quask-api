using vectorapp.Maui.Models.NavigationMenu;

namespace vectorapp.Maui.Services.Navigation;

public interface IMenuProvider
{
    List<NavigationMenuItem> GetAuthorizedMenuItems(Dictionary<string, string> grantedPermissions);
}