# Phần mềm Quản lý Đề tài NCKH của Học viên, Sinh viên (Học viện KTQS)

Mã nguồn triển khai trực tiếp từ hồ sơ Phân tích & Thiết kế Hệ thống Thông tin (`Nhom13.docx`), tuân thủ nguyên tắc **code đơn giản, chính xác, dễ đọc, bám sát giả mã và tên trường CSDL**.

## 1. Kiến trúc & Công nghệ
- **CSDL (`database/`):** SQL Server (`(localdb)\MSSQLLocalDB`, CSDL `QL_DeTai_NCKH`) gồm đúng **45 bảng** (`36` bảng nghiệp vụ Phần III + `9` bảng bảo mật, kiểm soát mục `4.4.1`), trigger bất biến trên `NhatKy` và dữ liệu mẫu Học viện năm học `2024-2025`, `2025-2026`.
- **Backend (`backend/`):** ASP.NET Core 8 Web API (`C#`, `Microsoft.Data.SqlClient` + `Dapper`, `JWT Bearer`), chia đúng **8 module `M1`–`M8`** + dịch vụ dùng chung kiểm tra tự động quy tắc **`R1`–`R10`** đọc động từ bảng `NamHoc` và kết xuất chuẩn thể thức **16 mẫu biểu, quyết định, báo cáo hành chính**.
- **Frontend (`frontend/`):** React 18 + TypeScript + Vite + Tailwind CSS, hỗ trợ đầy đủ **10 vai trò người dùng** và **4 màn hình trọng tâm mục `4.7`** (`Hình 4.4` – `Hình 4.7`).

## 2. Cách khởi chạy nhanh

```powershell
powershell -ExecutionPolicy Bypass -File ".\start-dev.ps1"
```

- **Giao diện Web:** http://localhost:5173
- **Swagger API:** http://localhost:5180/swagger

## 3. Danh sách 12 tài khoản khởi tạo trong CSDL (Mật khẩu chung: `123456`)

Giao diện đăng nhập chỉ nhận tên đăng nhập và mật khẩu thực tế (không hiển thị danh sách tài khoản mẫu công khai). Khi kiểm thử hoặc bảo vệ đồ án, tra cứu tài khoản theo bảng dưới đây:

| Vai | Tài khoản | Họ tên & Đơn vị | Nghiệp vụ tiêu biểu để kiểm thử |
| :--- | :--- | :--- | :--- |
| `HV` | `hv.nam` | Nguyễn Hoàng Nam · Lớp CNTT59C | **Hình 4.5:** Đăng ký đề tài 3 bước (thêm `20210089` điểm `6,2` để thấy cảnh báo `R1`) |
| `HV` | `hv.tru` | Đinh Công Trứ · Lớp Vũ khí 59A | Chủ trì đề tài mức độ `Mật` (`25.K11.03`), được phép xem toàn văn đề tài nhóm mình |
| `CB` | `cb.minh` | Nguyễn Văn Minh · Viện CNTT & TT | Đề xuất đề tài, xác nhận trực tuyến tiến độ & báo cáo tổng kết đề tài mình hướng dẫn |
| `CB` | `cb.tuan` | Trần Quốc Tuấn · Viện CNTT & TT | Cán bộ hướng dẫn đề tài `25.V4.02`, kiểm chứng phân tách quyền giữa các giảng viên |
| `TD` | `td.td1` | Lý Hải Nam · Tiểu đoàn 1 | Xác nhận tiêu chuẩn học viên, rà soát kỷ luật học viên thuộc các lớp Tiểu đoàn 1 |
| `TK` | `tk.v4` | Đỗ Văn Thắng · Viện CNTT & TT | Xét chọn danh mục khoa, nhận phiếu ĐK, lập QĐ cộng điểm trong phạm vi Viện V4 |
| `TB` | `tb.tb05` | Phạm Đức Anh · Thư ký Tiểu ban 05 | **Hình 4.4:** Nhập điểm nghiệm thu `25.K11.03` (thử nhập `TC2 = 22` để thấy cảnh báo `R7`) |
| `QL` | `ql.khqs` | Trịnh Xuân Bách · Ban Quản lý KHQS | **Hình 4.6:** Bảng theo dõi tiến độ (drill-down), cấp mã `R5`, đối chiếu khen thưởng `R9`, khóa/mở khóa `MocChot` |
| `LD` | `ld.hv` | Phan Văn Hùng · Thủ trưởng Học viện | Xem 3 báo cáo tổng hợp năm học, bảng tiến độ toàn Học viện, nhật ký truy cập |
| `DT` | `dt.daotao` | Lương Minh Đức · Phòng Đào tạo | Xem Quyết định cộng điểm học phần đã được Phòng KHQS xác nhận |
| `QTDL` | `admin.data` | Nguyễn Văn Minh · Quản trị dữ liệu | **Hình 4.7:** Quản lý danh mục Cán bộ (khóa nút Xóa khi có liên kết), chỉnh 15 tham số `NamHoc`, sao lưu |
| `QTND` | `admin.user` | Trịnh Xuân Bách · Quản trị người dùng | Quản lý tài khoản cá nhân, gán vai trò & phạm vi đơn vị, xem `NhatKy` |

## 4. Chạy Kim tự tháp Kiểm thử & 6 Kỹ thuật Kiểm thử Thế hệ Mới

Chạy trọn vẹn 4 tầng Kim tự tháp chuẩn (**Static Check → Unit Test → DB/Rule Integration Test → In-Memory HTTP API Test → Playwright E2E Browser Test**):

```powershell
powershell -ExecutionPolicy Bypass -File ".\run-tests.ps1"
```

Chạy nhanh từ Tầng 0 đến Tầng 3 (bỏ qua mở trình duyệt E2E):

```powershell
powershell -ExecutionPolicy Bypass -File ".\run-tests.ps1" -Quick
```

Chạy đầy đủ **6 kỹ thuật kiểm thử thế hệ mới + Kiểm định 100% 16 mẫu biểu hành chính** (**Property-Based Fuzzing `FsCheck`/`fast-check` → Mutation Testing `Stryker` → Visual Regression `6` ảnh chuẩn → Chaos UI → Accessibility WCAG AA & `CLS` → 16 Mẫu biểu A4 Dọc/Ngang → Quay `Video Test` `.webm` + `Trace`**):

```powershell
powershell -ExecutionPolicy Bypass -File ".\run-tests.ps1" -Advanced
```
