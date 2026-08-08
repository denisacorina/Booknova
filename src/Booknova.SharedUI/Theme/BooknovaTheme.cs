using MudBlazor;

namespace Booknova.SharedUI.Theme;

public static class BooknovaTheme
{
    public static MudTheme Create() => new()
    {
        PaletteLight = new PaletteLight
        {
            Primary = "#0E3D2C",          // deep emerald
            PrimaryDarken = "#072418",    // forest deepest
            PrimaryLighten = "#14573F",   // mid emerald
            Secondary = "#B89968",        // antique gold
            SecondaryDarken = "#9A7E50",  // dark gold
            SecondaryLighten = "#D9BD86", // light gold
            Tertiary = "#E8D6AC",         // champagne
            Background = "#FBF8F1",       // warm cream
            Surface = "#FFFFFF",
            AppbarBackground = "#FFFFFF",
            AppbarText = "#0E3D2C",
            DrawerBackground = "#0E3D2C",
            DrawerText = "#E8D6AC",       // champagne
            DrawerIcon = "#D9BD86",       // light gold
            TextPrimary = "#14201A",      // warm ink
            TextSecondary = "#6B7567",    // warm muted
            ActionDefault = "#6B7567",
            Divider = "#E5DECC",          // warm hairline
            OverlayDark = "rgba(20,32,26,0.55)",
            Success = "#1E7558",
            Warning = "#C8A769",
            Error = "#B85A4A",
            Info = "#3B82F6",
        },
        Typography = new Typography
        {
            Default = new DefaultTypography
            {
                FontFamily = ["Plus Jakarta Sans", "Inter", "sans-serif"],
                FontSize = "0.875rem",
                FontWeight = "400",
                LineHeight = "1.5",
            },
            H4 = new H4Typography
            {
                FontFamily = ["Plus Jakarta Sans", "sans-serif"],
                FontWeight = "700",
                FontSize = "1.5rem",
            },
            H5 = new H5Typography
            {
                FontFamily = ["Plus Jakarta Sans", "sans-serif"],
                FontWeight = "700",
                FontSize = "1.25rem",
            },
            H6 = new H6Typography
            {
                FontFamily = ["Plus Jakarta Sans", "sans-serif"],
                FontWeight = "600",
                FontSize = "1.125rem",
            },
            Button = new ButtonTypography
            {
                FontFamily = ["Plus Jakarta Sans", "sans-serif"],
                FontWeight = "600",
                FontSize = "0.875rem",
                TextTransform = "none",
            },
        },
        LayoutProperties = new LayoutProperties
        {
            DrawerWidthLeft = "260px",
            AppbarHeight = "64px",
        },
        Shadows = new Shadow(),
        ZIndex = new ZIndex(),
    };
}
