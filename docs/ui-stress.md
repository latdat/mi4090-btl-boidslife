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

Đo ngày 22/12/2026 trên bản chốt `4af55f5`, 20 giây mỗi lần, bỏ khung hình đầu tiên (chưa có khoảng cách tới khung trước). p95 là phân vị 95.

| Lần chạy (bản chốt) | Khung hình | Khung/s | `interval_ms` trung vị / p95 / max | `frame_work_ms` trung vị / p95 / max | Tick mỗi khung: yêu cầu → thực tế (min–max, TB) | Tick/s | Tác tử đầu → cuối |
|---|---|---|---|---|---|---|---|
| Stress, tốc độ ×1 | 533 | 27,3 | 35,6 / 42,0 / 168,7 | 17,9 / 22,9 / 63,6 | 1 → 1–1, TB 1,00 | 27,3 | 1229 → 1670 |
| Stress, tốc độ ×10 | 504 | 25,8 | 37,5 / 45,6 / 134,2 | 18,6 / 23,0 / 88,8 | 10 → 1–2, TB 1,00 | 25,8 | 1229 → 1668 |
| Typical, tốc độ ×10 | 674 | 34,5 | 28,8 / 33,0 / 68,4 | 13,3 / 16,3 / 20,3 | 10 → 2–8, TB 2,90 | 100,1 | 84 → 486 |

### So sánh với bản trước khi đổi giao diện (chạy xen kẽ ngày 22/12/2026)

Bản cũ (commit `4a9b7d8`) và bản chốt (`4af55f5`) được build và chạy xen kẽ trên cùng máy, trong cùng một phiên đo ngày 22/12/2026.

| Lần chạy | Khung/s bản cũ (`4a9b7d8`) | Khung/s bản chốt (`4af55f5`) | Trung vị `interval_ms − frame_work_ms` bản cũ (ms) | Bản chốt (ms) |
|---|---|---|---|---|
| Stress, tốc độ ×1 | 13,8 | 27,3 | 44,1 | 17,7 |
| Stress, tốc độ ×10 | 13,9 | 25,8 | 45,6 | 18,7 |
| Typical, tốc độ ×10 | 22,9 | 34,5 | 24,8 | 15,2 |

- Cặp stress ×10 được đo lại một lần. Ở lần đầu, bản cũ cho 35,2 khung/s với thời gian ngoài `OnFrame` chỉ 1,4 ms, tức cửa sổ không được vẽ, nên cả cặp bị loại (bản chốt lần đó: 25,3 khung/s).
- Chỉ có một lần đo hợp lệ cho mỗi ô. Tốc độ tuyệt đối thay đổi theo buổi đo (bản cũ ngày 21/12: 20,4 / 21,0 / 31,8 khung/s), nên chỉ so hai bản chạy xen kẽ.

## Nhận xét

- Ngân sách 10 ms vẫn giới hạn công việc mô phỏng mỗi khung hình. Ở kịch bản stress, một tick đã vượt 10 ms, nên khi yêu cầu 10 tick, khung hình chạy 1–2 tick (trung bình 1,00). `frame_work_ms` ở tốc độ ×10 gần bằng ở tốc độ ×1 (trung vị 18,6 so với 17,9 ms), đạt 25,8 tick/s (so với 27,3 tick/s ở ×1) và không khóa luồng giao diện.
- Thời gian ngoài `OnFrame` (`interval_ms − frame_work_ms`: vẽ và xử lý thông điệp) giảm mạnh trong các lần chạy xen kẽ ở kịch bản stress (từ 44,1 xuống 17,7 ms ở ×1 và từ 45,6 xuống 18,7 ms ở ×10; typical từ 24,8 xuống 15,2 ms). Lý do là nền tĩnh được đệm trong bitmap, đường lưới là nét liền không khử răng cưa, và sinh vật được vẽ bằng sprite dựng sẵn (`CreatureSprites`). Các ô cỏ vẫn được vẽ mỗi khung hình.
- Ở kịch bản stress, công việc mô phỏng và thời gian ngoài `OnFrame` hiện gần bằng nhau (trung vị khoảng 18 ms mỗi phần). `interval_ms` có trung vị 35,6 ms (×1) và 37,5 ms (×10), lớn nhất 168,7 ms (×1) và 134,2 ms (×10).
- Ở kịch bản typical tốc độ ×10, số tick mỗi khung thay đổi từ 2 đến 8 (trung bình 2,90), đạt 100,1 tick/s và 34,5 khung/s.
