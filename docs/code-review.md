# Rà soát code thừa (21/12/2026)

## Cách chạy

Các luật phát hiện code thừa được bật ở mức `warning` trong `.editorconfig`:

| Luật | Phát hiện |
|---|---|
| IDE0005 | `using` không dùng |
| IDE0051 | Thành viên private không được dùng |
| IDE0052 | Thành viên private được gán nhưng không được đọc |
| IDE0059 | Phép gán giá trị không được dùng |
| IDE0060 | Tham số không được dùng |
| CA1812 | Lớp internal không bao giờ được tạo |
| CA1823 | Trường private không được dùng |

Lệnh (các luật IDE chỉ chạy trong build khi bật `EnforceCodeStyleInBuild`):

```powershell
dotnet build BoidsLife.sln -c Release --no-incremental -p:EnforceCodeStyleInBuild=true -p:GenerateDocumentationFile=true -p:NoWarn=CS1591
```

Bộ phân tích không xét thành viên `public`. Vì vậy có thêm một lượt quét tên: mọi thành viên `public`/`internal` khai báo trong `src/` mà tên chỉ xuất hiện đúng một lần trong toàn bộ `src/` và `tests/` (chính chỗ khai báo) được xem xét bằng tay.

## Kết quả trước khi sửa (commit `456e629`)

| Vị trí | Luật hoặc cách tìm | Nội dung | Xử lý |
|---|---|---|---|
| `src/BoidsLife.App/WorkbenchControlPanel.cs:2` | IDE0005 | `using BoidsLife.Core.Config;` không dùng | Xóa |
| `src/BoidsLife.App/WorkbenchForm.cs:23, 129, 136` | IDE0052 | `_framesInSecond` được tăng và đặt lại nhưng không bao giờ được đọc | Xóa trường và hai phép gán |
| `src/BoidsLife.Core/Config/ConfigLoader.cs:45` | Quét tên | `ToJson(Scenario)` không có nơi gọi trong ứng dụng, bench hay test | Xóa |
| `src/BoidsLife.Core/Solver/SimulationEngine.cs:45` | Quét tên | `ObserverCount` không có nơi đọc | Xóa |
| `src/BoidsLife.App/Program.cs:5` | Quét tên | Lớp `Program` là điểm vào ứng dụng | Giữ |

## Kết quả sau khi sửa (21/12/2026)

- Lệnh trên: 0 cảnh báo, 0 lỗi.
- `dotnet build BoidsLife.sln -c Release`: 0 cảnh báo, 0 lỗi.
- `dotnet test tests/BoidsLife.Tests -c Release`: 59/59 test đạt, gồm test hồi quy so với kết quả chuẩn, nên hành vi mô phỏng không đổi.
- Lượt quét tên chỉ còn `Program`.

## Kiểm tra lại (22/12/2026)

- Sau các bản sửa ngày 22/12/2026: lệnh phân tích code thừa ở trên báo 0 cảnh báo, 0 lỗi; `dotnet build BoidsLife.sln -c Release` báo 0 cảnh báo, 0 lỗi; `dotnet test tests/BoidsLife.Tests -c Release` đạt 71/71 test (4,1088 s).
- Sau đợt cải tiến giao diện (22/12/2026): ba lệnh trên vẫn cho 0 cảnh báo, 0 lỗi và 71/71 test đạt (3,1427 s). Lượt quét tên không phát hiện thành viên thừa mới.
- Trên commit `4af55f5` (22/12/2026): ba lệnh trên cho 0 cảnh báo, 0 lỗi và 80/80 test đạt (7,8000 s).
- Sau khi thêm `CoreRuleTests` (24/12/2026): lệnh phân tích code thừa báo 0 cảnh báo, 0 lỗi; 85/85 test đạt (2,6064 s).
- Sau commit `46d6b2f` (29/12/2026): lệnh phân tích code thừa báo 0 cảnh báo, 0 lỗi; `dotnet build BoidsLife.sln -c Release` báo 0 cảnh báo, 0 lỗi; 85/85 test đạt (3,1334 s, lưu tại `docs/test-report.txt`).

## Giới hạn của lượt quét tên

Lượt quét chỉ so tên nên bỏ sót thành viên trùng tên với nơi khác. Rà lại bằng tay ngày 24/12/2026 tìm được bốn chỗ còn thừa, không ảnh hưởng hành vi: `CsvTelemetryLogger.RowCount`, `LifeGrid.Clear()`, `SimulationController.Detach` không có nơi gọi; tùy chọn `WriteIndented` trong `ConfigLoader` không có tác dụng vì lớp này chỉ đọc JSON. Bốn chỗ này không ảnh hưởng hành vi và được giữ nguyên khi khóa bản nộp (sau `46d6b2f`).
