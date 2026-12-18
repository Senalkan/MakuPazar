using System.Drawing.Drawing2D;
using MakuPazar.Core.Models;
using MakuPazar.Core.Services;
using MakuPazar.WinForms.UI;

namespace MakuPazar.WinForms.Controls;

/// <summary>
/// Ana Sayfa: Arama, filtreleme, ilan kartları ve boş durum.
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
    private readonly CiftTamponluPanel _heroBanner = new();
    private readonly FlowLayoutPanel _hizliFiltreBar = new();
    private readonly List<Button> _chipButonlari = new();
    private readonly Panel _bosDurumPaneli = new();
    private readonly Label _lblSonucSayisi = new();
    private Button? _aktifChip;
    private bool _chipFiltreUygulaniyor;
    private int _heroSatisSayisi;
    private int _heroIhtiyacSayisi;
    private int _heroYeniSayisi;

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
        // ========== ÜST KART: Arama + Filtreler (duyarlı tablo düzeni) ==========
        var filtreKart = new YuvarlakKartPanel
        {
            Dock = DockStyle.Top,
            Height = 132,
            KartRengi = TemaRenkleri.KartArkaPlan,
            KenarlikRengi = TemaRenkleri.Kenarlik,
            Padding = new Padding(16, 14, 16, 12)
        };

        var filtreDuzen = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.Transparent,
            ColumnCount = 5,
            RowCount = 4,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        filtreDuzen.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 26f)); // Kategori
        filtreDuzen.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 15f)); // İlan türü
        filtreDuzen.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 15f)); // Ürün durumu
        filtreDuzen.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20f)); // Fiyat aralığı
        filtreDuzen.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 24f)); // Sıralama
        filtreDuzen.RowStyles.Add(new RowStyle(SizeType.Absolute, 36f));
        filtreDuzen.RowStyles.Add(new RowStyle(SizeType.Absolute, 10f));
        filtreDuzen.RowStyles.Add(new RowStyle(SizeType.Absolute, 20f));
        filtreDuzen.RowStyles.Add(new RowStyle(SizeType.Absolute, 32f));

        // --- SATIR 1: Arama kutusu (3 kolon) + Ara + İlan Ver ---
        _txtArama.PlaceholderText = "Ürün, ders kitabı, hesap makinesi veya anahtar kelime ara...";
        _txtArama.BackColor = TemaRenkleri.GirdiArkaPlan;
        _txtArama.ForeColor = TemaRenkleri.MetinKoyu;
        _txtArama.BorderStyle = BorderStyle.FixedSingle;
        _txtArama.Font = TemaRenkleri.GovdeFont(10.5f);
        _txtArama.Dock = DockStyle.Fill;
        _txtArama.Margin = new Padding(0, 0, 10, 0);
        _txtArama.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                await IlanlariYukleAsync();
            }
        };

        _btnAra.Text = "🔍 Ara / Filtrele";
        _btnAra.Dock = DockStyle.Fill;
        _btnAra.Margin = new Padding(0, 0, 10, 0);
        _btnAra.Click += async (_, _) => await IlanlariYukleAsync();

        _btnYeniIlan.Text = "+ İlan Ver";
        _btnYeniIlan.Dock = DockStyle.Fill;
        _btnYeniIlan.Margin = Padding.Empty;
        _btnYeniIlan.NormalRenk = TemaRenkleri.Basari;
        _btnYeniIlan.HoverRenk = Color.FromArgb(5, 150, 105);
        _btnYeniIlan.Click += async (_, _) => await YeniIlanAcAsync();

        filtreDuzen.Controls.Add(_txtArama, 0, 0);
        filtreDuzen.SetColumnSpan(_txtArama, 3);
        filtreDuzen.Controls.Add(_btnAra, 3, 0);
        filtreDuzen.Controls.Add(_btnYeniIlan, 4, 0);

        // --- SATIR 2: Filtre etiketleri ---
        filtreDuzen.Controls.Add(FiltreEtiketi("Kategori"), 0, 2);
        filtreDuzen.Controls.Add(FiltreEtiketi("İlan Türü"), 1, 2);
        filtreDuzen.Controls.Add(FiltreEtiketi("Ürün Durumu"), 2, 2);
        filtreDuzen.Controls.Add(FiltreEtiketi("Fiyat (Min - Max)"), 3, 2);
        filtreDuzen.Controls.Add(FiltreEtiketi("Sıralama"), 4, 2);

        // --- SATIR 3: Filtre alanları ---
        FiltreCombo(_cmbKategori, new Padding(0, 0, 10, 0));
        _cmbKategori.Items.AddRange(new object[]
        {
            new Secenek("Tüm Kategoriler", ""),
            new Secenek("Elektronik", "1"),
            new Secenek("Edebiyat", "2"),
            new Secenek("Müzik", "3"),
            new Secenek("Spor", "4"),
            new Secenek("Giyim", "5"),
            new Secenek("Kitap", "6"),
            new Secenek("Mobilya", "7"),
            new Secenek("Diğer", "8")
        });
        _cmbKategori.SelectedIndex = 0;
        filtreDuzen.Controls.Add(_cmbKategori, 0, 3);

        FiltreCombo(_cmbTur, new Padding(0, 0, 10, 0));
        _cmbTur.Items.AddRange(new object[]
        {
            new Secenek("Tüm İlanlar", ""),
            new Secenek("Satılık", IlanTurleri.Satis),
            new Secenek("Aranan / İhtiyaç", IlanTurleri.Ihtiyac)
        });
        _cmbTur.SelectedIndex = 0;
        filtreDuzen.Controls.Add(_cmbTur, 1, 3);

        FiltreCombo(_cmbDurum, new Padding(0, 0, 10, 0));
        _cmbDurum.Items.AddRange(new object[]
        {
            new Secenek("Tüm Durumlar", ""),
            new Secenek("Sıfır", UrunDurumlari.Sifir),
            new Secenek("Yeni Gibi", UrunDurumlari.YeniGibi),
            new Secenek("İyi", UrunDurumlari.Iyi),
            new Secenek("Orta", UrunDurumlari.Orta)
        });
        _cmbDurum.SelectedIndex = 0;
        filtreDuzen.Controls.Add(_cmbDurum, 2, 3);

        var fiyatAlani = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.Transparent,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0, 0, 10, 0),
            Padding = Padding.Empty
        };
        fiyatAlani.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        fiyatAlani.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        fiyatAlani.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        FiyatKutusu(_txtMinFiyat, "Min ₺", new Padding(0, 0, 6, 0));
        FiyatKutusu(_txtMaxFiyat, "Max ₺", Padding.Empty);
        fiyatAlani.Controls.Add(_txtMinFiyat, 0, 0);
        fiyatAlani.Controls.Add(_txtMaxFiyat, 1, 0);
        filtreDuzen.Controls.Add(fiyatAlani, 3, 3);

        FiltreCombo(_cmbSiralama, Padding.Empty);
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
        filtreDuzen.Controls.Add(_cmbSiralama, 4, 3);

        _cmbKategori.SelectedIndexChanged += async (_, _) => { if (IsHandleCreated && !_chipFiltreUygulaniyor) await IlanlariYukleAsync(); };
        _cmbTur.SelectedIndexChanged += async (_, _) => { if (IsHandleCreated && !_chipFiltreUygulaniyor) await IlanlariYukleAsync(); };
        _cmbDurum.SelectedIndexChanged += async (_, _) => { if (IsHandleCreated) await IlanlariYukleAsync(); };
        _cmbSiralama.SelectedIndexChanged += async (_, _) => { if (IsHandleCreated) await IlanlariYukleAsync(); };

        filtreKart.Controls.Add(filtreDuzen);

        // ========== BİLGİ SATIRI ==========
        _lblSonucSayisi.Dock = DockStyle.Top;
        _lblSonucSayisi.Height = 28;
        _lblSonucSayisi.Font = TemaRenkleri.KucukFont(9.25f);
        _lblSonucSayisi.ForeColor = TemaRenkleri.MetinSoluk;
        _lblSonucSayisi.TextAlign = ContentAlignment.MiddleLeft;
        _lblSonucSayisi.Padding = new Padding(4, 6, 0, 0);

        // ========== İLAN AKIŞI VE BOŞ DURUM ==========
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
            Size = new Size(480, 350),
            KartRengi = TemaRenkleri.KartArkaPlan,
            KenarlikRengi = TemaRenkleri.Kenarlik
        };

        var neonBosDurum = new NeonBosDurum
        {
            Simge = BosDurumSimgesi.Ara,
            Location = new Point(40, 20),
            Size = new Size(400, 180),
            BackColor = TemaRenkleri.KartArkaPlan
        };

        var lblBosBaslik = new Label
        {
            Text = "Şu an ilan yok",
            Font = TemaRenkleri.BaslikFont(18f),
            ForeColor = TemaRenkleri.MetinKoyu,
            BackColor = Color.Transparent,
            Location = new Point(0, 200),
            Size = new Size(480, 36),
            TextAlign = ContentAlignment.MiddleCenter
        };
        var lblBosAlt = new Label
        {
            Text = "Aradığın kriterde veya kampüste henüz yayınlanmış bir ilan bulunmuyor.\nİlk ilanı sen paylaşabilirsin.",
            Font = TemaRenkleri.GovdeFont(10f),
            ForeColor = TemaRenkleri.MetinSoluk,
            BackColor = Color.Transparent,
            Location = new Point(40, 240),
            Size = new Size(400, 50),
            TextAlign = ContentAlignment.TopCenter
        };
        var btnIlkIlan = new ModernButon
        {
            Text = "+ İlk İlanı Oluştur",
            Size = new Size(220, 44),
            Location = new Point(130, 300)
        };
        btnIlkIlan.Click += async (_, _) => await YeniIlanAcAsync();

        bosKart.Controls.AddRange(new Control[] { neonBosDurum, lblBosBaslik, lblBosAlt, btnIlkIlan });
        _bosDurumPaneli.Controls.Add(bosKart);
        _bosDurumPaneli.Resize += (_, _) =>
        {
            bosKart.Left = Math.Max(0, (_bosDurumPaneli.Width - bosKart.Width) / 2);
            bosKart.Top = Math.Max(20, (_bosDurumPaneli.Height - bosKart.Height) / 2 - 20);
        };

        listeAlani.Controls.Add(_ilanAkisi);
        listeAlani.Controls.Add(_bosDurumPaneli);

        // ========== HERO BANNER: Hoş geldin + canlı pazar özeti ==========
        _heroBanner.Dock = DockStyle.Fill;
        _heroBanner.Margin = new Padding(0, 0, 0, 10);
        _heroBanner.BackColor = Color.Transparent;
        _heroBanner.Resize += (_, _) => _heroBanner.Invalidate();
        _heroBanner.Paint += (_, e) =>
        {
            if (_heroBanner.Width < 20 || _heroBanner.Height < 20) return;

            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            var alan = new Rectangle(0, 0, _heroBanner.Width - 1, _heroBanner.Height - 1);
            using var yol = YuvarlakKartPanel.YuvarlakDikdortgenYolu(alan, 16);

            using (var gecis = new LinearGradientBrush(alan, TemaRenkleri.RayUstRenk, TemaRenkleri.Mor, LinearGradientMode.Horizontal))
            {
                g.FillPath(gecis, yol);
            }

            using (var eskiClip = g.Clip)
            {
                g.SetClip(yol);
                using var isiltiFirca = new SolidBrush(Color.FromArgb(65, TemaRenkleri.VurguIkincil));
                g.FillEllipse(isiltiFirca, _heroBanner.Width - 190, -45, 220, 220);
                g.Clip = eskiClip;
            }

            using (var kenar = new Pen(Color.FromArgb(65, Color.White), 1f))
            {
                g.DrawPath(kenar, yol);
            }

            string adSoyad = _oturum.AktifKullanici?.AdSoyad ?? "Öğrenci";
            using (var baslikFirca = new SolidBrush(Color.White))
            {
                g.DrawString(
                    $"👋 Hoş geldin, {adSoyad}!",
                    TemaRenkleri.BaslikFont(13.5f),
                    baslikFirca,
                    new PointF(20, 15));
            }

            using (var altFirca = new SolidBrush(Color.FromArgb(220, 241, 245, 249)))
            {
                g.DrawString(
                    "MAKÜ Kampüs İkinci El & İhtiyaç Pazarı  •  Güvenli elden teslim alışveriş",
                    TemaRenkleri.KucukFont(9f),
                    altFirca,
                    new PointF(22, 46));
            }

            if (_heroBanner.Width > 620)
            {
                string[] haplar =
                {
                    $"🛍 {_heroSatisSayisi} Satılık",
                    $"🔎 {_heroIhtiyacSayisi} İhtiyaç",
                    $"✨ {_heroYeniSayisi} Yeni"
                };

                var hapFont = TemaRenkleri.AltBaslikFont(8.75f);
                using var sfMerkez = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                using var hapArka = new SolidBrush(Color.FromArgb(46, 255, 255, 255));
                using var hapKenar = new Pen(Color.FromArgb(90, 255, 255, 255), 1f);
                using var hapYazi = new SolidBrush(Color.White);

                int sagX = _heroBanner.Width - 18;
                int hapYukseklik = 30;
                int hapY = (_heroBanner.Height - hapYukseklik) / 2;

                for (int i = haplar.Length - 1; i >= 0; i--)
                {
                    var yaziBoyut = g.MeasureString(haplar[i], hapFont);
                    int hapGenislik = (int)Math.Ceiling(yaziBoyut.Width) + 22;
                    sagX -= hapGenislik;

                    var hapRect = new Rectangle(sagX, hapY, hapGenislik, hapYukseklik);
                    using var hapYol = YuvarlakKartPanel.YuvarlakDikdortgenYolu(hapRect, 12);
                    g.FillPath(hapArka, hapYol);
                    g.DrawPath(hapKenar, hapYol);
                    g.DrawString(haplar[i], hapFont, hapYazi, hapRect, sfMerkez);

                    sagX -= 8;
                }
            }
        };

        // ========== HIZLI FİLTRE ÇİPLERİ ==========
        _hizliFiltreBar.Dock = DockStyle.Fill;
        _hizliFiltreBar.BackColor = Color.Transparent;
        _hizliFiltreBar.FlowDirection = FlowDirection.LeftToRight;
        _hizliFiltreBar.WrapContents = false;
        _hizliFiltreBar.AutoScroll = false;
        _hizliFiltreBar.Margin = new Padding(0, 0, 0, 6);
        _hizliFiltreBar.Padding = new Padding(0, 2, 0, 2);

        HizliFiltreChipEkle("🔥 Tümü", null, null, varsayilanSecili: true);
        HizliFiltreChipEkle("🛍 Satılık", IlanTurleri.Satis, null);
        HizliFiltreChipEkle("🔎 İhtiyaç", IlanTurleri.Ihtiyac, null);
        HizliFiltreChipEkle("💻 Bilgisayar & Tablet", null, "Bilgisayar");
        HizliFiltreChipEkle("📚 Ders Kitapları", null, "Kitap");
        HizliFiltreChipEkle("🎧 Elektronik", null, "Elektronik");
        HizliFiltreChipEkle("🏠 Ev & Yaşam", null, "Ev");
        HizliFiltreChipEkle("🚲 Bisiklet & Ulaşım", null, "Bisiklet");
        HizliFiltreChipEkle("🎮 Oyun & Konsol", null, "Oyun");

        // Sıralama: hero banner → filtre kartı → hızlı çip barı → bilgi satırı → liste alanı
        var kok = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.Transparent,
            ColumnCount = 1,
            RowCount = 5,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        kok.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        kok.RowStyles.Add(new RowStyle(SizeType.Absolute, 86f));
        kok.RowStyles.Add(new RowStyle(SizeType.Absolute, 140f));
        kok.RowStyles.Add(new RowStyle(SizeType.Absolute, 40f));
        kok.RowStyles.Add(new RowStyle(SizeType.Absolute, 26f));
        kok.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        filtreKart.Dock = DockStyle.Fill;
        filtreKart.Margin = new Padding(0, 0, 0, 6);

        _lblSonucSayisi.Dock = DockStyle.Fill;
        _lblSonucSayisi.Padding = new Padding(4, 0, 0, 0);
        _lblSonucSayisi.Margin = Padding.Empty;

        listeAlani.Dock = DockStyle.Fill;
        listeAlani.Margin = Padding.Empty;

        kok.Controls.Add(_heroBanner, 0, 0);
        kok.Controls.Add(filtreKart, 0, 1);
        kok.Controls.Add(_hizliFiltreBar, 0, 2);
        kok.Controls.Add(_lblSonucSayisi, 0, 3);
        kok.Controls.Add(listeAlani, 0, 4);

        Controls.Add(kok);
    }

    private void HizliFiltreChipEkle(string etiket, string? ilanTuru, string? kategoriAnahtar, bool varsayilanSecili = false)
    {
        var chip = new Button
        {
            Text = etiket,
            UseMnemonic = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            MinimumSize = new Size(0, 30),
            MaximumSize = new Size(220, 30),
            Padding = new Padding(10, 0, 10, 0),
            Margin = new Padding(0, 2, 8, 2),
            FlatStyle = FlatStyle.Flat,
            Font = TemaRenkleri.AltBaslikFont(8.5f),
            BackColor = varsayilanSecili ? TemaRenkleri.Mor : TemaRenkleri.KartArkaPlan,
            ForeColor = varsayilanSecili ? Color.White : TemaRenkleri.MetinKoyu,
            Cursor = Cursors.Hand
        };
        chip.FlatAppearance.BorderSize = 1;
        chip.FlatAppearance.BorderColor = varsayilanSecili ? TemaRenkleri.Mor : TemaRenkleri.Kenarlik;
        chip.Resize += (_, _) =>
        {
            if (chip.Width > 8 && chip.Height > 8)
            {
                using var yol = YuvarlakKartPanel.YuvarlakDikdortgenYolu(new Rectangle(0, 0, chip.Width, chip.Height), 15);
                var eski = chip.Region;
                chip.Region = new Region(yol);
                eski?.Dispose();
            }
        };

        chip.Click += async (_, _) =>
        {
            ChipSeciminiUygula(chip);
            _chipFiltreUygulaniyor = true;
            try
            {
                // Tür seçimi
                if (string.IsNullOrEmpty(ilanTuru))
                {
                    _cmbTur.SelectedIndex = 0;
                }
                else
                {
                    for (int i = 0; i < _cmbTur.Items.Count; i++)
                    {
                        if ((_cmbTur.Items[i] as Secenek)?.Deger == ilanTuru)
                        {
                            _cmbTur.SelectedIndex = i;
                            break;
                        }
                    }
                }

                // Kategori seçimi
                if (string.IsNullOrEmpty(kategoriAnahtar))
                {
                    _cmbKategori.SelectedIndex = 0;
                }
                else
                {
                    int bulunanIdx = 0;
                    for (int i = 1; i < _cmbKategori.Items.Count; i++)
                    {
                        var secenek = _cmbKategori.Items[i] as Secenek;
                        if (secenek is not null && secenek.Etiket.Contains(kategoriAnahtar, StringComparison.OrdinalIgnoreCase))
                        {
                            bulunanIdx = i;
                            break;
                        }
                    }
                    _cmbKategori.SelectedIndex = bulunanIdx;
                }
            }
            finally
            {
                _chipFiltreUygulaniyor = false;
            }

            await IlanlariYukleAsync();
        };

        if (varsayilanSecili)
            _aktifChip = chip;

        _chipButonlari.Add(chip);
        _hizliFiltreBar.Controls.Add(chip);
    }

    private void ChipSeciminiUygula(Button secilen)
    {
        _aktifChip = secilen;
        foreach (var btn in _chipButonlari)
        {
            bool aktif = btn == _aktifChip;
            btn.BackColor = aktif ? TemaRenkleri.Mor : TemaRenkleri.KartArkaPlan;
            btn.ForeColor = aktif ? Color.White : TemaRenkleri.MetinKoyu;
            btn.FlatAppearance.BorderColor = aktif ? TemaRenkleri.Mor : TemaRenkleri.Kenarlik;
            btn.Invalidate();
        }
    }

    private static Label FiltreEtiketi(string metin) => new()
    {
        Text = metin,
        Dock = DockStyle.Fill,
        AutoSize = false,
        TextAlign = ContentAlignment.BottomLeft,
        Font = TemaRenkleri.AltBaslikFont(8.5f),
        ForeColor = TemaRenkleri.MetinSoluk,
        Margin = new Padding(0, 0, 10, 0)
    };

    private static void FiltreCombo(ComboBox cmb, Padding kenarBosluk)
    {
        cmb.DropDownStyle = ComboBoxStyle.DropDownList;
        cmb.FlatStyle = FlatStyle.Flat;
        cmb.BackColor = TemaRenkleri.GirdiArkaPlan;
        cmb.ForeColor = TemaRenkleri.MetinKoyu;
        cmb.Font = TemaRenkleri.GovdeFont(9.25f);
        cmb.Dock = DockStyle.Fill;
        cmb.Margin = kenarBosluk;
        cmb.DrawMode = DrawMode.OwnerDrawFixed;
        cmb.DrawItem += FiltreCombo_DrawItem;
    }

    private static void FiltreCombo_DrawItem(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0) return;
        if (sender is not ComboBox cmb) return;

        string metin = cmb.Items[e.Index]?.ToString() ?? string.Empty;
        bool secili = (e.State & DrawItemState.Selected) != 0 || e.Index == cmb.SelectedIndex;

        Color arka = secili ? TemaRenkleri.AcikMor : TemaRenkleri.GirdiArkaPlan;
        Color yaziRengi = TemaRenkleri.MetinKoyu;

        using (var arkaFirca = new SolidBrush(arka))
            e.Graphics.FillRectangle(arkaFirca, e.Bounds);

        using (var metinFirca = new SolidBrush(yaziRengi))
            e.Graphics.DrawString(metin, cmb.Font, metinFirca, e.Bounds.Left + 8, e.Bounds.Top + 2);

        using var divider = new Pen(TemaRenkleri.Kenarlik, 1f);
        e.Graphics.DrawLine(divider, e.Bounds.X, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
    }

    private static void FiyatKutusu(TextBox txt, string placeholder, Padding kenarBosluk)
    {
        txt.PlaceholderText = placeholder;
        txt.BackColor = TemaRenkleri.GirdiArkaPlan;
        txt.ForeColor = TemaRenkleri.MetinKoyu;
        txt.BorderStyle = BorderStyle.FixedSingle;
        txt.Font = TemaRenkleri.GovdeFont(9.25f);
        txt.Dock = DockStyle.Fill;
        txt.Margin = kenarBosluk;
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
            _heroSatisSayisi = 0;
            _heroIhtiyacSayisi = 0;
            _heroYeniSayisi = 0;
            _heroBanner.Invalidate();
            _lblSonucSayisi.Text = "0 ilan gösteriliyor";
            _ilanAkisi.Visible = false;
            _bosDurumPaneli.Visible = true;
            _ilanAkisi.ResumeLayout();
            return;
        }

        _bosDurumPaneli.Visible = false;
        _ilanAkisi.Visible = true;
        int satisSayisi = ilanlar.Count(x => x.IlanTuru == IlanTurleri.Satis);
        int ihtiyacSayisi = ilanlar.Count - satisSayisi;
        _heroSatisSayisi = satisSayisi;
        _heroIhtiyacSayisi = ihtiyacSayisi;
        _heroYeniSayisi = ilanlar.Count(x => (DateTime.Now - x.OlusturmaTarihi).TotalDays <= 3);
        _heroBanner.Invalidate();
        _lblSonucSayisi.Text = $"✦ {ilanlar.Count} aktif ilan listeleniyor   •   🛍 {satisSayisi} Satılık   •   🔎 {ihtiyacSayisi} İhtiyaç";

        foreach (var ilan in ilanlar)
            _ilanAkisi.Controls.Add(IlanKartiOlustur(ilan));

        _ilanAkisi.ResumeLayout();
    }

    private YuvarlakKartPanel IlanKartiOlustur(Ilan ilan)
    {
        bool satis = ilan.IlanTuru == IlanTurleri.Satis;

        var kart = new YuvarlakKartPanel
        {
            Size = new Size(280, 320),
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
            Size = new Size(256, 150),
            SizeMode = PictureBoxSizeMode.Zoom,
            BackColor = TemaRenkleri.GirdiArkaPlan,
            Cursor = Cursors.Hand
        };
        var kapakFoto = GorselYukleyici.Yukle(ilan.KapakFotoYolu, out _);
        if (kapakFoto is not null)
        {
            pic.Image = kapakFoto;
            pic.Disposed += (_, _) => pic.Image?.Dispose();
        }
        else
        {
            pic.Paint += (_, e) =>
            {
                if (pic.Width < 10 || pic.Height < 10) return;
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                var r = new Rectangle(0, 0, pic.Width, pic.Height);

                using (var gecis = new LinearGradientBrush(
                    r,
                    Color.FromArgb(38, TemaRenkleri.Mor),
                    Color.FromArgb(46, TemaRenkleri.VurguIkincil),
                    LinearGradientMode.ForwardDiagonal))
                {
                    g.FillRectangle(gecis, r);
                }

                // Dekoratif yarı saydam köşe çemberleri
                using (var solUstDaire = new SolidBrush(Color.FromArgb(24, TemaRenkleri.Mor)))
                    g.FillEllipse(solUstDaire, -28, -28, 92, 92);
                using (var sagAltDaire = new SolidBrush(Color.FromArgb(28, TemaRenkleri.VurguIkincil)))
                    g.FillEllipse(sagAltDaire, pic.Width - 68, pic.Height - 58, 96, 96);

                Color vurguRengi = satis ? TemaRenkleri.Mor : TemaRenkleri.Basari;
                int cap = 52;
                var daire = new Rectangle((pic.Width - cap) / 2, pic.Height / 2 - 42, cap, cap);
                using (var halkaFirca = new SolidBrush(Color.FromArgb(48, vurguRengi)))
                    g.FillEllipse(halkaFirca, daire);
                using (var halkaKalem = new Pen(Color.FromArgb(150, vurguRengi), 1.5f))
                    g.DrawEllipse(halkaKalem, daire);

                string kategoriIkonu = KategoriIkonuGetir(ilan.KategoriAdi, satis);
                using var ikonFont = TemaRenkleri.BaslikFont(16f);
                using var sfMerkez = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                using var ikonFirca = new SolidBrush(TemaRenkleri.MetinKoyu);
                g.DrawString(kategoriIkonu, ikonFont, ikonFirca, daire, sfMerkez);

                string kategoriEtiketi = string.IsNullOrWhiteSpace(ilan.KategoriAdi)
                    ? (satis ? "ÜRÜN GÖRSELİ" : "İHTİYAÇ İLANI")
                    : ilan.KategoriAdi.ToUpperInvariant();
                using var sfKirp = new StringFormat
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center,
                    Trimming = StringTrimming.EllipsisCharacter,
                    FormatFlags = StringFormatFlags.NoWrap
                };
                using (var f = new SolidBrush(TemaRenkleri.MetinKoyu))
                {
                    var yaziAlani = new RectangleF(10, daire.Bottom + 6, pic.Width - 20, 20);
                    g.DrawString(kategoriEtiketi, TemaRenkleri.AltBaslikFont(8.25f), f, yaziAlani, sfKirp);
                }
                using (var altFirca = new SolidBrush(TemaRenkleri.MetinSoluk))
                {
                    var altAlan = new RectangleF(10, daire.Bottom + 24, pic.Width - 20, 16);
                    g.DrawString(satis ? "Satılık Kampüs İlanı" : "Aranan / İhtiyaç İlanı", TemaRenkleri.KucukFont(7.5f), altFirca, altAlan, sfKirp);
                }
            };
        }

        pic.Resize += (_, _) =>
        {
            if (pic.Width > 4 && pic.Height > 4)
            {
                using var yol = YuvarlakKartPanel.YuvarlakDikdortgenYolu(new Rectangle(0, 0, pic.Width, pic.Height), 10);
                var eski = pic.Region;
                pic.Region = new Region(yol);
                eski?.Dispose();
            }
        };
        using (var ilkYol = YuvarlakKartPanel.YuvarlakDikdortgenYolu(new Rectangle(0, 0, pic.Width, pic.Height), 10))
        {
            pic.Region = new Region(ilkYol);
        }

        var rozet = new Label
        {
            Text = satis ? "SATILIK" : "İHTİYAÇ",
            Font = TemaRenkleri.AltBaslikFont(7.75f),
            ForeColor = Color.White,
            BackColor = satis ? TemaRenkleri.Mor : TemaRenkleri.Uyari,
            AutoSize = true,
            Padding = new Padding(8, 3, 8, 3),
            Location = new Point(12, 170)
        };

        var durumEtiket = new Label
        {
            Text = satis ? $"✦ {UrunDurumlari.EtiketGetir(ilan.UrunDurumu)}" : "✦ Kampüs İçi",
            Font = TemaRenkleri.AltBaslikFont(7.5f),
            ForeColor = TemaRenkleri.Basari,
            BackColor = TemaRenkleri.BasariArka,
            AutoSize = true,
            Padding = new Padding(7, 3, 7, 3),
            Location = new Point(92, 170)
        };

        var lblFiyat = new Label
        {
            Text = satis ? $"{ilan.GosterilenTutar:N2} ₺" : $"Bütçe: {ilan.GosterilenTutar:N2} ₺",
            Font = TemaRenkleri.BaslikFont(12.5f),
            ForeColor = TemaRenkleri.Basari,
            BackColor = TemaRenkleri.BasariArka,
            Padding = new Padding(8, 2, 8, 2),
            Location = new Point(12, 198),
            AutoSize = true
        };
        lblFiyat.Resize += (_, _) =>
        {
            if (lblFiyat.Width > 6 && lblFiyat.Height > 6)
            {
                using var fiyatYol = YuvarlakKartPanel.YuvarlakDikdortgenYolu(new Rectangle(0, 0, lblFiyat.Width, lblFiyat.Height), 8);
                var eski = lblFiyat.Region;
                lblFiyat.Region = new Region(fiyatYol);
                eski?.Dispose();
            }
        };

        var lblBaslik = new Label
        {
            Text = ilan.Baslik,
            Font = TemaRenkleri.AltBaslikFont(10.5f),
            ForeColor = TemaRenkleri.MetinKoyu,
            Location = new Point(12, 228),
            Size = new Size(256, 40),
            AutoEllipsis = true,
            UseMnemonic = false
        };

        var ayirici = new Panel
        {
            Location = new Point(12, 271),
            Size = new Size(256, 1),
            BackColor = TemaRenkleri.Kenarlik
        };

        var lblAlt = new Label
        {
            Text = $"{ilan.KategoriAdi} • 👁 {ilan.GoruntulenmeSayisi}\n{ilan.SaticiAdSoyad}",
            Font = TemaRenkleri.KucukFont(8.5f),
            ForeColor = TemaRenkleri.MetinSoluk,
            Location = new Point(12, 276),
            Size = new Size(256, 36),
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

        durumEtiket.Click += acDetay;

        var kontroller = new List<Control>();

        // Sağ üst köşede tek tıkla favoriye ekleme / çıkarma kalp rozeti
        var btnKalp = new Label
        {
            Text = ilan.FavorideMi ? "♥" : "♡",
            Font = TemaRenkleri.BaslikFont(11.5f),
            ForeColor = ilan.FavorideMi ? Color.White : TemaRenkleri.MetinKoyu,
            BackColor = ilan.FavorideMi ? TemaRenkleri.Hata : TemaRenkleri.KartArkaPlan,
            AutoSize = false,
            Size = new Size(30, 28),
            TextAlign = ContentAlignment.MiddleCenter,
            Location = new Point(230, 18),
            Cursor = Cursors.Hand
        };
        using (var kalpYol = YuvarlakKartPanel.YuvarlakDikdortgenYolu(new Rectangle(0, 0, 30, 28), 14))
        {
            btnKalp.Region = new Region(kalpYol);
        }
        btnKalp.Click += async (_, _) =>
        {
            if (_oturum.AktifKullanici is null) return;
            bool yeniDurum = await _sosyalServis.FavoriEkleCikarAsync(_oturum.AktifKullanici.KullaniciId, ilan.IlanId);
            ilan.FavorideMi = yeniDurum;
            btnKalp.Text = yeniDurum ? "♥" : "♡";
            btnKalp.ForeColor = yeniDurum ? Color.White : TemaRenkleri.MetinKoyu;
            btnKalp.BackColor = yeniDurum ? TemaRenkleri.Hata : TemaRenkleri.KartArkaPlan;
            ToastBildirim.Goster(this, "Favoriler", yeniDurum ? "İlan favorilere eklendi." : "İlan favorilerden çıkarıldı.");
        };
        kontroller.Add(btnKalp);

        // Son 3 gun icinde yayinlanan ilanlara kose rozeti (z-sirasi: pic'in ustunde olmasi icin once eklenir)
        if ((DateTime.Now - ilan.OlusturmaTarihi).TotalDays <= 3)
        {
            var yeniRozet = new Label
            {
                Text = "✨ YENİ",
                Font = TemaRenkleri.AltBaslikFont(7.5f),
                ForeColor = Color.White,
                BackColor = TemaRenkleri.Basari,
                AutoSize = true,
                Padding = new Padding(7, 3, 7, 3),
                Location = new Point(20, 20),
                Cursor = Cursors.Hand
            };
            yeniRozet.Click += acDetay;
            kontroller.Add(yeniRozet);
        }

        kontroller.AddRange(new Control[] { pic, rozet, durumEtiket, lblFiyat, lblBaslik, ayirici, lblAlt });
        kart.Controls.AddRange(kontroller.ToArray());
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

    private static string KategoriIkonuGetir(string? kategoriAdi, bool satis)
    {
        if (string.IsNullOrWhiteSpace(kategoriAdi))
            return satis ? "🛍" : "🔎";

        if (kategoriAdi.Contains("Bilgisayar", StringComparison.OrdinalIgnoreCase)) return "💻";
        if (kategoriAdi.Contains("Kitap", StringComparison.OrdinalIgnoreCase)) return "📚";
        if (kategoriAdi.Contains("Elektronik", StringComparison.OrdinalIgnoreCase)) return "🎧";
        if (kategoriAdi.Contains("Ev", StringComparison.OrdinalIgnoreCase)) return "🏠";
        if (kategoriAdi.Contains("Bisiklet", StringComparison.OrdinalIgnoreCase)) return "🚲";
        if (kategoriAdi.Contains("Oyun", StringComparison.OrdinalIgnoreCase)) return "🎮";
        if (kategoriAdi.Contains("Müzik", StringComparison.OrdinalIgnoreCase)) return "🎸";
        if (kategoriAdi.Contains("Giyim", StringComparison.OrdinalIgnoreCase)) return "👕";
        if (kategoriAdi.Contains("Spor", StringComparison.OrdinalIgnoreCase)) return "⚽";
        if (kategoriAdi.Contains("Kırtasiye", StringComparison.OrdinalIgnoreCase)) return "✏️";
        if (kategoriAdi.Contains("Kozmetik", StringComparison.OrdinalIgnoreCase)) return "✨";
        return satis ? "🛍" : "🔎";
    }

    private sealed record Secenek(string Etiket, string Deger)
    {
        public override string ToString() => Etiket;
    }
}