using MakuPazar.Core.Models;
using MakuPazar.Core.Services;
using MakuPazar.WinForms.UI;

namespace MakuPazar.WinForms.Controls;

/// <summary>
/// Tamamlanan siparislere gore En Cok Satis Yapan Ogrenciler siralamasi ve ilk 3 podyum vitrini.
/// </summary>
public sealed class SaticiSiralamasiKontrolu : UserControl
{
    private readonly RaporVeYonetimServisi _raporServisi;
    private readonly IlanServisi _ilanServisi;
    private readonly SiparisVeMesajServisi _sosyalServis;

    private readonly TableLayoutPanel _podyumIzgara = new();
    private readonly DataGridView _dgv = new();
    private readonly ModernButon _btnProfilAc = new();
    private readonly NeonBosDurum _bosDurum = new()
    {
        Simge = BosDurumSimgesi.Kupa,
        Baslik = "Henüz sıralama oluşmadı",
        AltBaslik = "Tamamlanan satışlar arttıkça en başarılı satıcılar burada listelenir.",
        Dock = DockStyle.Fill
    };
    private IReadOnlyList<SaticiSiralamasiOgesi> _liste = Array.Empty<SaticiSiralamasiOgesi>();

    public SaticiSiralamasiKontrolu(
        RaporVeYonetimServisi raporServisi,
        IlanServisi ilanServisi,
        SiparisVeMesajServisi sosyalServis)
    {
        _raporServisi = raporServisi;
        _ilanServisi = ilanServisi;
        _sosyalServis = sosyalServis;

        Dock = DockStyle.Fill;
        BackColor = TemaRenkleri.ArkaPlan;
        Padding = new Padding(22);

        var lblBaslik = new Label
        {
            Text = "🏆 Tamamlanan satışlara göre en başarılı kampüs satıcıları (Profil için öğrenciye çift tıklayın)",
            Dock = DockStyle.Top,
            Height = 28,
            ForeColor = TemaRenkleri.MetinSoluk,
            Font = TemaRenkleri.GovdeFont(9.5f)
        };

        _podyumIzgara.Dock = DockStyle.Top;
        _podyumIzgara.Height = 114;
        _podyumIzgara.ColumnCount = 3;
        _podyumIzgara.RowCount = 1;
        _podyumIzgara.BackColor = Color.Transparent;
        _podyumIzgara.Padding = new Padding(0, 4, 0, 10);
        _podyumIzgara.Visible = false;
        for (int i = 0; i < 3; i++)
            _podyumIzgara.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));

        TabloStili.Uygula(_dgv);
        _dgv.Dock = DockStyle.Fill;
        _dgv.DoubleClick += (_, _) => ProfilAc();

        var altBar = new Panel { Dock = DockStyle.Bottom, Height = 54, BackColor = TemaRenkleri.ArkaPlan, Padding = new Padding(0, 10, 0, 0) };
        _btnProfilAc.Text = "👤 Seçili Satıcı Profilini Aç";
        _btnProfilAc.Size = new Size(230, 38);
        _btnProfilAc.Location = new Point(0, 10);
        _btnProfilAc.Click += (_, _) => ProfilAc();
        altBar.Controls.Add(_btnProfilAc);

        var listeAlani = new Panel { Dock = DockStyle.Fill, BackColor = TemaRenkleri.ArkaPlan };
        listeAlani.Controls.Add(_dgv);
        listeAlani.Controls.Add(_bosDurum);
        _bosDurum.BringToFront();
        _bosDurum.Visible = false;

        Controls.Add(listeAlani);
        Controls.Add(altBar);
        Controls.Add(_podyumIzgara);
        Controls.Add(lblBaslik);
    }

    public async Task YenileAsync()
    {
        _liste = await _raporServisi.EnCokSatanOgrencileriGetirAsync();
        _bosDurum.Visible = _liste.Count == 0;
        PodyumuOlustur();

        _dgv.DataSource = _liste.Select((s, i) => new
        {
            Sıra = MadalyaMetni(i + 1),
            Öğrenci = s.AdSoyad,
            Bölüm = s.Bolum,
            Satış = $"{s.ToplamSatisSayisi} satış",
            Hacim = $"{s.ToplamSatisCirosu:N2} ₺",
            Puan = s.DegerlendirmeSayisi > 0
                ? $"{YildizMetni(s.OrtalamaPuan)}  {s.OrtalamaPuan:0.0} / 5 ({s.DegerlendirmeSayisi})"
                : "Henüz yok"
        }).ToList();
    }

    private void PodyumuOlustur()
    {
        _podyumIzgara.SuspendLayout();
        _podyumIzgara.Controls.Clear();

        if (_liste.Count == 0)
        {
            _podyumIzgara.Visible = false;
            _podyumIzgara.ResumeLayout();
            return;
        }

        _podyumIzgara.Visible = true;
        string[] madalyalar = { "🥇 1. Şampiyon", "🥈 2. Başarılı Satıcı", "🥉 3. Başarılı Satıcı" };

        int adet = Math.Min(3, _liste.Count);
        for (int i = 0; i < adet; i++)
        {
            var satici = _liste[i];
            var kart = new YuvarlakKartPanel
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(i == 0 ? 0 : 6, 0, i == 2 ? 0 : 6, 0),
                Padding = new Padding(14, 10, 14, 10),
                KartRengi = TemaRenkleri.KartArkaPlan,
                KenarlikRengi = TemaRenkleri.Kenarlik,
                HoverAktif = true,
                Cursor = Cursors.Hand
            };

            var pnlAvatar = new CiftTamponluPanel
            {
                Location = new Point(12, 24),
                Size = new Size(50, 50),
                BackColor = Color.Transparent,
                Cursor = Cursors.Hand
            };
            string avatarAd = satici.AdSoyad;
            string? avatarYol = satici.ProfilFotoYolu;
            Color avatarKenar = i == 0 ? TemaRenkleri.Uyari : TemaRenkleri.Mor;
            pnlAvatar.Paint += (_, e) =>
            {
                AvatarGorunumu.DaireselAvatarCiz(
                    e.Graphics,
                    new Rectangle(2, 2, 46, 46),
                    avatarAd,
                    avatarYol,
                    avatarKenar);
            };

            var lblRozet = new Label
            {
                Text = madalyalar[i],
                Font = TemaRenkleri.AltBaslikFont(8.5f),
                ForeColor = i == 0 ? TemaRenkleri.Uyari : TemaRenkleri.Mor,
                BackColor = Color.Transparent,
                Location = new Point(72, 12),
                AutoSize = true,
                Cursor = Cursors.Hand
            };

            var lblAd = new Label
            {
                Text = satici.AdSoyad,
                Font = TemaRenkleri.BaslikFont(11.5f),
                ForeColor = TemaRenkleri.MetinKoyu,
                BackColor = Color.Transparent,
                Location = new Point(72, 34),
                Size = new Size(200, 24),
                AutoEllipsis = true,
                UseMnemonic = false,
                Cursor = Cursors.Hand
            };

            string puanBilgi = satici.DegerlendirmeSayisi > 0 ? $"★ {satici.OrtalamaPuan:0.0}" : "Yeni";
            var lblDetay = new Label
            {
                Text = $"{satici.ToplamSatisSayisi} satış  •  {satici.ToplamSatisCirosu:N0} ₺  •  {puanBilgi}",
                Font = TemaRenkleri.KucukFont(8.5f),
                ForeColor = TemaRenkleri.Basari,
                BackColor = Color.Transparent,
                Location = new Point(72, 62),
                AutoSize = true,
                Cursor = Cursors.Hand
            };

            int hedefId = satici.KullaniciId;
            EventHandler ac = (_, _) =>
            {
                using var frm = new SaticiProfilForm(hedefId, _raporServisi, _ilanServisi, _sosyalServis);
                frm.ShowDialog(this);
            };
            kart.Click += ac;
            pnlAvatar.Click += ac;
            lblRozet.Click += ac;
            lblAd.Click += ac;
            lblDetay.Click += ac;

            kart.Controls.AddRange(new Control[] { pnlAvatar, lblRozet, lblAd, lblDetay });
            _podyumIzgara.Controls.Add(kart, i, 0);
        }

        _podyumIzgara.ResumeLayout();
    }

    private static string MadalyaMetni(int sira) => sira switch
    {
        1 => "🥇 1",
        2 => "🥈 2",
        3 => "🥉 3",
        _ => sira.ToString()
    };

    private static string YildizMetni(decimal ortalama)
    {
        int dolu = (int)Math.Clamp(Math.Round(ortalama), 0, 5);
        return new string('★', dolu) + new string('☆', 5 - dolu);
    }

    private void ProfilAc()
    {
        if (_dgv.CurrentRow is null) return;
        int idx = _dgv.CurrentRow.Index;
        if (idx < 0 || idx >= _liste.Count) return;

        using var frm = new SaticiProfilForm(_liste[idx].KullaniciId, _raporServisi, _ilanServisi, _sosyalServis);
        frm.ShowDialog(this);
    }
}
