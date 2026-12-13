using System.Drawing.Drawing2D;
using Timer = System.Windows.Forms.Timer;

namespace MakuPazar.WinForms.UI;

/// <summary>
/// Profil fotoğrafının çevresinde dönen neon ışık halkası.
/// İki yay zıt yönlerde döner ve hafifçe nefes alır.
/// </summary>
public sealed class ParlayanHalka : Control
{
    private readonly Timer _zamanlayici;
    private float _aci;
    private float _zaman;

    public ParlayanHalka()
    {
        SetStyle(
            ControlStyles.SupportsTransparentBackColor |
            ControlStyles.UserPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.ResizeRedraw,
            true);

        BackColor = TemaRenkleri.KartArkaPlan;

        _zamanlayici = new Timer { Interval = 33 };
        _zamanlayici.Tick += (_, _) =>
        {
            _zaman += 0.033f;
            _aci = (_aci + 1.1f) % 360f;
            Invalidate();
        };
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (Visible)
        {
            _zamanlayici.Start();
        }
        else
        {
            _zamanlayici.Stop();
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _zamanlayici.Stop();
            _zamanlayici.Dispose();
        }

        base.Dispose(disposing);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        BolgeGuncelle();
    }

    /// <summary>
    /// Halkanın iç kısmını saydam bırakır; böylece altındaki profil fotoğrafı görünür kalır.
    /// </summary>
    private void BolgeGuncelle()
    {
        if (Width <= 16 || Height <= 16) return;

        using var dis = new GraphicsPath();
        dis.AddEllipse(0, 0, Width, Height);

        float icCap = Math.Min(Width, Height) - 24f;
        using var ic = new GraphicsPath();
        ic.AddEllipse((Width - icCap) / 2f, (Height - icCap) / 2f, icCap, icCap);

        var bolge = new Region(dis);
        bolge.Exclude(ic);

        var eski = Region;
        Region = bolge;
        eski?.Dispose();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        float kalinlik = 2.6f;
        float bosluk = kalinlik + 4f;
        var alan = new RectangleF(bosluk / 2f, bosluk / 2f, Width - bosluk, Height - bosluk);

        if (alan.Width <= 4 || alan.Height <= 4) return;

        var nabiz = 0.5f + 0.5f * (float)Math.Sin(_zaman * 2.2);

        // Yumuşak dış parlama
        using (var hale = new Pen(Color.FromArgb((int)(26 + nabiz * 16), NeonCizim.Mor), kalinlik + 9f))
        {
            g.DrawEllipse(hale, alan);
        }

        var durum = g.Save();
        g.TranslateTransform(Width / 2f, Height / 2f);
        g.RotateTransform(_aci);
        g.TranslateTransform(-Width / 2f, -Height / 2f);

        using (var mor = new Pen(Color.FromArgb((int)(190 + nabiz * 50), NeonCizim.Mor), kalinlik)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        })
        {
            g.DrawArc(mor, alan, 10f, 250f);
        }

        g.Restore(durum);

        durum = g.Save();
        g.TranslateTransform(Width / 2f, Height / 2f);
        g.RotateTransform(-_aci * 1.35f);
        g.TranslateTransform(-Width / 2f, -Height / 2f);

        using (var camgobegi = new Pen(Color.FromArgb((int)(150 + nabiz * 80), NeonCizim.Camgobegi), kalinlik)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        })
        {
            g.DrawArc(camgobegi, alan, 200f, 110f);
        }

        g.Restore(durum);
    }
}
