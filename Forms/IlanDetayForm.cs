using System.Drawing.Drawing2D;
using MakuPazar.Core.Models;
using MakuPazar.Core.Services;
using MakuPazar.WinForms.UI;

namespace MakuPazar.WinForms;

/// <summary>
/// Ilan detay penceresi:
/// Goruntulenme artirir, favori ekleme/cikarma, saticiya mesaj, satin alma talebi (SATIS)
/// veya urun/fiyat teklifi (IHTIYAC) gonderme islemlerini sunar.
/// </summary>
public sealed class IlanDetayForm : Form
{
    private readonly int _ilanId;
    private readonly IlanServisi _ilanServisi;
    private readonly KategoriServisi _kategoriServisi;
    private readonly TeklifVeEslesmeServisi _teklifServisi;
    private readonly SiparisVeMesajServisi _sosyalServis;
    private readonly RaporVeYonetimServisi _raporServisi;
    private readonly OturumBaglami _oturum;

    private Ilan? _ilan;

    private readonly PictureBox _picFoto = new();
    private readonly FlowLayoutPanel _pnlFotoSeridi = new();
    private readonly Label _btnOncekiFoto = new();
    private readonly Label _btnSonrakiFoto = new();
    private readonly Label _lblFotoSayac = new();
    private readonly List<string> _fotoYollari = new();
    private int _aktifFotoIndex;
    private readonly Label _lblTurRozet = new();
    private readonly Label _lblBaslik = new();
    private readonly Label _lblFiyat = new();
    private readonly Label _lblMeta = new();
    private readonly CiftTamponluPanel _pnlSaticiAvatar = new();
    private readonly LinkLabel _lnkSatici = new();
    private readonly TextBox _txtAciklama = new();
    private readonly ModernButon _btnFavori = new();
    private readonly ModernButon _btnBirincil = new();
    private readonly ModernButon _btnMesaj = new();
    private readonly ModernButon _btnDuzenle = new();
    private readonly ModernButon _btnSil = new();

    public bool DegisiklikYapildi { get; private set; }

    public IlanDetayForm(
        int ilanId,
        IlanServisi ilanServisi,
        KategoriServisi kategoriServisi,
        TeklifVeEslesmeServisi teklifServisi,
        SiparisVeMesajServisi sosyalServis,
        RaporVeYonetimServisi raporServisi,
        OturumBaglami oturum)
    {
        _ilanId = ilanId;
        _ilanServisi = ilanServisi;
        _kategoriServisi = kategoriServisi;
        _teklifServisi = teklifServisi;
        _sosyalServis = sosyalServis;
        _raporServisi = raporServisi;
        _oturum = oturum;

        Text = "MaküPazar — İlan Detayı";
        MarkaLogosu.PencereIkonuUygula(this);
        Size = new Size(860, 600);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        BackColor = TemaRenkleri.ArkaPlan;

        ArayuzuOlustur();
        Load += async (_, _) =>
        {
            AnimasyonYardimcisi.FormOpaklikGirisi(this, 180);
            await DetayYukleAsync(goruntulenmeArtir: true);
        };
    }

    private void ArayuzuOlustur()
    {
        var kart = new YuvarlakKartPanel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(18),
            KartRengi = TemaRenkleri.KartArkaPlan,
            KenarlikRengi = TemaRenkleri.Kenarlik
        };

        _picFoto.Location = new Point(24, 24);
        _picFoto.Size = new Size(340, 258);
        _picFoto.SizeMode = PictureBoxSizeMode.Zoom;
        _picFoto.BackColor = TemaRenkleri.GirdiArkaPlan;
        _picFoto.BorderStyle = BorderStyle.None;
        using (var fotoYol = YuvarlakKartPanel.YuvarlakDikdortgenYolu(new Rectangle(0, 0, 340, 258), 14))
        {
            _picFoto.Region = new Region(fotoYol);
        }
        _picFoto.Paint += (_, e) =>
        {
            if (_picFoto.Image is not null) return;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new Rectangle(0, 0, _picFoto.Width, _picFoto.Height);
            bool satis = _ilan?.IlanTuru != IlanTurleri.Ihtiyac;
            using (var gecis = new LinearGradientBrush(
                r,
                Color.FromArgb(36, TemaRenkleri.Mor),
                Color.FromArgb(40, TemaRenkleri.VurguIkincil),
                LinearGradientMode.ForwardDiagonal))
            {
                e.Graphics.FillRectangle(gecis, r);
            }

            var daire = new Rectangle((r.Width - 72) / 2, r.Height / 2 - 54, 72, 72);
            using (var dolgu = new SolidBrush(Color.FromArgb(44, satis ? TemaRenkleri.Mor : TemaRenkleri.Basari)))
                e.Graphics.FillEllipse(dolgu, daire);
            using (var halka = new Pen(Color.FromArgb(150, satis ? TemaRenkleri.Mor : TemaRenkleri.Basari), 1.6f))
                e.Graphics.DrawEllipse(halka, daire);

            using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            using var ikonFont = TemaRenkleri.BaslikFont(22f);
            using var ikonFirca = new SolidBrush(TemaRenkleri.MetinKoyu);
            e.Graphics.DrawString(satis ? "🛍" : "🔎", ikonFont, ikonFirca, daire, sf);

            using var yaziFirca = new SolidBrush(TemaRenkleri.MetinSoluk);
            e.Graphics.DrawString(
                satis ? "FOTOĞRAF EKLENMEMİŞ" : "İHTİYAÇ İLANI",
                TemaRenkleri.AltBaslikFont(9.5f),
                yaziFirca,
                new RectangleF(0, daire.Bottom + 12, r.Width, 26),
                sf);
        };

        _lblTurRozet.Font = TemaRenkleri.AltBaslikFont(8.5f);
        _lblTurRozet.ForeColor = Color.White;
        _lblTurRozet.BackColor = TemaRenkleri.Mor;
        _lblTurRozet.Padding = new Padding(12, 5, 12, 5);
        _lblTurRozet.Location = new Point(386, 24);
        _lblTurRozet.AutoSize = true;
        _lblTurRozet.Resize += (_, _) =>
        {
            if (_lblTurRozet.Width > 4 && _lblTurRozet.Height > 4)
            {
                using var yol = YuvarlakKartPanel.YuvarlakDikdortgenYolu(
                    new Rectangle(0, 0, _lblTurRozet.Width, _lblTurRozet.Height), _lblTurRozet.Height / 2);
                var eski = _lblTurRozet.Region;
                _lblTurRozet.Region = new Region(yol);
                eski?.Dispose();
            }
        };

        _lblBaslik.Font = TemaRenkleri.BaslikFont(16f);
        _lblBaslik.ForeColor = TemaRenkleri.MetinKoyu;
        _lblBaslik.Location = new Point(386, 58);
        _lblBaslik.Size = new Size(430, 54);
        _lblBaslik.UseMnemonic = false;

        _lblFiyat.Font = TemaRenkleri.BaslikFont(20f);
        _lblFiyat.ForeColor = TemaRenkleri.Basari;
        _lblFiyat.Location = new Point(386, 114);
        _lblFiyat.AutoSize = true;

        _lblMeta.Font = TemaRenkleri.GovdeFont(9.5f);
        _lblMeta.ForeColor = TemaRenkleri.MetinSoluk;
        _lblMeta.Location = new Point(386, 156);
        _lblMeta.Size = new Size(430, 44);
        _lblMeta.UseMnemonic = false;

        _pnlSaticiAvatar.Location = new Point(386, 198);
        _pnlSaticiAvatar.Size = new Size(30, 30);
        _pnlSaticiAvatar.BackColor = Color.Transparent;
        _pnlSaticiAvatar.Cursor = Cursors.Hand;
        _pnlSaticiAvatar.Paint += (_, e) =>
        {
            if (_ilan is null) return;
            AvatarGorunumu.DaireselAvatarCiz(
                e.Graphics,
                new Rectangle(1, 1, 28, 28),
                _ilan.SaticiAdSoyad,
                _ilan.SaticiProfilFotoYolu);
        };
        _pnlSaticiAvatar.Click += (_, _) =>
        {
            if (_ilan is null) return;
            using var f = new SaticiProfilForm(_ilan.KullaniciId, _raporServisi, _ilanServisi, _sosyalServis);
            f.ShowDialog(this);
        };

        _lnkSatici.Font = TemaRenkleri.AltBaslikFont(10f);
        _lnkSatici.LinkColor = TemaRenkleri.Mor;
        _lnkSatici.ActiveLinkColor = Color.White;
        _lnkSatici.Location = new Point(422, 204);
        _lnkSatici.AutoSize = true;
        _lnkSatici.LinkClicked += (_, _) =>
        {
            if (_ilan is null) return;
            using var f = new SaticiProfilForm(_ilan.KullaniciId, _raporServisi, _ilanServisi, _sosyalServis);
            f.ShowDialog(this);
        };

        _txtAciklama.Multiline = true;
        _txtAciklama.ReadOnly = true;
        _txtAciklama.ScrollBars = ScrollBars.Vertical;
        _txtAciklama.BorderStyle = BorderStyle.FixedSingle;
        _txtAciklama.BackColor = TemaRenkleri.GirdiArkaPlan;
        _txtAciklama.ForeColor = TemaRenkleri.MetinKoyu;
        _txtAciklama.Font = TemaRenkleri.GovdeFont(10f);
        _txtAciklama.Location = new Point(386, 236);
        _txtAciklama.Size = new Size(430, 140);

        _btnFavori.Size = new Size(165, 42);
        _btnFavori.Location = new Point(24, 368);
        _btnFavori.NormalRenk = TemaRenkleri.LacivertKoyu;
        _btnFavori.HoverRenk = TemaRenkleri.Mor;
        _btnFavori.Click += async (_, _) => await FavoriToggleAsync();

        _btnMesaj.Text = "💬 Mesaj Gönder";
        _btnMesaj.Size = new Size(165, 42);
        _btnMesaj.Location = new Point(199, 368);
        _btnMesaj.NormalRenk = TemaRenkleri.LacivertKoyu;
        _btnMesaj.HoverRenk = TemaRenkleri.Mor;
        _btnMesaj.Click += async (_, _) => await MesajGonderDialogAsync();

        _btnBirincil.Size = new Size(260, 44);
        _btnBirincil.Location = new Point(386, 400);
        _btnBirincil.Click += async (_, _) => await BirincilEylemAsync();

        _btnDuzenle.Text = "✏️ Düzenle";
        _btnDuzenle.Size = new Size(130, 42);
        _btnDuzenle.Location = new Point(386, 400);
        _btnDuzenle.NormalRenk = TemaRenkleri.LacivertKoyu;
        _btnDuzenle.Click += async (_, _) => await DuzenleAsync();

        _btnSil.Text = "🗑️ Sil";
        _btnSil.Size = new Size(120, 42);
        _btnSil.Location = new Point(526, 400);
        _btnSil.NormalRenk = TemaRenkleri.Hata;
        _btnSil.HoverRenk = Color.FromArgb(185, 28, 28);
        _btnSil.Click += async (_, _) => await SilAsync();

        _btnOncekiFoto.Text = "‹";
        _btnOncekiFoto.Size = new Size(30, 34);
        _btnOncekiFoto.Location = new Point(32, 136);
        _btnOncekiFoto.BackColor = Color.FromArgb(185, 15, 23, 42);
        _btnOncekiFoto.ForeColor = Color.White;
        _btnOncekiFoto.Font = TemaRenkleri.BaslikFont(16f);
        _btnOncekiFoto.TextAlign = ContentAlignment.MiddleCenter;
        _btnOncekiFoto.Cursor = Cursors.Hand;
        _btnOncekiFoto.Visible = false;
        _btnOncekiFoto.Click += (_, _) => AktifFotoyuGoster(_aktifFotoIndex - 1);

        _btnSonrakiFoto.Text = "›";
        _btnSonrakiFoto.Size = new Size(30, 34);
        _btnSonrakiFoto.Location = new Point(326, 136);
        _btnSonrakiFoto.BackColor = Color.FromArgb(185, 15, 23, 42);
        _btnSonrakiFoto.ForeColor = Color.White;
        _btnSonrakiFoto.Font = TemaRenkleri.BaslikFont(16f);
        _btnSonrakiFoto.TextAlign = ContentAlignment.MiddleCenter;
        _btnSonrakiFoto.Cursor = Cursors.Hand;
        _btnSonrakiFoto.Visible = false;
        _btnSonrakiFoto.Click += (_, _) => AktifFotoyuGoster(_aktifFotoIndex + 1);

        _lblFotoSayac.Text = "1 / 1";
        _lblFotoSayac.Size = new Size(56, 22);
        _lblFotoSayac.Location = new Point(300, 250);
        _lblFotoSayac.BackColor = Color.FromArgb(190, 15, 23, 42);
        _lblFotoSayac.ForeColor = Color.White;
        _lblFotoSayac.Font = TemaRenkleri.AltBaslikFont(8f);
        _lblFotoSayac.TextAlign = ContentAlignment.MiddleCenter;
        _lblFotoSayac.Visible = false;

        _pnlFotoSeridi.Location = new Point(24, 290);
        _pnlFotoSeridi.Size = new Size(340, 66);
        _pnlFotoSeridi.BackColor = Color.Transparent;
        _pnlFotoSeridi.FlowDirection = FlowDirection.LeftToRight;
        _pnlFotoSeridi.WrapContents = false;
        _pnlFotoSeridi.AutoScroll = true;
        _pnlFotoSeridi.Visible = false;

        kart.Controls.AddRange(new Control[]
        {
            _btnOncekiFoto, _btnSonrakiFoto, _lblFotoSayac, _picFoto, _pnlFotoSeridi,
            _lblTurRozet, _lblBaslik, _lblFiyat, _lblMeta, _pnlSaticiAvatar, _lnkSatici,
            _txtAciklama, _btnFavori, _btnMesaj, _btnBirincil, _btnDuzenle, _btnSil
        });
        Controls.Add(kart);
    }

    private async Task DetayYukleAsync(bool goruntulenmeArtir)
    {
        int? aktifId = _oturum.AktifKullanici?.KullaniciId;
        _ilan = await _ilanServisi.DetayGetirAsync(_ilanId, goruntulenmeArtir, aktifId);
        if (_ilan is null)
        {
            Close();
            return;
        }

        bool satis = _ilan.IlanTuru == IlanTurleri.Satis;
        _lblTurRozet.Text = satis ? $"SATILIK • {UrunDurumlari.EtiketGetir(_ilan.UrunDurumu)}" : "ARANIYOR / İHTİYAÇ";
        _lblTurRozet.BackColor = satis ? TemaRenkleri.Mor : TemaRenkleri.Uyari;
        _lblBaslik.Text = _ilan.Baslik;
        _lblFiyat.Text = satis ? $"{_ilan.GosterilenTutar:N2} ₺" : $"Maks. Bütçe: {_ilan.GosterilenTutar:N2} ₺";
        _lblMeta.Text = $"Kategori: {_ilan.KategoriAdi}  •  Durum: {_ilan.IlanDurumu}\nGörüntülenme: {_ilan.GoruntulenmeSayisi}  •  Yayın: {_ilan.OlusturmaTarihi:dd.MM.yyyy HH:mm}";
        _lnkSatici.Text = $"İlan Sahibi: {_ilan.SaticiAdSoyad} ({_ilan.SaticiBolum}) → Profili Gör";
        _pnlSaticiAvatar.Invalidate();
        _txtAciklama.Text = _ilan.Aciklama;

        _fotoYollari.Clear();
        if (_ilan.Fotograflar.Count > 0)
        {
            foreach (var f in _ilan.Fotograflar.OrderByDescending(x => x.KapakMi).ThenBy(x => x.FotoId))
            {
                if (!string.IsNullOrWhiteSpace(f.DosyaYolu))
                    _fotoYollari.Add(f.DosyaYolu);
            }
        }
        else if (!string.IsNullOrWhiteSpace(_ilan.KapakFotoYolu))
        {
            _fotoYollari.Add(_ilan.KapakFotoYolu);
        }

        _aktifFotoIndex = 0;
        GaleriSeridiniYenile();
        AktifFotoyuGoster(0);

        _btnFavori.Text = _ilan.FavorideMi ? "💔 Favoriden Çıkar" : "❤️ Favorilere Ekle";

        bool kendiIlani = aktifId == _ilan.KullaniciId;
        bool aktif = _ilan.IlanDurumu == IlanDurumlari.Aktif;
        _btnDuzenle.Visible = kendiIlani;
        _btnSil.Visible = kendiIlani || _oturum.YoneticiMi;
        _btnMesaj.Visible = !kendiIlani;
        _btnBirincil.Visible = !kendiIlani && aktif;
        _btnBirincil.Text = satis ? "🛒 Satın Alma Teklifi Gönder" : "🤝 Ürün / Fiyat Teklifi Ver";
    }

    private void AktifFotoyuGoster(int indeks)
    {
        _picFoto.Image?.Dispose();
        _picFoto.Image = null;

        bool coklu = _fotoYollari.Count > 1;
        _btnOncekiFoto.Visible = coklu;
        _btnSonrakiFoto.Visible = coklu;
        _lblFotoSayac.Visible = coklu;
        _pnlFotoSeridi.Visible = coklu;

        if (_fotoYollari.Count == 0)
            return;

        _aktifFotoIndex = (indeks % _fotoYollari.Count + _fotoYollari.Count) % _fotoYollari.Count;
        _picFoto.Image = GorselYukleyici.Yukle(_fotoYollari[_aktifFotoIndex], out _);
        _lblFotoSayac.Text = $"{_aktifFotoIndex + 1} / {_fotoYollari.Count}";

        for (int i = 0; i < _pnlFotoSeridi.Controls.Count; i++)
            _pnlFotoSeridi.Controls[i].Invalidate();
    }

    private void GaleriSeridiniYenile()
    {
        _pnlFotoSeridi.SuspendLayout();
        var eskiler = _pnlFotoSeridi.Controls.Cast<Control>().ToList();
        _pnlFotoSeridi.Controls.Clear();
        foreach (var eski in eskiler)
            eski.Dispose();

        if (_fotoYollari.Count <= 1)
        {
            _pnlFotoSeridi.Visible = false;
            _pnlFotoSeridi.ResumeLayout();
            return;
        }

        for (int i = 0; i < _fotoYollari.Count; i++)
        {
            int idx = i;
            var kutu = new Panel
            {
                Size = new Size(58, 58),
                Margin = new Padding(0, 0, 6, 0),
                BackColor = TemaRenkleri.GirdiArkaPlan,
                Cursor = Cursors.Hand
            };
            kutu.Paint += (_, e) =>
            {
                bool secili = idx == _aktifFotoIndex;
                using var kenar = new Pen(secili ? TemaRenkleri.Mor : TemaRenkleri.Kenarlik, secili ? 2.2f : 1f);
                e.Graphics.DrawRectangle(kenar, 0, 0, kutu.Width - 1, kutu.Height - 1);
            };
            var pic = new PictureBox
            {
                Location = new Point(2, 2),
                Size = new Size(54, 54),
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = TemaRenkleri.GirdiArkaPlan,
                Image = GorselYukleyici.KucukResimGetir(_fotoYollari[idx], 112, 112),
                Cursor = Cursors.Hand
            };
            pic.Click += (_, _) => AktifFotoyuGoster(idx);
            kutu.Click += (_, _) => AktifFotoyuGoster(idx);
            kutu.Controls.Add(pic);
            _pnlFotoSeridi.Controls.Add(kutu);
        }

        _pnlFotoSeridi.ResumeLayout();
    }

    private async Task FavoriToggleAsync()
    {
        if (_ilan is null || _oturum.AktifKullanici is null) return;
        bool ekli = await _sosyalServis.FavoriEkleCikarAsync(_oturum.AktifKullanici.KullaniciId, _ilan.IlanId);
        _btnFavori.Text = ekli ? "💔 Favoriden Çıkar" : "❤️ Favorilere Ekle";
        DegisiklikYapildi = true;
        ToastBildirim.Goster(this, "Favoriler", ekli ? "İlan favorilere eklendi." : "İlan favorilerden çıkarıldı.");
    }

    private async Task MesajGonderDialogAsync()
    {
        if (_ilan is null || _oturum.AktifKullanici is null) return;
        string? mesaj = GirdiKutusuSor("Satıcıya Mesaj Gönder", $"{_ilan.SaticiAdSoyad} kullanıcısına mesajınız:", "Merhaba, ilanınız hala güncel mi?");
        if (string.IsNullOrWhiteSpace(mesaj)) return;

        var sonuc = await _sosyalServis.MesajGonderAsync(_oturum.AktifKullanici.KullaniciId, _ilan.KullaniciId, _ilan.IlanId, mesaj);
        ToastBildirim.Goster(this, sonuc.Basarili ? "Mesaj İletildi" : "Hata", sonuc.Mesaj, sonuc.Basarili);
    }

    private async Task BirincilEylemAsync()
    {
        if (_ilan is null || _oturum.AktifKullanici is null) return;

        if (_ilan.IlanTuru == IlanTurleri.Satis)
        {
            string? tutarMetni = GirdiKutusuSor(
                "Satın Alma Teklifi",
                $"'{_ilan.Baslik}' için teklif tutarınız (₺):",
                _ilan.GosterilenTutar.ToString("0.##"));

            if (!decimal.TryParse(
                    tutarMetni?.Replace(',', '.'),
                    System.Globalization.NumberStyles.Any,
                    System.Globalization.CultureInfo.InvariantCulture,
                    out decimal tutar) || tutar <= 0)
                return;

            string? nokta = GirdiKutusuSor("Satın Alma Talebi", "Kampüs içi teslim noktası:", "MAKÜ İstiklal Yerleşkesi Kütüphane Önü");
            if (string.IsNullOrWhiteSpace(nokta)) return;

            var sonuc = await _teklifServisi.TeklifGonderAsync(new TeklifGonderIstegi
            {
                IlanId = _ilan.IlanId,
                TeklifVerenId = _oturum.AktifKullanici.KullaniciId,
                TeklifTutari = tutar,
                Aciklama = "Satın alma talebi",
                TeslimNoktasi = nokta
            });

            ToastBildirim.Goster(
                this,
                sonuc.Basarili ? "Satın Alma Talebi Gönderildi" : "Hata",
                sonuc.Basarili
                    ? "Talebiniz satıcıya teklif olarak iletildi. Satıcı kabul ederse sipariş otomatik oluşur; Teklifler ekranından takip edebilirsiniz."
                    : sonuc.Mesaj,
                sonuc.Basarili);

            if (sonuc.Basarili) DegisiklikYapildi = true;
        }
        else
        {
            string? tutarMetni = GirdiKutusuSor("Teklif Gönder", $"'{_ilan.Baslik}' için teklif tutarınız (₺):", _ilan.GosterilenTutar.ToString("0"));
            if (!decimal.TryParse(tutarMetni?.Replace(',', '.'), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out decimal tutar) || tutar <= 0)
                return;

            string? aciklama = GirdiKutusuSor("Teklif Açıklaması", "Ürün durumu ve teslimat hakkında kısa not:", "Elimde temiz durumda mevcut, kampüste teslim edebilirim.");
            var sonuc = await _teklifServisi.TeklifGonderAsync(new TeklifGonderIstegi
            {
                IlanId = _ilan.IlanId,
                TeklifVerenId = _oturum.AktifKullanici.KullaniciId,
                TeklifTutari = tutar,
                Aciklama = aciklama
            });
            ToastBildirim.Goster(this, sonuc.Basarili ? "Teklif Gönderildi" : "Hata", sonuc.Mesaj, sonuc.Basarili);
        }
    }

    private async Task DuzenleAsync()
    {
        if (_ilan is null || _oturum.AktifKullanici is null) return;
        using var f = new IlanDuzenleForm(_ilanServisi, _kategoriServisi, _oturum.AktifKullanici.KullaniciId, _ilan);
        if (f.ShowDialog(this) == DialogResult.OK)
        {
            DegisiklikYapildi = true;
            await DetayYukleAsync(goruntulenmeArtir: false);
        }
    }

    private async Task SilAsync()
    {
        if (_ilan is null || _oturum.AktifKullanici is null) return;
        if (MessageBox.Show("Bu ilanı kaldırmak istediğinize emin misiniz?", "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            return;

        var sonuc = await _ilanServisi.IlanSilAsync(_ilan.IlanId, _oturum.AktifKullanici.KullaniciId, _oturum.AktifKullanici.Rol);
        if (sonuc.Basarili)
        {
            DegisiklikYapildi = true;
            Close();
        }
        else
        {
            ToastBildirim.Goster(this, "Hata", sonuc.Mesaj, basarili: false);
        }
    }

    private static string? GirdiKutusuSor(string baslik, string soru, string varsayilan)
    {
        using var form = new Form
        {
            Text = baslik,
            Size = new Size(440, 190),
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            BackColor = TemaRenkleri.KartArkaPlan
        };

        var lbl = new Label { Text = soru, ForeColor = TemaRenkleri.MetinKoyu, Font = TemaRenkleri.GovdeFont(9.5f), Location = new Point(18, 18), AutoSize = true };
        var txt = new TextBox { Text = varsayilan, BackColor = TemaRenkleri.GirdiArkaPlan, ForeColor = TemaRenkleri.MetinKoyu, BorderStyle = BorderStyle.FixedSingle, Location = new Point(18, 48), Size = new Size(386, 30), Font = TemaRenkleri.GovdeFont(10f) };
        var btn = new ModernButon { Text = "Gönder", Location = new Point(264, 96), Size = new Size(140, 38), DialogResult = DialogResult.OK };
        form.AcceptButton = btn;
        form.Controls.AddRange(new Control[] { lbl, txt, btn });
        return form.ShowDialog() == DialogResult.OK ? txt.Text : null;
    }
}
