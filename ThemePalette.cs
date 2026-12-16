using System;
using System.Windows;
using System.Windows.Media;

namespace MyDock
{
    public class ThemePalette
    {
        public bool IsLight { get; set; }
        public bool IsLiquid { get; set; }
        public Brush PopupBg { get; set; }
        public Brush PopupBorder { get; set; }
        public Brush CardBg { get; set; }
        public Brush HoverBg { get; set; }
        public Brush Divider { get; set; }
        public Brush Fg { get; set; }
        public Brush SubFg { get; set; }
        public Brush Accent { get; set; }
        public Brush BarBg { get; set; }

        public static bool IsLightTheme(string theme)
        {
            return string.Equals(theme, "Light", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(theme, "LiquidLight", StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsLiquidTheme(string theme)
        {
            return string.Equals(theme, "LiquidDark", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(theme, "LiquidLight", StringComparison.OrdinalIgnoreCase);
        }

        public static LinearGradientBrush CreateLiquidBorder(bool isLight, byte topAlpha, byte bottomAlpha)
        {
            LinearGradientBrush lgb = new LinearGradientBrush();
            lgb.StartPoint = new Point(0, 0);
            lgb.EndPoint = new Point(1, 1);
            if (isLight)
            {
                lgb.GradientStops.Add(new GradientStop(Color.FromArgb(topAlpha, 255, 255, 255), 0.0));
                lgb.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(topAlpha * 0.55), 210, 228, 255), 0.5));
                lgb.GradientStops.Add(new GradientStop(Color.FromArgb(bottomAlpha, 140, 165, 200), 1.0));
            }
            else
            {
                lgb.GradientStops.Add(new GradientStop(Color.FromArgb(topAlpha, 255, 255, 255), 0.0));
                lgb.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(topAlpha * 0.40), 165, 205, 255), 0.45));
                lgb.GradientStops.Add(new GradientStop(Color.FromArgb(bottomAlpha, 255, 255, 255), 1.0));
            }
            return lgb;
        }

        public static Brush CreateDockBackground(string theme, byte alpha)
        {
            if (string.Equals(theme, "LiquidDark", StringComparison.OrdinalIgnoreCase))
            {
                byte topA = (byte)Math.Min(255, (int)(alpha * 0.86));
                byte midA = (byte)Math.Min(255, (int)(alpha * 0.68));
                byte botA = (byte)Math.Min(255, (int)(alpha * 0.78));
                LinearGradientBrush lgb = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
                lgb.GradientStops.Add(new GradientStop(Color.FromArgb(topA, 78, 92, 118), 0.0));
                lgb.GradientStops.Add(new GradientStop(Color.FromArgb(midA, 22, 26, 38), 0.36));
                lgb.GradientStops.Add(new GradientStop(Color.FromArgb(botA, 14, 18, 28), 1.0));
                return lgb;
            }
            if (string.Equals(theme, "LiquidLight", StringComparison.OrdinalIgnoreCase))
            {
                byte topA = (byte)Math.Min(255, (int)(alpha * 0.92));
                byte midA = (byte)Math.Min(255, (int)(alpha * 0.72));
                byte botA = (byte)Math.Min(255, (int)(alpha * 0.80));
                LinearGradientBrush lgb = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
                lgb.GradientStops.Add(new GradientStop(Color.FromArgb(topA, 255, 255, 255), 0.0));
                lgb.GradientStops.Add(new GradientStop(Color.FromArgb(midA, 232, 240, 252), 0.42));
                lgb.GradientStops.Add(new GradientStop(Color.FromArgb(botA, 214, 226, 244), 1.0));
                return lgb;
            }
            if (string.Equals(theme, "Light", StringComparison.OrdinalIgnoreCase))
                return new SolidColorBrush(Color.FromArgb(alpha, 242, 244, 248));
            if (string.Equals(theme, "Midnight", StringComparison.OrdinalIgnoreCase))
                return new SolidColorBrush(Color.FromArgb(alpha, 12, 16, 28));
            return new SolidColorBrush(Color.FromArgb(alpha, 24, 24, 28));
        }

        public static Brush CreateDockBorder(string theme, byte alpha)
        {
            if (alpha == 0) return Brushes.Transparent;
            if (string.Equals(theme, "LiquidDark", StringComparison.OrdinalIgnoreCase))
                return CreateLiquidBorder(false, 185, 55);
            if (string.Equals(theme, "LiquidLight", StringComparison.OrdinalIgnoreCase))
                return CreateLiquidBorder(true, 235, 115);
            if (string.Equals(theme, "Light", StringComparison.OrdinalIgnoreCase))
                return new SolidColorBrush(Color.FromArgb(140, 255, 255, 255));
            if (string.Equals(theme, "Midnight", StringComparison.OrdinalIgnoreCase))
                return new SolidColorBrush(Color.FromArgb(85, 110, 160, 255));
            return new SolidColorBrush(Color.FromArgb(75, 255, 255, 255));
        }

        public static ThemePalette Get(string theme)
        {
            if (string.Equals(theme, "LiquidDark", StringComparison.OrdinalIgnoreCase))
            {
                LinearGradientBrush bg = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0.2, 1) };
                bg.GradientStops.Add(new GradientStop(Color.FromArgb(228, 14, 16, 20), 0.0));
                bg.GradientStops.Add(new GradientStop(Color.FromArgb(224, 8, 9, 12), 0.45));
                bg.GradientStops.Add(new GradientStop(Color.FromArgb(234, 4, 5, 8), 1.0));

                return new ThemePalette
                {
                    IsLight = false,
                    IsLiquid = true,
                    PopupBg = bg,
                    PopupBorder = CreateLiquidBorder(false, 115, 32),
                    CardBg = new SolidColorBrush(Color.FromArgb(155, 16, 18, 24)),
                    HoverBg = new SolidColorBrush(Color.FromArgb(48, 255, 255, 255)),
                    Divider = new SolidColorBrush(Color.FromArgb(35, 255, 255, 255)),
                    Fg = Brushes.White,
                    SubFg = new SolidColorBrush(Color.FromRgb(168, 174, 188)),
                    Accent = new SolidColorBrush(Color.FromRgb(64, 138, 255)),
                    BarBg = new SolidColorBrush(Color.FromArgb(45, 255, 255, 255))
                };
            }

            if (string.Equals(theme, "LiquidLight", StringComparison.OrdinalIgnoreCase))
            {
                LinearGradientBrush bg = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0.2, 1) };
                bg.GradientStops.Add(new GradientStop(Color.FromArgb(228, 255, 255, 255), 0.0));
                bg.GradientStops.Add(new GradientStop(Color.FromArgb(206, 236, 243, 253), 0.45));
                bg.GradientStops.Add(new GradientStop(Color.FromArgb(216, 222, 232, 248), 1.0));

                return new ThemePalette
                {
                    IsLight = true,
                    IsLiquid = true,
                    PopupBg = bg,
                    PopupBorder = CreateLiquidBorder(true, 245, 110),
                    CardBg = new SolidColorBrush(Color.FromArgb(150, 255, 255, 255)),
                    HoverBg = new SolidColorBrush(Color.FromArgb(205, 255, 255, 255)),
                    Divider = new SolidColorBrush(Color.FromArgb(38, 15, 25, 45)),
                    Fg = new SolidColorBrush(Color.FromRgb(18, 22, 32)),
                    SubFg = new SolidColorBrush(Color.FromRgb(75, 86, 108)),
                    Accent = new SolidColorBrush(Color.FromRgb(37, 99, 235)),
                    BarBg = new SolidColorBrush(Color.FromArgb(42, 0, 0, 0))
                };
            }

            if (string.Equals(theme, "Light", StringComparison.OrdinalIgnoreCase))
            {
                return new ThemePalette
                {
                    IsLight = true,
                    IsLiquid = false,
                    PopupBg = new SolidColorBrush(Color.FromArgb(246, 245, 247, 252)),
                    PopupBorder = new SolidColorBrush(Color.FromArgb(55, 0, 0, 0)),
                    CardBg = new SolidColorBrush(Color.FromArgb(240, 255, 255, 255)),
                    HoverBg = new SolidColorBrush(Color.FromArgb(30, 0, 0, 0)),
                    Divider = new SolidColorBrush(Color.FromArgb(30, 0, 0, 0)),
                    Fg = new SolidColorBrush(Color.FromRgb(22, 24, 30)),
                    SubFg = new SolidColorBrush(Color.FromRgb(95, 100, 115)),
                    Accent = new SolidColorBrush(Color.FromRgb(56, 130, 246)),
                    BarBg = new SolidColorBrush(Color.FromArgb(35, 0, 0, 0))
                };
            }

            if (string.Equals(theme, "Midnight", StringComparison.OrdinalIgnoreCase))
            {
                return new ThemePalette
                {
                    IsLight = false,
                    IsLiquid = false,
                    PopupBg = new SolidColorBrush(Color.FromArgb(244, 12, 16, 28)),
                    PopupBorder = new SolidColorBrush(Color.FromArgb(85, 110, 160, 255)),
                    CardBg = new SolidColorBrush(Color.FromArgb(220, 24, 32, 52)),
                    HoverBg = new SolidColorBrush(Color.FromArgb(45, 110, 160, 255)),
                    Divider = new SolidColorBrush(Color.FromArgb(45, 110, 160, 255)),
                    Fg = Brushes.White,
                    SubFg = new SolidColorBrush(Color.FromRgb(165, 180, 208)),
                    Accent = new SolidColorBrush(Color.FromRgb(56, 130, 246)),
                    BarBg = new SolidColorBrush(Color.FromArgb(45, 255, 255, 255))
                };
            }

            // Default Dark
            return new ThemePalette
            {
                IsLight = false,
                IsLiquid = false,
                PopupBg = new SolidColorBrush(Color.FromArgb(244, 22, 24, 30)),
                PopupBorder = new SolidColorBrush(Color.FromArgb(60, 255, 255, 255)),
                CardBg = new SolidColorBrush(Color.FromArgb(220, 36, 39, 48)),
                HoverBg = new SolidColorBrush(Color.FromArgb(38, 255, 255, 255)),
                Divider = new SolidColorBrush(Color.FromArgb(35, 255, 255, 255)),
                Fg = Brushes.White,
                SubFg = new SolidColorBrush(Color.FromRgb(165, 172, 186)),
                Accent = new SolidColorBrush(Color.FromRgb(56, 130, 246)),
                BarBg = new SolidColorBrush(Color.FromArgb(45, 255, 255, 255))
            };
        }
    }
}
