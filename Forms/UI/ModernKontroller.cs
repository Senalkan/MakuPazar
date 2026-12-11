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
/// Yuvarlatilmis koseli, istege bagli hover efektli modern kart paneli.
/// </summary>
public sealed class YuvarlakKartPanel : CiftTamponluPanel
{
    private bool _uzerinde;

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
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var alan = new Rectangle(1, 1, Width - 3, Height - 3);
        using var yol = YuvarlakDikdortgenYolu(alan, KoseYaricapi);
        using var dolgu = new SolidBrush(KartRengi);
        using var kalem = new Pen(_uzerinde && HoverAktif ? HoverKenarlikRengi : KenarlikRengi, _uzerinde && HoverAktif ? 1.8f : 1.1f);

        e.Graphics.FillPath(dolgu, yol);
        e.Graphics.DrawPath(kalem, yol);
        base.OnPaint(e);
    }

    public static GraphicsPath YuvarlakDikdortgenYolu(Rectangle rect, int radius)
    {
        var yol = new GraphicsPath();
        int d = radius * 2;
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

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (Width > 0 && Height > 0)
        {
            using var yol = YuvarlakKartPanel.YuvarlakDikdortgenYolu(new Rectangle(0, 0, Width, Height), KoseYaricapi);
            Region = new Region(yol);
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
        Size = new Size(340, 78);
        BackColor = basarili ? TemaRenkleri.Lacivert : Color.FromArgb(127, 29, 29);

        var serit = new Panel
        {
            Dock = DockStyle.Left,
            Width = 6,
            BackColor = basarili ? TemaRenkleri.Basari : TemaRenkleri.Hata
        };

        var lblBaslik = new Label
        {
            Text = baslik,
            ForeColor = Color.White,
            Font = TemaRenkleri.AltBaslikFont(10f),
            Location = new Point(18, 12),
            AutoSize = true
        };

        var lblMesaj = new Label
        {
            Text = mesaj,
            ForeColor = Color.FromArgb(226, 232, 240),
            Font = TemaRenkleri.KucukFont(9f),
            Location = new Point(18, 36),
            Size = new Size(305, 34)
        };

        Controls.Add(lblMesaj);
        Controls.Add(lblBaslik);
        Controls.Add(serit);

        using var yol = YuvarlakKartPanel.YuvarlakDikdortgenYolu(new Rectangle(0, 0, Width, Height), 10);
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
/// Koyu tema DataGridView bicimlendirme yardimcisi.
/// </summary>
public static class TabloStili
{
    public static void Uygula(DataGridView dgv)
    {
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
        dgv.ColumnHeadersHeight = 40;
        dgv.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;

        dgv.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = TemaRenkleri.Lacivert,
            ForeColor = TemaRenkleri.MetinKoyu,
            Font = TemaRenkleri.AltBaslikFont(9.25f),
            Padding = new Padding(8, 0, 8, 0)
        };

        dgv.DefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = TemaRenkleri.KartArkaPlan,
            ForeColor = TemaRenkleri.MetinKoyu,
            SelectionBackColor = TemaRenkleri.AcikMor,
            SelectionForeColor = Color.White,
            Font = TemaRenkleri.GovdeFont(9.5f),
            Padding = new Padding(8, 0, 8, 0)
        };

        dgv.AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = TemaRenkleri.GirdiArkaPlan,
            ForeColor = TemaRenkleri.MetinKoyu,
            SelectionBackColor = TemaRenkleri.AcikMor,
            SelectionForeColor = Color.White
        };
    }
}

/// <summary>
/// Koyu tema sekme (TabControl) bicimlendirme yardimcisi.
/// Sekme basliklarini koyu zemin uzerinde cizer; secili sekmeyi vurgu rengiyle isaretler.
/// </summary>
public static class KoyuSekmeStili
{
    public static void Uygula(TabControl sekmeler)
    {
        sekmeler.DrawMode = TabDrawMode.OwnerDrawFixed;
        sekmeler.SizeMode = TabSizeMode.Fixed;
        sekmeler.ItemSize = new Size(168, 36);
        sekmeler.Padding = new Point(14, 6);
        sekmeler.BackColor = TemaRenkleri.ArkaPlan;

        foreach (TabPage sayfa in sekmeler.TabPages)
            sayfa.BackColor = TemaRenkleri.ArkaPlan;

        sekmeler.DrawItem += (_, e) =>
        {
            var sayfa = e.Index >= 0 && e.Index < sekmeler.TabPages.Count
                ? sekmeler.TabPages[e.Index]
                : null;
            if (sayfa is null) return;

            bool secili = e.Index == sekmeler.SelectedIndex;
            var zemin = secili ? TemaRenkleri.AcikMor : TemaRenkleri.KartArkaPlan;

            using var firca = new SolidBrush(zemin);
            e.Graphics.FillRectangle(firca, e.Bounds);

            if (secili)
            {
                using var vurgu = new SolidBrush(TemaRenkleri.Mor);
                e.Graphics.FillRectangle(vurgu, e.Bounds.Left, e.Bounds.Bottom - 3, e.Bounds.Width, 3);
            }

            using var yazi = new SolidBrush(secili ? TemaRenkleri.MetinKoyu : TemaRenkleri.MetinSoluk);
            using var format = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center
            };
            e.Graphics.DrawString(sayfa.Text, TemaRenkleri.AltBaslikFont(9.5f), yazi, e.Bounds, format);
        };
    }
}
