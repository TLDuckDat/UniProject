# Sơ đồ hoạt động và hướng dẫn demo UPM

Tài liệu này tóm tắt vòng đời một hồ sơ ĐATN và gợi ý kịch bản trình bày trong khoảng 10–15 phút. Nội dung dựa trên workflow T01–T22, giao diện hiện có và bộ dữ liệu `Seed:Demo`.

## 1. Sơ đồ hoạt động của hồ sơ ĐATN

```mermaid
flowchart TD
    A([Bắt đầu đợt ĐATN]) --> B[PĐT tạo đợt, thêm hồ sơ sinh viên]
    B --> C[PĐT chạy xét giao: kỷ luật, tiến độ đào tạo, tín chỉ]
    C --> D{Đủ điều kiện giao?}
    D -- Không --> E[KHONG_DU_DK hoặc học phần thay thế]
    E --> E1{Có đăng ký làm lại ở đợt sau?}
    E1 -- Có --> B
    E1 -- Không --> Z([Kết thúc nhánh])
    D -- Có --> F[Trưởng BM duyệt đề tài, phân công GVHD]
    F --> G[PĐT ghi nhận quyết định giao]
    G --> H[Đến ngày bắt đầu: hệ thống chuyển sang ĐANG_THUC_HIEN]
    H --> I[SV làm ĐATN, cập nhật 3 mốc tiến độ; GVHD nhận xét]
    I --> J{Đủ điều kiện nộp quyển?}
    J -- Chưa --> I
    J -- Đã nộp đúng hạn / gia hạn --> K[SV nộp quyển]
    K --> L[GVHD cho ý kiến và GVĐD đọc duyệt]
    L --> M{K1–K6 và kết luận đọc duyệt}
    M -- GVHD/GVĐD từ chối hoặc vi phạm điều kiện chính --> N[PHAI_LAM_LAI]
    N --> E1
    M -- Lỗi nhỏ, còn lượt sửa --> O[YEU_CAU_CHINH_SUA]
    O --> O1[SV nộp bản sửa, GVĐD đọc lại]
    O1 --> L
    M -- K1–K3 đạt, còn thiếu K4–K6 --> P[HOAN_BAO_VE: chờ đủ tín chỉ/GPA/TTTN]
    P --> Q{Đủ điều kiện trong học kỳ kế tiếp?}
    Q -- Có --> R[DUOC_BAO_VE]
    Q -- Hết hạn --> N
    M -- Tất cả điều kiện đạt --> R
    R --> S[Giáo vụ xếp lịch/phòng; PĐT mở phiên bảo vệ]
    S --> T[Hội đồng chấm phiếu, thư ký lập biên bản]
    T --> U{Đủ phiếu và đã chốt điểm?}
    U -- Chưa --> T
    U -- Đạt --> V[DAT]
    U -- Không đạt --> N
    V --> W[SV nộp bản cuối]
    W --> X[GVHD xác nhận bản cuối]
    X --> Y[Thư viện tiếp nhận]
    Y --> AA([HOAN_TAT])
```

**Cách đọc sơ đồ:** PĐT chịu trách nhiệm các lần xét và quyết định; sinh viên, giảng viên, giáo vụ, thư ký hội đồng và thư viện thao tác ở các bước tương ứng. Hệ thống kiểm tra quyền và điều kiện trước khi cho chuyển trạng thái, đồng thời lưu lịch sử hồ sơ. T04 là bước tự chuyển đến ngày bắt đầu đợt; các bước khác do người có quyền thực hiện hoặc workflow cập nhật sau thao tác chốt.

## 2. Các phần của hệ thống

```mermaid
flowchart LR
    U[Người dùng theo vai trò] --> FE[Web Angular]
    FE -->|HTTPS / REST, JWT| API[ASP.NET Core Web API]
    API --> APP[Tầng ứng dụng: use case, kiểm tra quyền]
    APP --> DOM[Tầng nghiệp vụ: workflow và bộ luật xét]
    APP --> INF[Tầng hạ tầng: EF Core, tệp, email, tác vụ nền]
    INF --> DB[(SQL Server)]
    INF --> JOB[Hangfire: nhắc việc và job theo lịch]
    INF --> FS[(Lưu tệp)]
    INF --> EXT[QLĐT / dịch vụ ngoài khi cấu hình]
```

Các vai trò dùng cùng hệ thống nhưng chỉ nhìn thấy chức năng và dữ liệu theo phạm vi quyền: **PĐT**, **Lãnh đạo Khoa**, **Giáo vụ**, **Trưởng Bộ môn**, **Giảng viên/GVHD/GVĐD/thành viên Hội đồng**, **Sinh viên**, **Thư viện** và **Quản trị**.

## 3. Chuẩn bị demo

Nên trình diễn bằng bộ dữ liệu tổng hợp `Seed:Demo` trong Development. Bộ `Seed:DemoCntt` có dữ liệu sinh viên thực tế nên chỉ dùng khi được phép và phù hợp mục đích buổi trình bày.

1. Khởi động SQL Server và Mailpit: `docker compose up -d` tại thư mục gốc dự án.
2. Bật `Database:SeedSampleData` và `Seed:Demo` trong cấu hình Development (hoặc biến môi trường `Seed__Demo=true`), rồi chạy API: `dotnet run --project src/Upm.Api`.
3. Chạy giao diện ở terminal khác: `cd web` rồi `npm start`.
4. Mở `http://localhost:4200`. Tài khoản bộ demo dùng chung mật khẩu `Upm@123456`. Tài khoản gợi ý: `pdt`, `gv001`, `gv002`, `gv003`, `thuvien`, `sv.6551019112`.

API mặc định ở `http://localhost:5080`; Swagger tại `/swagger`. Nếu cần kiểm tra kết nối trước buổi demo, mở trang chủ sau đăng nhập và kiểm tra trạng thái API.

## 4. Kịch bản trình bày 10–15 phút

| Thời gian | Vai trò và màn hình | Nội dung trình bày |
|---|---|---|
| 1 phút | Mở đầu | Nêu mục tiêu: quản lý hồ sơ ĐATN xuyên suốt nhiều đơn vị, trạng thái và lịch sử xử lý tập trung. |
| 3 phút | **PĐT** → `/dot-datn` → đợt demo | Mở danh sách sinh viên, chỉ ra hồ sơ ở nhiều trạng thái. Giải thích xét giao và vì sao có hồ sơ đủ điều kiện, chưa đủ điều kiện hoặc chờ xét. |
| 2 phút | **PĐT** → Quyết định / Liêm chính | Mở quyết định nháp `DEMO-NHAP-HCM-01`; mở hồ sơ liêm chính của SV `6551019117` để cho thấy việc xử lý có dấu vết và phiên bản tài liệu. |
| 2 phút | **Sinh viên** `sv.6551019104` → `/ho-so` | Mở kết quả xét giao và **Xem dòng thời gian**. Giải thích hồ sơ ghi lại các lần chuyển trạng thái và hoạt động liên quan. |
| 3 phút | **Sinh viên** `sv.6551019112` → `/quyen`, sau đó **GVHD** `gv002` → `/quyen` | Sinh viên nộp PDF bản cuối; đổi vai sang GVHD, mở tab **Hướng dẫn & đọc duyệt** và xác nhận bản cuối. Đây là một tương tác trực tiếp, nên dùng PDF mẫu nhỏ. |
| 1 phút | **Thư viện** `thuvien` → `/thu-vien` | Tiếp nhận bản cuối vừa được GVHD xác nhận. Chỉ ra hồ sơ rời hàng đợi sau khi hoàn tất. |
| 1–2 phút | Kết luận | Tóm tắt chuỗi: xét điều kiện → giao đề tài → thực hiện → xét bảo vệ → hội đồng chấm → bản cuối → thư viện. Nêu các nhánh xử lý như hoãn bảo vệ, yêu cầu sửa và làm lại. |

Đổi vai nhanh bằng nút **Đổi vai** trên thanh đầu trang hoặc `Ctrl+K` khi đăng nhập `admin`. Nếu muốn đăng nhập riêng, dùng các tài khoản gợi ý ở mục chuẩn bị demo. Khi đổi vai, giao diện áp dụng quyền của vai trò đang chọn.

### Các màn hình bổ sung nếu còn thời gian

- **Giáo vụ** `giaovu.ct`: `/dot-datn` → đợt demo → **Xếp lịch bảo vệ**.
- **Lãnh đạo Khoa** `ldk.ct`: `/hoi-dong` để xem hoặc đề xuất hội đồng.
- **Thành viên Hội đồng** `gv003`: `/hoi-dong` để xem hội đồng, phiếu và biên bản mẫu.
- **GVĐD**: `/quyen` để xem quyển cần đọc duyệt; hồ sơ `6551019117` đang có cả luồng liêm chính.
- **Sinh viên** `sv.6551019107` hoặc `sv.6551019108`: minh họa nhánh hoãn bảo vệ; `sv.6551019109`: nhánh phải làm lại.

## 5. Lời dẫn mẫu

> “UPM quản lý một hồ sơ ĐATN từ lúc xét điều kiện giao đến khi thư viện nhận bản cuối. Mỗi bước do đúng vai trò xử lý; hệ thống kiểm tra quy tắc nghiệp vụ, giới hạn quyền truy cập và ghi lịch sử. Ở đây em sẽ minh họa một hồ sơ tổng quan, xem lịch sử của sinh viên, rồi thực hiện bước nộp và xác nhận bản cuối.”

## 6. Ghi chú khi demo

- Bộ `Seed:Demo` cần dữ liệu mẫu (`Database:SeedSampleData=true`) và chỉ dành cho Development. Các trạng thái được seed để minh họa nhiều nhánh, vì vậy không phải mọi sinh viên đều đi tiếp từ cùng một bước.
- Bước nộp bản cuối làm thay đổi dữ liệu demo. Để có thể trình bày lại từ trạng thái ban đầu, khởi tạo lại CSDL Development theo hướng dẫn trong [DEMO.md](DEMO.md); chỉ làm việc này trên CSDL demo.
- Đơn tiến độ xin dừng/gia hạn có dữ liệu minh họa nhưng hiện chưa có giao diện duyệt hoàn chỉnh. Không đưa phần này vào thao tác demo trực tiếp.
- Hướng dẫn chi tiết theo vai trò: [HUONG-DAN-SU-DUNG.md](HUONG-DAN-SU-DUNG.md). Bộ CNTT: [DEMO-CNTT.md](DEMO-CNTT.md).
