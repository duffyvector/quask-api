using System.Globalization;

namespace vectorapp.Localization;

public interface IApplicationCulturesProvider
{
    CultureInfo[] GetAllCultures();
}

