using System.Text.RegularExpressions;
using MakuPazar.Core.DataAccess;
using MakuPazar.Core.Models;
using Microsoft.Data.SqlClient;

namespace MakuPazar.Core.Services;

/// <summary>
/// Okulun mevcut masaustu, web veya mobil uygulamasiyla kimlik/SSO entegrasyonu icin arayuz.
/// </summary>
public interface IDisKimlikSaglayici
{
    string SaglayiciAdi { get; }
    Task<KullaniciKayitIstegi?> DisKullaniciDogrulaAsync(string disTokenVeyaOgrenciNo, CancellationToken iptal = default);
}

/// <summary>
/// Masaustu oturumunda aktif kullaniciyi tutar; Web API senaryolarinda Stateless servis dogrudan kullanilir.
/// </summary>
public sealed class OturumBaglami
{
    public Kullanici? AktifKullanici { get; private set; }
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
/// Kullanici kayit, giris, profil ve yetkilendirme is kurallari.
/// UI bagimliligi yoktur; WinForms ve ASP.NET Core Web API tarafindan ortak kullanilabilir.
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

    /// <summary>
    /// Okul uygulamasi icinden otomatik oturum acma (SSO / Gomulu modul entegrasyonu) icin giris noktasi.
    /// </summary>
    public async Task<IslemSonucu<Kullanici>> DisKimlikIleBaglanAsync(KullaniciKayitIstegi disKimlikBilgisi, CancellationToken iptal = default)
    {
        var anahtar = !string.IsNullOrWhiteSpace(disKimlikBilgisi.OgrenciNo)
            ? disKimlikBilgisi.OgrenciNo.Trim()
            : disKimlikBilgisi.Eposta.Trim();

        if (string.IsNullOrWhiteSpace(anahtar))
            return IslemSonucu<Kullanici>.Hata("Dış sistem kullanıcı kimliği eksik.");

        var mevcut = await _kullaniciDeposu.GirisBilgisiGetirAsync(anahtar, iptal);
        if (mevcut is not null)
        {
            mevcut.SifreHash = string.Empty;
            return IslemSonucu<Kullanici>.Tamam(mevcut, "Okul hesabı ile oturum açıldı.");
        }

        if (string.IsNullOrWhiteSpace(disKimlikBilgisi.Sifre))
            disKimlikBilgisi.Sifre = Guid.NewGuid().ToString("N");

        return await KayitOlAsync(disKimlikBilgisi, iptal);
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
/// Kategori okuma ve yonetim servisi.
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
