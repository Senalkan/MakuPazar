using System.Data;
using Microsoft.Data.SqlClient;

namespace MakuPazar.Core.DataAccess;

/// <summary>
/// ADO.NET tabanli merkezi SQL Server baglanti ve transaction yoneticisi.
/// </summary>
public sealed class VeritabaniBaglantisi
{
    private readonly string _baglantiCumlesi;

    public VeritabaniBaglantisi(string baglantiCumlesi)
    {
        if (string.IsNullOrWhiteSpace(baglantiCumlesi))
            throw new ArgumentException("Veritabanı bağlantı cümlesi boş olamaz.", nameof(baglantiCumlesi));

        _baglantiCumlesi = baglantiCumlesi;
    }

    public SqlConnection BaglantiOlustur() => new(_baglantiCumlesi);

    public async Task<SqlConnection> AcikBaglantiAlAsync(CancellationToken iptal = default)
    {
        var baglanti = BaglantiOlustur();
        await baglanti.OpenAsync(iptal);
        return baglanti;
    }

    /// <summary>
    /// Veritabani erisilebilirligini ve sunucu surumunu test eder.
    /// </summary>
    public async Task<(bool Baglandi, string Detay)> BaglantiTestEtAsync(CancellationToken iptal = default)
    {
        try
        {
            await using var baglanti = await AcikBaglantiAlAsync(iptal);
            await using var komut = new SqlCommand("SELECT DB_NAME() + N' @ ' + @@SERVERNAME", baglanti);
            var sonuc = Convert.ToString(await komut.ExecuteScalarAsync(iptal)) ?? "Bağlı";
            return (true, sonuc);
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
    }

    /// <summary>
    /// Stored Procedure komutu olusturur (SQL Injection'a karsi parametreli yapi).
    /// </summary>
    public static SqlCommand ProsedurKomutuOlustur(
        SqlConnection baglanti,
        string prosedurAdi,
        SqlTransaction? islem = null)
    {
        return new SqlCommand(prosedurAdi, baglanti, islem)
        {
            CommandType = CommandType.StoredProcedure,
            CommandTimeout = 30
        };
    }

    /// <summary>
    /// Veritabani islemlerini atomik Transaction blogu icerisinde calistirir.
    /// </summary>
    public async Task<T> TransactionIleCalistirAsync<T>(
        Func<SqlConnection, SqlTransaction, Task<T>> islemFunc,
        CancellationToken iptal = default)
    {
        await using var baglanti = await AcikBaglantiAlAsync(iptal);
        await using var sqlIslem = (SqlTransaction)await baglanti.BeginTransactionAsync(iptal);

        try
        {
            var sonuc = await islemFunc(baglanti, sqlIslem);
            await sqlIslem.CommitAsync(iptal);
            return sonuc;
        }
        catch
        {
            await sqlIslem.RollbackAsync(iptal);
            throw;
        }
    }
}
