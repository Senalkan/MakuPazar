using System.ComponentModel;
using System.Drawing.Drawing2D;
using Timer = System.Windows.Forms.Timer;

namespace MakuPazar.WinForms.UI;

/// <summary>
/// Titresimsiz animasyonlar icin DoubleBuffered panel.
/// </summary>
public class CiftTamponluPanel : Panel
{
    public CiftTamponluPanel()
    {
        DoubleBuffered = true;
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);
        UpdateStyles();
    }
}

/// <summary>
/// Yuvarlatilmis koseli, degrade ust vurgu seritli ve hover isiltili modern kart paneli.
/// </summary>
public sealed class YuvarlakKartPanel : CiftTamponluPanel
{
    private bool _uzerinde;

    // [DesignerSerializationVisibility(...)] Attribute (Nitelik):
    // Visual Studio Form Tasarımcısının bu özel get/set özelliğine otomatik kod üretmesini engeller.
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int KoseYaricapi { get; set; } = 14;
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color KartRengi { get; set; } = TemaRenkleri.KartArkaPlan;
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color KenarlikRengi { get; set; } = TemaRenkleri.Kenarlik;
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color HoverKenarlikRengi { get; set; } = TemaRenkleri.Mor;
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool HoverAktif { get; set; } = false;
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool UstVurguCizgisi { get; set; } = true;

    public YuvarlakKartPanel()
    {
        BackColor = Color.Transparent;
        Padding = new Padding(18);
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        if (HoverAktif)
        {
            _uzerinde = true;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (HoverAktif)
        {
            _uzerinde = false;
            Invalidate();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (Width < 6 || Height < 6)
        {
            base.OnPaint(e);
            return;
        }

        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var alan = new Rectangle(2, 2, Width - 5, Height - 5);
        using var yol = YuvarlakDikdortgenYolu(alan, KoseYaricapi);

        // Acik ve Pembe-Yesil temalarda yumusak derinlik golgesi; hover'da renkli hale
        if (_uzerinde && HoverAktif)
        {
            Color haleRengi = TemaRenkleri.AktifMod == TemaModu.PembeYesil
                ? TemaRenkleri.Basari
                : HoverKenarlikRengi;
            using var disHale = new Pen(Color.FromArgb(46, haleRengi), 4f);
            g.DrawPath(disHale, yol);
        }
        else if (TemaRenkleri.AcikTemaMi)
        {
            var golgeAlan = new Rectangle(alan.X, alan.Y + 1, alan.Width, alan.Height);
            using var golgeYol = YuvarlakDikdortgenYolu(golgeAlan, KoseYaricapi);
            using var golgeKalem = new Pen(Color.FromArgb(20, 15, 23, 42), 2f);
            g.DrawPath(golgeKalem, golgeYol);
        }

        using (var dolgu = new SolidBrush(KartRengi))
        {
            g.FillPath(dolgu, yol);
        }

        // Kart ust kenarinda zarif degrade isik seridi (Pembe-Yesil temada Pembe -> Zumrut Yesili)
        if (UstVurguCizgisi && alan.Width > 28)
        {
            var durum = g.Save();
            g.SetClip(yol);

            int alfa = (_uzerinde && HoverAktif)
                ? 210
                : TemaRenkleri.AktifMod == TemaModu.PembeYesil ? 145 : 75;

            var seritRect = new Rectangle(alan.X, alan.Y, alan.Width, 3);
            using var seritFirca = new LinearGradientBrush(
                seritRect,
                Color.FromArgb(alfa, TemaRenkleri.Mor),
                Color.FromArgb(alfa, TemaRenkleri.VurguIkincil),
                LinearGradientMode.Horizontal);
            g.FillRectangle(seritFirca, seritRect);
            g.Restore(durum);
        }

        Color aktifKenarlik = (_uzerinde && HoverAktif)
            ? (TemaRenkleri.AktifMod == TemaModu.PembeYesil ? TemaRenkleri.Basari : HoverKenarlikRengi)
            : KenarlikRengi;

        using var kalem = new Pen(aktifKenarlik, _uzerinde && HoverAktif ? 1.9f : 1.15f);
        g.DrawPath(kalem, yol);

        base.OnPaint(e);
    }

    public static GraphicsPath YuvarlakDikdortgenYolu(Rectangle rect, int radius)
    {
        var yol = new GraphicsPath();
        int r = Math.Max(2, Math.Min(radius, Math.Min(rect.Width, rect.Height) / 2));
        int d = r * 2;
        yol.AddArc(rect.X, rect.Y, d, d, 180, 90);
        yol.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
        yol.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        yol.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
        yol.CloseFigure();
        return yol;
    }
}

/// <summary>
/// Yuvarlak koseli ve yumusak hover gecisli modern buton.
/// </summary>
public sealed class ModernButon : Button
{
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int KoseYaricapi { get; set; } = 10;
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color NormalRenk { get; set; } = TemaRenkleri.Mor;
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color HoverRenk { get; set; } = TemaRenkleri.MorHover;

    public ModernButon()
    {
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        BackColor = NormalRenk;
        ForeColor = Color.White;
        Font = TemaRenkleri.AltBaslikFont(10f);
        Cursor = Cursors.Hand;
        Size = new Size(160, 42);
        UseMnemonic = false;
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        if (Enabled)
            AnimasyonYardimcisi.RenkGecisi(this, HoverRenk, 130);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (Enabled)
            AnimasyonYardimcisi.RenkGecisi(this, NormalRenk, 160);
    }

    protected override void OnPaint(PaintEventArgs pevent)
    {
        base.OnPaint(pevent);
        if (Width > 8 && Height > 8)
        {
            pevent.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var ustIsilti = new Pen(Color.FromArgb(52, 255, 255, 255), 1.2f);
            pevent.Graphics.DrawLine(ustIsilti, KoseYaricapi, 1, Width - KoseYaricapi, 1);
            using var altDerinlik = new Pen(Color.FromArgb(40, 0, 0, 0), 1.5f);
            pevent.Graphics.DrawLine(altDerinlik, KoseYaricapi, Height - 2, Width - KoseYaricapi, Height - 2);
        }
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (Width > 0 && Height > 0)
        {
            using var yol = YuvarlakKartPanel.YuvarlakDikdortgenYolu(new Rectangle(0, 0, Width, Height), KoseYaricapi);
            var eski = Region;
            Region = new Region(yol);
            eski?.Dispose();
        }
    }
}

/// <summary>
/// Ust cubukta ve giris ekraninda canli tema gecisi saglayan kapsul secici:
/// Koyu | Acik | Pembe-Yesil
/// </summary>
public sealed class TemaSeciciKontrol : Control
{
    private readonly (TemaModu Mod, string Etiket)[] _secenekler =
    {
        (TemaModu.Koyu, "🌙 Koyu"),
        (TemaModu.Acik, "☀️ Açık"),
        (TemaModu.PembeYesil, "🌸🌿 Pembe")
    };

    private int _uzerinde = -1;

    public TemaSeciciKontrol()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.UserPaint |
            ControlStyles.ResizeRedraw |
            ControlStyles.SupportsTransparentBackColor,
            true);

        Size = new Size(258, 34);
        BackColor = Color.Transparent;
        Cursor = Cursors.Hand;
        TabStop = false;

        TemaRenkleri.TemaDegisti += TemaDegisti_Yakala;
    }

    private void TemaDegisti_Yakala(object? sender, EventArgs e)
    {
        if (!IsDisposed)
            Invalidate();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            TemaRenkleri.TemaDegisti -= TemaDegisti_Yakala;
        base.Dispose(disposing);
    }

    private Rectangle[] BolmeleriHesapla()
    {
        var sonuc = new Rectangle[_secenekler.Length];
        int icBosluk = 3;
        int kullanilabilir = Math.Max(30, Width - icBosluk * 2);
        int parca = kullanilabilir / _secenekler.Length;

        for (int i = 0; i < _secenekler.Length; i++)
        {
            int x = icBosluk + i * parca;
            int w = (i == _secenekler.Length - 1) ? (Width - icBosluk - x) : parca;
            sonuc[i] = new Rectangle(x, icBosluk, Math.Max(10, w), Math.Max(10, Height - icBosluk * 2));
        }

        return sonuc;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var bolmeler = BolmeleriHesapla();
        int bulunan = -1;
        for (int i = 0; i < bolmeler.Length; i++)
        {
            if (bolmeler[i].Contains(e.Location))
            {
                bulunan = i;
                break;
            }
        }

        if (bulunan != _uzerinde)
        {
            _uzerinde = bulunan;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _uzerinde = -1;
        Invalidate();
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (e.Button != MouseButtons.Left)
            return;

        var bolmeler = BolmeleriHesapla();
        for (int i = 0; i < bolmeler.Length; i++)
        {
            if (bolmeler[i].Contains(e.Location))
            {
                TemaRenkleri.ModuAyarla(_secenekler[i].Mod);
                break;
            }
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (Width < 20 || Height < 12)
            return;

        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var disAlan = new Rectangle(1, 1, Width - 3, Height - 3);
        using (var disYol = YuvarlakKartPanel.YuvarlakDikdortgenYolu(disAlan, Height / 2))
        {
            using var zemin = new SolidBrush(TemaRenkleri.GirdiArkaPlan);
            using var kenar = new Pen(TemaRenkleri.Kenarlik, 1.1f);
            g.FillPath(zemin, disYol);
            g.DrawPath(kenar, disYol);
        }

        var bolmeler = BolmeleriHesapla();
        using var font = TemaRenkleri.AltBaslikFont(8.25f);

        for (int i = 0; i < _secenekler.Length; i++)
        {
            bool aktif = TemaRenkleri.AktifMod == _secenekler[i].Mod;
            var kutu = bolmeler[i];

            if (aktif)
            {
                using var seciliYol = YuvarlakKartPanel.YuvarlakDikdortgenYolu(kutu, kutu.Height / 2);
                Color bitisRengi = _secenekler[i].Mod == TemaModu.PembeYesil
                    ? TemaRenkleri.Basari
                    : TemaRenkleri.MorHover;
                using var gecis = new LinearGradientBrush(
                    kutu,
                    TemaRenkleri.Mor,
                    bitisRengi,
                    LinearGradientMode.Horizontal);
                g.FillPath(gecis, seciliYol);
            }
            else if (i == _uzerinde)
            {
                using var hoverYol = YuvarlakKartPanel.YuvarlakDikdortgenYolu(kutu, kutu.Height / 2);
                using var hoverFirca = new SolidBrush(Color.FromArgb(30, TemaRenkleri.Mor));
                g.FillPath(hoverFirca, hoverYol);
            }

            Color metinRengi = aktif
                ? Color.White
                : (i == _uzerinde ? TemaRenkleri.MetinKoyu : TemaRenkleri.MetinSoluk);

            TextRenderer.DrawText(
                g,
                _secenekler[i].Etiket,
                font,
                kutu,
                metinRengi,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        }
    }
}

/// <summary>
/// Sag alttan kayarak acilan modern bildirim kutusu (Toast).
/// </summary>
public sealed class ToastBildirim : Form
{
    private readonly Timer _kapanmaTimer;

    private ToastBildirim(string baslik, string mesaj, bool basarili)
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        Size = new Size(346, 80);
        BackColor = basarili ? TemaRenkleri.Lacivert : Color.FromArgb(127, 29, 29);

        var serit = new Panel
        {
            Dock = DockStyle.Left,
            Width = 7,
            BackColor = basarili ? TemaRenkleri.Basari : TemaRenkleri.Hata
        };

        var lblBaslik = new Label
        {
            Text = (basarili ? "✔  " : "✖  ") + baslik,
            ForeColor = Color.White,
            Font = TemaRenkleri.AltBaslikFont(10f),
            Location = new Point(18, 12),
            AutoSize = true
        };

        var lblMesaj = new Label
        {
            Text = mesaj,
            ForeColor = Color.FromArgb(232, 238, 246),
            Font = TemaRenkleri.KucukFont(9f),
            Location = new Point(18, 36),
            Size = new Size(310, 34)
        };

        Controls.Add(lblMesaj);
        Controls.Add(lblBaslik);
        Controls.Add(serit);

        using var yol = YuvarlakKartPanel.YuvarlakDikdortgenYolu(new Rectangle(0, 0, Width, Height), 12);
        Region = new Region(yol);

        _kapanmaTimer = new Timer { Interval = 2800 };
        _kapanmaTimer.Tick += (_, _) =>
        {
            _kapanmaTimer.Stop();
            Close();
            Dispose();
        };
    }

    public static void Goster(Control sahip, string baslik, string mesaj, bool basarili = true)
    {
        var toast = new ToastBildirim(baslik, mesaj, basarili);
        var ekran = Screen.FromControl(sahip).WorkingArea;
        int hedefX = ekran.Right - toast.Width - 22;
        int hedefY = ekran.Bottom - toast.Height - 22;

        toast.Location = new Point(hedefX, hedefY + 24);
        toast.Opacity = 0.0;
        toast.Show(sahip.FindForm());

        var baslangic = Environment.TickCount64;
        var acilisTimer = new Timer { Interval = 15 };
        acilisTimer.Tick += (_, _) =>
        {
            if (toast.IsDisposed)
            {
                acilisTimer.Stop();
                acilisTimer.Dispose();
                return;
            }

            double oran = Math.Min(1.0, (Environment.TickCount64 - baslangic) / 220.0);
            double ease = 1.0 - Math.Pow(1.0 - oran, 3);
            toast.Top = (int)(hedefY + 24 - (24 * ease));
            toast.Opacity = ease;

            if (oran >= 1.0)
            {
                toast.Top = hedefY;
                toast.Opacity = 1.0;
                acilisTimer.Stop();
                acilisTimer.Dispose();
                toast._kapanmaTimer.Start();
            }
        };
        acilisTimer.Start();
    }
}

/// <summary>
/// Aktif temaya duyarli DataGridView bicimlendirme yardimcisi.
/// Pembe &amp; Yesil temada pembe satirlarin arasina ferah nane yesili zebra satirlar yerlestirir.
/// </summary>
public static class TabloStili
{
    // Fare-ustu (hover) satir vurgusu ayni tabloya birden fazla kez baglanmasin diye izlenir.
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<DataGridView, object> HoverBagli = new();

    private static void SatirHoverBagla(DataGridView dgv)
    {
        if (HoverBagli.TryGetValue(dgv, out _)) return;
        HoverBagli.Add(dgv, new object());

        dgv.CellMouseEnter += (_, e) =>
        {
            if (e.RowIndex < 0 || e.RowIndex >= dgv.Rows.Count) return;
            dgv.Cursor = Cursors.Hand;
            dgv.Rows[e.RowIndex].DefaultCellStyle.BackColor =
                KarisimRenk(dgv.DefaultCellStyle.BackColor, TemaRenkleri.Mor, TemaRenkleri.AcikTemaMi ? 0.16f : 0.22f);
        };

        dgv.CellMouseLeave += (_, e) =>
        {
            if (e.RowIndex < 0 || e.RowIndex >= dgv.Rows.Count) return;
            dgv.Cursor = Cursors.Default;
            dgv.Rows[e.RowIndex].DefaultCellStyle.BackColor = Color.Empty;
        };
    }

    private static Color KarisimRenk(Color taban, Color vurgu, float oran)
    {
        int r = (int)Math.Round(taban.R + (vurgu.R - taban.R) * oran);
        int g = (int)Math.Round(taban.G + (vurgu.G - taban.G) * oran);
        int b = (int)Math.Round(taban.B + (vurgu.B - taban.B) * oran);
        return Color.FromArgb(r, g, b);
    }

    public static void Uygula(DataGridView dgv)
    {
        SatirHoverBagla(dgv);
        Color secimMetin = TemaRenkleri.AcikTemaMi ? TemaRenkleri.MetinKoyu : Color.White;

        dgv.BackgroundColor = TemaRenkleri.KartArkaPlan;
        dgv.BorderStyle = BorderStyle.None;
        dgv.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        dgv.GridColor = TemaRenkleri.Kenarlik;
        dgv.EnableHeadersVisualStyles = false;
        dgv.RowHeadersVisible = false;
        dgv.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        dgv.MultiSelect = false;
        dgv.AllowUserToAddRows = false;
        dgv.AllowUserToDeleteRows = false;
        dgv.ReadOnly = true;
        dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        dgv.RowTemplate.Height = 38;
        dgv.ColumnHeadersHeight = 42;
        dgv.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;

        dgv.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = TemaRenkleri.TabloBaslikArka,
            ForeColor = TemaRenkleri.MetinKoyu,
            SelectionBackColor = TemaRenkleri.TabloBaslikArka,
            SelectionForeColor = TemaRenkleri.MetinKoyu,
            Font = TemaRenkleri.AltBaslikFont(9.25f),
            Padding = new Padding(8, 0, 8, 0)
        };

        dgv.DefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = TemaRenkleri.KartArkaPlan,
            ForeColor = TemaRenkleri.MetinKoyu,
            SelectionBackColor = TemaRenkleri.AcikMor,
            SelectionForeColor = secimMetin,
            Font = TemaRenkleri.GovdeFont(9.5f),
            Padding = new Padding(8, 0, 8, 0)
        };

        dgv.AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = TemaRenkleri.AlternatifSatirArka,
            ForeColor = TemaRenkleri.MetinKoyu,
            SelectionBackColor = TemaRenkleri.AcikMor,
            SelectionForeColor = secimMetin
        };
    }
}
