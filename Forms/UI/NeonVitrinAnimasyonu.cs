using System.Drawing.Drawing2D;
using Timer = System.Windows.Forms.Timer;

namespace MakuPazar.WinForms.UI;

/// <summary>
/// Giriş ekranındaki boş alanı dolduran neon vitrin animasyonu.
/// Yumuşak bir ışıltı üzerinde süzülen indirim etiketi, dönen kesikli halka
/// ve yukarı doğru süzülen parıltılar çizer.
/// </summary>
public sealed class NeonVitrinAnimasyonu : Control
{
    private sealed class Parcacik
    {
        public float X;
        public float Y;
        public float Hiz;
        public float Boyut;
        public float Alfa;
        public Color Renk = Color.White;
    }

    private static Color NeonMor => NeonCizim.Mor;
    private static Color NeonCamgobegi => NeonCizim.Camgobegi;
    private static Color NeonPembe => NeonCizim.Pembe;

    private readonly Timer _zamanlayici;
    private readonly List<Parcacik> _parcaciklar = new();
    private readonly Random _rastgele = new();
    private float _zaman;
    private float _aci;

    public NeonVitrinAnimasyonu()
    {
        SetStyle(
            ControlStyles.SupportsTransparentBackColor |
            ControlStyles.UserPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.ResizeRedraw,
            true);

        BackColor = Color.Transparent;

        _zamanlayici = new Timer { Interval = 33 };
        _zamanlayici.Tick += (_, _) => ZamanAdimi();
        TemaRenkleri.TemaDegisti += TemaDegisti_Yakala;
    }

    private void TemaDegisti_Yakala(object? sender, EventArgs e)
    {
        if (IsDisposed) return;
        _parcaciklar.Clear();
        Invalidate();
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (Visible)
        {
            _zamanlayici.Start();
        }
        else
        {
            _zamanlayici.Stop();
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            TemaRenkleri.TemaDegisti -= TemaDegisti_Yakala;
            _zamanlayici.Stop();
            _zamanlayici.Dispose();
        }

        base.Dispose(disposing);
    }

    private void ZamanAdimi()
    {
        _zaman += 0.033f;
        _aci = (_aci + 0.45f) % 360f;

        foreach (var parcacik in _parcaciklar)
        {
            parcacik.Y -= parcacik.Hiz;
            parcacik.Alfa -= 0.35f;

            if (parcacik.Alfa <= 0 || parcacik.Y < -12)
            {
                ParcacigiYenile(parcacik, altanBasla: true);
            }
        }

        Invalidate();
    }

    private void ParcacigiYenile(Parcacik parcacik, bool altanBasla)
    {
        parcacik.X = (float)_rastgele.NextDouble() * Width;
        parcacik.Y = altanBasla ? Height + (float)_rastgele.NextDouble() * 30 : (float)_rastgele.NextDouble() * Height;
        parcacik.Hiz = 0.35f + (float)_rastgele.NextDouble() * 0.85f;
        parcacik.Boyut = 1.1f + (float)_rastgele.NextDouble() * 2.2f;
        parcacik.Alfa = 70f + (float)_rastgele.NextDouble() * 120f;
        parcacik.Renk = _rastgele.Next(3) switch
        {
            0 => NeonMor,
            1 => NeonCamgobegi,
            _ => NeonPembe
        };
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        if (Width < 40 || Height < 40) return;

        if (_parcaciklar.Count == 0)
        {
            for (int i = 0; i < 16; i++)
            {
                var parcacik = new Parcacik();
                ParcacigiYenile(parcacik, altanBasla: false);
                _parcaciklar.Add(parcacik);
            }
        }

        var merkez = new PointF(Width / 2f, Height / 2f);
        var nabiz = 0.5f + 0.5f * (float)Math.Sin(_zaman * 2.1);

        IsiltiCiz(g, merkez, nabiz);
        ParcaciklariCiz(g);
        HalkayiCiz(g, merkez);
        CantayiCiz(g, merkez, nabiz);
    }

    private void IsiltiCiz(Graphics g, PointF merkez, float nabiz)
    {
        var yaricap = Math.Min(Width, Height) * 0.62f + nabiz * 6f;

        using var yol = new GraphicsPath();
        yol.AddEllipse(merkez.X - yaricap, merkez.Y - yaricap, yaricap * 2, yaricap * 2);

        using var firca = new PathGradientBrush(yol)
        {
            CenterColor = Color.FromArgb((int)(34 + nabiz * 16), NeonMor),
            SurroundColors = new[] { Color.FromArgb(0, NeonMor) }
        };

        g.FillPath(firca, yol);
    }

    private void ParcaciklariCiz(Graphics g)
    {
        foreach (var parcacik in _parcaciklar)
        {
            using var firca = new SolidBrush(Color.FromArgb((int)Math.Clamp(parcacik.Alfa, 0, 255), parcacik.Renk));
            g.FillEllipse(firca, parcacik.X, parcacik.Y, parcacik.Boyut, parcacik.Boyut);
        }
    }

    private void HalkayiCiz(Graphics g, PointF merkez)
    {
        var yaricap = Math.Min(Width, Height) * 0.46f;

        var durum = g.Save();
        g.TranslateTransform(merkez.X, merkez.Y);
        g.RotateTransform(_aci);

        using (var halka = new Pen(Color.FromArgb(58, NeonMor), 1.3f) { DashStyle = DashStyle.Dash, DashPattern = new[] { 2f, 7f } })
        {
            halka.DashOffset = -_zaman * 5f;
            g.DrawEllipse(halka, -yaricap, -yaricap, yaricap * 2, yaricap * 2);
        }

        using (var nokta = new SolidBrush(Color.FromArgb(150, NeonCamgobegi)))
        {
            g.FillEllipse(nokta, yaricap - 2.5f, -2.5f, 5f, 5f);
        }

        g.Restore(durum);
    }

    private void CantayiCiz(Graphics g, PointF merkez, float nabiz)
    {
        float genislik = Width * 0.56f;
        float yukseklik = Height * 0.42f;
        float egim = -4f + (float)Math.Sin(_zaman * 0.85f) * 2.5f;

        var durum = g.Save();
        g.TranslateTransform(merkez.X, merkez.Y + Height * 0.05f);
        g.RotateTransform(egim);

        var govdeAlan = new RectangleF(-genislik / 2f, -yukseklik * 0.32f, genislik, yukseklik);
        using var govde = YuvarlakKartPanel.YuvarlakDikdortgenYolu(
            Rectangle.Round(govdeAlan), (int)Math.Max(6f, genislik * 0.10f));

        // Govde ve sap
        NeonCiz(g, govde, NeonMor, 2.2f, 1f);

        using (var sap = new GraphicsPath())
        {
            float sapGenislik = genislik * 0.44f;
            float sapYukseklik = yukseklik * 0.62f;
            sap.AddArc(
                -sapGenislik / 2f,
                govdeAlan.Top - sapYukseklik / 2f,
                sapGenislik,
                sapYukseklik,
                180f,
                180f);
            NeonCiz(g, sap, NeonCamgobegi, 2.2f, 0.9f);
        }

        // Yuzde isareti (neon parlama ile)
        using var yazi = new Font("Segoe UI", Math.Max(14f, yukseklik * 0.48f), FontStyle.Bold, GraphicsUnit.Pixel);
        var olcum = g.MeasureString("%", yazi);
        var konum = new PointF(-olcum.Width / 2f, govdeAlan.Top + (yukseklik - olcum.Height) / 2f);

        for (int i = 3; i >= 1; i--)
        {
            using var isik = new SolidBrush(Color.FromArgb(22 * i, NeonCamgobegi));
            g.DrawString("%", yazi, isik, konum.X - i, konum.Y - i);
            g.DrawString("%", yazi, isik, konum.X + i, konum.Y + i);
        }

        using (var ana = new SolidBrush(Color.FromArgb(245, 245, 250, 255)))
        {
            g.DrawString("%", yazi, ana, konum);
        }

        // Govde uzerinde gezinen isik
        var clipDurum = g.Save();
        g.SetClip(govde);
        var kayma = (_zaman * 95f) % (genislik * 2.4f) - genislik * 0.7f;
        var isikAlan = new RectangleF(kayma, govdeAlan.Top, genislik * 0.55f, yukseklik);
        using (var isikFircasi = new LinearGradientBrush(isikAlan, Color.White, Color.White, LinearGradientMode.Horizontal))
        {
            isikFircasi.InterpolationColors = new ColorBlend
            {
                Colors = new[] { Color.FromArgb(0, 255, 255, 255), Color.FromArgb(58, 255, 255, 255), Color.FromArgb(0, 255, 255, 255) },
                Positions = new[] { 0f, 0.5f, 1f }
            };
            g.FillRectangle(isikFircasi, isikAlan);
        }
        g.Restore(clipDurum);

        g.Restore(durum);
    }

    /// <summary>
    /// Neon tüpü görünümü: geniş ve düşük alfalı hale katmanları + parlak çekirdek.
    /// </summary>
    private static void NeonCiz(Graphics g, GraphicsPath yol, Color renk, float kalinlik, float parlaklik)
    {
        for (int i = 4; i >= 1; i--)
        {
            var alfa = (int)Math.Clamp(16 * parlaklik, 0, 255);
            using var hale = new Pen(Color.FromArgb(alfa, renk), kalinlik + i * 5f)
            {
                LineJoin = LineJoin.Round
            };
            g.DrawPath(hale, yol);
        }

        using (var cekirdek = new Pen(Color.FromArgb((int)Math.Clamp(210 * parlaklik, 0, 255), renk), kalinlik)
        {
            LineJoin = LineJoin.Round
        })
        {
            g.DrawPath(cekirdek, yol);
        }
    }
}
