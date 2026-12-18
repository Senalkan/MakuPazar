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
    private readonly Label _lblKullaniciSayisi = new();
    private readonly Label _lblAktifIlanSayisi = new();
    private readonly Label _lblSiparisSayisi = new();
    private readonly Label _lblIslemHacmi = new();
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
        // Üst özet alanı
        var ozetAlani = new Panel
        {
            Dock = DockStyle.Top,
            Height = 128,
            BackColor = TemaRenkleri.ArkaPlan
        };

        var istatistikGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 1,
            BackColor = Color.Transparent
        };

        for (int i = 0; i < 4; i++)
        {
            istatistikGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
        }

        istatistikGrid.Controls.Add(IstatistikKarti("Toplam Kullanıcı", _lblKullaniciSayisi, NeonCizim.Camgobegi, "👥"), 0, 0);
        istatistikGrid.Controls.Add(IstatistikKarti("Aktif İlan", _lblAktifIlanSayisi, NeonCizim.Mor, "📦"), 1, 0);
        istatistikGrid.Controls.Add(IstatistikKarti("Tamamlanan Sipariş", _lblSiparisSayisi, TemaRenkleri.Basari, "✅"), 2, 0);
        istatistikGrid.Controls.Add(IstatistikKarti("İşlem Hacmi", _lblIslemHacmi, NeonCizim.Pembe, "💰"), 3, 0);

        _lblOzet.Font = TemaRenkleri.GovdeFont(9f);
        _lblOzet.ForeColor = TemaRenkleri.MetinSoluk;
        _lblOzet.Dock = DockStyle.Bottom;
        _lblOzet.Height = 28;
        _lblOzet.TextAlign = ContentAlignment.MiddleLeft;
        _lblOzet.Padding = new Padding(6, 0, 0, 0);

        ozetAlani.Controls.Add(istatistikGrid);
        ozetAlani.Controls.Add(_lblOzet);

        // Sekmeler
        var sekmeler = new SekmeKontrolu { Dock = DockStyle.Fill };
        var tabKat = sekmeler.SekmeEkle("Kategori İstatistikleri");
        var tabMod = sekmeler.SekmeEkle("İlan Moderasyonu");
        tabKat.Padding = new Padding(2);
        tabMod.Padding = new Padding(2);

        // --- KATEGORİLER TABI ---
        TabloStili.Uygula(_dgvKategoriler);
        _dgvKategoriler.Dock = DockStyle.Fill;

        var katBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 54,
            BackColor = TemaRenkleri.ArkaPlan,
            Padding = new Padding(0, 10, 0, 0),
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false
        };

        _txtYeniKategori.PlaceholderText = "Yeni kategori adı...";
        _txtYeniKategori.BackColor = TemaRenkleri.GirdiArkaPlan;
        _txtYeniKategori.ForeColor = TemaRenkleri.MetinKoyu;
        _txtYeniKategori.BorderStyle = BorderStyle.FixedSingle;
        _txtYeniKategori.Font = TemaRenkleri.GovdeFont(10f);
        _txtYeniKategori.Size = new Size(280, 32);

        _btnKategoriEkle.Text = "+ Kategori Ekle";
        _btnKategoriEkle.Size = new Size(150, 36);
        _btnKategoriEkle.Click += async (_, _) => await KategoriEkleAsync();

        katBar.Controls.Add(_txtYeniKategori);
        katBar.Controls.Add(_btnKategoriEkle);

        tabKat.Controls.Add(_dgvKategoriler);
        tabKat.Controls.Add(katBar);

        // --- İLAN MODERASYONU TABI ---
        TabloStili.Uygula(_dgvIlanlar);
        _dgvIlanlar.Dock = DockStyle.Fill;

        var modBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 54,
            BackColor = TemaRenkleri.ArkaPlan,
            Padding = new Padding(0, 10, 0, 0),
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false
        };

        _btnIlanKaldir.Text = "🗑️ Seçili İlanı Kaldır";
        _btnIlanKaldir.Size = new Size(190, 36);
        _btnIlanKaldir.NormalRenk = TemaRenkleri.Hata;
        _btnIlanKaldir.Click += async (_, _) => await IlanKaldirAsync();

        modBar.Controls.Add(_btnIlanKaldir);

        tabMod.Controls.Add(_dgvIlanlar);
        tabMod.Controls.Add(modBar);

        Controls.Add(sekmeler);
        Controls.Add(ozetAlani);
    }

    private static YuvarlakKartPanel IstatistikKarti(string baslik, Label deger, Color vurgu, string ikon)
    {
        var kart = new YuvarlakKartPanel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 10, 0),
            Padding = new Padding(16),
            KartRengi = TemaRenkleri.KartArkaPlan,
            KenarlikRengi = TemaRenkleri.Kenarlik,
            HoverKenarlikRengi = vurgu,
            HoverAktif = true
        };
        kart.Paint += (_, e) =>
        {
            if (kart.Width < 90 || kart.Height < 50) return;
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            var rozet = new Rectangle(kart.Width - 52, 16, 34, 34);
            using var dolgu = new SolidBrush(Color.FromArgb(34, vurgu));
            using var halka = new Pen(Color.FromArgb(110, vurgu), 1.2f);
            e.Graphics.FillEllipse(dolgu, rozet);
            e.Graphics.DrawEllipse(halka, rozet);
            using var fnt = TemaRenkleri.AltBaslikFont(11f);
            using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            using var yazi = new SolidBrush(vurgu);
            e.Graphics.DrawString(ikon, fnt, yazi, rozet, sf);
        };

        deger.Text = "0";
        deger.Font = TemaRenkleri.BaslikFont(19f);
        deger.ForeColor = vurgu;
        deger.BackColor = Color.Transparent;
        deger.Location = new Point(20, 16);
        deger.AutoSize = true;

        var etiket = new Label
        {
            Text = baslik,
            Font = TemaRenkleri.KucukFont(8.75f),
            ForeColor = TemaRenkleri.MetinSoluk,
            BackColor = Color.Transparent,
            Location = new Point(22, 58),
            AutoSize = true
        };

        kart.Controls.Add(deger);
        kart.Controls.Add(etiket);
        return kart;
    }

    public async Task YenileAsync()
    {
        var genel = await _raporServisi.GenelIstatistikleriGetirAsync();

        AnimasyonYardimcisi.SayiGecisi(_lblKullaniciSayisi, genel.ToplamKullanici, v => v.ToString("N0"));
        AnimasyonYardimcisi.SayiGecisi(_lblAktifIlanSayisi, genel.AktifIlanSayisi, v => v.ToString("N0"));
        AnimasyonYardimcisi.SayiGecisi(_lblSiparisSayisi, genel.TamamlananSiparisSayisi, v => v.ToString("N0"));
        AnimasyonYardimcisi.SayiGecisi(_lblIslemHacmi, (double)genel.ToplamIslemHacmi, v => $"{v:N0} ₺");

        _lblOzet.Text =
            $"Satılan ilan: {genel.SatilanIlanSayisi}   |   Ort. fiyat: {genel.OrtalamaSatisFiyati:N0} ₺   |   " +
            $"En düşük: {genel.EnDusukSatisFiyati:N0} ₺   |   En yüksek: {genel.EnYuksekSatisFiyati:N0} ₺";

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