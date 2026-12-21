# Đo tải giao diện (21/12/2026)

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
| Stress, tốc độ ×1 | 403 | 20,4 | 47,5 / 59,4 / 97,3 | 15,4 / 20,3 / 51,9 | 1 → 1–1, 1,00 | 20,4 | 1229 → 1650 |
| Stress, tốc độ ×10 | 415 | 21,0 | 45,8 / 57,8 / 103,6 | 15,3 / 22,1 / 70,1 | 10 → 1–2, 1,09 | 22,9 | 1229 → 1660 |
| Typical, tốc độ ×10 | 629 | 31,8 | 31,3 / 35,1 / 40,0 | 14,7 / 17,0 / 19,1 | 10 → 2–10, 3,78 | 120,4 | 84 → 532 |

## Nhận xét

- Ngân sách 10 ms giới hạn công việc mô phỏng mỗi khung hình. Ở preset stress, một tick đã vượt 10 ms, nên khi yêu cầu 10 tick, khung hình chỉ chạy 1 tick (tối đa 2). `frame_work_ms` ở tốc độ ×10 gần bằng ở tốc độ ×1 (trung vị 15,3 so với 15,4 ms). Mô phỏng chậm lại (khoảng 23 tick/s thay vì 10 tick mỗi khung) nhưng giao diện không bị khóa.
- Khoảng giữa hai khung hình ở preset stress có trung vị khoảng 46–48 ms (khoảng 20 khung/s) và lớn nhất khoảng 0,1 s. Hiệu `interval_ms − frame_work_ms` (khoảng 30 ms) nằm ngoài `OnFrame`, tức là thời gian vẽ và xử lý thông điệp. Với khoảng 1200–1660 tác tử và lưới cỏ 200 × 200 ô, phần vẽ là phần tốn thời gian nhất, không phải mô phỏng.
- Ở preset typical, số tick mỗi khung thay đổi từ 2 đến 10 theo số tác tử, và khung hình giữ khoảng 32 khung/s.
- Ngân sách không giới hạn thời gian vẽ. Muốn tăng số khung hình ở preset stress cần giảm chi phí vẽ (ví dụ vẽ lưới cỏ vào bitmap đệm); bản hiện tại chưa làm.
