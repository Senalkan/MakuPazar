using System.Data;
using MakuPazar.Core.Models;
using Microsoft.Data.SqlClient;

namespace MakuPazar.Core.DataAccess;

/// <summary>
/// <c>dbo.Kullanicilar</c> tablosu için Stored Procedure tabanlı ADO.NET veri erişim (Repository) sınıfı.
/// Kayıt, kimlik doğrulama bilgisi okuma, profil güncelleme ve yumuşak silme işlemlerini
/// SQL Server saklı yordamları üzerinden parametreli biçimde yürütür.
/// </summary>
public sealed class KullaniciDeposu
{
    private readonly VeritabaniBaglantisi _veritabani;

    public KullaniciDeposu(VeritabaniBaglantisi veritabani)
    {
        _veritabani = veritabani;
    }

    // Yeni öğrenci kaydını sp_KullaniciKayit prosedürüyle ekler ve üretilen KullaniciId'yi döndürür
    public async Task<int> KayitEkleAsync(Kullanici kullanici, CancellationToken iptal = default)
    {
        return await _veritabani.TransactionIleCalistirAsync(async (baglanti, islem) =>
        {
            await using var komut = VeritabaniBaglantisi.ProsedurKomutuOlustur(
                baglanti, "dbo.sp_KullaniciKayit", islem);

            komut.Parameters.Add("@OgrenciNo", SqlDbType.NVarChar, 20).Value =
                (object?)kullanici.OgrenciNo ?? DBNull.Value;
            komut.Parameters.Add("@DisSistemId", SqlDbType.NVarChar, 100).Value =
                (object?)kullanici.DisSistemId ?? DBNull.Value;
            komut.Parameters.Add("@AdSoyad", SqlDbType.NVarChar, 120).Value = kullanici.AdSoyad;
            komut.Parameters.Add("@Eposta", SqlDbType.NVarChar, 150).Value = kullanici.Eposta;
            komut.Parameters.Add("@SifreHash", SqlDbType.NVarChar, 256).Value = kullanici.SifreHash;
            komut.Parameters.Add("@Universite", SqlDbType.NVarChar, 150).Value = kullanici.Universite;
            komut.Parameters.Add("@Bolum", SqlDbType.NVarChar, 120).Value = kullanici.Bolum;
            komut.Parameters.Add("@Rol", SqlDbType.NVarChar, 20).Value = kullanici.Rol;
            komut.Parameters.Add("@ProfilFotoYolu", SqlDbType.NVarChar, 500).Value =
                (object?)kullanici.ProfilFotoYolu ?? DBNull.Value;

            var ciktiParam = new SqlParameter("@YeniKullaniciId", SqlDbType.Int)
            {
                Direction = ParameterDirection.Output
            };
            komut.Parameters.Add(ciktiParam);

            await komut.ExecuteNonQueryAsync(iptal);
            return Convert.ToInt32(ciktiParam.Value);
        }, iptal);
    }

    // Giriş ekranında öğrenci no veya e-posta ile kullanıcıyı (şifre hash'i dahil) sp_KullaniciGirisGetir'den okur
    public async Task<Kullanici?> GirisBilgisiGetirAsync(string girisBilgisi, CancellationToken iptal = default)
    {
        await using var baglanti = await _veritabani.AcikBaglantiAlAsync(iptal);
        await using var komut = VeritabaniBaglantisi.ProsedurKomutuOlustur(
            baglanti, "dbo.sp_KullaniciGirisGetir");

        komut.Parameters.Add("@GirisBilgisi", SqlDbType.NVarChar, 150).Value = girisBilgisi;

        await using var okuyucu = await komut.ExecuteReaderAsync(iptal);
        if (!await okuyucu.ReadAsync(iptal))
            return null;

        return OkuyucudanKullaniciOlustur(okuyucu, sifreHashDahil: true);
    }

    // Profil ekranı için kullanıcı bilgilerini (şifre hash'i olmadan) sp_KullaniciProfilGetir'den çeker
    public async Task<Kullanici?> ProfilGetirAsync(int kullaniciId, CancellationToken iptal = default)
    {
        await using var baglanti = await _veritabani.AcikBaglantiAlAsync(iptal);
        await using var komut = VeritabaniBaglantisi.ProsedurKomutuOlustur(
            baglanti, "dbo.sp_KullaniciProfilGetir");

        komut.Parameters.Add("@KullaniciId", SqlDbType.Int).Value = kullaniciId;

        await using var okuyucu = await komut.ExecuteReaderAsync(iptal);
        if (!await okuyucu.ReadAsync(iptal))
            return null;

        return OkuyucudanKullaniciOlustur(okuyucu, sifreHashDahil: false);
    }

    // Profil fotoğrafı / profil bilgilerini sp_KullaniciProfilGuncelle prosedürüyle günceller
    public async Task ProfilGuncelleAsync(ProfilGuncellemeIstegi istek, CancellationToken iptal = default)
    {
        await _veritabani.TransactionIleCalistirAsync(async (baglanti, islem) =>
        {
            await using var komut = VeritabaniBaglantisi.ProsedurKomutuOlustur(
                baglanti, "dbo.sp_KullaniciProfilGuncelle", islem);

            komut.Parameters.Add("@KullaniciId", SqlDbType.Int).Value = istek.KullaniciId;
            komut.Parameters.Add("@AdSoyad", SqlDbType.NVarChar, 120).Value = istek.AdSoyad;
            komut.Parameters.Add("@OgrenciNo", SqlDbType.NVarChar, 20).Value =
                (object?)istek.OgrenciNo ?? DBNull.Value;
            komut.Parameters.Add("@Universite", SqlDbType.NVarChar, 150).Value = istek.Universite;
            komut.Parameters.Add("@Bolum", SqlDbType.NVarChar, 120).Value = istek.Bolum;
            komut.Parameters.Add("@ProfilFotoYolu", SqlDbType.NVarChar, 500).Value =
                (object?)istek.ProfilFotoYolu ?? DBNull.Value;

            await komut.ExecuteNonQueryAsync(iptal);
            return true;
        }, iptal);
    }

    // Kullanıcı kaydını silmek yerine sp_KullaniciPasifYap ile AktifMi = 0 yapar (yumuşak silme)
    public async Task PasifeAlAsync(int kullaniciId, CancellationToken iptal = default)
    {
        await using var baglanti = await _veritabani.AcikBaglantiAlAsync(iptal);
        await using var komut = VeritabaniBaglantisi.ProsedurKomutuOlustur(
            baglanti, "dbo.sp_KullaniciPasifYap");

        komut.Parameters.Add("@KullaniciId", SqlDbType.Int).Value = kullaniciId;
        await komut.ExecuteNonQueryAsync(iptal);
    }

    private static Kullanici OkuyucudanKullaniciOlustur(SqlDataReader r, bool sifreHashDahil)
    {
        return new Kullanici
        {
            KullaniciId = r.GetInt32(r.GetOrdinal("KullaniciId")),
            OgrenciNo = r.IsDBNull(r.GetOrdinal("OgrenciNo")) ? null : r.GetString(r.GetOrdinal("OgrenciNo")),
            DisSistemId = r.IsDBNull(r.GetOrdinal("DisSistemId")) ? null : r.GetString(r.GetOrdinal("DisSistemId")),
            AdSoyad = r.GetString(r.GetOrdinal("AdSoyad")),
            Eposta = r.GetString(r.GetOrdinal("Eposta")),
            SifreHash = sifreHashDahil ? r.GetString(r.GetOrdinal("SifreHash")) : string.Empty,
            Universite = r.GetString(r.GetOrdinal("Universite")),
            Bolum = r.GetString(r.GetOrdinal("Bolum")),
            Rol = r.GetString(r.GetOrdinal("Rol")),
            ProfilFotoYolu = r.IsDBNull(r.GetOrdinal("ProfilFotoYolu")) ? null : r.GetString(r.GetOrdinal("ProfilFotoYolu")),
            AktifMi = r.GetBoolean(r.GetOrdinal("AktifMi")),
            KayitTarihi = r.GetDateTime(r.GetOrdinal("KayitTarihi"))
        };
    }
}
