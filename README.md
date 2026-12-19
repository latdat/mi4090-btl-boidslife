# BoidsLife — Mô phỏng bầy đàn Boids & Conway's Game of Life

Bài tập lớn MI4090 (Lập trình hướng đối tượng), nhánh C: hệ rời rạc.
Hệ sinh thái 3 tầng: cỏ (lưới Game of Life) → con mồi (Boids, quy tắc Reynolds) → kẻ săn mồi, có tiến hóa gen.

## Yêu cầu

- Windows 10/11, .NET SDK 10.0 (`dotnet --version` ≥ 10.0). Giao diện dùng Windows Forms.
- Lõi (`BoidsLife.Core`), test và benchmark chạy được trên mọi hệ điều hành có .NET 10.

## Build, chạy, test (Clean-room)

```powershell
dotnet build BoidsLife.sln -c Release                         # biên dịch toàn bộ
dotnet run --project src/BoidsLife.App -c Release             # mở Workbench
dotnet test tests/BoidsLife.Tests -c Release                  # 33 test, tách UI, chạy headless
dotnet run --project src/BoidsLife.Bench -c Release -- benchmark 200 bench/benchmark.csv
dotnet run --project src/BoidsLife.Bench -c Release -- run presets/02_typical.json 12000 1000
```

Chụp ảnh giao diện tự động (dùng cho báo cáo):

```powershell
src/BoidsLife.App/bin/Release/net10.0-windows/BoidsLife.exe --screenshot out.png --preset 02_typical.json --ticks 2500 --select predator
```

Phím tắt trong Workbench: `Space` Start/Pause, `→` Step, `R` Reset. Nhấp vào viewport để soi một cá thể.

## Cấu trúc

| Thư mục | Vai trò |
| --- | --- |
| `src/BoidsLife.Core/Model` | Miền: `Vector2D`, `TorusSpace`, `Genome`, `GridCell`, `LifeGrid`, `AutonomousAgent`, `Boid`, `Predator`, `World`, `SimParams`, hành vi lái (`ISteeringBehavior`), tìm lân cận (`INeighborSearch`, `SpatialHashGrid`) |
| `src/BoidsLife.Core/Config` | `Scenario` (Preset), `WorldFactory`, `ConfigLoader` (JSON → `CustomConfigException`) |
| `src/BoidsLife.Core/Solver` | `SimulationEngine` (Subject), `SimulationController` (6 use case), `CsvTelemetryLogger`, `HeadlessRunner` |
| `src/BoidsLife.App` | Windows Forms: `WorkbenchForm`, `CanvasRenderer`, `PopulationChartObserver` |
| `src/BoidsLife.Bench` | Dòng lệnh đo hiệu năng và vẽ vết quần thể |
| `tests/BoidsLife.Tests` | NUnit, chuẩn Arrange-Act-Assert |
| `presets/` | 4 Preset JSON nạp 1-click |
| `config.json` | Đường dẫn, Preset mặc định, chu kỳ lấy mẫu CSV |

Phụ thuộc một chiều: `Model` ← `Config` ← `Solver` ← `App`. Lõi không tham chiếu `System.Windows.Forms` hay `System.Drawing`.

## Mô hình toán

- Tách đàn: `F_sep = −Σ (r_j − r_i) / |r_j − r_i|²` với lân cận cùng loài có `d_ij < r_s`.
- Đồng hướng: `F_align = (1/k) Σ v_j − v_i`. Hướng tâm: `F_coh = (1/k) Σ r_j − r_i`.
- Tìm thức ăn: vector đơn vị tới mục tiêu gần nhất. Né kẻ săn mồi: công thức như tách đàn, trên các kẻ săn mồi trong tầm nhìn.
- Gia tốc: `a_i = (w_s F_sep + w_a F_align + w_c F_coh + w_t F_seek + w_f F_flee) / m_i`, chặn bởi gia tốc tối đa.
- Tích phân Euler nửa ẩn: `v ← clamp(v + a·dt)`, `r ← wrap(r + v·dt)`, `dt = 0,016 s`.
- Năng lượng: `dE = (E_base + α·|v|²)·dt`; sinh sản khi đủ ngưỡng, chết khi `E ≤ 0`.
- Mặt xuyến: `x_wrap = (x + W) mod W`; khoảng cách ngắn nhất `Δx = Δx − W·round(Δx / W)`.
- Game of Life (lân cận Moore, mặt xuyến): sống sót khi có 2–3 lân cận sống, sinh mới khi có đúng 3.

## Design pattern

- **Strategy**: `ISteeringBehavior` (`Separation`, `Alignment`, `Cohesion`, `SeekFood`, `FleePredator`); `INeighborSearch` (`SpatialHashGrid`, `BruteForceNeighborSearch`).
- **Observer**: `SimulationEngine` (Subject) → `ISimulationObserver` (`CanvasRenderer`, `PopulationChartObserver`, `CsvTelemetryLogger`).

## Preset

| Tệp | Nội dung |
| --- | --- |
| `01_reference.json` | Nghiệm chuẩn: Block + Blinker, không có cá thể, không gieo cỏ |
| `02_typical.json` | 80 con mồi + 4 kẻ săn mồi |
| `03_stress.json` | 1200 con mồi + 30 kẻ săn mồi, lưới 200×200 |
| `04_degenerate.json` | Không cỏ, kẻ săn mồi chiếm đa số |

Seed cố định (`Params.Seed`, mặc định 42) cho kết quả tái lập: cùng Seed thì sau 100 tick mọi vị trí giống hệt nhau (có test).

## Kết quả đo (`bench/benchmark.csv`, 200 bước, Release)

| N tác tử | Duyệt toàn bộ (ms/bước) | Lưới băm không gian (ms/bước) | Nhanh hơn |
| --- | --- | --- | --- |
| 102 | 1,626 | 0,599 | 2,7× |
| 512 | 5,729 | 2,403 | 2,4× |
| 1230 | 25,672 | 7,917 | 3,2× |

Máy đo: CPU và cấu hình của người làm báo cáo; số liệu thay đổi theo máy.

## Giới hạn đã biết

- Quần thể săn mồi/con mồi cùng tồn tại ổn định ở Preset 02 với Seed 42 và 7 trong 20 000 tick, nhưng không đảm bảo với mọi Seed hoặc tham số.
- Chưa có lịch sử Git trong thư mục này.
