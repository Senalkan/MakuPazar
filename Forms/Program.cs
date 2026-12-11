using MakuPazar.Core.DataAccess;
using MakuPazar.Core.Services;

namespace MakuPazar.WinForms;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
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
}
