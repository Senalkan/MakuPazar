using System.Security.Cryptography;

namespace MakuPazar.Core.Services;

/// <summary>
/// Sifreleri tuzlanmis PBKDF2-SHA256 ile guvenli sekilde hashler ve dogrular.
/// </summary>
public static class SifreHashleyici
{
    private const int TuzBoyutu = 16;
    private const int AnahtarBoyutu = 32;
    private const int IterasyonSayisi = 100_000;
    private const string OnEk = "PBKDF2";

    public static string HashOlustur(string sifre)
    {
        if (string.IsNullOrWhiteSpace(sifre))
            throw new ArgumentException("Şifre boş olamaz.", nameof(sifre));

        byte[] tuz = RandomNumberGenerator.GetBytes(TuzBoyutu);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
            sifre,
            tuz,
            IterasyonSayisi,
            HashAlgorithmName.SHA256,
            AnahtarBoyutu);

        return $"{OnEk}${IterasyonSayisi}${Convert.ToBase64String(tuz)}${Convert.ToBase64String(hash)}";
    }

    public static bool Dogrula(string sifre, string kayitliHash)
    {
        if (string.IsNullOrEmpty(sifre) || string.IsNullOrWhiteSpace(kayitliHash))
            return false;

        var parcalar = kayitliHash.Split('$');
        if (parcalar.Length != 4 || parcalar[0] != OnEk)
            return false;

        if (!int.TryParse(parcalar[1], out int iterasyon) || iterasyon <= 0)
            return false;

        byte[] tuz;
        byte[] beklenenHash;
        try
        {
            tuz = Convert.FromBase64String(parcalar[2]);
            beklenenHash = Convert.FromBase64String(parcalar[3]);
        }
        catch (FormatException)
        {
            return false;
        }

        byte[] hesaplananHash = Rfc2898DeriveBytes.Pbkdf2(
            sifre,
            tuz,
            iterasyon,
            HashAlgorithmName.SHA256,
            beklenenHash.Length);

        return CryptographicOperations.FixedTimeEquals(hesaplananHash, beklenenHash);
    }
}
