namespace MakuPazar.Core.Models;

/// <summary>
/// <c>appsettings.json</c> yapılandırma dosyasındaki kök ayarları temsil eden model.
/// Veritabanı bağlantı bilgisini kod içerisine sabitlemeden dışarıdan okumayı sağlar.
/// </summary>
public sealed class UygulamaAyarlari
{
    public VeritabaniAyarlari Veritabani { get; set; } = new();
    public GenelUygulamaAyarlari Uygulama { get; set; } = new();
}

/// <summary>
/// SQL Server bağlantı dizesini taşıyan yapılandırma alt bölümü.
/// </summary>
public sealed class VeritabaniAyarlari
{
    // appsettings.json içindeki "BaglantiCumlesi" alanı JSON okunurken otomatik olarak bu get/set özelliğine dolar
    public string BaglantiCumlesi { get; set; } = string.Empty;
}

/// <summary>
/// Uygulama adı, varsayılan üniversite ve entegrasyon kipini tutan alt ayar sınıfı.
/// </summary>
public sealed class GenelUygulamaAyarlari
{
    public string Ad { get; set; } = "MaküPazar";
    public string VarsayilanUniversite { get; set; } = "Burdur Mehmet Akif Ersoy Üniversitesi (MAKÜ)";
    public string EntegrasyonModu { get; set; } = "Bagimsiz";
}
