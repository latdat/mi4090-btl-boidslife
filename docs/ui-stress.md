# Đo tải giao diện (22/12/2026)

## Cách đo

Ứng dụng có chế độ `--stress-log`. Chế độ này mở Workbench thật, đặt thanh tốc độ, bấm Play, chạy trong số giây cho trước rồi tự đóng. Mỗi lần timer UI gọi khung hình, ứng dụng ghi một dòng CSV (`WorkbenchForm.OnTimerTick`):

| Cột | Ý nghĩa |
|---|---|
| `interval_ms` | Thời gian giữa hai lần timer gọi. Gồm cả `OnFrame`, vẽ canvas, vẽ biểu đồ và xử lý thông điệp Windows. Timer đặt 16 ms. |
| `frame_work_ms` | Thời gian chạy `OnFrame`: `AdvanceWithinBudget` (ngân sách 10 ms) và cập nhật nhãn trạng thái. Không gồm vẽ. |
| `requested_ticks` | Giá trị thanh tốc độ (số tick yêu cầu mỗi khung hình). |
| `completed_ticks` | Số tick thực sự chạy trong khung hình. |
| `agents` | Số tác tử sau khung hình. |

Lệnh (bản Release, chạy trong thư mục gốc repo):

```powershell
dotnet build BoidsLife.sln -c Release
src/BoidsLife.App/bin/Release/net10.0-windows/BoidsLife.exe --stress-log docs/ui-stress/stress_speed1.csv --preset 03_stress.json --speed 1 --seconds 20
src/BoidsLife.App/bin/Release/net10.0-windows/BoidsLife.exe --stress-log docs/ui-stress/stress_speed10.csv --preset 03_stress.json --speed 10 --seconds 20
src/BoidsLife.App/bin/Release/net10.0-windows/BoidsLife.exe --stress-log docs/ui-stress/typical_speed10.csv --preset 02_typical.json --speed 10 --seconds 20
```

Máy đo: như `bench/machine.txt` (AMD Ryzen 9 7945HX, Windows 11, .NET 10.0.12).

## Kết quả

Số liệu tính từ ba tệp CSV trong `docs/ui-stress/`, bỏ khung hình đầu tiên (chưa có khoảng cách tới khung trước). p95 là phân vị 95.

| Lần chạy | Khung hình | Khung/s | `interval_ms` trung vị / p95 / max | `frame_work_ms` trung vị / p95 / max | Tick mỗi khung: yêu cầu → thực tế (min–max, TB) | Tick/s | Tác tử đầu → cuối |
|---|---|---|---|---|---|---|---|
| Stress, tốc độ ×1 | 460 | 23,4 | 39,7 / 53,6 / 151,6 | 21,3 / 28,9 / 100,2 | 1 → 1–1, 1,00 | 23,4 | 1229 → 1662 |
| Stress, tốc độ ×10 | 489 | 24,9 | 38,6 / 51,2 / 118,7 | 21,0 / 26,1 / 69,0 | 10 → 1–2, 1,01 | 25,2 | 1229 → 1667 |
| Typical, tốc độ ×10 | 596 | 30,3 | 33,2 / 39,8 / 62,7 | 19,0 / 22,2 / 27,2 | 10 → 2–10, 3,33 | 100,9 | 84 → 489 |

### So sánh với bản trước khi đổi giao diện (chạy xen kẽ ngày 22/12/2026)

Bản trước (commit `4a9b7d8`) được build và chạy xen kẽ với bản mới trên cùng máy, trong cùng một phiên đo.

| Lần chạy | Khung/s bản cũ (`4a9b7d8`) | Khung/s bản mới | Trung vị `interval_ms − frame_work_ms` bản cũ (ms) | Trung vị `interval_ms − frame_work_ms` bản mới (ms) |
|---|---|---|---|---|
| Stress, tốc độ ×1 | 16,3 | 23,4 | 37,0 | 18,6 |
| Stress, tốc độ ×10 | 16,6 | 24,9 | 36,5 | 17,9 |
| Typical, tốc độ ×10 | 24,7 | 30,3 | 22,8 | 14,6 |

Ngày 22/12 máy chạy chậm hơn ngày 21/12 (bản cũ cho 20,4 / 21,0 / 31,8 khung/s ngày 21/12 và 16,3 / 16,6 / 24,7 khung/s ngày 22/12; chưa tìm hiểu nguyên nhân), nên chỉ các lần chạy xen kẽ mới so sánh được.

## Nhận xét

- Ngân sách 10 ms vẫn giới hạn công việc mô phỏng mỗi khung hình. Ở preset stress, một tick đã vượt 10 ms, nên khi yêu cầu 10 tick, khung hình chỉ chạy 1 tick (tối đa 2; trung bình 1,01). `frame_work_ms` ở tốc độ ×10 gần bằng ở tốc độ ×1 (trung vị 21,0 so với 21,3 ms), đạt 25,2 tick/s và không khóa luồng giao diện.
- Thời gian ngoài `OnFrame` (`interval_ms − frame_work_ms`: vẽ và xử lý thông điệp) giảm khoảng một nửa trong các lần chạy xen kẽ ở preset stress (từ 37,0 xuống 18,6 ms ở ×1 và từ 36,5 xuống 17,9 ms ở ×10; typical từ 22,8 xuống 14,6 ms). Lý do là nền tĩnh được đệm trong bitmap, đường lưới là nét liền không khử răng cưa, và sinh vật được vẽ bằng sprite dựng sẵn (`CreatureSprites`). Các ô cỏ vẫn được vẽ mỗi khung hình.
- Ở preset stress, công việc mô phỏng và thời gian ngoài `OnFrame` hiện gần bằng nhau (khoảng 21 ms và 18 ms). `interval_ms` có trung vị 39,7 ms (×1) và 38,6 ms (×10), lớn nhất 151,6 ms (×1) và 118,7 ms (×10).
- Ở preset typical tốc độ ×10, số tick mỗi khung thay đổi từ 2 đến 10 (trung bình 3,33), đạt 100,9 tick/s và 30,3 khung/s.
