using System.Drawing.Drawing2D;

namespace MakuPazar.WinForms.UI;

/// <summary>
/// Neon tüp görünümlü çizim yardımcıları: aktif temaya göre renk değiştiren hale katmanları.
/// Pembe &amp; Yeşil temada pembe ve zümrüt yeşili parıltılar üretir.
/// </summary>
public static class NeonCizim
{
    public static Color Mor => TemaRenkleri.AktifPalet.NeonAna;
    public static Color Camgobegi => TemaRenkleri.AktifPalet.NeonIkincil;
    public static Color Pembe => TemaRenkleri.AktifPalet.NeonUcuncul;

    /// <summary>
    /// Verilen yolu neon tüpü gibi çizer.
    /// </summary>
    public static void Ciz(Graphics g, GraphicsPath yol, Color renk, float kalinlik = 2.2f, float parlaklik = 1f)
    {
        parlaklik = Math.Clamp(parlaklik, 0f, 1f);

        for (int i = 4; i >= 1; i--)
        {
            var alfa = (int)Math.Clamp(15 * parlaklik, 0, 255);
            using var hale = new Pen(Color.FromArgb(alfa, renk), kalinlik + i * 5f)
            {
                LineJoin = LineJoin.Round,
                StartCap = LineCap.Round,
                EndCap = LineCap.Round
            };
            g.DrawPath(hale, yol);
        }

        using var cekirdek = new Pen(Color.FromArgb((int)Math.Clamp(215 * parlaklik, 0, 255), renk), kalinlik)
        {
            LineJoin = LineJoin.Round,
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };
        g.DrawPath(cekirdek, yol);
    }

    public static GraphicsPath YuvarlakYol(RectangleF alan, float yaricap)
    {
        return YuvarlakKartPanel.YuvarlakDikdortgenYolu(
            Rectangle.Round(alan),
            (int)Math.Max(2f, yaricap));
    }
}
