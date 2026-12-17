using System.Text.RegularExpressions;
using MakuPazar.Core.DataAccess;
using MakuPazar.Core.Models;
using Microsoft.Data.SqlClient;

namespace MakuPazar.Core.Services;

/// <summary>
/// Masaüstü oturumunda aktif kullanıcı durumunu (Session State) tutar;
/// Web API senaryolarında ise durumsuz (Stateless) servisler doğrudan kullanılabilir.
/// </summary>
public sealed class OturumBaglami
{
    // { get; private set; }: Aktif kullanıcı her ekrandan okunabilir (get), ama yalnızca OturumAc/OturumuKapat değiştirebilir (private set)
    public Kullanici? AktifKullanici { get; private set; }
    // '=>' Sadece okunabilen hesaplanan özellikler: her çağrıldığında anlık durumu hesaplar
    public bool OturumAcikMi => AktifKullanici is not null;
    public bool YoneticiMi => string.Equals(AktifKullanici?.Rol, KullaniciRolleri.Yonetici, StringComparison.OrdinalIgnoreCase);

    public void OturumAc(Kullanici kullanici)
    {
        AktifKullanici = kullanici;
    }

    public void OturumuKapat()
    {
        AktifKullanici = null;
    }
}

/// <summary>
/// Kullanıcı kayıt, giriş, profil güncelleme ve rol bazlı yetkilendirme iş kurallarını yönetir.
/// Arayüz (UI) bağımlılığı yoktur; WinForms, gömülü UserControl ve olası bir ASP.NET Core API tarafından ortak kullanılabilir.
/// </summary>
public sealed class KullaniciServisi
{
    private static readonly Regex EpostaDeseni =
        new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);

    private readonly KullaniciDeposu _kullaniciDeposu;

    public KullaniciServisi(KullaniciDeposu kullaniciDeposu)
    {
        _kullaniciDeposu = kullaniciDeposu;
    }

    public async Task<IslemSonucu<Kullanici>> KayitOlAsync(KullaniciKayitIstegi istek, CancellationToken iptal = default)
    {
        if (string.IsNullOrWhiteSpace(istek.OgrenciNo) || istek.OgrenciNo.Trim().Length < 4)
            return IslemSonucu<Kullanici>.Hata("Öğrenci numarası zorunludur (en az 4 karakter).");

        if (string.IsNullOrWhiteSpace(istek.AdSoyad) || istek.AdSoyad.Trim().Length < 2)
            return IslemSonucu<Kullanici>.Hata("Ad soyad en az 2 karakter olmalıdır.");

        if (string.IsNullOrWhiteSpace(istek.Eposta) || !EpostaDeseni.IsMatch(istek.Eposta.Trim()))
            return IslemSonucu<Kullanici>.Hata("Lütfen geçerli bir e-posta adresi giriniz.");

        if (string.IsNullOrWhiteSpace(istek.Sifre) || istek.Sifre.Length < 6)
            return IslemSonucu<Kullanici>.Hata("Şifre en az 6 karakter olmalıdır.");

        if (string.IsNullOrWhiteSpace(istek.Universite))
            return IslemSonucu<Kullanici>.Hata("Üniversite bilgisi zorunludur.");

        if (string.IsNullOrWhiteSpace(istek.Bolum))
            return IslemSonucu<Kullanici>.Hata("Bölüm bilgisi zorunludur.");

        var yeniKullanici = new Kullanici
        {
            OgrenciNo = istek.OgrenciNo.Trim(),
            DisSistemId = string.IsNullOrWhiteSpace(istek.DisSistemId) ? istek.OgrenciNo.Trim() : istek.DisSistemId.Trim(),
            AdSoyad = istek.AdSoyad.Trim(),
            Eposta = istek.Eposta.Trim().ToLowerInvariant(),
            SifreHash = SifreHashleyici.HashOlustur(istek.Sifre),
            Universite = istek.Universite.Trim(),
            Bolum = istek.Bolum.Trim(),
            Rol = KullaniciRolleri.Ogrenci,
            ProfilFotoYolu = istek.ProfilFotoYolu,
            AktifMi = true
        };

        try
        {
            int yeniId = await _kullaniciDeposu.KayitEkleAsync(yeniKullanici, iptal);
            var kayitli = await _kullaniciDeposu.ProfilGetirAsync(yeniId, iptal);
            return kayitli is not null
                ? IslemSonucu<Kullanici>.Tamam(kayitli, "Kayıt işlemi başarıyla tamamlandı.")
                : IslemSonucu<Kullanici>.Hata("Kayıt oluşturuldu ancak profil okunamadı.");
        }
        catch (SqlException ex)
        {
            return IslemSonucu<Kullanici>.Hata(HataGunlugu.VeritabaniMesaji(ex));
        }
    }

    public async Task<IslemSonucu<Kullanici>> GirisYapAsync(string epostaVeyaOgrenciNo, string sifre, CancellationToken iptal = default)
    {
        if (string.IsNullOrWhiteSpace(epostaVeyaOgrenciNo) || string.IsNullOrWhiteSpace(sifre))
            return IslemSonucu<Kullanici>.Hata("E-posta/öğrenci no ve şifre alanları zorunludur.");

        var kullanici = await _kullaniciDeposu.GirisBilgisiGetirAsync(epostaVeyaOgrenciNo.Trim(), iptal);
        if (kullanici is null || !SifreHashleyici.Dogrula(sifre, kullanici.SifreHash))
            return IslemSonucu<Kullanici>.Hata("E-posta/öğrenci no veya şifre hatalı.");

        kullanici.SifreHash = string.Empty;
        return IslemSonucu<Kullanici>.Tamam(kullanici, $"Hoş geldin, {kullanici.AdSoyad}!");
    }

    public async Task<IslemSonucu<Kullanici>> ProfilGuncelleAsync(
        int islemYapanKullaniciId,
        string islemYapanRol,
        ProfilGuncellemeIstegi istek,
        CancellationToken iptal = default)
    {
        if (islemYapanKullaniciId != istek.KullaniciId &&
            !string.Equals(islemYapanRol, KullaniciRolleri.Yonetici, StringComparison.OrdinalIgnoreCase))
        {
            return IslemSonucu<Kullanici>.Hata("Yalnızca kendi profilinizi güncelleyebilirsiniz.");
        }

        if (string.IsNullOrWhiteSpace(istek.AdSoyad) || istek.AdSoyad.Trim().Length < 2)
            return IslemSonucu<Kullanici>.Hata("Ad soyad en az 2 karakter olmalıdır.");

        try
        {
            await _kullaniciDeposu.ProfilGuncelleAsync(istek, iptal);
            var guncel = await _kullaniciDeposu.ProfilGetirAsync(istek.KullaniciId, iptal);
            return guncel is not null
                ? IslemSonucu<Kullanici>.Tamam(guncel, "Profil bilgileri güncellendi.")
                : IslemSonucu<Kullanici>.Hata("Güncellenen profil okunamadı.");
        }
        catch (SqlException ex)
        {
            return IslemSonucu<Kullanici>.Hata(HataGunlugu.VeritabaniMesaji(ex));
        }
    }

    public async Task<IslemSonucu> HesabiPasifeAlAsync(
        int islemYapanKullaniciId,
        string islemYapanRol,
        int hedefKullaniciId,
        CancellationToken iptal = default)
    {
        if (islemYapanKullaniciId != hedefKullaniciId &&
            !string.Equals(islemYapanRol, KullaniciRolleri.Yonetici, StringComparison.OrdinalIgnoreCase))
        {
            return IslemSonucu.Hata("Bu işlem için yetkiniz bulunmuyor.");
        }

        await _kullaniciDeposu.PasifeAlAsync(hedefKullaniciId, iptal);
        return IslemSonucu.Tamam("Hesap pasif duruma alındı.");
    }
}

/// <summary>
/// Ürün kategorilerinin okunması ve listelenmesi için iş katmanı servisi.
/// </summary>
public sealed class KategoriServisi
{
    private readonly KategoriDeposu _kategoriDeposu;

    public KategoriServisi(KategoriDeposu kategoriDeposu)
    {
        _kategoriDeposu = kategoriDeposu;
    }

    public Task<IReadOnlyList<Kategori>> AktifKategorileriGetirAsync(CancellationToken iptal = default) =>
        _kategoriDeposu.ListeleAsync(sadeceAktifler: true, iptal);
}
