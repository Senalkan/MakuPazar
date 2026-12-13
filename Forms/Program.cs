using MakuPazar.Core.DataAccess;
using MakuPazar.Core.Services;

namespace MakuPazar.WinForms;

internal static class Program
{
    private static string HataDosyasi => HataGunlugu.DosyaYolu;

    [STAThread]
    private static void Main()
    {
        // Windows'un "işlenmemiş özel durum" / JIT hata ayıklama penceresi yerine
        // hatayı günlüğe yazıp kullanıcıya anlaşılır bir mesaj göster.
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => HataGoster(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => HataKaydet(e.ExceptionObject as Exception);

        ApplicationConfiguration.Initialize();

        var ayarlar = YapilandirmaServisi.AyarlariYukle();
        var veritabani = new VeritabaniBaglantisi(ayarlar.Veritabani.BaglantiCumlesi);

        var kullaniciDeposu = new KullaniciDeposu(veritabani);
        var kategoriDeposu = new KategoriDeposu(veritabani);
        var ilanDeposu = new IlanDeposu(veritabani);
        var teklifDeposu = new TeklifDeposu(veritabani);
        var sosyalDeposu = new SiparisVeMesajDeposu(veritabani);
        var raporDeposu = new RaporVeYonetimDeposu(veritabani);

        var servisler = new MakuPazarServisleri
        {
            Kullanici = new KullaniciServisi(kullaniciDeposu),
            Kategori = new KategoriServisi(kategoriDeposu),
            Ilan = new IlanServisi(ilanDeposu),
            Teklif = new TeklifVeEslesmeServisi(teklifDeposu),
            Sosyal = new SiparisVeMesajServisi(sosyalDeposu),
            Rapor = new RaporVeYonetimServisi(raporDeposu, kategoriDeposu)
        };

        var oturum = new OturumBaglami();

        while (true)
        {
            using var girisFormu = new GirisForm(
                servisler.Kullanici,
                oturum,
                ayarlar.Uygulama.VarsayilanUniversite);

            if (girisFormu.ShowDialog() != DialogResult.OK || !oturum.OturumAcikMi)
                break;

            using var anaForm = new AnaForm(servisler, oturum);
            Application.Run(anaForm);

            if (!anaForm.CikisIstendi)
                break;
        }
    }

    private static void HataGoster(Exception ex)
    {
        HataKaydet(ex);

        MessageBox.Show(
            "Beklenmeyen bir hata oluştu ve günlüğe kaydedildi.\n\n" +
            $"Hata günlüğü:\n{HataDosyasi}\n\n" +
            $"Ayrıntı: {ex.Message}",
            "MaküPazar — Hata",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error);
    }

    internal static void HataKaydet(Exception? ex) => HataGunlugu.Kaydet(ex);
}
