using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

internal sealed class Dashboard : Form
{
    static readonly Color Ink = Color.FromArgb(17, 20, 25);
    static readonly Color Surface = Color.FromArgb(25, 30, 37);
    static readonly Color Bar = Color.FromArgb(38, 45, 54);
    static readonly Color Muted = Color.FromArgb(175, 187, 201);
    static readonly Color Mint = Color.FromArgb(104, 225, 180);
    static readonly Color Orange = Color.FromArgb(255, 134, 64);
    const AnchorStyles TopRight = AnchorStyles.Top | AnchorStyles.Right;
    const AnchorStyles BottomLeft = AnchorStyles.Bottom | AnchorStyles.Left;
    const AnchorStyles BottomRight = AnchorStyles.Bottom | AnchorStyles.Right;
    readonly DataGridView table = new DataGridView();
    readonly Label summary, updated, notice;
    internal readonly Button Review, Folder, LogButton;
    internal readonly CheckBox Startup = new CheckBox();

    Label Caption(string text, int x, int y, int w, int h, int size, Color color, bool bold = false)
    {
        var label = new Label { Text = text, ForeColor = color, AutoEllipsis = true,
            Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel),
            TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false };
        label.SetBounds(x, y, w, h);
        Controls.Add(label);
        return label;
    }

    Button Command(string text, int x, int y, int width, AnchorStyles anchor, bool primary = false)
    {
        var button = new Button { Text = text, FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand,
            BackColor = primary ? Orange : Bar, ForeColor = primary ? Ink : ForeColor,
            Anchor = anchor, Font = new Font("Segoe UI", 14, FontStyle.Bold, GraphicsUnit.Pixel) };
        button.FlatAppearance.BorderSize = 0;
        button.SetBounds(x, y, width, 40);
        Controls.Add(button);
        return button;
    }

    internal Dashboard()
    {
        Text = "BO3 Mapas ES";
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(840, 596);
        MinimumSize = new Size(770, 480);
        Font = new Font("Segoe UI", 15, GraphicsUnit.Pixel);
        ForeColor = Color.WhiteSmoke;
        BackColor = Ink;
        Controls.Add(new PictureBox { Image = Icon.ToBitmap(), SizeMode = PictureBoxSizeMode.Zoom,
            Bounds = new Rectangle(28, 26, 52, 52) });
        Caption("BO3 Mapas ES", 94, 19, 340, 37, 26, ForeColor, true);
        Caption("Zombies   /   Steam Workshop", 96, 55, 330, 24, 14, Muted);
        Caption("●  Automático · 15 s", 481, 32, 164, 40, 14, Mint, true).Anchor = TopRight;
        Review = Command("Revisar ahora", 656, 32, 156, TopRight, true);
        summary = Caption("Buscando mapas…", 25, 100, 495, 32, 18, ForeColor, true);
        updated = Caption("", 576, 100, 236, 32, 14, Muted);
        updated.Anchor = TopRight;
        updated.TextAlign = ContentAlignment.MiddleRight;

        table.SetBounds(28, 145, 784, 310);
        table.Anchor = TopRight | BottomLeft;
        table.AccessibleName = "Archivos de idioma por mapa";
        table.ReadOnly = true;
        table.AllowUserToAddRows = table.AllowUserToDeleteRows = table.AllowUserToResizeRows = false;
        table.RowHeadersVisible = table.EnableHeadersVisualStyles = false;
        table.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        table.BorderStyle = BorderStyle.None;
        table.BackgroundColor = Surface;
        table.GridColor = Bar;
        table.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        table.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        table.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        table.ColumnHeadersHeight = 38;
        table.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle { BackColor = Bar,
            ForeColor = Muted, Padding = new Padding(12, 0, 0, 0), SelectionBackColor = Bar,
            Font = new Font("Segoe UI", 12, FontStyle.Bold, GraphicsUnit.Pixel) };
        table.DefaultCellStyle = new DataGridViewCellStyle { BackColor = Surface,
            ForeColor = ForeColor, SelectionBackColor = Color.FromArgb(42, 57, 72),
            SelectionForeColor = Color.White, Padding = new Padding(12, 0, 0, 0) };
        table.RowTemplate.Height = 45;
        foreach (var header in new[] { "MAPA", "ID DE WORKSHOP", "ES · .FF", "ES · .XPAK" })
            table.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = header, Width = 136,
                SortMode = DataGridViewColumnSortMode.NotSortable });
        table.Columns[0].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
        table.Columns[1].Width = 177;
        table.Columns[1].DefaultCellStyle.ForeColor = Muted;
        Controls.Add(table);

        notice = Caption("", 25, 464, 788, 34, 14, Muted);
        notice.Anchor = BottomLeft | AnchorStyles.Right;
        Startup.Text = "Iniciar con Windows";
        Startup.SetBounds(28, 525, 240, 40);
        Startup.Anchor = BottomLeft;
        Controls.Add(Startup);
        LogButton = Command("Ver registro", 504, 525, 136, BottomRight);
        Folder = Command("Abrir carpeta", 652, 525, 160, BottomRight);
        FormClosing += delegate(object sender, FormClosingEventArgs e) {
            if (e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; Hide(); }
        };
    }

    internal void Reveal()
    {
        Show();
        if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
        Activate();
    }

    internal void Display(BO3MapasES scan)
    {
        int ready = scan.Maps.Count(m => m.FF && m.Pak);
        int total = scan.Maps.Count;
        summary.Text = total == 0 ? "Sin mapas detectados" :
            String.Format("Archivos ES completos en {0} de {1} {2}", ready, total, total == 1 ? "mapa" : "mapas");
        updated.Text = "Última revisión   " + DateTime.Now.ToString("HH:mm:ss");
        notice.ForeColor = scan.Issue == null ? Muted : Orange;
        notice.Text = scan.Issue ?? (total == 0 ? "Comprueba la carpeta de Workshop y los archivos en_zm_." :
            ready < total ? "Los archivos pendientes se copiarán cuando ambos originales en inglés estén estables." :
            "Las copias conservan el idioma original. Al cerrar la ventana, la revisión sigue en segundo plano.");
        int top = table.FirstDisplayedScrollingRowIndex;
        table.Rows.Clear();
        foreach (var map in scan.Maps.OrderBy(m => m.FF && m.Pak).ThenBy(m => m.Name))
        {
            var row = table.Rows[table.Rows.Add(map.Name, map.Id,
                map.FF ? "Presente" : "Pendiente", map.Pak ? "Presente" : "Pendiente")];
            row.Cells[2].Style.ForeColor = map.FF ? Mint : Orange;
            row.Cells[3].Style.ForeColor = map.Pak ? Mint : Orange;
        }
        table.ClearSelection();
        if (top > 0 && top < total) table.FirstDisplayedScrollingRowIndex = top;
    }
}
