using System.Data;
using MakuPazar.Core.Models;
using Microsoft.Data.SqlClient;

namespace MakuPazar.Core.DataAccess;

/// <summary>
/// <c>dbo.Ilanlar</c> ve <c>dbo.IlanFotograflari</c> tabloları için ADO.NET veri erişim sınıfı.
/// İlan oluşturma, güncelleme, silme, filtreleme, detay okuma ve rapor sorgularını
/// Stored Procedure ve Transaction yapılarıyla güvenli şekilde çalıştırır.
/// </summary>
public sealed class IlanDeposu
{
    private readonly VeritabaniBaglantisi _veritabani;

    public IlanDeposu(VeritabaniBaglantisi veritabani)
    {
        _veritabani = veritabani;
    }

    // Yeni ilanı Transaction içinde sp_IlanOlustur prosedürüyle kaydeder ve oluşan IlanId'yi döndürür
    public async Task<int> OlusturAsync(IlanOlusturIstegi istek, CancellationToken iptal = default)
    {
        return await _veritabani.TransactionIleCalistirAsync(async (baglanti, islem) =>
        {
            await using var komut = VeritabaniBaglantisi.ProsedurKomutuOlustur(
                baglanti, "dbo.sp_IlanOlustur", islem);

            // SQL Injection'ı önlemek için tüm alanlar tipli SqlParameter olarak gönderilir (boşsa DBNull.Value)
            komut.Parameters.Add("@KullaniciId", SqlDbType.Int).Value = istek.KullaniciId;
            komut.Parameters.Add("@KategoriId", SqlDbType.Int).Value = istek.KategoriId;
            komut.Parameters.Add("@IlanTuru", SqlDbType.NVarChar, 20).Value = istek.IlanTuru;
            komut.Parameters.Add("@Baslik", SqlDbType.NVarChar, 150).Value = istek.Baslik;
            komut.Parameters.Add("@Aciklama", SqlDbType.NVarChar, 2000).Value = istek.Aciklama;
            komut.Parameters.Add(new SqlParameter("@Fiyat", SqlDbType.Decimal)
            {
                Precision = 12,
                Scale = 2,
                Value = (object?)istek.Fiyat ?? DBNull.Value
            });
            komut.Parameters.Add(new SqlParameter("@MaksimumButce", SqlDbType.Decimal)
            {
                Precision = 12,
                Scale = 2,
                Value = (object?)istek.MaksimumButce ?? DBNull.Value
            });
            komut.Parameters.Add("@UrunDurumu", SqlDbType.NVarChar, 20).Value = (object?)istek.UrunDurumu ?? DBNull.Value;
            komut.Parameters.Add("@FotoYolu", SqlDbType.NVarChar, 500).Value = (object?)istek.FotoYolu ?? DBNull.Value;

            // SQL tarafında üretilen yeni IlanId değerini geri almak için Output (çıktı) parametresi
            var cikti = new SqlParameter("@YeniIlanId", SqlDbType.Int) { Direction = ParameterDirection.Output };
            komut.Parameters.Add(cikti);

            var ekFotolar = istek.FotoYollari.Skip(1).Where(y => !string.IsNullOrWhiteSpace(y)).ToList();
            komut.Parameters.Add("@EkFotoYollari", SqlDbType.NVarChar, -1).Value =
                ekFotolar.Count > 0 ? string.Join("|", ekFotolar) : DBNull.Value;

            await komut.ExecuteNonQueryAsync(iptal);
            return Convert.ToInt32(cikti.Value);
        }, iptal);
    }

    // Mevcut ilanın bilgilerini sp_IlanGuncelle prosedürüyle günceller
    public async Task GuncelleAsync(IlanGuncelleIstegi istek, CancellationToken iptal = default)
    {
        await _veritabani.TransactionIleCalistirAsync(async (baglanti, islem) =>
        {
            await using var komut = VeritabaniBaglantisi.ProsedurKomutuOlustur(
                baglanti, "dbo.sp_IlanGuncelle", islem);

            komut.Parameters.Add("@IlanId", SqlDbType.Int).Value = istek.IlanId;
            komut.Parameters.Add("@IslemYapanId", SqlDbType.Int).Value = istek.IslemYapanId;
            komut.Parameters.Add("@KategoriId", SqlDbType.Int).Value = istek.KategoriId;
            komut.Parameters.Add("@Baslik", SqlDbType.NVarChar, 150).Value = istek.Baslik;
            komut.Parameters.Add("@Aciklama", SqlDbType.NVarChar, 2000).Value = istek.Aciklama;
            komut.Parameters.Add(new SqlParameter("@Fiyat", SqlDbType.Decimal)
            {
                Precision = 12,
                Scale = 2,
                Value = (object?)istek.Fiyat ?? DBNull.Value
            });
            komut.Parameters.Add(new SqlParameter("@MaksimumButce", SqlDbType.Decimal)
            {
                Precision = 12,
                Scale = 2,
                Value = (object?)istek.MaksimumButce ?? DBNull.Value
            });
            komut.Parameters.Add("@UrunDurumu", SqlDbType.NVarChar, 20).Value = (object?)istek.UrunDurumu ?? DBNull.Value;
            komut.Parameters.Add("@IlanDurumu", SqlDbType.NVarChar, 20).Value = istek.IlanDurumu;
            komut.Parameters.Add("@FotoYolu", SqlDbType.NVarChar, 500).Value = (object?)istek.FotoYolu ?? DBNull.Value;
            var ekFotolar = istek.FotoYollari.Skip(1).Where(y => !string.IsNullOrWhiteSpace(y)).ToList();
            komut.Parameters.Add("@EkFotoYollari", SqlDbType.NVarChar, -1).Value =
                ekFotolar.Count > 0 ? string.Join("|", ekFotolar) : DBNull.Value;
            komut.Parameters.Add("@FotograflariDegistir", SqlDbType.Bit).Value = istek.FotograflarGuncellendi;

            await komut.ExecuteNonQueryAsync(iptal);
            return true;
        }, iptal);
    }

    // İlanı veritabanından fiziksel silmek yerine sp_IlanSil ile pasif/kaldırıldı durumuna çeker
    public async Task SilAsync(int ilanId, int islemYapanId, bool yoneticiMi, CancellationToken iptal = default)
    {
        await _veritabani.TransactionIleCalistirAsync(async (baglanti, islem) =>
        {
            await using var komut = VeritabaniBaglantisi.ProsedurKomutuOlustur(
                baglanti, "dbo.sp_IlanSil", islem);

            komut.Parameters.Add("@IlanId", SqlDbType.Int).Value = ilanId;
            komut.Parameters.Add("@IslemYapanId", SqlDbType.Int).Value = islemYapanId;
            komut.Parameters.Add("@YoneticiMi", SqlDbType.Bit).Value = yoneticiMi;

            await komut.ExecuteNonQueryAsync(iptal);
            return true;
        }, iptal);
    }

    // Ana sayfadaki arama, kategori, fiyat ve sıralama filtrelerini sp_IlanlariFiltrele'ye gönderip ilan listesini okur
    public async Task<IReadOnlyList<Ilan>> FiltreleAsync(IlanFiltreIstegi filtre, CancellationToken iptal = default)
    {
        var sonuc = new List<Ilan>();

        await using var baglanti = await _veritabani.AcikBaglantiAlAsync(iptal);
        await using var komut = VeritabaniBaglantisi.ProsedurKomutuOlustur(baglanti, "dbo.sp_IlanlariFiltrele");

        komut.Parameters.Add("@AramaMetni", SqlDbType.NVarChar, 150).Value = (object?)filtre.AramaMetni ?? DBNull.Value;
        komut.Parameters.Add("@KategoriId", SqlDbType.Int).Value = (object?)filtre.KategoriId ?? DBNull.Value;
        komut.Parameters.Add("@IlanTuru", SqlDbType.NVarChar, 20).Value = (object?)filtre.IlanTuru ?? DBNull.Value;
        komut.Parameters.Add("@UrunDurumu", SqlDbType.NVarChar, 20).Value = (object?)filtre.UrunDurumu ?? DBNull.Value;
        komut.Parameters.Add("@MinFiyat", SqlDbType.Decimal).Value = (object?)filtre.MinFiyat ?? DBNull.Value;
        komut.Parameters.Add("@MaxFiyat", SqlDbType.Decimal).Value = (object?)filtre.MaxFiyat ?? DBNull.Value;
        komut.Parameters.Add("@Siralama", SqlDbType.NVarChar, 30).Value = filtre.Siralama;
        komut.Parameters.Add("@AktifKullaniciId", SqlDbType.Int).Value = (object?)filtre.AktifKullaniciId ?? DBNull.Value;

        // SQL'den dönen satırları SqlDataReader ile tek tek okuyup C# Ilan nesnelerine çevirir
        await using var r = await komut.ExecuteReaderAsync(iptal);
        while (await r.ReadAsync(iptal))
        {
            sonuc.Add(OkuyucudanIlanOlustur(r));
        }
        return sonuc;
    }

    // İlan detayını (1. SELECT) ve ilana ait fotoğrafları (2. SELECT - NextResultAsync) tek bağlantıda çeker
    public async Task<Ilan?> DetayGetirAsync(int ilanId, bool goruntulenmeArtir = true, int? aktifKullaniciId = null, CancellationToken iptal = default)
    {
        await using var baglanti = await _veritabani.AcikBaglantiAlAsync(iptal);
        await using var komut = VeritabaniBaglantisi.ProsedurKomutuOlustur(baglanti, "dbo.sp_IlanDetayGetir");

        komut.Parameters.Add("@IlanId", SqlDbType.Int).Value = ilanId;
        komut.Parameters.Add("@GoruntulenmeArtir", SqlDbType.Bit).Value = goruntulenmeArtir;
        komut.Parameters.Add("@AktifKullaniciId", SqlDbType.Int).Value = (object?)aktifKullaniciId ?? DBNull.Value;

        await using var r = await komut.ExecuteReaderAsync(iptal);
        if (!await r.ReadAsync(iptal))
            return null;

        var ilan = OkuyucudanIlanOlustur(r);

        // sp_IlanDetayGetir içinde 2 ayrı SELECT vardır: NextResultAsync() okuyucuyu 2. sonuca (fotoğraflara) geçirir
        if (await r.NextResultAsync(iptal))
        {
            while (await r.ReadAsync(iptal))
            {
                ilan.Fotograflar.Add(new IlanFotografi
                {
                    FotoId = r.GetInt32(r.GetOrdinal("FotoId")),
                    IlanId = r.GetInt32(r.GetOrdinal("IlanId")),
                    DosyaYolu = r.GetString(r.GetOrdinal("DosyaYolu")),
                    KapakMi = r.GetBoolean(r.GetOrdinal("KapakMi")),
                    YuklenmeTarihi = r.GetDateTime(r.GetOrdinal("YuklenmeTarihi"))
                });
            }
        }

        return ilan;
    }

    public async Task<IReadOnlyList<Ilan>> KullaniciIlanlariniListeleAsync(int kullaniciId, string durumGrubu = "Tumu", CancellationToken iptal = default)
    {
        var sonuc = new List<Ilan>();

        await using var baglanti = await _veritabani.AcikBaglantiAlAsync(iptal);
        await using var komut = VeritabaniBaglantisi.ProsedurKomutuOlustur(baglanti, "dbo.sp_KullaniciIlanlariniListele");

        komut.Parameters.Add("@KullaniciId", SqlDbType.Int).Value = kullaniciId;
        komut.Parameters.Add("@DurumGrubu", SqlDbType.NVarChar, 20).Value = durumGrubu;

        await using var r = await komut.ExecuteReaderAsync(iptal);
        while (await r.ReadAsync(iptal))
        {
            sonuc.Add(OkuyucudanIlanOlustur(r));
        }
        return sonuc;
    }

    // VTYS özel sorgusu: Alt sorgu (Subquery + MAX) kullanan sp_EnPahaliUrunGetir prosedürünü çağırır
    public async Task<(int IlanId, string Baslik, decimal Fiyat, string KategoriAdi, string SaticiAd)?> EnPahaliUrunGetirAsync(CancellationToken iptal = default)
    {
        await using var baglanti = await _veritabani.AcikBaglantiAlAsync(iptal);
        await using var komut = VeritabaniBaglantisi.ProsedurKomutuOlustur(baglanti, "dbo.sp_EnPahaliUrunGetir");

        await using var r = await komut.ExecuteReaderAsync(iptal);
        if (!await r.ReadAsync(iptal))
            return null;

        return (
            r.GetInt32(r.GetOrdinal("IlanId")),
            r.GetString(r.GetOrdinal("Baslik")),
            r.GetDecimal(r.GetOrdinal("Fiyat")),
            r.GetString(r.GetOrdinal("KategoriAdi")),
            r.GetString(r.GetOrdinal("SaticiAdSoyad"))
        );
    }

    // SqlDataReader'dan gelen bir tablo satırını güvenli şekilde (NULL kontrolü yaparak) Ilan nesnesine dönüştürür
    internal static Ilan OkuyucudanIlanOlustur(SqlDataReader r)
    {
        return new Ilan
        {
            // GetOrdinal("..."): Sütunun tablodaki sıra numarasını adına göre bulur
            IlanId = r.GetInt32(r.GetOrdinal("IlanId")),
            KullaniciId = r.GetInt32(r.GetOrdinal("KullaniciId")),
            SaticiAdSoyad = r.GetString(r.GetOrdinal("SaticiAdSoyad")),
            // IsDBNull(...): Sütun SQL'de NULL ise hata vermemesi için önce kontrol edilir (? null : r.GetString(...))
            SaticiOgrenciNo = r.IsDBNull(r.GetOrdinal("SaticiOgrenciNo")) ? null : r.GetString(r.GetOrdinal("SaticiOgrenciNo")),
            SaticiBolum = r.GetString(r.GetOrdinal("SaticiBolum")),
            SaticiProfilFotoYolu = SutunDegeriOku(r, "SaticiProfilFotoYolu"),
            KategoriId = r.GetInt32(r.GetOrdinal("KategoriId")),
            KategoriAdi = r.GetString(r.GetOrdinal("KategoriAdi")),
            IlanTuru = r.GetString(r.GetOrdinal("IlanTuru")),
            Baslik = r.GetString(r.GetOrdinal("Baslik")),
            Aciklama = r.GetString(r.GetOrdinal("Aciklama")),
            Fiyat = r.IsDBNull(r.GetOrdinal("Fiyat")) ? null : r.GetDecimal(r.GetOrdinal("Fiyat")),
            MaksimumButce = r.IsDBNull(r.GetOrdinal("MaksimumButce")) ? null : r.GetDecimal(r.GetOrdinal("MaksimumButce")),
            UrunDurumu = r.IsDBNull(r.GetOrdinal("UrunDurumu")) ? null : r.GetString(r.GetOrdinal("UrunDurumu")),
            IlanDurumu = r.GetString(r.GetOrdinal("IlanDurumu")),
            GoruntulenmeSayisi = r.GetInt32(r.GetOrdinal("GoruntulenmeSayisi")),
            OlusturmaTarihi = r.GetDateTime(r.GetOrdinal("OlusturmaTarihi")),
            GuncellemeTarihi = r.IsDBNull(r.GetOrdinal("GuncellemeTarihi")) ? null : r.GetDateTime(r.GetOrdinal("GuncellemeTarihi")),
            KapakFotoYolu = r.IsDBNull(r.GetOrdinal("KapakFotoYolu")) ? null : r.GetString(r.GetOrdinal("KapakFotoYolu")),
            FotoSayisi = SutunIntOku(r, "FotoSayisi"),
            FavorideMi = r.GetBoolean(r.GetOrdinal("FavorideMi"))
        };
    }

    private static string? SutunDegeriOku(SqlDataReader r, string sutunAdi)
    {
        for (int i = 0; i < r.FieldCount; i++)
        {
            if (string.Equals(r.GetName(i), sutunAdi, StringComparison.OrdinalIgnoreCase))
                return r.IsDBNull(i) ? null : r.GetString(i);
        }
        return null;
    }

    private static int SutunIntOku(SqlDataReader r, string sutunAdi)
    {
        for (int i = 0; i < r.FieldCount; i++)
        {
            if (string.Equals(r.GetName(i), sutunAdi, StringComparison.OrdinalIgnoreCase))
                return r.IsDBNull(i) ? 0 : r.GetInt32(i);
        }
        return 0;
    }
}
