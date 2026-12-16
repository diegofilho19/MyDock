using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace MyDock
{
    public static class LiquidGlassEngine
    {
        /// <summary>
        /// Captures a screen region (in physical pixels) and applies macOS Tahoe Liquid Glass
        /// optical processing: edge lens refraction, subtle RGB chromatic dispersion at the rim,
        /// and vibrancy/saturation boost. Returns a frozen BitmapSource ready for GPU BlurEffect.
        /// </summary>
        public static ImageSource CaptureRefractedBackdrop(int physLeft, int physTop, int physWidth, int physHeight, bool isLight)
        {
            if (physWidth < 8 || physHeight < 8) return null;

            try
            {
                using (Bitmap raw = new Bitmap(physWidth, physHeight, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
                {
                    using (Graphics g = Graphics.FromImage(raw))
                    {
                        g.CopyFromScreen(physLeft, physTop, 0, 0, new System.Drawing.Size(physWidth, physHeight), CopyPixelOperation.SourceCopy);
                    }
                    return ProcessLiquidGlassBitmap(raw, isLight);
                }
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Loads the current Windows wallpaper cropped to the target monitor rectangle
        /// and processes it with Liquid Glass lens refraction + chromatic dispersion.
        /// </summary>
        public static ImageSource CaptureWallpaperBackdrop(System.Windows.Forms.Screen screen, int relLeft, int relTop, int width, int height, bool isLight)
        {
            if (screen == null || width < 8 || height < 8) return null;

            try
            {
                string wpPath = System.IO.Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    @"Microsoft\Windows\Themes\TranscodedWallpaper");

                if (!File.Exists(wpPath))
                {
                    using (Microsoft.Win32.RegistryKey rk = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop"))
                    {
                        if (rk != null) wpPath = rk.GetValue("WallPaper") as string;
                    }
                }

                if (string.IsNullOrEmpty(wpPath) || !File.Exists(wpPath))
                    return null;

                byte[] fileBytes = File.ReadAllBytes(wpPath);
                using (MemoryStream ms = new MemoryStream(fileBytes))
                using (System.Drawing.Image wp = System.Drawing.Image.FromStream(ms))
                {
                    int sw = screen.Bounds.Width;
                    int sh = screen.Bounds.Height;

                    // Compute aspect-fill mapping of wallpaper onto monitor
                    double scaleX = (double)wp.Width / sw;
                    double scaleY = (double)wp.Height / sh;
                    double scale = Math.Min(scaleX, scaleY);
                    double srcW = sw * scale;
                    double srcH = sh * scale;
                    double srcOffX = (wp.Width - srcW) / 2.0;
                    double srcOffY = (wp.Height - srcH) / 2.0;

                    int cropX = Math.Max(0, (int)Math.Round(srcOffX + relLeft * scale));
                    int cropY = Math.Max(0, (int)Math.Round(srcOffY + relTop * scale));
                    int cropW = Math.Max(4, Math.Min(wp.Width - cropX, (int)Math.Round(width * scale)));
                    int cropH = Math.Max(4, Math.Min(wp.Height - cropY, (int)Math.Round(height * scale)));

                    int dstW = Math.Max(16, Math.Min(420, width / 2));
                    int dstH = Math.Max(16, Math.Min(240, height / 2));

                    using (Bitmap sample = new Bitmap(dstW, dstH, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
                    {
                        using (Graphics g = Graphics.FromImage(sample))
                        {
                            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.Bilinear;
                            g.DrawImage(wp, new System.Drawing.Rectangle(0, 0, dstW, dstH),
                                new System.Drawing.Rectangle(cropX, cropY, cropW, cropH), GraphicsUnit.Pixel);
                        }
                        return ProcessLiquidGlassBitmap(sample, isLight);
                    }
                }
            }
            catch
            {
                return null;
            }
        }

        private static ImageSource ProcessLiquidGlassBitmap(Bitmap source, bool isLight)
        {
            // Downscale for ultra-fast optical refraction (< 2ms) before WPF GPU BlurEffect
            int w = Math.Max(16, Math.Min(360, source.Width / 2));
            int h = Math.Max(16, Math.Min(360, source.Height / 2));
            if (source.Width <= 360 && source.Height <= 360)
            {
                w = source.Width;
                h = source.Height;
            }

            using (Bitmap small = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
            using (Bitmap output = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(small))
                {
                    g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.Bilinear;
                    g.DrawImage(source, 0, 0, w, h);
                }

                System.Drawing.Rectangle rect = new System.Drawing.Rectangle(0, 0, w, h);
                BitmapData srcData = small.LockBits(rect, ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
                BitmapData dstData = output.LockBits(rect, ImageLockMode.WriteOnly, System.Drawing.Imaging.PixelFormat.Format32bppArgb);

                int stride = srcData.Stride;
                int byteCount = stride * h;
                byte[] src = new byte[byteCount];
                byte[] dst = new byte[byteCount];
                Marshal.Copy(srcData.Scan0, src, 0, byteCount);
                small.UnlockBits(srcData);

                double satBoost = isLight ? 1.48 : 1.55;
                double halfW = w * 0.5;
                double halfH = h * 0.5;

                for (int y = 0; y < h; y++)
                {
                    double ny = (y - halfH) / halfH; // -1..1
                    int rowOff = y * stride;

                    for (int x = 0; x < w; x++)
                    {
                        double nx = (x - halfW) / halfW; // -1..1

                        // Edge proximity for rounded-capsule lens curvature (strongest near glass rim)
                        double edgeX = Math.Abs(nx);
                        double edgeY = Math.Abs(ny);
                        double rimFactor = Math.Max(edgeX, edgeY);
                        double bend = rimFactor * rimFactor * rimFactor * 0.085;

                        // Refracted coordinates (pulls edge slightly inward like convex liquid glass)
                        double rx = x - (nx * halfW * bend);
                        double ry = y - (ny * halfH * bend);

                        // Subtle chromatic dispersion (RGB prism split near the rim)
                        double disp = rimFactor * rimFactor * 2.2;
                        int xR = Clamp((int)Math.Round(rx + nx * disp), 0, w - 1);
                        int yR = Clamp((int)Math.Round(ry + ny * disp), 0, h - 1);
                        int xG = Clamp((int)Math.Round(rx), 0, w - 1);
                        int yG = Clamp((int)Math.Round(ry), 0, h - 1);
                        int xB = Clamp((int)Math.Round(rx - nx * disp), 0, w - 1);
                        int yB = Clamp((int)Math.Round(ry - ny * disp), 0, h - 1);

                        double r = src[yR * stride + xR * 4 + 2];
                        double gr = src[yG * stride + xG * 4 + 1];
                        double b = src[yB * stride + xB * 4 + 0];

                        // Vibrancy / saturation boost (signature macOS glass look)
                        double luma = 0.299 * r + 0.587 * gr + 0.114 * b;
                        r = luma + (r - luma) * satBoost;
                        gr = luma + (gr - luma) * satBoost;
                        b = luma + (b - luma) * satBoost;

                        // Subtle Fresnel specular rim lift right on the outer edge
                        if (rimFactor > 0.84)
                        {
                            double fresnel = (rimFactor - 0.84) / 0.16;
                            double lift = fresnel * fresnel * (isLight ? 42.0 : 34.0);
                            r += lift;
                            gr += lift;
                            b += lift * 1.08;
                        }

                        int outOff = rowOff + x * 4;
                        dst[outOff + 0] = (byte)Clamp((int)b, 0, 255);
                        dst[outOff + 1] = (byte)Clamp((int)gr, 0, 255);
                        dst[outOff + 2] = (byte)Clamp((int)r, 0, 255);
                        dst[outOff + 3] = 255;
                    }
                }

                Marshal.Copy(dst, 0, dstData.Scan0, byteCount);
                output.UnlockBits(dstData);

                using (MemoryStream ms = new MemoryStream())
                {
                    output.Save(ms, ImageFormat.Png);
                    ms.Position = 0;
                    BitmapImage bi = new BitmapImage();
                    bi.BeginInit();
                    bi.CacheOption = BitmapCacheOption.OnLoad;
                    bi.StreamSource = ms;
                    bi.EndInit();
                    bi.Freeze();
                    return bi;
                }
            }
        }

        private static int Clamp(int v, int min, int max)
        {
            if (v < min) return min;
            if (v > max) return max;
            return v;
        }

        /// <summary>
        /// Builds the multi-layered Apple Liquid Glass backdrop element (blurred refracted image +
        /// translucent liquid tint + top specular gloss + inner Fresnel highlight) clipped cleanly
        /// to the specified CornerRadius. Safe as a sibling layer so foreground text stays 100% sharp.
        /// </summary>
        public static Grid CreateLiquidGlassSurface(ImageSource refractedBackdrop, bool isLight, double cornerRadius, double tintOpacity)
        {
            Grid surface = new Grid { IsHitTestVisible = false };

            // Layer 1: Live refracted backdrop clipped strictly to rounded RectangleGeometry (never bleeds past corners)
            if (refractedBackdrop != null)
            {
                Border imgClip = new Border
                {
                    CornerRadius = new CornerRadius(cornerRadius),
                    ClipToBounds = true
                };
                imgClip.SizeChanged += delegate
                {
                    if (imgClip.ActualWidth > 0 && imgClip.ActualHeight > 0)
                    {
                        imgClip.Clip = new RectangleGeometry(
                            new Rect(0, 0, imgClip.ActualWidth, imgClip.ActualHeight),
                            cornerRadius, cornerRadius);
                    }
                };
                System.Windows.Shapes.Rectangle bgRect = new System.Windows.Shapes.Rectangle
                {
                    Fill = new ImageBrush(refractedBackdrop) { Stretch = Stretch.Fill },
                    Margin = new Thickness(-14),
                    Effect = new BlurEffect { Radius = 22, KernelType = KernelType.Gaussian }
                };
                imgClip.Child = bgRect;
                surface.Children.Add(imgClip);
            }

            // Layer 2: Liquid Glass translucent tint gradient
            byte baseAlpha = (byte)Math.Max(20, Math.Min(230, (int)Math.Round(tintOpacity * 255.0)));
            LinearGradientBrush tint = new LinearGradientBrush { StartPoint = new System.Windows.Point(0, 0), EndPoint = new System.Windows.Point(0.15, 1) };
            if (isLight)
            {
                tint.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb((byte)Math.Min(235, baseAlpha + 35), 255, 255, 255), 0.0));
                tint.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb((byte)(baseAlpha * 0.72), 238, 245, 255), 0.45));
                tint.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb((byte)(baseAlpha * 0.82), 222, 234, 252), 1.0));
            }
            else
            {
                tint.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb((byte)Math.Min(235, baseAlpha + 18), 16, 18, 24), 0.0));
                tint.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb((byte)Math.Min(230, baseAlpha + 8), 8, 9, 13), 0.40));
                tint.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb((byte)Math.Min(240, baseAlpha + 15), 4, 5, 8), 1.0));
            }

            Border tintBorder = new Border
            {
                CornerRadius = new CornerRadius(cornerRadius),
                Background = tint
            };
            surface.Children.Add(tintBorder);

            // Layer 3: Signature Apple top curved specular glass gloss
            LinearGradientBrush topGloss = new LinearGradientBrush { StartPoint = new System.Windows.Point(0, 0), EndPoint = new System.Windows.Point(0, 1) };
            if (isLight)
            {
                topGloss.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(145, 255, 255, 255), 0.0));
                topGloss.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(35, 255, 255, 255), 0.38));
                topGloss.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(0, 255, 255, 255), 0.65));
            }
            else
            {
                // Ultra-subtle dark smoked glass rim gloss (keeps glass deep obsidian black)
                topGloss.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(24, 255, 255, 255), 0.0));
                topGloss.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(0, 255, 255, 255), 0.24));
            }

            Border glossBorder = new Border
            {
                CornerRadius = new CornerRadius(cornerRadius),
                Background = topGloss,
                Margin = new Thickness(1)
            };
            surface.Children.Add(glossBorder);

            // Layer 4: Inner Fresnel highlight bevel (subtle inset glass refraction ring)
            Border innerRim = new Border
            {
                CornerRadius = new CornerRadius(Math.Max(2, cornerRadius - 1)),
                Margin = new Thickness(1.2),
                BorderThickness = new Thickness(1),
                BorderBrush = ThemePalette.CreateLiquidBorder(isLight, isLight ? (byte)220 : (byte)65, isLight ? (byte)80 : (byte)18)
            };
            surface.Children.Add(innerRim);

            return surface;
        }
    }
}
