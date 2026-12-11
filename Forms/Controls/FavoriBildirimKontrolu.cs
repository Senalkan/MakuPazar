using MakuPazar.Core.Models;
using MakuPazar.Core.Services;
using MakuPazar.WinForms.UI;

namespace MakuPazar.WinForms.Controls;

/// <summary>
/// Kullanicinin favori ilanlari ve bildirim merkezi.
/// </summary>
public sealed class FavoriBildirimKontrolu : UserControl
{
    private readonly SiparisVeMesajServisi _sosyalServis;
    private readonly IlanServisi _ilanServisi;
    private readonly KategoriServisi _kategoriServisi;
    private readonly TeklifVeEslesmeServisi _teklifServisi;
    private readonly RaporVeYonetimServisi _raporServisi;
    private readonly OturumBaglami _oturum;

    private readonly DataGridView _dgvFavoriler = new();
    private readonly DataGridView _dgvBildirimler = new();
    private readonly ModernButon _btnOkunduYap = new();

    private IReadOnlyList<Ilan> _favoriler = Array.Empty<Ilan>();

    public FavoriBildirimKontrolu(
        SiparisVeMesajServisi sosyalServis,
        IlanServisi ilanServisi,
        KategoriServisi kategoriServisi,
        TeklifVeEslesmeServisi teklifServisi,
        RaporVeYonetimServisi raporServisi,
        OturumBaglami oturum)
    {
        _sosyalServis = sosyalServis;
        _ilanServisi = ilanServisi;
        _kategoriServisi = kategoriServisi;
        _teklifServisi = teklifServisi;
        _raporServisi = raporServisi;
        _oturum = oturum;

        Dock = DockStyle.Fill;
        BackColor = TemaRenkleri.ArkaPlan;
        Padding = new Padding(22);

        var sekmeler = new TabControl { Dock = DockStyle.Fill, Font = TemaRenkleri.AltBaslikFont(9.5f) };
        KoyuSekmeStili.Uygula(sekmeler);
        var tabFav = new TabPage("❤️ Favori İlanlarım") { BackColor = TemaRenkleri.ArkaPlan, Padding = new Padding(10) };
        var tabBildirim = new TabPage("🔔 Bildirimlerim") { BackColor = TemaRenkleri.ArkaPlan, Padding = new Padding(10) };

        TabloStili.Uygula(_dgvFavoriler);
        _dgvFavoriler.Dock = DockStyle.Fill;
        _dgvFavoriler.DoubleClick += async (_, _) =>
        {
            if (_dgvFavoriler.CurrentRow is null) return;
            int idx = _dgvFavoriler.CurrentRow.Index;
            if (idx >= 0 && idx < _favoriler.Count)
            {
                using var f = new IlanDetayForm(_favoriler[idx].IlanId, _ilanServisi, _kategoriServisi, _teklifServisi, _sosyalServis, _raporServisi, _oturum);
                f.ShowDialog(this);
                await YenileAsync();
            }
        };
        tabFav.Controls.Add(_dgvFavoriler);

        TabloStili.Uygula(_dgvBildirimler);
        _dgvBildirimler.Dock = DockStyle.Fill;

        var altBar = new Panel { Dock = DockStyle.Bottom, Height = 54, BackColor = TemaRenkleri.ArkaPlan, Padding = new Padding(0, 10, 0, 0) };
        _btnOkunduYap.Text = "✔ Tümünü Okundu İşaretle";
        _btnOkunduYap.Size = new Size(220, 38);
        _btnOkunduYap.Location = new Point(0, 10);
        _btnOkunduYap.Click += async (_, _) =>
        {
            if (_oturum.AktifKullanici is null) return;
            await _sosyalServis.BildirimleriOkunduYapAsync(_oturum.AktifKullanici.KullaniciId);
            await YenileAsync();
            ToastBildirim.Goster(this, "Bildirimler", "Tüm bildirimler okundu olarak işaretlendi.");
        };
        altBar.Controls.Add(_btnOkunduYap);

        tabBildirim.Controls.Add(_dgvBildirimler);
        tabBildirim.Controls.Add(altBar);

        sekmeler.TabPages.AddRange(new[] { tabFav, tabBildirim });
        Controls.Add(sekmeler);
    }

    public async Task YenileAsync()
    {
        if (_oturum.AktifKullanici is null) return;
        int id = _oturum.AktifKullanici.KullaniciId;

        _favoriler = await _sosyalServis.FavorileriListeleAsync(id);
        _dgvFavoriler.DataSource = _favoriler.Select(i => new
        {
            Tür = i.IlanTuru,
            Başlık = i.Baslik,
            Kategori = i.KategoriAdi,
            Tutar = $"{i.GosterilenTutar:N2} ₺",
            Satıcı = i.SaticiAdSoyad,
            Durum = i.IlanDurumu
        }).ToList();

        var bildirimler = await _sosyalServis.BildirimleriGetirAsync(id);
        _dgvBildirimler.DataSource = bildirimler.Select(b => new
        {
            Durum = b.OkunduMu ? "Okundu" : "Yeni",
            Tür = b.BildirimTuru,
            Başlık = b.Baslik,
            Mesaj = b.Mesaj,
            Tarih = b.OlusturmaTarihi.ToString("dd.MM.yyyy HH:mm")
        }).ToList();
    }
}
