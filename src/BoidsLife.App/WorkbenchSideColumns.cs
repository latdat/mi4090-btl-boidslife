namespace BoidsLife.App;

/// <summary>Quản lý ẩn/hiện hai cột biên và giữ chiều rộng cột phải khi kéo vách chia hoặc đổi kích thước cửa sổ.</summary>
internal sealed class WorkbenchSideColumns
{
    private readonly TableLayoutPanel _root;
    private readonly ColumnStyle _leftColumn;
    private readonly int _leftWidth;
    private readonly WorkbenchControlPanel _controlPanel;
    private readonly SplitContainer _split;
    // Tính sẵn một lần để tránh tạo Control tạm trong AppUiScale.Pixels mỗi lần đổi kích thước.
    private readonly int _minCenterWidth = AppUiScale.Pixels(380);
    private readonly int _minRightWidth = AppUiScale.Pixels(340);
    private readonly Button _leftToggle;
    private readonly Button _rightToggle;
    private readonly CanvasRenderer _canvas;
    private bool _leftVisible = true;
    private bool _minSizesApplied;
    private bool _dragging;
    private int? _draggedRightWidth;

    private WorkbenchSideColumns(
        TableLayoutPanel root,
        ColumnStyle leftColumn,
        WorkbenchControlPanel controlPanel,
        SplitContainer split,
        Button leftToggle,
        Button rightToggle,
        CanvasRenderer canvas)
    {
        _root = root;
        _leftColumn = leftColumn;
        _leftWidth = (int)leftColumn.Width;
        _controlPanel = controlPanel;
        _split = split;
        _leftToggle = leftToggle;
        _rightToggle = rightToggle;
        _canvas = canvas;

        UpdateLeftToggle();
        UpdateRightToggle();
        _leftToggle.Click += (_, _) => ToggleLeft();
        _rightToggle.Click += (_, _) => ToggleRight();
        _split.SizeChanged += (_, _) => ApplyRightWidth();
        _split.SplitterMoving += (_, _) => _dragging = true;
        _split.SplitterMoved += (_, _) => OnSplitterMoved();
        // MouseUp đến trước SplitterMoved nên chỉ trả tiêu điểm, chưa được xóa cờ _dragging ở đây.
        _split.MouseUp += (_, _) => _canvas.Focus();
    }

    public static void Attach(
        TableLayoutPanel root,
        ColumnStyle leftColumn,
        WorkbenchControlPanel controlPanel,
        SplitContainer split,
        Button leftToggle,
        Button rightToggle,
        CanvasRenderer canvas) =>
        _ = new WorkbenchSideColumns(root, leftColumn, controlPanel, split, leftToggle, rightToggle, canvas);

    private void ToggleLeft()
    {
        _leftVisible = !_leftVisible;
        _root.SuspendLayout();
        if (_leftVisible)
        {
            _leftColumn.Width = _leftWidth;
            _controlPanel.Root.Visible = true;
        }
        else
        {
            _controlPanel.Root.Visible = false;
            _leftColumn.Width = 0;
        }

        _root.ResumeLayout();
        UpdateLeftToggle();
        _canvas.Focus();
    }

    private void ToggleRight()
    {
        bool hide = !_split.Panel2Collapsed;
        _split.Panel1.Padding = new Padding(0, 0, hide ? 0 : 2, 10);
        _split.Panel2Collapsed = hide;
        if (!hide)
        {
            ApplyRightWidth();
        }

        UpdateRightToggle();
        _canvas.Focus();
    }

    private void ApplyRightWidth()
    {
        // Xóa cờ kéo khi đổi kích thước để lần kéo bị hủy giữa chừng không bị hiểu nhầm là người dùng vừa kéo.
        _dragging = false;
        if (_split.Panel2Collapsed)
        {
            return;
        }

        int maxRightWidth = _split.Width - _split.SplitterWidth - _minCenterWidth;
        if (maxRightWidth < _minRightWidth)
        {
            // Hoãn đặt ngưỡng và khoảng chia khi SplitContainer chưa có đủ chiều rộng thật.
            return;
        }

        int desired = _draggedRightWidth ?? Math.Max(_minRightWidth, _root.Width * 26 / 100);
        int rightWidth = Math.Clamp(desired, _minRightWidth, maxRightWidth);
        int distance = _split.Width - _split.SplitterWidth - rightWidth;
        if (_split.SplitterDistance != distance)
        {
            _split.SplitterDistance = distance;
        }

        if (!_minSizesApplied)
        {
            _split.Panel1MinSize = _minCenterWidth;
            _split.Panel2MinSize = _minRightWidth;
            _minSizesApplied = true;
        }
    }

    private void OnSplitterMoved()
    {
        if (!_dragging)
        {
            return;
        }

        _dragging = false;
        int maxRightWidth = _split.Width - _split.SplitterWidth - _minCenterWidth;
        if (maxRightWidth >= _minRightWidth)
        {
            _draggedRightWidth = Math.Clamp(
                _split.Width - _split.SplitterWidth - _split.SplitterDistance,
                _minRightWidth,
                maxRightWidth);
        }
    }

    private void UpdateLeftToggle()
    {
        _leftToggle.Text = _leftVisible ? "◀" : "▶";
        _controlPanel.SetToolTip(_leftToggle, _leftVisible ? "Ẩn bảng điều khiển" : "Hiện bảng điều khiển");
    }

    private void UpdateRightToggle()
    {
        bool visible = !_split.Panel2Collapsed;
        _rightToggle.Text = visible ? "▶" : "◀";
        _controlPanel.SetToolTip(_rightToggle, visible ? "Ẩn biểu đồ" : "Hiện biểu đồ");
    }
}
