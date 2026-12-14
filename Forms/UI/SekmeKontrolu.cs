using System.Drawing.Drawing2D;
using Timer = System.Windows.Forms.Timer;

namespace MakuPazar.WinForms.UI;

/// <summary>
/// Koyu temaya uygun sekme kontrolü. Sekme başlıkları özel olarak çizilir;
/// seçili sekmenin altındaki neon gösterge yumuşak bir şekilde kayarak yer değiştirir.
/// </summary>
public sealed class SekmeKontrolu : Panel
{
    private sealed class Sekme
    {
        public string Baslik = string.Empty;
        public Panel Sayfa = null!;
    }

    /// <summary>Sekme şeridinin yüksekliği.</summary>
    public const int SeritYuksekligi = 54;

    private readonly List<Sekme> _sekmeler = new();
    private readonly Panel _icerik;
    private readonly Timer _zamanlayici;
    private readonly Font _yaziFontu = TemaRenkleri.AltBaslikFont(10f);

    private int _secili = -1;
    private int _uzerinde = -1;
    private float _gostergeX;
    private float _gostergeGenislik;
    private float _hedefX;
    private float _hedefGenislik;
    private float _faz;

    public SekmeKontrolu()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.UserPaint |
            ControlStyles.ResizeRedraw |
            ControlStyles.Selectable,
            true);

        TabStop = true;
        BackColor = TemaRenkleri.ArkaPlan;

        _icerik = new Panel
        {
            BackColor = TemaRenkleri.ArkaPlan,
            Padding = new Padding(2, 10, 2, 2)
        };
        Controls.Add(_icerik);

        _zamanlayici = new Timer { Interval = 33 };
        _zamanlayici.Tick += (_, _) => AdimAt();
    }

    /// <summary>Seçili sekme değiştiğinde tetiklenir.</summary>
    public event EventHandler? SeciliDegisti;

    /// <summary>Seçili sekmenin sırası.</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public int SeciliIndex
    {
        get => _secili;
        set
        {
            if (value < 0 || value >= _sekmeler.Count || value == _secili) return;

            _secili = value;
            for (int i = 0; i < _sekmeler.Count; i++)
            {
                _sekmeler[i].Sayfa.Visible = i == _secili;
            }

            GostergeHedefiniGuncelle();
            SeciliDegisti?.Invoke(this, EventArgs.Empty);
            SeridiGecersizKil();
        }
    }

    /// <summary>
    /// Yeni bir sekme ekler ve içine yerleştirilecek paneli döndürür.
    /// </summary>
    public Panel SekmeEkle(string baslik)
    {
        var sayfa = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = TemaRenkleri.ArkaPlan,
            Visible = false
        };

        _icerik.Controls.Add(sayfa);
        _sekmeler.Add(new Sekme { Baslik = baslik, Sayfa = sayfa });

        if (_secili < 0)
        {
            SeciliIndex = 0;
        }

        SeridiGecersizKil();
        return sayfa;
    }

    protected override void OnLayout(LayoutEventArgs levent)
    {
        base.OnLayout(levent);

        int yukseklik = Math.Max(0, Height - SeritYuksekligi);
        _icerik.SetBounds(0, SeritYuksekligi, Width, yukseklik);
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);

        if (Visible)
        {
            GostergeHedefiniGuncelle();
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
            _zamanlayici.Stop();
            _zamanlayici.Dispose();
            _yaziFontu.Dispose();
        }

        base.Dispose(disposing);
    }

    private void GostergeHedefiniGuncelle()
    {
        if (_secili < 0) return;

        var alanlar = AlanlariHesapla();
        if (_secili >= alanlar.Length) return;

        var alan = alanlar[_secili];
        _hedefX = alan.Left + 14;
        _hedefGenislik = Math.Max(24f, alan.Width - 28);

        if (_gostergeGenislik <= 0)
        {
            _gostergeX = _hedefX;
            _gostergeGenislik = _hedefGenislik;
        }

        _zamanlayici.Start();
    }

    private void AdimAt()
    {
        if (IsDisposed) return;

        _faz += 0.033f;
        bool hareketVar = Math.Abs(_hedefX - _gostergeX) > 0.4f ||
                          Math.Abs(_hedefGenislik - _gostergeGenislik) > 0.4f;

        if (hareketVar)
        {
            _gostergeX += (_hedefX - _gostergeX) * 0.24f;
            _gostergeGenislik += (_hedefGenislik - _gostergeGenislik) * 0.24f;
        }

        SeridiGecersizKil();
    }

    private void SeridiGecersizKil()
    {
        if (IsDisposed || !IsHandleCreated) return;
        Invalidate(new Rectangle(0, 0, Width, SeritYuksekligi));
    }

    private Rectangle[] AlanlariHesapla()
    {
        var sonuc = new Rectangle[_sekmeler.Count];
        int x = 2;

        for (int i = 0; i < _sekmeler.Count; i++)
        {
            var boyut = TextRenderer.MeasureText(
                _sekmeler[i].Baslik,
                _yaziFontu,
                new Size(int.MaxValue, int.MaxValue),
                TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            int genislik = boyut.Width + 36;
            sonuc[i] = new Rectangle(x, 5, genislik, 42);
            x += genislik + 4;
        }

        return sonuc;
    }

    private int IndeksBul(Point nokta)
    {
        if (nokta.Y > SeritYuksekligi) return -1;

        var alanlar = AlanlariHesapla();
        for (int i = 0; i < alanlar.Length; i++)
        {
            if (alanlar[i].Contains(nokta)) return i;
        }

        return -1;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);

        int indeks = IndeksBul(e.Location);
        if (indeks != _uzerinde)
        {
            _uzerinde = indeks;
            Cursor = indeks >= 0 ? Cursors.Hand : Cursors.Default;
            SeridiGecersizKil();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _uzerinde = -1;
        Cursor = Cursors.Default;
        SeridiGecersizKil();
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);

        int indeks = IndeksBul(e.Location);
        if (indeks >= 0)
        {
            SeciliIndex = indeks;
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        if (e.KeyCode == Keys.Right || e.KeyCode == Keys.Down)
        {
            SeciliIndex = Math.Min(_sekmeler.Count - 1, _secili + 1);
            e.Handled = true;
        }
        else if (e.KeyCode == Keys.Left || e.KeyCode == Keys.Up)
        {
            SeciliIndex = Math.Max(0, _secili - 1);
            e.Handled = true;
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        using (var zemin = new SolidBrush(BackColor))
        {
            g.FillRectangle(zemin, 0, 0, Width, SeritYuksekligi);
        }

        using (var altCizgi = new Pen(Color.FromArgb(55, TemaRenkleri.Kenarlik), 1f))
        {
            g.DrawLine(altCizgi, 4, SeritYuksekligi - 1, Width - 4, SeritYuksekligi - 1);
        }

        var alanlar = AlanlariHesapla();

        for (int i = 0; i < alanlar.Length; i++)
        {
            bool secili = i == _secili;

            if (secili)
            {
                using var seciliYol = YuvarlakKartPanel.YuvarlakDikdortgenYolu(alanlar[i], 10);
                using var seciliDolgu = new SolidBrush(Color.FromArgb(TemaRenkleri.AcikTemaMi ? 110 : 45, TemaRenkleri.AcikMor));
                g.FillPath(seciliDolgu, seciliYol);
            }
            else if (i == _uzerinde)
            {
                using var yol = YuvarlakKartPanel.YuvarlakDikdortgenYolu(alanlar[i], 10);
                using var dolgu = new SolidBrush(Color.FromArgb(26, TemaRenkleri.Mor));
                g.FillPath(dolgu, yol);
            }

            var renk = secili
                ? TemaRenkleri.MetinKoyu
                : i == _uzerinde
                    ? TemaRenkleri.Mor
                    : TemaRenkleri.MetinSoluk;

            TextRenderer.DrawText(
                g,
                _sekmeler[i].Baslik,
                _yaziFontu,
                alanlar[i],
                renk,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        }

        if (_secili < 0 || _gostergeGenislik <= 1) return;

        var serit = new RectangleF(_gostergeX, SeritYuksekligi - 5f, _gostergeGenislik, 3f);

        // Neon hale
        for (int katman = 3; katman >= 1; katman--)
        {
            using var hale = new Pen(Color.FromArgb(16 * katman, NeonCizim.Mor), 3f + katman * 2.5f)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round
            };
            g.DrawLine(hale, serit.X, serit.Y + 1.5f, serit.Right, serit.Y + 1.5f);
        }

        // Ana gösterge
        using (var gecis = new LinearGradientBrush(serit, NeonCizim.Mor, NeonCizim.Camgobegi, LinearGradientMode.Horizontal))
        using (var kalem = new Pen(gecis, 3f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
        {
            g.DrawLine(kalem, serit.X, serit.Y + 1.5f, serit.Right, serit.Y + 1.5f);
        }

        // Gezinen parıltı
        float isikX = serit.X + (0.5f + 0.5f * (float)Math.Sin(_faz * 1.9f)) * serit.Width;
        using (var parilti = new SolidBrush(Color.FromArgb(150, 255, 255, 255)))
        {
            g.FillEllipse(parilti, isikX - 1.6f, serit.Y - 0.4f, 3.2f, 4.6f);
        }
    }
}
