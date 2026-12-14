using System.ComponentModel;
using System.Drawing.Drawing2D;
using Timer = System.Windows.Forms.Timer;

namespace MakuPazar.WinForms.UI;

/// <summary>
/// Ekranlarda veri olmadığında gösterilen animasyonlu neon boş durum görseli.
/// Simge, hafif nefes alan parlama, dönen halka ve süzülen parıltılarla birlikte
/// isteğe bağlı başlık/alt başlık metnini çizer.
/// </summary>
public sealed class NeonBosDurum : Control
{
    private sealed class Parcacik
    {
        public float X;
        public float Y;
        public float Hiz;
        public float Boyut;
        public float Alfa;
        public Color Renk;
    }

    private readonly Timer _zamanlayici;
    private readonly List<Parcacik> _parcaciklar = new();
    private readonly Random _rastgele = new();
    private float _zaman;
    private float _aci;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public BosDurumSimgesi Simge { get; set; } = BosDurumSimgesi.Ara;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Baslik
    {
        get => _baslik;
        set { _baslik = value ?? string.Empty; Invalidate(); }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string AltBaslik
    {
        get => _altBaslik;
        set { _altBaslik = value ?? string.Empty; Invalidate(); }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool ParcaciklarAktif { get; set; } = true;

    private string _baslik = string.Empty;
    private string _altBaslik = string.Empty;

    public NeonBosDurum()
    {
        SetStyle(
            ControlStyles.SupportsTransparentBackColor |
            ControlStyles.UserPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.ResizeRedraw,
            true);

        BackColor = TemaRenkleri.ArkaPlan;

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
        _aci = (_aci + 0.5f) % 360f;

        foreach (var parcacik in _parcaciklar)
        {
            parcacik.Y -= parcacik.Hiz;
            parcacik.Alfa -= 0.3f;

            if (parcacik.Alfa <= 0 || parcacik.Y < -10)
            {
                YeniParcacik(parcacik, altan: true);
            }
        }

        Invalidate();
    }

    private void YeniParcacik(Parcacik parcacik, bool altan)
    {
        parcacik.X = (float)_rastgele.NextDouble() * Width;
        parcacik.Y = altan ? Height + (float)_rastgele.NextDouble() * 20 : (float)_rastgele.NextDouble() * Height;
        parcacik.Hiz = 0.3f + (float)_rastgele.NextDouble() * 0.7f;
        parcacik.Boyut = 1f + (float)_rastgele.NextDouble() * 2f;
        parcacik.Alfa = 60f + (float)_rastgele.NextDouble() * 110f;
        parcacik.Renk = _rastgele.Next(3) switch
        {
            0 => NeonCizim.Mor,
            1 => NeonCizim.Camgobegi,
            _ => NeonCizim.Pembe
        };
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        if (Width < 60 || Height < 60) return;

        if (ParcaciklarAktif && _parcaciklar.Count == 0)
        {
            for (int i = 0; i < 12; i++)
            {
                var parcacik = new Parcacik();
                YeniParcacik(parcacik, altan: false);
                _parcaciklar.Add(parcacik);
            }
        }

        float yaricap = Math.Min(Math.Min(Width * 0.14f, Height * 0.20f), 52f);
        var nabiz = 0.5f + 0.5f * (float)Math.Sin(_zaman * 1.9);

        // Metin boyutu kullanılabilir genişliğe göre ölçeklenir (dar panellerde taşma olmaz).
        float baslikBoyut = Math.Clamp(Width / 26f, 9.5f, 15f);
        float altBoyut = Math.Clamp(Width / 44f, 8f, 9.5f);
        using var baslikFontu = TemaRenkleri.BaslikFont(baslikBoyut);
        using var altFontu = TemaRenkleri.GovdeFont(altBoyut);

        int metinGenislik = Math.Max(80, Width - 32);
        const TextFormatFlags olcuBayraklari =
            TextFormatFlags.WordBreak | TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;

        var baslikOlcu = _baslik.Length > 0
            ? TextRenderer.MeasureText(_baslik, baslikFontu, new Size(metinGenislik, 400), olcuBayraklari)
            : Size.Empty;

        var altOlcu = _altBaslik.Length > 0
            ? TextRenderer.MeasureText(_altBaslik, altFontu, new Size(metinGenislik, 400), olcuBayraklari)
            : Size.Empty;

        float icerik = yaricap * 2 + 2;
        if (_baslik.Length > 0) icerik += baslikOlcu.Height + 10;
        if (_altBaslik.Length > 0) icerik += altOlcu.Height + 6;

        float ust = Math.Max(8f, (Height - icerik) / 2f);
        var merkez = new PointF(Width / 2f, ust + yaricap + 2);

        IsiltiCiz(g, merkez, yaricap, nabiz);
        if (ParcaciklarAktif) ParcaciklariCiz(g);
        HalkaCiz(g, merkez, yaricap);

        var durum = g.Save();
        g.TranslateTransform(merkez.X, merkez.Y);
        SimgeCiz(g, Simge, yaricap, nabiz);
        g.Restore(durum);

        float y = merkez.Y + yaricap + 16;

        if (_baslik.Length > 0)
        {
            TextRenderer.DrawText(
                g,
                _baslik,
                baslikFontu,
                new Rectangle(16, (int)y, metinGenislik, baslikOlcu.Height + 2),
                TemaRenkleri.MetinKoyu,
                olcuBayraklari);
            y += baslikOlcu.Height + 6;
        }

        if (_altBaslik.Length > 0)
        {
            TextRenderer.DrawText(
                g,
                _altBaslik,
                altFontu,
                new Rectangle(16, (int)y, metinGenislik, Math.Max(24, (int)(Height - y - 6))),
                TemaRenkleri.MetinSoluk,
                olcuBayraklari | TextFormatFlags.Top);
        }
    }

    private void IsiltiCiz(Graphics g, PointF merkez, float yaricap, float nabiz)
    {
        var isiltiYaricap = yaricap * 1.85f + nabiz * 4f;

        using var yol = new GraphicsPath();
        yol.AddEllipse(merkez.X - isiltiYaricap, merkez.Y - isiltiYaricap, isiltiYaricap * 2, isiltiYaricap * 2);

        using var firca = new PathGradientBrush(yol)
        {
            CenterColor = Color.FromArgb((int)(30 + nabiz * 14), NeonCizim.Mor),
            SurroundColors = new[] { Color.FromArgb(0, NeonCizim.Mor) }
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

    private void HalkaCiz(Graphics g, PointF merkez, float yaricap)
    {
        var halkaYaricap = yaricap * 1.42f;

        var durum = g.Save();
        g.TranslateTransform(merkez.X, merkez.Y);
        g.RotateTransform(_aci);

        using (var halka = new Pen(Color.FromArgb(52, NeonCizim.Mor), 1.2f)
        {
            DashStyle = DashStyle.Dash,
            DashPattern = new[] { 2f, 7f },
            DashOffset = -_zaman * 4f
        })
        {
            g.DrawEllipse(halka, -halkaYaricap, -halkaYaricap, halkaYaricap * 2, halkaYaricap * 2);
        }

        using (var nokta = new SolidBrush(Color.FromArgb(140, NeonCizim.Camgobegi)))
        {
            g.FillEllipse(nokta, halkaYaricap - 2f, -2f, 4f, 4f);
        }

        g.Restore(durum);
    }

    private static void SimgeCiz(Graphics g, BosDurumSimgesi simge, float r, float nabiz)
    {
        switch (simge)
        {
            case BosDurumSimgesi.Ara:
                AramaCiz(g, r, nabiz);
                break;
            case BosDurumSimgesi.Sohbet:
                SohbetCiz(g, r, nabiz);
                break;
            case BosDurumSimgesi.Kutu:
                KutuCiz(g, r, nabiz);
                break;
            case BosDurumSimgesi.Kalp:
                KalpCiz(g, r, nabiz);
                break;
            case BosDurumSimgesi.Zil:
                ZilCiz(g, r, nabiz);
                break;
            case BosDurumSimgesi.Yuzde:
                YuzdeCiz(g, r, nabiz);
                break;
            case BosDurumSimgesi.Kupa:
                KupaCiz(g, r, nabiz);
                break;
        }
    }

    private static void AramaCiz(Graphics g, float r, float nabiz)
    {
        using var cam = new GraphicsPath();
        var cap = r * 1.24f;
        cam.AddEllipse(-cap / 2f, -cap / 2f, cap, cap);

        using var sap = new GraphicsPath();
        sap.AddLine(cap * 0.34f, cap * 0.34f, r * 0.98f, r * 0.98f);

        NeonCizim.Ciz(g, cam, NeonCizim.Camgobegi, 2.4f, 0.7f + nabiz * 0.3f);
        NeonCizim.Ciz(g, sap, NeonCizim.Mor, 2.6f, 1f);
    }

    private static void SohbetCiz(Graphics g, float r, float nabiz)
    {
        using var arka = NeonCizim.YuvarlakYol(new RectangleF(-r * 0.95f, -r * 0.85f, r * 1.32f, r * 0.98f), r * 0.26f);
        using var arkaKuyruk = new GraphicsPath();
        arkaKuyruk.AddPolygon(new[]
        {
            new PointF(-r * 0.62f, r * 0.10f),
            new PointF(-r * 0.30f, r * 0.10f),
            new PointF(-r * 0.62f, r * 0.42f)
        });
        NeonCizim.Ciz(g, arka, NeonCizim.Mor, 2.2f, 0.85f + nabiz * 0.15f);
        NeonCizim.Ciz(g, arkaKuyruk, NeonCizim.Mor, 2.2f, 0.85f);

        using var on = NeonCizim.YuvarlakYol(new RectangleF(-r * 0.12f, -r * 0.10f, r * 1.16f, r * 0.88f), r * 0.24f);
        using var onKuyruk = new GraphicsPath();
        onKuyruk.AddPolygon(new[]
        {
            new PointF(r * 0.55f, r * 0.76f),
            new PointF(r * 0.86f, r * 0.76f),
            new PointF(r * 0.86f, r * 1.06f)
        });
        NeonCizim.Ciz(g, on, NeonCizim.Camgobegi, 2.2f, 0.6f + nabiz * 0.4f);
        NeonCizim.Ciz(g, onKuyruk, NeonCizim.Camgobegi, 2.2f, 0.8f);
    }

    private static void KutuCiz(Graphics g, float r, float nabiz)
    {
        using var ust = new GraphicsPath();
        ust.AddPolygon(new[]
        {
            new PointF(0, -r * 0.86f),
            new PointF(r * 0.86f, -r * 0.38f),
            new PointF(0, r * 0.10f),
            new PointF(-r * 0.86f, -r * 0.38f)
        });

        using var sol = new GraphicsPath();
        sol.AddLine(-r * 0.86f, -r * 0.38f, -r * 0.86f, r * 0.42f);
        sol.AddLine(-r * 0.86f, r * 0.42f, 0, r * 0.92f);
        sol.AddLine(0, r * 0.92f, 0, r * 0.10f);

        using var sag = new GraphicsPath();
        sag.AddLine(r * 0.86f, -r * 0.38f, r * 0.86f, r * 0.42f);
        sag.AddLine(r * 0.86f, r * 0.42f, 0, r * 0.92f);

        NeonCizim.Ciz(g, ust, NeonCizim.Mor, 2.2f, 0.9f + nabiz * 0.1f);
        NeonCizim.Ciz(g, sol, NeonCizim.Camgobegi, 2.2f, 0.65f + nabiz * 0.2f);
        NeonCizim.Ciz(g, sag, NeonCizim.Camgobegi, 2.2f, 0.5f + nabiz * 0.2f);
    }

    private static void KalpCiz(Graphics g, float r, float nabiz)
    {
        using var kalp = new GraphicsPath();
        kalp.StartFigure();
        kalp.AddBezier(
            new PointF(0, r * 0.92f),
            new PointF(-r * 1.10f, r * 0.10f),
            new PointF(-r * 0.98f, -r * 0.86f),
            new PointF(-r * 0.44f, -r * 0.86f));
        kalp.AddBezier(
            new PointF(-r * 0.44f, -r * 0.86f),
            new PointF(-r * 0.10f, -r * 0.86f),
            new PointF(0, -r * 0.52f),
            new PointF(0, -r * 0.36f));
        kalp.AddBezier(
            new PointF(0, -r * 0.52f),
            new PointF(r * 0.10f, -r * 0.86f),
            new PointF(r * 0.44f, -r * 0.86f),
            new PointF(r * 0.44f, -r * 0.86f));
        kalp.AddBezier(
            new PointF(r * 0.44f, -r * 0.86f),
            new PointF(r * 0.98f, -r * 0.86f),
            new PointF(r * 1.10f, r * 0.10f),
            new PointF(0, r * 0.92f));
        kalp.CloseFigure();

        NeonCizim.Ciz(g, kalp, NeonCizim.Pembe, 2.3f, 0.75f + nabiz * 0.25f);
    }

    private static void ZilCiz(Graphics g, float r, float nabiz)
    {
        using var govde = new GraphicsPath();
        govde.AddBezier(
            new PointF(-r * 0.78f, r * 0.46f),
            new PointF(-r * 0.78f, -r * 0.96f),
            new PointF(r * 0.78f, -r * 0.96f),
            new PointF(r * 0.78f, r * 0.46f));
        govde.AddLine(r * 0.78f, r * 0.46f, r * 0.96f, r * 0.60f);
        govde.AddLine(r * 0.96f, r * 0.60f, -r * 0.96f, r * 0.60f);
        govde.AddLine(-r * 0.96f, r * 0.60f, -r * 0.78f, r * 0.46f);

        using var tokmak = new GraphicsPath();
        tokmak.AddArc(-r * 0.22f, r * 0.66f, r * 0.44f, r * 0.40f, 0f, 180f);

        using var tepe = new GraphicsPath();
        tepe.AddLine(-r * 0.16f, -r * 0.96f, r * 0.16f, -r * 0.96f);

        NeonCizim.Ciz(g, govde, NeonCizim.Mor, 2.2f, 0.9f + nabiz * 0.1f);
        NeonCizim.Ciz(g, tokmak, NeonCizim.Camgobegi, 2.0f, 0.7f + nabiz * 0.3f);
        NeonCizim.Ciz(g, tepe, NeonCizim.Mor, 2.6f, 1f);
    }

    private static void YuzdeCiz(Graphics g, float r, float nabiz)
    {
        using var halka = new GraphicsPath();
        halka.AddEllipse(-r * 0.92f, -r * 0.92f, r * 1.84f, r * 1.84f);

        using var egik = new GraphicsPath();
        egik.AddLine(-r * 0.42f, r * 0.42f, r * 0.42f, -r * 0.42f);

        using var sol = new GraphicsPath();
        sol.AddEllipse(-r * 0.50f, -r * 0.56f, r * 0.30f, r * 0.30f);

        using var sag = new GraphicsPath();
        sag.AddEllipse(r * 0.20f, r * 0.26f, r * 0.30f, r * 0.30f);

        NeonCizim.Ciz(g, halka, NeonCizim.Mor, 2.2f, 0.8f + nabiz * 0.2f);
        NeonCizim.Ciz(g, egik, NeonCizim.Camgobegi, 2.4f, 1f);
        NeonCizim.Ciz(g, sol, NeonCizim.Camgobegi, 1.8f, 0.85f);
        NeonCizim.Ciz(g, sag, NeonCizim.Camgobegi, 1.8f, 0.85f);
    }

    private static void KupaCiz(Graphics g, float r, float nabiz)
    {
        using var kupa = new GraphicsPath();
        kupa.AddBezier(
            new PointF(-r * 0.58f, -r * 0.72f),
            new PointF(-r * 0.58f, r * 0.28f),
            new PointF(-r * 0.10f, r * 0.42f),
            new PointF(0, r * 0.42f));
        kupa.AddBezier(
            new PointF(0, r * 0.42f),
            new PointF(r * 0.10f, r * 0.42f),
            new PointF(r * 0.58f, r * 0.28f),
            new PointF(r * 0.58f, -r * 0.72f));
        kupa.AddLine(r * 0.58f, -r * 0.72f, -r * 0.58f, -r * 0.72f);

        using var govde = new GraphicsPath();
        govde.AddLine(-r * 0.34f, -r * 0.98f, r * 0.34f, -r * 0.98f);

        using var sapSol = new GraphicsPath();
        sapSol.AddArc(-r * 1.06f, -r * 0.66f, r * 0.58f, r * 0.58f, 90f, 180f);

        using var sapSag = new GraphicsPath();
        sapSag.AddArc(r * 0.48f, -r * 0.66f, r * 0.58f, r * 0.58f, 270f, 180f);

        using var ayak = new GraphicsPath();
        ayak.AddLine(0, r * 0.42f, 0, r * 0.74f);
        ayak.AddLine(-r * 0.44f, r * 0.74f, r * 0.44f, r * 0.74f);

        NeonCizim.Ciz(g, kupa, NeonCizim.Mor, 2.2f, 0.9f + nabiz * 0.1f);
        NeonCizim.Ciz(g, govde, NeonCizim.Camgobegi, 2.4f, 1f);
        NeonCizim.Ciz(g, sapSol, NeonCizim.Camgobegi, 2.0f, 0.7f + nabiz * 0.2f);
        NeonCizim.Ciz(g, sapSag, NeonCizim.Camgobegi, 2.0f, 0.7f + nabiz * 0.2f);
        NeonCizim.Ciz(g, ayak, NeonCizim.Mor, 2.2f, 0.85f);
    }
}

/// <summary>
/// Boş durum görsellerinde kullanılan simgeler.
/// </summary>
public enum BosDurumSimgesi
{
    Ara,
    Sohbet,
    Kutu,
    Kalp,
    Zil,
    Yuzde,
    Kupa
}
