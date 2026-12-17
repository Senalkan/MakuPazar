using System.Drawing.Drawing2D;
using System.Globalization;
using System.Text.Json;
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
    private readonly ModernButon _btnMesajlariTemizle = new();
    private readonly ContextMenuStrip _mesajSagTikMenu = new();

    private readonly DataGridView _dgvSiparisler = new();
    private readonly ModernButon _btnOnayla = new();
    private readonly ModernButon _btnTamamla = new();
    private readonly ModernButon _btnIptal = new();
    private readonly ModernButon _btnPuanla = new();
    private readonly Label _lblSiparisBilgi = new();
    private readonly Label _lblSohbetBaslik = new();
    private readonly MesajSiparisBolumu _bolum;

    private static readonly CultureInfo TrKultur = CultureInfo.GetCultureInfo("tr-TR");
    private static readonly string SohbetTemizlikDosyasi = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "MakuPazar",
        "sohbet_temizlik.json");

    private sealed class SohbetTemizlikVerisi
    {
        public Dictionary<string, DateTime> TemizlenmeTarihleri { get; set; } = new();
        public HashSet<string> GizlenenMesajAnahtarlari { get; set; } = new();
    }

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
        var lblKisilerBaslik = new Label
        {
            Text = "💬 Sohbetler",
            Dock = DockStyle.Top,
            Height = 38,
            ForeColor = TemaRenkleri.MetinKoyu,
            Font = TemaRenkleri.AltBaslikFont(10.5f),
            Padding = new Padding(8, 0, 0, 0),
            TextAlign = ContentAlignment.MiddleLeft
        };

        _lstKisiler.Dock = DockStyle.Fill;
        _lstKisiler.BackColor = TemaRenkleri.KartArkaPlan;
        _lstKisiler.ForeColor = TemaRenkleri.MetinKoyu;
        _lstKisiler.BorderStyle = BorderStyle.None;
        _lstKisiler.Font = TemaRenkleri.GovdeFont(10f);
        _lstKisiler.DrawMode = DrawMode.OwnerDrawFixed;
        _lstKisiler.ItemHeight = 58;
        _lstKisiler.IntegralHeight = false;
        _lstKisiler.DrawItem += KisileriCiz;
        _lstKisiler.SelectedIndexChanged += async (_, _) => await KisiSecildiAsync();

        _kisilerBos.Dock = DockStyle.Fill;
        _kisilerBos.Visible = false;

        var kisiListeAlani = new Panel { Dock = DockStyle.Fill, BackColor = TemaRenkleri.KartArkaPlan };
        kisiListeAlani.Controls.Add(_lstKisiler);
        kisiListeAlani.Controls.Add(_kisilerBos);
        _kisilerBos.BringToFront();

        solKart.Controls.Add(kisiListeAlani);
        solKart.Controls.Add(lblKisilerBaslik);

        // --- SAĞ ÜST: Seçili Sohbet Başlığı + Mesajları Temizle Butonu ---
        var sohbetUstBar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 44,
            Padding = new Padding(8, 4, 6, 6),
            BackColor = TemaRenkleri.KartArkaPlan
        };
        sohbetUstBar.Paint += (_, e) =>
        {
            using var cizgi = new Pen(TemaRenkleri.Kenarlik, 1f);
            e.Graphics.DrawLine(cizgi, 6, sohbetUstBar.Height - 1, sohbetUstBar.Width - 6, sohbetUstBar.Height - 1);
        };

        _lblSohbetBaslik.Text = "Sohbet seçilmedi";
        _lblSohbetBaslik.Dock = DockStyle.Fill;
        _lblSohbetBaslik.ForeColor = TemaRenkleri.MetinKoyu;
        _lblSohbetBaslik.Font = TemaRenkleri.AltBaslikFont(10.5f);
        _lblSohbetBaslik.TextAlign = ContentAlignment.MiddleLeft;
        _lblSohbetBaslik.AutoEllipsis = true;

        _btnMesajlariTemizle.Text = "🧹 Mesajları Temizle";
        _btnMesajlariTemizle.Size = new Size(156, 32);
        _btnMesajlariTemizle.Dock = DockStyle.Right;
        _btnMesajlariTemizle.Font = TemaRenkleri.AltBaslikFont(8.75f);
        _btnMesajlariTemizle.NormalRenk = TemaRenkleri.LacivertKoyu;
        _btnMesajlariTemizle.HoverRenk = TemaRenkleri.Hata;
        _btnMesajlariTemizle.Visible = false;
        _btnMesajlariTemizle.Click += async (_, _) => await SohbetiTemizleAsync();

        sohbetUstBar.Controls.Add(_lblSohbetBaslik);
        sohbetUstBar.Controls.Add(_btnMesajlariTemizle);

        // --- SAĞ: Mesaj Listesi + Sağ Tık Temizleme Menüsü ---
        var mnuSeciliSil = new ToolStripMenuItem("🗑 Seçili Mesajı Kutudan Kaldır");
        mnuSeciliSil.Click += async (_, _) => await SeciliMesajiGizleAsync();
        var mnuTumunuTemizle = new ToolStripMenuItem("🧹 Tüm Mesaj Kutusunu Temizle");
        mnuTumunuTemizle.Click += async (_, _) => await SohbetiTemizleAsync();
        _mesajSagTikMenu.Items.Add(mnuSeciliSil);
        _mesajSagTikMenu.Items.Add(mnuTumunuTemizle);

        _lstMesajlar.Dock = DockStyle.Fill;
        _lstMesajlar.BackColor = TemaRenkleri.GirdiArkaPlan;
        _lstMesajlar.ForeColor = TemaRenkleri.MetinKoyu;
        _lstMesajlar.BorderStyle = BorderStyle.None;
        _lstMesajlar.Font = TemaRenkleri.GovdeFont(10f);
        _lstMesajlar.IntegralHeight = false;
        _lstMesajlar.DrawMode = DrawMode.OwnerDrawFixed;
        _lstMesajlar.ItemHeight = 62;
        _lstMesajlar.ContextMenuStrip = _mesajSagTikMenu;
        _lstMesajlar.DrawItem += MesajlariCiz;
        _lstMesajlar.MouseDown += (_, e) =>
        {
            if (e.Button == MouseButtons.Right)
            {
                int idx = _lstMesajlar.IndexFromPoint(e.Location);
                if (idx >= 0 && idx < _lstMesajlar.Items.Count)
                    _lstMesajlar.SelectedIndex = idx;
            }
        };

        _mesajBos.Dock = DockStyle.Fill;
        _mesajBos.Visible = true;

        var mesajListeAlani = new Panel { Dock = DockStyle.Fill, BackColor = TemaRenkleri.GirdiArkaPlan };
        mesajListeAlani.Controls.Add(_lstMesajlar);
        mesajListeAlani.Controls.Add(_mesajBos);
        _mesajBos.BringToFront();

        // Mesaj gönderimi
        var gonderBar = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 54,
            Padding = new Padding(6, 10, 6, 8),
            BackColor = TemaRenkleri.KartArkaPlan
        };

        _txtMesaj.PlaceholderText = "Mesajınızı yazın... (Göndermek için Enter)";
        _txtMesaj.BackColor = TemaRenkleri.GirdiArkaPlan;
        _txtMesaj.ForeColor = TemaRenkleri.MetinKoyu;
        _txtMesaj.BorderStyle = BorderStyle.FixedSingle;
        _txtMesaj.Font = TemaRenkleri.GovdeFont(10f);
        _txtMesaj.Dock = DockStyle.Fill;
        _txtMesaj.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                await MesajGonderAsync();
            }
        };

        _btnGonder.Text = "Gönder ➤";
        _btnGonder.Width = 110;
        _btnGonder.Dock = DockStyle.Right;
        _btnGonder.Click += async (_, _) => await MesajGonderAsync();

        gonderBar.Controls.Add(_txtMesaj);
        gonderBar.Controls.Add(_btnGonder);

        sagKart.Controls.Add(mesajListeAlani);
        sagKart.Controls.Add(gonderBar);
        sagKart.Controls.Add(sohbetUstBar);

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
        string kisaTarih = KisaTarihMetni(kisi.SonMesajTarihi);
        int sagPay = kisi.OkunmamisSayisi > 0 ? 74 : 54;
        int metinGenislik = Math.Max(30, alan.Right - metinSol - sagPay);

        bool temizlenmisGorunum = false;
        if (_oturum.AktifKullanici is not null)
        {
            var temizlik = TemizlikVerisiYukle();
            string anahtar = $"{_oturum.AktifKullanici.KullaniciId}:{kisi.KarsiTarafId}";
            if (temizlik.TemizlenmeTarihleri.TryGetValue(anahtar, out var temizTarihi) &&
                kisi.SonMesajTarihi <= temizTarihi)
            {
                temizlenmisGorunum = true;
            }
        }

        string altOnizleme = temizlenmisGorunum ? "Mesaj kutusu temizlendi" : kisi.SonMesajIcerik;

        using (var adFont = TemaRenkleri.AltBaslikFont(9.5f))
        using (var mesajFont = TemaRenkleri.KucukFont(8.5f))
        using (var tarihFont = TemaRenkleri.KucukFont(7.75f))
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
                altOnizleme,
                mesajFont,
                new Rectangle(metinSol, alan.Top + 28, alan.Right - metinSol - 12, 18),
                TemaRenkleri.MetinSoluk,
                TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);

            int tarihSag = kisi.OkunmamisSayisi > 0 ? alan.Right - 30 : alan.Right - 8;
            var tarihKutu = new Rectangle(tarihSag - 52, alan.Top + 7, 52, 16);
            TextRenderer.DrawText(
                g,
                kisaTarih,
                tarihFont,
                tarihKutu,
                TemaRenkleri.MetinSoluk,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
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
        if (_lstMesajlar.Items[e.Index] is not Mesaj m) return;

        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        using (var disZemin = new SolidBrush(TemaRenkleri.GirdiArkaPlan))
        {
            g.FillRectangle(disZemin, e.Bounds);
        }

        bool secili = (e.State & DrawItemState.Selected) != 0;
        bool benimMesajim = _oturum.AktifKullanici is not null &&
                            m.GonderenId == _oturum.AktifKullanici.KullaniciId;

        int kullanilabilirGenislik = Math.Max(140, e.Bounds.Width - 20);
        int balonGenislik = Math.Max(220, Math.Min(560, (int)(kullanilabilirGenislik * 0.78)));
        int balonX = benimMesajim
            ? Math.Max(e.Bounds.X + 8, e.Bounds.Right - balonGenislik - 12)
            : e.Bounds.X + 10;

        var balonRect = new Rectangle(balonX, e.Bounds.Y + 4, balonGenislik, Math.Max(28, e.Bounds.Height - 8));

        Color arkaPlanRengi = benimMesajim
            ? TemaRenkleri.AcikMor
            : TemaRenkleri.KartArkaPlan;

        Color kenarRengi = secili
            ? TemaRenkleri.Basari
            : (benimMesajim ? TemaRenkleri.Mor : TemaRenkleri.Kenarlik);

        using (var balonYolu = YuvarlakKartPanel.YuvarlakDikdortgenYolu(balonRect, 11))
        {
            using var zemin = new SolidBrush(arkaPlanRengi);
            g.FillPath(zemin, balonYolu);
            using var kenar = new Pen(kenarRengi, secili ? 1.7f : 1.1f);
            g.DrawPath(kenar, balonYolu);
        }

        Color seritRengi = benimMesajim ? TemaRenkleri.Mor : TemaRenkleri.VurguIkincil;
        int seritX = benimMesajim ? balonRect.Right - 4 : balonRect.X + 1;
        using (var vurgu = new SolidBrush(seritRengi))
        {
            g.FillRectangle(vurgu, seritX, balonRect.Y + 8, 3, Math.Max(8, balonRect.Height - 16));
        }

        string gonderenEtiket = benimMesajim ? "Sen" : m.GonderenAdSoyad;
        string tarihMetni = AkilliTarihMetni(m.GonderimTarihi);

        using var ustFont = TemaRenkleri.AltBaslikFont(8f);
        using var tarihFont = TemaRenkleri.KucukFont(8f);
        using var mesajFont = TemaRenkleri.GovdeFont(9.5f);

        int icSol = balonRect.X + 12;
        int icGenislik = Math.Max(60, balonRect.Width - 24);

        TextRenderer.DrawText(
            g,
            gonderenEtiket,
            ustFont,
            new Rectangle(icSol, balonRect.Top + 5, icGenislik / 2, 16),
            seritRengi,
            TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);

        TextRenderer.DrawText(
            g,
            tarihMetni,
            tarihFont,
            new Rectangle(icSol + icGenislik / 2 - 10, balonRect.Top + 5, icGenislik / 2 + 10, 16),
            TemaRenkleri.MetinSoluk,
            TextFormatFlags.Right | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);

        TextRenderer.DrawText(
            g,
            m.Icerik,
            mesajFont,
            new Rectangle(icSol, balonRect.Top + 23, icGenislik, balonRect.Height - 27),
            TemaRenkleri.MetinKoyu,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
    }

    private static string AkilliTarihMetni(DateTime tarih)
    {
        DateTime bugun = DateTime.Now.Date;
        if (tarih.Date == bugun)
            return $"Bugün • {tarih:HH:mm}";
        if (tarih.Date == bugun.AddDays(-1))
            return $"Dün • {tarih:HH:mm}";
        if (tarih.Year == bugun.Year)
            return $"{tarih.ToString("dd MMMM", TrKultur)} • {tarih:HH:mm}";

        return $"{tarih:dd.MM.yyyy} • {tarih:HH:mm}";
    }

    private static string KisaTarihMetni(DateTime tarih)
    {
        DateTime bugun = DateTime.Now.Date;
        if (tarih.Date == bugun)
            return $"{tarih:HH:mm}";
        if (tarih.Date == bugun.AddDays(-1))
            return "Dün";

        return tarih.ToString("dd MMM", TrKultur);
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
        _lblSohbetBaslik.Text = $"💬 {kisi.KarsiTarafAdSoyad}  •  {kisi.KarsiTarafBolum}";
        await MesajlariYukleAsync(kisi.KarsiTarafId);
    }

    private async Task MesajlariYukleAsync(int karsiTarafId)
    {
        if (_oturum.AktifKullanici is null) return;
        int aktifId = _oturum.AktifKullanici.KullaniciId;
        var mesajlar = await _servis.MesajGecmisiniGetirAsync(aktifId, karsiTarafId);

        var temizlik = TemizlikVerisiYukle();
        string sohbetAnahtari = $"{aktifId}:{karsiTarafId}";
        temizlik.TemizlenmeTarihleri.TryGetValue(sohbetAnahtari, out var kesimTarihi);

        _lstMesajlar.Items.Clear();
        foreach (var m in mesajlar)
        {
            if (kesimTarihi != default && m.GonderimTarihi <= kesimTarihi)
                continue;
            if (temizlik.GizlenenMesajAnahtarlari.Contains($"{aktifId}:{m.MesajId}"))
                continue;

            _lstMesajlar.Items.Add(m);
        }

        bool bos = _lstMesajlar.Items.Count == 0;
        _btnMesajlariTemizle.Visible = !bos;
        _mesajBos.Baslik = kesimTarihi != default && mesajlar.Count > 0
            ? "Mesaj kutusu temizlendi"
            : "Henüz mesaj yok";
        _mesajBos.AltBaslik = kesimTarihi != default && mesajlar.Count > 0
            ? "Yeni bir mesaj gönderdiğinizde konuşma buradan devam eder."
            : "Aşağıdan ilk mesajınızı yazarak sohbete başlayın.";
        _mesajBos.Visible = bos;

        if (!bos)
        {
            _lstMesajlar.TopIndex = _lstMesajlar.Items.Count - 1;
            _lstMesajlar.BringToFront();
        }
        else
        {
            _mesajBos.BringToFront();
        }
    }

    private async Task SohbetiTemizleAsync()
    {
        if (_oturum.AktifKullanici is null || !_seciliKarsiTarafId.HasValue)
            return;

        if (_lstMesajlar.Items.Count == 0)
            return;

        var onay = MessageBox.Show(
            this,
            "Bu sohbetteki mesaj kutusunu temizlemek istiyor musunuz?",
            "Mesajları Temizle",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (onay != DialogResult.Yes)
            return;

        DateTime sonTarih = DateTime.Now;
        foreach (var oge in _lstMesajlar.Items)
        {
            if (oge is Mesaj m && m.GonderimTarihi > sonTarih)
                sonTarih = m.GonderimTarihi;
        }

        var temizlik = TemizlikVerisiYukle();
        string sohbetAnahtari = $"{_oturum.AktifKullanici.KullaniciId}:{_seciliKarsiTarafId.Value}";
        temizlik.TemizlenmeTarihleri[sohbetAnahtari] = sonTarih;
        TemizlikVerisiKaydet(temizlik);

        await MesajlariYukleAsync(_seciliKarsiTarafId.Value);
        _lstKisiler.Invalidate();
        ToastBildirim.Goster(this, "Mesajlar Temizlendi", "Sohbet kutusu temizlendi.");
    }

    private async Task SeciliMesajiGizleAsync()
    {
        if (_oturum.AktifKullanici is null || !_seciliKarsiTarafId.HasValue)
            return;

        if (_lstMesajlar.SelectedItem is not Mesaj secili)
            return;

        var temizlik = TemizlikVerisiYukle();
        temizlik.GizlenenMesajAnahtarlari.Add($"{_oturum.AktifKullanici.KullaniciId}:{secili.MesajId}");
        TemizlikVerisiKaydet(temizlik);

        await MesajlariYukleAsync(_seciliKarsiTarafId.Value);
        ToastBildirim.Goster(this, "Mesaj Kaldırıldı", "Seçili mesaj kutudan kaldırıldı.");
    }

    private static SohbetTemizlikVerisi TemizlikVerisiYukle()
    {
        try
        {
            if (File.Exists(SohbetTemizlikDosyasi))
            {
                string json = File.ReadAllText(SohbetTemizlikDosyasi);
                return JsonSerializer.Deserialize<SohbetTemizlikVerisi>(json) ?? new SohbetTemizlikVerisi();
            }
        }
        catch
        {
            // Okunamazsa varsayilan bos durum kullanilir.
        }

        return new SohbetTemizlikVerisi();
    }

    private static void TemizlikVerisiKaydet(SohbetTemizlikVerisi veri)
    {
        try
        {
            string? klasor = Path.GetDirectoryName(SohbetTemizlikDosyasi);
            if (!string.IsNullOrWhiteSpace(klasor))
                Directory.CreateDirectory(klasor);
            File.WriteAllText(SohbetTemizlikDosyasi, JsonSerializer.Serialize(veri));
        }
        catch
        {
            // Yazilamazsa sessizce gec.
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