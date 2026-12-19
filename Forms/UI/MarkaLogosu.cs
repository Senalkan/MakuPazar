using System.Drawing.Drawing2D;

namespace MakuPazar.WinForms.UI;

/// <summary>
/// MaküPazar pembe-yeşil marka logosu ve pencere ikonu yardımcısı.
/// Görsel dosyaları <c>Resources/</c> altından kilit bırakmadan belleğe yükler;
/// dosya eksikse aynı palete sahip vektörel bir "M" rozeti çizer.
/// </summary>
public static class MarkaLogosu
{
    private static readonly object Kilit = new();
    private static bool _yuklendi;
    private static Image? _logoResmi;
    private static Icon? _uygulamaIkonu;

    public static Image? LogoResmi
    {
        get
        {
            Yukle();
            return _logoResmi;
        }
    }

    public static Icon? UygulamaIkonu
    {
        get
        {
            Yukle();
            return _uygulamaIkonu;
        }
    }

    public static void PencereIkonuUygula(Form form)
    {
        if (form is null || form.IsDisposed) return;
        var ikon = UygulamaIkonu;
        if (ikon is not null)
            form.Icon = ikon;
    }

    public static void Ciz(Graphics g, Rectangle hedef, int koseYaricapi = 12)
    {
        if (hedef.Width < 4 || hedef.Height < 4) return;

        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;

        var kutu = new Rectangle(hedef.X + 1, hedef.Y + 1, hedef.Width - 2, hedef.Height - 2);
        using var yol = YuvarlakKartPanel.YuvarlakDikdortgenYolu(kutu, koseYaricapi);

        var durum = g.Save();
        g.SetClip(yol);

        var resim = LogoResmi;
        if (resim is not null)
        {
            float olcek = Math.Max((float)kutu.Width / resim.Width, (float)kutu.Height / resim.Height);
            int w = (int)Math.Ceiling(resim.Width * olcek);
            int h = (int)Math.Ceiling(resim.Height * olcek);
            var cizim = new Rectangle(kutu.X + (kutu.Width - w) / 2, kutu.Y + (kutu.Height - h) / 2, w, h);
            g.DrawImage(resim, cizim);
        }
        else
        {
            using var gecis = new LinearGradientBrush(
                kutu,
                Color.FromArgb(236, 72, 153),
                Color.FromArgb(16, 185, 129),
                LinearGradientMode.ForwardDiagonal);
            g.FillPath(gecis, yol);

            using var font = new Font("Segoe UI", Math.Max(9f, kutu.Height * 0.44f), FontStyle.Bold, GraphicsUnit.Pixel);
            using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString("M", font, Brushes.White, kutu, sf);
        }

        g.Restore(durum);

        using var kenar = new Pen(Color.FromArgb(90, 255, 255, 255), 1.1f);
        g.DrawPath(kenar, yol);
    }

    private static void Yukle()
    {
        if (_yuklendi) return;
        lock (Kilit)
        {
            if (_yuklendi) return;
            _yuklendi = true;

            string? pngYolu = DosyaBul("makupazar_logo.png");
            if (pngYolu is not null)
            {
                try
                {
                    byte[] baytlar = File.ReadAllBytes(pngYolu);
                    using var ms = new MemoryStream(baytlar);
                    using var gecici = Image.FromStream(ms, useEmbeddedColorManagement: false, validateImageData: true);
                    _logoResmi = new Bitmap(gecici);
                }
                catch
                {
                    _logoResmi = null;
                }
            }

            string? icoYolu = DosyaBul("makupazar_logo.ico");
            if (icoYolu is not null)
            {
                try
                {
                    byte[] baytlar = File.ReadAllBytes(icoYolu);
                    using var ms = new MemoryStream(baytlar);
                    using var geciciIkon = new Icon(ms);
                    _uygulamaIkonu = (Icon)geciciIkon.Clone();
                }
                catch
                {
                    _uygulamaIkonu = null;
                }
            }
        }
    }

    private static string? DosyaBul(string dosyaAdi)
    {
        string[] adaylar =
        {
            Path.Combine(AppContext.BaseDirectory, "Resources", dosyaAdi),
            Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "Resources", dosyaAdi),
            Path.Combine(Directory.GetCurrentDirectory(), "Resources", dosyaAdi)
        };

        foreach (string aday in adaylar)
        {
            try
            {
                if (File.Exists(aday))
                    return Path.GetFullPath(aday);
            }
            catch
            {
                // Sonraki adaya geç.
            }
        }

        return null;
    }
}
