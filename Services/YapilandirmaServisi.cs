using System.Text.Json;
using MakuPazar.Core.Models;

namespace MakuPazar.Core.Services;

/// <summary>
/// Baglanti bilgilerini kod icerisine gommeden appsettings.json veya ortam degiskeninden yukler.
/// </summary>
public static class YapilandirmaServisi
{
    private static readonly JsonSerializerOptions JsonAyarlari = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public static UygulamaAyarlari AyarlariYukle(string? baslangicDizini = null)
    {
        var adayYollar = new List<string>();
        var kok = baslangicDizini ?? AppContext.BaseDirectory;

        adayYollar.Add(Path.Combine(kok, "appsettings.json"));
        adayYollar.Add(Path.Combine(Directory.GetCurrentDirectory(), "appsettings.json"));

        // Gelistirme ortaminda ust klasorlerde appsettings.json aranir
        var mevcut = new DirectoryInfo(kok);
        for (int i = 0; i < 5 && mevcut is not null; i++)
        {
            adayYollar.Add(Path.Combine(mevcut.FullName, "appsettings.json"));
            mevcut = mevcut.Parent;
        }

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

        // Ortam degiskeni varsa oncelik taninir (Web/API/CI ortamlari icin)
        var envBaglanti = Environment.GetEnvironmentVariable("MAKUPAZAR_BAGLANTI_CUMLESI");
        if (!string.IsNullOrWhiteSpace(envBaglanti))
        {
            ayarlar.Veritabani.BaglantiCumlesi = envBaglanti;
        }

        return ayarlar;
    }
}
