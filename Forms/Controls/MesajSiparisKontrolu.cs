using System.Drawing.Drawing2D;
using MakuPazar.Core.Models;
using MakuPazar.Core.Services;
using MakuPazar.WinForms.UI;

namespace MakuPazar.WinForms.Controls;

/// <summary>Ekranın hangi bölümünün gösterileceğini belirtir.</summary>
public enum MesajSiparisBolumu
{
    Mesajlar,
    Siparisler
}

/// <summary>
/// Ogrenciler arasi Mesajlasma veya Siparis/Elden Teslim Yonetimi ekrani.
/// Her bölüm kendi menü girişinden ayrı bir ekran olarak açılır; iki bölüm
/// aynı ekranda karışmaz. Sattıgı ürün değerlendirme yok - sadece alan
/// tarafı puanlayabilir.
/// </summary>
public sealed class MesajSiparisKontrolu : UserControl
{
    private const string SiparisBilgiVarsayilan =
        "Satışın geçerli olması için alıcı ve satıcı karşılıklı onay vermelidir. " +
        "Satıcı 15 gün içinde onaylamazsa sipariş otomatik onaylanır. " +
        "Alıcı, teslimden sonra satıcıyı 5 yıldız üzerinden puanlayabilir.";

    private readonly SiparisVeMesajServisi _servis;
    private readonly OturumBaglami _oturum;

    private readonly ListBox _lstKisiler = new();
    private readonly NeonBosDurum _kisilerBos = new()
    {
        Simge = BosDurumSimgesi.Sohbet,
        Baslik = "Henüz sohbet yok",
        AltBaslik = "Soldan bir öğrenci seçerek yazışmayı görüntüleyin.",
        BackColor = TemaRenkleri.KartArkaPlan,
        Dock = DockStyle.Fill
    };

    private readonly ListBox _lstMesajlar = new();
    private readonly NeonBosDurum _mesajBos = new()
    {
        Simge = BosDurumSimgesi.Sohbet,
        Baslik = "Henüz mesaj yok",
        AltBaslik = "Bir öğrenci seçerek yazışmaya başlayın.",
        BackColor = TemaRenkleri.GirdiArkaPlan,
        Dock = DockStyle.Fill
    };

    private readonly TextBox _txtMesaj = new();
    private readonly ModernButon _btnGonder = new();

    private readonly DataGridView _dgvSiparisler = new();
    private readonly ModernButon _btnOnayla = new();
    private readonly ModernButon _btnTamamla = new();
    private readonly ModernButon _btnIptal = new();
    private readonly ModernButon _btnPuanla = new();
    private readonly Label _lblSiparisBilgi = new();
    private readonly Label _lblSohbetBaslik = new();
    private readonly MesajSiparisBolumu _bolum;

    private readonly NeonBosDurum _siparisBos = new()
    {
        Simge = BosDurumSimgesi.Kutu,
        Baslik = "Henüz sipariş yok",
        AltBaslik = "Bir ilanda anlaşma sağlandığında siparişlerin burada listelenir.",
        Dock = DockStyle.Fill
    };

    private IReadOnlyList<SohbetKisisi> _kisiler = Array.Empty<SohbetKisisi>();
    private IReadOnlyList<Siparis> _siparisler = Array.Empty<Siparis>();
    private int? _seciliKarsiTarafId;

    public MesajSiparisKontrolu(
        SiparisVeMesajServisi servis,
        OturumBaglami oturum,
        MesajSiparisBolumu bolum = MesajSiparisBolumu.Mesajlar)
    {
        _servis = servis;
        _oturum = oturum;
        _bolum = bolum;

        Dock = DockStyle.Fill;
        BackColor = TemaRenkleri.ArkaPlan;
        Padding = new Padding(22);

        ArayuzuOlustur();
    }

    private void ArayuzuOlustur()
    {
        // Bölümler artık sekmelerle değil, ayrı ekranlar olarak açılır.
        Panel? mesajSayfasi = null;
        Panel? siparisSayfasi = null;

        if (_bolum == MesajSiparisBolumu.Mesajlar)
        {
            mesajSayfasi = new Panel { Dock = DockStyle.Fill, BackColor = TemaRenkleri.ArkaPlan };
            Controls.Add(mesajSayfasi);
        }
        else
        {
            siparisSayfasi = new Panel { Dock = DockStyle.Fill, BackColor = TemaRenkleri.ArkaPlan };
            Controls.Add(siparisSayfasi);
        }

        // ------------------------------------------------------ Mesajlasma Gorunumu
        var mesajIzgara = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = TemaRenkleri.ArkaPlan
        };
        mesajIzgara.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 318f));
        mesajIzgara.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

        var solKart = new YuvarlakKartPanel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 12, 0),
            Padding = new Padding(10, 4, 10, 10)
        };

        var sagKart = new YuvarlakKartPanel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0),
            Padding = new Padding(10, 4, 10, 10)
        };

        // --- SOL: Kişi Listesi ---
        _lstKisiler.Dock = DockStyle.Fill;
        _lstKisiler.BackColor = TemaRenkleri.KartArkaPlan;
        _lstKisiler.ForeColor = TemaRenkleri.MetinKoyu;
        _lstKisiler.BorderStyle = BorderStyle.None;
        _lstKisiler.Font = TemaRenkleri.GovdeFont(10f);
        _lstKisiler.DrawMode = DrawMode.OwnerDrawFixed;
        _lstKisiler.ItemHeight = 56;
        _lstKisiler.IntegralHeight = false;
        _lstKisiler.DrawItem += KisileriCiz;
        _lstKisiler.SelectedIndexChanged += async (_, _) => await KisiSecildiAsync();

        _kisilerBos.Dock = DockStyle.Fill;
        _kisilerBos.BringToFront();
        _kisilerBos.Visible = false;

        solKart.Controls.Add(_lstKisiler);
        solKart.Controls.Add(_kisilerBos);

        // Başlık
        _lblSohbetBaslik.Text = "Sohbet";
        _lblSohbetBaslik.Dock = DockStyle.Top;
        _lblSohbetBaslik.Height = 36;
        _lblSohbetBaslik.ForeColor = TemaRenkleri.MetinKoyu;
        _lblSohbetBaslik.Font = TemaRenkleri.AltBaslikFont(11f);
        _lblSohbetBaslik.Padding = new Padding(8, 0, 0, 0);
        _lblSohbetBaslik.TextAlign = ContentAlignment.MiddleLeft;
        solKart.Controls.Add(_lblSohbetBaslik);

        // --- SAĞ: Mesaj Listesi ---
        _lstMesajlar.Dock = DockStyle.Fill;
        _lstMesajlar.BackColor = TemaRenkleri.GirdiArkaPlan;
        _lstMesajlar.ForeColor = TemaRenkleri.MetinKoyu;
        _lstMesajlar.BorderStyle = BorderStyle.None;
        _lstMesajlar.Font = TemaRenkleri.GovdeFont(10f);
        _lstMesajlar.IntegralHeight = false;
        _lstMesajlar.DrawMode = DrawMode.OwnerDrawFixed;
        _lstMesajlar.ItemHeight = 48;
        _lstMesajlar.DrawItem += MesajlariCiz;

        _mesajBos.Dock = DockStyle.Fill;
        _mesajBos.BringToFront();
        _mesajBos.Visible = false;

        sagKart.Controls.Add(_lstMesajlar);
        sagKart.Controls.Add(_mesajBos);

        // Mesaj gönderimi
        var gonderBar = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 54,
            Padding = new Padding(6, 10, 6, 8),
            BackColor = TemaRenkleri.KartArkaPlan
        };

        _txtMesaj.PlaceholderText = "Mesajınızı yazın...";
        _txtMesaj.BackColor = TemaRenkleri.GirdiArkaPlan;
        _txtMesaj.ForeColor = TemaRenkleri.MetinKoyu;
        _txtMesaj.BorderStyle = BorderStyle.FixedSingle;
        _txtMesaj.Font = TemaRenkleri.GovdeFont(10f);
        _txtMesaj.Dock = DockStyle.Fill;

        _btnGonder.Text = "Gönder";
        _btnGonder.Width = 104;
        _btnGonder.Dock = DockStyle.Right;
        _btnGonder.Click += async (_, _) => await MesajGonderAsync();

        gonderBar.Controls.Add(_txtMesaj);
        gonderBar.Controls.Add(_btnGonder);

        sagKart.Controls.Add(gonderBar);

        mesajIzgara.Controls.Add(solKart, 0, 0);
        mesajIzgara.Controls.Add(sagKart, 1, 0);
        mesajSayfasi?.Controls.Add(mesajIzgara);

        // ------------------------------------------------------ Siparis Tablosu
        TabloStili.Uygula(_dgvSiparisler);
        _dgvSiparisler.Dock = DockStyle.Fill;
        _dgvSiparisler.ReadOnly = true;
        _dgvSiparisler.MultiSelect = false;
        _dgvSiparisler.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _dgvSiparisler.SelectionChanged += (_, _) => SiparisButonlariniGuncelle();

        // Karsilikli onay ve otomatik onay bilgisi
        _lblSiparisBilgi.Text = SiparisBilgiVarsayilan;
        _lblSiparisBilgi.Dock = DockStyle.Top;
        _lblSiparisBilgi.Height = 46;
        _lblSiparisBilgi.BackColor = TemaRenkleri.BilgiSeridiArka;
        _lblSiparisBilgi.ForeColor = TemaRenkleri.MetinKoyu;
        _lblSiparisBilgi.Font = TemaRenkleri.KucukFont(9f);
        _lblSiparisBilgi.Padding = new Padding(12, 4, 12, 4);
        _lblSiparisBilgi.TextAlign = ContentAlignment.MiddleLeft;
        _lblSiparisBilgi.Margin = new Padding(0, 0, 0, 8);

        // Sipariş toolbar - onay / teslim / puanla / iptal
        var siparisBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 92,
            BackColor = TemaRenkleri.KartArkaPlan,
            Padding = new Padding(0, 10, 0, 0),
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true
        };

        _btnOnayla.Text = "✔ Siparişi Onayla";
        _btnOnayla.Size = new Size(148, 36);
        _btnOnayla.NormalRenk = TemaRenkleri.Mor;
        _btnOnayla.HoverRenk = TemaRenkleri.MorHover;
        _btnOnayla.Click += async (_, _) => await SiparisOnaylaAsync();

        _btnTamamla.Text = "✔ Teslim Aldım";
        _btnTamamla.Size = new Size(146, 36);
        _btnTamamla.NormalRenk = TemaRenkleri.Basari;
        _btnTamamla.HoverRenk = Color.FromArgb(5, 150, 105);
        _btnTamamla.Click += async (_, _) => await SiparisGuncelleAsync(SiparisDurumlari.Tamamlandi);

        _btnPuanla.Text = "★ Satıcıyı Puanla";
        _btnPuanla.Size = new Size(152, 36);
        _btnPuanla.NormalRenk = TemaRenkleri.Uyari;
        _btnPuanla.HoverRenk = Color.FromArgb(217, 119, 6);
        _btnPuanla.Click += async (_, _) => await SaticiyiPuanlaAsync();

        _btnIptal.Text = "✖ İptal Et";
        _btnIptal.Size = new Size(108, 36);
        _btnIptal.NormalRenk = TemaRenkleri.Hata;
        _btnIptal.HoverRenk = Color.FromArgb(185, 28, 28);
        _btnIptal.Click += async (_, _) => await SiparisGuncelleAsync(SiparisDurumlari.IptalEdildi);

        siparisBar.Controls.Add(_btnOnayla);
        siparisBar.Controls.Add(_btnTamamla);
        siparisBar.Controls.Add(_btnPuanla);
        siparisBar.Controls.Add(_btnIptal);

        // Sipariş tablosu alanı
        var siparisAlani = new Panel { Dock = DockStyle.Fill, BackColor = TemaRenkleri.KartArkaPlan };
        siparisAlani.Controls.Add(_dgvSiparisler);
        siparisAlani.Controls.Add(_siparisBos);
        _siparisBos.BackColor = TemaRenkleri.KartArkaPlan;
        _siparisBos.BringToFront();
        _siparisBos.Visible = false;

        var siparisKart = new YuvarlakKartPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(14, 10, 14, 12),
            KartRengi = TemaRenkleri.KartArkaPlan,
            KenarlikRengi = TemaRenkleri.Kenarlik
        };
        siparisKart.Controls.Add(siparisAlani);
        siparisKart.Controls.Add(siparisBar);
        siparisKart.Controls.Add(_lblSiparisBilgi);

        siparisSayfasi?.Controls.Add(siparisKart);
    }

    private void KisileriCiz(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0 || e.Index >= _kisiler.Count) return;

        var kisi = _kisiler[e.Index];
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        bool secili = (e.State & DrawItemState.Selected) != 0;
        using (var disZemin = new SolidBrush(TemaRenkleri.KartArkaPlan))
        {
            g.FillRectangle(disZemin, e.Bounds);
        }

        var alan = new Rectangle(e.Bounds.X + 2, e.Bounds.Y + 2, e.Bounds.Width - 6, e.Bounds.Height - 6);

        using (var yol = YuvarlakKartPanel.YuvarlakDikdortgenYolu(alan, 10))
        using (var zemin = new SolidBrush(secili ? TemaRenkleri.AcikMor : TemaRenkleri.GirdiArkaPlan))
        {
            g.FillPath(zemin, yol);
            if (secili)
            {
                using var seciliKalem = new Pen(TemaRenkleri.Mor, 1.3f);
                g.DrawPath(seciliKalem, yol);
            }
        }

        int cap = 32;
        var avatar = new Rectangle(alan.Left + 6, alan.Top + (alan.Height - cap) / 2, cap, cap);

        using (var avatarFirca = new SolidBrush(Color.FromArgb(secili ? 80 : 42, NeonCizim.Mor)))
        {
            g.FillEllipse(avatarFirca, avatar);
        }

        using (var avatarKalem = new Pen(Color.FromArgb(secili ? 160 : 80, NeonCizim.Camgobegi), 1f))
        {
            g.DrawEllipse(avatarKalem, avatar);
        }

        using (var avatarFont = TemaRenkleri.AltBaslikFont(9f))
        {
            TextRenderer.DrawText(
                g,
                BasHarfler(kisi.KarsiTarafAdSoyad),
                avatarFont,
                avatar,
                TemaRenkleri.MetinKoyu,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }

        int metinSol = avatar.Right + 10;
        int metinGenislik = Math.Max(30, alan.Right - metinSol - 10);

        using (var adFont = TemaRenkleri.AltBaslikFont(9.5f))
        using (var mesajFont = TemaRenkleri.KucukFont(8.5f))
        {
            TextRenderer.DrawText(
                g,
                kisi.KarsiTarafAdSoyad,
                adFont,
                new Rectangle(metinSol, alan.Top + 6, metinGenislik, 20),
                TemaRenkleri.MetinKoyu,
                TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);

            TextRenderer.DrawText(
                g,
                kisi.SonMesajIcerik,
                mesajFont,
                new Rectangle(metinSol, alan.Top + 28, metinGenislik, 18),
                TemaRenkleri.MetinSoluk,
                TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        }

        if (kisi.OkunmamisSayisi > 0)
        {
            string sayi = kisi.OkunmamisSayisi > 9 ? "9+" : kisi.OkunmamisSayisi.ToString();
            var rozet = new Rectangle(alan.Right - 26, alan.Top + 6, 20, 16);

            using (var rozetYolu = YuvarlakKartPanel.YuvarlakDikdortgenYolu(rozet, 8))
            using (var rozetFirca = new SolidBrush(NeonCizim.Mor))
            {
                g.FillPath(rozetFirca, rozetYolu);
            }

            using var rozetFont = TemaRenkleri.KucukFont(7.5f);
            TextRenderer.DrawText(
                g,
                sayi,
                rozetFont,
                rozet,
                Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }

    private static string BasHarfler(string adSoyad)
    {
        var parcalar = adSoyad.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parcalar.Length == 0) return "?";

        return parcalar.Length == 1
            ? parcalar[0][..1].ToUpperInvariant()
            : $"{parcalar[0][..1]}{parcalar[^1][..1]}".ToUpperInvariant();
    }

    private void MesajlariCiz(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0 || e.Index >= _lstMesajlar.Items.Count) return;

        if (_lstMesajlar.Items[e.Index] is not string mesaj) return;

        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        bool secili = (e.State & DrawItemState.Selected) != 0;
        var satirRect = new Rectangle(e.Bounds.X + 4, e.Bounds.Y + 2, e.Bounds.Width - 10, e.Bounds.Height - 6);

        // Tarih ve mesajı ayır
        string temizTarih = "";
        string mesajIcerik = mesaj;

        int baslangicIdx = mesaj.IndexOf('[');
        int bitisIdx = mesaj.IndexOf(']');
        if (baslangicIdx >= 0 && bitisIdx > baslangicIdx)
        {
            temizTarih = mesaj.Substring(baslangicIdx + 1, bitisIdx - baslangicIdx - 1);
            mesajIcerik = mesaj.Substring(bitisIdx + 2).TrimStart(' ');
        }

        using (var disZemin = new SolidBrush(TemaRenkleri.KartArkaPlan))
        {
            g.FillRectangle(disZemin, e.Bounds);
        }

        Color arkaPlanRengi = secili
            ? TemaRenkleri.AcikMor
            : TemaRenkleri.GirdiArkaPlan;

        using (var balonYolu = YuvarlakKartPanel.YuvarlakDikdortgenYolu(satirRect, 9))
        {
            using var zemin = new SolidBrush(arkaPlanRengi);
            g.FillPath(zemin, balonYolu);
            using var kenar = new Pen(secili ? TemaRenkleri.Mor : TemaRenkleri.Kenarlik, 1f);
            g.DrawPath(kenar, balonYolu);
        }

        using (var vurgu = new SolidBrush(e.Index % 2 == 0 ? TemaRenkleri.Mor : TemaRenkleri.VurguIkincil))
        {
            g.FillRectangle(vurgu, satirRect.X + 1, satirRect.Y + 6, 3, Math.Max(6, satirRect.Height - 12));
        }

        int tarihX = satirRect.X + 10;
        if (!string.IsNullOrWhiteSpace(temizTarih))
        {
            using var tarihFont = TemaRenkleri.KucukFont(8f);
            Size tarihBoyut = TextRenderer.MeasureText(temizTarih, tarihFont);
            Rectangle tarihRect = new Rectangle(tarihX, satirRect.Top + 4, tarihBoyut.Width, tarihBoyut.Height);
            using var tarihBrush = new SolidBrush(TemaRenkleri.MetinSoluk);
            g.DrawString(temizTarih, tarihFont, tarihBrush, tarihRect, StringFormat.GenericDefault);
            tarihX += tarihBoyut.Width + 8;
        }

        Rectangle mesajRect = new Rectangle(tarihX, satirRect.Top + 2, Math.Max(50, satirRect.Width - tarihX - 6), satirRect.Height - 4);
        using var mesajBrush = new SolidBrush(TemaRenkleri.MetinKoyu);
        using var mesajFont = TemaRenkleri.GovdeFont(9.5f);
        StringFormat sf = new StringFormat { LineAlignment = StringAlignment.Center };
        g.DrawString(mesajIcerik, mesajFont, mesajBrush, mesajRect, sf);
    }

    private async Task KisiSecildiAsync()
    {
        int idx = _lstKisiler.SelectedIndex;
        if (idx < 0 || idx >= _kisiler.Count) return;

        var kisi = _kisiler[idx];
        _seciliKarsiTarafId = kisi.KarsiTarafId;
        _kisilerBos.Visible = false;
        _mesajBos.Visible = false;
        _lstMesajlar.Visible = true;
        _lblSohbetBaslik.Text = $"{kisi.KarsiTarafAdSoyad} ({kisi.KarsiTarafBolum})";
        await MesajlariYukleAsync(kisi.KarsiTarafId);
    }

    private async Task MesajlariYukleAsync(int karsiTarafId)
    {
        if (_oturum.AktifKullanici is null) return;
        var mesajlar = await _servis.MesajGecmisiniGetirAsync(_oturum.AktifKullanici.KullaniciId, karsiTarafId);
        _lstMesajlar.Items.Clear();
        foreach (var m in mesajlar)
        {
            string tarihStr = m.GonderimTarihi.ToString("gg')'AA 'y'yyyy ' 'HH':'mm");
            _lstMesajlar.Items.Add($"[{tarihStr}] {m.Icerik}");
        }
        _mesajBos.Visible = _lstMesajlar.Items.Count == 0;
        if (_lstMesajlar.Items.Count > 0)
        {
            _lstMesajlar.TopIndex = _lstMesajlar.Items.Count - 1;
            _lstMesajlar.BringToFront();
        }
        else
        {
            _mesajBos.BringToFront();
        }
    }

    private async Task MesajGonderAsync()
    {
        if (_oturum.AktifKullanici is null || !_seciliKarsiTarafId.HasValue || string.IsNullOrWhiteSpace(_txtMesaj.Text))
            return;

        var sonuc = await _servis.MesajGonderAsync(_oturum.AktifKullanici.KullaniciId, _seciliKarsiTarafId.Value, null, _txtMesaj.Text);
        if (!sonuc.Basarili)
        {
            ToastBildirim.Goster(this, "Hata", sonuc.Mesaj, basarili: false);
            return;
        }
        _txtMesaj.Clear();
        await MesajlariYukleAsync(_seciliKarsiTarafId.Value);
    }

    private Siparis? SeciliSiparis()
    {
        if (_dgvSiparisler.CurrentRow is null) return null;
        int idx = _dgvSiparisler.CurrentRow.Index;
        return idx >= 0 && idx < _siparisler.Count ? _siparisler[idx] : null;
    }

    private async Task SiparisOnaylaAsync()
    {
        if (_oturum.AktifKullanici is null) return;

        var siparis = SeciliSiparis();
        if (siparis is null) return;

        var sonuc = await _servis.SiparisOnaylaAsync(siparis.SiparisId, _oturum.AktifKullanici.KullaniciId);
        ToastBildirim.Goster(this, sonuc.Basarili ? "Onay Kaydedildi" : "Uyarı", sonuc.Mesaj, sonuc.Basarili);
        await YenileAsync();
    }

    private async Task SiparisGuncelleAsync(string yeniDurum)
    {
        if (_oturum.AktifKullanici is null) return;

        var siparis = SeciliSiparis();
        if (siparis is null) return;

        var sonuc = await _servis.SiparisDurumGuncelleAsync(siparis.SiparisId, _oturum.AktifKullanici.KullaniciId, yeniDurum);
        ToastBildirim.Goster(this, sonuc.Basarili ? "Sipariş Güncellendi" : "Uyarı", sonuc.Mesaj, sonuc.Basarili);
        await YenileAsync();
    }

    private async Task SaticiyiPuanlaAsync()
    {
        if (_oturum.AktifKullanici is null) return;

        var siparis = SeciliSiparis();
        if (siparis is null) return;

        if (siparis.Durum != SiparisDurumlari.Tamamlandi || siparis.AliciId != _oturum.AktifKullanici.KullaniciId)
        {
            ToastBildirim.Goster(this, "Puanlama Yapılamaz", "Yalnızca tamamlanan siparişlerde alıcı satıcıyı puanlayabilir.", basarili: false);
            return;
        }

        if (siparis.DegerlendirildiMi)
        {
            ToastBildirim.Goster(this, "Zaten Puanladınız", "Bu sipariş için satıcıyı daha önce puanladınız.", basarili: false);
            return;
        }

        using var form = new DegerlendirmeForm(siparis.SaticiAdSoyad);
        if (form.ShowDialog(this) != DialogResult.OK) return;

        var sonuc = await _servis.DegerlendirmeEkleAsync(
            siparis.SiparisId,
            _oturum.AktifKullanici.KullaniciId,
            form.Puan,
            form.Yorum);

        ToastBildirim.Goster(this, sonuc.Basarili ? "Değerlendirme Kaydedildi" : "Uyarı", sonuc.Mesaj, sonuc.Basarili);
        await YenileAsync();
    }

    private void SiparisButonlariniGuncelle()
    {
        var kullanici = _oturum.AktifKullanici;
        var siparis = SeciliSiparis();

        if (kullanici is null || siparis is null)
        {
            _btnOnayla.Visible = false;
            _btnTamamla.Visible = false;
            _btnPuanla.Visible = false;
            _btnIptal.Visible = false;
            _lblSiparisBilgi.Text = SiparisBilgiVarsayilan;
            return;
        }

        bool alici = siparis.AliciId == kullanici.KullaniciId;
        bool satici = siparis.SaticiId == kullanici.KullaniciId;
        bool beklemede = siparis.Durum == SiparisDurumlari.Beklemede;
        bool onaylandi = siparis.Durum == SiparisDurumlari.Onaylandi;
        bool tamamlandi = siparis.Durum == SiparisDurumlari.Tamamlandi;
        bool benOnayladim = alici ? siparis.AliciOnayladiMi : siparis.SaticiOnayladiMi;

        _btnOnayla.Visible = beklemede && !benOnayladim;
        _btnOnayla.Text = alici ? "✔ Alıcı Onayı Ver" : "✔ Satıcı Onayı Ver";
        _btnTamamla.Visible = onaylandi;
        _btnTamamla.Text = alici ? "✔ Teslim Aldım" : "✔ Teslim Edildi";
        _btnPuanla.Visible = tamamlandi && alici && !siparis.DegerlendirildiMi;
        _btnIptal.Visible = beklemede || onaylandi;

        if (tamamlandi)
        {
            _lblSiparisBilgi.Text = alici
                ? (siparis.DegerlendirildiMi
                    ? "Satış tamamlandı. Satıcıyı puanladınız, teşekkürler."
                    : "Satış tamamlandı. Satıcıyı 5 yıldız üzerinden puanlayabilirsiniz.")
                : "Satışınız tamamlandı. Alıcı sizi 5 yıldız üzerinden puanlayabilir.";
            return;
        }

        if (siparis.Durum == SiparisDurumlari.IptalEdildi)
        {
            _lblSiparisBilgi.Text = "Bu sipariş iptal edilmiş.";
            return;
        }

        if (siparis.KarsilikliOnaylandiMi)
        {
            _lblSiparisBilgi.Text = "Karşılıklı onay tamamlandı. Ürün teslim edildikten sonra alıcı 'Teslim Aldım' diyerek satışı tamamlar.";
            return;
        }

        if (satici)
        {
            if (siparis.AliciOnayladiMi)
            {
                int kalanGun = siparis.OnaySonTarihi.HasValue
                    ? Math.Max(0, (int)Math.Ceiling((siparis.OnaySonTarihi.Value - DateTime.Now).TotalDays))
                    : 15;
                _lblSiparisBilgi.Text = $"Alıcı siparişi onayladı. Onaylamazsanız {kalanGun} gün sonra sipariş otomatik onaylanır.";
            }
            else
            {
                _lblSiparisBilgi.Text = "Alıcı henüz onay vermedi. Alıcı onayladıktan sonra siz de onaylayabilirsiniz.";
            }
            return;
        }

        _lblSiparisBilgi.Text = siparis.AliciOnayladiMi
            ? "Onayınız kaydedildi. Satıcının onayı bekleniyor."
            : "Satıcı onayı bekleniyor. Siz de siparişi onaylayabilirsiniz.";
    }

    private static string OnayDurumuMetni(Siparis siparis)
    {
        if (siparis.Durum == SiparisDurumlari.Tamamlandi) return "Tamamlandı";
        if (siparis.Durum == SiparisDurumlari.IptalEdildi) return "İptal edildi";
        if (siparis.KarsilikliOnaylandiMi) return "Karşılıklı onaylandı";

        string alici = siparis.AliciOnayladiMi ? "Alıcı ✓" : "Alıcı bekliyor";
        string satici = siparis.SaticiOnayladiMi ? "Satıcı ✓" : "Satıcı bekliyor";
        return $"{alici} / {satici}";
    }

    public async Task YenileAsync()
    {
        if (_oturum.AktifKullanici is null) return;
        int id = _oturum.AktifKullanici.KullaniciId;

        if (_bolum == MesajSiparisBolumu.Mesajlar)
        {
            _kisiler = await _servis.SohbetKisileriniGetirAsync(id);
            _lstKisiler.Items.Clear();
            foreach (var k in _kisiler)
            {
                string okunmamis = k.OkunmamisSayisi > 0 ? $" ({k.OkunmamisSayisi} yeni)" : "";
                _lstKisiler.Items.Add($"{k.KarsiTarafAdSoyad}{okunmamis} — {k.SonMesajIcerik}");
            }
            _kisilerBos.Visible = _kisiler.Count == 0;
            if (_kisiler.Count > 0)
            {
                _lstKisiler.BringToFront();
            }
            else
            {
                _kisilerBos.BringToFront();
            }
            return;
        }

        _siparisler = await _servis.KullaniciSiparisleriniGetirAsync(id);
        _siparisBos.Visible = _siparisler.Count == 0;
        if (_siparisler.Count > 0)
        {
            _dgvSiparisler.BringToFront();
        }
        else
        {
            _siparisBos.BringToFront();
        }

        _dgvSiparisler.DataSource = _siparisler.Select(s => new
        {
            Rolüm = s.SaticiId == id ? "Satıcı" : "Alıcı",
            Ürün = s.IlanBaslik,
            Alıcı = s.AliciAdSoyad,
            Satıcı = s.SaticiAdSoyad,
            Tutar = $"{s.AnlasilanTutar:N2} ₺",
            TeslimNoktası = s.TeslimNoktasi,
            Onay = OnayDurumuMetni(s),
            Durum = s.Durum,
            Puan = s.Durum != SiparisDurumlari.Tamamlandi
                ? "—"
                : s.AliciId == id
                    ? (s.DegerlendirildiMi ? "Puanlandı" : "Puanlanabilir")
                    : "—"
        }).ToList();

        SiparisButonlariniGuncelle();
    }
}