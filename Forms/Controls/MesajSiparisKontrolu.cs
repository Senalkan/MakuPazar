using MakuPazar.Core.Models;
using MakuPazar.Core.Services;
using MakuPazar.WinForms.UI;

namespace MakuPazar.WinForms.Controls;

/// <summary>
/// Ogrenciler arasi Mesajlasma ve Siparis/Elden Teslim Yonetimi ekrani.
/// </summary>
public sealed class MesajSiparisKontrolu : UserControl
{
    private readonly SiparisVeMesajServisi _servis;
    private readonly OturumBaglami _oturum;

    private readonly ListBox _lstKisiler = new();
    private readonly ListBox _lstMesajlar = new();
    private readonly TextBox _txtMesaj = new();
    private readonly ModernButon _btnGonder = new();
    private readonly Label _lblSohbetBaslik = new();

    private readonly DataGridView _dgvSiparisler = new();
    private readonly ModernButon _btnOnayla = new();
    private readonly ModernButon _btnTamamla = new();
    private readonly ModernButon _btnIptal = new();
    private readonly ModernButon _btnDegerlendir = new();

    private IReadOnlyList<SohbetKisisi> _kisiler = Array.Empty<SohbetKisisi>();
    private IReadOnlyList<Siparis> _siparisler = Array.Empty<Siparis>();
    private int? _seciliKarsiTarafId;

    public MesajSiparisKontrolu(SiparisVeMesajServisi servis, OturumBaglami oturum)
    {
        _servis = servis;
        _oturum = oturum;

        Dock = DockStyle.Fill;
        BackColor = TemaRenkleri.ArkaPlan;
        Padding = new Padding(22);

        ArayuzuOlustur();
    }

    private void ArayuzuOlustur()
    {
        var sekmeler = new TabControl { Dock = DockStyle.Fill, Font = TemaRenkleri.AltBaslikFont(9.5f) };
        KoyuSekmeStili.Uygula(sekmeler);
        var tabMesaj = new TabPage("💬 Mesajlarım") { BackColor = TemaRenkleri.ArkaPlan, Padding = new Padding(10) };
        var tabSiparis = new TabPage("📦 Siparişler & Elden Teslim") { BackColor = TemaRenkleri.ArkaPlan, Padding = new Padding(10) };

        // Mesajlasma Bolunmus Gorunum
        var bolucu = new SplitContainer
        {
            Dock = DockStyle.Fill,
            SplitterDistance = 280,
            BackColor = TemaRenkleri.ArkaPlan
        };

        _lstKisiler.Dock = DockStyle.Fill;
        _lstKisiler.BackColor = TemaRenkleri.KartArkaPlan;
        _lstKisiler.ForeColor = TemaRenkleri.MetinKoyu;
        _lstKisiler.BorderStyle = BorderStyle.FixedSingle;
        _lstKisiler.Font = TemaRenkleri.GovdeFont(10f);
        _lstKisiler.SelectedIndexChanged += async (_, _) => await KisiSecildiAsync();

        var solBaslik = new Label
        {
            Text = "Sohbet Geçmişi",
            Dock = DockStyle.Top,
            Height = 30,
            ForeColor = TemaRenkleri.MetinSoluk,
            Font = TemaRenkleri.AltBaslikFont(9.5f)
        };
        bolucu.Panel1.Controls.Add(_lstKisiler);
        bolucu.Panel1.Controls.Add(solBaslik);

        _lblSohbetBaslik.Text = "Sohbet görüntülemek için soldan bir öğrenci seçin";
        _lblSohbetBaslik.Dock = DockStyle.Top;
        _lblSohbetBaslik.Height = 34;
        _lblSohbetBaslik.ForeColor = TemaRenkleri.MetinKoyu;
        _lblSohbetBaslik.Font = TemaRenkleri.AltBaslikFont(10.5f);

        _lstMesajlar.Dock = DockStyle.Fill;
        _lstMesajlar.BackColor = TemaRenkleri.GirdiArkaPlan;
        _lstMesajlar.ForeColor = TemaRenkleri.MetinKoyu;
        _lstMesajlar.BorderStyle = BorderStyle.FixedSingle;
        _lstMesajlar.Font = TemaRenkleri.GovdeFont(10f);

        var gonderBar = new Panel { Dock = DockStyle.Bottom, Height = 48, Padding = new Padding(0, 8, 0, 0), BackColor = TemaRenkleri.ArkaPlan };
        _txtMesaj.PlaceholderText = "Mesajınızı yazın...";
        _txtMesaj.BackColor = TemaRenkleri.GirdiArkaPlan;
        _txtMesaj.ForeColor = TemaRenkleri.MetinKoyu;
        _txtMesaj.BorderStyle = BorderStyle.FixedSingle;
        _txtMesaj.Font = TemaRenkleri.GovdeFont(10f);
        _txtMesaj.Dock = DockStyle.Fill;

        _btnGonder.Text = "Gönder";
        _btnGonder.Dock = DockStyle.Right;
        _btnGonder.Width = 110;
        _btnGonder.Click += async (_, _) => await MesajGonderAsync();

        gonderBar.Controls.Add(_txtMesaj);
        gonderBar.Controls.Add(_btnGonder);

        bolucu.Panel2.Controls.Add(_lstMesajlar);
        bolucu.Panel2.Controls.Add(gonderBar);
        bolucu.Panel2.Controls.Add(_lblSohbetBaslik);
        tabMesaj.Controls.Add(bolucu);

        // Siparis Tablosu
        TabloStili.Uygula(_dgvSiparisler);
        _dgvSiparisler.Dock = DockStyle.Fill;

        var siparisBar = new Panel { Dock = DockStyle.Bottom, Height = 56, BackColor = TemaRenkleri.ArkaPlan, Padding = new Padding(0, 10, 0, 0) };
        _btnOnayla.Text = "👍 Siparişi Onayla";
        _btnOnayla.Size = new Size(150, 38);
        _btnOnayla.Location = new Point(0, 10);
        _btnOnayla.NormalRenk = TemaRenkleri.LacivertKoyu;
        _btnOnayla.Click += async (_, _) => await SiparisGuncelleAsync(SiparisDurumlari.Onaylandi);

        _btnTamamla.Text = "✔ Teslimi Tamamla";
        _btnTamamla.Size = new Size(168, 38);
        _btnTamamla.Location = new Point(160, 10);
        _btnTamamla.NormalRenk = TemaRenkleri.Basari;
        _btnTamamla.Click += async (_, _) => await SiparisGuncelleAsync(SiparisDurumlari.Tamamlandi);

        _btnIptal.Text = "✖ İptal Et";
        _btnIptal.Size = new Size(120, 38);
        _btnIptal.Location = new Point(338, 10);
        _btnIptal.NormalRenk = TemaRenkleri.Hata;
        _btnIptal.Click += async (_, _) => await SiparisGuncelleAsync(SiparisDurumlari.IptalEdildi);

        _btnDegerlendir.Text = "⭐ Değerlendir";
        _btnDegerlendir.Size = new Size(146, 38);
        _btnDegerlendir.Location = new Point(468, 10);
        _btnDegerlendir.Click += async (_, _) => await DegerlendirAsync();

        siparisBar.Controls.AddRange(new Control[] { _btnOnayla, _btnTamamla, _btnIptal, _btnDegerlendir });
        tabSiparis.Controls.Add(_dgvSiparisler);
        tabSiparis.Controls.Add(siparisBar);

        sekmeler.TabPages.AddRange(new[] { tabMesaj, tabSiparis });
        Controls.Add(sekmeler);
    }

    public async Task YenileAsync()
    {
        if (_oturum.AktifKullanici is null) return;
        int id = _oturum.AktifKullanici.KullaniciId;

        _kisiler = await _servis.SohbetKisileriniGetirAsync(id);
        _lstKisiler.Items.Clear();
        foreach (var k in _kisiler)
        {
            string okunmamis = k.OkunmamisSayisi > 0 ? $" ({k.OkunmamisSayisi} yeni)" : "";
            _lstKisiler.Items.Add($"{k.KarsiTarafAdSoyad}{okunmamis} — {k.SonMesajIcerik}");
        }

        if (_seciliKarsiTarafId.HasValue)
            await MesajlariYukleAsync(_seciliKarsiTarafId.Value);

        _siparisler = await _servis.KullaniciSiparisleriniGetirAsync(id);
        _dgvSiparisler.DataSource = _siparisler.Select(s => new
        {
            Rolüm = s.SaticiId == id ? "Satıcı" : "Alıcı",
            Ürün = s.IlanBaslik,
            Alıcı = s.AliciAdSoyad,
            Satıcı = s.SaticiAdSoyad,
            Tutar = $"{s.AnlasilanTutar:N2} ₺",
            TeslimNoktası = s.TeslimNoktasi,
            Durum = s.Durum,
            Tarih = s.OlusturmaTarihi.ToString("dd.MM.yyyy HH:mm")
        }).ToList();
    }

    private async Task KisiSecildiAsync()
    {
        int idx = _lstKisiler.SelectedIndex;
        if (idx < 0 || idx >= _kisiler.Count) return;

        var kisi = _kisiler[idx];
        _seciliKarsiTarafId = kisi.KarsiTarafId;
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
            string kim = m.GonderenId == _oturum.AktifKullanici.KullaniciId ? "Ben" : m.GonderenAdSoyad;
            string ilanEk = string.IsNullOrWhiteSpace(m.IlanBaslik) ? "" : $" [{m.IlanBaslik}]";
            _lstMesajlar.Items.Add($"[{m.GonderimTarihi:dd.MM HH:mm}]{ilanEk} {kim}: {m.Icerik}");
        }
        if (_lstMesajlar.Items.Count > 0)
            _lstMesajlar.TopIndex = _lstMesajlar.Items.Count - 1;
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

    private async Task SiparisGuncelleAsync(string yeniDurum)
    {
        if (_oturum.AktifKullanici is null || _dgvSiparisler.CurrentRow is null) return;
        int idx = _dgvSiparisler.CurrentRow.Index;
        if (idx < 0 || idx >= _siparisler.Count) return;

        var siparis = _siparisler[idx];
        var sonuc = await _servis.SiparisDurumGuncelleAsync(siparis.SiparisId, _oturum.AktifKullanici.KullaniciId, yeniDurum);
        ToastBildirim.Goster(this, sonuc.Basarili ? "Sipariş Güncellendi" : "Uyarı", sonuc.Mesaj, sonuc.Basarili);
        await YenileAsync();
    }

    private async Task DegerlendirAsync()
    {
        if (_oturum.AktifKullanici is null || _dgvSiparisler.CurrentRow is null) return;
        int idx = _dgvSiparisler.CurrentRow.Index;
        if (idx < 0 || idx >= _siparisler.Count) return;

        var siparis = _siparisler[idx];
        using var frm = new Form
        {
            Text = "Siparişi Değerlendir",
            Size = new Size(400, 230),
            StartPosition = FormStartPosition.CenterParent,
            BackColor = TemaRenkleri.KartArkaPlan,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false
        };
        var lblPuan = new Label { Text = "Puan (1-5):", ForeColor = TemaRenkleri.MetinKoyu, Location = new Point(18, 20), AutoSize = true };
        var numPuan = new NumericUpDown { Minimum = 1, Maximum = 5, Value = 5, Location = new Point(110, 18), Width = 70, BackColor = TemaRenkleri.GirdiArkaPlan, ForeColor = TemaRenkleri.MetinKoyu };
        var lblYorum = new Label { Text = "Yorum:", ForeColor = TemaRenkleri.MetinKoyu, Location = new Point(18, 56), AutoSize = true };
        var txtYorum = new TextBox { Multiline = true, Location = new Point(18, 80), Size = new Size(346, 56), BackColor = TemaRenkleri.GirdiArkaPlan, ForeColor = TemaRenkleri.MetinKoyu, BorderStyle = BorderStyle.FixedSingle };
        var btn = new ModernButon { Text = "Kaydet", Location = new Point(224, 146), Size = new Size(140, 36), DialogResult = DialogResult.OK };
        frm.Controls.AddRange(new Control[] { lblPuan, numPuan, lblYorum, txtYorum, btn });

        if (frm.ShowDialog(this) == DialogResult.OK)
        {
            var sonuc = await _servis.DegerlendirmeEkleAsync(siparis.SiparisId, _oturum.AktifKullanici.KullaniciId, (byte)numPuan.Value, txtYorum.Text);
            ToastBildirim.Goster(this, sonuc.Basarili ? "Teşekkürler" : "Uyarı", sonuc.Mesaj, sonuc.Basarili);
            await YenileAsync();
        }
    }
}
