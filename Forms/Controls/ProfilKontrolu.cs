using System.Drawing.Drawing2D;
using System.Windows.Forms;
using MakuPazar.Core.Models;
using MakuPazar.Core.Services;
using MakuPazar.WinForms.UI;

namespace MakuPazar.WinForms.Controls;

/// <summary>
/// Profil ekranı: salt okunur okul bilgileri, profil fotoğrafı yönetimi ve
/// kullanıcının aktif/geçmiş ilanları. Duyarlı (responsive) tablo düzeni kullanır;
/// sabit koordinat veya SplitContainer yoktur.
/// </summary>
public sealed class ProfilKontrolu : UserControl
{
    private const int SolPanelGenisligi = 340;

    private readonly KullaniciServisi _kullaniciServisi;
    private readonly IlanServisi _ilanServisi;
    private readonly KategoriServisi _kategoriServisi;
    private readonly TeklifVeEslesmeServisi _teklifServisi;
    private readonly SiparisVeMesajServisi _sosyalServis;
    private readonly RaporVeYonetimServisi _raporServisi;
    private readonly OturumBaglami _oturum;
    private readonly Action? _profilGuncellendiCallback;
    private readonly ToolTip _ipucu = new();

    private readonly AvatarGorunumu _avatar = new();
    private readonly Label _lblAdSoyad = new();
    private readonly Label _lblRol = new();
    private readonly Label _lblGuvenRozeti = new();
    private readonly Label _lblUyelikTarihi = new();
    private readonly Label _lblOgrenciNo = new();
    private readonly Label _lblUniversite = new();
    private readonly Label _lblBolum = new();
    private readonly ModernButon _btnFotoSec = new();

    private readonly Label _lblAktifSayi = new();
    private readonly Label _lblSatisSayisi = new();
    private readonly Label _lblOrtalamaPuan = new();
    private readonly Label _lblDegerlendirmeAdet = new();
    private readonly Label _lblGecmisSayi = new();
    private readonly SekmeKontrolu _sekmeler = new();
    private readonly DataGridView _dgvAktif = new();
    private readonly DataGridView _dgvGecmis = new();
    private readonly DataGridView _dgvDegerlendirmeler = new();
    private readonly CiftTamponluPanel _pnlPuanOzeti = new();

    private IReadOnlyList<Degerlendirme> _degerlendirmeler = Array.Empty<Degerlendirme>();
    private SaticiProfilOzeti? _profilOzeti;

    private readonly NeonBosDurum _aktifBos = new()
    {
        Simge = BosDurumSimgesi.Kutu,
        Baslik = "Henüz aktif ilan yok",
        AltBaslik = "İlk ilanınızı oluşturduğunuzda burada listelenecek.",
        Dock = DockStyle.Fill
    };

    private readonly NeonBosDurum _gecmisBos = new()
    {
        Simge = BosDurumSimgesi.Kupa,
        Baslik = "Geçmiş ilan yok",
        AltBaslik = "Satılan veya kaldırılan ilanlar burada arşivlenir.",
        Dock = DockStyle.Fill
    };

    private readonly NeonBosDurum _degerlendirmeBos = new()
    {
        Simge = BosDurumSimgesi.Kupa,
        Baslik = "Henüz değerlendirme yok",
        AltBaslik = "Tamamlanan satışlarınızdan sonra alıcıların yıldız ve yorumları burada görünür.",
        Dock = DockStyle.Fill
    };

    private IReadOnlyList<Ilan> _aktifIlanlar = Array.Empty<Ilan>();
    private IReadOnlyList<Ilan> _gecmisIlanlar = Array.Empty<Ilan>();

    public ProfilKontrolu(
        KullaniciServisi kullaniciServisi,
        IlanServisi ilanServisi,
        KategoriServisi kategoriServisi,
        TeklifVeEslesmeServisi teklifServisi,
        SiparisVeMesajServisi sosyalServis,
        RaporVeYonetimServisi raporServisi,
        OturumBaglami oturum,
        Action? profilGuncellendiCallback = null)
    {
        _kullaniciServisi = kullaniciServisi;
        _ilanServisi = ilanServisi;
        _kategoriServisi = kategoriServisi;
        _teklifServisi = teklifServisi;
        _sosyalServis = sosyalServis;
        _raporServisi = raporServisi;
        _oturum = oturum;
        _profilGuncellendiCallback = profilGuncellendiCallback;

        Dock = DockStyle.Fill;
        BackColor = TemaRenkleri.ArkaPlan;
        Padding = new Padding(22, 18, 22, 18);

        ArayuzuOlustur();
        KullaniciBilgileriniDoldur();
    }

    // ------------------------------------------------------------------ Genel

    public async Task YenileAsync()
    {
        KullaniciBilgileriniDoldur();

        var kullanici = _oturum.AktifKullanici;
        if (kullanici is null)
        {
            IlanlariBosalt();
            return;
        }

        try
        {
            _aktifIlanlar = await _ilanServisi.KullaniciIlanlariniListeleAsync(
                kullanici.KullaniciId, "Aktif");
            _gecmisIlanlar = await _ilanServisi.KullaniciIlanlariniListeleAsync(
                kullanici.KullaniciId, "Gecmis");
            _profilOzeti = await _raporServisi.SaticiProfilOzetiGetirAsync(kullanici.KullaniciId);
            _degerlendirmeler = await _sosyalServis.KullaniciDegerlendirmeleriniGetirAsync(kullanici.KullaniciId);

            _dgvAktif.DataSource = _aktifIlanlar
                .Select(i => new
                {
                    Kimlik = i.IlanId,
                    Türü = i.IlanTuru == IlanTurleri.Ihtiyac ? "İhtiyaç" : "Satılık",
                    Başlık = i.Baslik,
                    Kategori = i.KategoriAdi,
                    Tutar = TutarMetni(i),
                    Görüntülenme = i.GoruntulenmeSayisi,
                    Tarih = i.OlusturmaTarihi.ToString("dd.MM.yyyy")
                })
                .ToList();

            _dgvGecmis.DataSource = _gecmisIlanlar
                .Select(i => new
                {
                    Kimlik = i.IlanId,
                    Türü = i.IlanTuru == IlanTurleri.Ihtiyac ? "İhtiyaç" : "Satılık",
                    Başlık = i.Baslik,
                    Kategori = i.KategoriAdi,
                    Tutar = TutarMetni(i),
                    Durum = DurumEtiketi(i.IlanDurumu),
                    Tarih = (i.GuncellemeTarihi ?? i.OlusturmaTarihi).ToString("dd.MM.yyyy")
                })
                .ToList();

            _dgvDegerlendirmeler.DataSource = _degerlendirmeler
                .Select(d => new
                {
                    SatılanÜrün = string.IsNullOrWhiteSpace(d.IlanBaslik) ? "—" : d.IlanBaslik,
                    Değerlendiren = d.DegerlendirenAdSoyad,
                    Puan = $"{new string('★', Math.Clamp((int)d.Puan, 0, 5))}{new string('☆', 5 - Math.Clamp((int)d.Puan, 0, 5))}  ({d.Puan}/5)",
                    Yorum = string.IsNullOrWhiteSpace(d.Yorum) ? "—" : d.Yorum,
                    Tarih = d.OlusturmaTarihi.ToString("dd.MM.yyyy")
                })
                .ToList();

            KimlikKolonunuGizle(_dgvAktif);
            KimlikKolonunuGizle(_dgvGecmis);

            int satisSayisi = _profilOzeti?.TamamlananSatisSayisi ?? 0;
            decimal ortPuan = _profilOzeti?.OrtalamaPuan ?? 0m;
            int yorumSayisi = _profilOzeti?.DegerlendirmeSayisi ?? _degerlendirmeler.Count;

            _lblAktifSayi.Text = _aktifIlanlar.Count.ToString();
            _lblGecmisSayi.Text = _gecmisIlanlar.Count.ToString();
            _lblSatisSayisi.Text = satisSayisi.ToString();
            _lblOrtalamaPuan.Text = yorumSayisi > 0 ? $"★ {ortPuan:0.0}" : "—";
            _lblDegerlendirmeAdet.Text = yorumSayisi > 0 ? $"Ortalama Puan ({yorumSayisi})" : "Ortalama Puan";

            _lblGuvenRozeti.Text = yorumSayisi > 0
                ? (ortPuan >= 4.5m
                    ? $"★ {ortPuan:0.0} / 5.0  •  Güvenilir Satıcı"
                    : $"★ {ortPuan:0.0} / 5.0  •  {yorumSayisi} değerlendirme")
                : "🌱 Yeni Üye • Henüz puan yok";
            _lblGuvenRozeti.BackColor = yorumSayisi > 0 && ortPuan >= 4.5m
                ? TemaRenkleri.BasariArka
                : TemaRenkleri.AcikMor;
            _lblGuvenRozeti.ForeColor = yorumSayisi > 0 && ortPuan >= 4.5m
                ? TemaRenkleri.Basari
                : TemaRenkleri.Mor;

            var uyelik = _profilOzeti?.KayitTarihi ?? kullanici.KayitTarihi;
            _lblUyelikTarihi.Text = $"📅 Üyelik: {uyelik.ToString("MMMM yyyy", System.Globalization.CultureInfo.GetCultureInfo("tr-TR"))}";

            _aktifBos.Visible = _aktifIlanlar.Count == 0;
            _gecmisBos.Visible = _gecmisIlanlar.Count == 0;
            _degerlendirmeBos.Visible = _degerlendirmeler.Count == 0;
            _dgvAktif.Visible = _aktifIlanlar.Count > 0;
            _dgvGecmis.Visible = _gecmisIlanlar.Count > 0;
            _dgvDegerlendirmeler.Visible = _degerlendirmeler.Count > 0;
            _pnlPuanOzeti.Invalidate();
        }
        catch (Exception ex)
        {
            Program.HataKaydet(ex);
            ToastBildirim.Goster(
                this,
                "Profil",
                "İlanlar yüklenemedi. Lütfen bağlantınızı kontrol edip tekrar deneyin.",
                false);
        }

        _profilGuncellendiCallback?.Invoke();
    }

    // ------------------------------------------------------------------ Arayüz

    private void ArayuzuOlustur()
    {
        var kok = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.Transparent,
            ColumnCount = 2,
            RowCount = 1,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        kok.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, SolPanelGenisligi));
        kok.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        kok.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        var solKart = SolKartiOlustur();
        solKart.Margin = new Padding(0, 0, 16, 0);
        solKart.Dock = DockStyle.Fill;

        var sagPanel = SagPaneliOlustur();
        sagPanel.Margin = Padding.Empty;
        sagPanel.Dock = DockStyle.Fill;

        kok.Controls.Add(solKart, 0, 0);
        kok.Controls.Add(sagPanel, 1, 0);
        Controls.Add(kok);
    }

    private YuvarlakKartPanel SolKartiOlustur()
    {
        var kart = new YuvarlakKartPanel
        {
            Dock = DockStyle.Fill,
            KartRengi = TemaRenkleri.KartArkaPlan,
            KenarlikRengi = TemaRenkleri.Kenarlik,
            Padding = new Padding(22, 20, 22, 18)
        };

        var icerik = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.Transparent,
            AutoScroll = true
        };

        var avatarAlani = new Panel
        {
            Dock = DockStyle.Top,
            Height = 164,
            BackColor = Color.Transparent
        };
        _avatar.Size = new Size(148, 148);
        _avatar.AdSoyad = _oturum.AktifKullanici?.AdSoyad ?? string.Empty;
        _avatar.Tiklandi += async (_, _) => await FotoSecAsync();
        avatarAlani.Controls.Add(_avatar);
        avatarAlani.Resize += (_, _) =>
        {
            _avatar.Left = Math.Max(0, (avatarAlani.ClientSize.Width - _avatar.Width) / 2);
            _avatar.Top = Math.Max(0, (avatarAlani.ClientSize.Height - _avatar.Height) / 2);
        };

        _lblAdSoyad.Dock = DockStyle.Top;
        _lblAdSoyad.Height = 30;
        _lblAdSoyad.AutoSize = false;
        _lblAdSoyad.AutoEllipsis = true;
        _lblAdSoyad.TextAlign = ContentAlignment.MiddleCenter;
        _lblAdSoyad.Font = TemaRenkleri.BaslikFont(15.5f);
        _lblAdSoyad.ForeColor = TemaRenkleri.MetinKoyu;

        _lblRol.Dock = DockStyle.Top;
        _lblRol.Height = 22;
        _lblRol.AutoSize = false;
        _lblRol.TextAlign = ContentAlignment.MiddleCenter;
        _lblRol.Font = TemaRenkleri.KucukFont(9.5f);
        _lblRol.ForeColor = TemaRenkleri.MetinSoluk;

        _lblGuvenRozeti.Text = "🌱 Yeni Üye";
        _lblGuvenRozeti.Dock = DockStyle.Top;
        _lblGuvenRozeti.Height = 28;
        _lblGuvenRozeti.AutoSize = false;
        _lblGuvenRozeti.TextAlign = ContentAlignment.MiddleCenter;
        _lblGuvenRozeti.Font = TemaRenkleri.AltBaslikFont(8.5f);
        _lblGuvenRozeti.BackColor = TemaRenkleri.AcikMor;
        _lblGuvenRozeti.ForeColor = TemaRenkleri.Mor;
        _lblGuvenRozeti.Resize += (_, _) =>
        {
            if (_lblGuvenRozeti.Width > 8 && _lblGuvenRozeti.Height > 8)
            {
                using var y = YuvarlakKartPanel.YuvarlakDikdortgenYolu(new Rectangle(0, 0, _lblGuvenRozeti.Width, _lblGuvenRozeti.Height), 12);
                var eski = _lblGuvenRozeti.Region;
                _lblGuvenRozeti.Region = new Region(y);
                eski?.Dispose();
            }
        };

        _lblUyelikTarihi.Text = "📅 Üyelik: —";
        _lblUyelikTarihi.Dock = DockStyle.Top;
        _lblUyelikTarihi.Height = 20;
        _lblUyelikTarihi.AutoSize = false;
        _lblUyelikTarihi.TextAlign = ContentAlignment.MiddleCenter;
        _lblUyelikTarihi.Font = TemaRenkleri.KucukFont(8.5f);
        _lblUyelikTarihi.ForeColor = TemaRenkleri.MetinSoluk;

        var ogrenciNoBlogu = BilgiBlogu("Öğrenci No", _lblOgrenciNo);
        var universiteBlogu = BilgiBlogu("Üniversite", _lblUniversite, 40);
        var bolumBlogu = BilgiBlogu("Bölüm", _lblBolum);

        _btnFotoSec.Text = "📷  Fotoğraf Seç";
        _btnFotoSec.Dock = DockStyle.Top;
        _btnFotoSec.Height = 42;
        _btnFotoSec.NormalRenk = TemaRenkleri.Mor;
        _btnFotoSec.HoverRenk = TemaRenkleri.MorHover;
        _btnFotoSec.Font = TemaRenkleri.AltBaslikFont(10f);
        _btnFotoSec.KoseYaricapi = 10;
        _btnFotoSec.Click += async (_, _) => await FotoSecAsync();

        var lblFotoIpucu = new Label
        {
            Text = "JPG, PNG veya BMP • en fazla 5 MB",
            Dock = DockStyle.Top,
            Height = 20,
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = TemaRenkleri.KucukFont(8.5f),
            ForeColor = TemaRenkleri.MetinSoluk
        };

        var lblSaltOkunur = new Label
        {
            Text = "🔒  Okul bilgileri kayıt sisteminden gelir ve salt okunurdur.",
            Dock = DockStyle.Top,
            Height = 36,
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = TemaRenkleri.KucukFont(8.5f),
            ForeColor = TemaRenkleri.MetinSoluk
        };

        // Dock=Top yerleşiminde son eklenen en üstte durur; bu yüzden tersten ekliyoruz.
        var kontroller = new List<Control>
        {
            avatarAlani,
            _lblAdSoyad,
            _lblRol,
            Aralik(6),
            _lblGuvenRozeti,
            Aralik(4),
            _lblUyelikTarihi,
            Aralik(12),
            Ayrac(),
            Aralik(14),
            ogrenciNoBlogu,
            Aralik(6),
            universiteBlogu,
            Aralik(6),
            bolumBlogu,
            Aralik(8),
            Ayrac(),
            Aralik(14),
            _btnFotoSec,
            Aralik(8),
            lblFotoIpucu,
            Aralik(10),
            lblSaltOkunur
        };

        for (int i = kontroller.Count - 1; i >= 0; i--)
            icerik.Controls.Add(kontroller[i]);

        kart.Controls.Add(icerik);
        return kart;
    }

    private Control SagPaneliOlustur()
    {
        var sag = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.Transparent
        };

        var ozetPaneli = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 96,
            BackColor = Color.Transparent,
            ColumnCount = 4,
            RowCount = 1,
            Margin = Padding.Empty,
            Padding = new Padding(0, 0, 0, 12)
        };
        ozetPaneli.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
        ozetPaneli.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
        ozetPaneli.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
        ozetPaneli.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
        ozetPaneli.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        var aktifKart = OzetKarti("Aktif İlanlar", _lblAktifSayi, TemaRenkleri.Mor);
        aktifKart.Margin = new Padding(0, 0, 6, 0);

        var satisKart = OzetKarti("Tamamlanan Satış", _lblSatisSayisi, TemaRenkleri.Basari);
        satisKart.Margin = new Padding(6, 0, 6, 0);

        var puanKart = OzetKartiDinamik(_lblDegerlendirmeAdet, "Ortalama Puan", _lblOrtalamaPuan, TemaRenkleri.Uyari);
        puanKart.Margin = new Padding(6, 0, 6, 0);

        var gecmisKart = OzetKarti("Geçmiş İlanlar", _lblGecmisSayi, TemaRenkleri.VurguIkincil);
        gecmisKart.Margin = new Padding(6, 0, 0, 0);

        ozetPaneli.Controls.Add(aktifKart, 0, 0);
        ozetPaneli.Controls.Add(satisKart, 1, 0);
        ozetPaneli.Controls.Add(puanKart, 2, 0);
        ozetPaneli.Controls.Add(gecmisKart, 3, 0);

        var tabAlani = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.Transparent
        };

        _sekmeler.Dock = DockStyle.Fill;

        var sayfaAktif = _sekmeler.SekmeEkle("Aktif İlanlarım");
        var sayfaGecmis = _sekmeler.SekmeEkle("Geçmiş İlanlarım");
        var sayfaDegerlendirmeler = _sekmeler.SekmeEkle("★ Değerlendirmelerim");
        _sekmeler.SeciliIndex = 0;

        TabloStili.Uygula(_dgvAktif);
        _dgvAktif.Dock = DockStyle.Fill;
        _dgvAktif.CellDoubleClick += IlanCiftTiklama;

        TabloStili.Uygula(_dgvGecmis);
        _dgvGecmis.Dock = DockStyle.Fill;
        _dgvGecmis.CellDoubleClick += IlanCiftTiklama;

        TabloStili.Uygula(_dgvDegerlendirmeler);
        _dgvDegerlendirmeler.Dock = DockStyle.Fill;

        var aktifPaneli = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = TemaRenkleri.ArkaPlan,
            Padding = new Padding(0, 10, 0, 0)
        };
        _dgvAktif.Visible = false;
        _aktifBos.Visible = true;

        aktifPaneli.Controls.Add(_aktifBos);
        aktifPaneli.Controls.Add(_dgvAktif);

        var gecmisPaneli = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = TemaRenkleri.ArkaPlan,
            Padding = new Padding(0, 10, 0, 0)
        };
        _dgvGecmis.Visible = false;
        _gecmisBos.Visible = true;

        gecmisPaneli.Controls.Add(_gecmisBos);
        gecmisPaneli.Controls.Add(_dgvGecmis);

        var degerlendirmePaneli = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = TemaRenkleri.ArkaPlan,
            Padding = new Padding(0, 10, 0, 0)
        };

        var puanOzetKart = new YuvarlakKartPanel
        {
            Dock = DockStyle.Top,
            Height = 118,
            Margin = new Padding(0, 0, 0, 10),
            Padding = new Padding(14, 10, 14, 10),
            KartRengi = TemaRenkleri.KartArkaPlan,
            KenarlikRengi = TemaRenkleri.Kenarlik
        };
        _pnlPuanOzeti.Dock = DockStyle.Fill;
        _pnlPuanOzeti.BackColor = Color.Transparent;
        _pnlPuanOzeti.Paint += PuanOzetiniCiz;
        puanOzetKart.Controls.Add(_pnlPuanOzeti);

        var yorumListeAlani = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = TemaRenkleri.ArkaPlan,
            Padding = new Padding(0, 10, 0, 0)
        };
        _dgvDegerlendirmeler.Visible = false;
        _degerlendirmeBos.Visible = true;
        yorumListeAlani.Controls.Add(_degerlendirmeBos);
        yorumListeAlani.Controls.Add(_dgvDegerlendirmeler);

        degerlendirmePaneli.Controls.Add(yorumListeAlani);
        degerlendirmePaneli.Controls.Add(puanOzetKart);

        sayfaAktif.Controls.Add(aktifPaneli);
        sayfaGecmis.Controls.Add(gecmisPaneli);
        sayfaDegerlendirmeler.Controls.Add(degerlendirmePaneli);

        tabAlani.Controls.Add(_sekmeler);

        // Dolgu alanı önce, üst şerit sonra eklenir.
        sag.Controls.Add(tabAlani);
        sag.Controls.Add(ozetPaneli);
        return sag;
    }

    private static YuvarlakKartPanel OzetKartiDinamik(Label lblBaslik, string baslik, Label sayi, Color vurgu)
    {
        var kart = new YuvarlakKartPanel
        {
            Dock = DockStyle.Fill,
            KartRengi = TemaRenkleri.KartArkaPlan,
            KenarlikRengi = TemaRenkleri.Kenarlik,
            Padding = new Padding(16, 10, 16, 8)
        };

        sayi.Text = "—";
        sayi.Dock = DockStyle.Fill;
        sayi.AutoSize = false;
        sayi.TextAlign = ContentAlignment.MiddleLeft;
        sayi.Font = TemaRenkleri.BaslikFont(20f);
        sayi.ForeColor = vurgu;

        lblBaslik.Text = baslik;
        lblBaslik.Dock = DockStyle.Bottom;
        lblBaslik.Height = 20;
        lblBaslik.AutoSize = false;
        lblBaslik.TextAlign = ContentAlignment.MiddleLeft;
        lblBaslik.Font = TemaRenkleri.KucukFont(8.75f);
        lblBaslik.ForeColor = TemaRenkleri.MetinSoluk;

        kart.Controls.Add(sayi);
        kart.Controls.Add(lblBaslik);
        return kart;
    }

    private void PuanOzetiniCiz(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

        int w = _pnlPuanOzeti.ClientSize.Width;
        int h = _pnlPuanOzeti.ClientSize.Height;
        if (w < 120 || h < 60) return;

        int toplam = _degerlendirmeler.Count;
        decimal ortalama = _profilOzeti?.OrtalamaPuan ?? (toplam > 0 ? (decimal)_degerlendirmeler.Average(d => d.Puan) : 0m);

        // Sol bölüm: büyük ortalama puan ve yıldızlar
        using (var buyukFont = TemaRenkleri.BaslikFont(26f))
        using (var metinFirca = new SolidBrush(TemaRenkleri.Uyari))
        {
            string puanMetni = toplam > 0 ? ortalama.ToString("0.0") : "—";
            g.DrawString(puanMetni, buyukFont, metinFirca, 8, 8);
        }

        int dolu = toplam > 0 ? (int)Math.Clamp(Math.Round(ortalama), 0, 5) : 0;
        string yildizMetni = new string('★', dolu) + new string('☆', 5 - dolu);
        using (var yildizFont = new Font("Segoe UI Symbol", 12f, FontStyle.Bold))
        using (var yildizFirca = new SolidBrush(TemaRenkleri.Uyari))
        {
            g.DrawString(yildizMetni, yildizFont, yildizFirca, 8, 52);
        }

        using (var altFont = TemaRenkleri.KucukFont(8.5f))
        using (var altFirca = new SolidBrush(TemaRenkleri.MetinSoluk))
        {
            g.DrawString(toplam > 0 ? $"{toplam} değerlendirme" : "Henüz değerlendirme yok", altFont, altFirca, 10, 76);
        }

        // Sağ bölüm: 5★ -> 1★ dağılım çubukları
        int barSol = Math.Min(195, w / 3);
        int barGenis = Math.Max(80, w - barSol - 56);
        int satirYuk = 16;
        int baslangicY = 6;

        using var etiketFont = TemaRenkleri.AltBaslikFont(8f);
        using var adetFont = TemaRenkleri.KucukFont(8f);
        using var solukFirca = new SolidBrush(TemaRenkleri.MetinSoluk);
        using var zeminFirca = new SolidBrush(TemaRenkleri.GirdiArkaPlan);
        using var doluFirca = new SolidBrush(TemaRenkleri.Uyari);

        for (int s = 5; s >= 1; s--)
        {
            int idx = 5 - s;
            int y = baslangicY + idx * (satirYuk + 2);
            int adet = _degerlendirmeler.Count(d => d.Puan == s);
            float oran = toplam > 0 ? (float)adet / toplam : 0f;

            g.DrawString($"{s} ★", etiketFont, solukFirca, barSol - 30, y);

            var ray = new Rectangle(barSol, y + 3, barGenis, 10);
            using var rayYol = YuvarlakKartPanel.YuvarlakDikdortgenYolu(ray, 5);
            g.FillPath(zeminFirca, rayYol);

            if (oran > 0f)
            {
                int wDolu = Math.Max(8, (int)Math.Round(barGenis * oran));
                var dolguRect = new Rectangle(barSol, y + 3, wDolu, 10);
                using var dolguYol = YuvarlakKartPanel.YuvarlakDikdortgenYolu(dolguRect, 5);
                g.FillPath(doluFirca, dolguYol);
            }

            g.DrawString(adet.ToString(), adetFont, solukFirca, barSol + barGenis + 10, y);
        }
    }

    private static YuvarlakKartPanel OzetKarti(string baslik, Label sayi, Color vurgu)
    {
        var kart = new YuvarlakKartPanel
        {
            Dock = DockStyle.Fill,
            KartRengi = TemaRenkleri.KartArkaPlan,
            KenarlikRengi = TemaRenkleri.Kenarlik,
            Padding = new Padding(18, 10, 18, 8)
        };

        sayi.Text = "0";
        sayi.Dock = DockStyle.Fill;
        sayi.AutoSize = false;
        sayi.TextAlign = ContentAlignment.MiddleLeft;
        sayi.Font = TemaRenkleri.BaslikFont(22f);
        sayi.ForeColor = vurgu;

        var lblBaslik = new Label
        {
            Text = baslik,
            Dock = DockStyle.Bottom,
            Height = 20,
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = TemaRenkleri.KucukFont(9f),
            ForeColor = TemaRenkleri.MetinSoluk
        };

        kart.Controls.Add(sayi);
        kart.Controls.Add(lblBaslik);
        return kart;
    }

    private static Control BilgiBlogu(string baslik, Label deger, int degerYuksekligi = 30)
    {
        var panel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 24 + degerYuksekligi,
            BackColor = Color.Transparent
        };

        var lblBaslik = new Label
        {
            Text = baslik,
            Dock = DockStyle.Top,
            Height = 18,
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = TemaRenkleri.KucukFont(8.75f),
            ForeColor = TemaRenkleri.MetinSoluk
        };

        deger.Dock = DockStyle.Top;
        deger.Height = degerYuksekligi;
        deger.AutoSize = false;
        deger.AutoEllipsis = false;
        deger.TextAlign = ContentAlignment.TopLeft;
        deger.Font = TemaRenkleri.GovdeFont(10.25f);
        deger.ForeColor = TemaRenkleri.MetinKoyu;

        // Son eklenen üstte görünür: başlık değerin üzerinde kalmalı.
        panel.Controls.Add(deger);
        panel.Controls.Add(lblBaslik);
        return panel;
    }

    private static Panel Aralik(int yukseklik) => new()
    {
        Dock = DockStyle.Top,
        Height = yukseklik,
        BackColor = Color.Transparent
    };

    private static Panel Ayrac() => new()
    {
        Dock = DockStyle.Top,
        Height = 1,
        BackColor = TemaRenkleri.Kenarlik
    };

    // ------------------------------------------------------------------ Veriler

    private void KullaniciBilgileriniDoldur()
    {
        var kullanici = _oturum.AktifKullanici;

        _lblAdSoyad.Text = string.IsNullOrWhiteSpace(kullanici?.AdSoyad)
            ? "Misafir"
            : kullanici!.AdSoyad;

        _lblRol.Text = _oturum.YoneticiMi
            ? "Yönetici • MAKÜ"
            : "Öğrenci • MAKÜ";

        _lblOgrenciNo.Text = string.IsNullOrWhiteSpace(kullanici?.OgrenciNo)
            ? "—"
            : kullanici!.OgrenciNo!;

        _lblUniversite.Text = string.IsNullOrWhiteSpace(kullanici?.Universite)
            ? "—"
            : kullanici!.Universite;

        _lblBolum.Text = string.IsNullOrWhiteSpace(kullanici?.Bolum)
            ? "—"
            : kullanici!.Bolum;

        _avatar.AdSoyad = kullanici?.AdSoyad ?? string.Empty;
        _avatar.FotoYolu = kullanici?.ProfilFotoYolu;

        _ipucu.SetToolTip(_lblAdSoyad, _lblAdSoyad.Text);
        _ipucu.SetToolTip(_lblUniversite, _lblUniversite.Text);
        _ipucu.SetToolTip(_lblBolum, _lblBolum.Text);
    }

    private void IlanlariBosalt()
    {
        _aktifIlanlar = Array.Empty<Ilan>();
        _gecmisIlanlar = Array.Empty<Ilan>();
        _degerlendirmeler = Array.Empty<Degerlendirme>();
        _profilOzeti = null;

        _dgvAktif.DataSource = null;
        _dgvGecmis.DataSource = null;
        _dgvDegerlendirmeler.DataSource = null;

        _lblAktifSayi.Text = "0";
        _lblGecmisSayi.Text = "0";
        _lblSatisSayisi.Text = "0";
        _lblOrtalamaPuan.Text = "—";
        _lblDegerlendirmeAdet.Text = "Ortalama Puan";
        _lblGuvenRozeti.Text = "🌱 Yeni Üye";
        _lblUyelikTarihi.Text = "📅 Üyelik: —";

        _aktifBos.Visible = true;
        _gecmisBos.Visible = true;
        _degerlendirmeBos.Visible = true;
        _dgvAktif.Visible = false;
        _dgvGecmis.Visible = false;
        _dgvDegerlendirmeler.Visible = false;
        _pnlPuanOzeti.Invalidate();
    }

    private static string TutarMetni(Ilan ilan)
    {
        if (ilan.Fiyat.HasValue)
            return $"{ilan.Fiyat.Value:N2} ₺";

        if (ilan.MaksimumButce.HasValue)
            return $"Bütçe: {ilan.MaksimumButce.Value:N2} ₺";

        return "—";
    }

    private static string DurumEtiketi(string durum) => durum switch
    {
        IlanDurumlari.Satildi => "Satıldı",
        IlanDurumlari.Kaldirildi => "Kaldırıldı",
        IlanDurumlari.Pasif => "Pasif",
        IlanDurumlari.Aktif => "Aktif",
        _ => durum
    };

    private static void KimlikKolonunuGizle(DataGridView dgv)
    {
        if (dgv.Columns["Kimlik"] is { } kolon)
            kolon.Visible = false;
    }

    // ------------------------------------------------------------------ Eylemler

    private async void IlanCiftTiklama(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0 || sender is not DataGridView dgv) return;
        if (dgv.Rows[e.RowIndex].Cells["Kimlik"].Value is not { } hucre) return;
        if (!int.TryParse(hucre.ToString(), out int ilanId) || ilanId <= 0) return;

        try
        {
            using var detay = new IlanDetayForm(
                ilanId,
                _ilanServisi,
                _kategoriServisi,
                _teklifServisi,
                _sosyalServis,
                _raporServisi,
                _oturum);

            var sahip = FindForm();
            if (sahip is not null)
                detay.ShowDialog(sahip);
            else
                detay.ShowDialog();

            await YenileAsync();
        }
        catch (Exception ex)
        {
            // async void olay işleyicisinden kaçan istisna uygulamayı kilitlemesin.
            Program.HataKaydet(ex);
            ToastBildirim.Goster(
                this,
                "Profil",
                "İlan ayrıntısı açılamadı. Lütfen tekrar deneyin.",
                false);
        }
    }

    private async Task FotoSecAsync()
    {
        var kullanici = _oturum.AktifKullanici;
        if (kullanici is null) return;

        using var ofd = new OpenFileDialog
        {
            Title = "Profil fotoğrafı seç",
            Filter = $"Resim dosyaları|{GorselYukleyici.DesteklenenUzantilar}|Tüm Dosyalar|*.*",
            CheckFileExists = true,
            Multiselect = false
        };

        var sahip = FindForm();
        var sonuc = sahip is not null ? ofd.ShowDialog(sahip) : ofd.ShowDialog();
        if (sonuc != DialogResult.OK) return;

        string? kayitliYol = FotografiKopyala(ofd.FileName, kullanici.KullaniciId);
        if (kayitliYol is null)
        {
            ToastBildirim.Goster(this, "Profil", "Seçilen fotoğraf kullanılamadı.", false);
            return;
        }

        var istek = new ProfilGuncellemeIstegi
        {
            KullaniciId = kullanici.KullaniciId,
            AdSoyad = kullanici.AdSoyad,
            OgrenciNo = kullanici.OgrenciNo,
            Universite = kullanici.Universite,
            Bolum = kullanici.Bolum,
            ProfilFotoYolu = kayitliYol
        };

        var guncelleme = await _kullaniciServisi.ProfilGuncelleAsync(
            kullanici.KullaniciId, kullanici.Rol, istek);

        if (!guncelleme.Basarili || guncelleme.Veri is null)
        {
            ToastBildirim.Goster(this, "Profil", guncelleme.Mesaj, false);
            return;
        }

        _oturum.OturumAc(guncelleme.Veri);
        KullaniciBilgileriniDoldur();
        _profilGuncellendiCallback?.Invoke();
        ToastBildirim.Goster(this, "Profil", "Profil fotoğrafınız güncellendi.");
    }

    /// <summary>
    /// Seçilen fotoğrafı uygulama veri klasörüne kopyalar; böylece kaynak dosya
    /// taşınsa veya silinse bile profil fotoğrafı korunur.
    /// </summary>
    private static string? FotografiKopyala(string kaynakYol, int kullaniciId)
    {
        try
        {
            if (!File.Exists(kaynakYol)) return null;

            string uzanti = Path.GetExtension(kaynakYol);
            if (string.IsNullOrWhiteSpace(uzanti)) uzanti = ".png";

            string klasor = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "MakuPazar",
                "ProfilFotograflari");

            Directory.CreateDirectory(klasor);

            string hedef = Path.Combine(
                klasor,
                $"profil_{kullaniciId}_{DateTime.Now:yyyyMMdd_HHmmssfff}_{Guid.NewGuid():N}{uzanti}");

            File.Copy(kaynakYol, hedef, overwrite: true);
            return hedef;
        }
        catch (Exception)
        {
            return kaynakYol;
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            _ipucu.Dispose();

        base.Dispose(disposing);
    }
}
