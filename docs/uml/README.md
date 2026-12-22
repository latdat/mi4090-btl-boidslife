# Sơ đồ UML

- `eco_layers.puml` + `eco_layers.png` → mô hình hệ sinh thái ba tầng và dòng năng lượng → Hình 2.1.
- `usecase.puml` + `usecase.png` → sơ đồ Use Case của Workbench (UC-01 đến UC-08) → Hình 3.1.
- `class.puml` + `class.png` → sơ đồ lớp tổng quan → Hình 4.1.
- `class_model_core.puml` + `class_model_core.png` → lớp chi tiết Core.Model phần A → Hình 4.2.
- `class_model_core_b.puml` + `class_model_core_b.png` → lớp chi tiết Core.Model phần B → Hình 4.3.
- `class_agents.puml` + `class_agents.png` → lớp tác tử và các Strategy lái → Hình 4.4.
- `class_solver_config.puml` + `class_solver_config.png` → lớp Core.Solver và Core.Config → Hình 4.5.
- `class_app.puml` + `class_app.png` → lớp BoidsLife.App phần điều khiển và bố cục (Workbench) → Hình 4.6.
- `class_app_b.puml` + `class_app_b.png` → lớp BoidsLife.App phần hiển thị và Observer → Hình 4.7.
- `package.puml` + `package.png` → gói và phụ thuộc giữa các dự án → Hình 4.8.
- `sequence_tick.puml` + `sequence_tick.png` → tuần tự một khung hình từ UI timer tới Observer → Hình 4.9.
- `activity_frame.puml` + `activity_frame.png` → hoạt động một khung hình với ngân sách thời gian → Hình 4.10.
- `activity_tick.puml` + `activity_tick.png` → hoạt động một tick của `World.StepSimulation` → Hình 4.11.
- `state_agent.puml` + `state_agent.png` → trạng thái vòng đời tác tử → Hình 4.12.
- `config_flow.puml` + `config_flow.png` → luồng JSON → Scenario → WorldFactory → World → Hình 6.2.

Kết xuất PNG bằng `java -jar plantuml.jar -charset UTF-8 -tpng *.puml`. Các tệp nguồn dùng PlantUML với `!pragma layout smetana`.
