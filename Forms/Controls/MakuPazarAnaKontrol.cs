using System.Drawing.Drawing2D;
using MakuPazar.Core.Services;
using MakuPazar.WinForms.UI;

namespace MakuPazar.WinForms.Controls;

/// <summary>
/// Okulun mevcut masaustu uygulamasina da dogrudan gomulebilen (embeddable) ana MaküPazar kabugu.
/// Acilir-kapanir animasyonlu sol menu, ust baslik cubugu ve dinamik icerik alanini yonetir.
/// </summary>
public sealed class MakuPazarAnaKontrol : UserControl
{
    private const int MenuGenis = 256;
    private const int MenuDar = 74;

    private readonly MakuPazarServisleri _servisler;
    private readonly OturumBaglami _oturum;

    private readonly CiftTamponluPanel _solMenu = new();
    private readonly CiftTamponluPanel _solAltKart = new();
    private readonly CiftTamponluPanel _icerikAlani = new();
    private readonly CiftTamponluPanel _miniLogo = new();
    private readonly Label _lblMarka = new();
    private readonly Label _lblSayfaBaslik = new();
    private readonly Label _lblSayfaAltBaslik = new();
    private readonly Label _lblAktifKullanici = new();
    private readonly TemaSeciciKontrol _temaSecici = new();
    private readonly MenuGecisButonu _btnMenuDaralt = new();
    private readonly ToolTip _menuIpucu = new();

    private readonly List<(Button Buton, string UzunMetin, string KisaMetin)> _menuButonlari = new();
    private readonly System.Windows.Forms.Timer _bildirimTimer = new() { Interval = 15000 };
    private Button? _seciliMenuButonu;
    private Button? _btnBildirim;
    private Button? _btnYonetici;
    private int _okunmamisBildirimSayisi;
    private bool _bildirimKontrolEdiliyor;
    private bool _menuAcik = true;

    private AnaSayfaKontrolu? _anaSayfa;
    private MesajSiparisKontrolu? _mesajlar;
    private MesajSiparisKontrolu? _siparisler;
    private TeklifEslesmeKontrolu? _teklifler;
    private FavoriBildirimKontrolu? _favoriler;
    private FavoriBildirimKontrolu? _bildirimler;
    private SaticiSiralamasiKontrolu? _siralama;
    private ProfilKontrolu? _profil;
    private YoneticiPaneliKontrolu? _yonetici;

    public event EventHandler? CikisTalepEdildi;

    public MakuPazarAnaKontrol(MakuPazarServisleri servisler, OturumBaglami oturum)
    {
        _servisler = servisler;
        _oturum = oturum;

        Dock = DockStyle.Fill;
        BackColor = TemaRenkleri.ArkaPlan;

        ArayuzuOlustur();
        TemaRenkleri.PaletDegisti += PaletDegisti_Uygula;
        _bildirimTimer.Tick += async (_, _) => await OkunmamisBildirimSayisiniGuncelleAsync();
        Disposed += (_, _) =>
        {
            _bildirimTimer.Stop();
            _bildirimTimer.Dispose();
            _menuIpucu.Dispose();
            TemaRenkleri.PaletDegisti -= PaletDegisti_Uygula;
        };
    }

    private void PaletDegisti_Uygula(TemaPaleti eski, TemaPaleti yeni)
    {
        if (IsDisposed) return;

        Control?[] gizliOlasiSayfalar =
        {
            _anaSayfa, _mesajlar, _siparisler, _teklifler,
            _favoriler, _bildirimler, _siralama, _profil, _yonetici
        };

        foreach (var sayfa in gizliOlasiSayfalar)
        {
            if (sayfa is not null && sayfa.Parent is null)
                TemaRenkleri.KontrolAgaciniGuncelle(sayfa, eski, yeni);
        }

        foreach (var (buton, _, _) in _menuButonlari)
        {
            buton.BackColor = buton == _seciliMenuButonu ? yeni.Mor : yeni.Lacivert;
            buton.Invalidate();
        }

        _solAltKart.Invalidate();
        Invalidate(true);
    }

    private void ArayuzuOlustur()
    {
        // ------------------------------------------------------------- Sol Menu
        _solMenu.Dock = DockStyle.Left;
        _solMenu.Width = MenuGenis;
        _solMenu.BackColor = TemaRenkleri.Lacivert;
        _solMenu.Padding = new Padding(12, 16, 12, 16);

        var ustLogoPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 58,
            BackColor = Color.Transparent
        };

        _lblMarka.Text = "MaküPazar";
        _lblMarka.Font = TemaRenkleri.BaslikFont(13f);
        _lblMarka.ForeColor = Color.White;
        _lblMarka.Location = new Point(44, 15);
        _lblMarka.AutoSize = true;

        _miniLogo.Location = new Point(2, 9);
        _miniLogo.Size = new Size(36, 36);
        _miniLogo.BackColor = Color.Transparent;
        _miniLogo.Paint += (_, e) => MarkaLogosu.Ciz(e.Graphics, _miniLogo.ClientRectangle, 10);

        _btnMenuDaralt.Size = new Size(36, 36);
        _btnMenuDaralt.Location = new Point(MenuGenis - 24 - 38, 9);
        _btnMenuDaralt.Anchor = AnchorStyles.Top | AnchorStyles.Left;
        _btnMenuDaralt.MenuAcik = true;
        _btnMenuDaralt.Click += MenuDaralt_Click;
        _menuIpucu.SetToolTip(_btnMenuDaralt, "Menüyü Daralt");

        ustLogoPanel.Resize += (_, _) => UstLogoDuzeniGuncelle(ustLogoPanel);

        ustLogoPanel.Controls.Add(_miniLogo);
        ustLogoPanel.Controls.Add(_lblMarka);
        ustLogoPanel.Controls.Add(_btnMenuDaralt);
        _btnMenuDaralt.BringToFront();
        UstLogoDuzeniGuncelle(ustLogoPanel);

        var btnAnaSayfa = MenuButonuOlustur("🏠  Ana Sayfa", "🏠", async () => await AnaSayfaAcAsync());
        var btnMesaj = MenuButonuOlustur("💬  Mesajlar", "💬", async () => await MesajlarAcAsync());
        var btnSiparis = MenuButonuOlustur("📦  Siparişlerim", "📦", async () => await SiparislerAcAsync());
        var btnTeklif = MenuButonuOlustur("🤝  Teklifler", "🤝", async () => await TekliflerAcAsync());
        var btnFavori = MenuButonuOlustur("❤️  Favoriler", "❤️", async () => await FavorilerAcAsync());
        _btnBildirim = MenuButonuOlustur("🔔  Bildirimler", "🔔", async () => await BildirimlerAcAsync());
        _btnBildirim.Paint += (_, e) =>
        {
            if (_okunmamisBildirimSayisi <= 0 || _btnBildirim is null) return;
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            string metin = _okunmamisBildirimSayisi > 99 ? "99+" : _okunmamisBildirimSayisi.ToString();
            int rozetGenis = metin.Length >= 3 ? 30 : (metin.Length == 2 ? 24 : 20);
            int rozetYuk = 20;
            var kutu = _menuAcik
                ? new Rectangle(_btnBildirim.Width - rozetGenis - 10, (_btnBildirim.Height - rozetYuk) / 2, rozetGenis, rozetYuk)
                : new Rectangle(_btnBildirim.Width - rozetGenis - 2, 4, rozetGenis, rozetYuk);
            using var yol = YuvarlakKartPanel.YuvarlakDikdortgenYolu(kutu, rozetYuk / 2);
            using var dolgu = new SolidBrush(Color.FromArgb(236, 72, 153));
            using var kenar = new Pen(Color.FromArgb(220, 255, 255, 255), 1.1f);
            g.FillPath(dolgu, yol);
            g.DrawPath(kenar, yol);
            using var font = TemaRenkleri.AltBaslikFont(7.75f);
            TextRenderer.DrawText(
                g,
                metin,
                font,
                kutu,
                Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        };
        var btnSiralama = MenuButonuOlustur("🏆  Satıcı Sıralaması", "🏆", async () => await SiralamaAcAsync());
        var btnProfil = MenuButonuOlustur("👤  Profilim", "👤", async () => await ProfilAcAsync());
        _btnYonetici = MenuButonuOlustur("🛠️  Yönetim Paneli", "🛠️", async () => await YoneticiAcAsync());
        _btnYonetici.Visible = _oturum.YoneticiMi;

        var btnCikis = new ModernButon
        {
            Text = "Çıkış Yap",
            Dock = DockStyle.Bottom,
            Height = 40,
            NormalRenk = TemaRenkleri.LacivertKoyu,
            HoverRenk = TemaRenkleri.Hata
        };
        btnCikis.Click += (_, _) =>
        {
            _oturum.OturumuKapat();
            CikisTalepEdildi?.Invoke(this, EventArgs.Empty);
        };

        _solAltKart.Dock = DockStyle.Bottom;
        _solAltKart.Height = 96;
        _solAltKart.Margin = new Padding(0, 0, 0, 10);
        _solAltKart.BackColor = Color.Transparent;
        _solAltKart.Resize += (_, _) => _solAltKart.Invalidate();
        _solAltKart.Paint += (_, e) =>
        {
            if (_solAltKart.Width < 60 || _solAltKart.Height < 40) return;

            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            var kartAlan = new Rectangle(0, 0, _solAltKart.Width - 1, _solAltKart.Height - 11);
            using var yol = YuvarlakKartPanel.YuvarlakDikdortgenYolu(kartAlan, 12);

            using (var gecis = new LinearGradientBrush(
                kartAlan,
                TemaRenkleri.LacivertKoyu,
                Color.FromArgb(140, TemaRenkleri.Mor),
                LinearGradientMode.ForwardDiagonal))
            {
                g.FillPath(gecis, yol);
            }

            using (var kenar = new Pen(Color.FromArgb(80, TemaRenkleri.VurguIkincil), 1f))
            {
                g.DrawPath(kenar, yol);
            }

            using var sf = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
            var metinGenis = kartAlan.Width - 22;

            using (var baslikFirca = new SolidBrush(Color.White))
            {
                g.DrawString(
                    "🎓 MAKÜ Kampüs",
                    TemaRenkleri.AltBaslikFont(9f),
                    baslikFirca,
                    new RectangleF(11, 10, metinGenis, 20),
                    sf);
            }

            string bolum = string.IsNullOrWhiteSpace(_oturum.AktifKullanici?.Bolum)
                ? "Kampüs Platformu"
                : _oturum.AktifKullanici!.Bolum!;
            using (var bolumFirca = new SolidBrush(Color.FromArgb(215, 226, 232, 240)))
            {
                g.DrawString(
                    bolum,
                    TemaRenkleri.KucukFont(8f),
                    bolumFirca,
                    new RectangleF(11, 33, metinGenis, 18),
                    sf);
            }

            using (var temaFirca = new SolidBrush(Color.FromArgb(235, 241, 245, 249)))
            {
                g.DrawString(
                    $"🎨 Tema: {TemaRenkleri.AktifPalet.Ad}",
                    TemaRenkleri.KucukFont(8f),
                    temaFirca,
                    new RectangleF(11, 54, metinGenis, 18),
                    sf);
            }
        };

        // Dock=Top ekleme sirasi terstir: en son eklenen en uste yerlesir.
        // Dock=Bottom icin de once eklenen ustte, son eklenen (btnCikis) en altta yer alir.
        _solMenu.Controls.Add(_solAltKart);
        _solMenu.Controls.Add(btnCikis);
        _solMenu.Controls.Add(_btnYonetici);
        _solMenu.Controls.Add(btnProfil);
        _solMenu.Controls.Add(btnSiralama);
        _solMenu.Controls.Add(_btnBildirim);
        _solMenu.Controls.Add(btnFavori);
        _solMenu.Controls.Add(btnTeklif);
        _solMenu.Controls.Add(btnSiparis);
        _solMenu.Controls.Add(btnMesaj);
        _solMenu.Controls.Add(btnAnaSayfa);
        _solMenu.Controls.Add(ustLogoPanel);

        // ------------------------------------------------------------- Sag Icerik
        var sagPanel = new CiftTamponluPanel
        {
            Dock = DockStyle.Fill,
            BackColor = TemaRenkleri.ArkaPlan
        };

        var ustBar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 64,
            BackColor = TemaRenkleri.KartArkaPlan,
            Padding = new Padding(26, 0, 26, 0)
        };
        ustBar.Paint += (_, e) =>
        {
            if (ustBar.Width <= 4) return;
            var cizgiRect = new Rectangle(0, ustBar.Height - 2, ustBar.Width, 2);
            using var gecis = new LinearGradientBrush(
                cizgiRect,
                TemaRenkleri.Mor,
                TemaRenkleri.VurguIkincil,
                LinearGradientMode.Horizontal);
            e.Graphics.FillRectangle(gecis, cizgiRect);
        };

        _lblSayfaBaslik.Text = "Ana Sayfa";
        _lblSayfaBaslik.UseMnemonic = false;
        _lblSayfaBaslik.Font = TemaRenkleri.BaslikFont(14f);
        _lblSayfaBaslik.ForeColor = TemaRenkleri.MetinKoyu;
        _lblSayfaBaslik.AutoSize = true;
        _lblSayfaBaslik.Location = new Point(26, 10);

        _lblSayfaAltBaslik.Text = "MAKÜ Kampüs Pazarı  •  Güvenli Elden Teslim";
        _lblSayfaAltBaslik.UseMnemonic = false;
        _lblSayfaAltBaslik.Font = TemaRenkleri.KucukFont(8.25f);
        _lblSayfaAltBaslik.ForeColor = TemaRenkleri.MetinSoluk;
        _lblSayfaAltBaslik.AutoSize = true;
        _lblSayfaAltBaslik.Location = new Point(28, 38);

        _lblAktifKullanici.Font = TemaRenkleri.AltBaslikFont(9.5f);
        _lblAktifKullanici.ForeColor = TemaRenkleri.MetinKoyu;
        _lblAktifKullanici.BackColor = TemaRenkleri.AcikMor;
        _lblAktifKullanici.AutoSize = false;
        _lblAktifKullanici.AutoEllipsis = true;
        _lblAktifKullanici.TextAlign = ContentAlignment.MiddleCenter;
        _lblAktifKullanici.Padding = new Padding(38, 0, 12, 0);
        _lblAktifKullanici.Size = new Size(216, 34);
        _lblAktifKullanici.Resize += (_, _) =>
        {
            if (_lblAktifKullanici.Width > 4 && _lblAktifKullanici.Height > 4)
            {
                using var yol = YuvarlakKartPanel.YuvarlakDikdortgenYolu(
                    new Rectangle(0, 0, _lblAktifKullanici.Width, _lblAktifKullanici.Height), 17);
                var eskiBolge = _lblAktifKullanici.Region;
                _lblAktifKullanici.Region = new Region(yol);
                eskiBolge?.Dispose();
            }
        };
        _lblAktifKullanici.Paint += (_, e) =>
        {
            var k = _oturum.AktifKullanici;
            if (k is not null)
            {
                AvatarGorunumu.DaireselAvatarCiz(
                    e.Graphics,
                    new Rectangle(6, Math.Max(0, (_lblAktifKullanici.Height - 24) / 2), 24, 24),
                    k.AdSoyad,
                    k.ProfilFotoYolu,
                    TemaRenkleri.Basari);
            }
            else
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using var nokta = new SolidBrush(TemaRenkleri.Basari);
                e.Graphics.FillEllipse(nokta, 10, (_lblAktifKullanici.Height - 8) / 2, 8, 8);
            }
        };

        ustBar.Resize += (_, _) => KullaniciRozetiniKonumlandir(ustBar);

        ustBar.Controls.Add(_lblSayfaBaslik);
        ustBar.Controls.Add(_lblSayfaAltBaslik);
        ustBar.Controls.Add(_temaSecici);
        ustBar.Controls.Add(_lblAktifKullanici);

        _icerikAlani.Dock = DockStyle.Fill;
        _icerikAlani.BackColor = TemaRenkleri.ArkaPlan;

        sagPanel.Controls.Add(_icerikAlani);
        sagPanel.Controls.Add(ustBar);

        Controls.Add(sagPanel);
        Controls.Add(_solMenu);

        AktifMenuButonunuIsaretle(btnAnaSayfa);
    }

    private Button MenuButonuOlustur(string uzunMetin, string kisaMetin, Func<Task> tiklamaEylemi)
    {
        var btn = new Button
        {
            Text = uzunMetin,
            UseMnemonic = false,
            Dock = DockStyle.Top,
            Height = 44,
            FlatStyle = FlatStyle.Flat,
            BackColor = TemaRenkleri.Lacivert,
            ForeColor = Color.White,
            Font = TemaRenkleri.AltBaslikFont(9.75f),
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(12, 0, 0, 0),
            Cursor = Cursors.Hand,
            Margin = new Padding(0, 4, 0, 4)
        };
        btn.FlatAppearance.BorderSize = 0;
        btn.Resize += (_, _) =>
        {
            if (btn.Width > 8 && btn.Height > 8)
            {
                using var yol = YuvarlakKartPanel.YuvarlakDikdortgenYolu(new Rectangle(0, 0, btn.Width, btn.Height), 10);
                var eski = btn.Region;
                btn.Region = new Region(yol);
                eski?.Dispose();
            }
        };
        btn.Paint += (_, e) =>
        {
            if (_seciliMenuButonu == btn && btn.Height > 10)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using var seritFirca = new SolidBrush(TemaRenkleri.VurguIkincil);
                e.Graphics.FillRectangle(seritFirca, 2, 9, 4, btn.Height - 18);
            }
        };

        btn.MouseEnter += (_, _) =>
        {
            if (_seciliMenuButonu != btn)
                AnimasyonYardimcisi.RenkGecisi(btn, TemaRenkleri.LacivertKoyu, 120);
        };
        btn.MouseLeave += (_, _) =>
        {
            if (_seciliMenuButonu != btn)
                AnimasyonYardimcisi.RenkGecisi(btn, TemaRenkleri.Lacivert, 140);
        };
        btn.Click += async (_, _) =>
        {
            AktifMenuButonunuIsaretle(btn);
            await tiklamaEylemi();
            await OkunmamisBildirimSayisiniGuncelleAsync();
        };

        _menuButonlari.Add((btn, uzunMetin, kisaMetin));
        return btn;
    }

    private void AktifMenuButonunuIsaretle(Button secilen)
    {
        if (_seciliMenuButonu is not null)
        {
            _seciliMenuButonu.BackColor = TemaRenkleri.Lacivert;
            _seciliMenuButonu.Invalidate();
        }

        _seciliMenuButonu = secilen;
        _seciliMenuButonu.BackColor = TemaRenkleri.Mor;
        _seciliMenuButonu.Invalidate();
    }

    private void UstLogoDuzeniGuncelle(Control ustLogoPanel)
    {
        if (_menuAcik)
            _btnMenuDaralt.Left = Math.Max(0, ustLogoPanel.ClientSize.Width - _btnMenuDaralt.Width - 2);
        else
            _btnMenuDaralt.Left = Math.Max(0, (ustLogoPanel.ClientSize.Width - _btnMenuDaralt.Width) / 2);

        _btnMenuDaralt.Top = 10;
    }

    private void MenuDaralt_Click(object? sender, EventArgs e)
    {
        _menuAcik = !_menuAcik;
        _btnMenuDaralt.MenuAcik = _menuAcik;
        _menuIpucu.SetToolTip(_btnMenuDaralt, _menuAcik ? "Menüyü Daralt" : "Menüyü Genişlet");
        _miniLogo.Visible = _menuAcik;
        _lblMarka.Visible = _menuAcik;
        _solAltKart.Visible = _menuAcik;

        if (_btnMenuDaralt.Parent is Control ustLogoPanel)
            UstLogoDuzeniGuncelle(ustLogoPanel);

        foreach (var (buton, uzun, kisa) in _menuButonlari)
        {
            buton.Text = _menuAcik ? uzun : kisa;
            buton.TextAlign = _menuAcik ? ContentAlignment.MiddleLeft : ContentAlignment.MiddleCenter;
            buton.Padding = _menuAcik ? new Padding(12, 0, 0, 0) : new Padding(0);
        }

        AnimasyonYardimcisi.GenislikGecisi(_solMenu, _menuAcik ? MenuGenis : MenuDar, 220);
    }

    public async Task BaslatAsync()
    {
        KullaniciBasliginiGuncelle();
        await AnaSayfaAcAsync();
        await OkunmamisBildirimSayisiniGuncelleAsync();
        _bildirimTimer.Start();
    }

    private async Task OkunmamisBildirimSayisiniGuncelleAsync()
    {
        if (IsDisposed || _bildirimKontrolEdiliyor || _oturum.AktifKullanici is null) return;
        _bildirimKontrolEdiliyor = true;
        try
        {
            var liste = await _servisler.Sosyal.BildirimleriGetirAsync(_oturum.AktifKullanici.KullaniciId);
            int yeniSayi = liste.Count(b => !b.OkunduMu);
            if (yeniSayi != _okunmamisBildirimSayisi)
            {
                _okunmamisBildirimSayisi = yeniSayi;
                _btnBildirim?.Invalidate();
            }
        }
        catch
        {
            // Arka plan bildirim yoklamasında hata kullanıcıyı engellemesin.
        }
        finally
        {
            _bildirimKontrolEdiliyor = false;
        }
    }

    private async Task AnaSayfaAcAsync()
    {
        _anaSayfa ??= new AnaSayfaKontrolu(
            _servisler.Ilan,
            _servisler.Kategori,
            _servisler.Teklif,
            _servisler.Sosyal,
            _servisler.Rapor,
            _oturum);

        IcerikGoster("Ana Sayfa", _anaSayfa);
        await _anaSayfa.YenileAsync();
    }

    private async Task MesajlarAcAsync()
    {
        _mesajlar ??= new MesajSiparisKontrolu(_servisler.Sosyal, _oturum, MesajSiparisBolumu.Mesajlar);
        IcerikGoster("Mesajlar", _mesajlar);
        await _mesajlar.YenileAsync();
    }

    private async Task SiparislerAcAsync()
    {
        _siparisler ??= new MesajSiparisKontrolu(_servisler.Sosyal, _oturum, MesajSiparisBolumu.Siparisler);
        IcerikGoster("Siparişlerim", _siparisler);
        await _siparisler.YenileAsync();
    }

    private async Task TekliflerAcAsync()
    {
        _teklifler ??= new TeklifEslesmeKontrolu(
            _servisler.Teklif,
            _servisler.Ilan,
            _servisler.Kategori,
            _servisler.Sosyal,
            _servisler.Rapor,
            _oturum);

        IcerikGoster("Teklifler", _teklifler);
        await _teklifler.YenileAsync();
    }

    private async Task FavorilerAcAsync()
    {
        _favoriler ??= new FavoriBildirimKontrolu(
            _servisler.Sosyal,
            _servisler.Ilan,
            _servisler.Kategori,
            _servisler.Teklif,
            _servisler.Rapor,
            _oturum,
            FavoriBildirimBolumu.Favoriler);

        IcerikGoster("Favorilerim", _favoriler);
        await _favoriler.YenileAsync();
        await OkunmamisBildirimSayisiniGuncelleAsync();
    }

    private async Task BildirimlerAcAsync()
    {
        if (_bildirimler is null)
        {
            _bildirimler = new FavoriBildirimKontrolu(
                _servisler.Sosyal,
                _servisler.Ilan,
                _servisler.Kategori,
                _servisler.Teklif,
                _servisler.Rapor,
                _oturum,
                FavoriBildirimBolumu.Bildirimler);
            _bildirimler.BildirimlerGuncellendi += async (_, _) => await OkunmamisBildirimSayisiniGuncelleAsync();
        }

        IcerikGoster("Bildirimlerim", _bildirimler);
        await _bildirimler.YenileAsync();
        await OkunmamisBildirimSayisiniGuncelleAsync();
    }

    private async Task SiralamaAcAsync()
    {
        _siralama ??= new SaticiSiralamasiKontrolu(_servisler.Rapor, _servisler.Ilan, _servisler.Sosyal);
        IcerikGoster("Satıcı Sıralaması", _siralama);
        await _siralama.YenileAsync();
    }

    private async Task ProfilAcAsync()
    {
        _profil ??= new ProfilKontrolu(
            _servisler.Kullanici,
            _servisler.Ilan,
            _servisler.Kategori,
            _servisler.Teklif,
            _servisler.Sosyal,
            _servisler.Rapor,
            _oturum,
            KullaniciBasliginiGuncelle);

        IcerikGoster("Profilim", _profil);
        await _profil.YenileAsync();
    }

    private async Task YoneticiAcAsync()
    {
        if (!_oturum.YoneticiMi)
            return;

        _yonetici ??= new YoneticiPaneliKontrolu(_servisler.Rapor, _servisler.Ilan, _oturum);
        IcerikGoster("Yönetim Paneli", _yonetici);
        await _yonetici.YenileAsync();
    }

    private void IcerikGoster(string baslik, Control kontrol)
    {
        _lblSayfaBaslik.Text = baslik;
        _icerikAlani.Controls.Clear();
        kontrol.Dock = DockStyle.Fill;
        _icerikAlani.Controls.Add(kontrol);
        _icerikAlani.PerformLayout();
    }

    private void KullaniciBasliginiGuncelle()
    {
        var k = _oturum.AktifKullanici;
        if (k is null)
        {
            _lblAktifKullanici.Text = "Misafir";
            _solAltKart.Invalidate();
            return;
        }

        string rol = _oturum.YoneticiMi ? "Yönetici" : "Öğrenci";
        _lblAktifKullanici.Text = $"{k.AdSoyad}  •  {rol}";
        _lblAktifKullanici.Invalidate();
        _solAltKart.Invalidate();
        if (_lblAktifKullanici.Parent is Control ustBar)
            KullaniciRozetiniKonumlandir(ustBar);
    }

    private void KullaniciRozetiniKonumlandir(Control ustBar)
    {
        const int sagBosluk = 26;
        const int enFazlaGenislik = 250;
        const int enAzGenislik = 140;

        int baslikSagi = Math.Max(_lblSayfaBaslik.Right, _lblSayfaAltBaslik.Right);
        int temaPayi = _temaSecici.Width + 14;
        int kullanilabilir = ustBar.ClientSize.Width - baslikSagi - sagBosluk - 16 - temaPayi;

        int ortalaY = Math.Max(0, (ustBar.ClientSize.Height - 34) / 2);

        if (kullanilabilir >= enAzGenislik)
        {
            int genislik = Math.Min(enFazlaGenislik, kullanilabilir);
            _lblAktifKullanici.Width = genislik;
            _lblAktifKullanici.Height = 34;
            _lblAktifKullanici.Left = ustBar.ClientSize.Width - genislik - sagBosluk;
            _lblAktifKullanici.Top = ortalaY;
            _lblAktifKullanici.Visible = true;

            _temaSecici.Left = _lblAktifKullanici.Left - _temaSecici.Width - 12;
            _temaSecici.Top = ortalaY;
            _temaSecici.Visible = true;
        }
        else
        {
            _lblAktifKullanici.Visible = false;
            _temaSecici.Left = Math.Max(baslikSagi + 12, ustBar.ClientSize.Width - _temaSecici.Width - sagBosluk);
            _temaSecici.Top = ortalaY;
            _temaSecici.Visible = ustBar.ClientSize.Width - baslikSagi > _temaSecici.Width + 24;
        }
    }

    /// <summary>
    /// Sol menüyü daraltıp genişleten, anti-aliased vektörel kenar çubuğu simgeli özel buton.
    /// Region kırpması kullanmadığı için tüm DPI ve tema modlarında pürüzsüz çizilir.
    /// </summary>
    private sealed class MenuGecisButonu : Control
    {
        private bool _hover;
        private bool _basili;
        private bool _menuAcik = true;

        public MenuGecisButonu()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.UserPaint |
                ControlStyles.SupportsTransparentBackColor |
                ControlStyles.ResizeRedraw,
                true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            TabStop = false;
        }

        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public bool MenuAcik
        {
            get => _menuAcik;
            set
            {
                if (_menuAcik == value) return;
                _menuAcik = value;
                Invalidate();
            }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _hover = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hover = false;
            _basili = false;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                _basili = true;
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            _basili = false;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            var kutu = new RectangleF(1.5f, 1.5f, Width - 3f, Height - 3f);
            using var yol = YuvarlakKartPanel.YuvarlakDikdortgenYolu(Rectangle.Round(kutu), 10);

            int alfa = _basili ? 84 : (_hover ? 52 : 22);
            using (var dolgu = new SolidBrush(Color.FromArgb(alfa, 255, 255, 255)))
                g.FillPath(dolgu, yol);

            Color kenarRengi = _hover ? TemaRenkleri.VurguIkincil : Color.FromArgb(60, 255, 255, 255);
            using (var kenar = new Pen(kenarRengi, _hover ? 1.3f : 1.0f))
                g.DrawPath(kenar, yol);

            // Vektörel panel + yön oku simgesi
            float cx = Width / 2f;
            float cy = Height / 2f;
            float frameW = 18f;
            float frameH = 14f;
            var cerceve = new RectangleF(cx - frameW / 2f, cy - frameH / 2f, frameW, frameH);

            using var kalem = new Pen(Color.FromArgb(_hover ? 255 : 228, 255, 255, 255), 1.65f)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round,
                LineJoin = LineJoin.Round
            };

            using var cerceveYol = YuvarlakKartPanel.YuvarlakDikdortgenYolu(Rectangle.Round(cerceve), 3);
            g.DrawPath(kalem, cerceveYol);

            // Sol bölme çizgisi
            float bolmeX = cerceve.Left + 5.5f;
            g.DrawLine(kalem, bolmeX, cerceve.Top + 1f, bolmeX, cerceve.Bottom - 1f);

            // Yön oku (açıkken sola daralt ‹, kapalıyken sağa genişlet ›)
            float okCx = (bolmeX + cerceve.Right) / 2f + 0.5f;
            float okH = 3.2f;
            if (_menuAcik)
            {
                g.DrawLine(kalem, okCx + 1.8f, cy - okH, okCx - 1.5f, cy);
                g.DrawLine(kalem, okCx - 1.5f, cy, okCx + 1.8f, cy + okH);
            }
            else
            {
                g.DrawLine(kalem, okCx - 1.5f, cy - okH, okCx + 1.8f, cy);
                g.DrawLine(kalem, okCx + 1.8f, cy, okCx - 1.5f, cy + okH);
            }
        }
    }
}
