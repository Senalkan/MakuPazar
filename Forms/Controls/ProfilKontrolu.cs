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
    private readonly Label _lblOgrenciNo = new();
    private readonly Label _lblUniversite = new();
    private readonly Label _lblBolum = new();
    private readonly ModernButon _btnFotoSec = new();

    private readonly Label _lblAktifSayi = new();
    private readonly Label _lblGecmisSayi = new();
    private readonly SekmeKontrolu _sekmeler = new();
    private readonly DataGridView _dgvAktif = new();
    private readonly DataGridView _dgvGecmis = new();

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

            KimlikKolonunuGizle(_dgvAktif);
            KimlikKolonunuGizle(_dgvGecmis);

            _lblAktifSayi.Text = _aktifIlanlar.Count.ToString();
            _lblGecmisSayi.Text = _gecmisIlanlar.Count.ToString();

            _aktifBos.Visible = _aktifIlanlar.Count == 0;
            _gecmisBos.Visible = _gecmisIlanlar.Count == 0;
            _dgvAktif.Visible = _aktifIlanlar.Count > 0;
            _dgvGecmis.Visible = _gecmisIlanlar.Count > 0;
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
            Aralik(14),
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
            ColumnCount = 2,
            RowCount = 1,
            Margin = Padding.Empty,
            Padding = new Padding(0, 0, 0, 12)
        };
        ozetPaneli.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        ozetPaneli.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        ozetPaneli.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        var aktifKart = OzetKarti("Aktif İlanlar", _lblAktifSayi, NeonCizim.Mor);
        aktifKart.Margin = new Padding(0, 0, 8, 0);

        var gecmisKart = OzetKarti("Geçmiş İlanlar", _lblGecmisSayi, NeonCizim.Camgobegi);
        gecmisKart.Margin = new Padding(8, 0, 0, 0);

        ozetPaneli.Controls.Add(aktifKart, 0, 0);
        ozetPaneli.Controls.Add(gecmisKart, 1, 0);

        var tabAlani = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.Transparent
        };

        _sekmeler.Dock = DockStyle.Fill;

        var sayfaAktif = _sekmeler.SekmeEkle("Aktif İlanlarım");
        var sayfaGecmis = _sekmeler.SekmeEkle("Geçmiş İlanlarım");
        _sekmeler.SeciliIndex = 0;

        TabloStili.Uygula(_dgvAktif);
        _dgvAktif.Dock = DockStyle.Fill;
        _dgvAktif.CellDoubleClick += IlanCiftTiklama;

        TabloStili.Uygula(_dgvGecmis);
        _dgvGecmis.Dock = DockStyle.Fill;
        _dgvGecmis.CellDoubleClick += IlanCiftTiklama;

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

        sayfaAktif.Controls.Add(aktifPaneli);
        sayfaGecmis.Controls.Add(gecmisPaneli);

        tabAlani.Controls.Add(_sekmeler);

        // Dolgu alanı önce, üst şerit sonra eklenir.
        sag.Controls.Add(tabAlani);
        sag.Controls.Add(ozetPaneli);
        return sag;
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

        _dgvAktif.DataSource = null;
        _dgvGecmis.DataSource = null;

        _lblAktifSayi.Text = "0";
        _lblGecmisSayi.Text = "0";

        _aktifBos.Visible = true;
        _gecmisBos.Visible = true;
        _dgvAktif.Visible = false;
        _dgvGecmis.Visible = false;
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
            Filter = "Resim dosyaları|*.jpg;*.jpeg;*.png;*.bmp",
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
