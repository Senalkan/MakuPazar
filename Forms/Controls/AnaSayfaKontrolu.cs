using MakuPazar.Core.Models;
using MakuPazar.Core.Services;
using MakuPazar.WinForms.UI;

namespace MakuPazar.WinForms.Controls;

/// <summary>
/// Ana Sayfa: Arama, 2. el kategorileri, filtreleme, siralama, rastgele/guncel ilan kartlari
/// ve bos durumda "Su an ilan yok" gorunumu.
/// </summary>
public sealed class AnaSayfaKontrolu : UserControl
{
    private readonly IlanServisi _ilanServisi;
    private readonly KategoriServisi _kategoriServisi;
    private readonly TeklifVeEslesmeServisi _teklifServisi;
    private readonly SiparisVeMesajServisi _sosyalServis;
    private readonly RaporVeYonetimServisi _raporServisi;
    private readonly OturumBaglami _oturum;

    private readonly TextBox _txtArama = new();
    private readonly ComboBox _cmbKategori = new();
    private readonly ComboBox _cmbTur = new();
    private readonly ComboBox _cmbDurum = new();
    private readonly ComboBox _cmbSiralama = new();
    private readonly TextBox _txtMinFiyat = new();
    private readonly TextBox _txtMaxFiyat = new();
    private readonly ModernButon _btnAra = new();
    private readonly ModernButon _btnYeniIlan = new();
    private readonly FlowLayoutPanel _ilanAkisi = new();
    private readonly Panel _bosDurumPaneli = new();
    private readonly Label _lblSonucSayisi = new();

    public AnaSayfaKontrolu(
        IlanServisi ilanServisi,
        KategoriServisi kategoriServisi,
        TeklifVeEslesmeServisi teklifServisi,
        SiparisVeMesajServisi sosyalServis,
        RaporVeYonetimServisi raporServisi,
        OturumBaglami oturum)
    {
        _ilanServisi = ilanServisi;
        _kategoriServisi = kategoriServisi;
        _teklifServisi = teklifServisi;
        _sosyalServis = sosyalServis;
        _raporServisi = raporServisi;
        _oturum = oturum;

        Dock = DockStyle.Fill;
        BackColor = TemaRenkleri.ArkaPlan;
        Padding = new Padding(22, 18, 22, 18);

        ArayuzuOlustur();
    }

    private void ArayuzuOlustur()
    {
        // Ust Arama ve Filtre Karti
        var filtreKart = new YuvarlakKartPanel
        {
            Dock = DockStyle.Top,
            Height = 128,
            KartRengi = TemaRenkleri.KartArkaPlan,
            KenarlikRengi = TemaRenkleri.Kenarlik,
            Padding = new Padding(16)
        };

        // 1. Satir: Arama kutusu + Ara + Yeni Ilan
        _txtArama.PlaceholderText = "Ürün, ders kitabı, hesap makinesi veya anahtar kelime ara...";
        _txtArama.BackColor = TemaRenkleri.GirdiArkaPlan;
        _txtArama.ForeColor = TemaRenkleri.MetinKoyu;
        _txtArama.BorderStyle = BorderStyle.FixedSingle;
        _txtArama.Font = TemaRenkleri.GovdeFont(10.5f);
        _txtArama.Location = new Point(16, 16);
        _txtArama.Size = new Size(560, 32);
        _txtArama.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _txtArama.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                await IlanlariYukleAsync();
            }
        };

        _btnAra.Text = "🔍 Ara / Filtrele";
        _btnAra.Size = new Size(146, 34);
        _btnAra.Location = new Point(588, 15);
        _btnAra.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _btnAra.Click += async (_, _) => await IlanlariYukleAsync();

        _btnYeniIlan.Text = "+ İlan Ver";
        _btnYeniIlan.Size = new Size(138, 34);
        _btnYeniIlan.Location = new Point(744, 15);
        _btnYeniIlan.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _btnYeniIlan.NormalRenk = TemaRenkleri.Basari;
        _btnYeniIlan.HoverRenk = Color.FromArgb(5, 150, 105);
        _btnYeniIlan.Click += async (_, _) => await YeniIlanAcAsync();

        // 2. Satir: Kategori, Tur, Durum, Min-Max Fiyat, Siralama
        FiltreCombo(_cmbKategori, 16, 68, 178);
        FiltreCombo(_cmbTur, 204, 68, 126);
        _cmbTur.Items.AddRange(new object[]
        {
            new Secenek("Tüm İlanlar", ""),
            new Secenek("Satılık", IlanTurleri.Satis),
            new Secenek("Aranan / İhtiyaç", IlanTurleri.Ihtiyac)
        });
        _cmbTur.SelectedIndex = 0;

        FiltreCombo(_cmbDurum, 340, 68, 118);
        _cmbDurum.Items.AddRange(new object[]
        {
            new Secenek("Tüm Durumlar", ""),
            new Secenek("Sıfır", UrunDurumlari.Sifir),
            new Secenek("Yeni Gibi", UrunDurumlari.YeniGibi),
            new Secenek("İyi", UrunDurumlari.Iyi),
            new Secenek("Orta", UrunDurumlari.Orta)
        });
        _cmbDurum.SelectedIndex = 0;

        FiyatKutusu(_txtMinFiyat, "Min ₺", 468, 68, 76);
        FiyatKutusu(_txtMaxFiyat, "Max ₺", 552, 68, 76);

        FiltreCombo(_cmbSiralama, 638, 68, 244);
        _cmbSiralama.Items.AddRange(new object[]
        {
            new Secenek("Rastgele / Öne Çıkanlar", IlanSiralamalari.Rastgele),
            new Secenek("En Yeni İlanlar", IlanSiralamalari.EnYeni),
            new Secenek("En Eski İlanlar", IlanSiralamalari.EnEski),
            new Secenek("En Pahalı (Aktif Satış)", IlanSiralamalari.EnPahali),
            new Secenek("En Ucuz (Aktif Satış)", IlanSiralamalari.EnUcuz),
            new Secenek("En Çok Görüntülenen", IlanSiralamalari.EnCokGoruntulenen)
        });
        _cmbSiralama.SelectedIndex = 0;

        _cmbKategori.SelectedIndexChanged += async (_, _) => { if (IsHandleCreated) await IlanlariYukleAsync(); };
        _cmbTur.SelectedIndexChanged += async (_, _) => { if (IsHandleCreated) await IlanlariYukleAsync(); };
        _cmbDurum.SelectedIndexChanged += async (_, _) => { if (IsHandleCreated) await IlanlariYukleAsync(); };
        _cmbSiralama.SelectedIndexChanged += async (_, _) => { if (IsHandleCreated) await IlanlariYukleAsync(); };

        filtreKart.Controls.AddRange(new Control[]
        {
            _txtArama, _btnAra, _btnYeniIlan,
            _cmbKategori, _cmbTur, _cmbDurum, _txtMinFiyat, _txtMaxFiyat, _cmbSiralama
        });

        // Bilgi satiri
        _lblSonucSayisi.Font = TemaRenkleri.KucukFont(9.25f);
        _lblSonucSayisi.ForeColor = TemaRenkleri.MetinSoluk;
        _lblSonucSayisi.Dock = DockStyle.Top;
        _lblSonucSayisi.Height = 28;
        _lblSonucSayisi.TextAlign = ContentAlignment.MiddleLeft;
        _lblSonucSayisi.Padding = new Padding(4, 6, 0, 0);

        // Ilan Akisi ve Bos Durum
        var listeAlani = new CiftTamponluPanel
        {
            Dock = DockStyle.Fill,
            BackColor = TemaRenkleri.ArkaPlan
        };

        _ilanAkisi.Dock = DockStyle.Fill;
        _ilanAkisi.AutoScroll = true;
        _ilanAkisi.WrapContents = true;
        _ilanAkisi.BackColor = TemaRenkleri.ArkaPlan;
        _ilanAkisi.Padding = new Padding(0, 6, 0, 12);

        _bosDurumPaneli.Dock = DockStyle.Fill;
        _bosDurumPaneli.BackColor = TemaRenkleri.ArkaPlan;
        _bosDurumPaneli.Visible = false;

        var bosKart = new YuvarlakKartPanel
        {
            Size = new Size(440, 210),
            KartRengi = TemaRenkleri.KartArkaPlan,
            KenarlikRengi = TemaRenkleri.Kenarlik
        };
        var lblBosBaslik = new Label
        {
            Text = "Şu an ilan yok",
            Font = TemaRenkleri.BaslikFont(16f),
            ForeColor = TemaRenkleri.MetinKoyu,
            AutoSize = true,
            Location = new Point(140, 44)
        };
        var lblBosAlt = new Label
        {
            Text = "Aradığın kriterde veya kampüste henüz yayınlanmış bir ilan bulunmuyor. İlk ilanı sen paylaşabilirsin.",
            Font = TemaRenkleri.GovdeFont(9.5f),
            ForeColor = TemaRenkleri.MetinSoluk,
            Location = new Point(36, 84),
            Size = new Size(368, 46),
            TextAlign = ContentAlignment.TopCenter
        };
        var btnIlkIlan = new ModernButon
        {
            Text = "+ İlk İlanı Oluştur",
            Size = new Size(200, 40),
            Location = new Point(120, 144)
        };
        btnIlkIlan.Click += async (_, _) => await YeniIlanAcAsync();

        bosKart.Controls.AddRange(new Control[] { lblBosBaslik, lblBosAlt, btnIlkIlan });
        _bosDurumPaneli.Controls.Add(bosKart);
        _bosDurumPaneli.Resize += (_, _) =>
        {
            bosKart.Left = Math.Max(0, (_bosDurumPaneli.Width - bosKart.Width) / 2);
            bosKart.Top = Math.Max(20, (_bosDurumPaneli.Height - bosKart.Height) / 2 - 20);
        };

        listeAlani.Controls.Add(_ilanAkisi);
        listeAlani.Controls.Add(_bosDurumPaneli);

        Controls.Add(listeAlani);
        Controls.Add(_lblSonucSayisi);
        Controls.Add(filtreKart);
    }

    private static void FiltreCombo(ComboBox cmb, int x, int y, int genislik)
    {
        cmb.DropDownStyle = ComboBoxStyle.DropDownList;
        cmb.BackColor = TemaRenkleri.GirdiArkaPlan;
        cmb.ForeColor = TemaRenkleri.MetinKoyu;
        cmb.Font = TemaRenkleri.GovdeFont(9.25f);
        cmb.Location = new Point(x, y);
        cmb.Size = new Size(genislik, 30);
    }

    private static void FiyatKutusu(TextBox txt, string placeholder, int x, int y, int genislik)
    {
        txt.PlaceholderText = placeholder;
        txt.BackColor = TemaRenkleri.GirdiArkaPlan;
        txt.ForeColor = TemaRenkleri.MetinKoyu;
        txt.BorderStyle = BorderStyle.FixedSingle;
        txt.Font = TemaRenkleri.GovdeFont(9.25f);
        txt.Location = new Point(x, y);
        txt.Size = new Size(genislik, 28);
    }

    public async Task YenileAsync()
    {
        await KategorileriYukleAsync();
        await IlanlariYukleAsync();
    }

    private async Task KategorileriYukleAsync()
    {
        var seciliDeger = (_cmbKategori.SelectedItem as Secenek)?.Deger ?? "";
        var kategoriler = await _kategoriServisi.AktifKategorileriGetirAsync();

        _cmbKategori.Items.Clear();
        _cmbKategori.Items.Add(new Secenek("Tüm Kategoriler", ""));
        foreach (var k in kategoriler)
            _cmbKategori.Items.Add(new Secenek(k.KategoriAdi, k.KategoriId.ToString()));

        _cmbKategori.SelectedIndex = 0;
        for (int i = 0; i < _cmbKategori.Items.Count; i++)
        {
            if (((Secenek)_cmbKategori.Items[i]!).Deger == seciliDeger)
            {
                _cmbKategori.SelectedIndex = i;
                break;
            }
        }
    }

    public async Task IlanlariYukleAsync()
    {
        int? katId = int.TryParse((_cmbKategori.SelectedItem as Secenek)?.Deger, out int k) ? k : null;
        string? tur = string.IsNullOrEmpty((_cmbTur.SelectedItem as Secenek)?.Deger) ? null : ((Secenek)_cmbTur.SelectedItem!).Deger;
        string? durum = string.IsNullOrEmpty((_cmbDurum.SelectedItem as Secenek)?.Deger) ? null : ((Secenek)_cmbDurum.SelectedItem!).Deger;
        string siralama = (_cmbSiralama.SelectedItem as Secenek)?.Deger ?? IlanSiralamalari.Rastgele;

        decimal? minFiyat = decimal.TryParse(_txtMinFiyat.Text.Replace(',', '.'), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out decimal mn) ? mn : null;
        decimal? maxFiyat = decimal.TryParse(_txtMaxFiyat.Text.Replace(',', '.'), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out decimal mx) ? mx : null;

        var filtre = new IlanFiltreIstegi
        {
            AramaMetni = string.IsNullOrWhiteSpace(_txtArama.Text) ? null : _txtArama.Text.Trim(),
            KategoriId = katId,
            IlanTuru = tur,
            UrunDurumu = durum,
            MinFiyat = minFiyat,
            MaxFiyat = maxFiyat,
            Siralama = siralama,
            AktifKullaniciId = _oturum.AktifKullanici?.KullaniciId
        };

        var ilanlar = await _ilanServisi.FiltreleAsync(filtre);

        _ilanAkisi.SuspendLayout();
        _ilanAkisi.Controls.Clear();

        if (ilanlar.Count == 0)
        {
            _lblSonucSayisi.Text = "0 ilan gösteriliyor";
            _ilanAkisi.Visible = false;
            _bosDurumPaneli.Visible = true;
            _ilanAkisi.ResumeLayout();
            return;
        }

        _bosDurumPaneli.Visible = false;
        _ilanAkisi.Visible = true;
        _lblSonucSayisi.Text = $"{ilanlar.Count} aktif ilan listeleniyor";

        foreach (var ilan in ilanlar)
            _ilanAkisi.Controls.Add(IlanKartiOlustur(ilan));

        _ilanAkisi.ResumeLayout();
    }

    private YuvarlakKartPanel IlanKartiOlustur(Ilan ilan)
    {
        bool satis = ilan.IlanTuru == IlanTurleri.Satis;

        var kart = new YuvarlakKartPanel
        {
            Size = new Size(276, 312),
            Margin = new Padding(0, 0, 14, 14),
            KartRengi = TemaRenkleri.KartArkaPlan,
            KenarlikRengi = TemaRenkleri.Kenarlik,
            HoverAktif = true,
            Cursor = Cursors.Hand,
            Padding = new Padding(12)
        };

        var pic = new PictureBox
        {
            Location = new Point(12, 12),
            Size = new Size(252, 140),
            SizeMode = PictureBoxSizeMode.Zoom,
            BackColor = TemaRenkleri.GirdiArkaPlan,
            Cursor = Cursors.Hand
        };
        if (!string.IsNullOrWhiteSpace(ilan.KapakFotoYolu) && File.Exists(ilan.KapakFotoYolu))
        {
            pic.Image = Image.FromFile(ilan.KapakFotoYolu);
        }
        else
        {
            pic.Paint += (_, e) =>
            {
                using var f = new SolidBrush(TemaRenkleri.MetinSoluk);
                using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                e.Graphics.DrawString(satis ? "ÜRÜN GÖRSELİ" : "İHTİYAÇ İLANI", TemaRenkleri.AltBaslikFont(9f), f, new RectangleF(0, 0, pic.Width, pic.Height), sf);
            };
        }

        var rozet = new Label
        {
            Text = satis ? "SATILIK" : "İHTİYAÇ",
            Font = TemaRenkleri.AltBaslikFont(7.75f),
            ForeColor = Color.White,
            BackColor = satis ? TemaRenkleri.Mor : TemaRenkleri.Uyari,
            AutoSize = true,
            Padding = new Padding(7, 2, 7, 2),
            Location = new Point(12, 162)
        };

        var lblFiyat = new Label
        {
            Text = satis ? $"{ilan.GosterilenTutar:N2} ₺" : $"Bütçe: {ilan.GosterilenTutar:N2} ₺",
            Font = TemaRenkleri.BaslikFont(13f),
            ForeColor = TemaRenkleri.Basari,
            Location = new Point(12, 188),
            AutoSize = true
        };

        var lblBaslik = new Label
        {
            Text = ilan.Baslik,
            Font = TemaRenkleri.AltBaslikFont(10.5f),
            ForeColor = TemaRenkleri.MetinKoyu,
            Location = new Point(12, 218),
            Size = new Size(252, 40),
            AutoEllipsis = true,
            UseMnemonic = false
        };

        var lblAlt = new Label
        {
            Text = $"{ilan.KategoriAdi} • 👁 {ilan.GoruntulenmeSayisi}\n{ilan.SaticiAdSoyad}",
            Font = TemaRenkleri.KucukFont(8.5f),
            ForeColor = TemaRenkleri.MetinSoluk,
            Location = new Point(12, 262),
            Size = new Size(252, 36),
            UseMnemonic = false
        };

        EventHandler acDetay = async (_, _) =>
        {
            using var frm = new IlanDetayForm(ilan.IlanId, _ilanServisi, _kategoriServisi, _teklifServisi, _sosyalServis, _raporServisi, _oturum);
            frm.ShowDialog(this);
            await IlanlariYukleAsync();
        };

        kart.Click += acDetay;
        pic.Click += acDetay;
        lblBaslik.Click += acDetay;
        lblFiyat.Click += acDetay;
        lblAlt.Click += acDetay;

        kart.Controls.AddRange(new Control[] { pic, rozet, lblFiyat, lblBaslik, lblAlt });
        return kart;
    }

    private async Task YeniIlanAcAsync()
    {
        if (_oturum.AktifKullanici is null) return;
        using var frm = new IlanDuzenleForm(_ilanServisi, _kategoriServisi, _oturum.AktifKullanici.KullaniciId);
        if (frm.ShowDialog(this) == DialogResult.OK)
        {
            ToastBildirim.Goster(this, "İlan Yayınlandı", "Yeni ilanınız pazarda listelendi.");
            await IlanlariYukleAsync();
        }
    }

    private sealed record Secenek(string Etiket, string Deger)
    {
        public override string ToString() => Etiket;
    }
}
