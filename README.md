# BoidsLife — Mô phỏng bầy đàn Boids & Conway's Game of Life

Bài tập lớn MI4090 (Lập trình hướng đối tượng), nhánh C: hệ rời rạc. Hệ sinh thái gồm cỏ (lưới Game of Life), con mồi (Boids theo quy tắc Reynolds) và kẻ săn mồi; con thừa hưởng gen qua lai ghép và đột biến.

## Yêu cầu

- Windows 10/11 và .NET SDK 10.0 (`dotnet --version` ≥ 10.0). Giao diện dùng Windows Forms.
- Core, test và benchmark chạy headless trên hệ điều hành có .NET 10.

## Build, chạy, test và benchmark

```powershell
dotnet build BoidsLife.sln -c Release
dotnet run --project src/BoidsLife.App -c Release
dotnet test tests/BoidsLife.Tests -c Release                  # 85 test
dotnet run --project src/BoidsLife.Bench -c Release -- benchmark 50 bench/benchmark.csv
dotnet run --project src/BoidsLife.Bench -c Release -- run presets/02_typical.json 12000 1000
```

Chụp ảnh giao diện tự động:

```powershell
src/BoidsLife.App/bin/Release/net10.0-windows/BoidsLife.exe --screenshot docs/screenshots/01_workbench_typical.png --preset 02_typical.json --ticks 2500 --select predator
src/BoidsLife.App/bin/Release/net10.0-windows/BoidsLife.exe --screenshot docs/screenshots/04_workbench_empty.png --preset 05_empty.json --ticks 0
```

Phím tắt trong Workbench là `Space` Start/Pause, `→` Step (di chuyển thanh trượt nếu thanh trượt đang giữ tiêu điểm), `R` Reset và `Esc` đưa công cụ về Chọn cá đồng thời bỏ chọn cá thể. Nhấp vào một con cá hoặc cá mập để soi, nhấp ra ngoài khung mô phỏng để bỏ chọn.

## Tính năng đã kiểm chứng

- Seed mặc định nằm trong `Params.Seed` của preset JSON (42 nếu thiếu) và có thể đổi bằng ô `Seed` hoặc nút `Ngẫu nhiên` trên giao diện. Khi không thả cá tay, cùng seed cho trạng thái tái lập và có test sau 100 tick.
- Population chart hiển thị chỉ số phân cực Vicsek φ của con mồi còn sống. Con mồi đứng yên không thuộc mẫu số và quần thể không có con mồi chuyển động cho giá trị 0.
- Workbench giới hạn công việc mô phỏng mỗi frame bằng ngân sách thời gian 10 ms để giữ luồng giao diện phản hồi.
- SpatialHash cập nhật bucket khi tác tử đổi vị trí trong tick. Test so sánh với BruteForce qua nhiều tick và benchmark mới được chạy lại sau bản sửa.
- Hộp chọn `AlgorithmBox` cho phép hoán đổi `BruteForce` và `SpatialHash` khi đang chạy qua `World.ApplyParams` (giữ nguyên tick, tác tử và lưới cỏ), kèm hai nhãn thời gian trung bình ms/tick trên tối đa 60 tick gần nhất (`SimulationEngine.AverageStepMilliseconds`). Reset giữ thuật toán đã chọn, nạp preset đổi theo preset, và cả hai thao tác đều xóa hai nhãn đo.
- Nút `Đặt lại trọng số` đưa năm trọng số con mồi về giá trị gốc của kịch bản, giữ nguyên tick và thuật toán đang chọn.
- Nút `↺ RESET` chạy lại từ tick 0 nhưng giữ nguyên các trọng số đang chỉnh (cùng thuật toán và seed).
- Khi cá thể đang chọn chết, `WorkbenchInspector` hiển thị tick chết của cá thể đó.
- Tùy chọn `--preset` chấp nhận cả đường dẫn tới tệp nằm ngoài thư mục `presets/`.
- Lỗi ghi tệp khi lưu CSV hoặc PNG được hiển thị trong hộp thoại lỗi.
- Giá trị `SampleEveryTicks` không hợp lệ (≤ 0) trong `config.json` được báo bằng thông điệp lỗi rõ ràng khi khởi động.
- Thanh công cụ phía trên khung mô phỏng gồm bốn công cụ (`Chọn cá`, `Thả con mồi`, `Thả kẻ săn mồi`, `Trồng cỏ` theo khóm 2 × 2), dùng được ở mọi kịch bản cả khi đang chạy lẫn tạm dừng. Cá thả tay không tái lập được từ seed.
- Ô `Seed` và nút `Ngẫu nhiên` (0–9999) dựng lại mô phỏng ở tick 0 ở trạng thái tạm dừng và giữ nguyên trọng số cùng thuật toán đang chọn; `↺ RESET` giữ seed hiện tại, còn đổi kịch bản thì chuyển sang seed của kịch bản đó.
- Thanh trạng thái hiển thị `Đã bắt N` và khung mô phỏng vẽ vòng đỏ mờ dần tại vị trí bắt mồi trong khoảng 0,5 s thời gian mô phỏng (31 tick).
- Hai nút mũi tên trên tiêu đề khung giữa dùng để ẩn/hiện hai cột bên; cột phải kéo giãn được độ rộng bằng thanh chia.
- FI-04 được bắt bởi `Polarization_IgnoresDeadMovingPrey`.

## Cấu trúc

| Thư mục | Vai trò |
| --- | --- |
| `src/BoidsLife.Core/Model` | Miền: `Vector2D`, `TorusSpace`, `Genome`, `GridCell`, `LifeGrid`, `AutonomousAgent`, `Boid`, `Predator`, `World`, `SimParams`, hành vi lái và tìm lân cận |
| `src/BoidsLife.Core/Config` | `Scenario`, `WorldFactory`, `ConfigLoader` |
| `src/BoidsLife.Core/Solver` | `SimulationEngine`, `SimulationController`, `CsvTelemetryLogger`, `HeadlessRunner` |
| `src/BoidsLife.App` | Windows Forms: `WorkbenchForm`, `WorkbenchControlPanel`, `WorkbenchInspector`, `WorkbenchExportActions`, `WorkbenchLayout`, `WorkbenchSideColumns`, `CanvasToolBar`, `CanvasRenderer`, `CatchTracker`, `PopulationChartObserver`, `CreatureShapes`, `CreatureSprites`, `SubscriptLabel` |
| `src/BoidsLife.Bench` | Đo hiệu năng và vẽ vết quần thể bằng dòng lệnh |
| `tests/BoidsLife.Tests` | NUnit, 85 test |
| `presets/` | Năm preset JSON |
| `bench/` | CSV benchmark mới, benchmark v1 và thông tin máy đo |
| `docs/` | Fault injection, traceability, test report và screenshots |

Phụ thuộc một chiều là `Model` ← `Config` ← `Solver` ← `App`. Core không tham chiếu `System.Windows.Forms` hay `System.Drawing`.

## Mô hình toán

- Tách đàn: `F_sep = −Σ (r_j − r_i) / |r_j − r_i|²` với lân cận cùng loài có `d_ij ≤ r_s`.
- Đồng hướng: `F_align = (1/k) Σ v_j − v_i`. Hướng tâm: `F_coh = (1/k) Σ r_j − r_i`.
- Tìm thức ăn là vector đơn vị tới mục tiêu gần nhất. Né kẻ săn mồi dùng công thức tách đàn trên các kẻ săn mồi trong tầm nhìn.
- Gia tốc là tổng lực có trọng số chia cho khối lượng và bị chặn bởi gia tốc tối đa.
- Tích phân Euler nửa ẩn dùng `dt = 0,016 s`, sau đó bọc biên mặt xuyến.
- Năng lượng giảm theo vận tốc. Sinh sản khi đủ ngưỡng và chết khi năng lượng không dương.
- Game of Life dùng lân cận Moore trên mặt xuyến, sống sót với 2–3 lân cận và sinh mới với đúng 3 lân cận.

Hình cá và cá mập chỉ mang tính minh họa; kích thước vẽ (20 và 40 đơn vị thế giới) không phải bán kính bắt mồi (8 px).

## Design pattern

- **Strategy**: `ISteeringBehavior` và `INeighborSearch` cho phép thay thế thuật toán (kể cả hoán đổi `BruteForce`/`SpatialHash` khi đang chạy).
- **Observer**: `SimulationEngine` gửi snapshot tới năm quan sát viên: `CsvTelemetryLogger`, `CanvasRenderer`, `PopulationChartObserver`, `WorkbenchInspector` và `CatchTracker`.
- **Factory Method**: `AutonomousAgent.Reproduce` ủy quyền tạo tác tử con cho `CreateOffspring`, do `Boid` và `Predator` ghi đè (`NeighborSearchFactory.Create` là Simple Factory chọn chiến lược tìm lân cận).

## Preset

| Tệp | Nội dung |
| --- | --- |
| `01_reference.json` | Nghiệm chuẩn Block + Blinker, không có cá thể |
| `02_typical.json` | 80 con mồi + 4 kẻ săn mồi |
| `03_stress.json` | 1200 con mồi + 30 kẻ săn mồi, lưới 200×200 |
| `04_degenerate.json` | Không cỏ, kẻ săn mồi chiếm đa số |
| `05_empty.json` | Bể trống: không có cá, không có cỏ; dùng với bốn công cụ thả |

## Benchmark Release

Benchmark mới dùng một warm-up bị loại, 5 repetitions cho mỗi cặp `(N, method)` và 50 bước. Speedup là `mean BruteForce / mean SpatialHash`, tính trực tiếp từ `bench/benchmark.csv`.

| N tác tử | BruteForce mean ± std (ms/bước) | SpatialHash mean ± std (ms/bước) | Speedup |
| ---: | ---: | ---: | ---: |
| 102 | 0.833 ± 0.050 | 0.799 ± 0.120 | 1.04× |
| 256 | 1.883 ± 0.056 | 0.983 ± 0.009 | 1.92× |
| 512 | 5.924 ± 0.727 | 2.203 ± 0.150 | 2.69× |
| 1025 | 17.273 ± 1.631 | 4.739 ± 0.052 | 3.64× |
| 2050 | 56.050 ± 3.652 | 13.833 ± 0.158 | 4.05× |

Thông tin CPU, số lõi logic, hệ điều hành, runtime và thời điểm đo nằm trong [`bench/machine.txt`](bench/machine.txt). CSV cũ được giữ tại [`bench/benchmark_v1.csv`](bench/benchmark_v1.csv).

## Giới hạn đã biết

- SpatialHash dùng bucket theo không gian. Bộ nhớ và thời gian dựng chỉ mục tăng theo diện tích world vì số bucket tỉ lệ với `W·H`. Điều này đã được quan sát trong test với world `1e6 × 1e6`.
- Quần thể của preset 02 với Seed 42 không đảm bảo ổn định với mọi seed hoặc tham số.
- Giao diện không có test tự động trong repository.
- Bộ đếm `Đã bắt` (`CatchTracker`) không tính kẻ săn mồi chết đói đúng tick nó bắt được con mồi.
- Git history của repo bắt đầu từ 2026-12-19.

## Tài liệu và bằng chứng

- [`docs/traceability.md`](docs/traceability.md) — ma trận 20 mục checklist tới test và dòng mã.
- [`docs/fault-injection.md`](docs/fault-injection.md) — mười lỗi chèn thử và các test bắt được.
- [`docs/convergence.md`](docs/convergence.md) — kiểm chứng hội tụ bậc một của tích phân Euler nửa ẩn.
- [`docs/strategy-divergence.md`](docs/strategy-divergence.md) — kiểm chứng độ khác biệt giữa các chiến lược tìm láng giềng.
- [`docs/test-report.txt`](docs/test-report.txt) — kết quả lệnh test Release thực tế với 85/85 pass (3,1334 s, ngày 29/12/2026).
- [`docs/uml/`](docs/uml/) — sơ đồ UML nguồn PlantUML và PNG.
- [`docs/screenshots/`](docs/screenshots/) — ảnh typical, reference, stress và bể trống (`04_workbench_empty.png`) được sinh bằng screenshot mode.
- [`docs/code-review.md`](docs/code-review.md) — rà soát code thừa bằng bộ phân tích.
- [`docs/ui-stress.md`](docs/ui-stress.md) — đo tốc độ giao diện khi tải nặng.
