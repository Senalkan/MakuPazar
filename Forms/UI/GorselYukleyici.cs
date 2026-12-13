using System.Drawing;
using System.Runtime.InteropServices;

namespace MakuPazar.WinForms.UI;

/// <summary>
/// Fotoğraf dosyalarını GDI+ ile güvenli biçimde yükler. Dosya kilitlenmez ve
/// desteklenmeyen (ör. WebP/HEIC) ya da bozuk görseller uygulamayı çökertmez;
/// bunun yerine Türkçe bir hata mesajı döndürür.
/// </summary>
public static class GorselYukleyici
{
    /// <summary>Desteklenen GDI+ uzantıları (OpenFileDialog filtresi için).</summary>
    public const string DesteklenenUzantilar = "*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff";

    /// <summary>
    /// Görseli dosyadan belleğe okuyup bağımsız bir <see cref="Bitmap"/> üretir.
    /// Başarısız olursa <c>null</c> döner ve <paramref name="hata"/> kullanıcıya
    /// gösterilebilecek bir mesaj içerir.
    /// </summary>
    public static Image? Yukle(string? yol, out string? hata)
    {
        hata = null;

        if (string.IsNullOrWhiteSpace(yol) || !File.Exists(yol))
        {
            hata = "Fotoğraf dosyası bulunamadı.";
            return null;
        }

        try
        {
            // Dosya kilidi bırakmamak için baytları okuyup bellekten açıyoruz.
            byte[] baytlar = File.ReadAllBytes(yol);
            using var akis = new MemoryStream(baytlar);
            using var gecici = Image.FromStream(akis, useEmbeddedColorManagement: false, validateImageData: true);
            return new Bitmap(gecici);
        }
        catch (ExternalException)
        {
            hata = WebpMi(yol)
                ? "WebP fotoğraflar desteklenmiyor. Fotoğrafı Paint ile açıp PNG veya JPG olarak kaydedip yeniden seçin."
                : "Bu fotoğraf açılamadı. Lütfen JPG veya PNG formatında geçerli bir görsel seçin.";
            return null;
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException or OutOfMemoryException)
        {
            hata = "Bu fotoğraf açılamadı. Lütfen JPG veya PNG formatında geçerli bir görsel seçin.";
            return null;
        }
    }

    private static bool WebpMi(string yol)
    {
        try
        {
            using var akis = File.OpenRead(yol);
            Span<byte> bas = stackalloc byte[12];
            int okunan = akis.Read(bas);
            return okunan == 12
                && bas[0] == (byte)'R' && bas[1] == (byte)'I'
                && bas[2] == (byte)'F' && bas[3] == (byte)'F'
                && bas[8] == (byte)'W' && bas[9] == (byte)'E'
                && bas[10] == (byte)'B' && bas[11] == (byte)'P';
        }
        catch
        {
            return false;
        }
    }
}
