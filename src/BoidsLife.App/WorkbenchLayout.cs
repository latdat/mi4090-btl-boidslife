namespace BoidsLife.App;

/// <summary>Dựng bố cục ba vùng của Workbench.</summary>
internal static class WorkbenchLayout
{
    public static TableLayoutPanel Build(
        WorkbenchControlPanel controlPanel,
        CanvasRenderer canvas,
        Label scenarioDescription,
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
        root.Controls.Add(BuildViewport(controlPanel, canvas, scenarioDescription), 1, 0);
        root.Controls.Add(BuildAnalytics(controlPanel, chart, inspector, exports), 2, 0);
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

    private static Control BuildViewport(WorkbenchControlPanel controlPanel, CanvasRenderer canvas, Label scenarioDescription)
    {
        var panel = new BorderPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 10, 10) };
        var table = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1 };
        Label heading = Theme.CreateHeading("KHUNG MÔ PHỎNG 2D", Theme.Blue);
        controlPanel.SetToolTip(heading, "Ra khỏi mép này sẽ vào lại từ mép đối diện (mặt xuyến).");
        // Mô tả nằm cùng hàng tiêu đề để không lấy chiều cao của khung mô phỏng.
        var titleRow = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, BackColor = Theme.Blue, Margin = heading.Margin };
        heading.Margin = Padding.Empty;
        titleRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, AppUiScale.Pixels(190)));
        titleRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        titleRow.Controls.Add(heading);
        titleRow.Controls.Add(scenarioDescription);
        AddFullRow(table, titleRow, 38);
        canvas.Dock = DockStyle.Fill;
        table.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        table.Controls.Add(canvas);
        panel.Controls.Add(table);
        return panel;
    }

    private static Control BuildAnalytics(WorkbenchControlPanel controlPanel, PopulationChartObserver chart, WorkbenchInspector inspector, WorkbenchExportActions exports)
    {
        var panel = new BorderPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 10) };
        var table = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2 };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        AddFullRow(table, Theme.CreateHeading("BIỂU ĐỒ QUẦN THỂ", Theme.Pink), 34);
        controlPanel.SetToolTip(chart, "Phân cực φ – 0: mỗi con một hướng; 1: cả đàn cùng hướng.");
        chart.Dock = DockStyle.Fill;
        table.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        table.SetColumnSpan(chart, 2);
        table.Controls.Add(chart);
        AddFullRow(table, Theme.CreateHeading("CÁ THỂ ĐANG CHỌN", Theme.Green), 34);
        controlPanel.SetToolTip(inspector.View, "Nhấn Esc hoặc nhấp ra ngoài khung để bỏ chọn.");
        table.RowStyles.Add(new RowStyle(SizeType.Absolute, AppUiScale.Pixels(180)));
        table.SetColumnSpan(inspector.View, 2);
        table.Controls.Add(inspector.View);
        Button csvButton = CreateButton("LƯU SỐ LIỆU (CSV)", Theme.Blue, exports.ExportCsv);
        Button pngButton = CreateButton("LƯU ẢNH (PNG)", Theme.Blue, exports.SavePngSnapshot);
        controlPanel.SetToolTip(csvButton, "Lưu số cá, cỏ, tốc độ và φ theo thời gian để mở bằng Excel.");
        controlPanel.SetToolTip(pngButton, "Lưu khung mô phỏng để chèn vào bài thực hành hoặc báo cáo.");
        AddButtonRow(table, csvButton, pngButton);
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
