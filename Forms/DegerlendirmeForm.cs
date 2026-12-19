using MakuPazar.WinForms.UI;

namespace MakuPazar.WinForms;

/// <summary>
/// Alıcının satıcıyı 5 yıldız üzerinden puanladığı koyu temalı değerlendirme penceresi.
/// </summary>
public sealed class DegerlendirmeForm : Form
{
    private readonly Label[] _yildizlar = new Label[5];
    private readonly Label _lblPuan = new();
    private readonly TextBox _txtYorum = new();
    private readonly ModernButon _btnGonder = new();
    private readonly ModernButon _btnVazgec = new();

    private byte _puan;

    /// <summary>Seçilen yıldız sayısı (1-5).</summary>
    public byte Puan => _puan;

    /// <summary>İsteğe bağlı yorum.</summary>
    public string? Yorum => string.IsNullOrWhiteSpace(_txtYorum.Text) ? null : _txtYorum.Text.Trim();

    public DegerlendirmeForm(string saticiAdSoyad)
    {
        Text = "MaküPazar — Satıcıyı Puanla";
        MarkaLogosu.PencereIkonuUygula(this);
        Size = new Size(520, 480);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        BackColor = TemaRenkleri.ArkaPlan;

        ArayuzuOlustur(saticiAdSoyad);
    }

    private void ArayuzuOlustur(string saticiAdSoyad)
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
            Text = "Satıcıyı Puanla",
            Font = TemaRenkleri.BaslikFont(16f),
            ForeColor = TemaRenkleri.MetinKoyu,
            Location = new Point(24, 18),
            AutoSize = true
        };

        var lblAlt = new Label
        {
            Text = $"{saticiAdSoyad} ile yaşadığınız alışverişi 5 yıldız üzerinden değerlendirin.",
            Font = TemaRenkleri.GovdeFont(9.75f),
            ForeColor = TemaRenkleri.MetinSoluk,
            Location = new Point(24, 52),
            Size = new Size(440, 40)
        };

        var yildizPaneli = new Panel
        {
            Location = new Point(20, 96),
            Size = new Size(300, 60),
            BackColor = Color.Transparent
        };

        for (int i = 0; i < _yildizlar.Length; i++)
        {
            int deger = i + 1;
            var yildiz = new Label
            {
                Text = "☆",
                Font = new Font("Segoe UI Symbol", 30f, FontStyle.Bold),
                ForeColor = TemaRenkleri.MetinSoluk,
                Location = new Point(i * 58, 0),
                Size = new Size(56, 60),
                TextAlign = ContentAlignment.MiddleCenter,
                Cursor = Cursors.Hand,
                BackColor = Color.Transparent
            };
            yildiz.Click += (_, _) =>
            {
                _puan = (byte)deger;
                YildizlariGuncelle();
            };
            _yildizlar[i] = yildiz;
            yildizPaneli.Controls.Add(yildiz);
        }

        _lblPuan.Text = "Puanlamak için bir yıldıza dokunun.";
        _lblPuan.Font = TemaRenkleri.AltBaslikFont(9.25f);
        _lblPuan.ForeColor = TemaRenkleri.MetinSoluk;
        _lblPuan.Location = new Point(24, 160);
        _lblPuan.Size = new Size(440, 24);

        var lblYorum = new Label
        {
            Text = "Yorumunuz (opsiyonel)",
            Font = TemaRenkleri.AltBaslikFont(9f),
            ForeColor = TemaRenkleri.MetinKoyu,
            Location = new Point(24, 194),
            AutoSize = true
        };

        _txtYorum.Multiline = true;
        _txtYorum.ScrollBars = ScrollBars.Vertical;
        _txtYorum.BorderStyle = BorderStyle.FixedSingle;
        _txtYorum.BackColor = TemaRenkleri.GirdiArkaPlan;
        _txtYorum.ForeColor = TemaRenkleri.MetinKoyu;
        _txtYorum.Font = TemaRenkleri.GovdeFont(10f);
        _txtYorum.Location = new Point(24, 218);
        _txtYorum.Size = new Size(440, 92);

        _btnVazgec.Text = "Vazgeç";
        _btnVazgec.Size = new Size(112, 42);
        _btnVazgec.Location = new Point(212, 330);
        _btnVazgec.NormalRenk = TemaRenkleri.LacivertKoyu;
        _btnVazgec.HoverRenk = TemaRenkleri.Kenarlik;
        _btnVazgec.Click += (_, _) =>
        {
            DialogResult = DialogResult.Cancel;
            Close();
        };

        _btnGonder.Text = "★ Puanı Gönder";
        _btnGonder.Size = new Size(150, 42);
        _btnGonder.Location = new Point(334, 330);
        _btnGonder.NormalRenk = TemaRenkleri.Uyari;
        _btnGonder.HoverRenk = Color.FromArgb(217, 119, 6);
        _btnGonder.Click += (_, _) =>
        {
            if (_puan is < 1 or > 5)
            {
                ToastBildirim.Goster(this, "Puan Seçin", "Lütfen 1 ile 5 arasında bir yıldız seçin.", basarili: false);
                return;
            }

            DialogResult = DialogResult.OK;
            Close();
        };

        kart.Controls.AddRange(new Control[]
        {
            lblBaslik, lblAlt, yildizPaneli, _lblPuan, lblYorum, _txtYorum, _btnVazgec, _btnGonder
        });

        Controls.Add(kart);
    }

    private void YildizlariGuncelle()
    {
        for (int i = 0; i < _yildizlar.Length; i++)
        {
            bool dolu = i < _puan;
            _yildizlar[i].Text = dolu ? "★" : "☆";
            _yildizlar[i].ForeColor = dolu
                ? TemaRenkleri.Uyari
                : TemaRenkleri.MetinSoluk;
        }

        _lblPuan.Text = $"{_puan} / 5 yıldız seçildi";
        _lblPuan.ForeColor = TemaRenkleri.Uyari;
    }
}
