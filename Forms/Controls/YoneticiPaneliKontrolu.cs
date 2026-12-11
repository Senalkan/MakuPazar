using MakuPazar.Core.Models;
using MakuPazar.Core.Services;
using MakuPazar.WinForms.UI;

namespace MakuPazar.WinForms.Controls;

/// <summary>
/// Yonetici Paneli: Uygunsuz ilan yonetimi, kategori ekleme ve satis/ilan istatistikleri.
/// </summary>
public sealed class YoneticiPaneliKontrolu : UserControl
{
    private readonly RaporVeYonetimServisi _raporServisi;
    private readonly IlanServisi _ilanServisi;
    private readonly OturumBaglami _oturum;

    private readonly Label _lblOzet = new();
    private readonly DataGridView _dgvKategoriler = new();
    private readonly DataGridView _dgvIlanlar = new();
    private readonly ModernButon _btnIlanKaldir = new();
    private readonly ModernButon _btnKategoriEkle = new();
    private readonly TextBox _txtYeniKategori = new();

    private IReadOnlyList<YoneticiIlanOzeti> _ilanlar = Array.Empty<YoneticiIlanOzeti>();

    public YoneticiPaneliKontrolu(
        RaporVeYonetimServisi raporServisi,
        IlanServisi ilanServisi,
        OturumBaglami oturum)
    {
        _raporServisi = raporServisi;
        _ilanServisi = ilanServisi;
        _oturum = oturum;

        Dock = DockStyle.Fill;
        BackColor = TemaRenkleri.ArkaPlan;
        Padding = new Padding(22);

        ArayuzuOlustur();
    }

    private void ArayuzuOlustur()
    {
        var ozetKart = new YuvarlakKartPanel
        {
            Dock = DockStyle.Top,
            Height = 82,
            KartRengi = TemaRenkleri.KartArkaPlan,
            KenarlikRengi = TemaRenkleri.Kenarlik
        };
        _lblOzet.Font = TemaRenkleri.AltBaslikFont(10f);
        _lblOzet.ForeColor = TemaRenkleri.MetinKoyu;
        _lblOzet.Location = new Point(20, 26);
        _lblOzet.AutoSize = true;
        ozetKart.Controls.Add(_lblOzet);

        var sekmeler = new TabControl { Dock = DockStyle.Fill, Font = TemaRenkleri.AltBaslikFont(9.5f) };
        KoyuSekmeStili.Uygula(sekmeler);
        var tabKat = new TabPage("Kategori İstatistikleri") { BackColor = TemaRenkleri.ArkaPlan, Padding = new Padding(10) };
        var tabMod = new TabPage("İlan Moderasyonu") { BackColor = TemaRenkleri.ArkaPlan, Padding = new Padding(10) };

        TabloStili.Uygula(_dgvKategoriler);
        _dgvKategoriler.Dock = DockStyle.Fill;

        var katBar = new Panel { Dock = DockStyle.Bottom, Height = 54, BackColor = TemaRenkleri.ArkaPlan, Padding = new Padding(0, 10, 0, 0) };
        _txtYeniKategori.PlaceholderText = "Yeni kategori adı...";
        _txtYeniKategori.BackColor = TemaRenkleri.GirdiArkaPlan;
        _txtYeniKategori.ForeColor = TemaRenkleri.MetinKoyu;
        _txtYeniKategori.BorderStyle = BorderStyle.FixedSingle;
        _txtYeniKategori.Font = TemaRenkleri.GovdeFont(10f);
        _txtYeniKategori.Location = new Point(0, 12);
        _txtYeniKategori.Size = new Size(280, 32);

        _btnKategoriEkle.Text = "+ Kategori Ekle";
        _btnKategoriEkle.Size = new Size(150, 36);
        _btnKategoriEkle.Location = new Point(292, 10);
        _btnKategoriEkle.Click += async (_, _) => await KategoriEkleAsync();
        katBar.Controls.AddRange(new Control[] { _txtYeniKategori, _btnKategoriEkle });

        tabKat.Controls.Add(_dgvKategoriler);
        tabKat.Controls.Add(katBar);

        TabloStili.Uygula(_dgvIlanlar);
        _dgvIlanlar.Dock = DockStyle.Fill;
        var modBar = new Panel { Dock = DockStyle.Bottom, Height = 54, BackColor = TemaRenkleri.ArkaPlan, Padding = new Padding(0, 10, 0, 0) };
        _btnIlanKaldir.Text = "🗑️ Seçili İlanı Kaldır";
        _btnIlanKaldir.Size = new Size(190, 36);
        _btnIlanKaldir.Location = new Point(0, 10);
        _btnIlanKaldir.NormalRenk = TemaRenkleri.Hata;
        _btnIlanKaldir.Click += async (_, _) => await IlanKaldirAsync();
        modBar.Controls.Add(_btnIlanKaldir);

        tabMod.Controls.Add(_dgvIlanlar);
        tabMod.Controls.Add(modBar);

        sekmeler.TabPages.AddRange(new[] { tabKat, tabMod });

        Controls.Add(sekmeler);
        Controls.Add(ozetKart);
    }

    public async Task YenileAsync()
    {
        var genel = await _raporServisi.GenelIstatistikleriGetirAsync();
        _lblOzet.Text =
            $"Kullanıcı: {genel.ToplamKullanici}   |   Aktif İlan: {genel.AktifIlanSayisi}   |   " +
            $"Satılan: {genel.SatilanIlanSayisi}   |   Tamamlanan Sipariş: {genel.TamamlananSiparisSayisi} ({genel.ToplamIslemHacmi:N0} ₺)   |   " +
            $"Ort. Fiyat: {genel.OrtalamaSatisFiyati:N0} ₺ (Min: {genel.EnDusukSatisFiyati:N0} ₺ / Max: {genel.EnYuksekSatisFiyati:N0} ₺)";

        var katStats = await _raporServisi.KategoriBazliIstatistikleriGetirAsync();
        _dgvKategoriler.DataSource = katStats.Select(k => new
        {
            Kategori = k.KategoriAdi,
            Toplam = k.ToplamIlanSayisi,
            AktifSatış = k.AktifSatisSayisi,
            Aktifİhtiyaç = k.AktifIhtiyacSayisi,
            OrtalamaFiyat = $"{k.OrtalamaSatisFiyati:N2} ₺",
            EnDüşük = $"{k.EnDusukSatisFiyati:N2} ₺",
            EnYüksek = $"{k.EnYuksekSatisFiyati:N2} ₺"
        }).ToList();

        _ilanlar = await _raporServisi.TumIlanlariGetirAsync();
        _dgvIlanlar.DataSource = _ilanlar.Select(i => new
        {
            ID = i.IlanId,
            Tür = i.IlanTuru,
            Başlık = i.Baslik,
            Kategori = i.KategoriAdi,
            Tutar = $"{i.Tutar:N2} ₺",
            Durum = i.IlanDurumu,
            Satıcı = i.SaticiAdSoyad,
            Tarih = i.OlusturmaTarihi.ToString("dd.MM.yyyy")
        }).ToList();
    }

    private async Task KategoriEkleAsync()
    {
        if (_oturum.AktifKullanici is null || string.IsNullOrWhiteSpace(_txtYeniKategori.Text)) return;
        var sonuc = await _raporServisi.KategoriEkleAsync(_oturum.AktifKullanici.Rol, _txtYeniKategori.Text, null);
        ToastBildirim.Goster(this, sonuc.Basarili ? "Kategori Eklendi" : "Hata", sonuc.Mesaj, sonuc.Basarili);
        if (sonuc.Basarili)
        {
            _txtYeniKategori.Clear();
            await YenileAsync();
        }
    }

    private async Task IlanKaldirAsync()
    {
        if (_oturum.AktifKullanici is null || _dgvIlanlar.CurrentRow is null) return;
        int idx = _dgvIlanlar.CurrentRow.Index;
        if (idx < 0 || idx >= _ilanlar.Count) return;

        var sonuc = await _ilanServisi.IlanSilAsync(_ilanlar[idx].IlanId, _oturum.AktifKullanici.KullaniciId, _oturum.AktifKullanici.Rol);
        ToastBildirim.Goster(this, sonuc.Basarili ? "Kaldırıldı" : "Hata", sonuc.Mesaj, sonuc.Basarili);
        await YenileAsync();
    }
}
