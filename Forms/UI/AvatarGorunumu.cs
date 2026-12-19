using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Globalization;

namespace MakuPazar.WinForms.UI;

/// <summary>
/// Profil fotoğrafını dairesel biçimde gösteren, fotoğraf yoksa ad-soyad
/// baş harflerinden degrade bir avatar üreten kontrol. Çevresindeki neon halka
/// aynı kontrol içinde çizilir; böylece saydamlık/örtüşme sorunu oluşmaz.
/// </summary>
public sealed class AvatarGorunumu : Control
{
    private const int HalkaPayi = 30;
    private static readonly object OnbellekKilit = new();
    private static readonly Dictionary<string, (DateTime YazmaZamaniUtc, Image? Resim)> Onbellek = new(StringComparer.OrdinalIgnoreCase);

    private Image? _foto;
    private string _adSoyad = string.Empty;
    private string? _fotoYolu;
    private bool _halkaGoster = true;

    public AvatarGorunumu()
    {
        SetStyle(
            ControlStyles.SupportsTransparentBackColor |
            ControlStyles.UserPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.ResizeRedraw,
            true);

        BackColor = Color.Transparent;
        Size = new Size(148, 148);
        Cursor = Cursors.Hand;
        TabStop = false;
    }

    /// <summary>Avatar üzerine tıklandığında tetiklenir.</summary>
    public event EventHandler? Tiklandi;

    /// <summary>Fotoğraf yokken baş harflerin üretileceği ad soyad.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string AdSoyad
    {
        get => _adSoyad;
        set
        {
            var yeni = value ?? string.Empty;
            if (_adSoyad == yeni) return;
            _adSoyad = yeni;
            Invalidate();
        }
    }

    /// <summary>Gösterilecek fotoğrafın dosya yolu. Geçersizse baş harfler gösterilir.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string? FotoYolu
    {
        get => _fotoYolu;
        set
        {
            if (string.Equals(_fotoYolu, value, StringComparison.OrdinalIgnoreCase)) return;
            _fotoYolu = value;
            FotoyuYukle();
            Invalidate();
        }
    }

    /// <summary>Avatar çevresinde dış neon halka çizilip çizilmeyeceğini belirler.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool HalkaGoster
    {
        get => _halkaGoster;
        set
        {
            if (_halkaGoster == value) return;
            _halkaGoster = value;
            Invalidate();
        }
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (e.Button == MouseButtons.Left)
            Tiklandi?.Invoke(this, EventArgs.Empty);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;

        int pay = _halkaGoster ? HalkaPayi : 4;
        int cap = Math.Max(20, Math.Min(Width, Height) - pay);
        var daire = new Rectangle((Width - cap) / 2, (Height - cap) / 2, cap, cap);
        var halkaAlani = RectangleF.Inflate(daire, HalkaPayi / 2f, HalkaPayi / 2f);

        if (_halkaGoster)
        {
            // --- Dış neon parlama ---
            for (int katman = 3; katman >= 1; katman--)
            {
                using var hale = new Pen(
                    Color.FromArgb(14 * katman, NeonCizim.Mor),
                    2f + katman * 3.5f);
                g.DrawEllipse(hale, halkaAlani);
            }
        }

        // --- Fotoğraf veya baş harfler ---
        using (var yol = new GraphicsPath())
        {
            yol.AddEllipse(daire);

            var durum = g.Save();
            g.SetClip(yol);

            if (_foto is not null)
            {
                using (var zemin = new SolidBrush(TemaRenkleri.LacivertKoyu))
                    g.FillEllipse(zemin, daire);

                FotoyuDaireyeCiz(g, daire);
            }
            else
            {
                using var firca = new LinearGradientBrush(
                    daire, TemaRenkleri.Mor, NeonCizim.Camgobegi, 48f);
                g.FillEllipse(firca, daire);

                string basHarfler = BasHarfler(_adSoyad);
                using var font = new Font("Segoe UI", cap * 0.34f, FontStyle.Bold, GraphicsUnit.Pixel);
                using var metin = new SolidBrush(Color.White);
                using var bicim = new StringFormat
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center
                };
                g.DrawString(basHarfler, font, metin, daire, bicim);
            }

            g.Restore(durum);
        }

        if (_halkaGoster)
        {
            // --- Neon halka: degrade çekirdek ---
            using (var gecis = new LinearGradientBrush(
                Rectangle.Round(halkaAlani), NeonCizim.Mor, NeonCizim.Camgobegi, 45f))
            using (var kalem = new Pen(gecis, 2.4f))
            {
                g.DrawEllipse(kalem, halkaAlani);
            }
        }
        else
        {
            using var disKalem = new Pen(TemaRenkleri.Mor, 1.8f);
            g.DrawEllipse(disKalem, daire);
        }

        // --- İç ince kenar ---
        using (var kenar = new Pen(Color.FromArgb(80, 255, 255, 255), 1f))
            g.DrawEllipse(kenar, daire);
    }

    /// <summary>
    /// ListBox, kart, üst çubuk veya podyum gibi alanlarda dosya kilitlemeden önbellekli
    /// dairesel kullanıcı avatarı (fotoğraf varsa fotoğraf, yoksa baş harfler) çizer.
    /// </summary>
    public static void DaireselAvatarCiz(
        Graphics g,
        Rectangle daire,
        string adSoyad,
        string? fotoYolu,
        Color? kenarRengi = null)
    {
        if (daire.Width < 4 || daire.Height < 4) return;

        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;

        var resim = OnbellektenFotoGetir(fotoYolu);

        using (var yol = new GraphicsPath())
        {
            yol.AddEllipse(daire);
            var durum = g.Save();
            g.SetClip(yol);

            if (resim is not null)
            {
                lock (OnbellekKilit)
                {
                    float olcek = Math.Max((float)daire.Width / resim.Width, (float)daire.Height / resim.Height);
                    int w = (int)Math.Ceiling(resim.Width * olcek);
                    int h = (int)Math.Ceiling(resim.Height * olcek);
                    var kutu = new Rectangle(
                        daire.X + (daire.Width - w) / 2,
                        daire.Y + (daire.Height - h) / 2,
                        w,
                        h);
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.DrawImage(resim, kutu);
                }
            }
            else
            {
                using var firca = new LinearGradientBrush(
                    daire, TemaRenkleri.Mor, TemaRenkleri.VurguIkincil, 48f);
                g.FillEllipse(firca, daire);

                string basHarfler = BasHarfler(adSoyad);
                float fontBoyut = Math.Max(8f, daire.Height * 0.36f);
                using var font = new Font("Segoe UI", fontBoyut, FontStyle.Bold, GraphicsUnit.Pixel);
                using var bicim = new StringFormat
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center
                };
                g.DrawString(basHarfler, font, Brushes.White, daire, bicim);
            }

            g.Restore(durum);
        }

        Color kenar = kenarRengi ?? Color.FromArgb(115, TemaRenkleri.VurguIkincil);
        using var kalem = new Pen(kenar, 1.3f);
        g.DrawEllipse(kalem, daire);
    }

    private static Image? OnbellektenFotoGetir(string? fotoYolu)
    {
        if (string.IsNullOrWhiteSpace(fotoYolu))
            return null;

        try
        {
            if (!File.Exists(fotoYolu))
                return null;

            DateTime sonYazma = File.GetLastWriteTimeUtc(fotoYolu);
            lock (OnbellekKilit)
            {
                if (Onbellek.TryGetValue(fotoYolu, out var kayit) && kayit.YazmaZamaniUtc == sonYazma)
                    return kayit.Resim;

                Image? yuklenen = GorselYukleyici.Yukle(fotoYolu, out _);

                if (Onbellek.TryGetValue(fotoYolu, out var eski) && eski.Resim is not null)
                    eski.Resim.Dispose();

                Onbellek[fotoYolu] = (sonYazma, yuklenen);
                return yuklenen;
            }
        }
        catch
        {
            return null;
        }
    }

    private void FotoyuDaireyeCiz(Graphics g, Rectangle hedef)
    {
        if (_foto is null) return;

        float olcek = Math.Max(
            (float)hedef.Width / _foto.Width,
            (float)hedef.Height / _foto.Height);

        int genislik = (int)Math.Ceiling(_foto.Width * olcek);
        int yukseklik = (int)Math.Ceiling(_foto.Height * olcek);

        var kutu = new Rectangle(
            hedef.X + (hedef.Width - genislik) / 2,
            hedef.Y + (hedef.Height - yukseklik) / 2,
            genislik,
            yukseklik);

        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.DrawImage(_foto, kutu);
    }

    private void FotoyuYukle()
    {
        _foto?.Dispose();
        _foto = null;

        if (string.IsNullOrWhiteSpace(_fotoYolu) || !File.Exists(_fotoYolu))
            return;

        _foto = GorselYukleyici.Yukle(_fotoYolu, out _);
    }

    private static string BasHarfler(string adSoyad)
    {
        var parcalar = (adSoyad ?? string.Empty)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (parcalar.Length == 0) return "?";

        var kultur = CultureInfo.GetCultureInfo("tr-TR");

        if (parcalar.Length == 1)
            return parcalar[0][..1].ToUpper(kultur);

        return (parcalar[0][..1] + parcalar[^1][..1]).ToUpper(kultur);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            _foto?.Dispose();

        base.Dispose(disposing);
    }
}
