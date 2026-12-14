using System.Globalization;
using MakuPazar.Core.Models;
using MakuPazar.Core.Services;
using MakuPazar.WinForms.UI;

namespace MakuPazar.WinForms.Controls;

/// <summary>
/// Satin alma talepleri ve tekliflerin yonetildigi ekran.
/// Teklif; kabul edilebilir, reddedilebilir veya farkli bir fiyatla karsi teklife cevrilebilir.
/// Sira her zaman teklifi alan taraftadir.
/// </summary>
public sealed class TeklifEslesmeKontrolu : UserControl
{
    private readonly TeklifVeEslesmeServisi _teklifServisi;
    private readonly IlanServisi _ilanServisi;
    private readonly KategoriServisi _kategoriServisi;
    private readonly SiparisVeMesajServisi _sosyalServis;
    private readonly RaporVeYonetimServisi _raporServisi;
    private readonly OturumBaglami _oturum;

    private readonly DataGridView _dgvTeklifler = new();
    private readonly ModernButon _btnKabul = new();
    private readonly ModernButon _btnRed = new();
    private readonly ModernButon _btnKarsiTeklif = new();
    private readonly Label _lblTeklifBilgi = new();

    private IReadOnlyList<Teklif> _teklifler = Array.Empty<Teklif>();

    private readonly NeonBosDurum _teklifBos = new()
    {
        Simge = BosDurumSimgesi.Yuzde,
        Baslik = "Henüz teklif yok",
        AltBaslik = "Satın alma talepleri ve teklifler burada listelenir.",
        Dock = DockStyle.Fill
    };

    public TeklifEslesmeKontrolu(
        TeklifVeEslesmeServisi teklifServisi,
        IlanServisi ilanServisi,
        KategoriServisi kategoriServisi,
        SiparisVeMesajServisi sosyalServis,
        RaporVeYonetimServisi raporServisi,
        OturumBaglami oturum)
    {
        _teklifServisi = teklifServisi;
        _ilanServisi = ilanServisi;
        _kategoriServisi = kategoriServisi;
        _sosyalServis = sosyalServis;
        _raporServisi = raporServisi;
        _oturum = oturum;

        Dock = DockStyle.Fill;
        BackColor = TemaRenkleri.ArkaPlan;
        Padding = new Padding(22);

        ArayuzuOlustur();
    }

    private void ArayuzuOlustur()
    {
        // Kalıcı bilgi etiketi
        _lblTeklifBilgi.Text = "Satın alma talepleri ilan sayfasından gönderilir. Yanıtlamak için listeden bir teklif seçin.";
        _lblTeklifBilgi.Dock = DockStyle.Top;
        _lblTeklifBilgi.Height = 58;
        _lblTeklifBilgi.BackColor = TemaRenkleri.BilgiSeridiArka;
        _lblTeklifBilgi.ForeColor = TemaRenkleri.MetinKoyu;
        _lblTeklifBilgi.Font = TemaRenkleri.KucukFont(9f);
        _lblTeklifBilgi.Padding = new Padding(12, 4, 12, 4);
        _lblTeklifBilgi.TextAlign = ContentAlignment.MiddleLeft;
        _lblTeklifBilgi.Margin = new Padding(0, 0, 0, 8);

        // Alt buton barı
        var altBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 56,
            BackColor = TemaRenkleri.ArkaPlan,
            Padding = new Padding(0, 10, 0, 0),
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false
        };

        _btnKabul.Text = "✔ Kabul Et";
        _btnKabul.Size = new Size(126, 36);
        _btnKabul.NormalRenk = TemaRenkleri.Basari;
        _btnKabul.HoverRenk = Color.FromArgb(5, 150, 105);
        _btnKabul.Click += async (_, _) => await TeklifYanitlaAsync(kabulEt: true);

        _btnRed.Text = "✖ Reddet";
        _btnRed.Size = new Size(112, 36);
        _btnRed.NormalRenk = TemaRenkleri.Hata;
        _btnRed.HoverRenk = Color.FromArgb(185, 28, 28);
        _btnRed.Click += async (_, _) => await TeklifYanitlaAsync(kabulEt: false);

        _btnKarsiTeklif.Text = "↩ Karşı Teklif Ver";
        _btnKarsiTeklif.Size = new Size(168, 36);
        _btnKarsiTeklif.NormalRenk = TemaRenkleri.Uyari;
        _btnKarsiTeklif.HoverRenk = Color.FromArgb(217, 119, 6);
        _btnKarsiTeklif.Click += async (_, _) => await KarsiTeklifVerAsync();

        altBar.Controls.Add(_btnKabul);
        altBar.Controls.Add(_btnRed);
        altBar.Controls.Add(_btnKarsiTeklif);

        // Teklif listesi
        var listeAlani = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = TemaRenkleri.ArkaPlan,
            Padding = new Padding(0, 8, 0, 0)
        };

        TabloStili.Uygula(_dgvTeklifler);
        _dgvTeklifler.Dock = DockStyle.Fill;
        _dgvTeklifler.BackgroundColor = TemaRenkleri.ArkaPlan;
        _dgvTeklifler.BorderStyle = BorderStyle.None;
        _dgvTeklifler.RowHeadersVisible = false;
        _dgvTeklifler.ReadOnly = true;
        _dgvTeklifler.MultiSelect = false;
        _dgvTeklifler.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _dgvTeklifler.SelectionChanged += (_, _) => ButonlariGuncelle();

        _teklifBos.Dock = DockStyle.Fill;
        _teklifBos.BringToFront();
        _teklifBos.Visible = false;

        listeAlani.Controls.Add(_dgvTeklifler);
        listeAlani.Controls.Add(_teklifBos);

        Controls.Add(listeAlani);
        Controls.Add(altBar);
        Controls.Add(_lblTeklifBilgi);

        ButonlariGuncelle();
    }

    private Teklif? SeciliTeklif()
    {
        if (_dgvTeklifler.CurrentRow is null) return null;
        int idx = _dgvTeklifler.CurrentRow.Index;
        return idx >= 0 && idx < _teklifler.Count ? _teklifler[idx] : null;
    }

    private async Task TeklifYanitlaAsync(bool kabulEt)
    {
        if (_oturum.AktifKullanici is null) return;

        var teklif = SeciliTeklif();
        if (teklif is null) return;

        var sonuc = await _teklifServisi.TeklifYanitlaAsync(
            teklif.TeklifId,
            _oturum.AktifKullanici.KullaniciId,
            kabulEt);

        ToastBildirim.Goster(
            this,
            sonuc.Basarili ? (kabulEt ? "Teklif Kabul Edildi" : "Teklif Reddedildi") : "Uyarı",
            sonuc.Mesaj,
            sonuc.Basarili);

        await YenileAsync();
    }

    private async Task KarsiTeklifVerAsync()
    {
        if (_oturum.AktifKullanici is null) return;

        var teklif = SeciliTeklif();
        if (teklif is null) return;

        string? metin = GirdiKutusuSor(
            "Karşı Teklif Ver",
            $"{teklif.IlanBaslik} için karşı teklif tutarınız (₺):",
            teklif.TeklifTutari.ToString("0.##"));

        if (metin is null) return;

        if (!decimal.TryParse(
                metin.Replace(',', '.'),
                NumberStyles.Any,
                CultureInfo.InvariantCulture,
                out decimal tutar) || tutar <= 0)
        {
            ToastBildirim.Goster(this, "Geçersiz Tutar", "Geçerli bir karşı teklif tutarı giriniz.", basarili: false);
            return;
        }

        var sonuc = await _teklifServisi.TeklifKarsiTeklifGonderAsync(
            teklif.TeklifId,
            _oturum.AktifKullanici.KullaniciId,
            tutar);

        ToastBildirim.Goster(this, sonuc.Basarili ? "Karşı Teklif Gönderildi" : "Uyarı", sonuc.Mesaj, sonuc.Basarili);
        await YenileAsync();
    }

    private void ButonlariGuncelle()
    {
        var kullanici = _oturum.AktifKullanici;
        var teklif = SeciliTeklif();

        if (kullanici is null || teklif is null)
        {
            _btnKabul.Visible = false;
            _btnRed.Visible = false;
            _btnKarsiTeklif.Visible = false;
            _lblTeklifBilgi.Text = "Satın alma talepleri ilan sayfasından gönderilir. Yanıtlamak için listeden bir teklif seçin.";
            return;
        }

        bool taraf = teklif.IlanSahibiId == kullanici.KullaniciId ||
                     teklif.TeklifVerenId == kullanici.KullaniciId;
        bool beklemede = teklif.Durum == TeklifDurumlari.Beklemede;
        bool siraBende = taraf && beklemede && !teklif.SonTeklifSahibiMi(kullanici.KullaniciId);

        _btnKabul.Visible = siraBende;
        _btnRed.Visible = siraBende;
        _btnKarsiTeklif.Visible = siraBende;

        if (!beklemede)
        {
            _lblTeklifBilgi.Text = teklif.Durum switch
            {
                TeklifDurumlari.KabulEdildi => "Bu teklif kabul edilmiş.",
                TeklifDurumlari.Reddedildi => "Bu teklif reddedilmiş.",
                _ => $"Bu teklifin durumu: {teklif.Durum}."
            } + AciklamaEki(teklif);
            return;
        }

        if (siraBende)
        {
            _lblTeklifBilgi.Text =
                $"Karşı taraf {teklif.TeklifTutari:N2} ₺ teklif etti. Sıra sizde: kabul edebilir, " +
                "reddedebilir veya farklı bir fiyatla karşı teklif verebilirsiniz." + AciklamaEki(teklif);
            return;
        }

        _lblTeklifBilgi.Text =
            $"Son teklif size ait ({teklif.TeklifTutari:N2} ₺). Karşı tarafın yanıtı bekleniyor." + AciklamaEki(teklif);
    }

    private static string AciklamaEki(Teklif teklif) =>
        string.IsNullOrWhiteSpace(teklif.Aciklama) ? string.Empty : $"\nAçıklama: {teklif.Aciklama}";

    private static string? GirdiKutusuSor(string baslik, string soru, string varsayilan)
    {
        using var form = new Form
        {
            Text = baslik,
            Size = new Size(460, 200),
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            BackColor = TemaRenkleri.KartArkaPlan
        };

        var lbl = new Label
        {
            Text = soru,
            ForeColor = TemaRenkleri.MetinKoyu,
            Font = TemaRenkleri.GovdeFont(9.5f),
            Location = new Point(18, 18),
            Size = new Size(406, 44)
        };

        var txt = new TextBox
        {
            Text = varsayilan,
            BackColor = TemaRenkleri.GirdiArkaPlan,
            ForeColor = TemaRenkleri.MetinKoyu,
            BorderStyle = BorderStyle.FixedSingle,
            Location = new Point(18, 68),
            Size = new Size(406, 30),
            Font = TemaRenkleri.GovdeFont(10f)
        };

        var btn = new ModernButon
        {
            Text = "Gönder",
            Location = new Point(284, 112),
            Size = new Size(140, 38),
            DialogResult = DialogResult.OK
        };

        form.AcceptButton = btn;
        form.Controls.AddRange(new Control[] { lbl, txt, btn });
        return form.ShowDialog() == DialogResult.OK ? txt.Text : null;
    }

    public async Task YenileAsync()
    {
        if (_oturum.AktifKullanici is null) return;
        int id = _oturum.AktifKullanici.KullaniciId;

        _teklifler = await _teklifServisi.KullaniciTeklifleriniGetirAsync(id);

        _teklifBos.Visible = _teklifler.Count == 0;
        if (_teklifler.Count > 0)
        {
            _dgvTeklifler.BringToFront();
        }
        else
        {
            _teklifBos.BringToFront();
        }

        _dgvTeklifler.DataSource = _teklifler.Select(t => new
        {
            Yön = t.IlanSahibiId == id ? "Gelen Teklif" : "Giden Teklif",
            İlan = t.IlanBaslik,
            KarşıTaraf = t.IlanSahibiId == id ? t.TeklifVerenAdSoyad : t.IlanSahibiAdSoyad,
            Tutar = $"{t.TeklifTutari:N2} ₺",
            Açıklama = string.IsNullOrWhiteSpace(t.Aciklama) ? "—" : t.Aciklama,
            KarşıTeklif = t.KarsiTeklifSayisi == 0 ? "—" : $"{t.KarsiTeklifSayisi} kez",
            Sıra = t.Durum != TeklifDurumlari.Beklemede
                ? "—"
                : t.SonTeklifSahibiMi(id) ? "Karşı tarafta" : "Sizde",
            Durum = t.Durum == TeklifDurumlari.Beklemede && t.KarsiTeklifSayisi > 0
                ? "Karşı teklif"
                : t.Durum,
            Tarih = t.OlusturmaTarihi.ToString("dd.MM.yyyy HH:mm")
        }).ToList();

        if (_dgvTeklifler.Columns["Açıklama"] is { } aciklamaKolonu)
        {
            aciklamaKolonu.FillWeight = 170;
            aciklamaKolonu.DefaultCellStyle.WrapMode = DataGridViewTriState.False;
        }

        ButonlariGuncelle();
    }
}
