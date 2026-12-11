using System.Drawing.Drawing2D;
using MakuPazar.Core.Models;
using MakuPazar.Core.Services;
using MakuPazar.WinForms.UI;

namespace MakuPazar.WinForms.Controls;

/// <summary>
/// Okul kaydindan gelen salt okunur ogrenci profil ekrani.
/// Kimlik bilgileri degistirilemez; yalnizca profil fotografi guncellenebilir.
/// Aktif ve gecmis ilanlar ayni ekranda listelenir.
/// </summary>
public sealed class ProfilKontrolu : UserControl
{
    private readonly KullaniciServisi _kullaniciServisi;
    private readonly IlanServisi _ilanServisi;
    private readonly KategoriServisi _kategoriServisi;
    private readonly TeklifVeEslesmeServisi _teklifServisi;
    private readonly SiparisVeMesajServisi _sosyalServis;
    private readonly RaporVeYonetimServisi _raporServisi;
    private readonly OturumBaglami _oturum;
    private readonly Action? _profilGuncellendiCallback;

    private readonly PictureBox _avatarKutusu = new();
    private readonly Label _lblAdBaslik = new();
    private readonly Label _lblMeta = new();
    private readonly TextBox _txtAdSoyad = new();
    private readonly TextBox _txtOgrenciNo = new();
    private readonly TextBox _txtUniversite = new();
    private readonly TextBox _txtBolum = new();
    private readonly ModernButon _btnFotoSec = new();
    private readonly ModernButon _btnFotoKaydet = new();

    private readonly TabControl _sekmeler = new();
    private readonly DataGridView _dgvAktif = new();
    private readonly DataGridView _dgvGecmis = new();
    private readonly Label _lblAktifOzet = new();
    private readonly Label _lblGecmisOzet = new();
    private readonly ModernButon _btnYeniIlan = new();
    private readonly ModernButon _btnAktifAc = new();
    private readonly ModernButon _btnGecmisAc = new();

    private IReadOnlyList<Ilan> _aktifIlanlar = Array.Empty<Ilan>();
    private IReadOnlyList<Ilan> _gecmisIlanlar = Array.Empty<Ilan>();
    private string? _secilenFotoYolu;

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
        AutoScroll = true;
        Padding = new Padding(22, 18, 22, 18);

        ArayuzuOlustur();
    }

    private void ArayuzuOlustur()
    {
        // ------------------------------------------------------- Profil Kimlik Karti
        var kart = new YuvarlakKartPanel
        {
            Dock = DockStyle.Top,
            Height = 196,
            Padding = new Padding(24),
            KartRengi = TemaRenkleri.KartArkaPlan,
            KenarlikRengi = TemaRenkleri.Kenarlik
        };

        _avatarKutusu.Size = new Size(84, 84);
        _avatarKutusu.Location = new Point(24, 24);
        _avatarKutusu.SizeMode = PictureBoxSizeMode.Zoom;
        _avatarKutusu.BackColor = TemaRenkleri.AcikMor;
        _avatarKutusu.Paint += AvatarCiz;

        _lblAdBaslik.Font = TemaRenkleri.BaslikFont(16f);
        _lblAdBaslik.ForeColor = TemaRenkleri.MetinKoyu;
        _lblAdBaslik.Location = new Point(128, 24);
        _lblAdBaslik.AutoSize = true;

        _lblMeta.Font = TemaRenkleri.GovdeFont(9.5f);
        _lblMeta.ForeColor = TemaRenkleri.MetinSoluk;
        _lblMeta.Location = new Point(128, 56);
        _lblMeta.AutoSize = true;

        var lblNot = new Label
        {
            Text = "Bilgiler okul kaydınızdan gelir; değiştirilemez. Yalnızca profil fotoğrafınızı güncelleyebilirsiniz.",
            Font = TemaRenkleri.KucukFont(8.75f),
            ForeColor = TemaRenkleri.MetinSoluk,
            Location = new Point(128, 82),
            AutoSize = true
        };

        _btnFotoSec.Text = "Fotoğraf Seç";
        _btnFotoSec.Size = new Size(124, 34);
        _btnFotoSec.NormalRenk = TemaRenkleri.LacivertKoyu;
        _btnFotoSec.HoverRenk = TemaRenkleri.Mor;
        _btnFotoSec.Click += FotoSec_Click;

        _btnFotoKaydet.Text = "Fotoğrafı Kaydet";
        _btnFotoKaydet.Size = new Size(150, 34);
        _btnFotoKaydet.NormalRenk = TemaRenkleri.Basari;
        _btnFotoKaydet.HoverRenk = Color.FromArgb(5, 150, 105);
        _btnFotoKaydet.Visible = false;
        _btnFotoKaydet.Click += async (_, _) => await FotoKaydetAsync();

        var bilgiGrid = new TableLayoutPanel
        {
            Location = new Point(24, 116),
            Size = new Size(900, 56),
            ColumnCount = 4,
            RowCount = 2,
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
            BackColor = Color.Transparent
        };
        bilgiGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        bilgiGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        bilgiGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        bilgiGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        bilgiGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 20));
        bilgiGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));

        BilgiAlaniEkle(bilgiGrid, 0, "Ad Soyad (Okul Kaydı)", _txtAdSoyad);
        BilgiAlaniEkle(bilgiGrid, 1, "Öğrenci Numarası", _txtOgrenciNo);
        BilgiAlaniEkle(bilgiGrid, 2, "Üniversite", _txtUniversite);
        BilgiAlaniEkle(bilgiGrid, 3, "Bölüm", _txtBolum);

        kart.Controls.Add(_avatarKutusu);
        kart.Controls.Add(_lblAdBaslik);
        kart.Controls.Add(_lblMeta);
        kart.Controls.Add(lblNot);
        kart.Controls.Add(_btnFotoSec);
        kart.Controls.Add(_btnFotoKaydet);
        kart.Controls.Add(bilgiGrid);

        void Konumlandir()
        {
            _btnFotoSec.Left = Math.Max(128, kart.Width - _btnFotoSec.Width - 24);
            _btnFotoKaydet.Left = Math.Max(128, kart.Width - _btnFotoKaydet.Width - 24);
            _btnFotoKaydet.Top = 64;
            bilgiGrid.Width = Math.Max(300, kart.Width - 48);
        }
        kart.Resize += (_, _) => Konumlandir();
        Konumlandir();

        // ------------------------------------------------------- Ilan Sekmeleri
        _sekmeler.Dock = DockStyle.Fill;
        _sekmeler.Font = TemaRenkleri.AltBaslikFont(9.5f);
        KoyuSekmeStili.Uygula(_sekmeler);

        var tabAktif = new TabPage("Aktif İlanlarım") { BackColor = TemaRenkleri.ArkaPlan, Padding = new Padding(12) };
        var tabGecmis = new TabPage("Geçmiş İlanlarım") { BackColor = TemaRenkleri.ArkaPlan, Padding = new Padding(12) };

        _lblAktifOzet.Text = "Yükleniyor...";
        _lblAktifOzet.Font = TemaRenkleri.GovdeFont(9.5f);
        _lblAktifOzet.ForeColor = TemaRenkleri.MetinSoluk;
        _lblAktifOzet.AutoSize = true;
        _lblAktifOzet.Location = new Point(4, 12);

        _btnYeniIlan.Text = "＋ Yeni İlan Ver";
        _btnYeniIlan.Size = new Size(150, 36);
        _btnYeniIlan.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _btnYeniIlan.Location = new Point(760, 4);
        _btnYeniIlan.Click += async (_, _) => await YeniIlanAcAsync();

        _btnAktifAc.Text = "İlanı Aç";
        _btnAktifAc.Size = new Size(110, 36);
        _btnAktifAc.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _btnAktifAc.Location = new Point(640, 4);
        _btnAktifAc.NormalRenk = TemaRenkleri.LacivertKoyu;
        _btnAktifAc.Click += (_, _) => IlanAc(_aktifIlanlar, _dgvAktif);

        var aktifUst = new Panel { Dock = DockStyle.Top, Height = 44, BackColor = TemaRenkleri.ArkaPlan };
        aktifUst.Controls.Add(_lblAktifOzet);
        aktifUst.Controls.Add(_btnYeniIlan);
        aktifUst.Controls.Add(_btnAktifAc);
        aktifUst.Resize += (_, _) =>
        {
            _btnYeniIlan.Left = Math.Max(200, aktifUst.Width - _btnYeniIlan.Width - 4);
            _btnAktifAc.Left = Math.Max(80, _btnYeniIlan.Left - _btnAktifAc.Width - 10);
        };

        TabloStili.Uygula(_dgvAktif);
        _dgvAktif.Dock = DockStyle.Fill;
        _dgvAktif.DoubleClick += (_, _) => IlanAc(_aktifIlanlar, _dgvAktif);

        tabAktif.Controls.Add(_dgvAktif);
        tabAktif.Controls.Add(aktifUst);

        _lblGecmisOzet.Text = "Yükleniyor...";
        _lblGecmisOzet.Font = TemaRenkleri.GovdeFont(9.5f);
        _lblGecmisOzet.ForeColor = TemaRenkleri.MetinSoluk;
        _lblGecmisOzet.AutoSize = true;
        _lblGecmisOzet.Location = new Point(4, 12);

        _btnGecmisAc.Text = "İlanı Aç";
        _btnGecmisAc.Size = new Size(110, 36);
        _btnGecmisAc.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _btnGecmisAc.Location = new Point(760, 4);
        _btnGecmisAc.NormalRenk = TemaRenkleri.LacivertKoyu;
        _btnGecmisAc.Click += (_, _) => IlanAc(_gecmisIlanlar, _dgvGecmis);

        var gecmisUst = new Panel { Dock = DockStyle.Top, Height = 44, BackColor = TemaRenkleri.ArkaPlan };
        gecmisUst.Controls.Add(_lblGecmisOzet);
        gecmisUst.Controls.Add(_btnGecmisAc);
        gecmisUst.Resize += (_, _) => _btnGecmisAc.Left = Math.Max(4, gecmisUst.Width - _btnGecmisAc.Width - 4);

        TabloStili.Uygula(_dgvGecmis);
        _dgvGecmis.Dock = DockStyle.Fill;
        _dgvGecmis.DoubleClick += (_, _) => IlanAc(_gecmisIlanlar, _dgvGecmis);

        tabGecmis.Controls.Add(_dgvGecmis);
        tabGecmis.Controls.Add(gecmisUst);

        _sekmeler.TabPages.AddRange(new[] { tabAktif, tabGecmis });

        Controls.Add(_sekmeler);
        Controls.Add(kart);
    }

    private static void BilgiAlaniEkle(TableLayoutPanel grid, int sutun, string etiket, TextBox kutu)
    {
        var lbl = new Label
        {
            Text = etiket,
            Dock = DockStyle.Fill,
            Font = TemaRenkleri.KucukFont(8.5f),
            ForeColor = TemaRenkleri.MetinSoluk,
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = new Padding(0)
        };

        kutu.Dock = DockStyle.Fill;
        kutu.Font = TemaRenkleri.GovdeFont(9.75f);
        kutu.BorderStyle = BorderStyle.FixedSingle;
        kutu.BackColor = TemaRenkleri.GirdiArkaPlan;
        kutu.ForeColor = TemaRenkleri.MetinKoyu;
        kutu.ReadOnly = true;
        kutu.TabStop = false;
        kutu.Margin = new Padding(0, 2, 12, 0);

        grid.Controls.Add(lbl, sutun, 0);
        grid.Controls.Add(kutu, sutun, 1);
    }

    private void AvatarCiz(object? sender, PaintEventArgs e)
    {
        if (_avatarKutusu.Image is not null) return;

        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var firca = new SolidBrush(TemaRenkleri.Mor);
        e.Graphics.FillEllipse(firca, 4, 4, _avatarKutusu.Width - 8, _avatarKutusu.Height - 8);

        var ad = _oturum.AktifKullanici?.AdSoyad ?? "MP";
        var basHarfler = string.Concat(ad.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(s => char.ToUpperInvariant(s[0])));
        if (string.IsNullOrEmpty(basHarfler)) basHarfler = "MP";

        using var yaziFirca = new SolidBrush(Color.White);
        using var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        e.Graphics.DrawString(basHarfler, TemaRenkleri.BaslikFont(20f), yaziFirca, new RectangleF(0, 0, _avatarKutusu.Width, _avatarKutusu.Height), format);
    }

    private void FotoSec_Click(object? sender, EventArgs e)
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Profil Fotoğrafı Seç",
            Filter = "Resim Dosyaları|*.png;*.jpg;*.jpeg;*.webp"
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        try
        {
            _secilenFotoYolu = dialog.FileName;
            _avatarKutusu.Image?.Dispose();
            using var stream = File.OpenRead(_secilenFotoYolu);
            _avatarKutusu.Image = Image.FromStream(stream);
            _btnFotoKaydet.Visible = true;
        }
        catch
        {
            ToastBildirim.Goster(this, "Görsel Hatası", "Seçilen fotoğraf yüklenemedi.", basarili: false);
        }
    }

    public async Task YenileAsync()
    {
        var k = _oturum.AktifKullanici;
        if (k is null)
            return;

        _lblAdBaslik.Text = k.AdSoyad;
        _lblMeta.Text = $"{k.Eposta}  •  {_oturum.YoneticiMi switch { true => "Yönetici", false => "Öğrenci" }}  •  Öğrenci No: {k.OgrenciNo ?? "-"}";
        _txtAdSoyad.Text = k.AdSoyad;
        _txtOgrenciNo.Text = k.OgrenciNo ?? "-";
        _txtUniversite.Text = k.Universite;
        _txtBolum.Text = k.Bolum;

        _secilenFotoYolu = k.ProfilFotoYolu;
        _btnFotoKaydet.Visible = false;
        AvatarGuncelle(k.ProfilFotoYolu);

        _aktifIlanlar = await _ilanServisi.KullaniciIlanlariniListeleAsync(k.KullaniciId, "Aktif");
        _gecmisIlanlar = await _ilanServisi.KullaniciIlanlariniListeleAsync(k.KullaniciId, "Gecmis");

        _dgvAktif.DataSource = _aktifIlanlar.Select(i => new
        {
            Başlık = i.Baslik,
            Kategori = i.KategoriAdi,
            Tür = i.IlanTuru == IlanTurleri.Satis ? "Satılık" : "İhtiyaç",
            Tutar = $"{i.GosterilenTutar:N2} ₺",
            Görüntülenme = i.GoruntulenmeSayisi,
            Tarih = i.OlusturmaTarihi.ToString("dd.MM.yyyy")
        }).ToList();

        _dgvGecmis.DataSource = _gecmisIlanlar.Select(i => new
        {
            Başlık = i.Baslik,
            Kategori = i.KategoriAdi,
            Tür = i.IlanTuru == IlanTurleri.Satis ? "Satılık" : "İhtiyaç",
            Tutar = $"{i.GosterilenTutar:N2} ₺",
            Durum = i.IlanDurumu == IlanDurumlari.Satildi ? "Satıldı" : i.IlanDurumu,
            Tarih = (i.GuncellemeTarihi ?? i.OlusturmaTarihi).ToString("dd.MM.yyyy")
        }).ToList();

        _lblAktifOzet.Text = _aktifIlanlar.Count == 0
            ? "Henüz aktif ilanınız yok. İlk ilanınızı oluşturarak başlayın."
            : $"{_aktifIlanlar.Count} aktif ilan";

        _lblGecmisOzet.Text = _gecmisIlanlar.Count == 0
            ? "Henüz geçmiş ilanınız yok."
            : $"{_gecmisIlanlar.Count} geçmiş ilan";

        _btnAktifAc.Enabled = _aktifIlanlar.Count > 0;
        _btnGecmisAc.Enabled = _gecmisIlanlar.Count > 0;
    }

    private void AvatarGuncelle(string? yol)
    {
        _avatarKutusu.Image?.Dispose();
        _avatarKutusu.Image = null;

        if (!string.IsNullOrWhiteSpace(yol) && File.Exists(yol))
        {
            try
            {
                using var stream = File.OpenRead(yol);
                _avatarKutusu.Image = Image.FromStream(stream);
            }
            catch
            {
                // Bozuk/tasinmis dosya durumunda bas harfler gosterilir.
            }
        }

        _avatarKutusu.Invalidate();
    }

    private async Task YeniIlanAcAsync()
    {
        var k = _oturum.AktifKullanici;
        if (k is null) return;

        using var form = new IlanDuzenleForm(_ilanServisi, _kategoriServisi, k.KullaniciId);
        if (form.ShowDialog(this) == DialogResult.OK)
        {
            ToastBildirim.Goster(this, "İlan Yayınlandı", "İlanınız aktif ilanlarınıza eklendi.");
            await YenileAsync();
        }
    }

    private void IlanAc(IReadOnlyList<Ilan> liste, DataGridView dgv)
    {
        if (dgv.CurrentRow is null) return;
        int idx = dgv.CurrentRow.Index;
        if (idx < 0 || idx >= liste.Count) return;

        using var form = new IlanDetayForm(
            liste[idx].IlanId,
            _ilanServisi,
            _kategoriServisi,
            _teklifServisi,
            _sosyalServis,
            _raporServisi,
            _oturum);
        form.ShowDialog(this);
        _ = YenileAsync();
    }

    private async Task FotoKaydetAsync()
    {
        var k = _oturum.AktifKullanici;
        if (k is null || string.IsNullOrWhiteSpace(_secilenFotoYolu))
            return;

        _btnFotoKaydet.Enabled = false;
        try
        {
            string kaliciYol = FotografiKaliciDepoyaKopyala(k.KullaniciId, _secilenFotoYolu);

            var guncelleme = await ProfilServisiGuncelleAsync(k, kaliciYol);
            if (!guncelleme.Basarili || guncelleme.Veri is null)
            {
                ToastBildirim.Goster(this, "Güncelleme Başarısız", guncelleme.Mesaj, basarili: false);
                return;
            }

            _secilenFotoYolu = kaliciYol;
            _oturum.OturumAc(guncelleme.Veri);
            await YenileAsync();
            _profilGuncellendiCallback?.Invoke();
            ToastBildirim.Goster(this, "Fotoğraf Güncellendi", "Profil fotoğrafınız kaydedildi.");
        }
        catch (Exception ex)
        {
            ToastBildirim.Goster(this, "Güncelleme Hatası", ex.Message, basarili: false);
        }
        finally
        {
            _btnFotoKaydet.Enabled = true;
        }
    }

    private Task<IslemSonucu<Kullanici>> ProfilServisiGuncelleAsync(Kullanici k, string fotoYolu)
    {
        // Profil servisi, oturumdaki kullanici uzerinden cagrilir. Servis bagimliligi
        // ana kabukta tutuldugu icin burada yalnizca fotograf alanini gonderiyoruz.
        return _kullaniciServisi.ProfilGuncelleAsync(
            k.KullaniciId,
            k.Rol,
            new ProfilGuncellemeIstegi
            {
                KullaniciId = k.KullaniciId,
                AdSoyad = k.AdSoyad,
                OgrenciNo = k.OgrenciNo,
                Universite = k.Universite,
                Bolum = k.Bolum,
                ProfilFotoYolu = fotoYolu
            });
    }

    private static string FotografiKaliciDepoyaKopyala(int kullaniciId, string kaynak)
    {
        string klasor = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "MakuPazar",
            "Profil");
        Directory.CreateDirectory(klasor);

        string uzanti = Path.GetExtension(kaynak);
        if (string.IsNullOrWhiteSpace(uzanti)) uzanti = ".png";

        string hedef = Path.Combine(klasor, $"profil_{kullaniciId}_{DateTime.Now:yyyyMMddHHmmss}{uzanti}");
        File.Copy(kaynak, hedef, overwrite: true);
        return hedef;
    }
}
