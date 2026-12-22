namespace BoidsLife.App;

/// <summary>Dựng bố cục ba vùng của Workbench.</summary>
internal static class WorkbenchLayout
{
    public static TableLayoutPanel Build(
        WorkbenchControlPanel controlPanel,
        CanvasToolBar toolBar,
        CanvasRenderer canvas,
        PopulationChartObserver chart,
        WorkbenchInspector inspector,
        WorkbenchExportActions exports,
        Label statusLeft,
        Label statusRight)
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, Padding = new Padding(10) };
        var leftColumn = new ColumnStyle(SizeType.Absolute, AppUiScale.Pixels(290));
        root.ColumnStyles.Add(leftColumn);
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, AppUiScale.Pixels(34)));

        Button leftToggle = CreateToggleButton();
        Button rightToggle = CreateToggleButton();
        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Margin = Padding.Empty,
            FixedPanel = FixedPanel.Panel2,
            SplitterWidth = 6,
            TabStop = false,
        };
        // SplitterPanel bỏ qua Margin của con có Dock.Fill nên đặt khoảng cách bằng Padding.
        split.Panel1.Padding = new Padding(0, 0, 2, 10);
        split.Panel2.Padding = new Padding(2, 0, 0, 10);
        split.Panel1.Controls.Add(BuildViewport(controlPanel, toolBar, canvas, leftToggle, rightToggle));
        split.Panel2.Controls.Add(BuildAnalytics(controlPanel, chart, inspector, exports));

        root.Controls.Add(controlPanel.Root, 0, 0);
        root.Controls.Add(split, 1, 0);
        Control statusBar = BuildStatusBar(statusLeft, statusRight);
        root.SetColumnSpan(statusBar, 2);
        root.Controls.Add(statusBar, 0, 1);

        WorkbenchSideColumns.Attach(root, leftColumn, controlPanel, split, leftToggle, rightToggle, canvas);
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
        bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, AppUiScale.Pixels(220)));
        bar.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        bar.Controls.Add(statusLeft, 0, 0);
        bar.Controls.Add(statusRight, 1, 0);
        return bar;
    }

    private static Control BuildViewport(
        WorkbenchControlPanel controlPanel,
        CanvasToolBar toolBar,
        CanvasRenderer canvas,
        Button leftToggle,
        Button rightToggle)
    {
        var panel = new BorderPanel { Dock = DockStyle.Fill, Margin = Padding.Empty };
        var table = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1 };
        int toggleWidth = AppUiScale.Pixels(26);
        var header = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            BackColor = Theme.Blue,
            Margin = new Padding(0, 0, 0, 6),
            Padding = Padding.Empty,
        };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, toggleWidth));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, toggleWidth));
        header.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Label heading = Theme.CreateHeading("KHUNG MÔ PHỎNG 2D", Theme.Blue);
        heading.Margin = Padding.Empty;
        controlPanel.SetToolTip(heading, "Ra khỏi mép này sẽ vào lại từ mép đối diện (mặt xuyến).");
        header.Controls.Add(leftToggle, 0, 0);
        header.Controls.Add(heading, 1, 0);
        header.Controls.Add(rightToggle, 2, 0);
        AddFullRow(table, header, 34);
        AddFullRow(table, toolBar.Root, 32);
        canvas.Dock = DockStyle.Fill;
        table.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        table.Controls.Add(canvas);
        panel.Controls.Add(table);
        return panel;
    }

    private static Control BuildAnalytics(WorkbenchControlPanel controlPanel, PopulationChartObserver chart, WorkbenchInspector inspector, WorkbenchExportActions exports)
    {
        var panel = new BorderPanel { Dock = DockStyle.Fill, Margin = Padding.Empty };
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

    private static Button CreateToggleButton()
    {
        var button = new Button
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.Blue,
            ForeColor = Color.Black,
            Font = Theme.Bold,
            FlatStyle = FlatStyle.Flat,
            TextAlign = ContentAlignment.MiddleCenter,
            Margin = Padding.Empty,
            Padding = Padding.Empty,
            Cursor = Cursors.Hand,
            TabStop = false,
            UseVisualStyleBackColor = false,
        };
        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.MouseOverBackColor = Theme.HeadingBlue;
        button.FlatAppearance.MouseDownBackColor = Theme.OffWhite;
        return button;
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
