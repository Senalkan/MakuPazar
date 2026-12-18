using MakuPazar.Core.Models;
using MakuPazar.Core.Services;
using MakuPazar.WinForms.UI;

namespace MakuPazar.WinForms.Controls;

/// <summary>
/// Kullanicinin favori ilanlari icin ayrilan bir kontrol.
/// Bildirimler icin ayrı bir tab yapıda sunulur.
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

    private readonly NeonBosDurum _favoriBos = new()
    {
        Simge = BosDurumSimgesi.Kalp,
        Baslik = "Henüz favori ilan yok",
        AltBaslik = "Beğendiğin ilanları favorilere ekleyerek buradan takip edebilirsin.",
        Dock = DockStyle.Fill
    };

    private readonly NeonBosDurum _bildirimBos = new()
    {
        Simge = BosDurumSimgesi.Zil,
        Baslik = "Bildirim yok",
        AltBaslik = "Teklif, sipariş ve mesaj hareketleri burada görünecek.",
        Dock = DockStyle.Fill
    };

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

        // Sekme şerisi - favori ve bildirimler için ayrı tabler
        var sekmeler = new SekmeKontrolu { Dock = DockStyle.Fill };
        var tabFav = sekmeler.SekmeEkle("❤️ Favori İlanlarım");
        var tabBildirim = sekmeler.SekmeEkle("🔔 Bildirimlerim");
        tabFav.Padding = new Padding(2);
        tabBildirim.Padding = new Padding(2);

        // --- FAVORİLER TABI ---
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
        var favoriAlani = new YuvarlakKartPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(12, 10, 12, 12),
            KartRengi = TemaRenkleri.KartArkaPlan,
            KenarlikRengi = TemaRenkleri.Kenarlik
        };
        _favoriBos.BackColor = TemaRenkleri.KartArkaPlan;
        favoriAlani.Controls.Add(_dgvFavoriler);
        favoriAlani.Controls.Add(_favoriBos);
        _favoriBos.BringToFront();
        _favoriBos.Visible = false;
        tabFav.Controls.Add(favoriAlani);

        // --- BILDİRİMLER TABI ---
        TabloStili.Uygula(_dgvBildirimler);
        _dgvBildirimler.Dock = DockStyle.Fill;

        var bildirimAlani = new YuvarlakKartPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(12, 10, 12, 12),
            KartRengi = TemaRenkleri.KartArkaPlan,
            KenarlikRengi = TemaRenkleri.Kenarlik
        };
        _bildirimBos.BackColor = TemaRenkleri.KartArkaPlan;
        bildirimAlani.Controls.Add(_dgvBildirimler);
        bildirimAlani.Controls.Add(_bildirimBos);
        _bildirimBos.BringToFront();
        _bildirimBos.Visible = false;

        var bildirimAltBar = new Panel { Dock = DockStyle.Bottom, Height = 44, BackColor = TemaRenkleri.ArkaPlan, Padding = new Padding(0, 8, 0, 0) };
        _btnOkunduYap.Text = "✔ Tümünü Okundu İşaretle";
        _btnOkunduYap.Size = new Size(200, 34);
        _btnOkunduYap.Location = new Point(0, 6);
        _btnOkunduYap.Click += async (_, _) =>
        {
            if (_oturum.AktifKullanici is null) return;
            await _sosyalServis.BildirimleriOkunduYapAsync(_oturum.AktifKullanici.KullaniciId);
            await YenileAsync();
            ToastBildirim.Goster(this, "Bildirimler", "Tüm bildirimler okundu olarak işaretlendi.");
        };
        bildirimAltBar.Controls.Add(_btnOkunduYap);

        bildirimAlani.Controls.Add(bildirimAltBar);

        tabBildirim.Controls.Add(bildirimAlani);
        Controls.Add(sekmeler);
    }

    public async Task YenileAsync()
    {
        if (_oturum.AktifKullanici is null) return;
        int id = _oturum.AktifKullanici.KullaniciId;

        _favoriler = await _sosyalServis.FavorileriListeleAsync(id);
        _favoriBos.Visible = _favoriler.Count == 0;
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
        _bildirimBos.Visible = bildirimler.Count == 0;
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
