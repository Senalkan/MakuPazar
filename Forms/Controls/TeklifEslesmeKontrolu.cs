using MakuPazar.Core.Models;
using MakuPazar.Core.Services;
using MakuPazar.WinForms.UI;

namespace MakuPazar.WinForms.Controls;

/// <summary>
/// Ihtiyac & Satis Otomatik Eslestirme ve Teklif Yonetimi ekrani.
/// </summary>
public sealed class TeklifEslesmeKontrolu : UserControl
{
    private readonly TeklifVeEslesmeServisi _teklifServisi;
    private readonly IlanServisi _ilanServisi;
    private readonly KategoriServisi _kategoriServisi;
    private readonly SiparisVeMesajServisi _sosyalServis;
    private readonly RaporVeYonetimServisi _raporServisi;
    private readonly OturumBaglami _oturum;

    private readonly DataGridView _dgvEslesmeler = new();
    private readonly DataGridView _dgvTeklifler = new();
    private readonly ModernButon _btnKabul = new();
    private readonly ModernButon _btnRed = new();

    private IReadOnlyList<Teklif> _teklifler = Array.Empty<Teklif>();
    private IReadOnlyList<IlanEslesme> _eslesmeler = Array.Empty<IlanEslesme>();

    public TeklifEslesmeKontrolu(
        TeklifVeEslesmeServisi teklifServisi,
        IlanServisi ilanServisi,
        KategoriServisi kategoriServisi,
        SiparisVeMesajServisi sosyalServis,
        RaporVeYonetimServisi raporServisi,
        OturumBaglami oturum)
    {
        _teklifServisi = teklifServisi;
        _ilanServisi = ilanServisi;
        _kategoriServisi = kategoriServisi;
        _sosyalServis = sosyalServis;
        _raporServisi = raporServisi;
        _oturum = oturum;

        Dock = DockStyle.Fill;
        BackColor = TemaRenkleri.ArkaPlan;
        Padding = new Padding(22);

        ArayuzuOlustur();
    }

    private void ArayuzuOlustur()
    {
        var sekmeler = new TabControl { Dock = DockStyle.Fill, Font = TemaRenkleri.AltBaslikFont(9.5f) };
        KoyuSekmeStili.Uygula(sekmeler);
        var tabEslesme = new TabPage("Akıllı İlan Eşleşmeleri") { BackColor = TemaRenkleri.ArkaPlan, Padding = new Padding(10) };
        var tabTeklif = new TabPage("Gelen & Giden Teklifler") { BackColor = TemaRenkleri.ArkaPlan, Padding = new Padding(10) };

        TabloStili.Uygula(_dgvEslesmeler);
        _dgvEslesmeler.Dock = DockStyle.Fill;
        _dgvEslesmeler.DoubleClick += (_, _) =>
        {
            if (_dgvEslesmeler.CurrentRow is null) return;
            int idx = _dgvEslesmeler.CurrentRow.Index;
            if (idx >= 0 && idx < _eslesmeler.Count)
            {
                using var f = new IlanDetayForm(_eslesmeler[idx].SatisIlanId, _ilanServisi, _kategoriServisi, _teklifServisi, _sosyalServis, _raporServisi, _oturum);
                f.ShowDialog(this);
            }
        };
        var lblEslesmeIpucu = new Label
        {
            Text = "Kategori, ürün başlığı ve fiyat/bütçe uyuşmasına göre otomatik eşleşen ilanlar (Detay için satıra çift tıklayın):",
            Dock = DockStyle.Top,
            Height = 28,
            ForeColor = TemaRenkleri.MetinSoluk,
            Font = TemaRenkleri.KucukFont(9f)
        };
        tabEslesme.Controls.Add(_dgvEslesmeler);
        tabEslesme.Controls.Add(lblEslesmeIpucu);

        TabloStili.Uygula(_dgvTeklifler);
        _dgvTeklifler.Dock = DockStyle.Fill;

        var altBar = new Panel { Dock = DockStyle.Bottom, Height = 56, BackColor = TemaRenkleri.ArkaPlan, Padding = new Padding(0, 10, 0, 0) };
        _btnKabul.Text = "✔ Teklifi Kabul Et";
        _btnKabul.Size = new Size(170, 38);
        _btnKabul.Location = new Point(0, 10);
        _btnKabul.NormalRenk = TemaRenkleri.Basari;
        _btnKabul.Click += async (_, _) => await TeklifYanitlaAsync(true);

        _btnRed.Text = "✖ Teklifi Reddet";
        _btnRed.Size = new Size(160, 38);
        _btnRed.Location = new Point(182, 10);
        _btnRed.NormalRenk = TemaRenkleri.Hata;
        _btnRed.Click += async (_, _) => await TeklifYanitlaAsync(false);

        altBar.Controls.Add(_btnKabul);
        altBar.Controls.Add(_btnRed);
        tabTeklif.Controls.Add(_dgvTeklifler);
        tabTeklif.Controls.Add(altBar);

        sekmeler.TabPages.AddRange(new[] { tabEslesme, tabTeklif });
        Controls.Add(sekmeler);
    }

    public async Task YenileAsync()
    {
        if (_oturum.AktifKullanici is null) return;
        int id = _oturum.AktifKullanici.KullaniciId;

        _eslesmeler = await _teklifServisi.EslesmeleriBulAsync(null);
        _dgvEslesmeler.DataSource = _eslesmeler.Select(e => new
        {
            Kategori = e.KategoriAdi,
            İhtiyaçİlanı = e.IhtiyacBaslik,
            MaksBütçe = $"{e.MaksimumButce:N2} ₺",
            Arayan = e.ArayanAdSoyad,
            EşleşenSatış = e.SatisBaslik,
            SatışFiyatı = $"{e.SatisFiyat:N2} ₺",
            Satıcı = e.SaticiAdSoyad
        }).ToList();

        _teklifler = await _teklifServisi.KullaniciTeklifleriniGetirAsync(id);
        _dgvTeklifler.DataSource = _teklifler.Select(t => new
        {
            Yön = t.IlanSahibiId == id ? "Gelen Teklif" : "Giden Teklif",
            İlan = t.IlanBaslik,
            TeklifVeren = t.TeklifVerenAdSoyad,
            Tutar = $"{t.TeklifTutari:N2} ₺",
            Açıklama = t.Aciklama ?? "-",
            Durum = t.Durum,
            Tarih = t.OlusturmaTarihi.ToString("dd.MM.yyyy HH:mm")
        }).ToList();
    }

    private async Task TeklifYanitlaAsync(bool kabulEt)
    {
        if (_oturum.AktifKullanici is null || _dgvTeklifler.CurrentRow is null) return;
        int idx = _dgvTeklifler.CurrentRow.Index;
        if (idx < 0 || idx >= _teklifler.Count) return;

        var t = _teklifler[idx];
        var sonuc = await _teklifServisi.TeklifYanitlaAsync(t.TeklifId, _oturum.AktifKullanici.KullaniciId, kabulEt);
        ToastBildirim.Goster(this, sonuc.Basarili ? "Başarılı" : "Uyarı", sonuc.Mesaj, sonuc.Basarili);
        await YenileAsync();
    }
}
