using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace MakuPazar.WinForms.UI;

/// <summary>
/// Fotoğraf dosyalarını GDI+ ve Windows WIC (WebP, HEIC, AVIF, JFIF dahil) ile güvenli biçimde
/// yükler ve ana sayfa/galeri performansı için dosya kilitlemeyen küçük resim önbelleği sağlar.
/// </summary>
public static class GorselYukleyici
{
    /// <summary>Desteklenen görsel uzantıları (OpenFileDialog filtresi için).</summary>
    public const string DesteklenenUzantilar = "*.png;*.jpg;*.jpeg;*.webp;*.jfif;*.bmp;*.gif;*.tif;*.tiff;*.heic;*.heif;*.avif";

    private static readonly object OnbellekKilit = new();
    private static readonly Dictionary<string, (DateTime YazmaUtc, Image Resim)> KucukResimOnbellek = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Görseli dosyadan belleğe okuyup bağımsız bir <see cref="Bitmap"/> üretir.
    /// Önce hızlı GDI+ yolunu dener; desteklenmeyen biçimlerde (ör. WebP, AVIF, HEIC)
    /// Windows WIC çözücüsüne düşer.
    /// </summary>
    public static Image? Yukle(string? yol, out string? hata)
    {
        hata = null;

        if (string.IsNullOrWhiteSpace(yol) || !File.Exists(yol))
        {
            hata = "Fotoğraf dosyası bulunamadı.";
            return null;
        }

        byte[] baytlar;
        try
        {
            baytlar = File.ReadAllBytes(yol);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            hata = "Fotoğraf dosyası okunamadı. Başka bir uygulamada açık olmadığından emin olun.";
            return null;
        }

        try
        {
            // Hızlı yol: standart JPG/PNG/BMP/GIF/TIFF dosyalarını doğrudan GDI+ ile aç.
            using var akis = new MemoryStream(baytlar);
            using var gecici = Image.FromStream(akis, useEmbeddedColorManagement: false, validateImageData: true);
            return new Bitmap(gecici);
        }
        catch (Exception ex) when (ex is ExternalException or ArgumentException or OutOfMemoryException)
        {
            // Yedek yol: WebP (ör. ağaç motoru.webp), HEIC, AVIF veya özel renk profilli görseller için Windows WIC.
            var wicResim = WicIleYukle(baytlar);
            if (wicResim is not null)
                return wicResim;

            hata = "Bu fotoğraf açılamadı. Dosyanın geçerli bir görsel olduğundan emin olup tekrar deneyin.";
            return null;
        }
    }

    /// <summary>
    /// Verilen görseli belirtilen maksimum boyutlara orantılı küçülterek önbellekten döndürür.
    /// Önbellekten dönen nesne paylaşıldığı için çağıran taraf <c>Dispose</c> etmemelidir.
    /// </summary>
    public static Image? KucukResimGetir(string? yol, int maxGenislik, int maxYukseklik)
    {
        if (string.IsNullOrWhiteSpace(yol))
            return null;

        try
        {
            if (!File.Exists(yol))
                return null;

            DateTime yazmaUtc = File.GetLastWriteTimeUtc(yol);
            string anahtar = $"{yol}|{maxGenislik}x{maxYukseklik}";

            lock (OnbellekKilit)
            {
                if (KucukResimOnbellek.TryGetValue(anahtar, out var kayit) && kayit.YazmaUtc == yazmaUtc)
                    return kayit.Resim;
            }

            using var tamResim = Yukle(yol, out _);
            if (tamResim is null)
                return null;

            var kucuk = OrantiliOlcekle(tamResim, maxGenislik, maxYukseklik);
            lock (OnbellekKilit)
            {
                if (KucukResimOnbellek.TryGetValue(anahtar, out var eski) && eski.YazmaUtc != yazmaUtc)
                {
                    KucukResimOnbellek[anahtar] = (yazmaUtc, kucuk);
                    return kucuk;
                }

                if (KucukResimOnbellek.TryGetValue(anahtar, out var mevcut))
                {
                    kucuk.Dispose();
                    return mevcut.Resim;
                }

                KucukResimOnbellek[anahtar] = (yazmaUtc, kucuk);
                return kucuk;
            }
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Verilen görsel yollarını arka plan iş parçacıklarında paralel olarak önbelleğe alır;
    /// ana sayfa açılışındaki UI takılmasını önler.
    /// </summary>
    public static Task OnIsitAsync(IEnumerable<string?> yollar, int maxGenislik, int maxYukseklik)
    {
        var tekilYollar = yollar
            .Where(y => !string.IsNullOrWhiteSpace(y))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (tekilYollar.Count == 0)
            return Task.CompletedTask;

        return Task.Run(() =>
        {
            Parallel.ForEach(tekilYollar, new ParallelOptions { MaxDegreeOfParallelism = 4 }, yol =>
            {
                _ = KucukResimGetir(yol, maxGenislik, maxYukseklik);
            });
        });
    }

    private static Bitmap? WicIleYukle(byte[] baytlar)
    {
        try
        {
            using var giris = new MemoryStream(baytlar);
            var decoder = System.Windows.Media.Imaging.BitmapDecoder.Create(
                giris,
                System.Windows.Media.Imaging.BitmapCreateOptions.PreservePixelFormat,
                System.Windows.Media.Imaging.BitmapCacheOption.OnLoad);

            if (decoder.Frames.Count == 0)
                return null;

            var kare = decoder.Frames[0];
            var donusturulmus = new System.Windows.Media.Imaging.FormatConvertedBitmap(
                kare,
                System.Windows.Media.PixelFormats.Bgra32,
                null,
                0);
            donusturulmus.Freeze();

            using var pngAkis = new MemoryStream();
            var encoder = new System.Windows.Media.Imaging.PngBitmapEncoder();
            encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(donusturulmus));
            encoder.Save(pngAkis);
            pngAkis.Position = 0;

            using var gecici = Image.FromStream(pngAkis, useEmbeddedColorManagement: false, validateImageData: true);
            return new Bitmap(gecici);
        }
        catch
        {
            return null;
        }
    }

    private static Bitmap OrantiliOlcekle(Image kaynak, int maxGenislik, int maxYukseklik)
    {
        if (kaynak.Width <= maxGenislik && kaynak.Height <= maxYukseklik)
            return new Bitmap(kaynak);

        float olcek = Math.Min((float)maxGenislik / kaynak.Width, (float)maxYukseklik / kaynak.Height);
        int yeniW = Math.Max(1, (int)Math.Round(kaynak.Width * olcek));
        int yeniH = Math.Max(1, (int)Math.Round(kaynak.Height * olcek));

        var hedef = new Bitmap(yeniW, yeniH, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(hedef);
        g.CompositingQuality = CompositingQuality.HighQuality;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.SmoothingMode = SmoothingMode.HighQuality;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.DrawImage(kaynak, 0, 0, yeniW, yeniH);
        return hedef;
    }
}
