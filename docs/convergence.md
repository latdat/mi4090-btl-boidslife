# Kiểm chứng hội tụ của bộ tích phân

Ca kiểm chứng dùng đúng đường chạy `World.StepSimulation` → `AutonomousAgent.Move` với một con mồi, lực hằng `F = (4, -3)`, khối lượng `m = 1.0`, vận tốc đầu `v₀ = (0, 0)` và `T = 1.024 s`. Các trọng số hành vi mặc định bằng 0, nên gia tốc là `a = F/m = (4, -3)`, trong khi `MaxAcceleration = 100` và `PreyMaxSpeed = 300`. Thế giới có kích thước `1000 × 1000`, vị trí đầu `(100, 100)`, năng lượng đầu `100` và ngưỡng sinh sản `10⁹`, vì vậy test xác nhận không clamp, không wrap và không chết ở mọi bước.

Với gia tốc hằng, cập nhật Euler nửa ẩn là `vₙ₊₁ = vₙ + a·dt` và `xₙ₊₁ = xₙ + vₙ₊₁·dt`.
Sau `N = T/dt` bước, `x_N = x₀ + v₀T + a·dt²·N(N+1)/2`.
Nghiệm giải tích là `x(T) = x₀ + v₀T + aT²/2`.
Do đó `x_N - x(T) = a·T·dt/2`, nên `e(dt) = |a|·T·dt/2` và sai số toàn cục có bậc 1.
Vận tốc cuối `v_N = v₀ + aT` được kiểm tra với sai số tuyệt đối `10⁻¹²`.

| dt (s) | Sai số đo được `e(dt)` | Sai số đóng `|a|Tdt/2` | Bậc quan sát `log₂(e(dt)/e(dt/2))` |
|---:|---:|---:|---:|
| 0.016 | 0.040960000000009704 | 0.040960000000000003 | — |
| 0.0080000000000000002 | 0.020479999999963638 | 0.020480000000000002 | 1.0000000000029032 |
| 0.0040000000000000001 | 0.010240000000007399 | 0.010240000000000001 | 0.99999999999639599 |
| 0.002 | 0.005120000000016489 | 0.0051200000000000004 | 0.99999999999639633 |

Test dùng sai số tương đối `10⁻¹⁰` khi đối chiếu với công thức đóng, bậc quan sát nằm trong `1 ± 0.05`, và yêu cầu sai số giảm đơn điệu. Bảng được lấy từ output của `ConstantForce_ConvergesFirstOrderThroughWorldStepSimulation`.

Kết quả này chỉ kiểm chứng bộ tích phân trên một trường hợp có nghiệm giải tích. Mô hình đàn và hệ sinh thái đầy đủ không có nghiệm giải tích và có tính hỗn loạn, nên tài liệu này không tuyên bố hội tụ cho toàn bộ mô hình đó.
