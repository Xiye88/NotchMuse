using System;
using System.Globalization;

namespace NotchMuse.Core;

public static class AppLanguageDefaults
{
    public static bool DefaultEnglishLanguage(CultureInfo? uiCulture = null) =>
        !(uiCulture ?? CultureInfo.CurrentUICulture)
            .TwoLetterISOLanguageName.Equals("zh", StringComparison.OrdinalIgnoreCase);
}
