using MakuPazar.Core.Services;
using MakuPazar.WinForms.Controls;
using MakuPazar.WinForms.UI;

namespace MakuPazar.WinForms;

/// <summary>
/// Bagimsiz masaustu calismasinda gomulu MaküPazarAnaKontrol bilesenini barindiran ana pencere.
/// </summary>
public sealed class AnaForm : Form
{
    private readonly MakuPazarAnaKontrol _anaKontrol;

    public bool CikisIstendi { get; private set; }

    public AnaForm(MakuPazarServisleri servisler, OturumBaglami oturum)
    {
        Text = "MaküPazar — Kampüs İkinci El & İhtiyaç Platformu";
        Size = new Size(1240, 800);
        MinimumSize = new Size(1060, 680);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = TemaRenkleri.ArkaPlan;

        _anaKontrol = new MakuPazarAnaKontrol(servisler, oturum);
        _anaKontrol.CikisTalepEdildi += (_, _) =>
        {
            CikisIstendi = true;
            Close();
        };

        Controls.Add(_anaKontrol);

        Load += async (_, _) =>
        {
            AnimasyonYardimcisi.FormOpaklikGirisi(this, 220);
            await _anaKontrol.BaslatAsync();
        };
    }
}
