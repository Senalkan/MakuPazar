using MakuPazar.Core.Models;
using MakuPazar.Core.Services;
using MakuPazar.WinForms.UI;

namespace MakuPazar.WinForms.Controls;

/// <summary>Favoriler ve Bildirimler ekranlarını ayrı menü sayfaları olarak ayırır.</summary>
public enum FavoriBildirimBolumu
{
    Favoriler,
    Bildirimler
}

/// <summary>
/// Kullanıcının favori ilanları veya bildirimleri ekranı.
/// Sol menüde ayrı ayrı açılır; bildirimler için tekil ve toplu "Okundu İşaretle" desteği sunar.
/// </summary>
public sealed class FavoriBildirimKontrolu : UserControl
{
    private readonly SiparisVeMesajServisi _sosyalServis;
    private readonly IlanServisi _ilanServisi;
    private readonly KategoriServisi _kategoriServisi;
    private readonly TeklifVeEslesmeServisi _teklifServisi;
    private readonly RaporVeYonetimServisi _raporServisi;
    private readonly OturumBaglami _oturum;
    private readonly FavoriBildirimBolumu _bolum;

    private readonly DataGridView _dgvFavoriler = new();
    private readonly DataGridView _dgvBildirimler = new();
    private readonly Label _lblBildirimOzet = new();
    private readonly ModernButon _btnSeciliOkunduYap = new();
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
    private IReadOnlyList<Bildirim> _bildirimler = Array.Empty<Bildirim>();

    /// <summary>Okundu durumu değiştiğinde sol menü rozetini güncellemek için tetiklenir.</summary>
    public event EventHandler? BildirimlerGuncellendi;

    public FavoriBildirimKontrolu(
        SiparisVeMesajServisi sosyalServis,
        IlanServisi ilanServisi,
        KategoriServisi kategoriServisi,
        TeklifVeEslesmeServisi teklifServisi,
        RaporVeYonetimServisi raporServisi,
        OturumBaglami oturum,
        FavoriBildirimBolumu bolum = FavoriBildirimBolumu.Favoriler)
    {
        _sosyalServis = sosyalServis;
        _ilanServisi = ilanServisi;
        _kategoriServisi = kategoriServisi;
        _teklifServisi = teklifServisi;
        _raporServisi = raporServisi;
        _oturum = oturum;
        _bolum = bolum;

        Dock = DockStyle.Fill;
        BackColor = TemaRenkleri.ArkaPlan;
        Padding = new Padding(22);

        if (_bolum == FavoriBildirimBolumu.Favoriler)
            FavorilerArayuzuOlustur();
        else
            BildirimlerArayuzuOlustur();
    }

    private void FavorilerArayuzuOlustur()
    {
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

        Controls.Add(favoriAlani);
    }

    private void BildirimlerArayuzuOlustur()
    {
        var bildirimAlani = new YuvarlakKartPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(14, 12, 14, 12),
            KartRengi = TemaRenkleri.KartArkaPlan,
            KenarlikRengi = TemaRenkleri.Kenarlik
        };

        _lblBildirimOzet.Text = "Bildirimler yükleniyor...";
        _lblBildirimOzet.Dock = DockStyle.Top;
        _lblBildirimOzet.Height = 36;
        _lblBildirimOzet.BackColor = TemaRenkleri.BilgiSeridiArka;
        _lblBildirimOzet.ForeColor = TemaRenkleri.MetinKoyu;
        _lblBildirimOzet.Font = TemaRenkleri.AltBaslikFont(9.25f);
        _lblBildirimOzet.Padding = new Padding(12, 0, 12, 0);
        _lblBildirimOzet.TextAlign = ContentAlignment.MiddleLeft;

        TabloStili.Uygula(_dgvBildirimler);
        _dgvBildirimler.Dock = DockStyle.Fill;
        _dgvBildirimler.SelectionChanged += (_, _) => BildirimButonlariniGuncelle();
        _dgvBildirimler.CellFormatting += BildirimSatirStiliUygula;
        _dgvBildirimler.DoubleClick += async (_, _) => await SeciliBildirimiOkunduYapAsync();

        var listeAlani = new Panel { Dock = DockStyle.Fill, BackColor = TemaRenkleri.KartArkaPlan };
        _bildirimBos.BackColor = TemaRenkleri.KartArkaPlan;
        listeAlani.Controls.Add(_dgvBildirimler);
        listeAlani.Controls.Add(_bildirimBos);
        _bildirimBos.BringToFront();
        _bildirimBos.Visible = false;

        var bildirimAltBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 48,
            BackColor = TemaRenkleri.KartArkaPlan,
            Padding = new Padding(0, 10, 0, 0),
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false
        };

        _btnSeciliOkunduYap.Text = "✓ Seçiliyi Okundu İşaretle";
        _btnSeciliOkunduYap.Size = new Size(206, 34);
        _btnSeciliOkunduYap.NormalRenk = TemaRenkleri.LacivertKoyu;
        _btnSeciliOkunduYap.HoverRenk = TemaRenkleri.Mor;
        _btnSeciliOkunduYap.Click += async (_, _) => await SeciliBildirimiOkunduYapAsync();

        _btnOkunduYap.Text = "✔ Tümünü Okundu İşaretle";
        _btnOkunduYap.Size = new Size(206, 34);
        _btnOkunduYap.NormalRenk = TemaRenkleri.Mor;
        _btnOkunduYap.HoverRenk = TemaRenkleri.MorHover;
        _btnOkunduYap.Click += async (_, _) => await TumunuOkunduYapAsync();

        bildirimAltBar.Controls.Add(_btnSeciliOkunduYap);
        bildirimAltBar.Controls.Add(_btnOkunduYap);

        bildirimAlani.Controls.Add(listeAlani);
        bildirimAlani.Controls.Add(bildirimAltBar);
        bildirimAlani.Controls.Add(_lblBildirimOzet);

        Controls.Add(bildirimAlani);
    }

    private void BildirimSatirStiliUygula(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || e.RowIndex >= _bildirimler.Count || e.CellStyle is null)
            return;

        var bildirim = _bildirimler[e.RowIndex];
        if (!bildirim.OkunduMu)
        {
            e.CellStyle.BackColor = TemaRenkleri.AcikMor;
            e.CellStyle.ForeColor = TemaRenkleri.MetinKoyu;
            e.CellStyle.Font = TemaRenkleri.AltBaslikFont(9.25f);
        }
    }

    private Bildirim? SeciliBildirim()
    {
        if (_dgvBildirimler.CurrentRow is null) return null;
        int idx = _dgvBildirimler.CurrentRow.Index;
        return idx >= 0 && idx < _bildirimler.Count ? _bildirimler[idx] : null;
    }

    private void BildirimButonlariniGuncelle()
    {
        var secili = SeciliBildirim();
        bool seciliOkunmamis = secili is not null && !secili.OkunduMu;
        bool okunmamisVar = _bildirimler.Any(b => !b.OkunduMu);

        _btnSeciliOkunduYap.Enabled = seciliOkunmamis;
        _btnOkunduYap.Enabled = okunmamisVar;
    }

    private async Task SeciliBildirimiOkunduYapAsync()
    {
        if (_oturum.AktifKullanici is null) return;
        var secili = SeciliBildirim();
        if (secili is null || secili.OkunduMu) return;

        await _sosyalServis.BildirimleriOkunduYapAsync(_oturum.AktifKullanici.KullaniciId, secili.BildirimId);
        await YenileAsync();
        BildirimlerGuncellendi?.Invoke(this, EventArgs.Empty);
        ToastBildirim.Goster(this, "Bildirim", "Seçili bildirim okundu olarak işaretlendi.");
    }

    private async Task TumunuOkunduYapAsync()
    {
        if (_oturum.AktifKullanici is null) return;
        if (!_bildirimler.Any(b => !b.OkunduMu)) return;

        await _sosyalServis.BildirimleriOkunduYapAsync(_oturum.AktifKullanici.KullaniciId);
        await YenileAsync();
        BildirimlerGuncellendi?.Invoke(this, EventArgs.Empty);
        ToastBildirim.Goster(this, "Bildirimler", "Tüm bildirimler okundu olarak işaretlendi.");
    }

    public async Task YenileAsync()
    {
        if (_oturum.AktifKullanici is null) return;
        int id = _oturum.AktifKullanici.KullaniciId;

        if (_bolum == FavoriBildirimBolumu.Favoriler)
        {
            _favoriler = await _sosyalServis.FavorileriListeleAsync(id);
            _favoriBos.Visible = _favoriler.Count == 0;
            if (_favoriler.Count > 0)
                _dgvFavoriler.BringToFront();
            else
                _favoriBos.BringToFront();

            _dgvFavoriler.DataSource = _favoriler.Select(i => new
            {
                Tür = i.IlanTuru,
                Başlık = i.Baslik,
                Kategori = i.KategoriAdi,
                Tutar = $"{i.GosterilenTutar:N2} ₺",
                Satıcı = i.SaticiAdSoyad,
                Durum = i.IlanDurumu
            }).ToList();
            return;
        }

        _bildirimler = await _sosyalServis.BildirimleriGetirAsync(id);
        int okunmamisSayi = _bildirimler.Count(b => !b.OkunduMu);
        _lblBildirimOzet.Text = okunmamisSayi > 0
            ? $"🔔  {okunmamisSayi} okunmamış bildirim (Okundu yapmak için satıra çift tıklayın veya aşağıdan seçin)"
            : "✓  Tüm bildirimler okundu";
        _lblBildirimOzet.ForeColor = okunmamisSayi > 0 ? TemaRenkleri.Mor : TemaRenkleri.Basari;

        _bildirimBos.Visible = _bildirimler.Count == 0;
        if (_bildirimler.Count > 0)
            _dgvBildirimler.BringToFront();
        else
            _bildirimBos.BringToFront();

        _dgvBildirimler.DataSource = _bildirimler.Select(b => new
        {
            Durum = b.OkunduMu ? "✓ Okundu" : "● Yeni",
            Tür = b.BildirimTuru,
            Başlık = b.Baslik,
            Mesaj = b.Mesaj,
            Tarih = b.OlusturmaTarihi.ToString("dd.MM.yyyy HH:mm")
        }).ToList();

        BildirimButonlariniGuncelle();
        BildirimlerGuncellendi?.Invoke(this, EventArgs.Empty);
    }
}
