namespace MakuPazar.Core.Services;

/// <summary>
/// Uygulamanin tum is katmanlarini tek bir bagimlilik paketinde toplar.
/// WinForms kabugu, okul uygulamasina gomulen kontrol ve gelecekteki Web API
/// katmani ayni servis paketini kullanabilir.
/// </summary>
public sealed class MakuPazarServisleri
{
    public KullaniciServisi Kullanici { get; init; } = null!;
    public KategoriServisi Kategori { get; init; } = null!;
    public IlanServisi Ilan { get; init; } = null!;
    public TeklifVeEslesmeServisi Teklif { get; init; } = null!;
    public SiparisVeMesajServisi Sosyal { get; init; } = null!;
    public RaporVeYonetimServisi Rapor { get; init; } = null!;
}
