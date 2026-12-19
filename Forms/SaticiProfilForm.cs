using MakuPazar.Core.Models;
using MakuPazar.Core.Services;
using MakuPazar.WinForms.UI;

namespace MakuPazar.WinForms;

/// <summary>
/// Satici / Ogrenci profil detay penceresi:
/// Ogrenci bilgileri, toplam satis sayisi, aktif ilanlar, daha once sattigi urunler ve degerlendirmeler.
/// </summary>
public sealed class SaticiProfilForm : Form
{
    private readonly int _kullaniciId;
    private readonly RaporVeYonetimServisi _raporServisi;
    private readonly IlanServisi _ilanServisi;
    private readonly SiparisVeMesajServisi _sosyalServis;

    private readonly AvatarGorunumu _avatar = new();
    private readonly Label _lblAd = new();
    private readonly Label _lblBilgi = new();
    private readonly Label _lblOzet = new();
    private readonly DataGridView _dgvAktifIlanlar = new();
    private readonly DataGridView _dgvSatilanlar = new();
    private readonly DataGridView _dgvDegerlendirmeler = new();

    public SaticiProfilForm(
        int kullaniciId,
        RaporVeYonetimServisi raporServisi,
        IlanServisi ilanServisi,
        SiparisVeMesajServisi sosyalServis)
    {
        _kullaniciId = kullaniciId;
        _raporServisi = raporServisi;
        _ilanServisi = ilanServisi;
        _sosyalServis = sosyalServis;

        Text = "MaküPazar — Öğrenci Profili";
        MarkaLogosu.PencereIkonuUygula(this);
        Size = new Size(920, 650);
        StartPosition = FormStartPosition.CenterParent;
        BackColor = TemaRenkleri.ArkaPlan;

        ArayuzuOlustur();
        Load += async (_, _) =>
        {
            AnimasyonYardimcisi.FormOpaklikGirisi(this, 180);
            await YukleAsync();
        };
    }

    private void ArayuzuOlustur()
    {
        var ustKart = new YuvarlakKartPanel
        {
            Dock = DockStyle.Top,
            Height = 128,
            Margin = new Padding(16),
            KartRengi = TemaRenkleri.KartArkaPlan,
            KenarlikRengi = TemaRenkleri.Kenarlik
        };

        _avatar.Size = new Size(92, 92);
        _avatar.Location = new Point(20, 18);
        _avatar.HalkaGoster = false;
        _avatar.Cursor = Cursors.Default;

        _lblAd.Font = TemaRenkleri.BaslikFont(16f);
        _lblAd.ForeColor = TemaRenkleri.MetinKoyu;
        _lblAd.Location = new Point(128, 18);
        _lblAd.AutoSize = true;

        _lblBilgi.Font = TemaRenkleri.GovdeFont(10f);
        _lblBilgi.ForeColor = TemaRenkleri.MetinSoluk;
        _lblBilgi.Location = new Point(128, 52);
        _lblBilgi.AutoSize = true;

        _lblOzet.Font = TemaRenkleri.AltBaslikFont(10.5f);
        _lblOzet.ForeColor = TemaRenkleri.Mor;
        _lblOzet.BackColor = TemaRenkleri.AcikMor;
        _lblOzet.Padding = new Padding(12, 6, 12, 6);
        _lblOzet.Location = new Point(128, 82);
        _lblOzet.AutoSize = true;

        ustKart.Controls.AddRange(new Control[] { _avatar, _lblAd, _lblBilgi, _lblOzet });

        var sekmeler = new SekmeKontrolu
        {
            Dock = DockStyle.Fill
        };

        var tabAktif = sekmeler.SekmeEkle("Aktif İlanlar");
        var tabSatilan = sekmeler.SekmeEkle("Daha Önce Sattığı Ürünler");
        var tabYorumlar = sekmeler.SekmeEkle("Değerlendirmeler");

        TabloStili.Uygula(_dgvAktifIlanlar);
        TabloStili.Uygula(_dgvSatilanlar);
        TabloStili.Uygula(_dgvDegerlendirmeler);
        _dgvAktifIlanlar.Dock = DockStyle.Fill;
        _dgvSatilanlar.Dock = DockStyle.Fill;
        _dgvDegerlendirmeler.Dock = DockStyle.Fill;

        tabAktif.Controls.Add(_dgvAktifIlanlar);
        tabSatilan.Controls.Add(_dgvSatilanlar);
        tabYorumlar.Controls.Add(_dgvDegerlendirmeler);

        Controls.Add(sekmeler);
        Controls.Add(ustKart);
    }

    private async Task YukleAsync()
    {
        var ozet = await _raporServisi.SaticiProfilOzetiGetirAsync(_kullaniciId);
        if (ozet is not null)
        {
            _avatar.AdSoyad = ozet.AdSoyad;
            _avatar.FotoYolu = ozet.ProfilFotoYolu;
            _lblAd.Text = ozet.AdSoyad;
            _lblBilgi.Text = $"{ozet.Universite} • {ozet.Bolum} • Öğrenci No: {ozet.OgrenciNo ?? "-"}";
            _lblOzet.Text = $"Tamamlanan Satış: {ozet.TamamlananSatisSayisi}   |   Ortalama Puan: {ozet.OrtalamaPuan:0.0} / 5 ({ozet.DegerlendirmeSayisi} değerlendirme)";
        }

        var ilanlar = await _ilanServisi.KullaniciIlanlariniListeleAsync(_kullaniciId, "Tumu");

        _dgvAktifIlanlar.DataSource = ilanlar
            .Where(i => i.IlanDurumu == IlanDurumlari.Aktif)
            .Select(i => new
            {
                Tür = i.IlanTuru,
                Başlık = i.Baslik,
                Kategori = i.KategoriAdi,
                Tutar = $"{i.GosterilenTutar:N2} ₺",
                Görüntülenme = i.GoruntulenmeSayisi,
                Tarih = i.OlusturmaTarihi.ToString("dd.MM.yyyy")
            }).ToList();

        _dgvSatilanlar.DataSource = ilanlar
            .Where(i => i.IlanDurumu == IlanDurumlari.Satildi)
            .Select(i => new
            {
                Başlık = i.Baslik,
                Kategori = i.KategoriAdi,
                Fiyat = $"{i.GosterilenTutar:N2} ₺",
                Durum = i.IlanDurumu,
                Tarih = (i.GuncellemeTarihi ?? i.OlusturmaTarihi).ToString("dd.MM.yyyy")
            }).ToList();

        var degerlendirmeler = await _sosyalServis.KullaniciDegerlendirmeleriniGetirAsync(_kullaniciId);
        _dgvDegerlendirmeler.DataSource = degerlendirmeler.Select(d => new
        {
            SatılanÜrün = string.IsNullOrWhiteSpace(d.IlanBaslik) ? "—" : d.IlanBaslik,
            Değerlendiren = d.DegerlendirenAdSoyad,
            Puan = $"{new string('★', Math.Clamp((int)d.Puan, 0, 5))}{new string('☆', 5 - Math.Clamp((int)d.Puan, 0, 5))}  ({d.Puan}/5)",
            Yorum = string.IsNullOrWhiteSpace(d.Yorum) ? "—" : d.Yorum,
            Tarih = d.OlusturmaTarihi.ToString("dd.MM.yyyy")
        }).ToList();
    }
}
