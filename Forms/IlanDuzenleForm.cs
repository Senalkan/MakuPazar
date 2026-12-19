using MakuPazar.Core.Models;
using MakuPazar.Core.Services;
using MakuPazar.WinForms.UI;

namespace MakuPazar.WinForms;

/// <summary>
/// Yeni Satis / Ihtiyac ilani olusturma veya mevcut ilani duzenleme formu (Dark Tema).
/// </summary>
public sealed class IlanDuzenleForm : Form
{
    private readonly IlanServisi _ilanServisi;
    private readonly KategoriServisi _kategoriServisi;
    private readonly int _kullaniciId;
    private readonly Ilan? _duzenlenecekIlan;

    private readonly RadioButton _rbSatis = new();
    private readonly RadioButton _rbIhtiyac = new();
    private readonly ComboBox _cmbKategori = new();
    private readonly ComboBox _cmbUrunDurumu = new();
    private readonly ComboBox _cmbIlanDurumu = new();
    private readonly Label _lblTutarBaslik = new();
    private readonly Label _lblUrunDurumu = new();
    private readonly Label _lblIlanDurumu = new();
    private readonly TextBox _txtBaslik = new();
    private readonly TextBox _txtTutar = new();
    private readonly TextBox _txtAciklama = new();
    private readonly PictureBox _picOnizleme = new();
    private readonly ModernButon _btnFotoSec = new();
    private readonly ModernButon _btnKaydet = new();

    private string? _secilenFotoYolu;

    public IlanDuzenleForm(
        IlanServisi ilanServisi,
        KategoriServisi kategoriServisi,
        int kullaniciId,
        Ilan? duzenlenecekIlan = null)
    {
        _ilanServisi = ilanServisi;
        _kategoriServisi = kategoriServisi;
        _kullaniciId = kullaniciId;
        _duzenlenecekIlan = duzenlenecekIlan;

        Text = duzenlenecekIlan is null ? "MaküPazar — Yeni İlan Oluştur" : "MaküPazar — İlanı Düzenle";
        Size = new Size(640, 650);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        BackColor = TemaRenkleri.ArkaPlan;

        ArayuzuOlustur();
        Load += async (_, _) =>
        {
            try
            {
                AnimasyonYardimcisi.FormOpaklikGirisi(this, 180);
                await KategorileriYukleAsync();
            }
            catch (Exception ex)
            {
                Program.HataKaydet(ex);
                ToastBildirim.Goster(
                    this,
                    "Form Yüklenemedi",
                    "Form açılırken beklenmeyen bir hata oluştu. Lütfen tekrar deneyin.",
                    basarili: false);
            }
        };
    }

    private void ArayuzuOlustur()
    {
        var kart = new YuvarlakKartPanel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(16),
            Padding = new Padding(24),
            KartRengi = TemaRenkleri.KartArkaPlan,
            KenarlikRengi = TemaRenkleri.Kenarlik
        };

        var lblBaslik = new Label
        {
            Text = _duzenlenecekIlan is null ? "Yeni İlan Yayınla" : "İlan Bilgilerini Güncelle",
            Font = TemaRenkleri.BaslikFont(15f),
            ForeColor = TemaRenkleri.MetinKoyu,
            Location = new Point(24, 18),
            AutoSize = true
        };

        // Ilan Turu secimi
        _rbSatis.Text = "Satış İlanı (Ürün Satıyorum)";
        _rbSatis.ForeColor = TemaRenkleri.MetinKoyu;
        _rbSatis.Font = TemaRenkleri.AltBaslikFont(9.5f);
        _rbSatis.Location = new Point(24, 58);
        _rbSatis.AutoSize = true;
        _rbSatis.Checked = true;
        _rbSatis.CheckedChanged += (_, _) => IlanTuruDegisti();

        _rbIhtiyac.Text = "İhtiyaç İlanı (Ürün Arıyorum)";
        _rbIhtiyac.ForeColor = TemaRenkleri.MetinKoyu;
        _rbIhtiyac.Font = TemaRenkleri.AltBaslikFont(9.5f);
        _rbIhtiyac.Location = new Point(268, 58);
        _rbIhtiyac.AutoSize = true;
        _rbIhtiyac.CheckedChanged += (_, _) => IlanTuruDegisti();

        if (_duzenlenecekIlan is not null)
        {
            bool ihtiyacMi = string.Equals(_duzenlenecekIlan.IlanTuru, IlanTurleri.Ihtiyac, StringComparison.OrdinalIgnoreCase);
            _rbSatis.Checked = !ihtiyacMi;
            _rbIhtiyac.Checked = ihtiyacMi;
            _rbSatis.Enabled = false;
            _rbIhtiyac.Enabled = false;
        }

        // Kategori & Urun Durumu
        EtiketEkle(kart, "Kategori *", 24, 96);
        _cmbKategori.DropDownStyle = ComboBoxStyle.DropDownList;
        _cmbKategori.BackColor = TemaRenkleri.GirdiArkaPlan;
        _cmbKategori.ForeColor = TemaRenkleri.MetinKoyu;
        _cmbKategori.Font = TemaRenkleri.GovdeFont(10f);
        _cmbKategori.Location = new Point(24, 118);
        _cmbKategori.Size = new Size(276, 30);

        _lblUrunDurumu.Text = "Ürün Durumu *";
        _lblUrunDurumu.Font = TemaRenkleri.AltBaslikFont(9f);
        _lblUrunDurumu.ForeColor = TemaRenkleri.MetinKoyu;
        _lblUrunDurumu.Location = new Point(322, 96);
        _lblUrunDurumu.AutoSize = true;

        _cmbUrunDurumu.DropDownStyle = ComboBoxStyle.DropDownList;
        _cmbUrunDurumu.BackColor = TemaRenkleri.GirdiArkaPlan;
        _cmbUrunDurumu.ForeColor = TemaRenkleri.MetinKoyu;
        _cmbUrunDurumu.Font = TemaRenkleri.GovdeFont(10f);
        _cmbUrunDurumu.Location = new Point(322, 118);
        _cmbUrunDurumu.Size = new Size(270, 30);
        _cmbUrunDurumu.Items.AddRange(new object[]
        {
            new Secenek("Sıfır", UrunDurumlari.Sifir),
            new Secenek("Yeni Gibi", UrunDurumlari.YeniGibi),
            new Secenek("İyi", UrunDurumlari.Iyi),
            new Secenek("Orta", UrunDurumlari.Orta)
        });
        _cmbUrunDurumu.SelectedIndex = 2;

        // Baslik
        EtiketEkle(kart, "İlan Başlığı *", 24, 160);
        KutuBicimlendir(_txtBaslik, 24, 182, 568);

        // Fiyat (yalnizca satis ilanlarinda)
        _lblTutarBaslik.Text = "Fiyat (₺) *";
        _lblTutarBaslik.Font = TemaRenkleri.AltBaslikFont(9f);
        _lblTutarBaslik.ForeColor = TemaRenkleri.MetinKoyu;
        _lblTutarBaslik.Location = new Point(24, 226);
        _lblTutarBaslik.AutoSize = true;
        KutuBicimlendir(_txtTutar, 24, 248, 276);

        // Duzenleme modunda Ilan Durumu
        _lblIlanDurumu.Text = "İlan Durumu";
        _lblIlanDurumu.Font = TemaRenkleri.AltBaslikFont(9f);
        _lblIlanDurumu.ForeColor = TemaRenkleri.MetinKoyu;
        _lblIlanDurumu.Location = new Point(322, 226);
        _lblIlanDurumu.AutoSize = true;
        _lblIlanDurumu.Visible = _duzenlenecekIlan is not null;

        _cmbIlanDurumu.DropDownStyle = ComboBoxStyle.DropDownList;
        _cmbIlanDurumu.BackColor = TemaRenkleri.GirdiArkaPlan;
        _cmbIlanDurumu.ForeColor = TemaRenkleri.MetinKoyu;
        _cmbIlanDurumu.Font = TemaRenkleri.GovdeFont(10f);
        _cmbIlanDurumu.Location = new Point(322, 248);
        _cmbIlanDurumu.Size = new Size(270, 30);
        _cmbIlanDurumu.Items.AddRange(new object[] { IlanDurumlari.Aktif, IlanDurumlari.Pasif, IlanDurumlari.Satildi });
        _cmbIlanDurumu.SelectedIndex = 0;
        _cmbIlanDurumu.Visible = _duzenlenecekIlan is not null;

        // Aciklama
        EtiketEkle(kart, "Açıklama *", 24, 290);
        _txtAciklama.Multiline = true;
        _txtAciklama.ScrollBars = ScrollBars.Vertical;
        _txtAciklama.BorderStyle = BorderStyle.FixedSingle;
        _txtAciklama.BackColor = TemaRenkleri.GirdiArkaPlan;
        _txtAciklama.ForeColor = TemaRenkleri.MetinKoyu;
        _txtAciklama.Font = TemaRenkleri.GovdeFont(10f);
        _txtAciklama.Location = new Point(24, 312);
        _txtAciklama.Size = new Size(568, 96);

        // Fotograf
        EtiketEkle(kart, "Ürün Fotoğrafı (Opsiyonel)", 24, 422);
        _picOnizleme.Location = new Point(24, 446);
        _picOnizleme.Size = new Size(100, 82);
        _picOnizleme.SizeMode = PictureBoxSizeMode.Zoom;
        _picOnizleme.BackColor = TemaRenkleri.GirdiArkaPlan;
        _picOnizleme.BorderStyle = BorderStyle.FixedSingle;

        _btnFotoSec.Text = "Fotoğraf Seç";
        _btnFotoSec.Size = new Size(140, 38);
        _btnFotoSec.Location = new Point(140, 468);
        _btnFotoSec.NormalRenk = TemaRenkleri.LacivertKoyu;
        _btnFotoSec.HoverRenk = TemaRenkleri.Mor;
        _btnFotoSec.Click += FotoSec_Click;

        _btnKaydet.Text = _duzenlenecekIlan is null ? "İlanı Yayınla" : "Değişiklikleri Kaydet";
        _btnKaydet.Size = new Size(210, 44);
        _btnKaydet.Location = new Point(382, 540);
        _btnKaydet.Click += async (_, _) => await KaydetAsync();

        kart.Controls.AddRange(new Control[]
        {
            lblBaslik, _rbSatis, _rbIhtiyac, _cmbKategori, _lblUrunDurumu, _cmbUrunDurumu,
            _txtBaslik, _lblTutarBaslik, _txtTutar, _lblIlanDurumu, _cmbIlanDurumu,
            _txtAciklama, _picOnizleme, _btnFotoSec, _btnKaydet
        });

        Controls.Add(kart);

        if (_duzenlenecekIlan is not null)
        {
            _txtBaslik.Text = _duzenlenecekIlan.Baslik;
            _txtAciklama.Text = _duzenlenecekIlan.Aciklama;
            _txtTutar.Text = _duzenlenecekIlan.GosterilenTutar.ToString("0.##");
            _cmbIlanDurumu.SelectedItem = _duzenlenecekIlan.IlanDurumu;
            _secilenFotoYolu = _duzenlenecekIlan.KapakFotoYolu;
            if (!string.IsNullOrWhiteSpace(_secilenFotoYolu))
            {
                var mevcutFoto = GorselYukleyici.Yukle(_secilenFotoYolu, out _);
                if (mevcutFoto is not null)
                {
                    _picOnizleme.Image?.Dispose();
                    _picOnizleme.Image = mevcutFoto;
                }
            }
        }
        IlanTuruDegisti();
    }

    private static void EtiketEkle(Control sahip, string metin, int x, int y)
    {
        sahip.Controls.Add(new Label
        {
            Text = metin,
            Font = TemaRenkleri.AltBaslikFont(9f),
            ForeColor = TemaRenkleri.MetinKoyu,
            Location = new Point(x, y),
            AutoSize = true,
            UseMnemonic = false
        });
    }

    private static void KutuBicimlendir(TextBox kutu, int x, int y, int genislik)
    {
        kutu.BorderStyle = BorderStyle.FixedSingle;
        kutu.BackColor = TemaRenkleri.GirdiArkaPlan;
        kutu.ForeColor = TemaRenkleri.MetinKoyu;
        kutu.Font = TemaRenkleri.GovdeFont(10.5f);
        kutu.Location = new Point(x, y);
        kutu.Size = new Size(genislik, 30);
    }

    private void IlanTuruDegisti()
    {
        bool satis = _duzenlenecekIlan is null
            ? _rbSatis.Checked
            : string.Equals(_duzenlenecekIlan.IlanTuru, IlanTurleri.Satis, StringComparison.OrdinalIgnoreCase);
        _lblTutarBaslik.Text = satis ? "Satış Fiyatı (₺) *" : "Maksimum Bütçe (₺) *";
        _lblTutarBaslik.Visible = true;
        _txtTutar.Visible = true;
        _lblUrunDurumu.Visible = satis;
        _cmbUrunDurumu.Visible = satis;
    }

    private async Task KategorileriYukleAsync()
    {
        if (_kategoriServisi is null)
            return;

        IReadOnlyList<Kategori> kategoriler;
        try
        {
            kategoriler = await _kategoriServisi.AktifKategorileriGetirAsync();
        }
        catch (Exception ex)
        {
            Program.HataKaydet(ex);
            ToastBildirim.Goster(
                this,
                "Kategoriler Yüklenemedi",
                "Kategori listesi alınamadı. Bağlantıyı kontrol edip formu yeniden açın.",
                basarili: false);
            return;
        }

        _cmbKategori.Items.Clear();
        foreach (var k in kategoriler)
        {
            _cmbKategori.Items.Add(new Secenek(k.KategoriAdi, k.KategoriId.ToString()));
        }

        if (_cmbKategori.Items.Count > 0)
            _cmbKategori.SelectedIndex = 0;

        if (_duzenlenecekIlan is not null)
        {
            for (int i = 0; i < _cmbKategori.Items.Count; i++)
            {
                if (((Secenek)_cmbKategori.Items[i]!).Deger == _duzenlenecekIlan.KategoriId.ToString())
                {
                    _cmbKategori.SelectedIndex = i;
                    break;
                }
            }
            for (int i = 0; i < _cmbUrunDurumu.Items.Count; i++)
            {
                if (((Secenek)_cmbUrunDurumu.Items[i]!).Deger == _duzenlenecekIlan.UrunDurumu)
                {
                    _cmbUrunDurumu.SelectedIndex = i;
                    break;
                }
            }
        }
    }

    private void FotoSec_Click(object? sender, EventArgs e)
    {
        using var dlg = new OpenFileDialog
        {
            Title = "Ürün Fotoğrafı Seç",
            Filter = $"Resim Dosyaları|{GorselYukleyici.DesteklenenUzantilar}|Tüm Dosyalar|*.*"
        };
        if (dlg.ShowDialog(this) != DialogResult.OK)
            return;

        var yeniFoto = GorselYukleyici.Yukle(dlg.FileName, out string? hata);
        if (yeniFoto is null)
        {
            ToastBildirim.Goster(
                this,
                "Fotoğraf Seçilemedi",
                hata ?? "Bu fotoğraf açılamadı. Lütfen JPG veya PNG formatında bir görsel seçin.",
                basarili: false);
            return;
        }

        _secilenFotoYolu = dlg.FileName;
        _picOnizleme.Image?.Dispose();
        _picOnizleme.Image = yeniFoto;
    }

    private async Task KaydetAsync()
    {
        if (_cmbKategori.SelectedItem is not Secenek katSecenek)
        {
            ToastBildirim.Goster(this, "Eksik Bilgi", "Lütfen kategori seçiniz.", basarili: false);
            return;
        }

        bool satis = _duzenlenecekIlan is null
            ? _rbSatis.Checked
            : string.Equals(_duzenlenecekIlan.IlanTuru, IlanTurleri.Satis, StringComparison.OrdinalIgnoreCase);

        if (!decimal.TryParse(_txtTutar.Text.Replace(',', '.'),
                System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture,
                out decimal tutar) || tutar <= 0)
        {
            ToastBildirim.Goster(this, "Geçersiz Tutar", "Lütfen 0'dan büyük geçerli bir tutar giriniz.", basarili: false);
            return;
        }

        int kategoriId = int.Parse(katSecenek.Deger);
        string? urunDurumu = (_cmbUrunDurumu.SelectedItem as Secenek)?.Deger;

        _btnKaydet.Enabled = false;
        try
        {
            if (_duzenlenecekIlan is null)
            {
                var sonuc = await _ilanServisi.IlanOlusturAsync(new IlanOlusturIstegi
                {
                    KullaniciId = _kullaniciId,
                    KategoriId = kategoriId,
                    IlanTuru = satis ? IlanTurleri.Satis : IlanTurleri.Ihtiyac,
                    Baslik = _txtBaslik.Text,
                    Aciklama = _txtAciklama.Text,
                    Fiyat = satis ? tutar : null,
                    MaksimumButce = satis ? null : tutar,
                    UrunDurumu = satis ? urunDurumu : null,
                    FotoYolu = _secilenFotoYolu
                });

                if (!sonuc.Basarili)
                {
                    ToastBildirim.Goster(this, "Hata", sonuc.Mesaj, basarili: false);
                    return;
                }
            }
            else
            {
                string? yeniFotoYolu = string.Equals(
                    _secilenFotoYolu,
                    _duzenlenecekIlan.KapakFotoYolu,
                    StringComparison.OrdinalIgnoreCase)
                    ? null
                    : _secilenFotoYolu;

                var sonuc = await _ilanServisi.IlanGuncelleAsync(new IlanGuncelleIstegi
                {
                    IlanId = _duzenlenecekIlan.IlanId,
                    IslemYapanId = _kullaniciId,
                    KategoriId = kategoriId,
                    Baslik = _txtBaslik.Text,
                    Aciklama = _txtAciklama.Text,
                    Fiyat = satis ? tutar : null,
                    MaksimumButce = satis ? null : tutar,
                    UrunDurumu = satis ? urunDurumu : null,
                    IlanDurumu = _cmbIlanDurumu.SelectedItem?.ToString() ?? IlanDurumlari.Aktif,
                    FotoYolu = yeniFotoYolu
                });

                if (!sonuc.Basarili)
                {
                    ToastBildirim.Goster(this, "Hata", sonuc.Mesaj, basarili: false);
                    return;
                }
            }

            DialogResult = DialogResult.OK;
            Close();
        }
        finally
        {
            _btnKaydet.Enabled = true;
        }
    }

    private sealed record Secenek(string Etiket, string Deger)
    {
        public override string ToString() => Etiket;
    }
}
