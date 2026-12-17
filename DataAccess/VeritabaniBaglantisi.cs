using System.Data;
using Microsoft.Data.SqlClient;

namespace MakuPazar.Core.DataAccess;

/// <summary>
/// ADO.NET tabanlı merkezi SQL Server bağlantı ve transaction (işlem) yöneticisi.
/// Tüm veri erişim sınıfları veritabanına bu sınıf üzerinden bağlanır;
/// böylece bağlantı yönetimi, parametreli komut üretimi ve atomik işlemler tek merkezde toplanır.
/// </summary>
public sealed class VeritabaniBaglantisi
{
    // readonly: appsettings.json'dan gelen bağlantı cümlesi bir kez kaydedilir, çalışma sırasında bozulamaz
    private readonly string _baglantiCumlesi;

    public VeritabaniBaglantisi(string baglantiCumlesi)
    {
        // nameof(...): Değişkenin adını güvenli şekilde metne çevirir
        if (string.IsNullOrWhiteSpace(baglantiCumlesi))
            throw new ArgumentException("Veritabanı bağlantı cümlesi boş olamaz.", nameof(baglantiCumlesi));

        _baglantiCumlesi = baglantiCumlesi;
    }

    // Bağlantı cümlesiyle yeni bir SqlConnection nesnesi hazırlar
    public SqlConnection BaglantiOlustur() => new(_baglantiCumlesi);

    /// <summary>SQL Server'a yeni ve açık bir asenkron bağlantı döndürür.</summary>
    public async Task<SqlConnection> AcikBaglantiAlAsync(CancellationToken iptal = default)
    {
        var baglanti = BaglantiOlustur();
        // SQL Server (MakuPazarDB) ile fiziksel bağlantıyı arayüzü dondurmadan açar
        await baglanti.OpenAsync(iptal);
        return baglanti;
    }

    /// <summary>
    /// Veritabanı erişilebilirliğini ve aktif sunucu/veritabanı adını test eder.
    /// </summary>
    public async Task<(bool Baglandi, string Detay)> BaglantiTestEtAsync(CancellationToken iptal = default)
    {
        try
        {
            await using var baglanti = await AcikBaglantiAlAsync(iptal);
            await using var komut = new SqlCommand("SELECT DB_NAME() + N' @ ' + @@SERVERNAME", baglanti);
            // Tek hücrelik sonuç (veritabanı ve sunucu adı) okur
            var sonuc = Convert.ToString(await komut.ExecuteScalarAsync(iptal)) ?? "Bağlı";
            return (true, sonuc);
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
    }

    /// <summary>
    /// Stored Procedure (Saklı Yordam) çalıştırmak üzere parametreli <see cref="SqlCommand"/> nesnesi oluşturur.
    /// Doğrudan string birleştirme yerine <see cref="CommandType.StoredProcedure"/> ve <c>SqlParameter</c>
    /// kullanıldığı için SQL Injection saldırılarına karşı güvenli bir yapı sağlar.
    /// </summary>
    public static SqlCommand ProsedurKomutuOlustur(
        SqlConnection baglanti,
        string prosedurAdi,
        SqlTransaction? islem = null)
    {
        return new SqlCommand(prosedurAdi, baglanti, islem)
        {
            // Düz SQL metni değil, SQL Server'da kayıtlı Stored Procedure çalıştıracağını belirtir
            CommandType = CommandType.StoredProcedure,
            CommandTimeout = 30
        };
    }

    /// <summary>
    /// Veritabanı yazma işlemlerini ACID (Atomiklik, Tutarlılık, Yalıtım, Kalıcılık) ilkesine uygun
    /// bir <see cref="SqlTransaction"/> bloğu içinde çalıştırır.
    /// İşlem başarılı olursa <c>Commit</c> ile kalıcı hale getirir; hata oluşursa <c>Rollback</c> ile tüm adımları geri alır.
    /// </summary>
    public async Task<T> TransactionIleCalistirAsync<T>(
        Func<SqlConnection, SqlTransaction, Task<T>> islemFunc,
        CancellationToken iptal = default)
    {
        await using var baglanti = await AcikBaglantiAlAsync(iptal);
        // Yazma adımlarının yarım kalmaması için Transaction başlatılır
        await using var sqlIslem = (SqlTransaction)await baglanti.BeginTransactionAsync(iptal);

        try
        {
            var sonuc = await islemFunc(baglanti, sqlIslem);
            // Hata oluşmadıysa değişiklikleri veritabanına kalıcı olarak işle
            await sqlIslem.CommitAsync(iptal);
            return sonuc;
        }
        catch
        {
            // Herhangi bir hata çıkarsa yapılan tüm değişiklikleri geri al
            await sqlIslem.RollbackAsync(iptal);
            throw;
        }
    }
}
