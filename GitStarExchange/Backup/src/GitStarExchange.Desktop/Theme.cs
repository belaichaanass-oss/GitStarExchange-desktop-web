using System.Drawing;
using System.Windows.Forms;

namespace GitStarExchange.Desktop;

internal static class Theme
{
    public static readonly Color Bg = Color.FromArgb(11, 15, 20);
    public static readonly Color Surface = Color.FromArgb(18, 24, 33);
    public static readonly Color Surface2 = Color.FromArgb(24, 32, 44);
    public static readonly Color Border = Color.FromArgb(42, 52, 68);
    public static readonly Color Text = Color.FromArgb(230, 237, 243);
    public static readonly Color Muted = Color.FromArgb(139, 152, 169);
    public static readonly Color Primary = Color.FromArgb(79, 140, 255);
    public static readonly Color Gold = Color.FromArgb(245, 184, 65);
    public static readonly Color Green = Color.FromArgb(63, 185, 80);
    public static readonly Color Red = Color.FromArgb(248, 81, 73);

    public static readonly Font TitleFont = new("Segoe UI", 14F, FontStyle.Bold);
    public static readonly Font SectionFont = new("Segoe UI", 10.5F, FontStyle.Bold);
    public static readonly Font BodyFont = new("Segoe UI", 9.5F, FontStyle.Regular);
    public static readonly Font SmallFont = new("Segoe UI", 8.5F, FontStyle.Regular);
    public static readonly Font KpiFont = new("Segoe UI", 18F, FontStyle.Bold);

    public static Button CreateButton(string text, Color backColor, Color foreColor, int width = 135, int height = 34)
    {
        var btn = new Button
        {
            Text = text,
            BackColor = backColor,
            ForeColor = foreColor,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            Width = width,
            Height = height,
            Cursor = Cursors.Hand
        };
        btn.FlatAppearance.BorderSize = 1;
        btn.FlatAppearance.BorderColor = backColor == Surface2 ? Border : backColor;
        return btn;
    }

    public static DataGridView CreateGrid()
    {
        var grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            BackgroundColor = Surface,
            BorderStyle = BorderStyle.FixedSingle,
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
            GridColor = Border,
            EnableHeadersVisualStyles = false,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            ReadOnly = true,
            MultiSelect = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            RowHeadersVisible = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            Font = BodyFont
        };

        grid.ColumnHeadersDefaultCellStyle.BackColor = Surface2;
        grid.ColumnHeadersDefaultCellStyle.ForeColor = Muted;
        grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 8.8F, FontStyle.Bold);
        grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(6, 5, 6, 5);
        grid.ColumnHeadersHeight = 34;

        grid.DefaultCellStyle.BackColor = Surface;
        grid.DefaultCellStyle.ForeColor = Text;
        grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(35, 61, 102);
        grid.DefaultCellStyle.SelectionForeColor = Text;
        grid.DefaultCellStyle.Padding = new Padding(6, 4, 6, 4);

        grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(20, 27, 37);
        grid.RowTemplate.Height = 30;
        return grid;
    }

    public static Panel CreateKpiCard(string label, out Label valueLabel, Color accent, out Label subLabel)
    {
        var panel = new Panel
        {
            BackColor = Surface,
            BorderStyle = BorderStyle.FixedSingle,
            Margin = new Padding(6),
            Padding = new Padding(12),
            Height = 96,
            Dock = DockStyle.Fill
        };

        var lblTitle = new Label
        {
            Text = label,
            ForeColor = Muted,
            Font = SmallFont,
            Dock = DockStyle.Top,
            Height = 18
        };

        valueLabel = new Label
        {
            Text = "—",
            ForeColor = accent,
            Font = KpiFont,
            Dock = DockStyle.Top,
            Height = 36
        };

        subLabel = new Label
        {
            Text = string.Empty,
            ForeColor = Muted,
            Font = SmallFont,
            Dock = DockStyle.Fill
        };

        panel.Controls.Add(subLabel);
        panel.Controls.Add(valueLabel);
        panel.Controls.Add(lblTitle);
        return panel;
    }
}
