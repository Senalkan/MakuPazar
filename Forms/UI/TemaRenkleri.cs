namespace MakuPazar.WinForms.UI;

/// <summary>
/// MaküPazar gorsel tasarim dili: Koyu (Dark) zemin, derin lacivert-mor ana renk paleti.
/// </summary>
public static class TemaRenkleri
{
    public static readonly Color ArkaPlan = Color.FromArgb(13, 17, 29);         // #0D111D
    public static readonly Color KartArkaPlan = Color.FromArgb(22, 28, 46);     // #161C2E
    public static readonly Color GirdiArkaPlan = Color.FromArgb(16, 21, 36);    // #101524
    public static readonly Color Kenarlik = Color.FromArgb(42, 52, 82);         // #2A3452
    public static readonly Color Lacivert = Color.FromArgb(10, 14, 24);         // #0A0E18
    public static readonly Color LacivertKoyu = Color.FromArgb(28, 36, 62);     // #1C243E
    public static readonly Color Mor = Color.FromArgb(109, 93, 246);            // #6D5DF6
    public static readonly Color MorHover = Color.FromArgb(90, 73, 227);        // #5A49E3
    public static readonly Color AcikMor = Color.FromArgb(36, 33, 74);          // #24214A
    public static readonly Color MetinKoyu = Color.FromArgb(241, 245, 249);     // #F1F5F9
    public static readonly Color MetinSoluk = Color.FromArgb(148, 163, 184);    // #94A3B8
    public static readonly Color Basari = Color.FromArgb(16, 185, 129);         // #10B981
    public static readonly Color BasariArka = Color.FromArgb(16, 48, 42);       // #10302A
    public static readonly Color Hata = Color.FromArgb(239, 68, 68);            // #EF4444
    public static readonly Color HataArka = Color.FromArgb(58, 22, 28);         // #3A161C
    public static readonly Color Uyari = Color.FromArgb(245, 158, 11);          // #F59E0B
    public static readonly Color UyariArka = Color.FromArgb(52, 38, 16);        // #342610

    public static Font BaslikFont(float boyut = 18f) => new("Segoe UI", boyut, FontStyle.Bold);
    public static Font AltBaslikFont(float boyut = 11.5f) => new("Segoe UI", boyut, FontStyle.Bold);
    public static Font GovdeFont(float boyut = 10f) => new("Segoe UI", boyut, FontStyle.Regular);
    public static Font KucukFont(float boyut = 8.75f) => new("Segoe UI", boyut, FontStyle.Regular);
}
