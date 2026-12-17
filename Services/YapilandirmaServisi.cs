using System.Text.Json;
using MakuPazar.Core.Models;

namespace MakuPazar.Core.Services;

/// <summary>
/// Veritabanı bağlantı cümlesini ve uygulama ayarlarını kaynak kodun içine gömmeden
/// <c>appsettings.json</c> dosyasından veya ortam değişkeninden yükler.
/// </summary>
public static class YapilandirmaServisi
{
    private static readonly JsonSerializerOptions JsonAyarlari = new()
    {
        PropertyNameCaseInsensitive = true
    };

    /// <summary>
    /// Uygulama dizini ve üst klasörlerde <c>appsettings.json</c> dosyasını arar;
    /// <c>MAKUPAZAR_BAGLANTI_CUMLESI</c> ortam değişkeni tanımlıysa ona öncelik verir.
    /// </summary>
    public static UygulamaAyarlari AyarlariYukle(string? baslangicDizini = null)
    {
        var adayYollar = new List<string>();
        var kok = baslangicDizini ?? AppContext.BaseDirectory;

        adayYollar.Add(Path.Combine(kok, "appsettings.json"));
        adayYollar.Add(Path.Combine(Directory.GetCurrentDirectory(), "appsettings.json"));

        // Geliştirme ortamında proje kökündeki appsettings.json dosyasını bulmak için üst klasörler taranır.
        var mevcut = new DirectoryInfo(kok);
        for (int i = 0; i < 5 && mevcut is not null; i++)
        {
            adayYollar.Add(Path.Combine(mevcut.FullName, "appsettings.json"));
            mevcut = mevcut.Parent;
        }

        // Bulunan ilk appsettings.json dosyasını okuyup C# UygulamaAyarlari nesnesine (BaglantiCumlesi dahil) çevirir
        UygulamaAyarlari? ayarlar = null;
        foreach (var yol in adayYollar.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (File.Exists(yol))
            {
                var icerik = File.ReadAllText(yol);
                ayarlar = JsonSerializer.Deserialize<UygulamaAyarlari>(icerik, JsonAyarlari);
                if (ayarlar is not null)
                    break;
            }
        }

        ayarlar ??= new UygulamaAyarlari();

        // Ortam değişkeni tanımlıysa (Web/API/CI senaryoları için) yapılandırma dosyasına göre öncelik tanınır.
        var envBaglanti = Environment.GetEnvironmentVariable("MAKUPAZAR_BAGLANTI_CUMLESI");
        if (!string.IsNullOrWhiteSpace(envBaglanti))
        {
            ayarlar.Veritabani.BaglantiCumlesi = envBaglanti;
        }

        return ayarlar;
    }
}
