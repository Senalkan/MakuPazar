namespace MakuPazar.Core.Services;

/// <summary>
/// Uygulamanın tüm iş katmanı servislerini tek bir cephe (Facade / Servis Paketi) altında toplar.
/// WinForms masaüstü kabuğu, üniversite uygulamasına gömülen kontrol ve gelecekteki Web API
/// katmanı aynı servis paketini paylaşarak iş kurallarında tutarlılık sağlar.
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
