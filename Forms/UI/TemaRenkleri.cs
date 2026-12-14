namespace MakuPazar.WinForms.UI;

/// <summary>
/// Uygulamanin destekledigi gorsel tema modlari.
/// Varsayilan tema Koyu (Dark) temadir.
/// </summary>
public enum TemaModu
{
    Koyu = 0,
    Acik = 1,
    PembeYesil = 2
}

/// <summary>
/// Bir temanin tum renk bilesenlerini bir arada tutan palet tanimi.
/// </summary>
public sealed record TemaPaleti(
    TemaModu Mod,
    string Ad,
    bool AcikTemaMi,
    Color ArkaPlan,
    Color KartArkaPlan,
    Color GirdiArkaPlan,
    Color AlternatifSatirArka,
    Color BilgiSeridiArka,
    Color Kenarlik,
    Color Lacivert,
    Color LacivertKoyu,
    Color TabloBaslikArka,
    Color Mor,
    Color MorHover,
    Color AcikMor,
    Color MetinKoyu,
    Color MetinSoluk,
    Color Basari,
    Color BasariArka,
    Color Hata,
    Color HataArka,
    Color Uyari,
    Color UyariArka,
    Color VurguIkincil,
    Color RayUstRenk,
    Color RayAltRenk,
    Color NeonAna,
    Color NeonIkincil,
    Color NeonUcuncul);

/// <summary>
/// MaküPazar dinamik tema motoru:
/// 1) Koyu Tema (Varsayilan gece lacivert-mor paleti)
/// 2) Acik Tema (Ferah gunduz beyaz-indigo paleti)
/// 3) Pembe &amp; Yesil Tema (Sakura pembesi zemin uzerinde zumrut/nane yesili gecisler)
/// </summary>
public static class TemaRenkleri
{
    private static readonly string TemaAyarDosyasi = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "MakuPazar",
        "tema.cfg");

    public static readonly TemaPaleti KoyuPalet = new(
        Mod: TemaModu.Koyu,
        Ad: "Koyu",
        AcikTemaMi: false,
        ArkaPlan: Color.FromArgb(13, 17, 29),
        KartArkaPlan: Color.FromArgb(22, 28, 46),
        GirdiArkaPlan: Color.FromArgb(16, 21, 36),
        AlternatifSatirArka: Color.FromArgb(18, 24, 40),
        BilgiSeridiArka: Color.FromArgb(26, 34, 58),
        Kenarlik: Color.FromArgb(42, 52, 82),
        Lacivert: Color.FromArgb(10, 14, 24),
        LacivertKoyu: Color.FromArgb(28, 36, 62),
        TabloBaslikArka: Color.FromArgb(12, 16, 27),
        Mor: Color.FromArgb(109, 93, 246),
        MorHover: Color.FromArgb(90, 73, 227),
        AcikMor: Color.FromArgb(36, 33, 74),
        MetinKoyu: Color.FromArgb(241, 245, 249),
        MetinSoluk: Color.FromArgb(148, 163, 184),
        Basari: Color.FromArgb(16, 185, 129),
        BasariArka: Color.FromArgb(16, 48, 42),
        Hata: Color.FromArgb(239, 68, 68),
        HataArka: Color.FromArgb(58, 22, 28),
        Uyari: Color.FromArgb(245, 158, 11),
        UyariArka: Color.FromArgb(52, 38, 16),
        VurguIkincil: Color.FromArgb(34, 211, 238),
        RayUstRenk: Color.FromArgb(32, 27, 72),
        RayAltRenk: Color.FromArgb(11, 15, 26),
        NeonAna: Color.FromArgb(139, 124, 255),
        NeonIkincil: Color.FromArgb(34, 211, 238),
        NeonUcuncul: Color.FromArgb(244, 114, 182));

    public static readonly TemaPaleti AcikPalet = new(
        Mod: TemaModu.Acik,
        Ad: "Açık",
        AcikTemaMi: true,
        ArkaPlan: Color.FromArgb(241, 245, 251),
        KartArkaPlan: Color.FromArgb(254, 254, 255),
        GirdiArkaPlan: Color.FromArgb(246, 249, 253),
        AlternatifSatirArka: Color.FromArgb(244, 247, 252),
        BilgiSeridiArka: Color.FromArgb(228, 236, 250),
        Kenarlik: Color.FromArgb(203, 213, 225),
        Lacivert: Color.FromArgb(30, 41, 59),
        LacivertKoyu: Color.FromArgb(51, 65, 85),
        TabloBaslikArka: Color.FromArgb(226, 232, 244),
        Mor: Color.FromArgb(79, 70, 229),
        MorHover: Color.FromArgb(67, 56, 202),
        AcikMor: Color.FromArgb(220, 228, 254),
        MetinKoyu: Color.FromArgb(15, 23, 42),
        MetinSoluk: Color.FromArgb(71, 85, 105),
        Basari: Color.FromArgb(5, 150, 105),
        BasariArka: Color.FromArgb(209, 250, 229),
        Hata: Color.FromArgb(220, 38, 38),
        HataArka: Color.FromArgb(254, 226, 226),
        Uyari: Color.FromArgb(217, 119, 6),
        UyariArka: Color.FromArgb(254, 243, 199),
        VurguIkincil: Color.FromArgb(14, 165, 233),
        RayUstRenk: Color.FromArgb(49, 46, 129),
        RayAltRenk: Color.FromArgb(30, 41, 59),
        NeonAna: Color.FromArgb(99, 102, 241),
        NeonIkincil: Color.FromArgb(14, 165, 233),
        NeonUcuncul: Color.FromArgb(236, 72, 153));

    public static readonly TemaPaleti PembeYesilPalet = new(
        Mod: TemaModu.PembeYesil,
        Ad: "Pembe & Yeşil",
        AcikTemaMi: true,
        ArkaPlan: Color.FromArgb(255, 240, 246),
        KartArkaPlan: Color.FromArgb(255, 250, 252),
        GirdiArkaPlan: Color.FromArgb(253, 242, 248),
        AlternatifSatirArka: Color.FromArgb(234, 251, 243),
        BilgiSeridiArka: Color.FromArgb(216, 248, 234),
        Kenarlik: Color.FromArgb(244, 178, 208),
        Lacivert: Color.FromArgb(68, 22, 52),
        LacivertKoyu: Color.FromArgb(17, 132, 94),
        TabloBaslikArka: Color.FromArgb(251, 224, 238),
        Mor: Color.FromArgb(236, 72, 153),
        MorHover: Color.FromArgb(219, 39, 119),
        AcikMor: Color.FromArgb(252, 216, 235),
        MetinKoyu: Color.FromArgb(64, 18, 48),
        MetinSoluk: Color.FromArgb(128, 62, 100),
        Basari: Color.FromArgb(14, 159, 110),
        BasariArka: Color.FromArgb(206, 247, 228),
        Hata: Color.FromArgb(225, 29, 72),
        HataArka: Color.FromArgb(255, 228, 234),
        Uyari: Color.FromArgb(218, 124, 16),
        UyariArka: Color.FromArgb(254, 244, 206),
        VurguIkincil: Color.FromArgb(16, 185, 129),
        RayUstRenk: Color.FromArgb(112, 26, 78),
        RayAltRenk: Color.FromArgb(22, 78, 58),
        NeonAna: Color.FromArgb(236, 72, 153),
        NeonIkincil: Color.FromArgb(16, 185, 129),
        NeonUcuncul: Color.FromArgb(52, 211, 153));

    public static TemaPaleti AktifPalet { get; private set; } = KayitliTemayiYukle();
    public static TemaModu AktifMod => AktifPalet.Mod;
    public static bool AcikTemaMi => AktifPalet.AcikTemaMi;

    public static event Action<TemaPaleti, TemaPaleti>? PaletDegisti;
    public static event EventHandler? TemaDegisti;

    public static Color ArkaPlan => AktifPalet.ArkaPlan;
    public static Color KartArkaPlan => AktifPalet.KartArkaPlan;
    public static Color GirdiArkaPlan => AktifPalet.GirdiArkaPlan;
    public static Color AlternatifSatirArka => AktifPalet.AlternatifSatirArka;
    public static Color BilgiSeridiArka => AktifPalet.BilgiSeridiArka;
    public static Color Kenarlik => AktifPalet.Kenarlik;
    public static Color Lacivert => AktifPalet.Lacivert;
    public static Color LacivertKoyu => AktifPalet.LacivertKoyu;
    public static Color TabloBaslikArka => AktifPalet.TabloBaslikArka;
    public static Color Mor => AktifPalet.Mor;
    public static Color MorHover => AktifPalet.MorHover;
    public static Color AcikMor => AktifPalet.AcikMor;
    public static Color MetinKoyu => AktifPalet.MetinKoyu;
    public static Color MetinSoluk => AktifPalet.MetinSoluk;
    public static Color Basari => AktifPalet.Basari;
    public static Color BasariArka => AktifPalet.BasariArka;
    public static Color Hata => AktifPalet.Hata;
    public static Color HataArka => AktifPalet.HataArka;
    public static Color Uyari => AktifPalet.Uyari;
    public static Color UyariArka => AktifPalet.UyariArka;
    public static Color VurguIkincil => AktifPalet.VurguIkincil;
    public static Color RayUstRenk => AktifPalet.RayUstRenk;
    public static Color RayAltRenk => AktifPalet.RayAltRenk;

    public static Font BaslikFont(float boyut = 18f) => new("Segoe UI", boyut, FontStyle.Bold);
    public static Font AltBaslikFont(float boyut = 11.5f) => new("Segoe UI", boyut, FontStyle.Bold);
    public static Font GovdeFont(float boyut = 10f) => new("Segoe UI", boyut, FontStyle.Regular);
    public static Font KucukFont(float boyut = 8.75f) => new("Segoe UI", boyut, FontStyle.Regular);

    public static TemaPaleti PaletGetir(TemaModu mod) => mod switch
    {
        TemaModu.Acik => AcikPalet,
        TemaModu.PembeYesil => PembeYesilPalet,
        _ => KoyuPalet
    };

    public static void ModuAyarla(TemaModu yeniMod)
    {
        if (AktifPalet.Mod == yeniMod)
            return;

        var eski = AktifPalet;
        var yeni = PaletGetir(yeniMod);
        AktifPalet = yeni;
        TemayiKaydet(yeniMod);

        foreach (Form form in Application.OpenForms)
        {
            if (!form.IsDisposed)
                KontrolAgaciniGuncelle(form, eski, yeni);
        }

        PaletDegisti?.Invoke(eski, yeni);
        TemaDegisti?.Invoke(null, EventArgs.Empty);
    }

    public static void KontrolAgaciniGuncelle(Control? kok, TemaPaleti eski, TemaPaleti yeni)
    {
        if (kok is null || kok.IsDisposed)
            return;

        if (kok is DataGridView dgv)
        {
            TabloStili.Uygula(dgv);
            dgv.Invalidate();
            return;
        }

        if (kok is YuvarlakKartPanel kart)
        {
            kart.KartRengi = RenkEsle(kart.KartRengi, eski, yeni);
            kart.KenarlikRengi = RenkEsle(kart.KenarlikRengi, eski, yeni);
            kart.HoverKenarlikRengi = RenkEsle(kart.HoverKenarlikRengi, eski, yeni);
        }
        else if (kok is ModernButon mbtn)
        {
            mbtn.NormalRenk = RenkEsle(mbtn.NormalRenk, eski, yeni);
            mbtn.HoverRenk = RenkEsle(mbtn.HoverRenk, eski, yeni);
            mbtn.BackColor = mbtn.NormalRenk;
        }
        else if (kok is LinkLabel lnk)
        {
            lnk.LinkColor = yeni.Mor;
            lnk.ActiveLinkColor = yeni.VurguIkincil;
        }

        if (kok is not ModernButon && kok.BackColor != Color.Transparent)
        {
            kok.BackColor = RenkEsle(kok.BackColor, eski, yeni);
        }

        kok.ForeColor = RenkEsle(kok.ForeColor, eski, yeni);

        if (kok is TabControl tc)
        {
            foreach (TabPage sayfa in tc.TabPages)
            {
                sayfa.BackColor = yeni.ArkaPlan;
                foreach (Control alt in sayfa.Controls)
                    KontrolAgaciniGuncelle(alt, eski, yeni);
            }
            tc.Invalidate();
            return;
        }

        foreach (Control alt in kok.Controls)
        {
            KontrolAgaciniGuncelle(alt, eski, yeni);
        }

        kok.Invalidate();
    }

    public static Color RenkEsle(Color mevcut, TemaPaleti eski, TemaPaleti yeni)
    {
        if (AyniRgb(mevcut, eski.ArkaPlan)) return yeni.ArkaPlan;
        if (AyniRgb(mevcut, eski.KartArkaPlan)) return yeni.KartArkaPlan;
        if (AyniRgb(mevcut, eski.GirdiArkaPlan)) return yeni.GirdiArkaPlan;
        if (AyniRgb(mevcut, eski.AlternatifSatirArka)) return yeni.AlternatifSatirArka;
        if (AyniRgb(mevcut, eski.BilgiSeridiArka)) return yeni.BilgiSeridiArka;
        if (AyniRgb(mevcut, eski.Kenarlik)) return yeni.Kenarlik;
        if (AyniRgb(mevcut, eski.Lacivert)) return yeni.Lacivert;
        if (AyniRgb(mevcut, eski.LacivertKoyu)) return yeni.LacivertKoyu;
        if (AyniRgb(mevcut, eski.TabloBaslikArka)) return yeni.TabloBaslikArka;
        if (AyniRgb(mevcut, eski.Mor)) return yeni.Mor;
        if (AyniRgb(mevcut, eski.MorHover)) return yeni.MorHover;
        if (AyniRgb(mevcut, eski.AcikMor)) return yeni.AcikMor;
        if (AyniRgb(mevcut, eski.MetinKoyu)) return yeni.MetinKoyu;
        if (AyniRgb(mevcut, eski.MetinSoluk)) return yeni.MetinSoluk;
        if (AyniRgb(mevcut, eski.Basari)) return yeni.Basari;
        if (AyniRgb(mevcut, eski.BasariArka)) return yeni.BasariArka;
        if (AyniRgb(mevcut, eski.Hata)) return yeni.Hata;
        if (AyniRgb(mevcut, eski.HataArka)) return yeni.HataArka;
        if (AyniRgb(mevcut, eski.Uyari)) return yeni.Uyari;
        if (AyniRgb(mevcut, eski.UyariArka)) return yeni.UyariArka;
        if (AyniRgb(mevcut, eski.VurguIkincil)) return yeni.VurguIkincil;
        if (AyniRgb(mevcut, eski.NeonAna)) return yeni.NeonAna;
        if (AyniRgb(mevcut, eski.NeonIkincil)) return yeni.NeonIkincil;
        if (AyniRgb(mevcut, eski.NeonUcuncul)) return yeni.NeonUcuncul;
        return mevcut;
    }

    private static bool AyniRgb(Color a, Color b) =>
        a.A == b.A && a.R == b.R && a.G == b.G && a.B == b.B;

    private static TemaPaleti KayitliTemayiYukle()
    {
        try
        {
            if (File.Exists(TemaAyarDosyasi))
            {
                string metin = File.ReadAllText(TemaAyarDosyasi).Trim();
                if (Enum.TryParse<TemaModu>(metin, ignoreCase: true, out var mod))
                    return PaletGetir(mod);
            }
        }
        catch
        {
            // Okunamazsa varsayilan Koyu Tema kullanilir.
        }

        return KoyuPalet;
    }

    private static void TemayiKaydet(TemaModu mod)
    {
        try
        {
            string? klasor = Path.GetDirectoryName(TemaAyarDosyasi);
            if (!string.IsNullOrWhiteSpace(klasor))
                Directory.CreateDirectory(klasor);
            File.WriteAllText(TemaAyarDosyasi, mod.ToString());
        }
        catch
        {
            // Yazilamazsa sessizce gec.
        }
    }
}
