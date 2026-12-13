using Timer = System.Windows.Forms.Timer;

namespace MakuPazar.WinForms.UI;

/// <summary>
/// Windows Forms kontrolleri icin 60 FPS hedefli akici gecis ve easing animasyon yardimcisi.
/// </summary>
public static class AnimasyonYardimcisi
{
    private static readonly Dictionary<Control, Timer> AktifAnimasyonlar = new();

    private static double KubikYumusakCikis(double t)
    {
        double inv = 1.0 - Math.Clamp(t, 0.0, 1.0);
        return 1.0 - (inv * inv * inv);
    }

    private static void OncekiAnimasyonuDurdur(Control hedef)
    {
        if (AktifAnimasyonlar.TryGetValue(hedef, out var eskiTimer))
        {
            eskiTimer.Stop();
            eskiTimer.Dispose();
            AktifAnimasyonlar.Remove(hedef);
        }
    }

    /// <summary>
    /// Bir kontrolun genisligini yumusak bicimde hedef degere getirir (orn. acilir-kapanir sol menu).
    /// </summary>
    public static void GenislikGecisi(Control hedef, int hedefGenislik, int sureMs = 220, Action? tamamlandi = null)
    {
        OncekiAnimasyonuDurdur(hedef);

        int baslangic = hedef.Width;
        if (baslangic == hedefGenislik)
        {
            tamamlandi?.Invoke();
            return;
        }

        var baslangicZamani = Environment.TickCount64;
        var timer = new Timer { Interval = 15 };
        AktifAnimasyonlar[hedef] = timer;

        timer.Tick += (_, _) =>
        {
            if (hedef.IsDisposed)
            {
                OncekiAnimasyonuDurdur(hedef);
                return;
            }

            double gecen = Environment.TickCount64 - baslangicZamani;
            double oran = Math.Min(1.0, gecen / sureMs);
            double e = KubikYumusakCikis(oran);

            hedef.Width = (int)Math.Round(baslangic + (hedefGenislik - baslangic) * e);

            if (oran >= 1.0)
            {
                hedef.Width = hedefGenislik;
                OncekiAnimasyonuDurdur(hedef);
                tamamlandi?.Invoke();
            }
        };

        timer.Start();
    }

    /// <summary>
    /// Bir kontrolun arka plan rengini akici sekilde hedef renge gecirir.
    /// </summary>
    public static void RenkGecisi(Control hedef, Color hedefRenk, int sureMs = 150)
    {
        OncekiAnimasyonuDurdur(hedef);

        Color baslangic = hedef.BackColor;
        if (baslangic.ToArgb() == hedefRenk.ToArgb())
            return;

        var baslangicZamani = Environment.TickCount64;
        var timer = new Timer { Interval = 15 };
        AktifAnimasyonlar[hedef] = timer;

        timer.Tick += (_, _) =>
        {
            if (hedef.IsDisposed)
            {
                OncekiAnimasyonuDurdur(hedef);
                return;
            }

            double gecen = Environment.TickCount64 - baslangicZamani;
            double oran = Math.Min(1.0, gecen / sureMs);
            double e = KubikYumusakCikis(oran);

            int r = (int)Math.Round(baslangic.R + (hedefRenk.R - baslangic.R) * e);
            int g = (int)Math.Round(baslangic.G + (hedefRenk.G - baslangic.G) * e);
            int b = (int)Math.Round(baslangic.B + (hedefRenk.B - baslangic.B) * e);
            hedef.BackColor = Color.FromArgb(r, g, b);

            if (oran >= 1.0)
            {
                hedef.BackColor = hedefRenk;
                OncekiAnimasyonuDurdur(hedef);
            }
        };

        timer.Start();
    }

    /// <summary>
    /// Bir etiketteki sayiyi yumusak bicimde hedef degere sayar (istatistik kartlari icin).
    /// </summary>
    public static void SayiGecisi(Label etiket, double hedef, Func<double, string> bicim, int sureMs = 700)
    {
        OncekiAnimasyonuDurdur(etiket);

        double baslangic = 0;
        var baslangicZamani = Environment.TickCount64;
        var timer = new Timer { Interval = 15 };
        AktifAnimasyonlar[etiket] = timer;

        timer.Tick += (_, _) =>
        {
            if (etiket.IsDisposed)
            {
                OncekiAnimasyonuDurdur(etiket);
                return;
            }

            double gecen = Environment.TickCount64 - baslangicZamani;
            double oran = Math.Min(1.0, gecen / sureMs);
            double e = KubikYumusakCikis(oran);

            etiket.Text = bicim(baslangic + (hedef - baslangic) * e);

            if (oran >= 1.0)
            {
                etiket.Text = bicim(hedef);
                OncekiAnimasyonuDurdur(etiket);
            }
        };

        timer.Start();
    }

    /// <summary>
    /// Bir formu acilista yumusak opaklik gecisiyle gorunur yapar.
    /// </summary>
    public static void FormOpaklikGirisi(Form form, int sureMs = 200)
    {
        form.Opacity = 0.0;
        var baslangicZamani = Environment.TickCount64;
        var timer = new Timer { Interval = 15 };

        timer.Tick += (_, _) =>
        {
            if (form.IsDisposed)
            {
                timer.Stop();
                timer.Dispose();
                return;
            }

            double gecen = Environment.TickCount64 - baslangicZamani;
            double oran = Math.Min(1.0, gecen / sureMs);
            form.Opacity = KubikYumusakCikis(oran);

            if (oran >= 1.0)
            {
                form.Opacity = 1.0;
                timer.Stop();
                timer.Dispose();
            }
        };

        timer.Start();
    }

    /// <summary>
    /// Ic kontrolleri yukari dogru kisa bir kayma efektiyle sahneye alir.
    /// </summary>
    public static void YukariKaymaGirisi(Control hedef, int hedefTop, int baslangicOfset = 16, int sureMs = 210)
    {
        OncekiAnimasyonuDurdur(hedef);

        int baslangicTop = hedefTop + baslangicOfset;
        hedef.Top = baslangicTop;

        var baslangicZamani = Environment.TickCount64;
        var timer = new Timer { Interval = 15 };
        AktifAnimasyonlar[hedef] = timer;

        timer.Tick += (_, _) =>
        {
            if (hedef.IsDisposed)
            {
                OncekiAnimasyonuDurdur(hedef);
                return;
            }

            double gecen = Environment.TickCount64 - baslangicZamani;
            double oran = Math.Min(1.0, gecen / sureMs);
            double e = KubikYumusakCikis(oran);

            hedef.Top = (int)Math.Round(baslangicTop + (hedefTop - baslangicTop) * e);

            if (oran >= 1.0)
            {
                hedef.Top = hedefTop;
                OncekiAnimasyonuDurdur(hedef);
            }
        };

        timer.Start();
    }
}
