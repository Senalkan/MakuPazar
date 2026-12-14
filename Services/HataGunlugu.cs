using Microsoft.Data.SqlClient;

namespace MakuPazar.Core.Services;

/// <summary>
/// Uygulama genelinde kullanılan merkezi hata günlüğü (Logging) yardımcısı.
/// Altyapı hatalarının teknik ayrıntıları yerel günlük dosyasına yazılırken,
/// kullanıcı arayüzüne yalnızca anlaşılır ve güvenli mesajlar döndürülür.
/// </summary>
public static class HataGunlugu
{
    private static readonly object Kilit = new();

    /// <summary>Hata günlüğünün tam yolu (kullanıcıya gösterilebilir).</summary>
    public static string DosyaYolu { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "MakuPazar",
        "hata.log");

    /// <summary>Hatayı zaman damgası ve yığın iziyle birlikte günlüğe yazar.</summary>
    public static void Kaydet(Exception? hata)
    {
        if (hata is null)
            return;

        try
        {
            string? klasor = Path.GetDirectoryName(DosyaYolu);
            if (!string.IsNullOrWhiteSpace(klasor))
                Directory.CreateDirectory(klasor);

            lock (Kilit)
            {
                File.AppendAllText(
                    DosyaYolu,
                    $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {hata.GetType().Name}: {hata.Message}" +
                    $"{Environment.NewLine}{hata}{Environment.NewLine}{Environment.NewLine}");
            }
        }
        catch
        {
            // Günlük yazılamazsa uygulamayı kilitleme.
        }
    }

    /// <summary>
    /// Veritabanı hatasını günlüğe yazıp kullanıcıya gösterilebilecek mesajı döndürür.
    /// Stored procedure'lerin RAISERROR ile ürettiği iş kuralı mesajları (50000)
    /// kullanıcıya aynen iletilir; altyapı hatalarının teknik detayı gizlenir.
    /// </summary>
    public static string VeritabaniMesaji(
        SqlException hata,
        string varsayilanMesaj = "Veritabanı işlemi sırasında beklenmeyen bir hata oluştu. Lütfen tekrar deneyin.")
    {
        // RAISERROR ile üretilen iş kuralı mesajları beklenen hatalardır; günlüğe yazılmaz.
        if (hata.Number == 50000 && !string.IsNullOrWhiteSpace(hata.Message))
            return hata.Message.Trim();

        Kaydet(hata);
        return varsayilanMesaj;
    }
}
