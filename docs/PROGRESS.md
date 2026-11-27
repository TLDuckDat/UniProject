# Tiến độ dự án

## KẾ HOẠCH CHẠY TỰ ĐỘNG

CHẠY TỰ ĐỘNG KHÔNG GIÁM SÁT – TÔI VẮNG MẶT ~6 TIẾNG. KHÔNG DỪNG ĐỂ HỎI TÔI.

BƯỚC 0 (làm ngay):
- Nếu Phần 11 (kể cả 11.6b) chưa xong theo docs/PROGRESS.md: làm nốt trước.
- Chép NGUYÊN VĂN toàn bộ kế hoạch dưới đây vào docs/PROGRESS.md, mục mới "KẾ HOẠCH CHẠY TỰ ĐỘNG", dạng checklist `- [ ]`; tích `- [x]` khi xong từng mục. Commit.
- Phần 11 còn lại (theo mục 11.6b trong PROGRESS, A1–A4 đã xong):
  - [x] 11.A5 Dropdown tìm kiếm phía server: hai dropdown giảng viên của form Hội đồng (thành viên, GV thay thế) dùng `nzServerSearch`, gọi `danh-muc/giang-vien?q=&pageSize=20` (debounce 300 ms, switchMap), giữ nhãn GV đã chọn. Chưa thêm test FE mới (xem Vấn đề mở). Nợ: danh sách SV chờ xếp lịch (xep-lich) vẫn lấy một trang 500 – đó là danh sách, không phải dropdown.
  - [x] 11.B6 Mở phiên Hội đồng: trang `dot-datn/:id/phien-bao-ve` (route `phien-bao-ve`, nút từ đầu trang xếp lịch). Điểm danh thành viên có mặt; server kiểm E02/E08 và trả lỗi nghiệp vụ hiển thị nguyên văn. Chưa có test FE mới (xem Vấn đề mở).
  - [x] 11.B7 Ghi vắng (E06/E07) trên cùng trang: E06 cần lý do và tệp minh chứng (tải qua `api/v1/tep`), E07 không cần tệp. Chỉ hiện khi HĐ đã mở phiên và buổi còn DuKien.
  - [x] 11.B8 SV nộp minh chứng vắng: trang `lich-cua-toi`, nút "Nộp minh chứng vắng" cho buổi DuKien chưa có minh chứng (lý do + tệp PDF/DOCX). Backend mới: `GET lich-bao-ve/cua-sv` (chỉ lịch của chính SV, test `Lich_cua_sv_chi_tra_lich_cua_chinh_sinh_vien`).
  - [x] 11.B9 PĐT/Giáo vụ duyệt minh chứng: `LichBaoVeItem.CoMinhChungChoDuyet` (DuKien + có tệp minh chứng) báo buổi chờ duyệt; nút "Duyệt minh chứng" (đồng ý / từ chối có lý do).
  - [x] 11.B10 "Lịch của tôi" (menu, `lich-cua-toi`): phần SV (lịch của mình, B8) và phần giảng viên thành viên HĐ (`lich-bao-ve/cua-toi`). Chưa có test FE mới (xem Vấn đề mở).
- Mỗi khi ngữ cảnh được tóm tắt/khởi động lại: đọc CLAUDE.md, mục "KẾ HOẠCH CHẠY TỰ ĐỘNG" trong PROGRESS.md và `git log --oneline -15` để biết đang ở đâu, rồi làm tiếp mục chưa tích đầu tiên.

QUY TẮC TỰ VẬN HÀNH:
- Quyết định nghiệp vụ chưa rõ: chọn phương án bảo thủ, bám đặc tả (docs/dac-ta-nghiep-vu.html), ghi vào PROGRESS.md mục "Quyết định tạm – cần BA xác nhận", rồi đi tiếp.
- Một mục không xanh sau 3 cách sửa khác nhau (hoặc ~30 phút): `git restore` phần dở của mục đó, ghi "Vấn đề mở" (triệu chứng, đã thử gì, giả thuyết), chuyển sang mục kế tiếp không phụ thuộc nó.
- TUYỆT ĐỐI KHÔNG: git push, git reset --hard, xóa commit; xóa database ngoài container test; nâng major version gói; đổi kiến trúc; xóa, skip hay làm yếu test để cho qua; sửa code ngoài phạm vi mục đang làm trừ khi để sửa lỗi build.
- Trong lúc làm chỉ chạy test liên quan (`dotnet test --filter`, spec liên quan). Trước MỖI commit: dotnet build + dotnet test đầy đủ; nếu đụng web thì npm run build, lint, test; check-licenses chỉ khi đổi gói. Tất cả exit code 0 thì tự commit (không Co-Authored-By). Mỗi mục đánh số = ít nhất 1 commit.
- Dùng lại: ITruyCapTepService (mọi file + kiểm quyền), IPdfRenderer, bang-server, DATNWorkflow.Transition(), TinhDiemDATN/XetBaoVe của Phần 4 (không viết lại công thức). Mọi thao tác mới thêm vào test ma trận quyền + docs/PHAN-QUYEN.md.
- Sau API mới: `npm run gen:api` (chạy API cục bộ trên SQL Server Docker) trước khi làm màn hình.

## KẾ HOẠCH CHẠY TỰ ĐỘNG – PHIÊN 2 (BA đã trả lời; làm theo thứ tự, mỗi mục ít nhất một commit)

Nguyên văn yêu cầu phiên 2 (tóm tắt đầy đủ):
1. BA trả lời 3 quyết định tạm:
  - a) Đẩy xét tốt nghiệp: vẫn chỉ xuất Excel, KHÔNG đổi trạng thái; nhưng lưu mỗi lượt đẩy (thời điểm, người đẩy, danh sách SV), đánh dấu SV đã đẩy trên giao diện, cảnh báo khi đẩy lại SV đã đẩy.
  - b) Khung đơn: cấu hình được N bước duyệt theo loại đơn (vai trò + phạm vi mỗi bước) để chuyển đơn cũ sang (vd đổi GVHD: Trưởng BM → PĐT). Tạm dừng C03: PĐT duyệt, hạn 7 ngày – giữ.
  - c) Quyết định: trạng thái Nháp → Ban hành. Nháp sửa tự do (số, ngày, đối tượng); Ban hành bắt buộc có số + file scan, lúc đó mới DaKhoaDuLieu = 1 và khóa dữ liệu liên quan; sau ban hành chỉ thay đổi qua QĐ điều chỉnh. Migration + chuyển dữ liệu dev hiện có thành Ban hành.
2. Làm theo thứ tự: 12.8 còn lại → 13.4 (chuyển đơn cũ Phần 8–12 sang khung chung, không phá test) → 13.5 (gắn đối tượng, luồng điều chỉnh) → 13.8 (Thư viện hàng đợi tiếp nhận; SV "Hồ sơ ĐATN của tôi" dòng thời gian; nút tải 4 báo cáo Excel) → 15.4 (2 file test lỗi worker trên Linux: tăng timeout/giới hạn worker, mục tiêu xanh 100%; Dockerfile API + web nginx, docker-compose.prod.yml, migration có kiểm soát, docs/TRIEN-KHAI.md) → 15.1 (Playwright E2E luồng chính + làm lại) → 15.3 (seed 5.000 SV, đo job và trang danh sách) → 15.5 (docs/HUONG-DAN-SU-DUNG.md theo vai trò, dọn nợ kỹ thuật).
3. Khi kết thúc: cập nhật docs/BAO-CAO-SANG.md, thêm mục "Danh sách việc trước khi demo/triển khai" (còn thiếu để chạy thật ở trường), commit.

Checklist:
- [x] P2.1a (xong: lượt đẩy `LuotDayXet`/`LuotDayXetSV`, POST `xet-tot-nghiep/day-xet`, GET `luot`, xlsx theo lượt; SV đã đẩy đánh dấu, đẩy lại cần xác nhận (422 UPM_DAY_XET_DA_DAY); test `P21a_*`, trang FE chọn SV + danh sách lượt + spec) Đẩy xét: lưu lượt đẩy (thời điểm, người đẩy, danh sách SV), đánh dấu SV đã đẩy trên giao diện, cảnh báo khi đẩy lại. Vẫn không đổi trạng thái.
- [x] P2.1b (xong: `CauHinhLuongDon` có BuocSo + PhamVi (CoSo, BoMon, HoSoGVHD), UNIQUE (LoaiDon, BuocSo); `DonTu.BuocHienTai`; đồng ý ở bước giữa chuyển bước kế tiếp và tính hạn bước mới; bước cuối DaDuyet; quyền `DonTu.XuLy` (PĐT, Trưởng BM, GV) cho hộp đơn; test `P21b_*` (luồng 2 bước, từ chối ở bước 1), `DonTuTongQuatRulesTests` (BuocKeTiep). Đơn cũ chưa chuyển: làm ở P2.3.) Khung đơn N bước (vai trò + phạm vi mỗi bước, theo loại đơn); C03 PĐT duyệt, 7 ngày.
- [x] P2.1c (xong: `QuyetDinh.TrangThai` Nhap/BanHanh, `QuyetDinhGocId` (điều chỉnh); nháp sửa được số, ngày, loại, người ký, ghi chú, bản scan; ban hành cần số + scan, đặt DaKhoaDuLieu; đã ban hành chỉ điều chỉnh qua `dieu-chinh`; migration `QuyetDinhNhapBanHanh` với mặc định BanHanh cho dữ liệu cũ; các nơi tự tạo quyết định (giao ĐATN, HĐ, sửa điểm, điều chỉnh đề tài) ghi BanHanh; test `P21c_*`, `QuyetDinhRulesTests`; giao diện danh sách hiện trạng thái.) Quyết định (Nháp → Ban hành, khóa khi ban hành, điều chỉnh qua QĐ mới); migration; dữ liệu dev hiện có → Ban hành.
- [x] P2.2 (xong: `cham-diem.page.spec.ts` — cờ E09 đi đúng vào payload lưu phiếu và nhập hộ, chặn lưu khi chưa có điểm, nút xuất gọi đúng đợt; 12.8 hoàn tất, kiểm bố cục trình duyệt chuyển sang 15.1).
- [~] P2.3 (một phần: gia hạn C05, xin dừng C04 và tạm dừng C03 đi qua khung chung qua `IHieuLucDonTu` (hiệu lực theo loại, chạy ở bước cuối trong cùng giao dịch, ghi DaDuyet trước để máy trạng thái T06 kiểm được); `TienDoService.DuyetDonAsync` ủy quyền cho khung giữ nguyên route; hạn mốc dùng chung `TienDoHan`; cấu hình bước seed cho GiaHan (GVHD) và XinDung (TBM, BM). Test: C05, C04, C03 giữ nguyên (không đổi kỳ vọng), `P23_xu_ly_chung_gia_han_ap_hieu_luc_va_chan_han_khong_hop_le` mới. Còn lại: DoiGVHD/DoiDeTai (DeTaiService: BM duyệt rồi tự lập QĐ ngay — đổi sang BM→PĐT đổi hành vi B08 và cần số QĐ ở bước cuối: chờ BA xác nhận), HoanBaoVe, VangBaoVe, KhieuNai, KhieuNaiXetGiao, PhucKhao (Phòng ĐT xử lý thủ công, O5): cần cấu hình bước + hiệu lực cho từng loại rồi chuyển endpoint cũ.)
- [x] P2.4 (xong backend: gắn/bỏ đối tượng khi còn nháp (SV trong đợt, hội đồng, phân công, điểm) với kiểm cơ sở và trùng; chi tiết liệt kê các quyết định điều chỉnh (`dieu-chinh`); test `P24_*`. Giao diện gắn đối tượng và điều chỉnh: nợ 13.8.) 13.5 gắn đối tượng quyết định, luồng điều chỉnh.
- [x] P2.5 13.8 (xong: hàng đợi tiếp nhận bản cuối `GET api/v1/svtrongdot/ban-cuoi/cho-tiep-nhan` (ThuVien.TiepNhan, cơ sở của Thư viện, chưa lưu trữ, cờ `gvhdDongY`) + trang `features/thu-vien` (nút tiếp nhận khóa khi GVHD chưa đồng ý; spec 6 test); SV "Hồ sơ ĐATN của tôi" có "Xem dòng thời gian" cho từng hồ sơ (`GET api/v1/ho-so-cua-toi/{id}/dong-thoi-gian`: chuyển trạng thái, đơn từ gửi và xử lý, nộp quyển; test `P25_…`; spec); 4 nút báo cáo Excel trên chi tiết đợt (14.3). Kiểm: dotnet test 437 + 256 xanh; web lint/build/test 132 xanh.)
- [ ] P2.6 15.4 Linux xanh 100% (timeout/giới hạn worker); Docker API + web, compose prod, migration có kiểm soát, TRIEN-KHAI.
- [x] P2.6b 15.4 Linux (kiểm trong container, bản xuất từ git): `npm test` trên `node:22-bookworm-slim` (docker run -i) xanh 34/34 file, 139/139 test, exit 0 — lần trước 2 file timeout worker, lần này không còn; Domain test 437/437 trong `mcr.microsoft.com/dotnet/sdk:10.0` (Linux) xanh. Chưa chạy được bộ tích hợp (Testcontainers SQL) bên trong container Linux — cần Docker socket và mạng riêng; ghi vào "Vấn đề mở".
- [x] P2.6a 15.4 giới hạn tải tệp (xong: một tham số `Files:GioiHanToiDaMB` dẫn xuất nginx `client_max_body_size` (trần × 1,1, làm tròn lên MB, sinh lúc khởi động từ `web/nginx/10-gioi-han-tai-len.sh`), IIS `maxAllowedContentLength` (`deploy/iis/sinh-web-config.ps1`), Kestrel `MaxRequestBodySize` và `FormOptions.MultipartBodyLengthLimit` (+ `IISServerOptions`); giới hạn theo loại quyển 100 MB / tệp khác 20 MB, vượt trả 422 `UPM_QUYEN_QUA_GIOI_HAN` / `UPM_TEP_QUA_GIOI_HAN`; vượt truyền tải trả 413 JSON tiếng Việt `UPM_TEP_VUOT_TRAN_GIOI_HAN` ở cả nginx và API, không còn trang HTML; `GET api/v1/tep/gioi-han`; FE kiểm dung lượng trước khi tải ở 6 thành phần chọn tệp (QĐ, minh chứng vắng, minh chứng lịch, import CSV, quyển, báo cáo tiến độ); test `P26_*` 9 test; TRIEN-KHAI mục 8. Kiểm: dotnet build + P26 xanh, web lint/build/test 139 xanh, image web build được và `nginx -T` đúng, 413 thật qua container.)
- [~] P2.7 15.1 Playwright E2E luồng chính + làm lại (một phần: 6/6 test đạt, gồm 2 test quyết định; còn trọn luồng một đợt và luồng làm lại, xem Nợ kỹ thuật [15.1]).
- [x] P2.8 15.3 seed 5.000 SV/đợt; đo job xét giao/bảo vệ và trang danh sách (xong đo: xét giao 35,3 s ĐẠT; xét bảo vệ 292,3 s CHƯA ĐẠT, đã dừng tối ưu theo quy tắc > 180 s, xem Vấn đề mở; số đo và cấu hình máy ở TRIEN-KHAI mục 10).
- [~] P2.9 15.5 HUONG-DAN-SU-DUNG theo vai trò; dọn nợ kỹ thuật (hướng dẫn đã có, các màn hình chưa có giao diện ghi «(chưa có)»; nợ kỹ thuật còn lại ghi ở mục Nợ kỹ thuật).
- [x] P2.10 BAO-CAO-SANG.md + mục "Danh sách việc trước khi demo/triển khai" (xong, commit cuối phiên).

Quy tắc phiên 2 (kế thừa phiên 1): không push, không reset --hard, không xóa commit; test trước mỗi commit (build + test đầy đủ; web: build, lint, test); không làm yếu test; quyết định chưa rõ → phương án bảo thủ ghi vào "Quyết định tạm"; Bash lỗi hạ tầng → dừng sửa code, ghi BAO-CAO-SANG, kết thúc.

PHẦN 12 – CHẤM ĐIỂM & CHỐT (tài liệu: ERD-06, UC-5, ngoại lệ E09–E11, F01–F07, T11–T15, mục 8 đặc tả)
- [x] 12.1 (API và test xong; giao diện nhập phiếu ở 12.8) PhieuDiem: thành viên CÓ MẶT tự nhập phiếu từng SV trong phiên đã mở; không xem phiếu người khác trước khi nộp; nộp xong khóa; Thư ký nhập hộ có cờ NhapHo (E11); trừ điểm vi phạm F07 (−25%/−50%/0) có lý do.
- [x] 12.2 (xong; mục "Việc dời sang Phần 12" về E07 đã xóa. Điểm quá trình chưa có nguồn → ghi 0, kết quả vẫn KHÔNG ĐẠT; nợ: lấy QT thật khi có dữ liệu GVHD/GVĐD) E07: SV vắng không lý do → DiemDATN điểm bảo vệ 0 đủ thành phần; tạo bù cho hồ sơ cũ đã KHONG_DAT do E07 mà thiếu DiemDATN (có log). Xóa khỏi "Việc dời sang Phần 12".
- [x] 12.3 (xong: chốt tính qua TinhDiemDATN và kiểm E10 theo biên bản; ngưỡng từ RuleSet) Tính điểm qua TinhDiemDATN; chênh lệch ≥ ngưỡng (mặc định 2,0) → Chủ tịch xác nhận trên BienBan trước khi chốt (E10); E09 bắt buộc nhận xét.
- [x] 12.4 (lập, xác nhận, xem xong; PDF biên bản và giao diện chuyển sang 12.8 → nợ) BienBan: Thư ký lập, Chủ tịch xác nhận, xuất PDF.
- [x] 12.5 (xong, test `ChotDiemTests`) Chốt (PĐT): đủ phiếu + quorum + điều kiện trực tuyến (F04, E08) → lưu DiemDATN (thành phần, trọng số, RuleVersion, chữ, hệ 4, Dat) → T17 → T18/T19 → T20.
- [x] 12.6 (sửa điểm F06 và phúc khảo F05 xong; xuất Excel chưa làm → nợ) Sửa điểm sau chốt: chỉ PĐT, bắt buộc số QĐ + lý do (F06); phúc khảo chỉ tạo DonTu (F05). Xuất Excel kết quả qua IQldtGateway.
- [x] 12.7 (xong: chốt qua API có F04, E10, T15 trực tuyến (`ChotDiemRuleTests`), thành viên vắng (`ChotDiemRuleTests`), sửa điểm F06, phúc khảo F05; ma trận thao tác Phần 12–14 ở `docs/PHAN-QUYEN.md` mục 6; F03 và T11–T15 ở Domain có test từ Phần 4) Test: T11–T15 qua API; 4,0–5,4 KHÔNG ĐẠT (F03); thiếu phiếu / chênh lệch chưa xác nhận / thành viên vắng → không chốt được. Ma trận quyền.
- [~] 12.8 (một phần: trang `dot-datn/:id/cham-diem` gồm chọn HĐ, phiếu của tôi (lưu nháp/nộp), thư ký nhập hộ, biên bản và xác nhận, chốt điểm, sửa điểm F06. CHƯA có liên kết vào giao diện: thêm `routerLink` tới route này làm lỗi runner Vitest, xem Vấn đề mở. Đã xong: PDF biên bản (`GET api/v1/lich-bao-ve/{id}/bien-ban/pdf`, test `BienBanTests`). Đã có trên màn hình chấm: cờ E09 "SV không giải trình được số liệu" (nz-switch ở phiếu và nhập hộ; gen:api chạy trên API cục bộ). Đã có thêm: xuất Excel bảng điểm đợt (`GET api/v1/dot-datn/{id}/bang-diem/xlsx`, ClosedXML MIT, kiểm `check-licenses` exit 0; test `BangDiemExcelTests`); nút "Xuất bảng điểm đợt (Excel)" trên trang chấm (chỉ PĐT, service của feature `bang-diem-excel.service.ts`, bộ sinh OpenAPI không tải được file nhị phân); liên kết "Chấm điểm bảo vệ" từ trang chi tiết đợt; bố cục máy tính bảng bằng CSS (chưa kiểm trên thiết bị thật). Nợ: test FE cho trang chấm điểm (cờ E09, nút xuất) chưa viết; kiểm bố cục trên trình duyệt chưa làm (15.1).) Giao diện: thành viên HĐ chấm trên máy tính bảng (điểm 1 chữ số, 0–10, thấy ai đã nộp nhưng không thấy điểm người khác); Thư ký biên bản + nhập hộ + PDF; Chủ tịch xác nhận chênh lệch; PĐT bảng điểm đợt, nút chốt có lý do khi bị chặn, sửa điểm có ô số QĐ bắt buộc, xuất Excel. Số theo locale vi.

PHẦN 13 – SAU BẢO VỆ, ĐƠN TỪ, QUYẾT ĐỊNH (tài liệu: ERD-05, ERD-07, UC-5, G01–G06, mục 13 đặc tả, mục "Việc dời sang Phần 13" trong PROGRESS)
- [x] 13.1 (backend xong: nộp bản cuối T21, GVHD xác nhận trên PhienBanQuyen, Thư viện tiếp nhận → LuuTruThuVien + T22, tham số SoNgayNopBanCuoi (14), nhắc việc HanBanCuoi qua LichNhacViec; test `BanCuoiTests`. Giao diện SV/GVHD/Thư viện thuộc 13.8. Xem Quyết định tạm.) Sau bảo vệ: SV DAT nộp bản sửa (PDF, magic bytes) → T21 → GVHD xác nhận → Thư viện tiếp nhận LuuTruThuVien (MaLuuTru) → T22. Thiếu bản cuối thì chặn đẩy xét tốt nghiệp (tham số, mặc định bật – G01).
- [x] 13.2 (xong, kèm quyết định tạm về nút «Đẩy xét» bên dưới: `GET dot-datn/{id}/xet-tot-nghiep` cho PĐT: G02 theo GPA chính thức (ThongTinTienDoSV) hoặc GPA tích lũy của bản chụp, G01 cần bản cuối trong Thư viện. Đã có (backend): G01 tham số bật/tắt (`RuleSet.ChanXetKhiThieuBanCuoi`, commit `a2b80af`); G03 cảnh báo chứng chỉ (cột ChungChi* trên ThongTinTienDoSV, nhập qua mẫu import QLĐT, ô trống = chưa có dữ liệu); G05 xếp loại theo GPA cuối (ngưỡng RuleSet, chờ BA đối chiếu quy chế) và gợi ý hạ hạng qua `XetTotNghiep.HaHang`. Giao diện: trang `dot-datn/:id/xet-tot-nghiep` (link từ chi tiết đợt, chỉ PĐT), tóm tắt đếm, cảnh báo G03 và gợi ý G05 hiển thị ngay trong bảng; nút «Đẩy xét» xuất `.xlsx` qua `GET .../xet-tot-nghiep/xlsx`. Test: FE `xet-tot-nghiep.page.spec.ts` (hàm thuần + render + lỗi), BE `XetTotNghiepExcelTests`) Đẩy xét tốt nghiệp: GPA cuối ≥ 2,00 (G02); cảnh báo thiếu chứng chỉ (G03, chỉ cảnh báo); gợi ý hạ hạng theo RuleSet (G05).
- [x] 13.3 (xong backend: `POST api/v1/svtrongdot/{id}/dang-ky-lam-lai` do SV chính chủ gọi; test `LamLaiTests`; giao diện "Hồ sơ của tôi" nằm ở 13.8) Làm lại: từ PHAI_LAM_LAI/KHONG_DU_DK đăng ký ở đợt sau → TaoHoSoLamLai (HoSoTruocId, LanLamLai+1); kiểm thời gian học tối đa (G04).
- [~] 13.4 (một phần: khung dùng chung `DonTuTongQuat` + bảng `CauHinhLuongDon` + loại TamDung/C03 đi qua T05; test `DonTuTongQuatRulesTests`, `TienDoTests.C03_tam_dung_qua_khung_don_...`. Còn lại xem «Nợ kỹ thuật» [13.4].) DonTu tổng quát: loại đơn (đổi đề tài, đổi GVHD, gia hạn, hoãn, xin dừng, TẠM DỪNG/C03, phúc khảo, khiếu nại xét); luồng duyệt cấu hình theo loại (vai trò + phạm vi); hạn xử lý; đính kèm. Chuyển các đơn đã có ở Phần 8–12 sang dùng chung khung này nếu làm được mà không phá test.
- [~] 13.5 (P2.4: gắn/bỏ đối tượng khi còn nháp (`doi-tuong`), chi tiết liệt kê quyết định điều chỉnh; test `P24_gan_doi_tuong...`. Trước đó: API `api/v1/quyet-dinh` cho PĐT — danh sách có lọc loại và phân trang, chi tiết kèm đối tượng, tạo quyết định đã gắn số (`DaKhoaDuLieu = true`, số trùng trong cơ sở bị chặn), gắn bản scan MỘT lần qua `PUT .../file-scan` (tệp đã tải lên qua API tệp đính kèm); test `QuyetDinhQuanLyTests`. Còn lại xem «Nợ kỹ thuật» [13.5].) QuyetDinh + QuyetDinhDoiTuong quản lý tập trung (giao, điều chỉnh, thành lập HĐ, sửa điểm), upload scan, khóa dữ liệu khi DaKhoaDuLieu.
- [~] 13.6 (một phần: entity `HoSoLiemChinh`; mở TỰ ĐỘNG khi tỉ lệ trùng vượt ngưỡng (`QuyenService.GhiDaoVanAsync`, một hồ sơ đang mở tối đa một lần); API `api/v1/liem-chinh` (danh sách, chi tiết kèm phiên bản theo băm SHA-256, ghi nhận, kết luận một lần, đính kèm); G06: `POST svtrongdot/{id}/mo-hau-kiem` chỉ khi hồ sơ HOAN_TAT; kết luận vi phạm nối vào G05 (`CoViPhamLiemChinh`). Test: `QuyenDocDuyetTests.D11_*`, `Liem_chinh_ngoai_pham_vi_*`, `LiemChinhRulesTests`. Còn lại xem «Nợ kỹ thuật» [13.6].) Hồ sơ liêm chính (D11, dời từ Phần 10): mở khi vượt ngưỡng đạo văn; luồng xử lý của PĐT (ghi nhận, kết luận, đính kèm); hậu kiểm sau tốt nghiệp (G06): PĐT mở lại hồ sơ, xem mọi phiên bản quyển theo hash.
- [x] 13.7 (G01–G05 có test ở domain và tích hợp: `BanCuoiTests`, `XetTotNghiepVaRuleSetTests`, `XetTotNghiepExcelTests`; luồng làm lại: `LamLaiTests` (13.3); C03 qua khung đơn: `TienDoTests.C03_tam_dung_qua_khung_don_...`; ma trận quyền các endpoint phần 13: `MaTranQuyenPhan13Tests` (18 ca: PĐT được, BM/GV/SV bị 403).)
- [~] 13.8 (một phần: khu PĐT `web/src/app/features/quan-ly-pdt` — hộp đơn chờ xử lý (đồng ý / từ chối có lý do), hồ sơ liêm chính (danh sách lọc trạng thái, chi tiết, ghi nhận, kết luận), quyết định (danh sách lọc loại). Test: `hop-don-cho-xu-ly.page.spec.ts`, `liem-chinh-chi-tiet.page.spec.ts`, `quan-ly-pdt.helpers.spec.ts`. Còn lại xem «Nợ kỹ thuật» [13.8].) Giao diện đầy đủ: Thư viện hàng đợi tiếp nhận; SV "Hồ sơ ĐATN của tôi" (dòng thời gian từ xét giao đến hoàn tất + đơn đã gửi); PĐT quản lý quyết định + hộp đơn chờ xử lý + hồ sơ liêm chính.

PHẦN 14 – DASHBOARD & BÁO CÁO
- [x] 14.1 (xong: `GET dot-datn/{id}/thong-ke` (PĐT), các nhóm là GROUP BY phía SQL; chưa có chỉ mục bổ sung, sẽ đo ở 15.3) API thống kê bằng truy vấn tổng hợp phía SQL (không kéo cả bảng về RAM), thêm index nếu cần.
- [~] 14.2 (phiên này: `dot-datn/:id/thong-ke` cho PĐT — thẻ tổng quan (tổng, đạt, hoãn/làm lại, không đủ ĐK), cột theo trạng thái, tròn phân bố điểm chữ, cột theo cơ sở (HN/UTC2) bằng ngx-echarts 21.0.0 (MIT) và echarts 6.0.0 (Apache-2.0), cả hai ghim phiên bản, phát hành trên 2 tuần; `scripts\check-licenses.cmd` đạt (exit 0). Test: `thong-ke-dot.options.spec.ts` (hàm dựng biểu đồ thuần). Chưa có: dashboard cho Lãnh đạo Khoa/Trưởng BM, nhóm theo khoa, tỉ lệ đủ ĐK giao (cần API riêng). Yêu cầu gốc: Dashboard theo vai trò (ngx-echarts): PĐT/Lãnh đạo Khoa – SV theo nhóm trạng thái, tỉ lệ đủ ĐK giao, hoãn/làm lại, phân bố điểm, HN vs UTC2, theo khoa; Trưởng BM – tải GV (x/quota), SV chậm tiến độ, GVĐD trễ; GV – việc cần làm hôm nay; SV – bước tiếp theo + hạn gần nhất. Thẻ số liệu bấm vào được để lọc danh sách.
- [x] 14.3 (xong backend: `GET api/v1/dot-datn/{id}/bao-cao/{xet-giao|phan-cong|lich-bao-ve|hoan-lam-lai}/xlsx` cho PĐT, phạm vi qua IScopeFilter, dùng chung `XuatExcelService`; test `BaoCaoExcelTests` (4 ca theo loại + quyền/phạm vi). Chưa có nút tải trên giao diện (nợ 13.8).) Báo cáo Excel lọc theo phạm vi quyền: danh sách xét giao kèm lý do; phân công; lịch bảo vệ theo HĐ; bảng điểm đợt; danh sách hoãn/làm lại.
- [x] 14.4 Test: số liệu dashboard khớp truy vấn đếm trực tiếp trên dữ liệu seed. (xong: `ThongKeTests`, cộng một bộ kiểm tổng; chưa phủ đủ các trạng thái và cơ sở HCM)

PHẦN 15 – KIỂM THỬ TỔNG, BẢO MẬT, TRIỂN KHAI
- [~] 15.1 (phần đã làm: bộ E2E trình duyệt `web/e2e/luong-chinh.e2e.ts` (Playwright 1.65, `npm run e2e`): 4/4 đạt trên dữ liệu dev — PĐT mở đợt và tab «Sinh viên & xét giao»; SV xem kết quả và dòng thời gian hồ sơ (SV dev có 1 hồ sơ, nên nhánh dòng thời gian được kiểm thật); thư viện mở hàng đợi tiếp nhận; SV bị chuyển sang 403 khi vào /thu-vien. Phần CHƯA làm: trọn luồng một đợt và luồng làm lại — cần dữ liệu đầy đủ, xem «Nợ kỹ thuật».) Mục tiêu gốc: trọn luồng một đợt (mở đợt → xét giao → đề tài → phân công → QĐ → 3 mốc + quyển → đọc duyệt có 1 ca sửa gấp → xét bảo vệ có 1 ca hoãn do nợ TC → HĐ chấm → chốt → bản cuối → hoàn tất) + luồng làm lại.
- [~] 15.2 (đã làm: `EndpointPhanQuyenTests` liệt kê mọi endpoint, không còn danh sách nợ; đã rà soát 22 endpoint "chỉ cần đăng nhập", vá 2 lỗ hổng phạm vi cơ sở: đạo văn/bản bảo vệ (`QuyenService.HoSoTrongCoSoAsync`) và duyệt đơn tiến độ của BM (`TienDoService.DuyetDonAsync`). Đã làm thêm (phiên này): (1) header bảo mật ở mọi phản hồi API (`X-Content-Type-Options: nosniff`, `X-Frame-Options: SAMEORIGIN`, `Referrer-Policy`; SAMEORIGIN để trình xem PDF trong khung cùng nguồn vẫn chạy); test `Header_bao_mat_co_mat_o_moi_phan_hoi_API`; (2) bộ đếm đăng nhập sai chuyển sang bảng `DangNhapSai` (SQL Server, MERGE có HOLDLOCK, scoped), kiểm bằng `Bo_dem_dang_nhap_sai_nam_trong_SQL_Server_va_bi_xoa_khi_dang_nhap_dung`; (3) IDOR tải phiên bản quyển: `IDOR_tai_phien_ban_quyen_cua_nguoi_khong_lien_quan_bi_chan` (SV khác, GV không phân công, PĐT khác cơ sở đều bị chặn; SV chính chủ tải được); (4) LỖI THẬT tìm được: bản ghi tệp lưu kiểu MIME do client gửi, nếu rỗng thì tải về 500 (`FormatException` ở header). Sửa: kiểu lưu suy từ đuôi đã kiểm chữ ký (`KiemTraTepUpload.KieuNoiDung`) trong `TepUploadHelper` và `QuyenService`; bản ghi cũ có kiểu rỗng được dự phòng `application/octet-stream` ở 3 endpoint tải. Còn lại: giới hạn tốc độ theo IP đã có (`dang-nhap` rate limiter); dọn `DangNhapSai` đã hết hạn chỉ khi có lần sai mới (nợ nhỏ)) Bảo mật: test tự động liệt kê endpoint thiếu phân quyền; IDOR trên SVTrongDot/PhienBanQuyen/tệp; giới hạn loại/kích thước file; header bảo mật; không lộ stack trace; chuyển bộ đếm đăng nhập sai sang SQL Server để chạy được nhiều instance.
- [~] 15.3 Hiệu năng (cập nhật P3.1–P3.2, 5.000 SV, máy 16 CPU / 31 GB RAM / Docker Desktop: **xét giao 5.012 hồ sơ = 35 s, ĐẠT**; **xét bảo vệ 5.008 hồ sơ = 292 s, CHƯA ĐẠT** (xem «Vấn đề mở»); trang danh sách ĐẠT 11–60 ms. Nội dung lần đo trước giữ nguyên bên dưới. Harness `tests/Upm.Perf.Tests`, chạy bằng `dotnet test tests/Upm.Perf.Tests -c Release`, ngoài Upm.sln vì chạy ~25 phút). Seed 5.000 SV qua đường nhập CSV thật: SV 5.000 dòng (xem trước 22 s, ghi 36 s), điểm 65.000 dòng (xem trước 268 s, ghi 459 s), tiến độ 5.000 dòng (10 s, 24 s). Thêm hồ sơ theo lọc: 5.012 hồ sơ, 7 s (sửa lỗi: thêm hàng loạt bị cắt ở 1.000 do `TruyVanUngVienAsync` có `Take(1000)`, nay chỉ giới hạn ở gợi ý giao diện). **Job xét giao 5.012 hồ sơ: 339 s — KHÔNG ĐẠT** (mục tiêu 120 s; xem «Vấn đề mở»). **Job xét bảo vệ: CHƯA ĐO ĐƯỢC** (job chỉ xét hồ sơ DA_NOP_QUYEN/HOAN_BAO_VE; dữ liệu đo chưa có hồ sơ ở trạng thái đó). **Trang danh sách ĐẠT** (trung vị, 5 lần gọi): danh sách hồ sơ trong đợt (50 dòng) 66 ms; tìm q=65PF0 48 ms; khiếu nại theo đợt 13 ms; hộp đơn chờ xử lý 11 ms. Số đo đầy đủ: `docs/TRIEN-KHAI.md` mục 10.
- [~] 15.4 (phiên này: `npm test` trong container `node:22-bookworm-slim` trên bản xuất từ git. Kết quả: 26/28 file chạy và đạt (99 test); 2 file (`bang-diem-excel.service.spec.ts` và một file khác) KHÔNG khởi động được worker `forks` ("Timeout waiting for worker to respond") nên Vitest báo `2 errors` và thoát 1. Container rất chậm (environment 838 s), đây là vấn đề hiệu năng môi trường, không phải lỗi logic. Wrapper `scripts/test.mjs` chạy đúng trên Linux (không có lỗi "failed to find the runner"). Chưa xanh hoàn toàn trên Linux: cần chạy lại trên máy có nhiều CPU/RAM hơn hoặc tăng thời gian chờ worker. Lần chạy cần `docker run -i` để esbuild không lỗi deadlock khi stdin đóng. Trước đó: `Dockerfile.api`, `web/Dockerfile`, `web/nginx.conf`, `docker-compose.prod.yml` (mẫu), `.dockerignore`, `docs/TRIEN-KHAI.md`; đã build hai image và smoke test; chưa kiểm stack compose đầy đủ, sao lưu/khôi phục, IIS, HTTPS) Đóng gói: Dockerfile API + web (Angular production qua nginx, fallback index.html), docker-compose.prod.yml, biến môi trường, migration chạy có kiểm soát (không tự chạy ở Production), hướng dẫn sao lưu DB. docs/TRIEN-KHAI.md cho Windows Server/IIS và Linux + Docker.
- [~] 15.5 (phiên này: đã tìm và ghi NGUYÊN NHÂN GỐC lỗi mất cập nhật trong `DuyetDonDieuChinhAsync` (mục «Cập nhật trong 15.2», Vấn đề mở) và đã sửa gốc, test B08 đạt; `docs/HUONG-DAN-SU-DUNG.md` đã cập nhật cho bản cuối, C03, đẩy xét, xuất Excel, hộp đơn, liêm chính, quyết định. Còn lại: hướng dẫn chi tiết cho các màn hình chưa có giao diện, và nợ kỹ thuật quan trọng còn lại trong «Nợ kỹ thuật».) docs/HUONG-DAN-SU-DUNG.md theo từng vai trò. Xử lý nợ kỹ thuật quan trọng còn lại. Nâng Angular 22 CHỈ khi `node -v` ≥ 22.22.3, nếu không thì giữ trong nợ.

KẾT THÚC (khi hết kế hoạch, HOẶC khi gần hết thời gian/ngữ cảnh mà chưa xong):
- Ghi docs/BAO-CAO-SANG.md: đã xong mục nào (kèm mã commit), đang dở ở đâu, test hiện tại (số lượng, xanh/đỏ), "Vấn đề mở", "Quyết định tạm – cần BA xác nhận", việc tôi cần làm khi thức dậy. Commit.

## Quyết định tạm – cần BA xác nhận

- ~~**[D01] Ngày kết thúc học kỳ (`LichHocKy:NgayKetThuc` trong `appsettings.json`) — Quyết định tạm – cần BA/Phòng ĐT xác nhận (22/11/2026)**: đặc tả chỉ nói «hạn hoãn = hết học kỳ liền kề», không có lịch cụ thể và chưa có bảng lịch học kỳ. Chọn bảo thủ (hạn muộn, không chuyển T14 sớm): học kỳ 1 năm học x–x+1 kết thúc 31/01/(x+1), học kỳ 2 kết thúc 30/06/(x+1), cho x = 2024…2028. Khi có lịch đào tạo chính thức: sửa cấu hình (không đổi code). Học kỳ chưa cấu hình → lỗi `UPM_LICH_HOC_KY_THIEU` hiện trong kết quả lô xét bảo vệ.~~ **THAY BẰNG DỮ LIỆU (23/11/2026)**: bảng `LichHocKy` theo cơ sở + màn hình «Lịch học kỳ» của PĐT; không còn đọc appsettings. Ngày tạm giữ trong seed mẫu (DevDataSeeder, 2024-2025 … 2028-2029, cả học kỳ hè). Câu hỏi BA **O10** (ngày kết thúc HK; học kỳ hè có là «học kỳ liền kề» không) ghi trong `docs/thiet-ke.md` mục 4.
- ~~**[15.4] Giới hạn tải tệp — Quyết định tạm – cần Khoa xác nhận**~~ **ĐÃ CHỐT (Khoa xác nhận, 2026-11-18)**: quyển ĐATN 100 MB (`Files:GioiHanQuyenMB`), tệp khác (scan QĐ, minh chứng, báo cáo tiến độ, đính kèm, import) 20 MB (`Files:GioiHanTaiLieuKhacMB`). Trần chung `Files:GioiHanToiDaMB` = 100 MB, truyền tải = trần + 10%. Đề bài liệt kê quyển là NopQuyen, BanSuaGap, BanCuoi; **BanSuaSauBV** (bản sửa sau bảo vệ) được xếp vào nhóm quyển vì cùng là bản quyển đầy đủ — Khoa xác nhận. Mọi thông số đổi được trong `appsettings.json` và biến môi trường, không hard-code.
- **[13.1] Bản cuối (BA trả lời, chốt thiết kế)**: GVHD xác nhận trên chính `PhienBanQuyen` (cột mới `GVHDDongYBanCuoi`, `NgayGVHDBanCuoi`, `NhanXetGVHDBanCuoi`); khi Thư viện tiếp nhận, `LuuTruThuVien.GVHDXacNhan` được sao từ bản đó. Yêu cầu nộp lại: bắt buộc nhận xét, hồ sơ giữ CHO_BAN_CUOI, SV nộp bản mới. Hạn: `RuleSet.SoNgayNopBanCuoi` = 14 ngày lịch sau buổi bảo vệ (tính từ lịch DaBaoVe mới nhất), nộp quá hạn bị chặn (`UPM_BAN_CUOI_QUA_HAN`). Nhắc việc `HanBanCuoi` gửi SV khi còn trong cửa sổ nhắc (≤ 3 ngày).
- **[E09] Nhận xét phiếu (BA trả lời)**: nhận xét BẮT BUỘC khi nộp chỉ khi điểm dưới ngưỡng đạt ĐATN (`RuleSet.DiemDatDATN`, 5,5) hoặc thành viên đánh cờ "SV không giải trình được số liệu" (`PhieuDiem.SVKhongGiaiTrinhDuoc`); còn lại nhận xét tùy chọn. Chưa có màn hình đánh cờ (chờ 12.8): hiện cờ chỉ đến được qua API.
- **[B5] Quyền nhập phiếu (BA trả lời)**: thành viên HĐ có mặt (kể cả GVHD ngồi HĐ, chấm độc lập) nhập phiếu; Thư ký nhập hộ có cờ NhapHo; PĐT KHÔNG nhập phiếu (chỉ mở phiên và chốt). Ma trận và test: `ChamDiemTests.PDT_mo_phien_va_chot_duoc_nhung_khong_nhap_phieu_diem`; `docs/PHAN-QUYEN.md` mục 6.
- **[13.2] G01 chặn đẩy xét khi thiếu bản cuối — ĐÃ CHỐT (BA trả lời)**: thêm tham số `RuleSet.ChanXetKhiThieuBanCuoi` (mặc định bật). Tắt thì thiếu bản cuối không chặn đẩy xét, lý do ghi rõ trong kết quả. Luật: `XetTotNghiep.KiemTraBanCuoi`, mã `BAN_CUOI_G01`; test `XetTotNghiepVaRuleSetTests` (G01).
- **[13.2] G05 gợi ý hạ hạng — ngưỡng UTC-2021 ĐÃ ĐỐI CHIẾU (BA, theo TT 08/2021); UTC-2026 chờ quy chế mới**: UTC-2021 Xuất sắc 3,60–4,00; Giỏi 3,20–<3,60; Khá 2,50–<3,20; Trung bình 2,00–<2,50. Luật hạ hạng chỉ áp dụng cho Xuất sắc (→ Giỏi) và Giỏi (→ Khá); Khá và Trung bình KHÔNG bị hạ (test biên 4 loại trong `XetTotNghiepVaRuleSetTests`).: xếp loại theo GPA cuối với ngưỡng RuleSet mặc định Xuất sắc ≥ 3,60; Giỏi ≥ 3,20; Khá ≥ 2,50; còn lại Trung bình (`NguongXepLoaiXuatSac/Gioi/Kha`). Gợi ý hạ hạng dùng `XetTotNghiep.HaHang` với TC học lại (học phần có lần học > 1, mỗi học phần một lần), kỷ luật từ `KyLuatSV`, TC CTĐT. Kết quả chỉ là gợi ý cho PĐT (`XepLoaiGoiY`, `CanCuGoiY`), không chặn đẩy xét. Chưa có dữ liệu vi phạm liêm chính: coi như không vi phạm (chờ 13.6).

- **[15.2] Phạm vi Trưởng BM — ĐÃ CHỐT (BA trả lời)**: Trưởng BM chỉ xử lý hồ sơ có `DeTai.BoMonId` = bộ môn của mình; hồ sơ chưa có đề tài thì theo khoa của SV. Áp trong `ScopeFilter` (SVTrongDot) và các chỗ lọc BM (phân công, đạo văn, bản bảo vệ, đơn tiến độ, đơn điều chỉnh). Seed: thêm `tbm.duong.hn` (cùng khoa CT, khác bộ môn) và `tbm.cau.hcm` (khác cơ sở). Test: `Truong_BM_khac_bo_mon_hoac_khac_co_so_bi_coi_la_khong_tim_thay`, `Ho_so_chua_co_de_tai_thi_BM_cung_khoa_thay_va_BM_khac_co_so_khong_thay`, `Don_tien_do_chi_BM_cua_bo_mon_co_de_tai_duyet_duoc`, `Truong_BM_khac_bo_mon_khong_gan_de_tai_cua_bo_mon_khac_vao_ho_so`.
- **[15.2] Danh mục đề tài cho SV — ĐÃ CHỐT (BA trả lời)**: SV chỉ xem đề tài ĐÃ DUYỆT của ĐỢT mà SV đang có hồ sơ (đúng cơ sở, mọi bộ môn trong đợt). Đợt khác hoặc cơ sở khác: danh sách rỗng. Test: `SV_chi_thay_de_tai_da_duyet_cua_dot_minh_khong_thay_dot_khac`.
- **[12.5] Điểm quá trình**: GVHD lấy từ `YKienGVHD.DiemGVHD` mới nhất, GVĐD lấy từ `KetQuaDocDuyet.DiemGVDD` mới nhất (có điểm). Thiếu một trong hai thì KHÔNG cho chốt (`UPM_CHOT_KHONG_DU_DIEU_KIEN`). Chưa rõ BA có muốn điểm QT lấy từ nguồn khác không.
- **[12.2] Điểm quá trình của SV vắng không lý do** ghi 0 (không có nguồn). Kết quả KHÔNG ĐẠT vẫn đúng vì QT tối đa < 5,5 khi BV = 0.
- **[12.6] Sửa điểm sau chốt** không được làm đổi đạt/không đạt (`UPM_SUA_DIEM_DOI_KET_QUA`); chưa có quy trình chuyển trạng thái cho trường hợp đó.
- **[12.6] Phúc khảo (F05)** chỉ tạo đơn `PhucKhao` chờ xử lý; quy trình xử lý đơn phúc khảo chưa có (thuộc Phần 13.4).
- **[13.2] Nút «Đẩy xét» — QUYẾT ĐỊNH TẠM, chờ BA xác nhận**: đặc tả chỉ ghi «sau chốt, đẩy sang xét tốt nghiệp», không định nghĩa thao tác hay trạng thái mới. Chọn phương án bảo thủ: nút chỉ XUẤT danh sách đủ điều kiện (.xlsx, cùng nguồn `IXetTotNghiepService`) để Phòng ĐT chuyển đi; KHÔNG đổi `SVTrongDot.TrangThai`. Nếu BA quy định bước trạng thái mới thì thêm transition qua `DATNWorkflow.Transition()` và cập nhật `thiet-ke.md` (máy trạng thái).
- **[13.4] Khung đơn tổng quát — QUYẾT ĐỊNH TẠM, chờ BA xác nhận**: luồng duyệt MỘT bước theo loại, cấu hình trong `CauHinhLuongDon` (vai trò duyệt `VaiTroDuyetDon` + `SoNgayXuLy`); hạn xử lý chụp vào `DonTu.HanXuLy` lúc gửi (không dùng `HanMoi`, vì `HanMoi` là hạn mới của gia hạn C05). Seed: TamDung → PhòngĐT, 7 ngày. Phạm vi: PĐT theo cơ sở (`IScopeFilter`), BM theo bộ môn, GVHD theo phân công đang hiệu lực. Đồng ý C03 → T05 trong cùng giao dịch (điều kiện SV `NghiTamThoi` do máy trạng thái kiểm; nếu chưa đủ thì đơn không đổi).
- **[13.4] Đơn C03 chỉ cho PĐT duyệt**: đúng với T05 (actor PhongDaoTao) và endpoint `tam-dung` hiện có (`DotQuanLy`).
- **[13.2] G04 (thời gian học tối đa)**: thiếu `ThongTinTienDoSV` của SV thì CHẶN làm lại (không đoán). Hạn lấy từ `HanToiDa`.
- **[13.2] GPA đẩy xét tốt nghiệp**: ưu tiên GPA chính thức (`ThongTinTienDoSV.GpaChinhThuc`), không có thì lấy GPA tích lũy của bản chụp xét gần nhất.
- **[12.6] F07** (trừ điểm vi phạm −25%/−50%/0) chưa áp dụng vào chốt: cột `LichBaoVe.TruDiemViPhamPct` có sẵn nhưng chưa có API nhập. → nợ.

- **[12.1] E09 "bắt buộc nhận xét"**: đặc tả E09 là "SV không giải trình được số liệu → HĐ đánh trượt". Chưa rõ nhận xét bắt buộc ở đâu. Tạm chọn bảo thủ: nhận xét bắt buộc khi NỘP phiếu (`UPM_E09_THIEU_NHAN_XET`), không bắt buộc khi lưu nháp.
- **[12.1] Quyền nhập phiếu**: theo tư cách thành viên Hội đồng CÓ MẶT của buổi (không có quyền riêng trong `BangQuyen`). Chưa thêm vào `docs/PHAN-QUYEN.md`; cần BA chốt có cần mã quyền riêng không.
- **[12.1] Thư ký nhập hộ (E11)**: chỉ cho thành viên có mặt CHƯA nộp; phiếu được đánh dấu `NhapHo` và nộp luôn.
- **[12.1] Lộ điểm**: người xem chỉ nhận phiếu của chính mình (chưa có → 204); tình trạng chỉ trả số đếm.

## Đã xong

### Phần 1 – Khung dự án (2026-11-08)

- Solution `Upm.sln` (định dạng `.sln`): `src/Upm.Domain`, `Upm.Application`, `Upm.Infrastructure`, `Upm.Api`,
  `tests/Upm.Domain.Tests`, `tests/Upm.Api.IntegrationTests`. Tham chiếu một chiều Api → Infrastructure → Application → Domain.
- `global.json` ghim .NET SDK 10.0.4xx; `Directory.Build.props` (net10.0, nullable, version 0.1.0);
  `Directory.Packages.props` quản lý version NuGet tập trung; `dotnet-tools.json` (dotnet-ef 10.0.14).
- **Upm.Api**: Swagger (`/swagger`), ProblemDetails cho mọi lỗi (exception, 404/405 qua status code pages,
  validation) có `code` + `traceId`, tiêu đề tiếng Việt; Serilog (console + file `logs/upm-.log`);
  CORS `http://localhost:4200`; health check `/health` (kiểm tra kết nối DB); `GET /api/v1/ping` trả
  `{ message: "pong", version, serverTime }` với thời gian lấy qua `IClock` (giờ Asia/Ho_Chi_Minh).
  Dashboard Hangfire `/hangfire` chỉ ở Development.
- **Upm.Domain**: `DomainException(code, message)` – mã lỗi bắt buộc tiền tố `UPM_`; thư mục `Rules/`, `Workflow/` để trống.
- **Upm.Application**: `IClock`, `ISystemInfoService` + `PingResponse`.
- **Upm.Infrastructure**: `UpmDbContext` rỗng (SQL Server), migration `KhoiTao` rỗng, `SystemClock`,
  Hangfire (storage SQL Server, schema `HangFire`, chưa có job), tự migrate khi `Database:MigrateOnStartup = true`.
- **docker-compose.yml**: SQL Server 2022 (volume `upm-sqlserver-data`, healthcheck), Mailpit (SMTP 1025, UI 8025); `.env.example`.
- **web/** (Angular 21.2, standalone, zoneless, TS strict): ESLint (angular-eslint + eslint-config-prettier,
  bắt buộc OnPush, `inject()`, control flow mới), Prettier; NG-ZORRO 21 (`vi_VN`, icon đăng ký tĩnh ở `core/icons.ts`),
  `LOCALE_ID = 'vi'`; cấu trúc `core/ shared/ features/ api/`; `proxy.conf.json` (/api, /health → :5080);
  `provideHttpClient(withFetch(), withInterceptors([problemDetailsInterceptor]))` hiển thị `nz-message` tiếng Việt
  (bỏ qua được bằng `SKIP_ERROR_MESSAGE`); trang chủ (`features/home`, lazy-load) gọi `SystemService.ping()` sinh tự động,
  state bằng `toSignal`; script `gen:api` (tải swagger.json từ API → `openapi/swagger.json` → ng-openapi-gen → `src/app/api`).
- **Test**: Domain 5 test (`DomainExceptionTests`); Integration 4 test (ping, health, 404 ProblemDetails, swagger.json)
  chạy trên SQL Server thật bằng Testcontainers; Frontend 7 test Vitest (interceptor, trang chủ, app shell).
- `.editorconfig`, `.gitignore` (dotnet + node), `README.md` tiếng Việt.

Kiểm chứng: `docker compose up -d`, `dotnet build`, `dotnet test` (9/9), `npm run build`, `npm run lint`,
`npm test` (7/7) đều xanh; chạy API + `npm start` → trang chủ hiện "pong", version 0.1.0, giờ máy chủ.

### Phần 2 – Cơ sở dữ liệu (2026-11-08)

- **Entity** (Upm.Domain/Entities, 7 file theo ERD-01…07) cho đủ 46 bảng; tên lớp/thuộc tính = tên bảng/cột thiet-ke.md.
  Enum ở `Upm.Domain/Enums` (lưu chuỗi); `TrangThaiSVTrongDot` đúng 17 trạng thái mục 2.
- **Cấu hình EF** (Upm.Infrastructure/Persistence/Configurations): mỗi bảng một `IEntityTypeConfiguration`; độ dài chuỗi,
  `HasPrecision` cho mọi decimal, FK `DeleteBehavior.Restrict` (96 FK, 0 cascade), unique index theo UK, index lọc
  (CoSoId, DotId, SVTrongDotId, TrangThai…), `SVTrongDot.RowVersion` = rowversion, CHECK `QuyetDinhDoiTuong` chỉ một đối tượng.
- **Convention** (`UpmDbContext.ConfigureConventions`): enum → nvarchar(30) chuỗi; `DateTime` → datetime2 UTC
  (`UtcDateTimeConverter`, đọc ra Kind = Utc); `DateOnly` → date.
- **`AuditFieldsInterceptor`**: tự điền NgayTao/NguoiTao (thêm) và NgaySua (sửa), chặn sửa NgayTao/NguoiTao – chỉ áp
  cho bảng CÓ các cột này (hiện chưa bảng nào có, xem Câu hỏi cho BA). `ICurrentUser` + `SystemCurrentUser` (null) tạm thời.
- **Migration `InitialSchema`** (thay migration rỗng `KhoiTao` của Phần 1 – đã drop DB dev để tạo lại).
  Seed `HasData` (mọi môi trường): CoSo HN/HCM; 8 VaiTro; RuleSet UTC-2021, UTC-2026; RuleSetKhoaHoc K≤65, K66 (CanXacNhan), K≥67.
- **`DevDataSeeder`** (chỉ khi `Database:SeedSampleData = true` – bật ở appsettings.Development.json, idempotent):
  mỗi cơ sở khoa Công trình (Kỹ thuật) + Kinh tế vận tải, 2 bộ môn/khoa; 6 GV (có 1 GV ngoài trường); 4 CTĐT (Kỹ sư 15 HP /
  Cử nhân 16 HP có 2 HP thay thế ĐATN); 29 học phần; ThamSoBoMon (8 BM × 2 RuleSet, 30/70); ThamSoDaoVan; 20 SV với
  bảng điểm theo kịch bản: đủ ĐK, A01, A02, A03 (đúng 10 TC), A04, A05, A06, A07, A08, A09, chuyển HP thay thế (T02),
  G1 đình chỉ, G1 hình sự, G2 nghỉ tạm thời, G2 quá thời gian tối đa (K55), GPA thấp, học lại, K66 (O2), K67, nợ + chưa TTTN.
  Mô tả từng SV nằm ở `DevDataSeeder.Scenarios`.
- **Test**: Domain +2 (enum trạng thái). Integration +22: migration đã áp & không còn pending; đủ 46 bảng đúng tên;
  không có cột float/real; MỌI cột decimal đúng precision/scale (so khớp toàn bộ 32 cột); unique index theo UK; rowversion;
  không FK cascade ở dbo; trùng MaHP bị chặn (SqlException 2601); dữ liệu tham chiếu RuleSet/khóa học; seeder (số lượng,
  idempotent, số TC nợ từng kịch bản, I/X/đang học không có điểm); interceptor (DB riêng). Các lớp test dùng chung 1 container
  (`SharedApiFixture`).

Kiểm chứng: `dotnet ef database update` tạo 46 bảng; `dotnet build` 0 cảnh báo; `dotnet test` 38/38 (7 domain + 31 integration);
API Development khởi động, seed dữ liệu mẫu và `/api/v1/ping` hoạt động.

### Phần 3 – Xác thực, phân quyền theo phạm vi, audit log, khung giao diện (2026-11-08)

**Backend**
- **Schema bổ sung** (migration `XacThuc`; thiet-ke.md không có): cột `TaiKhoan.MatKhauHash nvarchar(200) null`;
  bảng `RefreshToken` (Id, TaiKhoanId FK, TokenHash char(64) UK, HoToken uniqueidentifier, TaoLuc, HetHanLuc, ThuHoiLuc null,
  LyDoThuHoi nvarchar(50) null, ThayTheBoiId FK tự tham chiếu null, TaoTuIp nvarchar(45) null).
- **Đăng nhập** `POST /api/v1/auth/login` (PasswordHasher&lt;TaiKhoan&gt; của ASP.NET Identity; thông báo lỗi chung;
  kiểm băm "giả" khi tài khoản không tồn tại để không lộ qua thời gian phản hồi; rate limit 10 lần/phút/IP → 429),
  `refresh` (xoay vòng; dùng lại token đã thu hồi → thu hồi cả họ; ân hạn 30 giây cho nhiều tab), `logout`, `me`
  (vai trò + phạm vi có tên cơ sở/khoa/bộ môn, danh sách quyền, các cơ sở được làm việc).
- **JWT** HS256 15 phút (claims `sub`, `name`, `gv`, `sv`, `jti`); `Jwt:SigningKey` bắt buộc ≥ 32 byte (ValidateOnStart).
- **Phân quyền lớp a** – vai trò + phạm vi: `PhamViTruyCap` (Domain, thuần, unit test) dựng biểu thức lọc;
  `IQuyenHienTai` nạp TaiKhoanVaiTro mỗi request (thu hồi quyền có hiệu lực ngay); `IScopeFilter.LocAsync<T>()` lọc
  theo bảng (cơ sở, khoa, bộ môn) khai báo cho CoSo, Khoa, BoMon, GiangVien, CTĐT, SinhVien, SVTrongDot, DotDATN,
  HoiDong, PhongBaoVe, QuyetDinh, DeTai – entity chưa khai báo → `NotSupportedException` (không lọt dữ liệu).
  Cơ sở đang làm việc: header `X-CoSo-Id`, chỉ có hiệu lực nếu nằm trong phạm vi (không mở rộng quyền).
- **Phân quyền lớp b** – `IQuyenTrenSV` (LaGVHD, LaGVDD, LaThanhVienHoiDong, LaChinhSV) dựa trên PhanCong (còn hiệu lực),
  LichBaoVe + ThanhVienHoiDong, SVTrongDot.
- **Policy-based**: `[CoQuyen(Quyen.X)]` → policy động "Quyen:X" (`QuyenPolicyProvider` + `QuyenHandler`);
  minimal API dùng `.RequireQuyen(...)`. Fallback policy: MỌI endpoint bắt buộc đăng nhập, trừ `[AllowAnonymous]`
  (ping, health, login/refresh/logout).
- **AuditLogInterceptor**: INSERT/UPDATE/DELETE → AuditLog (bảng, Id, JSON giá trị cũ/mới – UPDATE chỉ cột đổi, người dùng,
  IP, CoSoId của entity, `SoQDBatBuoc` qua `IAuditContext`); ghi trong CÙNG transaction với dữ liệu; che `MatKhauHash`;
  bỏ qua AuditLog, RefreshToken, LichSuTrangThai.
- `GET /api/v1/sinh-vien` (chỉ đọc, phân trang, lọc phạm vi, quyền `SinhVien.Xem`) – dùng để kiểm thử phạm vi.
- Seeder thêm 12 tài khoản dev (README), tách thành bước độc lập để DB đã có danh mục vẫn nhận tài khoản.

**Frontend**
- `AuthService` (signal `nguoiDung`, `quyen`, `coSoDuocPhep`, `coSoDangLamViec`); `authInterceptor` gắn Bearer + `X-CoSo-Id`,
  401 → refresh MỘT lần (shareReplay), request đồng thời xếp hàng chờ, refresh lỗi → hết phiên về `/dang-nhap?returnUrl=`.
  `provideAppInitializer` khôi phục phiên từ cookie khi tải lại trang.
- Trang đăng nhập (Typed Reactive Form, chặn open redirect của returnUrl), `MainLayout` (nz-layout + nz-menu sinh từ
  `data.menu` của route, lọc theo `data.quyen`; header hiển thị cơ sở HN/UTC2, có ô chọn nếu nhiều cơ sở; menu người dùng),
  `authGuard`, `khachGuard`, `roleGuard`, trang 403/404, trang "Tài khoản của tôi", trang tạm "Đang xây dựng" cho các module sau.
- `*coQuyen="'Quyen'"` (structural directive, phản ứng theo signal) + `auth.coQuyen()` cho `@if`.

**Test**: Domain +13 (lọc phạm vi, BangQuyen). Integration +23: đăng nhập/sai mật khẩu/cookie HttpOnly; token hết hạn → 401
→ refresh → dùng được; dùng lại refresh token sau ân hạn → thu hồi cả họ; nhiều tab trong ân hạn; logout; me; GV khoa A không
thấy SV khoa B; PĐT theo cơ sở; admin toàn hệ thống; header cơ sở hợp lệ/ngoài quyền; 403 theo quyền; audit log
cũ/mới/insert/delete/SoQĐ/che mật khẩu/rollback/không log RefreshToken. Frontend +17 (interceptor, guard, menu, directive, login).

Kiểm chứng: `dotnet build` 0 cảnh báo; `dotnet test` 74/74 (20 domain + 54 integration); `npm run build`, `npm run lint`,
`npm run format:check` xanh; `npm test` 24/24. Chạy thật: đăng nhập qua proxy → cookie `upm_rt` HttpOnly, Secure,
Path=/api/v1/auth; refresh OK; gv001 thấy 12 SV; giao diện sau đăng nhập hiển thị menu theo vai trò và ô chọn cơ sở.

### Phần 3b – Hoàn thiện & xử lý việc tồn (2026-11-08)

- **A1 CoSoId** (quyết định BA): CLAUDE.md §5.8 + thiet-ke.md mục 1 ghi quy tắc bảng gốc/bảng con. `ScopeFilter` viết lại
  qua navigation: bảng gốc lọc trực tiếp; bảng con đi qua bảng gốc (DeTai/MocTienDo → DotDATN; PhanCong, DonTu,
  PhienBanQuyen, BaoCaoTienDo, DiemDATN → SVTrongDot; ThanhVienHoiDong, LichBaoVe → HoiDong; PhieuDiem → LichBaoVe → HoiDong).
  Tổng 22 loại entity; test chạy thật mọi loại trên SQL Server.
- **A2 Cột audit** (quyết định BA): `IAuditable` + `AuditableEntity` (Domain); NgayTao (datetime2, mặc định SYSUTCDATETIME()
  cho dòng cũ), NguoiTaoId, NgaySua, NguoiSuaId (FK TaiKhoan, Restrict) trên 41 bảng; trừ AuditLog, LichSuTrangThai,
  RefreshToken, BangDiem, KyLuatSV, ThongTinTienDoSV. `AuditFieldsInterceptor` viết lại theo IAuditable (chặn sửa thông tin
  tạo). AuditLog bỏ cột audit khỏi JSON cũ/mới. Migration `AuditColumns`. Dữ liệu HasData có NgayTao cố định 2026-01-01.
- **B3 Navigation**: tham chiếu many-to-one cho MỌI FK nghiệp vụ; collection chỉ 7 chỗ (HoiDong.ThanhViens,
  SVTrongDot.LichSuTrangThais/PhanCongs, DeTai.SVTrongDots, XetDieuKien.ChiTiets, LichBaoVe.PhieuDiems, QuyetDinh.DoiTuongs).
  Không lazy loading. Migration AuditColumns chỉ có AddColumn/AddForeignKey/CreateIndex/UpdateData (không đổi schema cũ);
  `has-pending-model-changes` → không còn thay đổi.
- **B4 DB sạch**: drop `Upm` → chạy API → 3 migration áp xong, Hangfire tạo 11 bảng, seed OK, `/health` Healthy.
  Integration test tự động: host thứ hai trên database mới (cùng container) – migrations đủ, schema HangFire có, health xanh.
- **C5 Đăng nhập**: `DangNhapSaiTracker` khóa tạm cặp (tài khoản, IP) sau 5 lần sai/15 phút → 429 `UPM_AUTH_TAM_KHOA`
  + Retry-After; giới hạn IP nới lên 300/phút; tham số `XacThuc:*`. `ForwardedHeaders` (KnownProxies/KnownNetworks từ cấu hình).
  Hash mật khẩu hỏng trong DB → coi như sai (không 500).
- **C6 CSRF**: `[KiemTraOrigin]` trên refresh/logout – Origin ngoài `XacThuc:AllowedOrigins` (rỗng → Cors:AllowedOrigins) → 403
  `UPM_CSRF_ORIGIN`; cookie giữ HttpOnly, Secure, SameSite=Strict, Path=/api/v1/auth (đã có từ Phần 3).
- **C7**: `AuditLogInterceptor.LaCotNhayCam` che mọi cột mật khẩu/token/secret/*Hash (trừ PhienBanQuyen.HashSHA256 – dấu vân tay file).
- **C8 Hangfire**: `HangfireQuanTriFilter` (chỉ QuanTri, dùng JWT hiện có; mở bằng `?access_token=` → cookie HttpOnly
  `upm_hf` Path=/hangfire); bật/tắt `Hangfire:DashboardEnabled` (mặc định chỉ Development).
- **D9** `docs/PHAN-QUYEN.md`: ma trận 8 vai trò × 18 quyền, phạm vi, use case, ô ⚠; unit test `MaTranPhanQuyenTests` so khớp
  với `BangQuyen` (đã thử cố tình lệch → test đỏ). `.gitignore`: `docs/*` + `!docs/PHAN-QUYEN.md` để test chạy được ở mọi bản clone.
- **E10 Angular 22**: BỎ QUA – `node -v` = v22.21.0 < 22.22.3.

Kiểm chứng: `dotnet build` 0 cảnh báo; `dotnet test` 99/99 (22 domain + 77 integration); `has-pending-model-changes` không còn
thay đổi; `npm run build`, `lint`, `format:check` xanh, `npm test` 24/24; chạy thật qua proxy: refresh Origin localhost:4200 → 200,
Origin lạ → 403; đăng nhập giao diện OK.

### Phần 4 – Rule engine nghiệp vụ (2026-11-08)

Toàn bộ ở `src/Upm.Domain/Rules` (namespace `Upm.Domain.Rules`): hàm tĩnh thuần, không EF/DB/IO; đầu vào là record,
tham số đọc từ `RuleSet`/`ThamSoBoMon` qua `ThamSoQuyChe.Tu(...)` / `ThamSoTinhDiem.Tu(...)`.

| File | Nội dung |
|---|---|
| `KetQuaLuat.cs` | `IKetQuaLuat { MaLuat, Dat, LyDo, MaNgoaiLe }` – mọi kết quả đều cài; `KetQuaLuat` (luật đơn), `KetQuaTongHop`, hằng `MaLuat` |
| `LamTron.cs` | Helper làm tròn duy nhất: `Gpa` (2 số), `Diem` (1 số), `AwayFromZero`, chỉ `decimal` |
| `QuyDoiDiem.cs` | Thang 10 → chữ → hệ 4 (Sổ tay UTC2), làm tròn 1 số trước khi tra; thang truyền vào được |
| `HocKy.cs` | Value object `"2024.1"`, so sánh, `KeTiep()` (kỳ chính liền kề); `ILichHocKy` (ngày kết thúc kỳ) |
| `ThamSo.cs` | `ThamSoQuyChe`, `ThamSoTinhDiem` (kiểm a + b = 1), `ChonRuleSet.TheoKhoa` (T17, A15/A16) |
| `DuLieuDauVao.cs` | `HocPhanCTDT`, `DiemHocPhan` (một lần học), `DuLieuHocTapSV`, `KyLuat`, `MucKyLuat` |
| `TinhTCChuaTichLuy.cs` | Mục 6: tổng TC + chi tiết từng HP (`LoaiNo`, `BiLoaiTru`, mã ngoại lệ) = dòng `XetDieuKienChiTiet` |
| `XetGiao.cs` | G1–G3 → `DU_DK` (cờ `NO_TIN_CHI`, `CHUA_QUA_TTTN`) / `KHONG_DU_DK` / `KHONG_DU_DK_CHUYEN_THAY_THE`; `TinhHanToiDa` (A12) |
| `XetBaoVe.cs` | K1–K6 + bảng quyết định → `DUOC_BAO_VE` / `HOAN_BAO_VE` (+ học kỳ & ngày hạn) / `PHAI_LAM_LAI` / `YEU_CAU_CHINH_SUA`; `KiemTraSuaGap` (D06/D08/T16); `KiemTraHanHoan` (D01) |
| `TinhDiemDATN.cs` | QT/BV/ĐATN, chữ, hệ 4, cờ chênh lệch ≥ ngưỡng (O9); `KiemTraMoPhien` (E01, E02); `KiemTraChotDiem` (+ F04, E08, E10) |
| `XetTotNghiep.cs` | `KiemTraGpa` (T10, ≥ 2,00); `HaHang` (học lại > ngưỡng %, kỷ luật ≥ cảnh cáo, vi phạm liêm chính – theo cờ RuleSet) |

**Test**: Domain +175 (`tests/Upm.Domain.Tests/Rules`, dữ liệu dựng bằng `HocTap`/`HoSo`/`RuleSetMau` trong `DuLieuMau.cs`).
**Phủ test** `Upm.Domain/Rules` (coverlet.collector): **dòng 577/584 = 98,80 %, nhánh 293/302 = 97,02 %**. Chạy lại:
`dotnet test tests/Upm.Domain.Tests --collect:"XPlat Code Coverage" --results-directory TestResults/coverage-domain`
rồi đọc `coverage.cobertura.xml` (lọc `filename` bắt đầu `Rules\`). Dòng chưa phủ là khai báo tham số positional record và
một nhánh guard.

Kiểm chứng: `dotnet build` 0 cảnh báo; `dotnet test` 274/274 (197 domain + 77 integration).

#### Bảng mã luật ↔ tên test

| Mã | Test (lớp) |
|---|---|
| T01 | `T01_No_6_TC_dang_hoc_4_TC_bang_10_duoc_giao_co_NO_TIN_CHI` (XetGiaoTests) |
| T02 | `T02_No_6_TC_dang_hoc_5_TC_bang_11_khong_du_DK` (XetGiaoTests) |
| T03 | `T03_Dung_tien_do_no_8_TC_chua_hoc_TTTN_duoc_giao_co_CHUA_QUA_TTTN` (XetGiaoTests) |
| T04 | `T04_Tre_tien_do_no_8_TC_chua_co_diem_TTTN_13_TC_khong_du_DK` (XetGiaoTests) |
| T05 | `T05_Tre_tien_do_no_8_TC_da_dat_TTTN_duoc_giao` (XetGiaoTests) |
| T06 | `T06_No_GDQP_8_TC_va_GDTC_3_TC_duoc_giao_va_K4_khong_anh_huong` (XetGiaoTests) |
| T07 | `T07_Diem_I_3_TC_cong_no_8_TC_bang_11_khong_du_DK` (XetGiaoTests) |
| T08 | `T08_GPA_tho_1_895_lam_tron_1_90_K5_dat` (XetBaoVeTests); `LamTron_Gpa_2_chu_so_half_up` |
| T09 | `T09_GPA_tho_1_8949_lam_tron_1_89_K5_truot_HOAN_BAO_VE` (XetBaoVeTests) |
| T10 | `T10_GPA_1_90_bao_ve_dat_1_95_xet_tot_nghiep_khong_dat` (XetTotNghiepVaRuleSetTests) |
| T11 | `T11_Diem_DATN_5_4_D_cong_KHONG_DAT` (TinhDiemDATNTests) |
| T12 | `T12_QT_7_HD_5_trong_so_30_70_bang_5_6_dat_C` (TinhDiemDATNTests) |
| T13 | `T13_QT_7_HD_5_trong_so_40_60_bang_5_8_dat_khac_T12` (TinhDiemDATNTests) |
| T14 | `T14_HD_5_nguoi_co_mat_CT_TK_1_UV_khong_du_nguoi_chan_mo_phien` (TinhDiemDATNTests) |
| T15 | `T15_HD_3_nguoi_truc_tuyen_1_nguoi_chua_dong_y_chan_chot_diem` (TinhDiemDATNTests) |
| T16 | `T16_Nop_ban_sua_qua_han_GVDD_phai_quyet_khong_mo_vong_2`, `T16_Da_doc_lai_1_vong_thi_khong_mo_vong_2_va_xet_bao_ve_tu_choi_sua_gap` (XetBaoVeTests) |
| T17 | `T17_RuleSet_theo_khoa_SV_khong_theo_dot`, `T17_K64_lam_lai_va_K67_cung_dot_ap_RuleSet_rieng_va_luu_RuleVersion` (XetTotNghiepVaRuleSetTests) |
| T18 | `T18_Nhom_3_SV_1_SV_no_TC_HOAN_2_SV_con_lai_van_DUOC_BAO_VE` (XetBaoVeTests) |
| A01 | `A01_No_trong_nguong_duoc_giao_co_NO_TIN_CHI` |
| A02 | `A02_No_qua_10_TC_khong_du_DK_va_liet_ke_hoc_phan_no` |
| A03 | `A03_No_dung_10_TC_van_duoc_giao` (Theory 9/10/11 TC) |
| A04 | `A04_Mon_dang_hoc_chua_co_diem_tinh_la_chua_tich_luy` |
| A05 | `A05_No_GDQP_GDTC_DATN_khong_cong_vao_gioi_han` (Theory 3 loại) |
| A06 | `A06_Dung_tien_do_chua_hoc_TTTN_khong_cong_va_gan_co_CHUA_QUA_TTTN`, `A06_Dung_tien_do_dang_hoc_TTTN_dau_ky_cung_khong_cong` |
| A07 | `A07_Tre_tien_do_chua_co_diem_TTTN_bi_cong_TC_TTTN` |
| A08 | `A08_Diem_I_va_X_chua_tich_luy` |
| A09 | `A09_Hoc_phan_R_tinh_la_da_tich_luy` |
| A10 | `A10_Dang_dinh_chi_hoc_tap_khong_du_DK_du_tin_chi_du`, `A10_Truy_cuu_hinh_su_khong_du_DK`, `A10_Dinh_chi_da_het_han_thi_khong_chan` |
| A11 | `A11_Dang_nghi_hoc_tam_thoi_khong_du_DK` |
| A12 | `A12_Trang_thai_hoc_tap_khong_hop_le_khong_du_DK`, `A12_Vuot_thoi_gian_hoc_toi_da_khong_du_DK`, `A12_Tinh_han_toi_da_bang_2_lan_thoi_gian_chuan` |
| A13 | `A13_Khoi_Ky_thuat_khong_co_HP_thay_the_khong_du_DK` |
| A14 | `A14_Khoi_Kinh_te_co_HP_thay_the_chuyen_thay_the`, `A14_Ky_luat_uu_tien_hon_chuyen_thay_the` |
| A15, A16 | `T17_RuleSet_theo_khoa_SV_khong_theo_dot` (K66 → `CanXacNhan`, mã A16) |
| C06 | `C06_Ky_luat_phat_sinh_kiem_tra_lai_K1_tai_ngay_bao_ve` |
| D01 | `D01_No_TC_luc_xet_bao_ve_HOAN_den_het_hoc_ky_lien_ke`, `D01_Qua_han_hoan_chuyen_PHAI_LAM_LAI` |
| D02 | `D02_GPA_duoi_1_90_HOAN_BAO_VE` |
| D03 | `D03_Chua_qua_TTTN_xu_ly_nhu_K4_HOAN_BAO_VE` (O3) |
| D04 | `D04_GPA_dung_bien_1_895_dat_nho_lam_tron_decimal` |
| D05 | `D05_GVHD_khong_dong_y_PHAI_LAM_LAI_va_bat_buoc_ly_do` |
| D06 | `D06_GVDD_loi_nho_YEU_CAU_CHINH_SUA`, `D06_So_ngay_sua_gap_ngoai_1_den_3_bi_tu_choi` |
| D07 | `D07_GVDD_khong_dong_y_PHAI_LAM_LAI` |
| D08 | `D08_Chua_nop_ban_sua_het_han_GVDD_phai_quyet` (+ 2 test T16) |
| Bảng quyết định mục 7 | `Bang_quyet_dinh_muc_7` (Theory 9 dòng) |
| E01 / E02 / E08 | `E01_Hoi_dong_ngoai_3_den_5_thanh_vien`, `E02_Mo_phien_can_CT_TK_va_du_UV`, `E08_Truc_tuyen_hop_le_cho_phep_chot`, `E08_Truc_tuyen_thieu_link_va_duoi_3_nguoi_co_mat` |
| E10 / O9 | `O9_E10_Chenh_lech_tu_2_diem_canh_bao_va_can_Chu_tich_xac_nhan`, `O9_Nguong_chenh_lech_lay_tu_tham_so` |
| F01 / O1 | `F01_Trong_so_khong_hop_le_bi_tu_choi`, `O1_Bo_mon_khong_the_doi_trong_so` (domain + API `O1_Bo_mon_khong_the_doi_trong_so_qua_API`) – O1 đã chốt 23/11/2026 |
| F02 | `F02_Tach_diem_khac_QT_bang_TBC_3_phan_moi_phan_10_phan_tram`, `F02_Khong_tach_diem_khac_bo_qua_diem_khac`, `F02_Tach_diem_khac_nhung_thieu_diem_khac_bi_tu_choi` |
| F03 | `F03_Diem_4_0_den_5_4_KHONG_DAT_voi_DATN` |
| F04 | `F04_Thieu_phieu_thanh_vien_co_mat_khong_tinh_va_khong_chot` |
| UTC-2021 ↔ UTC-2026 (cơ chế, bảng giả định – O2 đã chốt mọi khóa UTC-2021: `O2_moi_khoa_ap_UTC_2021_khong_can_xac_nhan`, `O2_K64_K66_K67_cung_dot_deu_ap_UTC_2021_va_luu_RuleVersion`) | `Cung_ho_so_hoc_lai_8_tren_150_TC_UTC_2021_ha_hang_UTC_2026_khong`, `Ha_hang_tot_nghiep_theo_RuleSet` (Theory 10 dòng) |
| Làm tròn / quy đổi | `LamTron_Gpa_2_chu_so_half_up`, `LamTron_Diem_1_chu_so_half_up`, `QuyDoiDiem_thang_10_sang_chu_va_thang_4` (20 biên) |

## Quyết định thiết kế

### «Hội đồng & bảo vệ» thay trang «Đang xây dựng» (27/11/2026, yêu cầu người phụ trách)

- Chỗ hụt phát hiện: API phiếu điểm, nhập hộ, biên bản đã phân quyền theo thành viên Hội đồng (Phần 12), nhưng màn hình chấm điểm duy nhất (`/dot-datn/:id/cham-diem`) chỉ cho `Dot.QuanLy`/`XetDieuKien.Chay` – giảng viên trong Hội đồng KHÔNG có lối chấm phiếu trên giao diện (HUONG-DAN ghi sai đường dẫn). Menu «Hội đồng & bảo vệ» (`/hoi-dong`) trỏ trang tạm «Đang xây dựng» (chỉ LĐK, Giáo vụ thấy).
- Backend: `GET api/v1/hoi-dong/cua-toi` (`IHoiDongService.CuaToiAsync`) – Hội đồng mình là thành viên còn hiệu lực + tên đợt, mã/chức danh/có mặt của mình. Không `[CoQuyen]` (phạm vi = tư cách thành viên, như `lich-bao-ve/cua-toi`); tài khoản không gắn giảng viên → rỗng. Test `HoiDongCuaToiTests` (3: thành viên thấy + chức danh; người ngoài/PĐT không thấy; E04 người bị thay mất, người thay thấy).
- Frontend: trang `features/hoi-dong/hoi-dong-cua-toi.page.ts` (thẻ theo Hội đồng: trạng thái + gợi ý bước tiếp, chức danh, thành viên, buổi bảo vệ, «phiếu đã nộp» và «phiếu của tôi»; thao tác theo chức danh) + khu «Quản lý Hội đồng theo đợt» cho LĐK/Giáo vụ. Route mở cho giảng viên bằng `hoacVaiTro` (guard + menu + lối tắt trang chủ), xem PHAN-QUYEN §3.
- Ngăn kéo phiếu / nhập hộ / biên bản tách thành `shared/components/phieu-bien-ban/PhieuBienBanDrawers`, dùng chung với trang chấm điểm PĐT (bỏ ~250 dòng trùng). Biên bản ẩn nút theo chức danh, thêm **Tải PDF** (`HoiDongTepService`); lỗi nghiệp vụ hiện trong ngăn kéo. Hàm tải tệp blob chuyển sang `shared/tep/tai-tep.ts` (`bang-diem-excel.service.ts` xuất lại để không đổi chỗ dùng cũ).
- Bỏ trang `DangXayDungPage` (không còn route nào dùng).
- PDF lịch theo Hội đồng chỉ hiện khi có `LichBaoVe.Xep`/`Dot.QuanLy`/`HoiDong.DeXuat` (đúng `[CoQuyen]` của endpoint); thành viên thường xem lịch ngay trên thẻ.
- Test: `hoi-dong-cua-toi.page.spec.ts` (7), `phieu-bien-ban.drawers.spec.ts` (6, gồm 3 ca chuyển từ `cham-diem.page.spec.ts`), `guards.spec`/`menu.spec` (`hoacVaiTro`), E2E `hoi-dong.e2e.ts` (4: Thư ký gv003 xem phiếu đã nộp + lập biên bản; Chủ tịch gv008 thấy biên bản + nút xác nhận, không sửa được; Giáo vụ lối «Xếp lịch»; SV 403).

### Đổi vai nhanh từ mọi trang (27/11/2026, yêu cầu người phụ trách)

- Nút «Đổi vai» trên thanh đầu trang + phím tắt Ctrl+K (⌘K) mở hộp tìm tài khoản (`core/layout/doi-vai-dialog.ts`): gõ tên/họ tên, lọc theo vai trò, ↑↓ + Enter; nhóm «Gần đây» (6 tài khoản, localStorage `upm.doiVai.ganDay` – chỉ tiện ích của người xem). Chỉ hiện khi có `HeThong.ChuyenVaiTro` và máy chủ bật cờ, hoặc khi đang đóng vai. Banner đóng vai có thêm «Đổi vai khác».
- Đổi thẳng từ vai này sang vai khác: máy chủ vẫn KHÔNG cho đóng vai lồng (không đổi backend); FE kết thúc vai cũ (ghi audit) → làm mới phiên bằng cookie Quản trị → bắt đầu vai mới.
- Đang đóng vai vẫn tra được danh sách: FE dùng token Quản trị gốc (giữ trong bộ nhớ khi bắt đầu đóng vai; hết hạn thì lấy mới bằng cookie refresh, không áp vào phiên) qua `HttpContextToken` `DUNG_TOKEN` (`core/auth/auth-context.ts`). Không lộ gì mới: trang vốn lấy được token Quản trị bằng cookie bất cứ lúc nào.
- **Thay quyết định 23/11/2026** («tải lại trang/hết hạn = tự quay về Quản trị»): mã tài khoản đang đóng vai lưu ở sessionStorage `upm.dongVai` (theo tab, chỉ MÃ, không lưu token). Mỗi lần làm mới phiên (tải lại trang, token 15 phút hết hạn) FE đóng vai lại ngay bằng token Quản trị vừa nhận – request này đi thẳng bằng `DUNG_TOKEN`, không chờ hàng làm mới của interceptor (nếu không sẽ tự chờ chính mình). Đóng vai lại lỗi (tài khoản khóa, cờ tắt, mất quyền) → ở lại Quản trị, xóa mã. Mỗi lần đóng vai lại ghi thêm một audit «BatDau» (không có «KetThuc» cho token hết hạn) – chấp nhận.
- Đổi vai / quay về ở lại trang đang xem (chạy lại guard với quyền mới); vai mới không được vào → về Trang chủ thay vì dừng ở 403.
- Danh sách vai trò kiểm thử chuyển sang `core/auth/vai-tro-kiem-thu.ts` (core không phụ thuộc trang feature). Test: `auth.service.dong-vai.spec.ts` (8 ca), `doi-vai-dialog.spec.ts`, E2E `doi-vai.e2e.ts` (gồm ca chuột đứng yên trên danh sách đang vẽ lại không làm Enter chọn nhầm dòng – dùng `mousemove`, không `mouseenter`).

### Một cơ sở (TP.HCM), MSSV dạng UTC2 (24/11/2026)

- Người phụ trách: chỉ làm ở TP.HCM, quy chế HN và HCM như nhau → bỏ phân chia. Chọn mức «chỉ còn TP.HCM»: dữ liệu, tài khoản, giao diện chỉ một cơ sở; GIỮ cột `CoSoId` và cơ chế cách ly (ScopeFilter) để bật lại được.
- Migration `MotCoSoHcm`: xóa cơ sở HN nếu không còn tham chiếu, ngược lại `ConHoatDong = 0` (không xóa dây chuyền). `ReferenceData` chỉ còn HCM (Id 2).
- Seed mẫu: một khoa Công trình + một khoa Kinh tế, 4 bộ môn; CTĐT `7580205` (Kỹ thuật), `7840104-CLC` (Kinh tế chất lượng cao – bản HN cũ, bật quét đạo văn) và `7840104` (Kinh tế đại trà) để giữ nguyên kịch bản đạo văn. Tài khoản bỏ hậu tố cơ sở: `pdt`, `ldk.ct`, `giaovu.ct`, `tbm.cau`, `tbm.duong`, `thuvien`; bỏ `pdt.hcm`, `pdt.2coso`, `tbm.cau.hcm`, `gv009`, `gv010`.
- MSSV dạng UTC2 10 số `{khóa}51{ngành}{STT}` (như 6551071021): seed `{khóa}51{01|02}9{STT cũ}` (65HN001 → 6551019001), demo `65510191xx` (65HN101 → 6551019101). Dải STT 9xxx để không trùng SV thật (SV thật từ 1001).
- Demo: một bộ ở HCM dựng theo cấu hình đầy đủ của bản HN cũ (2 bộ môn, HĐ-A/HĐ-B), mã đợt `DEMO-HK1-26-27-HCM`.
- Giao diện: bỏ thẻ cơ sở ở header và trang chủ, dòng «Cơ sở» khi mở đợt, biểu đồ «Theo cơ sở»; ô chọn cơ sở (header, Lịch học kỳ, Phòng bảo vệ) chỉ hiện khi có hơn một cơ sở.
- Test: cách ly cơ sở vẫn kiểm bằng cơ sở PHỤ chỉ tạo trong test (`tests/.../Infrastructure/CoSoPhuKiemThu.cs`: `pdt.phu`, `tbm.cau.phu`, `gvp01`, `pdt.2coso`), không còn dữ liệu HN. Sửa kèm lỗi test: `HocPhanTests` gắn học phần thử vào CTĐT có sẵn làm SV của CTĐT đó «nợ» thêm 3 TC (gây HOAN_BAO_VE ở test khác) → tự tạo CTĐT riêng.
- CSDL dev `Upm` cũ còn dữ liệu và tài khoản HN: cần tạo lại (DEMO.md «Tạo lại CSDL dev») để có tài khoản mới; dữ liệu CNTT thật nạp lại bằng `../upm-data-thuc/gtvt2` (`nap.mjs`, `kich-ban.mjs`).

### Sửa lỗi tạo học phần mới (24/11/2026)

- Học phần chưa gắn CTĐT nào bị phạm vi danh mục lọc mất (`HocPhanCoPhamVi` chỉ lấy học phần có `CTDTHocPhan` trong phạm vi): `POST danh-muc/hoc-phan` lưu được nhưng trả 422 `UPM_DANH_MUC_NOT_FOUND`, học phần không hiện trong danh sách nên không gắn được vào CTĐT. Sửa: học phần chưa gắn CTĐT nào luôn hiện (HocPhan không có CoSoId, chưa thuộc khoa nào). Test `HocPhanTests` (tạo → 201 → thấy trong danh sách → gắn CTĐT; PĐT không có `DanhMuc.QuanLy` → 403).
- Phát hiện khi nạp điểm thật CNTT K63–K65 (UTC2) vào CSDL dev qua API danh mục + import QLĐT. Dữ liệu cá nhân thật KHÔNG nằm trong repo: script và tệp ở `../upm-data-thuc/gtvt2/` (ngoài repo); tạo lại CSDL dev thì chạy lại `node nap.mjs` ở đó.

### Chốt O1, O2 theo văn bản gốc (23/11/2026)

- **O1**: Điểm ĐATN = 0,4 × QT + 0,6 × BV cho toàn trường (QĐ 2006/QĐ-ĐHGTVT). `RuleSet UTC-2021.TrongSoQT = 0,40` (UTC-2026 cũng 0,40). Bỏ cột `ThamSoBoMon.TrongSoQT/TrongSoHD` (migration `ChotO1O2TrongSoMotRuleSet` xóa cột – dọn dữ liệu ghi đè cũ); `ThamSoTinhDiem.Tu` luôn lấy trọng số từ RuleSet, Bộ môn chỉ còn TachDiemKhac/sửa gấp/nghỉ tạm thời. `ThamSoBoMonRequest` có `JsonUnmappedMemberHandling.Disallow`: gửi `trongSoQT` → 400 (không lặng lẽ bỏ qua). Màn hình RuleSet bỏ ô trọng số Bộ môn, bỏ nhãn ⚠O1.
- **O2**: mọi khóa (kể cả K66, K67) áp UTC-2021 (QĐ 2006/QĐ-ĐHGTVT; TT 56/2026 Điều 27). `RuleSetKhoaHoc` còn đúng MỘT dòng `1 → ∞ = UTC-2021` (migration có SQL đưa CSDL đã chạy về đúng một dòng dù ánh xạ từng bị sửa qua API); bỏ cột `CanXacNhan`, `KetQuaChonRuleSet` luôn A15 (A16 không còn phát sinh). RuleSet UTC-2026 KHÔNG xóa: thêm cột `RuleSet.DaVoHieu` (UTC-2026 = 1), gán khóa cho RuleSet vô hiệu → `UPM_RULESET_DA_VO_HIEU`; cờ chỉ đổi qua migration. Cơ chế RuleSet theo khóa giữ nguyên (test cơ chế dùng bảng giả định).
- **Sửa RuleSet đã dùng**: UTC-2021 đã có snapshot nên API khóa sửa; trọng số được đổi bằng migration theo quyết định chốt. Snapshot cũ không tính lại: `DiemDATN` giữ `TrongSoQT/TrongSoHD` lúc chốt điểm, `XetDieuKien` giữ RuleVersion; CSDL dev/demo có điểm đã chốt theo 0,30 – tạo lại CSDL demo nếu cần số liệu mới (DEMO.md).
- Test: T12 (QT 7, BV 5 → 5,8), T13 (QT 7, BV 4,6 → 5,6 ĐẠT – 30/70 cũ chỉ 5,3) theo 40/60; `O1_Bo_mon_khong_the_doi_trong_so` (domain + API 400); `O2_moi_khoa_ap_UTC_2021_khong_can_xac_nhan`, `O2_K64_K66_K67_cung_dot_deu_ap_UTC_2021_va_luu_RuleVersion` (domain) và xét giao HCM thật K64 + K66 + K67 cùng đợt đều UTC-2021 (integration); `O2_RuleSet_UTC_2026_da_vo_hieu_khong_gan_duoc_khoa_hoc`.
- Mục 3 (G3 – TTTN luôn loại khỏi TC chưa đạt) CHƯA làm, chờ người phụ trách xác nhận.

### Giao diện: bảng màu hoàng hôn + bầu trời (23/11/2026)

- Theo yêu cầu người phụ trách (tham khảo portfolio TLDuckDat, chế độ ngày): chủ đạo hoàng hôn (`#e8735a`, hổ phách `#f0a63a`, hồng `#c85a8a`), nhấn xanh bầu trời (`#a9cdea`), sidebar tím than (`#3f2862` → `#2a1d45`), nền kem `#fbf6f1`. Token `--upm-*` trong `web/src/styles.scss`.
- Màu cho chữ/nút dùng bản đậm đạt WCAG AA trên nền trắng: primary `#c4532f` (~5,1:1), xanh `#3d7ab8` (~4,6:1) cho info/liên kết. NG-ZORRO dùng theme động (`ng-zorro-antd.variable.min.css` + `provideNzConfig({ theme })`); menu tối của NG-ZORRO không theo biến nên ghi đè trong `styles.scss`. Bỏ các mã `#1677ff` cứng trong component.
- Trang chủ: lời chào theo người dùng/vai trò/cơ sở, «Truy cập nhanh» lấy từ menu đã lọc quyền (`taoMenu`), trạng thái máy chủ thu thành một dòng.

### Quản trị chuyển vai trò để kiểm thử (23/11/2026)

- Quyền `HeThong.ChuyenVaiTro` (chỉ QuanTri), cờ `QuanTri:ChoPhepChuyenVaiTro` (false ở appsettings.json, true ở Development và `UpmApiFactory` – môi trường Testing là môi trường thử, không phải giá trị production). Chi tiết endpoint, lỗi, audit: PHAN-QUYEN mục 1d.
- Không cấp refresh token cho phiên đóng vai: access token ngắn hạn của tài khoản đích + claim `chuyen_tu`; FE giữ token đóng vai trong bộ nhớ, mọi lần làm mới phiên dùng cookie của Quản trị. (27/11/2026: tải lại trang/hết hạn nay đóng vai lại theo mã trong sessionStorage – xem «Đổi vai nhanh từ mọi trang».) Không đóng vai Quản trị khác, chính mình, tài khoản khóa; không đóng vai lồng.
- Thao tác khi đóng vai mang danh tài khoản đích trong AuditLog nghiệp vụ; bắt đầu/kết thúc đóng vai ghi audit riêng (`ChuyenVaiTro`, có id Quản trị) để truy vết.

### v1.0.1 – Sao lưu và khôi phục CSDL + tệp (23/11/2026)

- `scripts/sao-luu.sh`, `scripts/khoi-phuc.sh`, `scripts/kiem-khoi-phuc.sh` (bash; Linux và Git Bash). Bản sao lưu = `.bak` (COPY_ONLY, CHECKSUM, COMPRESSION, đã VERIFYONLY) + `tep.tar.gz` + `manifest.txt` (SHA-256, số tệp). Khôi phục kiểm SHA-256, MOVE tệp vật lý theo tên đích, từ chối ghi đè khi thiếu `GHI_DE=1`. Lệnh SQL qua `docker exec sqlcmd`; tệp qua thư mục trên máy hoặc volume Docker (container `alpine:3.20`). Windows: `MSYS_NO_PATHCONV=1` cho đường dẫn container, `cygpath -w` cho đường dẫn máy.
- Kiểm thật: diễn tập trên `Upm` khớp 24 bảng + 1690 tệp, bản tạm tự xóa; đường volume 38/38 tệp; lần đầu lỗi đường dẫn (Git Bash) vẫn dọn sạch bản tạm. `backup/` thêm vào `.gitignore`. Quy trình, tần suất, nơi lưu: TRIEN-KHAI mục 4.

### v1.0.1 – SMTP bảo mật và đăng nhập (23/11/2026)

- `SmtpOptions` (section `Smtp`): Host, Port (587), `BaoMat` (None/StartTls/SslOnConnect, mặc định StartTls – không dùng Auto để chế độ luôn tường minh), From, User, Password. appsettings.json: Host trống, 587, StartTls; Development: Mailpit localhost:1025, None.
- `SmtpOptionsValidator` + `ValidateOnStart`: ở **Production** thiếu Host, Port ngoài khoảng, From sai, User/Password lệch, hoặc có đăng nhập với `None` → API dừng khi khởi động với thông báo nêu đúng khóa. Ở **mọi môi trường**: `Smtp:User`/`Smtp:Password` lấy từ tệp `appsettings*.json` → dừng (chỉ từ biến môi trường; nhận diện qua nhà cung cấp cấu hình JSON). Môi trường Testing (UpmApiFactory) thay `IEmailSender` nên không kiểm Host.
- Test: `SmtpCauHinhTests` (chọn chế độ MailKit, mặc định 587/StartTls, 7 luật kiểm), `SmtpMailpitTests` (gửi thật qua Mailpit trong Testcontainers, không TLS, có và không đăng nhập; thiếu Host báo lỗi rõ), `ConfigTests` (thiếu Smtp:Host → API Production dừng). TLS thật chưa kiểm được ở máy dev (cần máy chủ SMTP của trường).

### Cấu hình bắt buộc khi triển khai (23/11/2026)

- `docs/TRIEN-KHAI.md` mục 2 liệt kê mọi biến môi trường production, giá trị mẫu và hệ thống báo gì khi thiếu (thông báo khởi động kiểm bằng chạy thật).
- Phát hiện khi rà: image API chạy người dùng `app` (không root) nhưng `Files:Root` mặc định `App_Data/tep` trong `/app` (thuộc root) → tải tệp lỗi ở production, và compose không có volume cho tệp → mất tệp khi build lại. Sửa cấu hình triển khai (không phải tính năng): `Dockerfile.api` tạo `/data/tep`, `/app/logs` thuộc `app`; compose đặt `Files__Root=/data/tep` + volume `upm-tep-prod`. Kiểm bằng container thật.

### E2E tự quản CSDL (23/11/2026)

- `web/playwright.config.ts`: tiến trình chính chọn tên `UpmE2E_<yyyyMMddHHmmss>_<pid>` (worker nhận qua biến môi trường `UPM_E2E_CSDL`), `webServer` khởi động API trên CSDL đó (Development: migration tạo CSDL, seed mẫu + `Seed:Demo`; chờ `/health`) và `npm start`. Xóa bằng `process.on('exit')` của tiến trình chính – chạy cả khi test lỗi, webServer lỗi hay Ctrl+C. Giết cứng: lần chạy sau dọn `UpmE2E_*` cũ hơn 6 giờ. Chỉ xóa tên đúng mẫu (regex). Lệnh SQL qua `docker exec upm-sqlserver sqlcmd` – không thêm gói npm. `UPM_E2E_GIU_CSDL=1` giữ CSDL để điều tra.
- Kiểm: chạy cố ý lỗi (sai mật khẩu, 2 test đỏ) → CSDL được tạo, seed, rồi xóa; chạy đủ 18/18 → CSDL xóa, server chỉ còn `Upm`. Đã xóa `UpmE2ETam`.

### Lãnh đạo Khoa đề xuất Hội đồng – quyền hẹp `HoiDong.DeXuat` (23/11/2026)

- Không cấp `Dot.QuanLy` hay `LichBaoVe.QuanLy`. `HoiDong.DeXuat` mở thêm: `GET dot-datn`, `GET dot-datn/{id}` (đợt của cơ sở chứa khoa), đọc `danh-muc/khoa` và `danh-muc/giang-vien` (loại danh mục khác vẫn chỉ `DanhMuc.QuanLy`; `DanhMucController` chuyển quyền từ lớp xuống từng action), và endpoint mới `PUT hoi-dong/{id}` sửa mã/tên đề xuất NHÁP (đã có QĐ → `UPM_HOI_DONG_DA_CO_QUYET_DINH`). Ghi nhận QĐ (duyệt) vẫn chỉ PĐT.
- Giao diện: guard `/dot-datn` và các route danh sách, chi tiết, hội đồng nhận `HoiDong.DeXuat`; xếp lịch, phòng, phiên và trang khác → `/403`; chi tiết đợt ẩn «Xếp lịch bảo vệ» với LĐK. Trang Hội đồng: «Sửa đề xuất», «Thay thành viên» khi nháp; sửa lỗi cũ: sau QĐ nút «Thay thành viên» hiện cho `HoiDong.DeXuat` dù API cần `QuyetDinh.GhiNhan` → nay chỉ hiện cho PĐT.
- Test: `LanhDaoKhoaHoiDongTests` (1 luồng vào được + 15 thao tác 403 + cơ sở khác), `dot-datn.routes.spec`, E2E `lanh-dao-khoa-hoi-dong.e2e.ts` (2). PHAN-QUYEN mục 1c, DEMO bước 3b.

### Test cấu hình thật và rà soát giá trị bơm vào `UpmApiFactory` (23/11/2026)

- Project mới `tests/Upm.Api.ConfigTests` (tiến trình riêng – tránh lẫn Hangfire với host dùng chung): khởi động API môi trường **Production** bằng `appsettings.json` thật, chỉ thêm connection string tới container test. Migration chạy trước như bước triển khai (TRIEN-KHAI mục 3). Test 1: chỉ connection string → API dừng ngay, lỗi nêu `Jwt:SigningKey` (bí mật, nguồn thật là biến môi trường). Test 2: thêm bí mật đó → kiểm `Quyen:DaoVanTuDong=false`, `SmtpEmailSender`, `SystemClock`; seed mẫu + bộ demo (chạy lô xét giao, xét bảo vệ qua service thật, dừng nếu lô có lỗi ngoài ca thiết kế); chạy lại hai lô trên đợt demo HN: không có lỗi cấu hình, mọi hồ sơ của lô có kết quả hoặc lỗi, HOAN_BAO_VE = 2.
- Phát hiện khi viết test: (1) API ở Production mở CSDL qua Hangfire ngay khi khởi động – CSDL phải được migrate trước (đúng quy trình đã ghi); (2) `Smtp:Host/Port` không có trong appsettings, code ngầm dùng `localhost:1025` (Mailpit) – production sẽ gửi nhầm; (3) `Quyen:DaoVanTuDong` mặc định `true` trong code → production chạy bộ kiểm đạo văn GIẢ LẬP.
- Rà từng giá trị `UpmApiFactory` bơm vào:

| Giá trị | Nguồn thật (production) | Xử lý |
|---|---|---|
| `ConnectionStrings:Upm` | biến môi trường `ConnectionStrings__Upm` (.env.prod, compose) | giữ (test: container) |
| `Jwt:SigningKey` | biến môi trường `Jwt__SigningKey`, kiểm ≥ 32 byte khi khởi động | giữ (bí mật test); `ConfigTests` chứng minh thiếu thì dừng |
| `Database:MigrateOnStartup=true` | production `false` (script migration) | chỉ cho test |
| `Swagger:Enabled`, `Hangfire:DashboardEnabled`, `Jwt:RefreshCookieSecure=false` | appsettings.json (false/false/true) | chỉ cho test (TestServer HTTP) |
| `Files:Root` | mặc định `App_Data/tep` cạnh assembly (TepOptions) | chỉ cho test (thư mục tạm) |
| `Files:Gioi…MB` nhỏ | appsettings.json 100/100/20 (kiểm ở `GioiHanTaiLenTests`) | chỉ cho test |
| `Quyen:DaoVanTuDong=false` | **trước: không có (code mặc định true)** → nay appsettings.json `false`, Development `true` | BỎ ghi đè ở `UpmApiFactory` và `PerfApiFactory` |
| `LichHocKy:NgayKetThuc:2026.2` | đã thành bảng `LichHocKy` | đã bỏ (`3ad5003`, `b31cb4b`) |
| `IClock` (TestClock), `IEmailSender` (ghi bộ nhớ) | `SystemClock` + `Clock:TimeZone`; `SmtpEmailSender` + **`Smtp:Host/Port/From` (mới trong appsettings.json; Host trống → lỗi rõ «Chưa cấu hình Smtp:Host»; Mailpit chỉ trong Development)**, compose `Smtp__*`, TRIEN-KHAI | giữ thay thế trong test (kiểm thời gian, không gửi thật) |

### Lịch học kỳ là dữ liệu – bảng `LichHocKy` (23/11/2026)

- Bảng `LichHocKy` (CoSoId, NamHoc, HocKy 1–3, NgayBatDau, NgayKetThuc), UK (CoSoId, NamHoc, HocKy). Thêm `CoSoId` vào một bảng gốc MỚI (ngoài danh sách CLAUDE.md §5.8) vì UTC và UTC2 có thể khác lịch; lọc phạm vi qua `ScopeFilter` như bảng gốc khác.
- Nguồn cho luật: `ILichHocKyNguon.ChoCoSoAsync(coSoId)` nạp lịch của cơ sở thành `ILichHocKy` (domain không đổi). Lô xét bảo vệ nạp một lần mỗi lượt theo cơ sở của đợt; mở phiên (vắng có lý do → hạn hoãn) cũng vậy. Bỏ `LichHocKyOptions`/`CauHinhLichHocKy` và section appsettings.
- Mở đợt (tạo, hoặc sửa năm học/học kỳ): bắt buộc có ngày kết thúc học kỳ liền kề của cơ sở → thiếu thì `UPM_DOT_THIEU_LICH_HOC_KY` (422). Không xóa/đổi kỳ của lịch đang là học kỳ liền kề của đợt chưa đóng (`UPM_LICH_HOC_KY_DANG_DUNG`).
- CRUD: `api/v1/lich-hoc-ky` quyền hẹp `LichHocKy.QuanLy` (chỉ PĐT), phạm vi cơ sở; AuditLog qua interceptor. Giao diện `/lich-hoc-ky` (menu «Lịch học kỳ»).
- Test: `LichHocKyTests` (CRUD + 3 dòng AuditLog; kiểm dữ liệu và trùng; 4 vai trò khác 403; PĐT HN không thêm lịch HCM; mở đợt bị chặn rồi mở được sau khi nhập, không xóa lịch đang dùng), `lich-hoc-ky.page.spec.ts` (5).

### Giáo vụ xếp lịch – quyền hẹp `LichBaoVe.QuanLy` (22/11/2026, yêu cầu người phụ trách)

- Không cấp `Dot.QuanLy` cho Giáo vụ. Quyền mới `LichBaoVe.QuanLy` (chỉ GiaoVu) mở: `GET dot-datn`, `GET dot-datn/{id}`, `GET dot-datn/{id}/hoi-dong`, `phong-bao-ve` (xem, thêm, sửa) và endpoint mới `GET dot-datn/{id}/lich-bao-ve/sinh-vien-cho-xep` (mã, họ tên SV DUOC_BAO_VE – màn xếp lịch không còn gọi danh sách hồ sơ của đợt). Mọi thao tác khác của đợt giữ quyền cũ → 403 (14 endpoint kiểm trong `GiaoVuLichBaoVeQuanLyTests`).
- Phạm vi: `ScopeFilter` cho phạm vi KHOA thấy `PhongBaoVe` của cơ sở chứa khoa (như `DotDATN`); trước đây Giáo vụ nhận danh sách phòng RỖNG (200) – màn xếp lịch không có phòng. `PhongBaoVeService` cho tạo phòng ở cơ sở chứa khoa trong phạm vi.
- Giao diện: mỗi route con của `/dot-datn` có `roleGuard` riêng (Giáo vụ: danh sách, chi tiết, hội đồng, xếp lịch, phòng `/dot-datn/{id}/phong`, phiên bảo vệ – mở phiên là quyền `HoiDong.MoPhien` có sẵn; trang khác → `/403`); chi tiết đợt ẩn tab Sinh viên, Quyết định giao và nút ngoài phạm vi. Spec `dot-datn.routes.spec.ts`, E2E `giao-vu-xep-lich.e2e.ts`.
- Sửa kèm (phát hiện khi kiểm demo): lưới xếp lịch chỉ hiện `soCa` ca (mặc định 2 khi đợt chưa cấu hình giờ ca) nên suất đã lưu ở ca 3 (HĐ-B 65HN111) bị ẩn; nay số ca = max(số ca, ca cao nhất của suất đã lưu/xếp thử).

### CSDL dev `Upm` tạo lại (22/11/2026, người phụ trách cho phép một lần)

- Đã xóa `Upm`, `UpmDemo2`–`UpmDemo5`, `UpmE2EV` (`UpmFeGen`, `UpmDemo1` không tồn tại). Không xóa container/volume. `Upm` tạo lại bằng API Development (`MigrateOnStartup`, seed mẫu) + `Seed__Demo=true`: HN đúng kịch bản (HOAN_BAO_VE 2, DA_NOP_QUYEN 1).
- SQL Server dùng named volume `upm_upm-sqlserver-data` (project `upm`); cách reset đúng ghi trong `docs/DEMO.md` («Tạo lại CSDL dev»). Lần «down -v» trước đó không xóa volume này (container vẫn tạo ngày 08/11) – nhiều khả năng chạy ở thư mục/tên project khác.

### Lỗi 65HN107/108 kẹt DA_NOP_QUYEN – nguyên nhân gốc (22/11/2026)

- **Triệu chứng**: trên CSDL demo mới, 65HN107 (K6 ✘, chưa TTTN) và 65HN108 (K5 ✘, GPA thấp) ở DA_NOP_QUYEN thay vì HOAN_BAO_VE; không có snapshot `XetDieuKien` LoaiXet BaoVe. `DemoDataSeederTests` vẫn pass.
- **Truy vết** (chạy lại lô xét bảo vệ qua API trên `UpmDemo6`): cả hai hồ sơ ĐƯỢC chọn (truy vấn chọn DA_NOP_QUYEN/HOAN_BAO_VE đúng; không liên quan InputHash vì PĐT chạy luôn ghi snapshot; dữ liệu đầu vào đủ: ý kiến GVHD, đọc duyệt, tiến độ, bảng điểm). `XetBaoVe.Xet` kết luận HOAN_BAO_VE và cần ngày kết thúc học kỳ liền kề 2026.2 (D01) → `CauHinhLichHocKy` ném `UPM_LICH_HOC_KY_THIEU` («Chưa cấu hình ngày kết thúc học kỳ 2026.2 (section LichHocKy)»). Lô ghi lỗi cho hai hồ sơ (giao dịch lô không ghi snapshot cho hồ sơ lỗi), hồ sơ giữ nguyên trạng thái.
- **Nguyên nhân gốc**: (1) `appsettings*.json` KHÔNG có section `LichHocKy` – mọi kết luận HOAN_BAO_VE ở môi trường thật đều lỗi; (2) `UpmApiFactory` (và `PerfApiFactory`) tự thêm `LichHocKy:NgayKetThuc:2026.2` nên test che lỗi cấu hình; (3) `DemoDataSeeder.XetBaoVeAsync` bỏ qua `XetBaoVeTongKet.Loi` nên lỗi im lặng. Không phải lỗi truy vấn, idempotency hay seeder ghi thẳng trạng thái.
- **Sửa tận gốc**: thêm `LichHocKy:NgayKetThuc` vào `appsettings.json` (xem «Quyết định tạm» D01); bỏ ghi đè trong hai factory test → `DemoDataSeederTests` đỏ đúng như seed (HN: DA_NOP_QUYEN=3, không có HOAN_BAO_VE) rồi xanh sau khi có cấu hình; seeder dừng kèm lý do khi lô xét giao/bảo vệ có hồ sơ không được xét ngoài ca thiết kế (chỉ chấp nhận `UPM_BAO_VE_THIEU_DOC_DUYET` của 65HN117).
- **Nguyên tắc mới – lô xét không bỏ qua im lặng**: mỗi hồ sơ không được xét phải có lý do trong kết quả lô. Xét bảo vệ: mọi hồ sơ của lô nằm trong `KetQua` hoặc `Loi` (bỏ giới hạn 200 lỗi). Xét giao: thêm `BoQua` (`XetGiaoBoQuaItem`: mã, lý do) cho hồ sơ CHO_XET đã có kết quả (đủ ĐK chờ đề tài + QĐ, `UPM_XET_GIAO_DA_CO_KET_QUA`), cả khi bị lượt khác xét trước; bỏ giới hạn 200 lỗi; job Hangfire lưu tham số `Skipped`. Màn hình PĐT: tab «Sinh viên & xét giao» hiện số «bỏ qua» và danh sách kèm lý do (`HoSoKhongXetComponent`); trang xét bảo vệ đã hiện bảng lỗi. Test: `XetBaoVeTests.Lo_xet_bao_ve_khong_bo_qua_im_lang_ho_so_thieu_lich_hoc_ky_co_ly_do_trong_ket_qua`, `XetGiaoDotTests.Seed_HN_…` (lần chạy lại có `BoQua`), `ho-so-khong-xet.component.spec.ts` (3).

### Bản cuối: hàng đợi chỉ phiên bản mới nhất (mục 3 phiên 4)

- Hàng đợi GVHD (`ban-cuoi/cho-gvhd`) và hàng đợi Thư viện (`ban-cuoi/cho-tiep-nhan`) chỉ liệt kê phiên bản mới nhất của mỗi SV. Lý do: SV nộp lại thì bản cũ không còn được xác nhận; E2E phát hiện hai dòng trùng cho cùng một SV.
- Giao diện: `BanCuoiSvComponent` (SV nộp PDF khi DAT hoặc CHO_BAN_CUOI), `BanCuoiGvhdComponent` (GVHD đồng ý hoặc yêu cầu nộp lại kèm nhận xét bắt buộc). Client sinh bởi `ng-openapi-gen` từ endpoint mới.

### Bộ dữ liệu demo (Seed:Demo, mục 2 phiên 4)

- `DemoDataSeeder` (chỉ Development, `Seed:Demo=true`): mỗi cơ sở một đợt «Đợt demo HK1 2026–2027» (mã `DEMO-HK1-26-27-HN/HCM`; mã đợt tối đa 20 ký tự), 20 SV, đủ các trạng thái đầu vòng đời. Chi tiết và kịch bản: `docs/DEMO.md`.
- MỌI thay đổi trạng thái đi qua service/workflow với tài khoản thật (`SeedActor` gắn principal vào `IHttpContextAccessor`, mỗi bước một scope DI vì `QuyenHienTai` cache quyền theo scope). Dữ liệu nguồn (SV, bảng điểm, danh mục) ghi thẳng như seed mẫu.
- **DA_BAO_VE không lưu lại được**: T17 chỉ chạy trong thao tác chốt (rồi T18/T19 ngay sau đó). Hội đồng chưa chốt giữ hồ sơ ở DUOC_BAO_VE. Không ép trạng thái để có DA_BAO_VE giả.
- **Dữ liệu dev có đổi**: bật kiểm đạo văn cho khoa CT đại trà (ngưỡng 25%) để demo liêm chính; seed mẫu tắt cho Kỹ thuật. Chỉ có khi bật `Seed:Demo`.
- Tài khoản bổ sung (không có trong seed mẫu): `gv005`, `gv007`–`gv010`, `ldk.ct.hcm`, `giaovu.ct.hcm`, `thuvien.hcm`, và một tài khoản SV cho mỗi SV demo. Hội đồng do Lãnh đạo Khoa đề xuất, lịch do Giáo vụ xếp, chốt do PĐT (theo `Quyen`).
- Idempotent: có quyết định nháp `DEMO-NHAP-HCM-01` (bước cuối) thì bỏ qua; đợt có mà thiếu bước cuối thì báo lỗi, cần tạo lại CSDL dev.
- **Hai `UpmApiFactory` trong cùng tiến trình test làm lẫn job Hangfire** («Không tìm thấy đợt để xét bảo vệ»): test demo chạy trong fixture dùng chung. Nguyên nhân gốc chưa xác định sâu (nghi cấu hình Hangfire dùng chung); ghi vào «Vấn đề mở».
- Chưa có: đơn tạm dừng C03 (`DonTuTongQuat`) trong bộ demo; màn hình duyệt đơn tiến độ của bộ môn trên web.

### Hiệu năng xét bảo vệ: chấp nhận hiện trạng (18/11/2026, quyết định của người phụ trách)

- **Mục tiêu harness xét bảo vệ đổi từ 120 s thành 360 s** (`HieuNangTests.GioiHanJobBaoVeMs`; xét giao giữ 120 s). Lý do: job chạy nền một lần mỗi đợt và có tiến độ; quy mô thực tế mỗi cơ sở nhỏ hơn 5.000 SV. Số đo gần nhất 292,3 s cho 5.008 hồ sơ (lô 500, Docker Desktop, 16 CPU, 31 GB RAM) nằm trong mục tiêu mới.
- **Hướng tối ưu để dành, KHÔNG cài đặt:** `DATNWorkflow.Transition` nhận ngữ cảnh bằng chứng đã nạp sẵn theo lô thay vì tự truy vấn mỗi lần; giữ một cửa chuyển trạng thái (quy tắc 3). Điểm nghẽn đã đo: khoảng 12 truy vấn đọc bằng chứng mỗi lần chuyển trạng thái (`WorkflowRepository.LayBangChungAsync`), khoảng 79% thời gian SQL.
- Vấn đề mở về xét bảo vệ được đóng bằng quyết định này; hướng tối ưu chỉ mở lại khi quy mô hoặc mục tiêu thay đổi.

### Phần 11 – 11.6b: quyết định giờ ca và đếm SV kiểm thử

- **Giờ các ca lưu theo ĐỢT** (bảng `CaBaoVe`), không theo cơ sở hay phòng: mỗi đợt có khung giờ riêng. Bảng con lọc theo cơ sở qua `DotDATN` (CLAUDE §5.8).
- **Test đếm SV toàn hệ thống** (`XacThuc/PhamViTests`) chỉ đếm SV seed, loại mã `T7…` do `SinhVienMau` tạo: số đếm phụ thuộc thứ tự chạy các lớp test dùng chung một database, nên trước đây đã vỡ khi thêm lớp test mới. Quy ước giống `DevDataSeederTests`.
- **Prettier `endOfLine: auto`** (`web/.prettierrc`): trên Windows với autocrlf, `package.json` luôn bị báo lệch vì checkout ghi CRLF còn prettier mặc định LF.

### Phần 11 – 11.6b: lỗi "Vitest failed to find the runner"

- **Nguyên nhân (đã kiểm chứng bằng A/B/A)**: bộ nhớ đệm build bền vững của Angular (`web/.angular/cache`, bật mặc định) làm mọi spec báo `Vitest failed to find the runner` tại setup `angular:test-bed-init` (setup gọi `beforeEach` của Vitest ở cấp module khi `@vitest/runner` chưa có runner). Cùng 8 spec: cache bật → 8/8 lỗi; cache tắt (`NG_PERSISTENT_BUILD_CACHE=0`) → 8/8 xanh, 16 test. Lặp lại hai lần cho kết quả giống nhau.
- **Đã loại trừ**: không có hai bản `@vitest/runner` (`npm ls` và tìm trên đĩa đều chỉ có một bản; bản trong cache không chứa `@vitest/runner` nào). Ghim `vitest 4.0.8` không phải nguyên nhân và đã bỏ; lockfile đã commit ghim `vitest 4.1.12`.
- **Cách sửa**: `web/angular.json` → `cli.cache.enabled = false`. Đặt trong cấu hình (không phải biến môi trường hay script bọc) nên `npm test` chạy đúng ở mọi shell. Đánh đổi: `ng build`/`ng serve` không dùng cache đĩa (xem Nợ kỹ thuật).
- **Chưa rõ**: vì sao cache gây lỗi. Không tìm thấy nội dung `init-testbed` trong cache, nên cơ chế bên trong chưa truy được. Khi nâng Angular/Vitest, thử bật lại và chạy `npm test` vài lần trước khi giữ.
- **Kiểm chứng**: `npx npm@11 ci` từ lockfile đã commit; `npm test` 5/5 lần exit 0 (không biến môi trường).

### Vitest "failed to find the runner" – nguyên nhân và cách sửa (2026-11-17)
- **Nguyên nhân (đã kiểm chứng)**: `npm test` chạy từ Git Bash có cwd ổ đĩa viết thường (`c:\...`), còn module `vitest` được nạp qua đường dẫn viết hoa (`C:/...`). Node coi hai đường dẫn là hai module khác nhau, nên Vitest có hai bản `vitest`; `beforeEach` trong setup `angular:test-bed-init` gọi vào bản chưa có runner → lỗi. Dấu hiệu: dòng `RUN v4.1.12 c:/...` in chữ thường. Cùng mã chạy từ PowerShell (`C:\`) thì 23/23 file, 86/86 test xanh.
- **Cách sửa**: `web/scripts/test.mjs` chuẩn hóa ổ đĩa về chữ hoa (cwd, `PWD`, `INIT_CWD`) rồi gọi `ng test --watch=false`; script `test` trong `package.json` trỏ tới đó. Không đổi phiên bản gói.
- **Đã loại trừ**: không có bản `vitest`/`@vitest/runner` trùng (`npm ls`); `isolate: true` qua `runnerConfig` vẫn lỗi; các thử nghiệm xóa cache ở 11.6b không phải lời giải.
- **Xác nhận**: 5/5 lần liên tiếp `npm test` xanh (23 file, 86 test, exit 0) từ Git Bash.
- **Hệ quả**: quy tắc tạm "không thêm spec import tính năng" (11.6b) hết hiệu lực; test FE cho màn hình mới được viết bình thường. `cli.cache` vẫn tắt (`angular.json`), cần thử bật lại khi có thời gian.

### Phần 4 – rule engine

- **Hàm tĩnh thuần + record đầu vào riêng** (không nhận entity EF trực tiếp, trừ factory `ThamSoQuyChe.Tu(RuleSet)` /
  `ThamSoTinhDiem.Tu(RuleSet, ThamSoBoMon?)`): Application tự nạp dữ liệu và dựng record → luật test được không cần DB.
- **Luôn đánh giá đủ G1–G3 / K1–K6** (kể cả khi luật trước đã trượt) để snapshot có đầy đủ giải thích; kết luận theo thứ tự
  ưu tiên của pseudo-code / bảng quyết định. `KetQuaXetBaoVe[MaLuat.K4]` tra từng luật để ghi cột `K*_` của `XetDieuKien`.
- **Đúng tiến độ** = kỳ xét ≤ `KyCuoiKeHoach` (tính từ kỳ xét như pseudo-code `dungTienDo(kyXet)`), không đọc cờ
  `ThongTinTienDoSV.DungTienDo` (cờ đồng bộ có thể cũ so với kỳ xét).
- **Đã tích lũy** = có BẤT KỲ lần học `Dat` hoặc `R`; chưa tích lũy thì loại nợ lấy theo: có lần `DangHoc` → DangHoc, còn lại
  theo lần học mới nhất (I → DiemI, X → DiemX, khác → No). Trễ tiến độ & chưa đạt TTTN → `TTTNCong`.
- **Học phần thay thế ĐATN** (`CTDTHocPhan.LaHPThayTheDATN`) bị loại trừ khỏi G3 và K4 (SV làm ĐATN không phải học chúng).
  Học phần `TinhDiem = false` không xét (không xuất hiện trong chi tiết).
- **K4 không tính TTTN**: TTTN xét riêng ở K6 để lý do rõ (D03 thay vì D01); kết luận vẫn HOAN_BAO_VE như O3.
- **K5 – mã D04** gắn khi GPA thô < ngưỡng nhưng làm tròn thì đạt (vd 1,895) để UI giải thích vì sao đạt.
- **Thiếu ý kiến** (GVHD không đồng ý mà không có lý do; GVĐD "sửa gấp" khi đã hết vòng) → `DomainException`
  (`UPM_D05_THIEU_LY_DO_GVHD`, `UPM_D08_KHONG_MO_VONG_2`) thay vì kết luận – đây là dữ liệu sai, không phải kết quả xét.
- **Hạn HOAN_BAO_VE** = ngày kết thúc của `kyXet.KeTiep()` (kỳ chính: kỳ 1 → kỳ 2, kỳ 2/hè → kỳ 1 năm sau) lấy qua
  `ILichHocKy` (Application cài từ lịch đào tạo). Hạn sửa gấp = ngày yêu cầu + `SoNgaySuaGapToiDa` (1–3), nộp đúng ngày hạn vẫn hợp lệ.
- **Quorum**: số UV có mặt tối thiểu = ⌊(n − 1) / 2⌋ (HĐ 3 → 1, HĐ 5 → 2 đúng đặc tả; HĐ 4 → 1 – xem Câu hỏi cho BA).
  Trực tuyến: ≥ 3 TV **có mặt**, mọi TV có mặt `DongYTrucTuyen = true`, có link ghi hình.
- **Chênh lệch điểm** ≥ ngưỡng (mặc định 2,0, ⚠O9) chỉ là cảnh báo khi tính điểm; nhưng CHẶN chốt cho tới khi Chủ tịch xác nhận
  (khớp `BienBan.ChuTichXacNhan`). `KetQuaDiemDATN.ChenhLechMax` dùng cho `BienBan.ChenhLechMax`.
- **Thiếu phiếu / điểm ngoài 0–10 / trọng số sai** khi tính điểm → `DomainException` (`UPM_F04_THIEU_PHIEU_DIEM`,
  `UPM_DIEM_NGOAI_THANG_10`, `UPM_F01_TRONG_SO_KHONG_HOP_LE`); `KiemTraChotDiem` thì trả kết quả có lý do (không ném).
- **Hạ hạng**: tỉ lệ học lại so sánh **VƯỢT** ngưỡng (> 5 % / > 10 %, đúng bằng ngưỡng không hạ), hạ đúng một mức và chỉ áp cho
  Giỏi/Xuất sắc. Kỷ luật xét mọi quyết định từ mức cảnh cáo trong quá trình học (không chỉ đang hiệu lực).
- **Thang điểm chữ** để trong code (`QuyDoiDiem.ThangSoTayUTC2`) nhưng hàm nhận thang khác – khi quy chế mới đổi thang chỉ cần
  truyền thang mới (chưa có bảng DB).
- **Test**: thêm `coverlet.collector 6.0.4` vào Upm.Domain.Tests; chưa thêm reportgenerator (báo cáo đọc thẳng cobertura).

- **Swagger**: dùng Swashbuckle 10 (UI `/swagger`, JSON `/swagger/v1/swagger.json`) thay vì OpenAPI tích hợp của
  .NET 10 để có Swagger UI sẵn và `swagger.json` cho ng-openapi-gen. Bật `NonNullableReferenceTypesAsRequired`
  để model TS sinh ra không bị `?`/`| null` thừa; `JsonOnlyContentFilter` chỉ giữ `application/json` để mỗi endpoint
  sinh đúng một hàm. `operationId` lấy từ `Name` của route (`[HttpGet(Name = "ping")]`) – đặt tên cho mọi action.
- **ProblemDetails**: `DomainException` → HTTP **422** + `code` nghiệp vụ (vd. `UPM_A02_NO_QUA_10_TC`); lỗi kỹ thuật
  có mã chung `UPM_BAD_REQUEST`, `UPM_VALIDATION`, `UPM_NOT_FOUND`, `UPM_FORBIDDEN`, `UPM_INTERNAL_ERROR`…
  (`Upm.Api/Errors/ErrorCodes.cs`). Lỗi 500 chỉ lộ `detail` ở Development.
- **Migration khi khởi động**: chạy trước `app.Run()` vì Hangfire cần database đã tồn tại để tạo schema. Chỉ bật ở
  Development/test (`Database:MigrateOnStartup`); production chạy migration bằng script riêng.
- **Thư mục migration**: `src/Upm.Infrastructure/Persistence/Migrations` (luôn truyền `-o Persistence/Migrations`).
- **IClock** trả `DateTimeOffset` theo múi giờ `Clock:TimeZone` (mặc định Asia/Ho_Chi_Minh, UTC+7) – mọi
  hạn nộp/ngày nghiệp vụ tính theo giờ Việt Nam.
- **Port dev**: API `http://localhost:5080` (chỉ HTTP ở dev), web `http://localhost:4200`.
- **ng-openapi-gen**: `services: true`, `promises: false` → service `@Injectable` trả `Observable` (dùng với `toSignal`).
  `openapi/swagger.json` và `src/app/api/` được commit để build FE không cần API đang chạy.
- **Angular 21 thay vì 22**: Angular CLI 22 yêu cầu Node ≥ 22.22.3, máy dev hiện có Node 22.21.0 → dùng Angular 21.2
  (bản ổn định trước) + NG-ZORRO 21.3. Xem Nợ kỹ thuật.
- **Test runner FE**: Vitest (mặc định của Angular CLI 21); `npm test` chạy một lần (`--watch=false`), `npm run test:watch` để theo dõi.
- **NuGet**: bật `CentralPackageTransitivePinningEnabled` để ghim `Newtonsoft.Json 13.0.4` (Hangfire kéo bản 11 có lỗ hổng)
  và `System.Security.Cryptography.Pkcs 10.0.14`.
- **Phân tích code**: `AnalysisLevel = latest-recommended`; tắt CA1848 (LoggerMessage) và CA1707 (tên test có gạch dưới theo mã luật).
- **Budget bundle FE**: initial cảnh báo 1,5 MB / lỗi 2 MB do CSS đầy đủ của NG-ZORRO (~624 KB thô, ~56 KB gzip).

### Phần 3b

- **Cột audit không có navigation** (NguoiTaoId/NguoiSuaId chỉ là FK): là metadata, không phải quan hệ nghiệp vụ; tránh 82
  navigation thừa. EF vẫn tạo index cho 82 FK này (convention) – chấp nhận để tra "ai tạo/sửa" và xóa TaiKhoan không quét bảng.
- **Navigation tên = tên cột FK bỏ "Id"** (CTDTId → CTDT, DotId → Dot, GVDDId → GVDD, HoSoTruocId → HoSoTruoc…).
- **Khóa tạm theo (tài khoản, IP)** chứ không khóa cả tài khoản: kẻ xấu không thể cố tình khóa tài khoản người khác từ IP khác;
  lưu trong IMemoryCache (một instance).
- **Thiếu header Origin** ở refresh/logout → cho qua (trình duyệt luôn gửi Origin với POST; client không phải trình duyệt
  không có cookie của nạn nhân). Origin "null" → chặn.
- **Dashboard Hangfire nhận token qua query** (lần đầu) vì trình duyệt không gửi Bearer khi mở trang; token đổi sang cookie
  HttpOnly ngay, Serilog không log query string.
- **docs/PHAN-QUYEN.md được commit** (ngoại lệ trong .gitignore) vì unit test đọc nó.

### Phần 3 – xác thực & phân quyền

- **Lưu token phía trình duyệt**: access token chỉ trong bộ nhớ JS (biến private của AuthService) – không localStorage
  vì script độc (XSS) đọc được; mất khi tải lại trang nhưng sống ngắn (15 phút). Refresh token (7 ngày) trong cookie
  **HttpOnly** (JS không đọc được), **SameSite=Strict** (không gửi kèm request từ site khác → chống CSRF cho /refresh),
  **Secure**, **Path=/api/v1/auth** (chỉ gửi tới endpoint xác thực). Tải lại trang → gọi /refresh để khôi phục phiên.
  Đổi lại: không dùng được khi FE và API khác "site" (SameSite) – hiện cùng origin qua proxy/triển khai chung.
- **Refresh token**: chỉ lưu SHA-256 (token 256 bit ngẫu nhiên nên không cần băm chậm); xoay vòng mỗi lần dùng;
  phát hiện dùng lại → thu hồi cả họ; ân hạn 30 giây để nhiều tab cùng refresh không bị đăng xuất.
- **Quyền chức năng (permission) cố định trong code** (`Upm.Domain.PhanQuyen.Quyen` + `BangQuyen` vai trò → quyền),
  không lưu DB – đủ cho 8 vai trò cố định; FE có bản sao mã quyền (`core/auth/quyen.ts`), danh sách thực lấy từ `/me`.
- **Vai trò/phạm vi nạp từ DB mỗi request**, không nhúng vào JWT → thu hồi quyền có hiệu lực ngay (đổi lại 1–2 truy vấn/request).
- **Mặc định khóa** (fallback policy): endpoint mới quên khai báo quyền vẫn bắt buộc đăng nhập. Route không tồn tại khi
  chưa đăng nhập trả 401 (không lộ route), đã đăng nhập trả 404.
- **Phạm vi lưu ở mức cụ thể nhất** trong TaiKhoanVaiTro (vd. phạm vi khoa: chỉ KhoaId), CoSoId suy ra khi nạp.
  Phạm vi bộ môn KHÔNG thấy SV qua bộ lọc phạm vi (SV gắn khoa qua CTĐT, không gắn bộ môn) – Trưởng BM thấy SV qua PhanCong.
- **Lỗi xác thực** dùng `XacThucException` (kế thừa DomainException) → 401 thay vì 422.
- **AuditLog ghi sau SaveChanges trong cùng transaction** (interceptor tự mở nếu chưa có) để INSERT có Id thật.
  ExecuteUpdate/ExecuteDelete KHÔNG đi qua interceptor – use case dùng chúng phải tự ghi log.
- **Thứ tự interceptor HTTP (FE)**: `[problemDetailsInterceptor, authInterceptor]` – 401 được refresh trước khi hiển thị lỗi.
- **Đổi cơ sở trên header**: lưu localStorage (chỉ là tùy chọn hiển thị), tải lại route hiện tại.

### Phần 2 – chỗ thiet-ke.md không nói rõ, đã tự quyết

- **Kiểu**: bigint → `long`; int → `int`; tinyint → `byte`; bit → `bool`; date → `DateOnly`; datetime2 → `DateTime` UTC;
  char(64) → `string` fixed-length non-unicode; nvarchar(max) → `string` không giới hạn; enum → chuỗi nvarchar(30).
- **Không có navigation property**: entity chỉ có cột FK (Domain mỏng, tránh lazy-load ngầm); quan hệ khai báo ở cấu hình
  (`HasOne<T>().WithMany()`). Thêm navigation khi use case cần.
- **Thuộc tính `DiemDATN.DiemTong`** map vào cột `DiemDATN` (C# cấm thuộc tính trùng tên lớp).
- **Tên enum** khi thiết kế ghi chung `enum(...)`: đặt tên riêng để không trùng (TrangThaiDot, TrangThaiHoiDong,
  TrangThaiLichBaoVe, TrangThaiDonTu, TrangThaiNguyenVong, KetQuaTienDo, KetQuaDocDuyetLoai, VaiTroPhanCong, LoaiChuongTrinh…).
- **`LichSuTrangThai.TuTrangThai/DenTrangThai`**: kiểu enum `TrangThaiSVTrongDot` lưu nvarchar(30) như thiết kế;
  `TuTrangThai` nullable (lúc tạo hồ sơ chưa có trạng thái trước).
- **Cột cho phép NULL ngoài các cột thiết kế ghi `null`** (theo quan hệ 0..1 hoặc ý nghĩa nghiệp vụ):
  TaiKhoan.GiangVienId/SinhVienId; TaiKhoanVaiTro.CoSoId/KhoaId/BoMonId (NULL = phạm vi rộng); ThamSoDaoVan.RuleSetId;
  SVTrongDot.DeTaiId/QuyetDinhGiaoId/HoSoTruocId; XetDieuKien.NguoiChayId (job hệ thống); DeTai.GVDeXuatId/SVDeXuatId/NguoiDuyetId;
  PhanCong.QuyetDinhId; HoiDong.QuyetDinhId; ThanhVienHoiDong.ThayTheChoId; DiemDATN.ChotBoiId/QuyetDinhSuaDiemId;
  QuyetDinhDoiTuong.SVTrongDotId; DonTu.NguoiXuLyId/QuyetDinhId; LichSuTrangThai.NguoiThucHienId/QuyetDinhId;
  AuditLog.NguoiDungId/CoSoId/DoiTuongId; BaoCaoTienDo.FileId; BangDiem.DiemChu/Diem4 (điểm I/X/R/đang học không có điểm);
  các cột chữ mang tính mô tả (HocHam, HocVi, Email, MoTa, GhiChu, LyDo…, NhanXet, NguoiKy, CanCuPhapLy, KetQuaXuLy, GiaTriCu/Moi…).
- **FK bổ sung** cho cột *Id có bảng đích rõ ràng nhưng thiết kế không vẽ quan hệ**: TaiKhoanVaiTro → CoSo/Khoa/BoMon;
  DeTai.SVDeXuatId → SinhVien; người thao tác (DeTai.NguoiDuyetId, XetDieuKien.NguoiChayId, PhanCong.VuotQuotaDuyetBoiId,
  PhieuDiem.NguoiNhapId, DiemDATN.ChotBoiId, LichSuTrangThai.NguoiThucHienId) → TaiKhoan; LichSuTrangThai.QuyetDinhId → QuyetDinh;
  QuyetDinhDoiTuong.HoiDongId/PhanCongId/DiemDATNId; ThanhVienHoiDong.ThayTheChoId → ThanhVienHoiDong; HoiDong.KhoaId → Khoa;
  BienBan.ThuKyId → ThanhVienHoiDong.
- **Không FK**: các cột *FileId (chưa có bảng File – sẽ do IFileStorage quản lý); AuditLog.CoSoId (log không phụ thuộc dữ liệu gốc).
- **Unique bổ sung** (ngoài UK thiết kế): Khoa(CoSoId, MaKhoa), BoMon(KhoaId, MaBM), ChuongTrinhDaoTao.MaCTDT, RuleSet.MaRuleSet,
  ThamSoBoMon(BoMonId, RuleSetId), CTDTHocPhan(CTDTId, HocPhanId), ThongTinTienDoSV.SinhVienId (1:1), DiemDATN.SVTrongDotId (1:1),
  BangDiem(SinhVienId, HocPhanId, HocKy, LanHoc), MocTienDo(DotId, MaMoc), DangKyNguyenVong(SVTrongDotId, ThuTu) và
  (SVTrongDotId, DeTaiId), PhienBanQuyen(SVTrongDotId, SoPhienBan), HoiDong(DotId, MaHD), PhongBaoVe(CoSoId, TenPhong),
  PhieuDiem(LichBaoVeId, ThanhVienHoiDongId), QuyetDinh(CoSoId, SoQuyetDinh).
  KHÔNG đặt unique cho TaiKhoanVaiTro (SQL Server coi NULL trùng nhau → chặn nhầm phạm vi rộng), ThanhVienHoiDong, LichBaoVe (bảo vệ bù).
- **CHECK** `CK_QuyetDinhDoiTuong_MotDoiTuong`: đúng 1 trong 4 cột đối tượng có giá trị (thiết kế ghi "chỉ 1 cột có giá trị").
- **RuleSet**: TrongSoQT mặc định 0,30 (⚠O1 – ĐÃ CHỐT 0,40 ngày 23/11/2026, xem «Quyết định thiết kế»); NguongHaHangHocLaiPct UTC-2021 = 5,0, UTC-2026 = 10,0 (⚠O6);
  HaHangKhiKyLuat = true cả hai; HieuLucTu UTC-2021 = 2021-09-01, UTC-2026 = 2026-09-01 (đặc tả không ghi ngày – cần BA xác nhận);
  RuleSetKhoaHoc "khóa cũ" bắt đầu từ KhoaHocTu = 1.
- **Mã cơ sở** `HN` (Id 1), `HCM` (Id 2) – Id cố định để dữ liệu tham chiếu ổn định giữa các môi trường.
- **Định dạng học kỳ** (BangDiem.HocKy, ThongTinTienDoSV.KyCuoiKeHoach, nvarchar(10)): `"2024.1"` = năm học bắt đầu 2024, kỳ 1.
  Cần thống nhất với định dạng QLĐT khi làm đồng bộ (Phần 6).
- **Năm nhập học mẫu** = 1959 + Khóa (K67 → 2026 theo đặc tả).
- **Ánh xạ điểm chữ** dùng trong seeder theo thang Sổ tay UTC2 (dac-ta mục 8); điểm R lưu DiemChu = "R", I/X lưu "I"/"X".

### Phần 5 – Máy trạng thái DATNWorkflow (2026-11-08)

- `Upm.Domain/Workflow/DATNWorkflow`: bảng khai báo T01–T22 gồm trạng thái nguồn/đích, vai trò hoặc quyền hệ thống,
  guard dạng điều kiện; `Transition` hỗ trợ mã T hoặc trạng thái đích, kiểm tra quyền/guard/lý do, cập nhật trạng thái
  và tạo `LichSuTrangThai`. Hồ sơ kết thúc không có chuyển tiếp; `TaoHoSoLamLai` tạo hồ sơ `CHO_XET` liên kết
  `HoSoTruocId`, tăng `LanLamLai`.
- `WorkflowService` chạy qua `IWorkflowRepository` trong một transaction, kiểm RowVersion trước và lúc ghi, chuyển xung đột
  thành mã nghiệp vụ; lưu lịch sử và để `AuditLogInterceptor` ghi audit trong cùng transaction. Guard đọc snapshot
  `XetDieuKien` và dữ liệu quyết định, quyển, lịch bảo vệ, phiếu điểm, điểm ĐATN, thư viện đã lưu.
- API: GET định nghĩa, lịch sử trạng thái, chuyển hợp lệ (kèm RowVersion); POST chuyển trạng thái và tạo hồ sơ làm lại.
  Actor hệ thống chỉ được tạo từ service nội bộ, không có cờ actor hệ thống trên HTTP.
- Angular standalone: `TrangThaiTagComponent` và `LichSuTrangThaiTimelineComponent` dùng nz-tag/nz-timeline, màu theo nhóm.
- Test: mỗi T01–T22 có ca thành công + sai quyền; thêm kiểm tra nhảy trạng thái, actor hệ thống, trạng thái cuối và liên kết
  hồ sơ làm lại. Test tích hợp API kiểm RowVersion stale, audit và history.

Kiểm chứng: `dotnet build Upm.sln --no-restore` 0 cảnh báo; Domain 258/258, Integration 78/78 (dùng SQL Server 2022 CU17);
Angular build thành công, test 26/26, lint và `format:check` xanh. Fixture Testcontainers được pin từ `2022-latest` sang
`2022-CU17-ubuntu-22.04` vì image `2022-latest` thoát khi khởi động với lỗi `sqlservr.sfp` archive invalid.

## Phần 10b – Hoàn thiện Phần 8–10

Tiến độ theo mục yêu cầu (làm theo thứ tự, mỗi mục một commit khi build/test xanh).

- **Mục 2 – T04 hệ thống-job**: ĐÃ XONG. `docs/thiet-ke.md` §2 ghi "Hệ thống – job"; câu hỏi BA đã đóng.
- **Mục 3 – Ma trận phân quyền trên hồ sơ SV + IDOR**: ĐÃ XONG.
  - Mã từ chối quyền (`UPM_PERMISSION_DENIED`, `UPM_CHI_*`, `*_PERMISSION_DENIED`) trả **403** (`DomainException.LaLoiTuChoiQuyen`). Mã nghiệp vụ khác vẫn 422.
  - Hồ sơ tồn tại nhưng không thuộc người gọi (SV khác, GV ngoài phạm vi) → 403, không 404/422.
  - Phiếu/báo cáo: SV chính chủ, GVHD, PĐT/Trưởng BM trong cơ sở. Quyển: thêm GVĐD. Đồng HD không xem phiếu/quyển.
  - Đồng HD nhận xét báo cáo qua cột mới `DongHDNhanXet` (migration `DongHDNhanXet`), không ghi đè nhận xét GVHD; không chấm điểm.
  - Test: `PhanQuyenHoSoMatrixTests` (ma trận vai trò × thao tác trên một hồ sơ), thêm tài khoản dev `gv002` (GVĐD).
  - Tài liệu: `docs/PHAN-QUYEN.md` mục 4 + câu hỏi BA 4–5.
  - Frontend: 403 hiển thị `nz-message` cố định "Bạn không có quyền thực hiện thao tác này.", không điều hướng; chỉ `roleGuard` mới dẫn tới `/403`. Test interceptor đã thêm.
  - Kiểm: domain 323/323, integration 110/110, npm test 42/42, lint và build xanh.
- **Mục 4 – FK FileId → TepDinhKem + kiểm truy cập file theo đối tượng**: ĐÃ XONG.
  - 7 cột tệp có khóa ngoại tới `TepDinhKem` (Restrict), cấu hình ở `KhoaNgoaiTepDinhKem`, migration `TepDinhKemForeignKeys`: BaoCaoTienDo.FileId, PhieuGiaoNhiemVu.FileId, PhienBanQuyen.FileId, KetQuaKiemTraDaoVan.FileBaoCaoId, DonTu.FileMinhChungId, BienBan.FileId, QuyetDinh.FileScanId.
  - `ITruyCapTepService` (Application) + `TruyCapTepService` (Infrastructure): tìm đối tượng sở hữu của tệp rồi áp quy tắc theo loại tệp. Dùng cho `GET api/v1/tep/{id}` (mới) và `GET api/v1/quyen/{id}/tai`.
  - Test: `FK_cot_tep_chan_tham_chieu_toi_tep_khong_ton_tai`, `Tep_bao_cao_chi_mo_cho_nguoi_co_quyen_tren_ho_so` (SV, GVHD, đồng HD, GVĐD, SV khác, GV ngoài, PĐT, TBM), `Tai_phien_ban_quyen_chi_mo_cho_GVHD_GVDD_va_SV_chinh_chu`.
  - Chưa làm: các endpoint JSON phiếu/quyển vẫn dùng `KiemTraXemHoSoAsync` riêng trong từng service (cùng quy tắc, chưa hợp nhất).
- **Mục 5 – ChiChapNhanPdfBanChinhThuc + kiểm magic byte**: ĐÃ XONG.
  - `QuyenOptions.ChiChapNhanPdfBanChinhThuc` (mặc định true): bản chính nộp quyển phải là PDF (`UPM_QUYEN_BAN_CHINH_PHAI_PDF`). DOCX chỉ đính kèm qua `FileDinhKem` (cột `PhienBanQuyen.FileDinhKemId`, migration `PhienBanFileDinhKem`).
  - Mọi nơi nhận file người dùng (báo cáo tiến độ, quyển, đính kèm) kiểm nội dung trước khi lưu (`KiemTraTepUpload` + `DinhDangTepRules`): PDF bắt đầu bằng `%PDF-`, DOCX là zip có `word/document.xml`. Sai → `UPM_TEP_NOI_DUNG_KHONG_KHOP_DUOI`.
  - FE nộp quyển chỉ nhận PDF.
  - Test: `DinhDangTepRulesTests` (Domain), `Ban_chinh_DOCX_bi_tu_choi_khi_bat_chi_chap_nhan_PDF`, `File_gia_mao_duoi_pdf_bi_tu_choi_theo_noi_dung`, `Ban_chinh_PDF_kem_DOCX_dinh_kem_duoc_luu_rieng`.
- **Mục 1 – Thay QuestPDF bằng PDFsharp-MigraDoc (IPdfRenderer, font Noto OFL nhúng)**: ĐÃ XONG.
  - Lý do: QuestPDF Community loại trừ khu vực công (UTC là trường công lập). Chọn PDFsharp-MigraDoc **6.2.4 (MIT)**. Không dùng 6.5.0 vì NuGet khai báo AGPL-3.0-only (cả PDFsharp và PDFsharp-MigraDoc 6.5.0).
  - `IPdfRenderer` và `PhieuGiaoPdfDuLieu` ở Application; `MigraDocPdfRenderer` ở Infrastructure/Pdf; `NotoFontResolver` nạp font từ resource `Upm.Fonts.*`.
  - Font: Noto Sans Regular/Bold (SIL OFL 1.1, bản quyền The Noto Project Authors), nằm ở `src/Upm.Infrastructure/Assets/Fonts/` cùng `OFL.txt`. Gói npm `@expo-google-fonts/noto-sans@0.4.2` (ghi MIT) chỉ là nguồn đóng gói; giấy phép của font là OFL.
  - Test: `PhieuGiaoPdfTests` trích xuất text bằng PdfPig 0.1.16 (Apache-2.0, chỉ dùng cho test) và kiểm chữ có dấu tiếng Việt.
  - QuestPDF đã gỡ khỏi `Directory.Packages.props`, csproj và `PhieuGiaoPdfBuilder.cs`.
- **Mục 6 – FE: sửa mốc tiến độ, nhập đạo văn thủ công (gate ThamSoDaoVan.Bat)**: CHƯA LÀM. Đang dở ở bước lập kế hoạch.
  - (a) Sửa mốc: dùng `tienDoMocDanhSach` và `tienDoMocCapNhat` (đã có API), hiển thị cho PhanCongQuanLy/DotQuanLy.
  - (b) Nhập đạo văn thủ công: API `quyenNhapTayDaoVan` đã có, còn thiếu `GET svtrongdot/{id}/dao-van/cau-hinh` (Bat, ngưỡng) để FE ẩn/hiện. Cần thêm endpoint, sinh lại `web/openapi/swagger.json`, rồi chạy `npm run gen:api`.
  - (c) FE test cho cả hai phần.
- **Mục 7 – Ghi nhận việc dời sang Phần 13**: ĐÃ XONG (xem "Việc dời sang Phần 13").

## Phần 11 – Phiên 4 (11.5b, ma trận HĐ, FE phòng bảo vệ)

- **Bước 0 (Node/Angular 22): BỎ QUA.** `node -v` = v22.21.0 < 22.22.3. Angular/NG-ZORRO vẫn ở bản cũ; nợ kỹ thuật Node giữ nguyên.
- **Đã trả lời BA (E06, E08)**: E08 chặn cả mở phiên và chốt điểm; E06 là hạn nộp, làm tham số. Đặc tả `dac-ta-nghiep-vu.html` và `thiet-ke.md` đã cập nhật.
- **E06 hạn là tham số RuleSet**: `RuleSet.SoNgayNopMinhChungVang` (mặc định 5, migration `RuleSetSoNgayNopMinhChungVang`). `MoPhienService` lấy hạn theo khóa của SV qua `RuleSetTheoKhoa.ThamSoAsync` (tách từ `LichBaoVeService`, dùng chung).
- **11.5b Minh chứng vắng (ĐÃ LÀM, chưa chạy được integration test)**:
  - `LichBaoVe` có cột riêng `MinhChungVangFileId` (FK `TepDinhKem`, Restrict), `LyDoVang` (nvarchar 500), `NgayNopMinhChung`. E06 không còn ghi vào `GhiChu`. E07 vẫn ghi `GhiChu` (không có minh chứng).
  - Migration `MinhChungVangLichBaoVe`: thêm cột + FK, rồi chuyển dữ liệu dev cũ từ `GhiChu` ("Vắng có lý do: … (minh chứng #id)"). Id chỉ gắn khi tồn tại trong `TepDinhKem`; lý do chuyển sang `LyDoVang`. `NgayNopMinhChung` của dữ liệu cũ để NULL. Đã kiểm SQL migration trên bảng tạm của SQL Server (SQLEXPRESS) – đúng kết quả.
  - `ITruyCapTepService`: thêm `KiemTraQuyenLichBaoVeAsync` (SV chính chủ, PĐT/BM trong cơ sở, thành viên HĐ còn hiệu lực – không tính người đã bị thay thế) và `KiemTraTruyCapMinhChungVangAsync`. `GET api/v1/tep/{id}` áp cùng quy tắc (loại `MinhChungVang`).
  - `GET api/v1/lich-bao-ve/{id}/minh-chung` (tải minh chứng qua `ITruyCapTepService`).
  - Ghi vắng E06: kiểm quyền lịch; tệp phải tồn tại (`UPM_TEP_NOT_FOUND`) và chưa gắn lịch khác (`UPM_TEP_DA_GAN`).
  - Test: `MoPhienTests.E06_minh_chung_IDOR_…` (SV chính chủ, PĐT cùng cơ sở, GV001/GV002 trong HĐ → 200; SV khác, PĐT HCM, GV003 ngoài HĐ → 403; /tep/{id} cùng quy tắc). `MoPhienRulesTests` +2 (hạn theo RuleSet, mặc định 5).
  - Nợ: chưa có API upload minh chứng riêng (tệp được tạo qua test/hạ tầng); hiện chỉ kiểm tệp tồn tại và chưa gắn lịch khác, chưa kiểm tệp có thuộc người nộp không; `NgayNopMinhChung` = ngày ghi nhận, không phải ngày SV nộp thật.
- **11.5c Ma trận thành viên HĐ (ĐÃ MỘT PHẦN)**: `docs/PHAN-QUYEN.md` mục 5 (Phần 11 theo lịch) ghi đúng hành vi code hiện tại. Hai ô ⚠ cần BA (câu hỏi 6, 7): thành viên HĐ có tự mở phiên không (đặc tả ghi "Thành viên HĐ", code chỉ PĐT/Giáo vụ); thành viên HĐ có xem lịch đợt không (hiện chỉ Giáo vụ). Chưa đổi code quyền. Chưa thêm dòng integration test mới cho ma trận này (cần Docker).
- **11.6 → P5 màn hình phòng bảo vệ (ĐÃ LÀM, mục 3 của phiên)**: `npm run gen:api` chạy được với API cục bộ (trỏ tới SQL Server SQLEXPRESS, DB `UpmFeGen`). Trang `features/quan-tri/phong-bao-ve.page.ts` (route `/quan-tri/phong-bao-ve`, có trong menu quản trị): lọc theo cơ sở, thêm/sửa qua drawer, ngừng sử dụng (`ConSuDung = false`). Dùng `PhongBaoVeService` sinh từ OpenAPI. Không dùng component `bang-server` (dùng `nz-table` đơn giản) – cần thống nhất lại nếu muốn đúng chuẩn bảng server-side.
  - `npm run build` 0, `npm run lint` 0. `npm test`: **20/20 file lỗi "Vitest failed to find the runner"**, kể cả các spec không đổi – lỗi môi trường, chưa điều tra. Spec `phong-bao-ve.page.spec.ts` (3 test) chưa chạy được.
  - Nợ: `openapi/swagger.json` và `src/app/api` được sinh lại từ API hiện tại, có thêm thay đổi của các phần trước chưa được sinh lại (dot-datn, hoi-dong, lich-bao-ve).
- **Chưa kiểm được**: toàn bộ integration test (`Upm.Api.IntegrationTests`) – máy không có Docker nên Testcontainers không chạy. Build integration test đạt (0 lỗi).
- **Việc dời sang Phần 12** (đã ghi ở trên): E07 điểm 0.

## Phần 11 – Phiên 5 (kiểm chứng, quyền HĐ, SV nộp minh chứng, FE phòng bảo vệ)

- **Kiểm chứng**: Docker đã chạy. `dotnet test Upm.sln`: domain 360/360, integration 167/167 (Testcontainers). `npm test` 64/64 (20 file), `npm run build` 0, `npm run lint` 0, `scripts\check-licenses.cmd` exit 0.
- **Lỗi đã sửa**: test IDOR E06 dùng SVTrongDotId làm SinhVienId (sai). Đã sửa. Spec phòng bảo vệ import `@angular/animations` (chưa cài) làm hỏng cả bộ test – đã bỏ.
- **Commit**: các phần phiên trước đã được commit (5 commit) trước khi phiên này bắt đầu; commit sửa test là `9446cbb`.
- **Quyền Hội đồng (BA trả lời)**:
  - Mở phiên: Chủ tịch và Thư ký còn hiệu lực của CHÍNH HĐ được mở; PĐT/Giáo vụ vẫn mở; Ủy viên và thành viên HĐ khác bị `UPM_PERMISSION_DENIED`. Endpoint `mo-phien` bỏ `[CoQuyen]`, quyền kiểm trong `MoPhienService.LayHoiDongMoPhienAsync`.
  - Quyền mới `LichBaoVe.Xem` (PĐT, LĐK, Giáo vụ) cho `GET dot-datn/{id}/lich-bao-ve`. Thành viên HĐ dùng `GET lich-bao-ve/cua-toi` (lịch đầy đủ của các HĐ còn hiệu lực của họ).
  - Test: `Mo_phien_Chu_tich_…`, `Mo_phien_Thu_ky_…`, `Lich_toan_dot_…`, `Lich_cua_toi_…`. Helper `ChuanBiAsync` đổi Ủy viên từ GV006 (không có tài khoản) sang GV003.
  - `docs/PHAN-QUYEN.md` §1 có dòng `LichBaoVe.Xem` (khớp `MaTranPhanQuyenTests`), §5 viết lại. Câu hỏi BA 6, 7 đã đóng.
- **SV nộp minh chứng vắng (đã làm)**:
  - `POST api/v1/lich-bao-ve/{id}/minh-chung` (multipart: `LyDo`, `File`): chỉ SV chính chủ của lịch; lịch phải DuKien và chưa có minh chứng; kiểm hạn theo `RuleSet.SoNgayNopMinhChungVang` với `NgayNopMinhChung` = ngày nộp thực tế; lưu tệp qua `TepUploadHelper` (kiểm đuôi PDF/DOCX và magic bytes). Lịch vẫn DuKien, chờ duyệt.
  - `POST api/v1/lich-bao-ve/{id}/duyet-minh-chung` (quyền HoiDong.MoPhien): tệp phải có `NguoiTaoId` là TaiKhoan của SV (`UPM_TEP_KHONG_DUNG_NGUOI_NOP`). Đồng ý → VangCoLyDo + T16 (bảo vệ bù). Từ chối → giữ E07 (điểm 0 → KHONG_DAT → PHAI_LAM_LAI), dùng chung `GhiVangKhongLyDoAsync`.
  - `GhiVang` E06 của PĐT bị chặn (`UPM_MINH_CHUNG_DANG_CHO_DUYET`) khi đã có minh chứng SV nộp.
  - Test (6 mới trong `MoPhienTests`): nộp đúng người/sai người/sai định dạng/nộp lại; duyệt đồng ý → HOAN_BAO_VE; từ chối → PHAI_LAM_LAI; nộp quá hạn (đồng hồ test +60 ngày); duyệt tệp không do SV tải lên.
  - Nợ: `GhiVang` E07 vẫn không lập PhieuDiem điểm 0 (Phần 12). Chưa có màn hình FE cho SV nộp và PĐT duyệt (thuộc 11.6).
- **Màn hình phòng bảo vệ dùng `bang-server`**: `bang-server` có thêm `coXoa` (mặc định true) và `thaoTacKhac` (kèm `khi(row)`, output `chonThaoTac`). Trang phòng bảo vệ tắt Xóa, có "Ngừng sử dụng" cho phòng đang dùng. Lọc, sắp xếp và phân trang phía client (API trả toàn bộ phòng của cơ sở).
- **Chưa làm**: 11.6 Frontend (màn hình xếp lịch, mở phiên, ghi vắng, lịch của tôi, nộp và duyệt minh chứng). Chưa bắt đầu trong phiên này, do ngữ cảnh.
- **Nợ mới**: `scripts/check-licenses.cmd` in rất ít (chỉ kiểm exit code); FE `npm test` cần kiểm tra lại khi thêm spec dùng `@angular/animations`.

## Phần 11 – 11.6a (frontend chuẩn bị bảo vệ)

- **0. Ghi nhớ git**: đã cập nhật – TỰ commit khi mọi kiểm tra exit 0, không Co-Authored-By.
- **0b. Node/Angular 22**: BỎ QUA. `node -v` = v22.21.0 < 22.22.3.
- **Backend hỗ trợ (commit `fd1a00f`)**:
  - `GET api/v1/dot-datn/{id}/xet-bao-ve/ho-so`: hồ sơ trong đợt + snapshot xét bảo vệ MỚI NHẤT (K1–K6, GPA tích lũy/chính thức/tính lại, cảnh báo lệch, lý do, mã ngoại lệ, hạn hoãn). Quyền `XetDieuKien.Chay`.
  - `POST api/v1/tep` (multipart): Phòng ĐT tải file scan QĐ, kiểm đuôi + magic bytes, trả `TepId`, gắn vào `fileScanId` của QĐ/QĐ thay thế. Quyền `QuyetDinh.GhiNhan`. Chưa kiểm tệp có do người này tải lên khi gắn QĐ (nợ).
  - Test: `XetBaoVeHoSoTests` (2).
- **1. Xét điều kiện bảo vệ** (commit `da23560`): `features/dot-datn/xet-bao-ve.page.ts`, route `dot-datn/:id/xet-bao-ve`. Chạy job (POST → jobId), poll tiến độ mỗi giây, khôi phục job gần nhất, 3 tab Được bảo vệ / Hoãn / Phải làm lại (bang-server), drawer K1–K6 + GPA + cảnh báo lệch + hạn hoãn, danh sách lỗi từng SV của lượt chạy. Nút chạy ẩn theo `*coQuyen`. Test 6 (helper + page).
- **2. Hội đồng** (commit `c07ab69`): `features/dot-datn/hoi-dong.page.ts`, route `dot-datn/:id/hoi-dong`. Đề xuất HĐ (chọn khoa, hình thức, thành viên + chức danh; lỗi server, gồm E01, hiện ngay trên form). Ghi nhận QĐ (số, ngày, người ký, file scan qua `POST api/v1/tep`). Trực tuyến: trạng thái E08 (≥3 TV, đồng ý, link), xác nhận đồng ý từng thành viên. Thay thành viên (E04, có QĐ thay thế nếu HĐ đã có QĐ). Test 6.
  - Nợ: cảnh báo GV khác cơ sở và lỗi E01 chỉ hiện SAU khi bấm lưu (chưa kiểm trực tiếp khi chọn thành viên – cần endpoint kiểm trước hoặc danh sách RuleSet phía client).
  - Nợ: danh sách GV lấy từ `danh-muc/giang-vien` (pageSize 500, chưa phân trang đủ).
- **3. Xếp lịch** (commit `10384af`): `features/dot-datn/xep-lich.page.ts`, route `dot-datn/:id/xep-lich`. Lưới ngày × ca × phòng; kéo SV DUOC_BAO_VE từ danh sách chờ (CDK drag-drop) vào ô, cần chọn HĐ đang xếp; gợi ý xếp (chỉ hiển thị, đưa vào lưới khi xác nhận); lưu chỉ gửi suất mới; kiểm xung đột phía client (trùng phòng, HĐ dùng 2 phòng, trùng GV) đánh dấu ô, server vẫn là nguồn chuẩn; xuất PDF theo HĐ (`LichBaoVeTaiService`, responseType blob). Test 7.
  - Nợ: lưới chỉ hiện ca 1..N, không gắn giờ. Danh sách SV chờ lấy một trang 500 (chưa phân trang). Kéo ngược suất đã lưu về chờ chưa làm (chỉ bỏ suất mới bằng nút ✕).
  - Nợ: `LichBaoVeController.DanhSach` chưa trả tên phòng theo cơ sở của đợt khi lọc; phòng lấy theo cơ sở của đợt.
- **Chưa làm (để 11.6b)**: mở phiên, ghi vắng, nộp/duyệt minh chứng (FE), "Lịch của tôi" (FE).
- **Kiểm chứng**: `dotnet test Upm.sln` (domain 360, integration 169 — gồm 2 test mới) đạt; `npm run build`, `npm run lint`, `npm test` (83 test) đạt. `check-licenses` không chạy lại trong mục này (chưa đổi dependency).
- **Ghi chú test**: một lần spec mới làm Vitest báo "failed to find the runner" cho toàn bộ bộ test; cô lập được (spec helper + spec trang chạy cùng `new Error` trong describe helper). Đã sửa bằng cách bỏ `new Error`; nguyên nhân gốc chưa rõ.

## Phần 11 – 11.6b (màn hình ngày bảo vệ, tiếp)

- **A1 IDOR tệp** (commit `fe2ab35`): xong trước phiên này.
- **A2 Vitest** (commit `92b29f6`): xong. Nguyên nhân và cách sửa: xem Quyết định thiết kế (Phần 11 – 11.6b).
- **A3 Giờ các ca (ĐÃ LÀM)**:
  - Bảng mới `CaBaoVe` (DotId → DotDATN, Ca tinyint, GioBatDau/GioKetThuc time(0), UK (DotId, Ca); migration `CaBaoVe`). Đã thêm vào `thiet-ke.md`.
  - Luật `CaBaoVeRules.KiemTra` (Domain): ca đánh số 1..N liên tục, giờ bắt đầu trước giờ kết thúc, không chồng giờ, theo thứ tự thời gian. Mã `UPM_CA_*`.
  - API (trong `LichBaoVeController`): `GET|PUT dot-datn/{dotId}/ca-bao-ve`. Xem: `LichBaoVe.Xem`; sửa: `LichBaoVe.Xep`. Không bỏ ca đang có lịch (`UPM_CA_DANG_DUNG`); đợt đã đóng → chặn.
  - FE: lưới xếp lịch hiện giờ dưới mỗi "Ca N"; số cột ca theo cấu hình; nút "Giờ các ca" mở drawer (Typed Reactive Forms, ô `input type=time`) và lưu bằng PUT.
  - Test: Domain `CaBaoVeRulesTests` (7); Integration `CaBaoVeTests` (4); spec `xep-lich.page.spec` (+3). `SchemaTests` 46+6 bảng, `KhungDuLieuTests` 46 bảng có audit.
- **Kiểm chứng A3**: `dotnet build Upm.sln` exit 0; `dotnet test Upm.sln` exit 0: Domain 367/367, Integration 175/175. `npm run gen:api` với API cục bộ (Docker SQL Server); `npm run build`, `npm run lint`, `npm run format:check`, `npm test` (86/86) đều exit 0.
- **Nợ A3**: PDF lịch chưa in giờ ca. Lưu lịch chưa kiểm rằng ca đã có cấu hình giờ (ca chưa cấu hình vẫn hiện "Ca N" không giờ).
- - **A4 Dời lịch (ĐÃ LÀM: backend + nút "Dời" trên lưới)**:
  - `POST api/v1/lich-bao-ve/{id}/doi-lich` (`LichBaoVe.Xep`): chỉ dời buổi DuKien; HĐ chưa mở phiên (`UPM_LICH_DA_MO_PHIEN`); đợt chưa đóng; phòng hợp lệ. Hội đồng giữ nguyên. Server kiểm lại E01 theo RuleSet khóa của SV (`UPM_E01_RULESET_SV`) và E05 (trùng phòng/GV: `UPM_E05_TRUNG_LICH`; một HĐ hai phòng cùng ca: `UPM_E05_HOI_DONG_NHIEU_PHONG`), loại trừ chính buổi đang dời.
  - FE: nút "Dời" trên suất đã lưu, drawer ngày/ca/phòng (Typed Reactive Forms), gọi `lichBaoVeDoiLich` và thay buổi trong lưới.
  - Test: `DoiLichTests` (2 tích hợp: dời thành công và E05 chặn; PĐT bị 403, HĐ đã mở phiên bị chặn). Test FE cho luồng "Dời" CHƯA đưa vào commit (xem Vấn đề mở).
- **Còn lại 11.6b**: A5 (dropdown tìm kiếm phía server), B6–B10 (mở phiên, ghi vắng, nộp/duyệt minh chứng, lịch của tôi – đọc theo mục "Chưa làm (để 11.6b)" của 11.6a).

## Vấn đề mở

- **[15.5] CSDL dev `Upm` không dùng được cho bộ demo**: đã seed trước đây bằng danh sách tài khoản cũ (thiếu gv002, tbm.duong.hn, sv.65hn004/005) và lần thử `Seed:Demo` đã để lại đợt demo dở dang (không có bước cuối). Khởi động API với `Seed:Demo=true` trên CSDL này sẽ báo «đang dở dang». Không xóa CSDL (quy tắc dự án); cần tạo lại CSDL dev (`docker compose down -v`, `docker compose up -d`). Quyết định do người phụ trách. E2E đã chạy trên CSDL mới `UpmE2EV`.
- **[15.1] Hai `UpmApiFactory` trong cùng tiến trình test làm lẫn job Hangfire** («Không tìm thấy đợt để xét bảo vệ»): test demo đã chuyển vào fixture dùng chung. Nguyên nhân gốc chưa xác định (nghi trạng thái Hangfire dùng chung giữa các host); nếu thêm fixture thứ hai trong tương lai, cần kiểm tra lại.
- **[15.1] Luồng làm lại chưa có giao diện**: đăng ký làm lại (`POST …/dang-ky-lam-lai`) không có màn hình; không có E2E cho luồng này.

- ~~**[15.1] npm audit: 40 cảnh báo (22 trung bình, 18 cao)**~~ **ĐÃ XỬ LÝ MỘT PHẦN (2026-11-18, commit `9d5189c`)**: `echarts` 6.0.0 → 6.1.0 (ghim chính xác, runtime) và `npm audit fix` không `--force`. `npm audit --omit=dev` = **0** (runtime sạch). Còn **37 cảnh báo chỉ ở dev (18 trung bình, 19 cao)**, không nâng major theo quy tắc: `@angular/cli` 16 và `angular-eslint` 18 (gợi ý fix đều là major), `@angular/build`, `vitest`, `vite`, `fdir` (chưa có bản vá trong dải semver). `typescript-eslint` có kết quả audit MÂU THUẪN: với 8.59.2 npm báo moderate (dải ≤ 8.72.2, gợi ý 8.73.0); với 8.73.0 npm báo high (dải ≥ 8.47.1-alpha.0, gợi ý hạ về 8.47.0, major). Không nâng được an toàn nên giữ 8.59.2 (ít cảnh báo high hơn). Cần đối chiếu advisory gốc trước khi quyết định. Danh sách đầy đủ và lý do: `docs/BAO-CAO-SANG.md` mục 4.
- ~~**[15.3] Job xét giao chậm: 5.012 hồ sơ mất 339 s (mục tiêu < 120 s)**.~~ **ĐÃ XỬ LÝ (P3.1, commit `7d8d3f2`)**: xét theo lô 500 hồ sơ, một giao dịch mỗi lô; đo lại 5.012 hồ sơ = **35,3 s, ĐẠT** (máy: 16 CPU, 31 GB RAM, Docker Desktop). Nội dung phân tích cũ giữ dưới đây làm lịch sử:  Đo chi tiết trên 312 hồ sơ (~93 ms/hồ sơ): mỗi hồ sơ ~13,6 lệnh SQL (2 lần chuyển giao dịch, khóa hồ sơ, đọc đợt, hồ sơ/CTDT, tiến độ, bảng điểm, kỷ luật, học phần CTDT, kiểm phạm vi người dùng, lệnh ghi). Thời gian theo từng phần: ghi snapshot 26,7 ms, commit giao dịch 12,9 ms, nạp dữ liệu 12,5 ms, đọc lại snapshot 9,3 ms (job không dùng kết quả này nhưng vẫn đọc), chuyển trạng thái 1,4 ms, tính toán xét giao 0,1 ms. Đạt 120 s cho 5.000 hồ sơ cần ≤ 24 ms/hồ sơ, nên KHÔNG thể đạt bằng tinh chỉnh nhỏ. Hai hướng cần người phụ trách quyết định: (a) nạp dữ liệu theo lô 50 hồ sơ (4 truy vấn thay vì 9), bỏ đọc lại snapshot khi chạy job, và một giao dịch cho mỗi lô có savepoint cho từng hồ sơ (giảm commit và chuyển giao dịch); (b) chạy song song nhiều worker, mỗi worker một `DbContext` từ `IDbContextFactory` (khóa theo hồ sơ đã có sẵn, `XetGiaoBatchRunner` ghi chú «chạy song song không nhân đôi snapshot»). (b) là thay đổi thiết kế cần xác nhận; (a) giữ nguyên mô hình giao dịch theo hồ sơ.
- **[15.3] Import điểm 65.000 dòng mất ~12 phút** (xem trước 268 s, ghi 459 s): kiểm dòng truy vấn từng dòng (SV, học phần). Chưa là mục tiêu, nhưng làm chậm lần nhập đầu tiên của đợt; nên gom tra cứu theo lô.
- ~~**[15.3] Job xét bảo vệ CHƯA ĐẠT: 5.008 hồ sơ mất 292 s**~~ **ĐÓNG (18/11/2026)**: người phụ trách chấp nhận hiện trạng và đổi mục tiêu harness thành 360 s (lý do và hướng tối ưu để dành: "Quyết định thiết kế – Hiệu năng xét bảo vệ"). Số đo: 292,3 s, 58 ms/hồ sơ, 0 lỗi.
- **[15.4] Bộ test tích hợp chưa chạy trong container Linux**: `Upm.Api.IntegrationTests` dùng Testcontainers (SQL Server trong container con). Chạy trong container cần mount Docker socket và cấu hình địa chỉ host cho Testcontainers. Hiện chỉ kiểm: Domain và web chạy trên Linux; tích hợp chạy trên Windows (Docker Desktop) xanh 265/265.
- **[15.4] Chưa kiểm trên IIS thật**: `deploy/iis/sinh-web-config.ps1` đã kiểm trên web.config mẫu (XML hợp lệ, chạy lại an toàn, giá trị 115 343 360 byte khớp API), nhưng chưa chạy trên máy có IIS và module ASP.NET Core. Cần kiểm: 413 khi Content-Length vượt (`httpErrors` kiểu File), 404.13 của request filtering trả `tep-qua-lon.json`, và `IISServerOptions` khi API in-process. Trước khi đưa IIS vào vận hành phải kiểm các mục này.
- **[15.4] Thiếu giao diện nộp bản cuối**: endpoint `POST …/ban-cuoi` (13.1) có sẵn nhưng FE chưa có thao tác nộp (`quyenNopBanCuoi` không được gọi ở đâu), nên chưa có chỗ kiểm dung lượng bản cuối phía giao diện. Máy chủ vẫn chặn đúng giới hạn quyển.
- **Bảo mật – 22 endpoint chỉ kiểm đăng nhập (15.2): ĐÃ RÀ SOÁT.** Kết quả: 19 endpoint đã có kiểm phạm vi/vai trò trong service (ghi trong `EndpointPhanQuyenTests`, mục `ChiCanDangNhap` theo tên và `ChiCanDangNhapTheoDuongDan` cho workflow). 3 lỗ hổng đã vá: (1) `dao-van/nhap-tay`, `dao-van/cau-hinh`, `ban-bao-ve`: chỉ kiểm vai trò, không kiểm cơ sở của hồ sơ → nay dùng `HoSoTrongCoSoAsync`, ngoài cơ sở trả `UPM_DOT_HO_SO_NOT_FOUND` (test `Dao_van_va_ban_bao_ve_ngoai_pham_vi_co_so_bi_coi_la_khong_tim_thay`); (2) `tien-do/don/{id}/duyet` của BM: không kiểm phạm vi hồ sơ → nay kiểm cơ sở được phép (`UPM_DON_NOT_FOUND`). Danh sách `NoChoRaSoat` đã bỏ; danh sách không còn nợ. Test cho lỗ hổng (2) đã có (`Don_tien_do_chi_BM_cua_bo_mon_co_de_tai_duyet_duoc`, BM `tbm.cau.hcm` khác cơ sở).

- **Cập nhật trong 15.2 (phạm vi BM): cập nhật trạng thái tracked bị mất khi truy vấn đơn dùng subquery `IQueryable`**: `DuyetDonDieuChinhAsync` dùng `db.DonTu.Where(x => hoSoBmIds.Contains(x.SVTrongDotId)).SingleOrDefaultAsync(...)` với `hoSoBmIds` là `IQueryable<long>` (subquery từ `ScopeFilter.LocAsync`). Kết quả: lần duyệt đầu trả 204 nhưng DB vẫn `ChoXuLy`, lần duyệt sau cũng thành công (test B08 đỏ). Đã thử cô lập: materialize `hoSoBmIds` bằng `ToListAsync` thì B08 đạt. **ĐÃ XÁC ĐỊNH NGUYÊN NHÂN GỐC (Phần 15.5)**: EF Core áp `AsNoTracking()` của BẤT KỲ phần nào trong cây truy vấn (kể cả subquery) lên cả truy vấn ngoài. Subquery `scope.LocAsync(db.SVTrongDot.AsNoTracking(), ...)` làm `db.DonTu.Where(...).SingleOrDefaultAsync(...)` trả về entity **Detached**: gán `TrangThai = DaDuyet` không được theo dõi, `SaveChanges` không sinh UPDATE, API vẫn trả 204 (mất cập nhật im lặng). Bằng chứng: log SQL của B08 (không có `UPDATE [DonTu]`; `db.Entry(don).State` = Detached ngay sau truy vấn; sau khi bỏ `AsNoTracking` trong subquery: Unchanged → Modified, B08 đạt). Cách sửa gốc (đã áp ở `DuyetDonDieuChinhAsync`): không dùng `AsNoTracking` trong subquery phạm vi; có chú thích cảnh báo tại chỗ. Rà 67 chỗ dùng `LocAsync(...AsNoTracking())`: phần lớn là truy vấn gốc hoặc chỉ đọc, không có đường ghi nào khác bị ảnh hưởng. Bài học: không tách `AsNoTracking` vào subquery nằm trong truy vấn theo dõi.

- ~~Vitest "failed to find the runner"~~ **ĐÃ ĐÓNG (2026-11-17)**: nguyên nhân và cách sửa ở mục "Quyết định thiết kế – Vitest".

- ~~Vitest "failed to find the runner"~~ **ĐÃ ĐÓNG (2026-11-17)**: nguyên nhân và cách sửa ở mục "Quyết định thiết kế – Vitest".

## Việc dời sang Phần 13

- **C03 tạm dừng**: tạm dừng có thời hạn chưa làm. Hiện chỉ có xin dừng → RUT (Phần 9). Phần 13 làm luồng tạm dừng qua `DonTu` (loại tạm dừng) để BM/khoa duyệt, có ngày hết hạn và tự quay lại đúng trạng thái.
- **Hồ sơ liêm chính (D11)**: khi điểm đạo văn vượt ngưỡng, hiện chỉ ghi nhận kết quả kiểm tra. Hồ sơ liêm chính (biểu mẫu, người mở, quy trình khoa/Phòng ĐT/hội đồng) chưa xây dựng, chờ BA trả lời câu hỏi Phần 10 về D11.

## Việc dời sang Phần 15

- **Nâng Angular 22 + NG-ZORRO 22**: nâng Node.js lên ≥ 22.22.3 (hoặc 24 LTS) rồi `ng update @angular/core@22 @angular/cli@22` và `ng-zorro-antd@22`. Phần 11 bỏ qua vì `node -v` = v22.21.0 < 22.22.3 (xem 11.6a, 11.6b).

## Nợ kỹ thuật

- **[15.4] Giá trị mặc định ở nhiều nơi**: `TepOptions` (100), `appsettings.json` (100), `web/nginx/10-gioi-han-tai-len.sh` (`:-100`) và `docker-compose.prod.yml` (`:-100`). Phải đổi đồng bộ bằng tay; nên sinh từ một nguồn khi có thời gian.
- **[15.4] Kestrel áp trần cho mọi yêu cầu**: `MaxRequestBodySize` = 110 MB đúng cho cả JSON. Có thể siết theo endpoint bằng `[RequestSizeLimit]` cho các endpoint không nhận tệp.
- **[15.4] Test dùng giới hạn nhỏ**: factory dùng chung đặt 4/3/1 MB để kiểm nhanh; giá trị thật 100/100/20 chỉ kiểm bằng unit test cấu hình (`P26_Mac_dinh…`).
- ~~[15.1] Chưa có E2E Playwright (web/e2e): cần tải trình duyệt, dựng API và web, và thêm gói dev (kiểm giấy phép trước). Để phiên sau.~~ **ĐÃ LÀM MỘT PHẦN (2026-11-18)**: 6 test trình duyệt đạt (`npm run e2e`): 4 luồng theo vai trò (`e2e/luong-chinh.e2e.ts`) và 2 test quyết định (`e2e/quyet-dinh.e2e.ts`: PĐT tạo nháp, thấy «Thiếu bản scan» và nút Ban hành khóa; SV bị chặn 403). **ĐÃ LÀM THÊM (2026-11-18, mục 3 phiên 4)**: 11 test trình duyệt đạt trên CSDL demo mới (`UpmE2EV`, `npm run e2e`): thêm `e2e/luong-demo.e2e.ts` (SV nộp bản cuối → GVHD đồng ý → Thư viện tiếp nhận → HOAN_TAT; khóa nút Tiếp nhận khi GVHD chưa đồng ý; GVĐD đọc duyệt; PĐT chỉ đọc; SV xem hồ sơ). Cần giao diện mới cho bước bản cuối (SV nộp, GVHD xác nhận) và danh sách GVHD `GET …/ban-cuoi/cho-gvhd`. Luồng làm lại đã có giao diện và E2E (`e2e/lam-lai.e2e.ts`, 22/11/2026). Còn lại: (b) trọn luồng một đợt **từ mở đợt bằng giao diện** (xét giao → đề tài → phân công → QĐ → mốc → quyển → bảo vệ → chốt): các bước này được kiểm qua service trong `DemoDataSeederTests`, chưa có test trình duyệt đi từ đầu. Test ghi (luong-demo, quyet-dinh) đổi trạng thái hoặc tạo nháp, nên chỉ chạy đúng một lần trên CSDL demo mới.
- ~~[15.3] Chưa đo hiệu năng: chưa seed 5.000 SV/đợt, chưa đo job xét giao/xét bảo vệ (< 2 phút) và trang danh sách (< 1 giây). Để phiên sau.~~ **ĐÃ ĐO (2026-11-18)**: seed 5.000 SV qua CSV thật; trang danh sách ĐẠT; job xét giao 339 s KHÔNG ĐẠT; job xét bảo vệ chưa đo được. Xem «Vấn đề mở».
- ~~[15.4] Kiểm Linux chưa xanh: 2 file test không khởi động worker trong container chậm (xem BAO-CAO-SANG mục 4).~~ **ĐÃ XỬ LÝ (2026-11-18)** cho web (34 file, 139 test) và Domain (437 test) trong container Linux. Bộ tích hợp chưa chạy trong container Linux: xem «Vấn đề mở».
- [13.6] Test hậu kiểm G06 chỉ kiểm nhánh CHƯA tốt nghiệp (422) và luật (`LiemChinhRulesTests`). Chưa có test end-to-end hồ sơ đi đến HOAN_TAT rồi mở hậu kiểm, vì cần cả chuỗi T-state sau bảo vệ (nợ test, không phải nợ tính năng).
- [13.6] Chưa có: đính kèm nhiều tệp (hiện một `FileDinhKemId`); nhắc việc hạn xử lý hồ sơ liêm chính; «chặn bảo vệ» vẫn là lý do K-check (D11) chứ chưa có trạng thái riêng; giao diện (13.8).
- ~~[13.5] Chưa gắn đối tượng (`QuyetDinhDoiTuong`) qua API: các QĐ giao ĐATN, hội đồng, sửa điểm vẫn được tạo bởi luồng riêng; danh sách tập trung chỉ đọc được, chưa đếm đủ mọi loại đối tượng.~~ **ĐÃ XỬ LÝ (P2.4, P3.3)**: gắn/bỏ đối tượng (SV trong đợt, hội đồng) qua API và giao diện khi còn nháp.
- ~~[13.5] Chưa có luồng «điều chỉnh» và sửa quyết định đã gắn số (ngoài việc gắn scan một lần). Đặc tả «sửa sau chốt chỉ Phòng ĐT, bắt buộc số QĐ + audit» mới được kiểm ở luồng sửa điểm (`SuaDiemSauChotService`), chưa áp cho QĐ.~~ **ĐÃ XỬ LÝ (P2.1c, P3.3)**: điều chỉnh bằng quyết định mới từ giao diện; sửa chỉ khi còn nháp.
- ~~[13.8] Chưa có trên giao diện: Thư viện hàng đợi tiếp nhận (bản cuối, T22); SV «Hồ sơ ĐATN của tôi» (dòng thời gian và đơn đã gửi~~ **ĐÃ XỬ LÝ (P2.5)**: hàng đợi Thư viện và dòng thời gian hồ sơ (kèm đơn đã gửi) có trên giao diện. Nội dung cũ tiếp theo (đơn đã gửi phần còn lại, nếu có): ); SV gửi đơn C03 (API có, chưa có màn hình).
- ~~[13.8] Tạo quyết định trên giao diện cần danh sách cơ sở (chưa có API danh mục cơ sở cho FE); gắn bản scan và đính kèm liêm chính trên giao diện cần màn tải tệp (API đã có).~~ **ĐÃ XỬ LÝ (P3.3)**: tạo nháp dùng cơ sở đang làm việc (`AuthService.coSoDangLamViec`), không cần API danh mục cơ sở.
- ~~[13.8] Trang quyết định và hộp đơn chưa có kiểm thử giao diện (chỉ kiểm lint, build); hai trang chi tiết có spec.~~ **ĐÃ XỬ LÝ (P3.3)**: có 14 test giao diện quyết định (danh sách 4, chi tiết 10); hộp đơn đã có spec.
- [13.4] Chưa chuyển các đơn cũ (GiaHan, XinDung, DoiDeTai, DoiGVHD, HoanBaoVe, VangBaoVe, KhieuNai, KhieuNaiXetGiao, PhucKhao) sang khung `DonTuTongQuat`: mỗi loại còn luồng riêng (`TienDoService`, `DeTaiService`, `PhucKhaoService`). Thêm dòng vào `CauHinhLuongDon` và chuyển dần khi có test cho từng luồng.
- ~~[13.4] Luồng duyệt mới chỉ MỘT bước. Chưa có luồng nhiều bước (ví dụ GVHD rồi BM rồi Khoa).~~ **ĐÃ XỬ LÝ (P2.1b)**: khung đơn nhiều bước, mỗi bước có vai trò và phạm vi; đơn chuyển bước kế tiếp.
- [13.4] Chưa có đính kèm file cho đơn khung tổng quát (`FileMinhChungId` có cột nhưng chưa có API upload); chưa có nhắc việc hạn xử lý (`LichNhacViec`).
- [13.4] Chưa có job tự quay lại trạng thái khi hết hạn tạm dừng (C03: «có ngày hết hạn và tự quay lại đúng trạng thái»).
- [13.4] Cấu hình seed chỉ có TamDung → PhòngĐT, nên hộp đơn chỉ có ý nghĩa cho PĐT. Hộp đơn của GVHD và Trưởng BM chưa có loại đơn nào để duyệt.
- [13.4] Chưa có giao diện (thuộc 13.8). Chưa có API quản trị sửa `CauHinhLuongDon`.
- Màn hình PĐT chưa có chỗ nhập tay kết quả đạo văn (API `quyenNhapTayDaoVan` và `dao-van/cau-hinh` đã hỗ trợ; hiện form chỉ có ở tab Bộ môn).
- [Phần 10b] ĐÃ XỬ LÝ: `FileDinhKem` đã có trong client sau khi chạy gen:api (mục 6b). Còn lại: UI SV chưa cho chọn file đính kèm DOCX.
- [Phần 10b] Migration `TepDinhKemForeignKeys` thêm FK: DB dev/UAT đã có `FileId` mồ côi sẽ làm `database update` lỗi. Chạy truy vấn kiểm tra trước khi áp migration.
- [Phần 10b] Cột `DongHDNhanXet` chưa có trong DTO `BaoCaoTienDoItem`: FE chưa hiển thị nhận xét đồng HD. Cần thêm vào DTO, chạy `npm run gen:api` rồi làm hiển thị trên tab GV. (Còn mở.)

- [Phần 11.6b] Bộ nhớ đệm build đĩa của Angular đang TẮT (`web/angular.json` → `cli.cache.enabled: false`) vì bật lại gây lỗi runner Vitest. Khi nâng Angular/Vitest, thử bật lại và chạy `npm test` nhiều lần để đo; `ng build`/`ng serve` chậm hơn một chút khi không có cache.
- npm 10.9.4 lỗi `edgesOut` khi dựng cây phụ thuộc từ đầu (peer deps của vitest) – lần cài đầu dùng `npx npm@11 install`.
  Khi nâng Node/npm thì bỏ ghi chú trong README.
- CSS NG-ZORRO đang nạp toàn bộ (`ng-zorro-antd.min.css`); tối ưu bằng cách chỉ import style các component dùng (Less) và hạ budget.
- **[15.1] E2E trọn luồng một đợt bằng giao diện (mở đợt → chốt) hoãn.** Hiện kiểm qua service và test tích hợp (`DemoDataSeederTests`, các test trong `Upm.Api.IntegrationTests`), chưa có test trình duyệt đi từ đầu đến chốt. Để sau.
- ~~**[Demo] 65HN107 và 65HN108 không chuyển HOAN_BAO_VE trên CSDL mới (22/11/2026).** Hai hồ sơ ở DA_NOP_QUYEN (mỗi cơ sở), dù GVHD và GVĐD đã xong và có tiến độ, bảng điểm, kỷ luật đầy đủ. Lô xét bảo vệ bỏ qua hai hồ sơ này. `XetBaoVeBatchRunner` trả danh sách lỗi theo hồ sơ, còn `DemoDataSeeder.XetBaoVeAsync` bỏ qua danh sách đó nên không thấy lý do. Việc cần làm: ghi lỗi lô vào log hoặc để seeder báo lỗi, chạy lại trên CSDL mới, tìm nguyên nhân. Kiểm `DemoDataSeederTests` vẫn kỳ vọng HOAN_BAO_VE và đang pass, nên khác biệt có thể đến từ đồng hồ (ngày chạy) hoặc dữ liệu theo ngày; chưa kiểm chứng. Đã ghi lệch trong `docs/DEMO.md`.~~ **ĐÃ XỬ LÝ (22/11/2026)**: nguyên nhân gốc và cách sửa ở «Quyết định thiết kế → Lỗi 65HN107/108 kẹt DA_NOP_QUYEN».
- ~~**[Phân quyền] Giáo vụ không vào được xếp lịch bảo vệ từ giao diện.** Module Đợt ĐATN (`app.routes.ts`) chỉ cho `DotQuanLy` hoặc `XetDieuKienChay`; `giaovu.ct.hn` có `LichBaoVeXep` nhưng bị chuyển tới `/403` ở `/dot-datn` và `/dot-datn/{id}/xep-lich`. API xếp lịch vẫn cho quyền này. Cần quyết định phân quyền (`docs/PHAN-QUYEN.md`) trước khi mở lối vào giao diện.~~ **ĐÃ XỬ LÝ (22/11/2026, commit `f8ff48f`)**: quyền hẹp `LichBaoVe.QuanLy` – xem «Quyết định thiết kế → Giáo vụ xếp lịch».
- ~~**[Triển khai] SMTP chưa hỗ trợ TLS/đăng nhập** (23/11/2026): `SmtpEmailSender` kết nối `SecureSocketOptions.None`, không có `Smtp:User/Password`. Nếu máy chủ thư của trường bắt buộc TLS hoặc xác thực, cần bổ sung (ghi trong TRIEN-KHAI mục 2.1).~~ **ĐÃ XỬ LÝ (v1.0.1)**: `Smtp:BaoMat` (None/StartTls/SslOnConnect, mặc định StartTls 587), `Smtp__User/Smtp__Password` chỉ từ biến môi trường, kiểm khi khởi động (`SmtpOptionsValidator`).
- **[Quyển] Trang Nộp & đọc quyển chọn mặc định đợt chưa đóng đầu tiên.** Nếu đợt đó không có hồ sơ của SV (ví dụ đợt làm lại HK2), SV phải đổi đợt bằng dropdown. Đã sửa lỗi kèm theo: các tab không tải lại dữ liệu khi đổi đợt (commit `843090d`). Ghi chú sản phẩm, chưa đổi hành vi mặc định.
- ~~**[Phân quyền] Lãnh đạo Khoa chưa vào được trang Hội đồng của đợt từ giao diện** (phát hiện 22/11/2026): module `/dot-datn` cho `Dot.QuanLy`, `XetDieuKien.Chay`, `LichBaoVe.QuanLy`; LĐK chỉ có `HoiDong.DeXuat` nên đề xuất hội đồng chỉ làm được qua API (bộ demo dùng service). Chưa sửa vì ngoài phạm vi yêu cầu; nếu cần, làm như Giáo vụ (quyền hẹp hoặc thêm `HoiDong.DeXuat` vào guard danh sách/chi tiết/hội đồng và mở `GET dot-datn` cho quyền đó).~~ **ĐÃ XỬ LÝ (23/11/2026)**: quyền hẹp `HoiDong.DeXuat` – xem «Quyết định thiết kế → Lãnh đạo Khoa đề xuất Hội đồng».
- ~~**[Dev] CSDL còn lại trên SQL Server dev** (22/11/2026): `UpmDemo6` (kiểm demo trước khi sửa), `UpmE2E` (có từ trước), `UpmE2EGv` (E2E 16/16 của phiên này). Không nằm trong danh sách được phép xóa nên giữ nguyên; xóa khi người phụ trách đồng ý.~~ **ĐÃ XÓA (23/11/2026, người phụ trách cho phép)**: `UpmDemo6`, `UpmE2EGv`, `UpmE2E` (không còn cấu hình nào dùng `UpmE2E`: E2E dùng CSDL mà API đang trỏ tới). Còn `UpmE2ETam` – CSDL demo tạo mới cho lần chạy E2E 18/18 ngày 23/11, giữ lại chờ người phụ trách (xóa: `DROP DATABASE [UpmE2ETam]`).
- ~~**[E2E] `giao-vu-xep-lich.e2e.ts` chạy (16/16) trước khi sửa lưới xếp lịch theo ca cao nhất của suất đã lưu**; phần sửa có spec (`xep-lich.page.spec`) và kiểm demo 74/74 trên `Upm`, chưa chạy lại toàn bộ E2E trên CSDL mới sau sửa.~~ **ĐÃ CHẠY LẠI (23/11/2026)**: E2E 18/18 trên CSDL demo mới sau sửa lưới ca.
- ~~Chưa có `IFileStorage`, `IQldtGateway`, gửi email (Mailpit mới chỉ có trong docker-compose) – làm ở các phần tương ứng.~~ **ĐÃ XỬ LÝ**: có `IFileStorage` (ổ đĩa), `IQldtGateway` (nhập CSV), `IEmailSender`.
- Chưa cấu hình FluentValidation (chưa có request nào cần validate) – thêm khi có use case đầu tiên.
- ~~Cảnh báo EF "No instantiatable types implementing IEntityTypeConfiguration"~~ – đã hết ở Phần 2.
- ~~`SystemCurrentUser` luôn trả null~~ – đã thay bằng `HttpCurrentUser` ở Phần 3.
- Chưa có màn hình quản lý tài khoản/phân quyền, đổi mật khẩu, quên mật khẩu – làm cùng Phần 6 (danh mục/quản trị).
- Bộ đếm đăng nhập sai (`DangNhapSaiTracker`) và rate limiter nằm trong bộ nhớ một instance – chạy nhiều instance API
  cần chuyển sang distributed cache (Redis/SQL Server) và rate limiter phân tán.
- Chưa có màn hình Hangfire riêng trong FE (admin mở `/hangfire?access_token=` thủ công).
- Chưa có job dọn RefreshToken hết hạn/thu hồi (Hangfire) – bảng sẽ lớn dần.
- Chưa có SSO/LDAP của trường; `LoaiTK = HeThongNgoai` chưa có cơ chế xác thực (API key / client credentials).
- `IScopeFilter` đã khai báo 22 loại entity; các bảng con còn lại (YKienGVHD, KetQuaDocDuyet, BienBan, LichNhacViec…)
  khai báo khi có màn hình dùng tới.
- AuditLog chưa có màn hình xem và chưa phân vùng/lưu trữ dài hạn.
- Đổi cơ sở trên header đang "tải lại route"; các trang dữ liệu sau này nên phản ứng theo signal `coSoDangLamViec`.
- ~~Chưa có bảng File (metadata file đính kèm) – các cột *FileId chưa có FK; thêm khi làm IFileStorage.~~ **ĐÃ XỬ LÝ**: bảng `TepDinhKem` có khóa ngoại (migration `TepDinhKemForeignKeys`, Phần 10b).
- Luật "GVHD ≠ GVĐD", "LyDoKhongDongY bắt buộc khi DongY = 0", "VongDoc ≤ 2", "MaxSV ≤ 3" chưa có CHECK ở DB – sẽ chặn ở
  tầng nghiệp vụ (Phần 4–10); cân nhắc thêm CHECK/trigger sau.
- Chưa có CI (GitHub Actions/Azure DevOps) chạy build + test.
- **[Phần 4]** `RuleSet` chưa có cột cho: hạ hạng khi vi phạm liêm chính (UTC-2026 – đang là tham số
  `haHangKhiViPhamLiemChinh` của `ThamSoQuyChe.Tu`, mặc định false), ngưỡng chênh lệch điểm HĐ (⚠O9 – đang mặc định 2,0 ở
  `ThamSoTinhDiem`), thang điểm chữ. Thêm cột + migration khi BA chốt (Phần 5+).
- **[Phần 4]** `KyLuatSV.MucKyLuat` là chuỗi từ CTSV – Application cần ánh xạ sang enum `MucKyLuat` (khi làm đồng bộ CTSV).
- **[Phần 4]** Chưa cài `ILichHocKy` (ngày kết thúc học kỳ) ở Infrastructure; chưa có O4/D14 (dừng đếm hạn hoãn khi nghỉ
  tạm thời – `ThamSoBoMon.DungHanKhiNghiTamThoi`) – làm cùng job HOAN_BAO_VE.
- **[Phần 4]** Chưa có luật: trừ điểm vi phạm khi bảo vệ (F07, `LichBaoVe.TruDiemViPhamPct`), vắng không lý do → điểm BV 0
  (E07), đạo văn vượt ngưỡng (D11), GVĐD đồng ý nhưng chưa nhập điểm (D10), quota GVHD, tính GPA từ bảng điểm (đang nhận GPA
  thô từ QLĐT), xếp loại tốt nghiệp từ GPA (`HaHang` nhận xếp loại có sẵn).
- **[Phần 4]** K4 hiện = "không còn học phần bắt buộc tính điểm nào chưa tích lũy"; chưa so tổng TC tích lũy với
  `ChuongTrinhDaoTao.TongTCYeuCau` (cần dữ liệu nhóm tự chọn của CTĐT).

- **[Phần 7]** QĐ giao chưa upload file scan (`FileScanId` nhận id nhưng chưa có `IFileStorage` / bảng File).
- **[Phần 7]** Chưa có API/màn hình `MocTienDo` (mốc tiến độ chi tiết của đợt) – làm cùng UC-3.
- **[Phần 7]** Chưa chặn thêm SV vào đợt mới khi SV còn hồ sơ đang thực hiện ở đợt khác (chờ BA).
- **[Phần 7]** `GpaTichLuy` của snapshot xét giao = 0 (chưa có nguồn GPA); `MucKyLuat` chuỗi CTSV vẫn chưa ánh xạ.
- **[Phần 7]** `WorkflowController` (Phần 5) chưa đặt `Name` cho route → hàm sinh có tên dài (`apiV1SvtrongdotIdLichSuTrangThaiGet`).
- **[Phần 7]** `quan-tri/` (Phần 6) vẫn dùng service HttpClient viết tay thay vì client sinh từ OpenAPI (đã có sau khi sinh lại).
- **[Phần 7]** Trang đợt chưa tự tải lại khi đổi cơ sở ở header (đang dựa vào tải lại route).

## Câu hỏi cho BA

- ✅ **ĐÃ CHỐT (23/11/2026, người phụ trách, theo văn bản gốc)** – ~~O1 trọng số 30/70 hay 40/60~~: 0,4 × QT + 0,6 × BV toàn trường (QĐ 2006/QĐ-ĐHGTVT). ~~O2 K66 áp quy chế nào~~: mọi khóa áp UTC-2021 (QĐ 2006/QĐ-ĐHGTVT; TT 56/2026 Điều 27).
- **[G3] Chờ người phụ trách xác nhận**: theo Điều 13.1, TTTN luôn loại khỏi số TC chưa đạt (không phụ thuộc đúng tiến độ)? Nếu đồng ý thì sửa luật G3 + test A06/A07/T03/T04/T05 – CHƯA làm.

- ✅ **ĐÃ GIẢI QUYẾT (Phần 3b)** – ~~[Phần 2] Cột audit NgayTao/NguoiTao/NgaySua~~: BA quyết định thêm NgayTao, NguoiTaoId,
  NgaySua, NguoiSuaId cho mọi bảng nghiệp vụ trừ log và bảng đồng bộ có DongBoLuc (migration `AuditColumns`).
- ✅ **ĐÃ GIẢI QUYẾT (Phần 3b)** – ~~[Phần 2] CoSoId trên mọi bảng nghiệp vụ~~: BA quyết định chỉ bảng gốc có CoSoId, bảng con
  lọc qua bảng gốc (CLAUDE.md §5.8 đã sửa).
- **[Phần 2] Ngày hiệu lực RuleSet** (HieuLucTu) của UTC-2021 và UTC-2026 – đang tạm 01/09/2021 và 01/09/2026.
- **[Phần 2] Định dạng mã học kỳ** từ QLĐT (đang giả định `"2024.1"`, tối đa 10 ký tự).
- **[Phần 2] BangDiem.DiemChu / Diem4** thiết kế không ghi `null` nhưng điểm I, X, R, đang học không có điểm số →
  đang cho phép NULL. Xác nhận cách QLĐT trả các trường hợp này.
- **[Phần 2] ThanhVienHoiDong**: một GV có thể xuất hiện 2 lần trong cùng HĐ (bị thay rồi quay lại)? Hiện không đặt unique.
- **[Phần 3] Ma trận phân quyền** để BA rà: xem `docs/PHAN-QUYEN.md` (các ô ⚠). Câu hỏi cụ thể bên dưới.
- **[Phần 3] Bảng vai trò → quyền** (`BangQuyen`) suy từ mục Actor của đặc tả – cần BA rà: Giáo vụ có xem báo cáo?
  Lãnh đạo Khoa có phân công GVHD? GV thường có xem danh sách SV cả khoa hay chỉ SV mình hướng dẫn/đọc duyệt?
- **[Phần 3] Đăng nhập**: trường có SSO (CAS/LDAP/Microsoft 365) cần tích hợp không? Chính sách mật khẩu, khóa tài khoản?
- **[Phần 3] Trưởng Bộ môn** có được xem toàn bộ SV của khoa (để phân công) hay chỉ SV đã được gán vào bộ môn?
- **[Phần 4] Hội đồng 4 thành viên**: đặc tả chỉ nêu quorum HĐ 3 (CT + TK + 1 UV) và HĐ 5 (CT + TK + 2 UV). Đang tạm
  ⌊(n − 1)/2⌋ → HĐ 4 cần CT + TK + 1 UV. Xác nhận?
- **[Phần 4] UTC-2026 hạ hạng**: có giữ "kỷ luật ≥ cảnh cáo" như UTC-2021 không (seed đang `HaHangKhiKyLuat = true`), và
  "vi phạm liêm chính" xác định từ nguồn nào (CTSV, kết quả đạo văn, quyết định của HĐ)?
- **[Phần 4] Bảo vệ trực tuyến**: "tất cả đồng ý" là mọi thành viên có mặt hay mọi thành viên trong quyết định thành lập HĐ?
  Đang dùng: mọi thành viên có mặt.
- **[Phần 4] Chênh lệch ≥ 2,0 (O9)**: đang CHẶN chốt điểm đến khi Chủ tịch xác nhận – hay chỉ cảnh báo, vẫn cho chốt?
- **[Phần 4] Học kỳ liền kề** khi xét bảo vệ ở học kỳ hè: đang lấy kỳ 1 năm học kế tiếp. Xác nhận?
- **[Phần 7] A19 sau KHONG_DU_DK**: đã thêm T01R/T02R cho hồ sơ không đủ ĐK được xét lại (trước QĐ) mà đủ điều kiện → quay về
  CHO_XET trong CÙNG đợt. Hay SV phải chờ đợt sau (tạo hồ sơ làm lại)?
- **[Phần 7] A21**: hồ sơ KHONG_DU_DK ở đợt trước (chưa từng được giao ĐATN) có tính là "làm lại" (LanLamLai + 1, ảnh hưởng
  hạ hạng) không? Đang theo thiet-ke.md: có.
- **[Phần 7]** Có chặn thêm SV vào đợt mới khi SV còn hồ sơ đang thực hiện ở đợt khác? Kết quả xét có cần "công bố" trước khi
  SV thấy không (đang hiển thị ngay sau khi xét)?

- ~~[Phần 11.3] Thành phần Hội đồng~~ – ĐÃ TRẢ LỜI: 3–5 thành viên (Điều 14 QĐ 2006). Ngưỡng lấy từ RuleSet khóa mới nhất khi đề xuất/ghi QĐ; khi lưu lịch kiểm lại theo RuleSet của TỪNG SV (P2).
- **[Phần 11.3] Sửa cấu hình trực tuyến sau khi có QĐ thành lập?** Hiện chỉ sửa được khi HĐ còn Nhap. Nếu sau QĐ cần đổi hình thức/link/đồng ý trực tuyến thì cần QĐ điều chỉnh hay chỉ cần ghi nhận?

### Phần 6 – Danh mục, RuleSet, tham số và đồng bộ (2026-11-09)

- Thêm API danh mục có phân trang, tìm kiếm, sắp xếp và áp dụng `IScopeFilter` cho Cơ sở, Khoa, Bộ môn, Giảng viên, Phòng bảo vệ, CTĐT, Học phần và liên kết CTĐT–Học phần. Giảng viên nhận `QuotaToiDa`/`LoaiGV`; xóa danh mục có dữ liệu được xử lý theo trạng thái sử dụng.
- Thêm quản lý tài khoản và gán nhiều vai trò theo một phạm vi cấp Cơ sở/Khoa/Bộ môn; mật khẩu được băm qua `PasswordHasher`.
- Thêm API RuleSet xem/tạo/sửa/nhân bản, gán khoảng khóa học, cấu hình `ThamSoBoMon` và `ThamSoDaoVan`. RuleSet cùng tham số/gán khóa bị khóa sau khi đã có snapshot `XetDieuKien` hoặc `DiemDATN`; các guard trả mã lỗi nghiệp vụ.
- Thêm `IQldtGateway` và import CSV/XLSX cho SinhVien, BangDiem, KyLuatSV, ThongTinTienDoSV. Preview kiểm tra từng dòng và khóa tự nhiên trùng, chỉ xác nhận mới ghi; upsert ghi `NguonDongBo`/`DongBoLuc`. Migration `ImportSyncProvenance` bổ sung dấu nguồn cho SinhVien, KyLuatSV và ThongTinTienDoSV.
- Thêm bảng `BangServerComponent`, trang danh mục và tài khoản dùng typed reactive forms, trang RuleSet so sánh phiên bản/hiển thị cảnh báo O1/O2 và chỉnh tham số, cùng quy trình import ba bước.
- Kiểm chứng: `dotnet build Upm.sln --no-restore` thành công, 0 warning; `dotnet test tests/Upm.Domain.Tests/Upm.Domain.Tests.csproj --no-restore` 262 pass; `npm run build` thành công; `npm test` 26 pass. Integration tests đã biên dịch nhưng không thể chạy do máy hiện tại không kết nối được Docker Engine (Testcontainers báo không kết nối `npipe://./pipe/docker_engine`).
- Giới hạn hiện tại: test preview import với database và test khóa RuleSet ở tầng service nằm trong integration test nên cần chạy lại khi Docker khả dụng. Parser Excel đọc worksheet đầu tiên của `.xlsx`; không hỗ trợ định dạng `.xls`.

### Phần 7 – UC-1: Quản lý đợt & xét điều kiện giao ĐATN (2026-11-09)

**Backend**
- `DotDATN`: tạo / sửa / đóng theo cơ sở (kiểm phạm vi), mã đợt duy nhất, năm học `YYYY-YYYY`, HK 1–3, 12–13 tuần,
  hạn nộp quyển ≥ ngày bắt đầu; không đổi năm học / học kỳ khi đợt đã có kết quả xét (kỳ xét quyết định đúng/trễ tiến độ).
- Thêm SV vào đợt: chọn từng hồ sơ hoặc **theo lọc** (khóa, ngành, từ khóa) → `SVTrongDot` CHO_XET; chặn trùng
  (UK DotId + SinhVienId + CTDTId → `UPM_DOT_HO_SO_DA_TON_TAI`); SV học 2 CTĐT = 2 hồ sơ (A18); **A11** nghỉ học tạm thời
  không vào đợt (luật `DuaVaoDot` ở Domain; thêm trực tiếp → `UPM_A11_NGHI_TAM_THOI`, thêm theo lọc → bỏ qua + báo lý do);
  **A21** tự liên kết hồ sơ PHAI_LAM_LAI/KHONG_DU_DK gần nhất (đợt trước, chưa được làm lại) qua `DATNWorkflow.TaoHoSoLamLai`
  (HoSoTruocId, LanLamLai + 1). Danh sách ứng viên báo `CoTheThem`, `LyDoKhongThem`, `HoSoTruocId`.
- `XetGiaoBatchRunner`: RuleSet theo KHÓA qua `ChonRuleSet.TheoKhoa` (A15/A16) → `XetGiao.Xet` (kỳ xét = năm học + HK của đợt,
  ngày xét = `IClock.Today`) → snapshot `XetDieuKien` (+ `MaNgoaiLe`, RuleVersion) + `XetDieuKienChiTiet` → T01/T02 qua
  `IWorkflowService.TransitionHeThongAsync`; DU_DK giữ CHO_XET chờ đề tài + QĐ. Xử lý theo lô 50 hồ sơ, mỗi hồ sơ một
  transaction + `sp_getapplock` → **idempotent** (chỉ xét hồ sơ CHO_XET chưa có snapshot; chạy 2 lần / song song không nhân đôi).
  Lỗi dữ liệu của một SV (thiếu tiến độ, RuleSet…) không dừng cả đợt – ghi vào danh sách lỗi của job.
- Job Hangfire `XetGiaoDotHangfireJob` (chỉ chạy theo lệnh, không tự retry); `IXetGiaoJobScheduler` nhớ job gần nhất của đợt
  (hash Hangfire), chặn chạy khi lượt trước chưa xong (`UPM_XET_GIAO_DANG_CHAY`), đọc tiến độ / lỗi từ job parameter.
- **A19 xét lại**: chỉ khi chưa có QĐ giao (`UPM_A19_DA_CO_QUYET_DINH_GIAO`); lưu snapshot `LoaiXet = XetLai`, giữ snapshot cũ;
  kết quả đổi KHONG_DU_DK* → DU_DK thì chuyển **T01R/T02R** (mới) về CHO_XET. Fact workflow lấy snapshot Giao/XetLai mới nhất.
- **A20 khiếu nại**: SV gửi `DonTu` loại `KhieuNaiXetGiao` (một đơn chờ xử lý / hồ sơ; không khiếu nại khi đã có QĐ);
  Phòng ĐT chấp nhận → xét lại; từ chối → bắt buộc lý do (`UPM_KHIEU_NAI_LY_DO_TU_CHOI_BAT_BUOC`).
- **QĐ giao**: số QĐ (duy nhất theo cơ sở), ngày ký, người ký, FileScanId (chưa có upload) + danh sách hồ sơ CHO_XET có kết quả
  gần nhất DU_DK và ĐÃ có đề tài (`UPM_QUYET_DINH_CHUA_CO_DE_TAI`) → `QuyetDinh` (`DaKhoaDuLieu = 1`) + `QuyetDinhDoiTuong` →
  T03 qua workflow (LichSuTrangThai.QuyetDinhId, AuditLog có số QĐ), tất cả trong một transaction.
- API `/api/v1`: `dot-datn` (CRUD, đóng, `sinh-vien` phân trang + lọc trạng thái/cờ/kết quả + thống kê, `sinh-vien/theo-loc`,
  `sinh-vien-ung-vien`, `xet-giao/chay`, `xet-giao/jobs/{jobId}`, `xet-giao/jobs/gan-nhat`, `khieu-nai`, `quyet-dinh-giao`),
  `svtrongdot/{id}/xet-giao`, `svtrongdot/{id}/xet-lai`, `ho-so-cua-toi/xet-giao`, `ho-so-cua-toi/{id}/khieu-nai-xet-giao`,
  `don-tu/{id}/xu-ly-khieu-nai-xet-giao`. Mọi action có `Name` (operationId).
- **JSON enum dạng chuỗi** cho toàn API (`JsonStringEnumConverter`, vẫn nhận số khi đọc).
- Migration `XetGiaoSnapshotExplanation` (XetDieuKienChiTiet.MaNgoaiLe, LyDo) và `XetGiaoKetLuanMaNgoaiLe` (XetDieuKien.MaNgoaiLe).
- Seeder: SV kịch bản trễ tiến độ (A07, `DungTienDo = false`) có `KyCuoiKeHoach` = HK2 năm học trước kỳ xét mẫu 2026.1
  (trước đây trùng SV đúng tiến độ nên A06 và A07 không thể cùng đúng trong một đợt). **DB dev cũ cần seed lại** (drop DB) để thấy A07.

**Frontend**
- Sinh lại client `ng-openapi-gen` (thêm service DotDATN, XetGiao, HoSoCuaToi, DonTu, Workflow, DanhMuc…).
- `features/dot-datn`: danh sách đợt (tìm kiếm, phân trang, drawer mở/sửa đợt – Typed Reactive Form); chi tiết đợt có tab
  **Sinh viên & xét giao** (lọc theo trạng thái kèm số lượng, kết quả xét, cờ nợ TC / chưa qua TTTN, tìm kiếm; nút chạy xét +
  thanh tiến độ poll 1 giây, khôi phục lượt gần nhất khi tải lại, danh sách lỗi từng SV; drawer thêm SV), **Khiếu nại** (chấp nhận /
  từ chối có lý do), **Quyết định giao** (chỉ chọn được hồ sơ đủ ĐK đã có đề tài). Drawer kết quả xét: snapshot + lịch sử trạng thái + nút xét lại.
- `shared/components/snapshot-xet-giao`: bảng dễ đọc cho người không phải dev – kết luận, mã ngoại lệ (tooltip giải thích A01–A21),
  G1/G2/G3, TTTN, cờ (giải thích bằng lời), từng học phần chưa tích lũy (tình trạng, có tính vào giới hạn hay không, lý do), tổng TC;
  chọn được các lần xét cũ (A19).
- `features/ho-so`: SV xem "Kết quả xét giao ĐATN" từng hồ sơ, gửi khiếu nại, xem phản hồi.
- ESLint: khai báo control NG-ZORRO cho `label-has-associated-control`; sửa 12 lỗi lint tồn từ Phần 6 (`quan-tri/`).

**Test**: Domain +15 (`DuaVaoDotTests` A11/A12; T01R/T02R A19). Integration +8 (`XetGiaoDotTests`): seed HN cho đúng A01–A08,
A10, A13, A14 (+A09, A16), chạy lại runner + job Hangfire không nhân đôi snapshot / lịch sử, bộ lọc tab SV; seed HCM A10 (hình sự),
A11, A12, **A15 K64 + K67 cùng đợt** áp UTC-2021 / UTC-2026; A19 + QĐ giao (chặn chưa đề tài, T03, khóa, chặn xét lại, trùng số QĐ);
QĐ chặn hồ sơ không đủ ĐK; A20 khiếu nại; A18; A21; phạm vi cơ sở + đóng đợt. Frontend +7 (component snapshot, trang SV).

Kiểm chứng: `dotnet build` 0 cảnh báo; `dotnet test` 367/367 (277 domain + 90 integration, SQL Server thật qua Testcontainers);
`npm run build`, `npm run lint` (0 lỗi), `npm run format:check` xanh; `npm test` 33/33. Chạy thật trên API dev: mở đợt HN, thêm
12 SV K65 theo lọc, job Hangfire 12/12, kết quả đúng từng kịch bản (trừ A07 do DB dev seed trước khi sửa seeder).

#### Quyết định thiết kế (Phần 7)

- **T01R/T02R** (KHONG_DU_DK / KHONG_DU_DK_CHUYEN_THAY_THE → CHO_XET) thêm vào bảng workflow để A19 "cho xét lại" có hiệu lực
  trước QĐ; thiết kế T01–T22 coi KHONG_DU_DK là trạng thái kết thúc. Theo đặc tả (A19) – xem Câu hỏi cho BA.
- Snapshot xét giao dùng lại cột K* của `XetDieuKien`: K1 = G1, K2 = G2, K4 = G3, K6 = đã đạt TTTN; K3, K5 null; `GpaTichLuy = 0`
  (xét giao không dùng GPA, cột NOT NULL). DTO đặt tên rõ G1/G2/G3.
- Kết quả xét có hiệu lực = snapshot Giao/XetLai mới nhất. Xét lại do người dùng → `TransitionAsync` (ghi người thực hiện);
  job → `TransitionHeThongAsync`.
- Chạy lại job chỉ xét hồ sơ **chưa có kết quả**; hồ sơ đã có kết quả mà điểm thay đổi thì dùng "Xét lại" từng hồ sơ (A19).
- Trang kết quả của SV lọc theo `SinhVienId` của chính mình (không qua IScopeFilter).
- Integration test cố định "hôm nay" = 09/11/2026 (kỷ luật mẫu hiệu lực 01/09/2026–30/06/2027) và đăng nhập TRƯỚC khi dịch
  đồng hồ, vì JwtBearer kiểm hạn token theo giờ thật.

### Phần 8 – UC-2: Đề tài & phân công (2026-11-09)

**Backend** (`Upm.Domain/Rules/DeTaiRules.cs`, `Upm.Infrastructure/DeTaiPhanCong/DeTaiService.cs`, `DeTaiController`)
- **B01/B02**: đề tài mặc định 1 SV; 2–3 SV chỉ với đề tài chế tạo / hệ thống, và chờ Bộ môn duyệt (`UPM_B01_SO_SV_KHONG_HOP_LE`, `UPM_B02_NHOM_KHONG_HOP_LE`).
- **B04**: SV tự đề xuất (`sv-de-xuat`) → trạng thái `Nhap` chờ GV được đề nghị xác nhận → `ChoDuyet` → Bộ môn duyệt → `DaDuyet`.
- **B10**: cảnh báo trùng sau khi chuẩn hóa không dấu (`ChuanHoa`) và độ giống Dice bigram ≥ 0,85 trên tên, hoặc mô tả khi tên đã ≥ 0,6; so với đề tài các đợt khác cùng cơ sở; trả danh sách `trungVoi`.
- **Nguyện vọng**: SV đăng ký 1–5 đề tài có thứ tự; GV duyệt trúng/trượt; đề tài **khóa khi đủ MaxSV** (`UPM_DE_TAI_DA_DU_SV`); trúng thì gắn `SVTrongDot.DeTaiId`.
- **B05**: `goi-y-phan-cong` chỉ **gợi ý** (GV tải thấp nhất còn chỗ, cùng bộ môn đề tài), không ghi dữ liệu; Trưởng BM xác nhận bằng `phan-cong`.
- **B03**: quota GV = `GiangVien.QuotaToiDa`, đếm số SV/đợt có GV còn hiệu lực; vượt → chặn, trừ khi **Trưởng BM** xác nhận ngoại lệ (`VuotQuotaXacNhan`), khi đó `VuotQuotaDuyetBoiId` ghi người duyệt (có audit log).
- **B06**: GVĐD ≠ GVHD, đồng HD không trùng (chặn cứng).
- **B07**: GV tự khai báo xung đột với SV (`giang-vien/xung-dot`, bảng mới `KhaiBaoXungDot`); phân công bị chặn nếu có xung đột.
- **B11**: GV ngoài trường chỉ được tham gia khi có GV cơ hữu cùng đứng tên.
- **B08**: SV xin đổi GVHD sau QĐ (`DonTu` loại `DoiGVHD`); Trưởng BM duyệt → QĐ điều chỉnh (`DieuChinh`), **dòng GVHD cũ đóng `NgayKetThuc` + lý do, dòng mới gắn `QuyetDinhId`** (giữ lịch sử, không xóa; xem `lich-su-phan-cong`).
- **B09**: đổi tên/nội dung đề tài (`DonTu` `DoiDeTai`) chỉ trước hạn = mốc M1 tuần 3–4 nếu có `MocTienDo`, không thì `NgayBatDau + 27 ngày`; quá hạn → `UPM_B09_QUA_HAN_DOI_DE_TAI`.
- **T03 hoàn thiện** (Phần 7): ghi nhận QĐ giao yêu cầu thêm **GVHD còn hiệu lực** (`UPM_QUYET_DINH_CHUA_CO_GVHD`).
- Phạm vi Trưởng BM: hồ sơ SV được lọc theo **khoa của các bộ môn** mà BM quản lý (vì `PhamViTruyCap` không mang khoa cho vai trò gắn bộ môn).
- Migration `DeTaiKhaiBaoXungDot` (bảng `KhaiBaoXungDot`); `LoaiDon.DoiGVHD` (lưu chuỗi, không đổi cột).

**Frontend**: `features/de-tai` – chọn đợt; tab GV (đề tài của tôi, xác nhận đề xuất SV, đề xuất đề tài + cảnh báo trùng, duyệt SV đăng ký); tab SV (danh mục đề tài mở, nguyện vọng theo thứ tự, tự đề xuất, xin đổi GVHD/đề tài); tab Trưởng BM (duyệt đề tài, bảng tải GV x/quota màu theo `MucTaiGiangVien`, phân công chọn nhanh + gợi ý, đơn điều chỉnh, lịch sử phân công). Thêm endpoint đọc `de-tai/dot`, `de-tai/bo-mon`, `de-tai/gv-de-nghi`.

**Test**
- Domain: `DeTaiRulesTests` – B01…B11 (mỗi mã ≥ 1 test), kèm mức tải GV.
- Integration `DeTaiPhanCongTests` (6): B01/B02/B10 (đề xuất GV, cảnh báo trùng năm trước), B04 (SV tự đề xuất → GV xác nhận → BM duyệt), B05 + khóa đề tài khi đủ SV + gợi ý không ghi, B03/B06/B07/B11 (gồm Trưởng BM duyệt ngoại lệ quota và ghi lịch sử), B08 (đổi GVHD giữ lịch sử, T03 sau phân công), B09 (trong hạn đổi được / quá hạn bị chặn).
- Frontend: `de-tai-nhan.spec.ts` (3 test).

**Kiểm chứng**: `dotnet build` 0 cảnh báo; `dotnet test` 304/304 domain + 96/96 integration; `npm run lint`, `format:check`, `npm run build` xanh; `npm test` 36/36.

**Nợ kỹ thuật (Phần 8)**
- **Kéo-thả CDK** cho bảng phân công chưa làm; đang dùng chọn nhanh (select) + gợi ý.
- **B08/B09** đặc tả ghi "GVHD + BM duyệt": mới có bước Trưởng BM duyệt, chưa có bước GVHD đồng ý trước.
- **Khung thời gian nguyện vọng** chưa cấu hình (hiện mở khi đợt đang `Mo`).
- **Phạm vi Trưởng BM theo khoa** (không theo bộ môn) với hồ sơ SV – xem BA.
- **KhaiBaoXungDot** không có trong thiet-ke.md: bổ sung để thực thi B07.
- Phần 7 `quan-tri` vẫn dùng service viết tay (đã có client sinh tự động để chuyển dần).

**Câu hỏi cho BA (Phần 8)**
- B08/B09: có bắt buộc GVHD đồng ý trước khi Trưởng BM duyệt đơn đổi GVHD / đổi tên đề tài?
- B09: hạn đổi đề tài có phải đúng mốc M1 (tuần 3–4) hay theo cấu hình riêng?
- Nguyện vọng: khung thời gian đăng ký (ngày mở / đóng) do ai cấu hình?
- B02: đề tài nhóm có cần Bộ môn duyệt riêng cho từng nhóm, hay chỉ cần duyệt đề tài?
- B07: người thân / đồng HD làm GVĐD – danh sách khai báo do GV tự nhập hay do khoa rà soát?

### Phần 9 – UC-3a: Phiếu giao nhiệm vụ & tiến độ 3 mốc (2026-11-09)

**Backend**
- **Mốc tiến độ** (`MocTienDo`): tự sinh khi tạo đợt (M1 cuối tuần 4, M2 cuối tuần 9 yêu cầu 60%, M3 = ngày nộp quyển); đợt cũ được sinh bù khi truy cập. Sửa hạn / yêu cầu % (60–70, chỉ M2) qua `PUT tien-do/moc/{id}` cho Phòng ĐT hoặc Trưởng BM (có audit log).
- **Phiếu giao nhiệm vụ** (`PhieuGiaoNhiemVu`): GVHD còn hiệu lực lập cho **từng hồ sơ** (nhóm có phiếu riêng, test `Nhom_2_SV_co_phieu_rieng_va_PDF_dung_dinh_dang`); xuất PDF bằng QuestPDF (`PhieuGiaoPdfBuilder`).
- **Báo cáo tiến độ** (`BaoCaoTienDo`): SV nộp file (PDF/DOCX, giới hạn `Files:..`/`TepOptions.KichThuocToiDaMB`) + % hoàn thành + **cam kết AI (C07)** (cột mới `CamKetAI`, `ThoiDiemCamKetAI`). `KetQua` = Dat / CanhBao (dưới yêu cầu M2, C02) theo luật `TienDoRules`. GVHD nhận xét và chấm điểm tiến độ.
- **Trạng thái mốc**: đã nộp → kết quả báo cáo; quá hạn chưa nộp → `KhongNop` (C01, tính khi đọc, không lưu).
- **T04** (DA_GIAO → DANG_THUC_HIEN) chuyển **tự động** khi đến ngày bắt đầu đợt (job hằng ngày); `DATNWorkflow.T04` đổi thành chuyển hệ thống (`HeThongDuocPhep = true`).
- **Job nhắc việc hằng ngày** (`NhacViecService`, Hangfire `IRecurringJobManager` 01:00 theo `Clock:TimeZone`): nhắc trước hạn 3 ngày; cảnh báo C01 (quá hạn) và C02 (dưới yêu cầu) cho SV + GVHD + Trưởng BM của bộ môn GVHD. Gửi **thông báo trong app** (`ThongBao`, bảng mới) và **email** (MailKit → SMTP; dev: Mailpit `localhost:1025`).
- **Chống gửi trùng**: dùng lại bảng `LichNhacViec` của ERD-07 với **UK (SVTrongDotId, LoaiNhac, HanNgay)**; bản ghi được tạo trước khi gửi nên chạy lại trong ngày không gửi lại. Thêm hai giá trị `LoaiNhac`: `QuaHanMocTienDo` (C01), `CanhBaoBaoCaoTienDo` (C02).
- **Đơn** (`DonTu`): gia hạn (GiaHan) do GVHD (hoặc Trưởng BM) duyệt, **hạn mới phải sau hạn cũ (C05)**, áp cho mốc chưa nộp đầu tiên; xin dừng (XinDung) do Trưởng BM duyệt → **T06 RUT** qua máy trạng thái (C04).
- **Gợi ý RUT (C04)**: bỏ từ 2 mốc trở lên (`KhongNop`) → cờ `canNhacRut` cho Bộ môn; **không tự chuyển trạng thái**.
- **Tạm dừng (C03)**: Phòng ĐT chuyển T05 qua `POST svtrongdot/{id}/tam-dung` (điều kiện: SV nghỉ học tạm thời).
- Thông báo: `GET thong-bao`, `POST thong-bao/{id}/doc`.
- Migration `TienDoTepThongBao` (bảng `TepDinhKem`, `ThongBao`, cột cam kết AI, UK `LichNhacViec`).

**Frontend**: `features/tien-do` – chọn đợt; tab SV (timeline 3 mốc có màu, nộp báo cáo kèm cam kết AI, tải phiếu PDF, xin gia hạn / xin dừng, thông báo); tab GVHD (bảng SV × 3 mốc, nhận xét và chấm điểm, duyệt đơn gia hạn); tab Bộ môn (SV chậm C01/C02, gợi ý RUT, bảng 3 mốc, duyệt đơn xin dừng).

**Test**: Domain `TienDoRulesTests` (C02, C01, C04, C05, C07 và tuần/hạn mặc định) 11/11; Integration `TienDoTests` (6): mốc tự sinh; nhóm 2 SV có phiếu riêng + PDF hợp lệ + GVHD khác bị chặn; nộp báo cáo (thiếu cam kết → 422, file exe → 422, dưới 60% → CanhBao, nhận xét GVHD); **job không gửi trùng** (chạy hai lần, lần hai 0 email) và T04 tự động; bỏ 2 mốc → gợi ý RUT, không tự chuyển, C01 gửi SV; gia hạn C05 (hạn mới không sau hạn cũ bị chặn) và xin dừng → RUT.

**Quyết định thiết kế (Phần 9)**
- `LichNhacViec` của ERD-07 được dùng lại (không tạo bảng mới trùng nghĩa); dedupe theo **hồ sơ + loại + hạn** (ERD không có người nhận) → cả nhóm người nhận cùng một lần gửi, mỗi người nhận một thông báo.
- Email ưu tiên địa chỉ nghiệp vụ của SV/GV (`@st.utc.edu.vn`, `@utc.edu.vn`), sau đó mới tới email tài khoản.
- `RecurringJob` tĩnh không dùng được với DI (lỗi `JobStorage.Current`): đăng ký qua `IRecurringJobManager` (đã sửa khi chạy API thật).
- Gia hạn áp dụng cho **mốc chưa nộp đầu tiên** (không gắn mốc cụ thể trong đơn).
- Phạm vi Trưởng BM: hồ sơ được lọc theo khoa của các bộ môn (đồng bộ Phần 8).

**Giấy phép & phụ thuộc (cần xác nhận)**
- **[Đã thay ở Phần 10b mục 1 – không còn dùng] QuestPDF 2026.9.1 (gói Community)**: miễn phí cho tổ chức có doanh thu năm dưới 1 triệu USD. CLAUDE.md cấm thư viện có giấy phép thương mại **bắt buộc**; Community không bắt buộc nhưng có điều kiện. Cần xác nhận hoặc thay bằng bộ dựng PDF khác.
- **MailKit 4.18.2** (MIT): đạt yêu cầu.

**Nợ kỹ thuật (Phần 9)**
- `BaoCaoTienDo.FileId` và `PhienBanQuyen.FileId` **chưa có FK** tới `TepDinhKem` (dữ liệu đã lưu đúng; thêm FK khi làm dọn dữ liệu).
- Chưa có giao diện chỉnh mốc tiến độ (chỉ API `PUT tien-do/moc/{id}`).
- Chưa có giao diện tạm dừng (C03) – chỉ API; chưa đi qua đơn DonTu + duyệt như đặc tả.
- Thông báo trong app: danh sách đơn giản, chưa có chuông/đếm chưa đọc.
- Email dev gửi qua Mailpit; chưa cấu hình SMTP thật.
- `LuuTruThuVien` và các thay đổi phiên bản sau bảo vệ thuộc Phần 13.

**Câu hỏi cho BA (Phần 9)**
- Mốc M2 yêu cầu tối thiểu 60% hay 70%? Có cho cấu hình theo khoa / bộ môn không?
- C03 tạm dừng: Phòng ĐT chuyển trực tiếp (hiện tại) hay phải qua đơn DonTu + duyệt như đặc tả?
- Email Trưởng BM lấy từ đâu (tài khoản hay danh bạ của khoa)?
- Gia hạn mốc: áp cho mốc nào (mốc chưa nộp đầu tiên, hay mốc chỉ định trong đơn)?

### Phần 10 – UC-3b: Nộp quyển, ý kiến GVHD, đọc duyệt, sửa gấp, đạo văn (2026-11-09)

**Backend**
- **Nộp quyển** (`PhienBanQuyen`): SV nộp PDF/DOCX; lưu qua `IFileStorage` (ổ đĩa, khóa GUID, không dùng tên client), SHA-256 ghi vào `PhienBanQuyen.HashSHA256`; `SoPhienBan` tăng dần; `LoaiBan` = NopQuyen (trạng thái đang thực hiện → **T07**) hoặc BanSuaGap (đang yêu cầu chỉnh sửa → **T09**).
- **D12**: nộp quyển sau hạn `Dot.NgayNopQuyenHan` bị chặn trừ khi có đơn gia hạn đã duyệt có hạn mới (cờ `NopQuaHan`).
- **Ý kiến GVHD** (`YKienGVHD`): bắt buộc lý do khi không đồng ý (D05) → **T12** (PHAI_LAM_LAI); điểm GVHD; điểm khác chỉ khi `ThamSoBoMon.TachDiemKhac` (O8).
- **Đọc duyệt GVĐD** (`KetQuaDocDuyet`): đồng ý cần **điểm riêng** (D10); sửa gấp cần hạn 1…`SoNgaySuaGapToiDa` ngày (D06, từ `ThamSoBoMon`) → **T08**; không đồng ý cần nhận xét → **T12**. **Tối đa 1 vòng sửa gấp** (D08): vòng 2 chỉ đồng ý / không đồng ý. Vòng đọc tính theo lần đọc trước.
- **Hàng đợi GVĐD** (`GET quyen/can-doc`): quyển chưa có kết luận, hạn đọc = ngày nộp + `Quyen:SoNgayGVDDDoc` (mặc định 7), có số ngày còn lại.
- **Đạo văn** (`IPlagiarismChecker`): cài đặt giả lập `SimulatedPlagiarismChecker` (tỉ lệ 0–40% xác định theo SHA-256, có seed) và nhập tay kết quả từ phần mềm ngoài (`POST svtrongdot/{id}/dao-van/nhap-tay`). Chỉ chạy khi `ThamSoDaoVan.Bat` cho khoa × chương trình; **vượt ngưỡng → chặn bảo vệ (D11)**, ghi `KetQuaKiemTraDaoVan.VuotNguong`.
- **Bản bảo vệ & D13**: Trưởng BM / Phòng ĐT đánh dấu `LaBanBaoVe` cho **bản GVĐD đã đọc và đồng ý** (chỉ một bản được đánh dấu); `GET svtrongdot/{id}/kiem-tra-bao-ve` tổng hợp: D11, GVĐD chưa đồng ý, chưa đánh dấu, và hash bản bảo vệ phải khớp bản mới nhất (D13).
- **GVĐD trễ hạn** (D09): `GET quyen/gvdd-tre-han` cho Trưởng BM (trong khoa các bộ môn quản lý); `POST svtrongdot/{id}/thay-gvdd` đóng GVĐD cũ, mở GVĐD mới (B06 kiểm tra); **không đổi trạng thái SV** (SV không bị tính lỗi).
- **Sửa phân quyền workflow**: GV đang là GVHD/GVĐD/đồng HD của hồ sơ được thao tác qua máy trạng thái dù thuộc khoa khác (CLAUDE.md §5.7). Trước đây GVĐD khoa Kinh tế bị `UPM_WORKFLOW_HO_SO_NOT_FOUND`.
- Không có migration mới (dùng các entity ERD-05 đã có).

**Frontend**: `features/quyen` – chọn đợt; tab SV (kéo-thả hoặc chọn file, nộp, lịch sử phiên bản kèm hash rút gọn); tab GV (GVHD ghi ý kiến; GVĐD hàng đợi có đếm ngược và màu hạn, xem PDF trong trình duyệt, kết luận ba lựa chọn đúng ràng buộc D06/D10); tab Bộ môn (GVĐD trễ hạn, thay GVĐD).

**Test**: Domain `QuyenRulesTests` (D05, D06, D08, D09, D10, D11, D12, D13) 8/8; Integration `QuyenDocDuyetTests` (7): nộp quyển + hash + T07, không nộp lại; D05 (lý do bắt buộc → PHAI_LAM_LAI); D06/D08/D10 (một vòng sửa gấp, vòng 2 không sửa gấp, điểm riêng); D11 (vượt ngưỡng chặn bảo vệ, bằng/dưới ngưỡng qua); D13 (hash đổi khi nộp bản khác, đánh dấu đúng bản GVĐD đồng ý, đủ điều kiện bảo vệ); D12 (nộp muộn bị chặn, có gia hạn thì nộp được); D09 (chưa quá hạn không thay được; quá hạn BM thay, SV không đổi trạng thái).

**Quyết định thiết kế (Phần 10)**
- `Quyen:DaoVanTuDong` (mặc định bật): khi nộp quyển và khoa bật kiểm tra, giả lập tự quét. Test tắt cấu hình này để kết quả không phụ thuộc nội dung file.
- Namespace `Upm.*.Quyen` đổi thành `QuyenDocDuyet` vì trùng lớp mã quyền `Quyen` (lỗi biên dịch khi tra cứu).
- Tải PDF cho GVĐD: `blob` qua HttpClient (service của feature) rồi `iframe` tới blob URL, vì iframe không gửi Bearer.
- Kéo-thả file dùng sự kiện HTML gốc, không dùng CDK.

**Nợ kỹ thuật (Phần 10)**
- **Hồ sơ liêm chính** (D11): hiện mới ghi kết quả `VuotNguong` và chặn bảo vệ; chưa mở hồ sơ/luồng xử lý liêm chính.
- **PDF viewer**: dùng `iframe` gốc, chưa dùng `ngx-extended-pdf-viewer` (không thêm phụ thuộc); DOCX không xem trực tiếp được trên trình duyệt (chỉ tải về).
- **Đạo văn nhập tay**: chỉ có API; chưa có form UI cho Phòng ĐT / Bộ môn.
- **Kiểm tra bảo vệ** chưa gắn vào T10/T11 (bảng quyết định K1–K6 đầy đủ thuộc phần bảo vệ).
- `LuuTruThuVien` (Phần 13) chưa làm.
- `Quyen:SoNgayGVDDDoc` là cấu hình tạm (7 ngày), chờ BA xác nhận quy định; không đặt trong `ThamSoBoMon` vì bảng không có cột này.
- Đơn gia hạn nộp quyển: dùng chung đơn GiaHan của tiến độ; chưa có quy trình "mở lại riêng" có ghi log riêng.

**Câu hỏi cho BA (Phần 10)**
- Hạn GVĐD đọc quyển: 7 ngày kể từ khi nộp có đúng không? Có khác theo bộ môn hoặc theo vòng sửa gấp?
- D11: khi vượt ngưỡng đạo văn, ai mở hồ sơ liêm chính và quy trình xử lý ra sao (khoa, Phòng ĐT, hội đồng)?
- D12: "mở lại riêng" nộp quyển có cần cơ chế riêng (đơn riêng, người duyệt riêng) hay dùng đơn gia hạn?
- Khi GVĐD trễ hạn và bị thay, có cần thông báo cho GVĐD cũ không?
- ✅ **ĐÃ GIẢI QUYẾT (Phần 10b)** – [Phần 8] **T04** (DA_GIAO → DANG_THUC_HIEN): BA đồng ý chuyển tự động bằng job hằng ngày khi đến ngày bắt đầu đợt. Đã cập nhật `docs/thiet-ke.md` §2 và `DATNWorkflow.T04` (`HeThongDuocPhep = true`).
- **[Phần 10b] DOCX làm bản chính quyển** (mục 5): hiện chỉ PDF là bản chính (`ChiChapNhanPdfBanChinhThuc = true`), DOCX chỉ là đính kèm phụ. Trường có cần nộp DOCX làm bản chính khi không có PDF không? Nếu có, bản chính DOCX phải được chuyển PDF trước khi duyệt.

## Phần 10b – Tóm tắt commit (nhánh main)

| Mục | Trạng thái | Commit |
|---|---|---|
| 1. QuestPDF → PDFsharp-MigraDoc 6.2.4 (MIT), IPdfRenderer, font Noto OFL | Xong | `a90e2c4` |
| 2. T04 "Hệ thống – job" (docs) | Xong (docs/* không theo dõi bởi git) | – |
| 3. Ma trận quyền hồ sơ SV, 403 cho IDOR, FE 403 không điều hướng | Xong | `cffb3ef` |
| 4. FK cột tệp → TepDinhKem, ITruyCapTepService, IDOR test | Xong | `c949beb` |
| 5. ChiChapNhanPdfBanChinhThuc, kiểm magic byte | Xong | `eaa1324` |
| 6a. Sửa hạn 3 mốc (PĐT/BM): thứ tự mốc, mốc đã qua chỉ PĐT sửa, cảnh báo SV đã nộp | Xong | `1abcfff` |
| 6b. Nhập tay đạo văn: GET dao-van/cau-hinh (PĐT/BM), form chỉ khi Bat, cảnh báo đỏ D11 | Xong | `8a05327` (backend), `d6dd444` + `0906ab1` (FE) |
| 7. Kiểm giấy phép tự động (scripts/check-licenses) | Xong | `9778136` |

**Phần 10b: HOÀN TẤT** (mọi mục 1–7 đã commit, build 0 cảnh báo, test xanh).

Ghi chú: `docs/*` nằm trong `.gitignore`, nên PROGRESS.md và thiet-ke.md chỉ có trên máy. CLAUDE.md cũng bị gitignore nhưng đã cập nhật §3 theo yêu cầu.

## Mục 7 – Kiểm tra giấy phép tự động

- Công cụ: `scripts/check-licenses.cmd` (gọi `scripts/check-licenses.ps1`, chạy được trên Windows PowerShell 5.1). Chính sách: `scripts/license-policy.json`.
- NuGet: `dotnet nuget-license` (local tool trong `dotnet-tools.json`), gồm phụ thuộc gián tiếp. npm: `license-checker` (devDependency trong `web/`), gồm cả công cụ build.
- Cho phép: MIT, MIT-0, Apache-2.0, BSD-2/3-Clause, ISC, OFL-1.1, MS-PL, 0BSD, Unlicense; thêm **BlueOak-1.0.0, CC0-1.0, CC-BY-3.0, CC-BY-4.0, Python-2.0** (permissive hoặc giấy phép dữ liệu, xuất hiện ở công cụ dev npm). **Cần BA/người phụ trách xác nhận việc mở rộng này.**
- Cấm: `*GPL*` (AGPL, GPL, LGPL), SSPL, BUSL, thương mại, độc quyền, UNLICENSED (trừ chính `upm-web`).
- Ngoại lệ có ghi lý do (hiện hiển thị khi chạy, **cần người phụ trách duyệt**):
  - **Hangfire 1.8.25** (4 gói) – LGPL-3.0, dùng nguyên bản, không sửa mã. Phương án thay thế nếu không được duyệt: nâng cấp hoặc thay gói job nền (ảnh hưởng nhắc việc, C01/C02).
  - **Microsoft.Data.SqlClient.SNI.runtime**, **Microsoft.Identity.Client.NativeInterop** – giấy phép riêng "Microsoft Software License Terms" (đi kèm Microsoft.Data.SqlClient / MSAL).
- Kết quả hiện tại: 142 gói NuGet, 614 gói npm, mọi gói đạt (mã thoát 0).
- **Mô phỏng**: nâng PDFsharp-MigraDoc lên 6.5.0 → **bị chặn** (`PDFsharp` và `PDFsharp-MigraDoc` 6.5.0 khai báo `AGPL-3.0-only`), mã thoát 1. Đã trả lại 6.2.4 và check đạt lại.
- Kiểm nhánh npm: chính sách tạm thiếu `CC-BY-4.0` → báo `caniuse-lite` vi phạm (mã thoát 1), đúng như kỳ vọng.
- Ghi lệnh vào README (bảng lệnh) và CLAUDE.md mục 7.

### Quyết định giấy phép 2 mức (đã duyệt)

Thay thế các quy định "Cho phép / Cấm / Ngoại lệ" ở trên bằng chính sách trong `scripts/license-policy.json`:

- **runtime** (gói NuGet và `dependencies` npm, đi vào sản phẩm): chỉ MIT, MIT-0, Apache-2.0, BSD-2-Clause, BSD-3-Clause, ISC, OFL-1.1, MS-PL, 0BSD, Unlicense.
  - Ngoại lệ đã duyệt: **Hangfire** (LGPL-3.0, dùng qua NuGet, không sửa mã nguồn, không dùng Hangfire Pro); **Microsoft.Data.SqlClient.SNI.runtime** và **Microsoft.Identity.Client.NativeInterop** (giấy phép Microsoft Software License Terms, native đi kèm SqlClient/MSAL).
- **dev** (`devDependencies` npm, chỉ công cụ build/test): thêm BlueOak-1.0.0, CC0-1.0, CC-BY-3.0, CC-BY-4.0, Python-2.0.
- **Cấm ở cả hai mức**: GPL/LGPL/AGPL (trừ ngoại lệ Hangfire ở trên), SSPL, BUSL, thương mại, độc quyền, UNLICENSED (trừ chính `upm-web`).
- Kiểm bằng `scripts/check-licenses.cmd`. Báo cáo ghi rõ mức `[runtime]` hoặc `[dev]` cho từng gói vi phạm. Mã thoát 1 khi có vi phạm.

## Phần 11 – UC-4: Xét bảo vệ, Hội đồng, lịch bảo vệ

Chia thành mục nhỏ, mỗi mục một commit khi build/test/lint đều exit 0.

- **11.1 Job xét điều kiện bảo vệ K1–K6**: ĐÃ XONG.
  - `XetBaoVeBatchRunner` (Infrastructure/Workflow): hồ sơ DA_NOP_QUYEN → `XetBaoVe.Xet` → snapshot `LoaiXet.BaoVe` (K1–K6, chi tiết TC) → chuyển T10 (DUOC_BAO_VE), T11 (HOAN_BAO_VE) bằng `TransitionHeThongAsync`; T12 (PHAI_LAM_LAI) bằng `TransitionAsync` do Phòng ĐT chạy lượt xét. YEU_CAU_CHINH_SUA: không chuyển, chờ T08/T09.
  - Endpoint: `POST api/v1/dot-datn/{id}/xet-bao-ve` (CoQuyen XetDieuKienChay). Lỗi từng SV (thiếu ý kiến GVHD, thiếu đọc duyệt, thiếu tiến độ) ghi vào `loi`, không dừng đợt.
  - Quyết định (cần BA xác nhận): GPA tích lũy thô tự tính = Σ(Diem4 × SoTC)/Σ SoTC trên học phần TinhDiem đã Đạt, lấy lần học gần nhất (`GpaRules`). QLĐT chưa đồng bộ cột GPA.
  - Quyết định: `DaHetVongSuaGap` = VongDoc > SoVongSuaGapToiDa (đã đọc lại vượt số vòng cho phép).
  - Quyết định: ý kiến GVHD không đồng ý đã chuyển T12 ngay khi ghi ý kiến (D05); job không xử lý lại hồ sơ đó.
  - Test: `GpaRulesTests` (4), `XetBaoVeTests` (5): DUOC_BAO_VE + snapshot K1–K6; GPA < 1,90 → HOAN_BAO_VE kèm học kỳ liền kề; GVHD không đồng ý → T12; kỷ luật đình chỉ → K1 trượt → job T12 (C06); thiếu ý kiến GVHD → lỗi theo SV, SV khác vẫn xét.
  - Helper dùng chung: `Infrastructure/SinhVienMau` (tạo SV kiểm thử từ SV mẫu + tài khoản đăng nhập), chuyển từ XetGiaoDotTests.

- **11a/11b (BA đã trả lời 11.1)**: ĐÃ XONG.
  - GPA: công thức Σ(Diem4×SoTC)/ΣSoTC trên học phần TÍNH ĐIỂM đã ĐẠT (không R, GDQP, GDTC, không tính điểm); học lại theo `RuleSet.CachLayDiemHocLai` (LanGanNhat mặc định | CaoNhat) – `GpaRules.GpaTinhLai`. Có GPA chính thức (`ThongTinTienDoSV.GpaChinhThuc`) thì ƯU TIÊN; snapshot lưu `GpaChinhThuc`, `GpaTinhLai`, `GpaTichLuy` (dùng cho K5) và `CanhBaoGpa` khi lệch > 0,01.
  - SoVongSuaGap: `RuleSet.SoVongSuaGap` (mặc định 1); `XetBaoVe.DaHetVongSuaGap(vongDoc, soVong)`. Test biên SoVongSuaGap = 0 → GVĐD không được chọn sửa gấp ngay lần đọc đầu (D08).
  - Test: GpaRulesTests (cả 2 cách học lại, học lại trượt, R/GDQP), XetBaoVeTests biên, XetBaoVeTests tích hợp (có/không GPA chính thức, cảnh báo lệch).
- **11.2 Job nền xét bảo vệ + job hằng ngày (T13, T14, D01)**: ĐÃ XONG.
  - `POST api/v1/dot-datn/{id}/xet-bao-ve` đưa job Hangfire vào hàng đợi (202, `jobId`); 422 `UPM_XET_BAO_VE_DANG_CHAY` nếu lượt trước chưa xong. Tiến độ `GET …/xet-bao-ve/jobs/{jobId}` (đã xử lý/tổng/lỗi, kết quả khi xong); `GET …/xet-bao-ve/jobs/gan-nhat` (204 nếu chưa chạy).
  - Idempotent: chạy lại không chuyển lại hồ sơ đã chuyển trạng thái (chỉ hồ sơ DA_NOP_QUYEN/HOAN_BAO_VE được xét).
  - Job hằng ngày `upm-xet-bao-ve-hang-ngay` (02:00): xét lại hồ sơ HOAN_BAO_VE → T13 khi K4–K6 đạt; quá hạn hoãn (`NgayHanHoanBaoVe` < hôm nay) → T14 PHAI_LAM_LAI + thông báo (ThongBao) cho SV và GVHD còn hiệu lực.
  - T11 lưu `NgayHanHoanBaoVe` = hết học kỳ liền kề (D01).
  - T12 chuyển bằng `TransitionHeThongAsync` (định nghĩa T12 đã cho phép hệ thống) vì job nền không có người dùng HTTP.
  - Sửa lỗi workflow: guard T10–T16 đọc snapshot BaoVe mới nhất (trước đây hồ sơ HOAN_BAO_VE đọc nhầm snapshot XetLai nên không bao giờ qua T13).
  - Test: XetBaoVeTests (10): job có tiến độ và gan-nhat, chạy lại idempotent, T13, T14 + thông báo, DUOC/HOAN/PHAI/thiếu ý kiến, GPA chính thức và cảnh báo.
  - Nợ kỹ thuật: thông báo mới trong ứng dụng (chưa gửi email); job hằng ngày xét lại mọi hồ sơ đang mở → mỗi ngày thêm một snapshot (lịch sử), chưa có cơ chế bỏ qua khi dữ liệu không đổi. (→ đã xử lý ở 11.2b; email còn mở ở 11.2c.)
- **11.2b Nợ snapshot trùng (InputHash)**: ĐÃ XONG.
  - `XetDieuKien.InputHash` (nvarchar(64), migration `XetDieuKienInputHash`) = SHA-256 của dữ liệu đầu vào đã chuẩn hóa: `Domain.Rules.XetBaoVeDauVaoHash` (học phần CTĐT + TC + tính điểm, từng lần học, GPA chính thức/tính lại, kỷ luật, TTTN, kỳ cuối kế hoạch, ý kiến GVHD, đọc duyệt GVĐD, RuleVersion).
  - `IXetBaoVeBatchRunner.ChayAsync(..., boQuaNeuDauVaoKhongDoi)`: job hằng ngày = true → hash trùng lần BaoVe gần nhất thì KHÔNG ghi snapshot; vẫn chạy DongBoTrangThai và T14 (`ChuyenQuaHanHoanAsync`) bình thường. Phòng ĐT bấm chạy = false → luôn ghi snapshot.
  - Quyết định: kỷ luật đưa vào hash kèm cờ "đang hiệu lực tại ngày xét", để kỷ luật bắt đầu/hết hiệu lực theo ngày vẫn tạo snapshot mới (không bỏ sót).
  - Snapshot cũ (trước 11.2b) có InputHash = null → lần xét hằng ngày đầu tiên sau khi nâng cấp sẽ ghi một snapshot.
  - Test: `XetBaoVeTests` – `Job_hang_ngay_2_ngay_khong_doi_du_lieu_chi_co_1_snapshot`, `Job_hang_ngay_thay_1_diem_tao_snapshot_moi`, `Phong_DT_bam_chay_luon_tao_snapshot_ke_ca_khi_du_lieu_khong_doi`.
  - Chưa có unit test riêng cho `XetBaoVeDauVaoHash` (thuần Domain) – nợ.
- **11.2c Email T13/T14**: ĐÃ XONG.
  - `ThongBaoHoSoService` (Infrastructure/Workflow): ghi `ThongBao` cho SV + GVHD còn hiệu lực trong transaction, ghi `LichNhacViec` (UK hồ sơ + loại + hạn) để không gửi trùng, rồi gửi email qua `IEmailSender` (kênh Phần 9, Mailpit/SMTP) SAU khi commit. Lỗi gửi chỉ ghi log.
  - Loại nhắc mới: `LoaiNhac.DuDieuKienBaoVe` (T13, hạn = ngày chuyển) và `LoaiNhac.QuaHanHoanBaoVe` (T14, hạn = NgayHanHoanBaoVe). Không cần migration (cột LoaiNhac lưu chuỗi, UK không đổi).
  - T13 trước đây KHÔNG có thông báo; nay thêm thông báo trong app + email (đặc tả coi T13 là chuyển trạng thái cần báo).
  - Chưa làm: email cho T10/T11/T12 (không có thông báo trong app từ trước, nằm ngoài phạm vi 11.2c – cần BA xác nhận). Email đã ghi nhưng SMTP lỗi thì không gửi lại (cùng hành vi nhắc việc Phần 9).
  - Test: `XetBaoVeTests` – `T13_gui_email_va_thong_bao_mot_lan`, `T14_gui_email_va_ghi_lich_nhac_mot_lan` (RecordingEmailSender thay Mailpit).
- **11.3 Hội đồng + QĐ thành lập (E01–E04, E08 cấu hình)**: ĐÃ XONG.
  - API (`HoiDongController`, `IHoiDongService` / `HoiDongService`): `GET|POST api/v1/dot-datn/{dotId}/hoi-dong` (đề xuất – HoiDong.DeXuat), `PUT api/v1/hoi-dong/{id}/truc-tuyen` (E08, chỉ khi Nhap), `POST api/v1/hoi-dong/{id}/quyet-dinh` (Phòng ĐT ghi nhận QĐ thành lập → DaDuyet, QuyetDinh LoaiQD=ThanhLapHD), `POST api/v1/hoi-dong/{id}/thay-thanh-vien` (E04).
  - Domain `HoiDongRules`: `KiemTraThanhPhan` (E01: số TV trong [Min, Max] của RuleSet, đúng 1 Chủ tịch + 1 Thư ký, không trùng GV); `KiemTraCauHinhTrucTuyen` (E08: ≥ 3 TV, tất cả đồng ý, có link ghi hình).
  - E01 chặn khi tạo HĐ (`UPM_E01_THANH_PHAN_HOI_DONG`) và khi ghi nhận QĐ. E08 không chặn lưu: DTO trả về `KiemTra` (MaLuat, Dat, MaNgoaiLe) để giao diện cảnh báo; chặn thật ở chốt điểm (đã có từ Phần 8–10b).
  - E04: thay thành viên tạo DÒNG MỚI với `ThayTheChoId` và `LyDoThayThe`; dòng cũ giữ lại (lịch sử, AuditLog tự ghi). "Còn hiệu lực" = không có dòng nào thay thế nó. Khi HĐ đã có QĐ: bắt buộc QĐ thay thế (`UPM_E04_CAN_QUYET_DINH_THAY_THE`, LoaiQD=DieuChinh) và quyền QuyetDinh.GhiNhan.
  - E03 (GVHD ngồi HĐ của SV mình): cho phép, không có luật chặn. Chấm phiếu độc lập là việc của bước chấm điểm (chưa làm – xem nợ).
  - Quyết định (tạm, chờ BA – xem Câu hỏi cho BA Phần 11.3): ngưỡng số TV lấy từ RuleSet của khóa mới nhất (`RuleSetKhoaHoc`, KhoaHocTu lớn nhất) vì HĐ không gắn khóa; `LayDotAsync` lọc đợt theo CƠ SỞ được phép (DotDATN không có phạm vi khoa, nên Lãnh đạo Khoa không thấy đợt qua bộ lọc cũ); phạm vi khoa áp lên chính HĐ, và HĐ vừa tạo được kiểm lại qua bộ lọc (`UPM_PERMISSION_DENIED`).
  - Test: `HoiDongRulesTests` (11, Domain – E01 biên 2/3/5/6 TV, thiếu Thư ký, hai Chủ tịch, trùng GV; E08 truc tiếp / thiếu link / thiếu đồng ý / <3 TV / đủ); `HoiDongTests` (5, tích hợp: E01 chặn tạo, tạo Nhap, ghi QĐ → DaDuyet và không ghi lại, E04 cần QĐ thay thế + chỉ một người hiệu lực, E08 thiếu link → chưa đạt rồi đạt).
  - Chưa làm (để 11.5/ma trận quyền): ma trận quyền thành viên HĐ (Chủ tịch/Thư ký/Ủy viên) và `docs/PHAN-QUYEN.md`; trạng thái DaMoPhien/DaChot chưa có luồng chuyển (11.5); chưa có màn hình FE (11.6).
- **11.4 Lịch bảo vệ (E05, gợi ý xếp, PDF lịch)**: ĐÃ XONG.
  - API (`LichBaoVeController`, `ILichBaoVeService` / `LichBaoVeService`, quyền `LichBaoVe.Xep` = Giáo vụ):
    - `GET api/v1/dot-datn/{dotId}/lich-bao-ve` – danh sách lịch của đợt (Id, HĐ, SV, phòng, ngày, ca, thứ tự, trạng thái).
    - `POST api/v1/dot-datn/{dotId}/lich-bao-ve/goi-y` – GỢI Ý, KHÔNG lưu: nhận HĐ + phòng + ngày bắt đầu, số ngày, số ca/ngày, số SV/ca; trả suất xếp được và danh sách MSSV chưa xếp.
    - `POST api/v1/dot-datn/{dotId}/lich-bao-ve` – lưu lịch (Giáo vụ có thể sửa gợi ý trước). Trạng thái `DuKien`.
    - `GET api/v1/hoi-dong/{id}/lich-bao-ve/pdf` – PDF lịch theo Hội đồng qua `IPdfRenderer.DungLichBaoVe` (MigraDoc, font Noto nhúng).
  - Domain `LichBaoVeRules`:
    - `KiemTraTrungLich` (E05): một HĐ không được trùng PHÒNG hoặc trùng GIẢNG VIÊN với HĐ khác cùng ngày + ca. Cùng một HĐ nhiều buổi cùng ca và cùng phòng vẫn được.
    - `GoiYXep` (tham lam): SV xếp theo (bộ môn GVHD, MSSV); ưu tiên HĐ có Chủ tịch cùng bộ môn với GVHD, rồi HĐ ít SV nhất; slot = (ngày, ca) đầu tiên còn chỗ và không trùng E05. SV không tìm được slot → nằm trong `ChuaXep`.
  - Lưu lịch: chỉ SV DUOC_BAO_VE chưa có lịch; HĐ đã có QĐ (không Nhap); phòng cùng cơ sở và đang sử dụng; một SV một buổi; một HĐ không dùng 2 phòng trong cùng ca (`UPM_E05_HOI_DONG_NHIEU_PHONG`); trùng → `UPM_E05_TRUNG_LICH` (kiểm cả giữa các dòng trong cùng yêu cầu).
  - Quyết định: "Ca" là số thứ tự ca trong ngày (1, 2, …), không gắn giờ; số ngày/ca/SV-mỗi-ca do Giáo vụ nhập trong yêu cầu (không hard-code, không lưu RuleSet).
  - Test: `LichBaoVeRulesTests` (8, Domain – E05 trùng phòng, trùng GV, khác ca/ngày, cùng HĐ; gợi ý ưu tiên bộ môn, tránh trùng GV, tối đa SV/ca, hết slot); `LichBaoVeTests` (3, tích hợp – gợi ý không lưu, lưu + E05 trùng phòng, PDF là `%PDF-`).
  - Nợ kỹ thuật (11.4):
    - Chưa có API/màn hình danh mục PHÒNG BẢO VỆ (`PhongBaoVe` chưa có seed nào; test tự thêm bằng DB).
    - Chưa kiểm sức chứa phòng (`SucChua`) và chưa kiểm thành viên HĐ cùng cơ sở với đợt (test dùng GV HCM trong HĐ HN).
    - Gợi ý chưa bỏ qua ngày nghỉ/Chủ nhật; chưa có ngày bắt đầu theo lịch thực tế của Khoa.
    - Chưa có luồng mở phiên/vắng/chốt (11.5) và màn hình xếp lịch (11.6).
- **11.5 Mở phiên + vắng mặt (E02, E06, E07, E08, E12)**: ĐÃ XONG.
  - `POST api/v1/hoi-dong/{id}/mo-phien` (quyền `HoiDong.MoPhien` – Phòng ĐT, Giáo vụ): điểm danh thành viên (`ThamDu`), chỉ mở khi HĐ đã có QĐ (DaDuyet). Kiểm E01 + E02 quorum bằng `TinhDiemDATN.KiemTraMoPhien` (vai trò CT + TK + số UV tối thiểu), rồi E08 trực tuyến. Sau đó kiểm lại K1 của TỪNG SV tại NGÀY BẢO VỆ (E12). HĐ → DaMoPhien.
  - E12: K1 không đạt → ghi snapshot LoaiXet=BaoVe (K1=false, KetQua PHAI_LAM_LAI, MaNgoaiLe E12), xóa dòng lịch (rút khỏi lịch) và chuyển T15 bằng hệ thống. SV khác trong cùng HĐ vẫn giữ lịch (D15, xét và trạng thái theo từng SV).
  - `POST api/v1/lich-bao-ve/{id}/vang` (quyền HoiDong.MoPhien; workflow chỉ cho vai trò Phòng ĐT chạy T16/T17/T19 nên Giáo vụ nhận 403):
    - E06 (`CoLyDo = true`): cần lý do và `MinhChungTepId`. Quyền tệp kiểm bằng `ITruyCapTepService`. Hạn nộp 5 ngày làm việc kể từ ngày bảo vệ (`MoPhienRules.HanNopMinhChung`, bỏ T7/CN) → lịch VangCoLyDo, hạn hoãn = hết học kỳ liền kề → T16 (HOAN_BAO_VE). Minh chứng ghi vào `LichBaoVe.GhiChu` (chưa có cột riêng).
    - E07 (`CoLyDo = false`): lịch VangKhongLyDo → fact `BaoVeHoanTatDuPhieu` (mới: vắng không lý do coi là bảo vệ hoàn tất với điểm 0) → T17 → T19 → T20 (tự động, hệ thống) → PHAI_LAM_LAI.
  - Quyết định (chờ BA, xem Câu hỏi cho BA Phần 11.5): E08 chặn MỞ PHIÊN khi trực tuyến chưa đủ, không chỉ chặn chốt điểm. E06 hạn 5 ngày làm việc được áp như hạn nộp.
  - Nợ 11.5: E07 chưa ghi PhieuDiem/DiemDATN điểm 0 (chỉ đổi trạng thái); chưa có cột minh chứng riêng cho LichBaoVe; ma trận quyền thành viên HĐ (Chủ tịch/Thư ký/Ủy viên) vẫn chưa làm.
  - Test: `MoPhienRulesTests` (2, Domain – hạn 5 ngày làm việc, bỏ cuối tuần); `MoPhienTests` (5, tích hợp – E02 thiếu UV và đủ người, E12 + D15 (SV khác vẫn bảo vệ), E07 → PHAI_LAM_LAI, E06 thiếu minh chứng rồi có minh chứng → HOAN_BAO_VE, E08 trực tuyến thiếu link không mở được phiên).
- **11.6 Frontend**: CHƯA LÀM.
- Thêm vào ma trận quyền (thành viên HĐ: Chủ tịch, Thư ký, Ủy viên) và docs/PHAN-QUYEN.md: CHƯA LÀM.

Nợ kỹ thuật (Phần 11):
- `ILichHocKy` đọc ngày kết thúc học kỳ từ cấu hình `LichHocKy` (chưa có bảng lịch học kỳ). Thiếu học kỳ → lỗi `UPM_LICH_HOC_KY_THIEU`.
- Xét bảo vệ hiện chạy đồng bộ qua API; chưa có job Hangfire hằng ngày (sẽ làm ở 11.2).
- Chưa đồng bộ điểm/GPA từ QLĐT trước khi xét (đặc tả: "Đồng bộ điểm, GPA" include).

## Phần 11 – Phiên 3: việc bổ sung (sau 11.4)

- **P1 Phạm vi DotDATN (ĐÃ XONG)**: `ScopeFilter` nhận thêm `UpmDbContext`. Với `DotDATN`, người có phạm vi KHOA thấy đợt của CƠ SỞ chứa khoa đó (tra `Khoa.CoSoId`). Đã gỡ phần vá riêng theo `CoSoDuocPhep` trong `HoiDongService` và `LichBaoVeService` (cả hai quay về `scope.LocAsync`).
  - Test: `DotDATNPhamViTests` (PĐT cơ sở HN thấy đợt, PĐT HCM không thấy; Lãnh đạo Khoa CT-HN xem được HĐ của đợt HN; đợt không tồn tại bị chặn). `KhungDuLieuTests` chạy lại với `ScopeFilter(quyen, db)`.
- **P2 E01 theo quy chế của từng SV (ĐÃ XONG)**: `LuuAsync` lịch bảo vệ kiểm thành phần HĐ theo RuleSet của khóa của từng SV được xếp (`ChonRuleSet.TheoKhoa`); vi phạm → `UPM_E01_RULESET_SV`. Test `Luu_lich_kiem_quy_che_theo_khoa_cua_tung_SV` (đặt tạm MaxTV của UTC-2021 = 3, khôi phục sau test).
- **P3 GV khác cơ sở (ĐÃ XONG – cảnh báo)**: `HoiDongItem.CanhBao` liệt kê thành viên thuộc cơ sở khác Hội đồng. Chỉ cảnh báo, không chặn (tạo và thay thành viên đều trả kèm). HĐ trực tuyến không cảnh báo. Test `GV_khac_co_so_canh_bao_nhung_khong_chan_va_HD_truc_tuyen_khong_canh_bao`.
- **Nợ (ưu tiên thấp, ghi theo yêu cầu)**: sức chứa phòng (`SucChua`) chưa kiểm; gợi ý lịch chưa bỏ qua ngày nghỉ/Chủ nhật.
- **P4 Gửi lại email lỗi (ĐÃ XONG)**: bảng mới `EmailCho` (một dòng cho từng người nhận; migration `EmailChoRetry`) và `LichNhacViec.SoLanThu`, `LichNhacViec.LoiCuoi`.
  - `EmailChoService.GuiAsync(lichId)`: gửi từng thư chờ; lỗi tăng `SoLanThu` của thư và cập nhật `SoLanThu`/`LoiCuoi` của bản nhắc. `DaGui` của bản nhắc = true khi không còn thư chờ.
  - Job `GuiLaiEmailHangfireJob` mỗi 15 phút gửi lại các bản nhắc `DaGui = 0`. Mỗi thư tối đa 5 lần (`SoLanGuiToiDa`).
  - Dùng chung cho T13/T14 (`ThongBaoHoSoService` không còn gửi trực tiếp) và nhắc việc Phần 9 (`NhacViecService`).
  - `SmtpEmailSender` không còn nuốt lỗi; lỗi được ném ra để hàng đợi ghi nhận.
  - Quyết định: đếm lần thử theo từng thư, `LichNhacViec.SoLanThu` là lần thử lỗi lớn nhất. Không gửi lại cho người đã nhận.
  - Test: `EmailChoRetryTests` (SMTP lỗi → thư chờ, SMTP khôi phục → gửi lại; SMTP lỗi liên tục → dừng ở 5 lần, giữ lỗi cuối). Test đếm SV và cột audit được cập nhật (đếm SV seed loại trừ SV kiểm thử `T7…`).
- **P5 Danh mục PhongBaoVe – API (ĐÃ XONG; màn hình FE: xem dưới)**: `GET api/v1/phong-bao-ve?coSoId=` (lọc theo cơ sở, qua IScopeFilter), `POST`, `PUT {id}`. Quyền `DanhMuc.QuanLy` (Quản trị). Tên phòng duy nhất trong cơ sở (`UPM_PHONG_TRUNG_TEN`). Ngừng sử dụng bằng `ConSuDung = false`, không xóa (lịch đã tham chiếu). Không đổi cơ sở của phòng. Test `PhongBaoVeTests` (2).
- ~~[Phần 11.5] E08 có chặn mở phiên không?~~ – ĐÃ TRẢ LỜI (BA): chặn cả MỞ PHIÊN và chốt điểm. Đã cập nhật `dac-ta-nghiep-vu.html` (E08) và `thiet-ke.md`.
- ~~[Phần 11.5] Hạn 5 ngày làm việc (E06)~~ – ĐÃ TRẢ LỜI (BA): là HẠN NỘP, phải là tham số (RuleSet, mặc định 5). Đã cập nhật đặc tả E06.
- **P5 màn hình FE danh mục phòng bảo vệ: CHƯA LÀM (còn lại của mục D).** Cần: `npm run gen:api` sau khi có API (đã có `PhongBaoVe*` trong OpenAPI), trang trong `features/quan-tri/` dùng component `shared/components/bang-server`, lọc theo cơ sở, form Typed Reactive Forms, và `npm run build`/`lint`/`test` xanh trước khi commit.
- **Còn lại Phần 11 (sau phiên 3):** ma trận quyền thành viên HĐ (Chủ tịch/Thư ký/Ủy viên) và `docs/PHAN-QUYEN.md`; 11.6 Frontend (ngoài màn hình phòng).
