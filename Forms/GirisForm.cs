using System.Drawing.Drawing2D;
using MakuPazar.Core.Models;
using MakuPazar.Core.Services;
using MakuPazar.WinForms.UI;

namespace MakuPazar.WinForms;

/// <summary>
/// Öğrenci numarası ile giriş ve okul veritabanı bağlanana kadar kullanılan
/// demo öğrenci kaydı ekranı (Dark Tema).
/// </summary>
public sealed class GirisForm : Form
{
    private readonly KullaniciServisi _kullaniciServisi;
    private readonly OturumBaglami _oturum;
    private readonly string _varsayilanUniversite;

    private readonly CiftTamponluPanel _sagIcerik = new();
    private readonly Panel _girisPaneli = new();
    private readonly Panel _kayitPaneli = new();
    private readonly Button _tabGiris = new();
    private readonly Button _tabKayit = new();
    private readonly Panel _tabAltCizgi = new();
    private readonly Label _lblPlatformNotu = new();

    // Giris alanlari
    private readonly TextBox _txtGirisKimlik = new();
    private readonly TextBox _txtGirisSifre = new();
    private readonly ModernButon _btnGiris = new();

    // Demo öğrenci tanımlama alanları (okul veritabanı bağlanana kadar)
    private readonly TextBox _txtKayitAd = new();
    private readonly TextBox _txtKayitOgrNo = new();
    private readonly TextBox _txtKayitEposta = new();
    private readonly TextBox _txtKayitUni = new();
    private readonly TextBox _txtKayitBolum = new();
    private readonly TextBox _txtKayitSifre = new();
    private readonly ModernButon _btnKayit = new();

    public GirisForm(
        KullaniciServisi kullaniciServisi,
        OturumBaglami oturum,
        string varsayilanUniversite)
    {
        _kullaniciServisi = kullaniciServisi;
        _oturum = oturum;
        _varsayilanUniversite = varsayilanUniversite;

        Text = "MaküPazar — Öğrenci Girişi";
        Size = new Size(1000, 650);
        MinimumSize = new Size(940, 620);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        BackColor = TemaRenkleri.ArkaPlan;

        ArayuzuOlustur();

        Load += (_, _) => AnimasyonYardimcisi.FormOpaklikGirisi(this, 240);
    }

    private void ArayuzuOlustur()
    {
        // Sol Hero Panel
        var solHero = new CiftTamponluPanel
        {
            Dock = DockStyle.Left,
            Width = 380,
            Padding = new Padding(34)
        };
        solHero.Paint += (_, e) =>
        {
            using var firca = new LinearGradientBrush(
                solHero.ClientRectangle,
                TemaRenkleri.Lacivert,
                Color.FromArgb(46, 38, 118),
                LinearGradientMode.ForwardDiagonal);
            e.Graphics.FillRectangle(firca, solHero.ClientRectangle);
        };

        var lblLogo = new Label
        {
            Text = "MaküPazar",
            Font = TemaRenkleri.BaslikFont(26f),
            ForeColor = Color.White,
            BackColor = Color.Transparent,
            Location = new Point(34, 54),
            AutoSize = true
        };

        var lblSlogan = new Label
        {
            Text = "Üniversite portalıyla bütünleşik\nikinci el alışveriş ve\nihtiyaç ilanları modülü.",
            Font = TemaRenkleri.GovdeFont(11.5f),
            ForeColor = Color.FromArgb(203, 213, 225),
            BackColor = Color.Transparent,
            Location = new Point(36, 114),
            Size = new Size(310, 88)
        };

        var lblOzellikler = new Label
        {
            Text = "• Öğrenci numarası ile güvenli giriş\n" +
                   "• Okul Bilgi Sistemi (OBS) uyumlu profil\n" +
                   "• Kampüs içi elden teslim güveni\n" +
                   "• İkinci el alışveriş ve ihtiyaç ilanları",
            Font = TemaRenkleri.GovdeFont(10f),
            ForeColor = Color.FromArgb(165, 180, 210),
            BackColor = Color.Transparent,
            Location = new Point(36, 228),
            Size = new Size(315, 130)
        };

        _lblPlatformNotu.Text = "MAKÜ Kampüs İkinci El & İhtiyaç Platformu";
        _lblPlatformNotu.Font = TemaRenkleri.KucukFont(9f);
        _lblPlatformNotu.ForeColor = TemaRenkleri.MetinSoluk;
        _lblPlatformNotu.BackColor = TemaRenkleri.KartArkaPlan;
        _lblPlatformNotu.AutoSize = true;
        _lblPlatformNotu.Padding = new Padding(12, 6, 12, 6);
        _lblPlatformNotu.Location = new Point(36, 526);

        solHero.Controls.Add(lblLogo);
        solHero.Controls.Add(lblSlogan);
        solHero.Controls.Add(lblOzellikler);
        solHero.Controls.Add(_lblPlatformNotu);

        // Sag Form Alani
        _sagIcerik.Dock = DockStyle.Fill;
        _sagIcerik.BackColor = TemaRenkleri.ArkaPlan;
        _sagIcerik.Padding = new Padding(36, 24, 36, 24);

        var kart = new YuvarlakKartPanel
        {
            Location = new Point(42, 24),
            Size = new Size(512, 558),
            Padding = new Padding(28),
            KartRengi = TemaRenkleri.KartArkaPlan,
            KenarlikRengi = TemaRenkleri.Kenarlik
        };

        // Sekme Basliklari
        _tabGiris.Text = "Öğrenci Girişi";
        _tabGiris.Location = new Point(28, 22);
        _tabGiris.Size = new Size(222, 40);
        SekmeButonunuBicimlendir(_tabGiris, aktif: true);
        _tabGiris.Click += (_, _) => SekmeDegistir(simulasyonSekmesi: false);

        _tabKayit.Text = "Demo Öğrenci Kaydı";
        _tabKayit.Location = new Point(258, 22);
        _tabKayit.Size = new Size(222, 40);
        SekmeButonunuBicimlendir(_tabKayit, aktif: false);
        _tabKayit.Click += (_, _) => SekmeDegistir(simulasyonSekmesi: true);

        _tabAltCizgi.Location = new Point(28, 64);
        _tabAltCizgi.Size = new Size(222, 3);
        _tabAltCizgi.BackColor = TemaRenkleri.Mor;

        // Giris Paneli
        _girisPaneli.Location = new Point(28, 86);
        _girisPaneli.Size = new Size(456, 440);
        _girisPaneli.BackColor = TemaRenkleri.KartArkaPlan;

        var lblGirisAciklama = new Label
        {
            Text = "Öğrenci numaranız ve şifrenizle giriş yapın.\nDemo sunumunda aşağıdaki demo kayıt sekmesini kullanabilirsiniz.",
            Font = TemaRenkleri.GovdeFont(9.5f),
            ForeColor = TemaRenkleri.MetinSoluk,
            Location = new Point(0, 4),
            Size = new Size(450, 42)
        };

        AlanEkle(_girisPaneli, "Öğrenci Numarası *", _txtGirisKimlik, 0, 58, 452);
        _txtGirisKimlik.PlaceholderText = "Örn: 2412503022";
        AlanEkle(_girisPaneli, "Şifre *", _txtGirisSifre, 0, 138, 452, sifre: true);

        _btnGiris.Text = "Giriş Yap";
        _btnGiris.Size = new Size(452, 46);
        _btnGiris.Location = new Point(0, 232);
        _btnGiris.Click += async (_, _) => await GirisYapAsync();

        var lblSimulasyonIpucu = new Label
        {
            Text = "Henüz tanımlı bir demo öğrenciniz yoksa üstten 'Demo Öğrenci Kaydı' sekmesini kullanın.",
            Font = TemaRenkleri.KucukFont(8.75f),
            ForeColor = TemaRenkleri.MetinSoluk,
            Location = new Point(0, 294),
            Size = new Size(452, 32)
        };

        _girisPaneli.Controls.Add(lblGirisAciklama);
        _girisPaneli.Controls.Add(_btnGiris);
        _girisPaneli.Controls.Add(lblSimulasyonIpucu);

        // Okul DB Simulasyonu Paneli
        _kayitPaneli.Location = new Point(28, 80);
        _kayitPaneli.Size = new Size(456, 456);
        _kayitPaneli.BackColor = TemaRenkleri.KartArkaPlan;
        _kayitPaneli.Visible = false;

        var lblSimAciklama = new Label
        {
            Text = "Okul sistemi henüz bağlı olmadığı için bu sekme, sunumda kullanılacak demo öğrenci kaydını oluşturur. Öğrenci numarası zorunludur; profil bilgileri sonradan değiştirilemez.",
            Font = TemaRenkleri.KucukFont(8.75f),
            ForeColor = TemaRenkleri.MetinSoluk,
            Location = new Point(0, 0),
            Size = new Size(452, 36)
        };

        AlanEkle(_kayitPaneli, "Öğrenci Numarası *", _txtKayitOgrNo, 0, 44, 218);
        AlanEkle(_kayitPaneli, "Ad Soyad *", _txtKayitAd, 234, 44, 218);
        AlanEkle(_kayitPaneli, "Üniversite E-postası *", _txtKayitEposta, 0, 116, 452);
        AlanEkle(_kayitPaneli, "Üniversite *", _txtKayitUni, 0, 188, 452);
        _txtKayitUni.Text = _varsayilanUniversite;
        AlanEkle(_kayitPaneli, "Bölüm *", _txtKayitBolum, 0, 260, 218);
        AlanEkle(_kayitPaneli, "Şifre (min. 6) *", _txtKayitSifre, 234, 260, 218, sifre: true);

        _btnKayit.Text = "Demo Kaydı Oluştur ve Gir";
        _btnKayit.Size = new Size(452, 46);
        _btnKayit.Location = new Point(0, 344);
        _btnKayit.Click += async (_, _) => await KayitOlAsync();

        _kayitPaneli.Controls.Add(lblSimAciklama);
        _kayitPaneli.Controls.Add(_btnKayit);

        kart.Controls.Add(_tabGiris);
        kart.Controls.Add(_tabKayit);
        kart.Controls.Add(_tabAltCizgi);
        kart.Controls.Add(_girisPaneli);
        kart.Controls.Add(_kayitPaneli);

        _sagIcerik.Controls.Add(kart);
        Controls.Add(_sagIcerik);
        Controls.Add(solHero);

        AcceptButton = _btnGiris;
    }

    private static void SekmeButonunuBicimlendir(Button btn, bool aktif)
    {
        btn.FlatStyle = FlatStyle.Flat;
        btn.FlatAppearance.BorderSize = 0;
        btn.BackColor = TemaRenkleri.KartArkaPlan;
        btn.ForeColor = aktif ? TemaRenkleri.Mor : TemaRenkleri.MetinSoluk;
        btn.Font = TemaRenkleri.AltBaslikFont(10.5f);
        btn.Cursor = Cursors.Hand;
    }

    private void SekmeDegistir(bool simulasyonSekmesi)
    {
        _girisPaneli.Visible = !simulasyonSekmesi;
        _kayitPaneli.Visible = simulasyonSekmesi;

        SekmeButonunuBicimlendir(_tabGiris, !simulasyonSekmesi);
        SekmeButonunuBicimlendir(_tabKayit, simulasyonSekmesi);

        _tabAltCizgi.Left = simulasyonSekmesi ? 258 : 28;
        AcceptButton = simulasyonSekmesi ? _btnKayit : _btnGiris;

        Control hedef = simulasyonSekmesi ? _kayitPaneli : _girisPaneli;
        AnimasyonYardimcisi.YukariKaymaGirisi(hedef, simulasyonSekmesi ? 80 : 86, 14, 180);
    }

    private static void AlanEkle(Control sahip, string etiket, TextBox kutu, int x, int y, int genislik, bool sifre = false)
    {
        var lbl = new Label
        {
            Text = etiket,
            Font = TemaRenkleri.AltBaslikFont(9f),
            ForeColor = TemaRenkleri.MetinKoyu,
            Location = new Point(x, y),
            AutoSize = true
        };

        kutu.Font = TemaRenkleri.GovdeFont(10.5f);
        kutu.BorderStyle = BorderStyle.FixedSingle;
        kutu.BackColor = TemaRenkleri.GirdiArkaPlan;
        kutu.ForeColor = TemaRenkleri.MetinKoyu;
        kutu.Location = new Point(x, y + 22);
        kutu.Size = new Size(genislik, 30);
        kutu.UseSystemPasswordChar = sifre;

        sahip.Controls.Add(lbl);
        sahip.Controls.Add(kutu);
    }

    private async Task GirisYapAsync()
    {
        _btnGiris.Enabled = false;
        try
        {
            var sonuc = await _kullaniciServisi.GirisYapAsync(_txtGirisKimlik.Text, _txtGirisSifre.Text);
            if (!sonuc.Basarili || sonuc.Veri is null)
            {
                ToastBildirim.Goster(this, "Giriş Başarısız", sonuc.Mesaj, basarili: false);
                return;
            }

            _oturum.OturumAc(sonuc.Veri);
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            ToastBildirim.Goster(this, "Bağlantı Hatası", ex.Message, basarili: false);
        }
        finally
        {
            _btnGiris.Enabled = true;
        }
    }

    private async Task KayitOlAsync()
    {
        _btnKayit.Enabled = false;
        try
        {
            var sonuc = await _kullaniciServisi.KayitOlAsync(new KullaniciKayitIstegi
            {
                AdSoyad = _txtKayitAd.Text,
                OgrenciNo = _txtKayitOgrNo.Text,
                Eposta = _txtKayitEposta.Text,
                Universite = _txtKayitUni.Text,
                Bolum = _txtKayitBolum.Text,
                Sifre = _txtKayitSifre.Text
            });

            if (!sonuc.Basarili || sonuc.Veri is null)
            {
                ToastBildirim.Goster(this, "Kayıt Başarısız", sonuc.Mesaj, basarili: false);
                return;
            }

            ToastBildirim.Goster(this, "Simüle Kayıt Tamamlandı", "Öğrenci profili oluşturuldu, giriş yapılıyor...", basarili: true);
            _oturum.OturumAc(sonuc.Veri);
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            ToastBildirim.Goster(this, "Bağlantı Hatası", ex.Message, basarili: false);
        }
        finally
        {
            _btnKayit.Enabled = true;
        }
    }
}
