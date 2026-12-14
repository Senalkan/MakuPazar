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
    private readonly SekmeButonu _tabGiris = new();
    private readonly SekmeButonu _tabKayit = new();
    private readonly Panel _tabAltCizgi = new();
    private readonly YuvarlakKartPanel _kart = new();
    private readonly TemaSeciciKontrol _temaSecici = new();
    private bool _simulasyonAcik;

    private const int GIRIS_KART_YUKSEKLIGI = 424;
    private const int KAYIT_KART_YUKSEKLIGI = 490;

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
        // Sol marka rayi: sade, sadece kimlik ve tek satirlik vaat
        var solRay = new CiftTamponluPanel
        {
            Dock = DockStyle.Left,
            Width = 336
        };
        solRay.Paint += SolRayiCiz;

        var logoKutusu = new CiftTamponluPanel
        {
            Location = new Point(36, 58),
            Size = new Size(56, 56),
            BackColor = Color.Transparent
        };
        logoKutusu.Paint += (_, e) => LogoIsaretiCiz(e.Graphics, logoKutusu.ClientRectangle);

        var lblMarka = new Label
        {
            Text = "MaküPazar",
            Font = TemaRenkleri.BaslikFont(23f),
            ForeColor = Color.White,
            BackColor = Color.Transparent,
            Location = new Point(34, 128),
            AutoSize = true
        };

        var lblSlogan = new Label
        {
            Text = "Kampüste al, sat, paylaş.",
            Font = TemaRenkleri.GovdeFont(11.5f),
            ForeColor = Color.FromArgb(203, 213, 225),
            BackColor = Color.Transparent,
            Location = new Point(36, 178),
            AutoSize = true
        };

        var lblAciklama = new Label
        {
            Text = "Öğrenci numaranla giriş yap,\nikinci el ilanlarını keşfet.",
            Font = TemaRenkleri.GovdeFont(9.5f),
            ForeColor = Color.FromArgb(190, 204, 224),
            BackColor = Color.Transparent,
            Location = new Point(36, 208),
            Size = new Size(264, 46)
        };

        var neonVitrin = new NeonVitrinAnimasyonu
        {
            Location = new Point(36, 278),
            Size = new Size(264, 236)
        };

        var altBilgi = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 74,
            BackColor = Color.Transparent
        };

        var altCizgi = new Panel
        {
            Location = new Point(36, 18),
            Size = new Size(264, 1),
            BackColor = Color.FromArgb(40, 48, 78)
        };

        var lblAltBilgi = new Label
        {
            Text = "MAKÜ · Kampüs İçi İkinci El Platformu",
            Font = TemaRenkleri.KucukFont(8.5f),
            ForeColor = Color.FromArgb(124, 136, 166),
            BackColor = Color.Transparent,
            Location = new Point(36, 30),
            AutoSize = true
        };

        altBilgi.Controls.Add(altCizgi);
        altBilgi.Controls.Add(lblAltBilgi);

        solRay.Controls.Add(logoKutusu);
        solRay.Controls.Add(lblMarka);
        solRay.Controls.Add(lblSlogan);
        solRay.Controls.Add(lblAciklama);
        solRay.Controls.Add(neonVitrin);
        solRay.Controls.Add(altBilgi);

        // Sag Form Alani
        _sagIcerik.Dock = DockStyle.Fill;
        _sagIcerik.BackColor = TemaRenkleri.ArkaPlan;
        _sagIcerik.Padding = new Padding(36, 24, 36, 24);

        var kart = _kart;
        kart.Location = new Point(76, 26);
        kart.Size = new Size(512, GIRIS_KART_YUKSEKLIGI);
        kart.Padding = new Padding(28);
        kart.KartRengi = TemaRenkleri.KartArkaPlan;
        kart.KenarlikRengi = TemaRenkleri.Kenarlik;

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
        _girisPaneli.Size = new Size(456, 340);
        _girisPaneli.BackColor = TemaRenkleri.KartArkaPlan;

        var lblGirisAciklama = new Label
        {
            Text = "Öğrenci numaranız ve şifrenizle giriş yapın.\nDemo için 'Demo Öğrenci Kaydı' sekmesini kullanın.",
            Font = TemaRenkleri.GovdeFont(9.5f),
            ForeColor = TemaRenkleri.MetinSoluk,
            Location = new Point(0, 4),
            Size = new Size(452, 44)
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
            Text = "Demo hesabınız yoksa yukarıdaki sekmeden oluşturabilirsiniz.",
            Font = TemaRenkleri.KucukFont(8.75f),
            ForeColor = TemaRenkleri.MetinSoluk,
            Location = new Point(0, 292),
            Size = new Size(452, 24)
        };

        _girisPaneli.Controls.Add(lblGirisAciklama);
        _girisPaneli.Controls.Add(_btnGiris);
        _girisPaneli.Controls.Add(lblSimulasyonIpucu);

        // Okul DB Simulasyonu Paneli
        _kayitPaneli.Location = new Point(28, 80);
        _kayitPaneli.Size = new Size(456, 400);
        _kayitPaneli.BackColor = TemaRenkleri.KartArkaPlan;
        _kayitPaneli.Visible = false;

        var lblSimAciklama = new Label
        {
            Text = "Okul sistemi bağlı olmadığı için bu sekme demo kayıt oluşturur. Öğrenci numarası zorunludur; profil bilgileri sonradan değiştirilemez.",
            Font = TemaRenkleri.KucukFont(8.75f),
            ForeColor = TemaRenkleri.MetinSoluk,
            Location = new Point(0, 0),
            Size = new Size(452, 44)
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

        _sagIcerik.Controls.Add(_temaSecici);
        _sagIcerik.Controls.Add(kart);

        _sagIcerik.Resize += (_, _) =>
        {
            KartiOrtala();
            _temaSecici.Location = new Point(Math.Max(16, _sagIcerik.ClientSize.Width - _temaSecici.Width - 20), 14);
        };

        TemaRenkleri.TemaDegisti += GirisTemasiDegisti;
        FormClosed += (_, _) => TemaRenkleri.TemaDegisti -= GirisTemasiDegisti;

        Controls.Add(_sagIcerik);
        Controls.Add(solRay);

        KartiOrtala();
        _temaSecici.Location = new Point(Math.Max(16, _sagIcerik.ClientSize.Width - _temaSecici.Width - 20), 14);

        AcceptButton = _btnGiris;
    }

    private void GirisTemasiDegisti(object? sender, EventArgs e)
    {
        if (IsDisposed) return;
        SekmeButonunuBicimlendir(_tabGiris, !_simulasyonAcik);
        SekmeButonunuBicimlendir(_tabKayit, _simulasyonAcik);
        _tabAltCizgi.BackColor = TemaRenkleri.Mor;
        Invalidate(true);
    }

    /// <summary>
    /// Form kartini sag alanda yatay ve dikey olarak ortalar.
    /// </summary>
    private void KartiOrtala()
    {
        if (_kart.Parent is null) return;

        _kart.Left = Math.Max(0, (_sagIcerik.ClientSize.Width - _kart.Width) / 2);
        _kart.Top = Math.Max(54, (_sagIcerik.ClientSize.Height - _kart.Height) / 2 + 12);
    }

    /// <summary>
    /// Sol marka rayinin arka planini cizer: aktif temaya uygun dikey gradyan ve yumusak isiltilar.
    /// </summary>
    private static void SolRayiCiz(object? gonderen, PaintEventArgs e)
    {
        if (gonderen is not Control ray) return;

        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var alan = ray.ClientRectangle;
        if (alan.Width <= 0 || alan.Height <= 0) return;

        using (var zemin = new LinearGradientBrush(
                   alan,
                   TemaRenkleri.RayUstRenk,
                   TemaRenkleri.RayAltRenk,
                   LinearGradientMode.Vertical))
        {
            g.FillRectangle(zemin, alan);
        }

        // Alt koseye yayilan yumusak isilti (Pembe-Yesil temada zumrut yesili isilti)
        using (var isiltiYolu = new GraphicsPath())
        {
            isiltiYolu.AddEllipse(-160, alan.Height - 260, 420, 420);
            using var isiltiFircasi = new PathGradientBrush(isiltiYolu)
            {
                CenterColor = Color.FromArgb(80, TemaRenkleri.VurguIkincil),
                SurroundColors = new[] { Color.FromArgb(0, TemaRenkleri.VurguIkincil) }
            };
            g.FillPath(isiltiFircasi, isiltiYolu);
        }

        // Ust koseye ikinci tema isiltisi
        using (var ustIsilti = new GraphicsPath())
        {
            ustIsilti.AddEllipse(alan.Width - 200, -180, 360, 360);
            using var ustFirca = new PathGradientBrush(ustIsilti)
            {
                CenterColor = Color.FromArgb(62, TemaRenkleri.Mor),
                SurroundColors = new[] { Color.FromArgb(0, TemaRenkleri.Mor) }
            };
            g.FillPath(ustFirca, ustIsilti);
        }

        using var ayirici = new Pen(TemaRenkleri.Kenarlik);
        g.DrawLine(ayirici, alan.Width - 1, 0, alan.Width - 1, alan.Height);
    }

    /// <summary>
    /// Marka logosu: gradyanli yuvarlatilmis kare icinde "M" harfi.
    /// </summary>
    private static void LogoIsaretiCiz(Graphics g, Rectangle alan)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var kutu = new Rectangle(alan.X + 1, alan.Y + 1, alan.Width - 3, alan.Height - 3);
        using var yol = YuvarlakKartPanel.YuvarlakDikdortgenYolu(kutu, 16);

        using (var firca = new LinearGradientBrush(
                   kutu,
                   TemaRenkleri.Mor,
                   TemaRenkleri.VurguIkincil,
                   LinearGradientMode.ForwardDiagonal))
        {
            g.FillPath(firca, yol);
        }

        using var yazi = new Font("Segoe UI", 20f, FontStyle.Bold, GraphicsUnit.Point);
        var olcum = g.MeasureString("M", yazi);
        g.DrawString(
            "M",
            yazi,
            Brushes.White,
            alan.X + (alan.Width - olcum.Width) / 2f,
            alan.Y + (alan.Height - olcum.Height) / 2f - 1);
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
        _simulasyonAcik = simulasyonSekmesi;
        _girisPaneli.Visible = !simulasyonSekmesi;
        _kayitPaneli.Visible = simulasyonSekmesi;

        SekmeButonunuBicimlendir(_tabGiris, !simulasyonSekmesi);
        SekmeButonunuBicimlendir(_tabKayit, simulasyonSekmesi);

        _tabAltCizgi.Left = simulasyonSekmesi ? 258 : 28;
        AcceptButton = simulasyonSekmesi ? _btnKayit : _btnGiris;

        _kart.Height = simulasyonSekmesi ? KAYIT_KART_YUKSEKLIGI : GIRIS_KART_YUKSEKLIGI;
        KartiOrtala();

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
            Program.HataKaydet(ex);
            ToastBildirim.Goster(
                this,
                "Bağlantı Hatası",
                "Giriş sırasında beklenmeyen bir hata oluştu. Lütfen tekrar deneyin.",
                basarili: false);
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
            Program.HataKaydet(ex);
            ToastBildirim.Goster(
                this,
                "Bağlantı Hatası",
                "Kayıt sırasında beklenmeyen bir hata oluştu. Lütfen tekrar deneyin.",
                basarili: false);
        }
        finally
        {
            _btnKayit.Enabled = true;
        }
    }

    /// <summary>
    /// Sekme basligi olarak kullanilan, klavye odagi almayan buton (odak cercevesi cizilmez).
    /// </summary>
    private sealed class SekmeButonu : Button
    {
        public SekmeButonu()
        {
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;
        }

        protected override bool ShowFocusCues => false;
    }
}
