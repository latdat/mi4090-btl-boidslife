namespace BoidsLife.App;

/// <summary>Dựng bố cục ba vùng của Workbench.</summary>
internal static class WorkbenchLayout
{
    public static TableLayoutPanel Build(
        WorkbenchControlPanel controlPanel,
        CanvasRenderer canvas,
        PopulationChartObserver chart,
        WorkbenchInspector inspector,
        WorkbenchExportActions exports,
        Label statusLeft,
        Label statusRight)
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 2, Padding = new Padding(10) };
        // Tính sẵn một lần để tránh tạo Control tạm trong AppUiScale.Pixels mỗi lần đổi kích thước.
        int minRightWidth = AppUiScale.Pixels(340);
        var rightColumn = new ColumnStyle(SizeType.Absolute, minRightWidth);
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, AppUiScale.Pixels(290)));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.ColumnStyles.Add(rightColumn);
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, AppUiScale.Pixels(34)));
        root.SizeChanged += (_, _) =>
        {
            int width = Math.Max(minRightWidth, root.Width * 26 / 100);
            if (rightColumn.Width != width)
            {
                rightColumn.Width = width;
            }
        };
        root.Controls.Add(controlPanel.Root, 0, 0);
        root.Controls.Add(BuildViewport(canvas), 1, 0);
        root.Controls.Add(BuildAnalytics(chart, inspector, exports), 2, 0);
        Control statusBar = BuildStatusBar(statusLeft, statusRight);
        root.SetColumnSpan(statusBar, 3);
        root.Controls.Add(statusBar, 0, 1);
        return root;
    }

    private static Control BuildStatusBar(Label statusLeft, Label statusRight)
    {
        var bar = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Theme.Yellow,
            Margin = Padding.Empty,
            Padding = Padding.Empty,
        };
        bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        bar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        bar.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        bar.Controls.Add(statusLeft, 0, 0);
        bar.Controls.Add(statusRight, 1, 0);
        return bar;
    }

    private static Control BuildViewport(CanvasRenderer canvas)
    {
        var panel = new BorderPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 10, 10) };
        var table = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1 };
        AddFullRow(table, Theme.CreateHeading("CANVAS VIEWPORT 2D (MẶT XUYẾN)", Theme.Blue), 34);
        canvas.Dock = DockStyle.Fill;
        table.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        table.Controls.Add(canvas);
        panel.Controls.Add(table);
        return panel;
    }

    private static Control BuildAnalytics(PopulationChartObserver chart, WorkbenchInspector inspector, WorkbenchExportActions exports)
    {
        var panel = new BorderPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 10) };
        var table = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2 };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        AddFullRow(table, Theme.CreateHeading("BIỂU ĐỒ QUẦN THỂ", Theme.Pink), 34);
        chart.Dock = DockStyle.Fill;
        table.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        table.SetColumnSpan(chart, 2);
        table.Controls.Add(chart);
        AddFullRow(table, Theme.CreateHeading("AGENT INSPECTOR", Theme.Green), 34);
        table.RowStyles.Add(new RowStyle(SizeType.Absolute, AppUiScale.Pixels(180)));
        table.SetColumnSpan(inspector.View, 2);
        table.Controls.Add(inspector.View);
        AddButtonRow(table, CreateButton("XUẤT CSV", Theme.Yellow, exports.ExportCsv), CreateButton("CHỤP PNG", Theme.Green, exports.SavePngSnapshot));
        panel.Controls.Add(table);
        return panel;
    }

    private static Button CreateButton(string text, Color color, Action action)
    {
        Button button = Theme.CreateButton(text, color);
        button.Click += (_, _) => action();
        return button;
    }

    private static void AddFullRow(TableLayoutPanel table, Control control, int height)
    {
        table.RowStyles.Add(new RowStyle(SizeType.Absolute, AppUiScale.Pixels(height)));
        table.SetColumnSpan(control, Math.Max(1, table.ColumnCount));
        table.Controls.Add(control);
    }

    private static void AddButtonRow(TableLayoutPanel table, Button left, Button right)
    {
        table.RowStyles.Add(new RowStyle(SizeType.Absolute, AppUiScale.Pixels(34)));
        table.Controls.Add(left);
        table.Controls.Add(right);
    }
}
