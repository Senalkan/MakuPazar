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

    private Image? _foto;
    private string _adSoyad = string.Empty;
    private string? _fotoYolu;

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

        int cap = Math.Max(40, Math.Min(Width, Height) - HalkaPayi);
        var daire = new Rectangle((Width - cap) / 2, (Height - cap) / 2, cap, cap);
        var halkaAlani = RectangleF.Inflate(daire, HalkaPayi / 2f, HalkaPayi / 2f);

        // --- Dış neon parlama ---
        for (int katman = 3; katman >= 1; katman--)
        {
            using var hale = new Pen(
                Color.FromArgb(14 * katman, NeonCizim.Mor),
                2f + katman * 3.5f);
            g.DrawEllipse(hale, halkaAlani);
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

        // --- Neon halka: degrade çekirdek ---
        using (var gecis = new LinearGradientBrush(
            Rectangle.Round(halkaAlani), NeonCizim.Mor, NeonCizim.Camgobegi, 45f))
        using (var kalem = new Pen(gecis, 2.4f))
        {
            g.DrawEllipse(kalem, halkaAlani);
        }

        // --- İç ince kenar ---
        using (var kenar = new Pen(Color.FromArgb(80, 255, 255, 255), 1f))
            g.DrawEllipse(kenar, daire);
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

        try
        {
            // Dosya kilidi bırakmamak için görüntüyü belleğe kopyalıyoruz.
            using var akis = new FileStream(
                _fotoYolu, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var gecici = Image.FromStream(akis);
            _foto = new Bitmap(gecici);
        }
        catch (Exception)
        {
            _foto = null;
        }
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
