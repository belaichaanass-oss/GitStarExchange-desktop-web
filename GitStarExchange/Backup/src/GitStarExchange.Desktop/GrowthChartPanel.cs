using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using GitStarExchange.Contracts.Dtos;

namespace GitStarExchange.Desktop;

internal sealed class GrowthChartPanel : Panel
{
    private List<MetricPointDto> _points = new();
    private string _title = "Courbe de croissance des étoiles (14 jours)";

    public GrowthChartPanel()
    {
        DoubleBuffered = true;
        BackColor = Theme.Surface;
        BorderStyle = BorderStyle.FixedSingle;
        MinimumSize = new Size(320, 180);
    }

    public void SetData(string title, List<MetricPointDto> points)
    {
        _title = title;
        _points = points ?? new List<MetricPointDto>();
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Theme.Surface);

        using var titleBrush = new SolidBrush(Theme.Text);
        g.DrawString(_title, Theme.SectionFont, titleBrush, 14, 10);

        // Légende
        using var totalPenLegend = new Pen(Theme.Primary, 2.5f);
        using var ghPenLegend = new Pen(Theme.Green, 2f);
        using var intPenLegend = new Pen(Theme.Gold, 2f);
        using var mutedBrush = new SolidBrush(Theme.Muted);

        int lx = Math.Max(220, Width - 280);
        g.DrawLine(totalPenLegend, lx, 18, lx + 14, 18);
        g.DrawString("Total", Theme.SmallFont, mutedBrush, lx + 18, 11);
        g.DrawLine(ghPenLegend, lx + 62, 18, lx + 76, 18);
        g.DrawString("GitHub", Theme.SmallFont, mutedBrush, lx + 80, 11);
        g.DrawLine(intPenLegend, lx + 135, 18, lx + 149, 18);
        g.DrawString("Internes", Theme.SmallFont, mutedBrush, lx + 153, 11);

        if (_points.Count < 2)
        {
            g.DrawString("Pas assez de points d'historique pour tracer la courbe.", Theme.BodyFont, mutedBrush, 20, Height / 2);
            return;
        }

        int padL = 44, padR = 18, padT = 40, padB = 30;
        float chartW = Width - padL - padR;
        float chartH = Height - padT - padB;
        if (chartW <= 20 || chartH <= 20) return;

        int maxVal = Math.Max(5, _points.Max(p => Math.Max(p.TotalStars, Math.Max(p.GitHubStars, p.InternalStars))));

        using var gridPen = new Pen(Color.FromArgb(40, 50, 66)) { DashStyle = DashStyle.Dash };
        for (int i = 0; i <= 4; i++)
        {
            int val = (int)Math.Round(maxVal * i / 4.0);
            float y = padT + chartH * (1f - val / (float)maxVal);
            g.DrawLine(gridPen, padL, y, Width - padR, y);
            g.DrawString(val.ToString(), Theme.SmallFont, mutedBrush, 8, y - 7);
        }

        PointF[] ToPts(Func<MetricPointDto, int> selector)
        {
            var arr = new PointF[_points.Count];
            for (int i = 0; i < _points.Count; i++)
            {
                float x = padL + (chartW * i) / (_points.Count - 1);
                float y = padT + chartH * (1f - selector(_points[i]) / (float)maxVal);
                arr[i] = new PointF(x, y);
            }
            return arr;
        }

        var totalPts = ToPts(p => p.TotalStars);
        var ghPts = ToPts(p => p.GitHubStars);
        var intPts = ToPts(p => p.InternalStars);

        // Aire dégradée
        using var path = new GraphicsPath();
        path.AddLines(totalPts);
        path.AddLine(totalPts[^1].X, padT + chartH, totalPts[0].X, padT + chartH);
        path.CloseFigure();
        using var areaBrush = new LinearGradientBrush(
            new Rectangle(padL, padT, (int)chartW, (int)chartH),
            Color.FromArgb(75, Theme.Primary),
            Color.FromArgb(6, Theme.Primary),
            LinearGradientMode.Vertical);
        g.FillPath(areaBrush, path);

        using var totalPen = new Pen(Theme.Primary, 2.5f);
        using var ghPen = new Pen(Theme.Green, 1.8f) { DashStyle = DashStyle.Dash };
        using var intPen = new Pen(Theme.Gold, 2f);
        g.DrawLines(totalPen, totalPts);
        g.DrawLines(ghPen, ghPts);
        g.DrawLines(intPen, intPts);

        using var dotBrush = new SolidBrush(Theme.Primary);
        foreach (var pt in totalPts)
        {
            g.FillEllipse(dotBrush, pt.X - 3f, pt.Y - 3f, 6f, 6f);
        }

        // Étiquettes X
        int step = Math.Max(1, _points.Count / 5);
        for (int i = 0; i < _points.Count; i += step)
        {
            var txt = _points[i].RecordedAt.ToString("dd/MM");
            g.DrawString(txt, Theme.SmallFont, mutedBrush, totalPts[i].X - 16, Height - 20);
        }
        var lastTxt = _points[^1].RecordedAt.ToString("dd/MM");
        g.DrawString(lastTxt, Theme.SmallFont, mutedBrush, totalPts[^1].X - 24, Height - 20);
    }
}
