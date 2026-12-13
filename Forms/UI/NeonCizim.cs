using System.Drawing.Drawing2D;

namespace MakuPazar.WinForms.UI;

/// <summary>
/// Neon tüp görünümlü çizim yardımcıları: geniş hale katmanları ve parlak çekirdek.
/// </summary>
public static class NeonCizim
{
    public static readonly Color Mor = Color.FromArgb(139, 124, 255);
    public static readonly Color Camgobegi = Color.FromArgb(34, 211, 238);
    public static readonly Color Pembe = Color.FromArgb(244, 114, 182);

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
