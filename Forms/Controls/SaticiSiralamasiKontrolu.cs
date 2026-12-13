using MakuPazar.Core.Models;
using MakuPazar.Core.Services;
using MakuPazar.WinForms.UI;

namespace MakuPazar.WinForms.Controls;

/// <summary>
/// Tamamlanan siparislere gore En Cok Satis Yapan Ogrenciler siralamasi.
/// </summary>
public sealed class SaticiSiralamasiKontrolu : UserControl
{
    private readonly RaporVeYonetimServisi _raporServisi;
    private readonly IlanServisi _ilanServisi;
    private readonly SiparisVeMesajServisi _sosyalServis;

    private readonly DataGridView _dgv = new();
    private readonly ModernButon _btnProfilAc = new();
    private readonly NeonBosDurum _bosDurum = new()
    {
        Simge = BosDurumSimgesi.Kupa,
        Baslik = "Henüz sıralama oluşmadı",
        AltBaslik = "Tamamlanan satışlar arttıkça en başarılı satıcılar burada listelenir.",
        Dock = DockStyle.Fill
    };
    private IReadOnlyList<SaticiSiralamasiOgesi> _liste = Array.Empty<SaticiSiralamasiOgesi>();

    public SaticiSiralamasiKontrolu(
        RaporVeYonetimServisi raporServisi,
        IlanServisi ilanServisi,
        SiparisVeMesajServisi sosyalServis)
    {
        _raporServisi = raporServisi;
        _ilanServisi = ilanServisi;
        _sosyalServis = sosyalServis;

        Dock = DockStyle.Fill;
        BackColor = TemaRenkleri.ArkaPlan;
        Padding = new Padding(22);

        var lblBaslik = new Label
        {
            Text = "Tamamlanan satışlara göre en başarılı kampüs satıcıları (Profil için öğrenciye çift tıklayın)",
            Dock = DockStyle.Top,
            Height = 30,
            ForeColor = TemaRenkleri.MetinSoluk,
            Font = TemaRenkleri.GovdeFont(9.5f)
        };

        TabloStili.Uygula(_dgv);
        _dgv.Dock = DockStyle.Fill;
        _dgv.DoubleClick += (_, _) => ProfilAc();

        var altBar = new Panel { Dock = DockStyle.Bottom, Height = 54, BackColor = TemaRenkleri.ArkaPlan, Padding = new Padding(0, 10, 0, 0) };
        _btnProfilAc.Text = "👤 Seçili Satıcı Profilini Aç";
        _btnProfilAc.Size = new Size(230, 38);
        _btnProfilAc.Location = new Point(0, 10);
        _btnProfilAc.Click += (_, _) => ProfilAc();
        altBar.Controls.Add(_btnProfilAc);

        var listeAlani = new Panel { Dock = DockStyle.Fill, BackColor = TemaRenkleri.ArkaPlan };
        listeAlani.Controls.Add(_dgv);
        listeAlani.Controls.Add(_bosDurum);
        _bosDurum.BringToFront();
        _bosDurum.Visible = false;

        Controls.Add(listeAlani);
        Controls.Add(altBar);
        Controls.Add(lblBaslik);
    }

    public async Task YenileAsync()
    {
        _liste = await _raporServisi.EnCokSatanOgrencileriGetirAsync();
        _bosDurum.Visible = _liste.Count == 0;
        _dgv.DataSource = _liste.Select((s, i) => new
        {
            Sıra = i + 1,
            Öğrenci = s.AdSoyad,
            Bölüm = s.Bolum,
            Satış = s.ToplamSatisSayisi,
            Hacim = $"{s.ToplamSatisCirosu:N2} ₺",
            Puan = s.DegerlendirmeSayisi > 0 ? $"{s.OrtalamaPuan:0.0} / 5 ({s.DegerlendirmeSayisi})" : "Henüz yok"
        }).ToList();
    }

    private void ProfilAc()
    {
        if (_dgv.CurrentRow is null) return;
        int idx = _dgv.CurrentRow.Index;
        if (idx < 0 || idx >= _liste.Count) return;

        using var frm = new SaticiProfilForm(_liste[idx].KullaniciId, _raporServisi, _ilanServisi, _sosyalServis);
        frm.ShowDialog(this);
    }
}
