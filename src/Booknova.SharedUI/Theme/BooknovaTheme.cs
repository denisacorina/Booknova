using MudBlazor;

namespace Booknova.SharedUI.Theme;

public static class BooknovaTheme
{
    public static MudTheme Create() => new()
    {
        PaletteLight = new PaletteLight
        {
            Primary = "#1E1B4B",
            PrimaryDarken = "#13114A",
            PrimaryLighten = "#3730A3",
            Secondary = "#7C3AED",
            SecondaryDarken = "#6D28D9",
            SecondaryLighten = "#8B5CF6",
            Tertiary = "#F59E8B",
            Background = "#FAFAFB",
            Surface = "#FFFFFF",
            AppbarBackground = "#FFFFFF",
            AppbarText = "#1E1B4B",
            DrawerBackground = "#1E1B4B",
            DrawerText = "#E5E7EB",
            DrawerIcon = "#A5B4FC",
            TextPrimary = "#111827",
            TextSecondary = "#6B7280",
            ActionDefault = "#6B7280",
            Divider = "#E5E7EB",
            OverlayDark = "rgba(0,0,0,0.5)",
            Success = "#10B981",
            Warning = "#F59E0B",
            Error = "#EF4444",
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
