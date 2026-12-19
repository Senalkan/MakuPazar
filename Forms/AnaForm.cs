using MakuPazar.Core.Services;
using MakuPazar.WinForms.Controls;
using MakuPazar.WinForms.UI;

namespace MakuPazar.WinForms;

/// <summary>
/// Bagimsiz masaustu calismasinda gomulu MaküPazarAnaKontrol bilesenini barindiran ana pencere.
/// </summary>
public sealed class AnaForm : Form
{
    // readonly: Değer yalnızca kurucu metotta (constructor) atanır, sonradan değiştirilemez
    private readonly MakuPazarAnaKontrol _anaKontrol;

    // { get; private set; }: Dışarıdan (Program.cs'ten) okunabilir ama sadece AnaForm içinden değiştirilebilir
    public bool CikisIstendi { get; private set; }

    public AnaForm(MakuPazarServisleri servisler, OturumBaglami oturum)
    {
        Text = "MaküPazar — Kampüs İkinci El & İhtiyaç Platformu";
        MarkaLogosu.PencereIkonuUygula(this);
        Size = new Size(1240, 800);
        MinimumSize = new Size(1060, 680);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = TemaRenkleri.ArkaPlan;

        _anaKontrol = new MakuPazarAnaKontrol(servisler, oturum);
        // Event (Olay) bağlantısı (+=): İçerideki menüde "Çıkış Yap"a basılınca bu blok tetiklenir
        _anaKontrol.CikisTalepEdildi += (_, _) =>
        {
            CikisIstendi = true;
            Close();
        };

        Controls.Add(_anaKontrol);

        // Pencere ekrana yüklenirken (Load olayı) açılış animasyonunu ve ana sayfayı asenkron başlatır
        Load += async (_, _) =>
        {
            AnimasyonYardimcisi.FormOpaklikGirisi(this, 220);
            await _anaKontrol.BaslatAsync();
        };
    }
}
