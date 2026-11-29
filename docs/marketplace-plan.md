# Evently — kế hoạch chuyển sang nền tảng marketplace

Evently không còn là "một công ty bán vé" mà là **nền tảng**: mỗi nhà tổ chức (organization) tự
quản lý sự kiện, hạng vé, cửa soát vé và doanh thu của mình; Evently thu **phí nền tảng** theo %.

---

## 1. Ba ứng dụng, ba nghiệp vụ, không chồng lấn

| App | Ai dùng | Client OIDC | Cổng dev / Docker | Làm được gì |
|---|---|---|---|---|
| **Storefront** | Khách mua vé | `evently-public-client` | 5173 / 3000 | Khám phá, mua, ví vé, chuyển nhượng |
| **Studio** (thay Backstage) | Nhà tổ chức + nhân sự của họ | `evently-studio` | 5174 / 3001 | Tạo org, sự kiện, hạng vé, trang sự kiện, mã giảm giá, **soát vé**, doanh thu |
| **Console** | Nhân viên Evently | `evently-console` | 5175 / 3002 | Duyệt/khoá org, gói phí, đối soát, hỗ trợ khiếu nại |

Quy tắc tách biệt (thực thi ở **server**, UI chỉ phản ánh):

- Mỗi app có client OIDC riêng; API kiểm tra `azp`. Token Storefront **không** quản lý được sự kiện
  hay quét vé; token Studio **không** mua được vé; token Console chỉ dùng cho Console.
- Tài khoản **nhân viên Evently** (`platform-admin`) bị Keycloak từ chối ở Storefront và Studio, và chỉ
  đăng nhập được Console (bắt buộc MFA). Không còn chuyện "admin đi mua vé / quét vé".
- Một người làm nghề tổ chức sự kiện **vẫn có thể** mua vé show khác bằng cùng danh tính, nhưng việc
  mua chỉ diễn ra ở Storefront, việc tổ chức chỉ ở Studio — hai phiên, hai quyền, không lẫn.
- Soát vé nằm **trong Studio** (vai trò *Door staff*), chỉ cho sự kiện của org mình.

## 2. Đa tổ chức (multi-tenant)

- `Organization` (tên, slug, logo, trạng thái xác minh) + `Membership` (user, vai trò).
- Vai trò trong org và quyền tương ứng:

| Vai trò | Sự kiện & vé | Trang sự kiện | Mã giảm giá | Soát vé | Doanh thu | Thành viên |
|---|---|---|---|---|---|---|
| Owner | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ |
| Manager | ✔ | ✔ | ✔ | ✔ | xem | — |
| Finance | — | — | — | — | ✔ (hoàn tiền) | — |
| Door staff | — | — | — | ✔ | — | — |

- Mọi lệnh quản lý mang `ActorId`; một pipeline behavior kiểm tra vai trò của actor trong **org sở hữu
  sự kiện** → không thể sửa sự kiện của org khác kể cả khi đoán được ID.
- Tự phục vụ: ai đăng nhập Studio cũng tạo được org (mặc định *chưa xác minh*, giới hạn số vé bán
  cho tới khi Console duyệt — chống lừa đảo).

### Kiến trúc multi-tenant (đã chốt)

Marketplace + phía nhà tổ chức kiểu SaaS → **multi-tenant logic**: chung database, chung schema,
dữ liệu người bán mang `organization_id`; mỗi module có **một** điểm thực thi (pipeline behavior)
kiểm tra vai trò trong org; module Ticketing/Attendance giữ bản sao thành viên & sự kiện→org qua
integration event; test cô lập cho từng loại tài nguyên; sau đó bật **Row-Level Security** của
Postgres làm lớp chắn cuối. Không tách DB/schema/deploy theo từng org (chỉ cân nhắc cho khách doanh
nghiệp đặc thù).

## 3. Phí nền tảng

Mặc định (cấu hình được ở Console, áp dụng cho từng org theo năm dương lịch):

- **Miễn phí** cho tới khi tổng doanh thu bán vé của org đạt **ngưỡng** (mặc định 10.000 USD/năm).
- Vượt ngưỡng: **2% + 0,25 USD mỗi vé có trả tiền**, trần **5% giá vé**; vé miễn phí không tính phí.
- Phí do **nhà tổ chức chịu** (trừ vào tiền thanh toán), giá khách thấy = giá org đặt. (Tuỳ chọn
  "chuyển phí sang người mua" để giai đoạn sau.)
- Mỗi đơn đã thanh toán ghi một bút toán vào **sổ cái doanh thu** của org (gộp, phí, ròng); hoàn tiền
  ghi bút toán âm tương ứng (phí được hoàn theo tỷ lệ). Studio hiển thị doanh thu chi tiết theo sự
  kiện / hạng vé / ngày.

## 4. Trải nghiệm khách & tuỳ biến cho nhà tổ chức

- **Hạng vé giàu thông tin**: mô tả, khu vực (đứng/ngồi), danh sách quyền lợi & quà tặng có ảnh minh
  hoạ, giá gốc gạch ngang (đang giảm giá), giới hạn số vé mỗi đơn.
- **Địa điểm**: tên + địa chỉ + toạ độ; bản đồ OpenStreetMap trên trang sự kiện, nút chỉ đường mở
  Google Maps / Apple Maps / Waze; **sơ đồ địa điểm** của nhà tổ chức (ảnh) hiển thị cạnh hạng vé.
- **Trang sự kiện**: template có sẵn (Poster, Cinematic, Editorial, Split + bảng màu gợi ý) để làm
  nhanh, đồng thời mở toàn bộ tuỳ biến (font, màu kiểm tra tương phản, texture, tagline, hero ảnh/video,
  gallery ảnh + video YouTube/Vimeo/mp4).
- **Khám phá sự kiện** kiểu app chứ không phải bảng quản lý: các dải *Đang hot*, *Mới lên sàn*,
  *Cuối tuần này*, *Đang giảm giá*, *Theo thể loại*; tìm kiếm có cuộn vô hạn dùng **cursor
  pagination** (không offset — nhanh và không nhảy dữ liệu khi có sự kiện mới).

## 5. Chuyển nhượng vé an toàn

1. Chủ vé tạo yêu cầu chuyển cho **email** người nhận → bắt buộc **xác thực bước 2** (OTP/passkey),
   kể cả khi kẻ gian có mật khẩu cũng không chuyển được.
2. Vé chuyển sang trạng thái *đang chuyển*; **email báo cho chủ vé** kèm nút huỷ.
3. Người nhận phải **đăng nhập đúng email** và bấm nhận trong 48 giờ; hết hạn tự huỷ.
4. Khi nhận: mã QR **đổi mới**, mã cũ vô hiệu; email xác nhận cho cả hai bên.
5. Giới hạn: một yêu cầu đang chờ / vé; khoá chuyển nhượng trước giờ diễn (cấu hình theo sự kiện).

## 6. Tải lớn & soát vé quy mô lớn — giai đoạn 2 (bàn thêm)

- **Phòng chờ ảo** khi mở bán: xếp hàng bằng Redis, cho vào theo tốc độ hệ thống chịu được, hiển thị
  vị trí thực.
- **Số vé còn lại thời gian thực** (SSE) từ bộ đếm Redis đồng bộ với Postgres, không hiển thị sai.
- Scale ngang: API stateless, autoscale theo CPU + độ dài hàng đợi RabbitMQ (Kubernetes HPA/KEDA),
  cache catalog ở CDN, rate limit theo người dùng.
- **Soát vé offline-first**: QR chứa vé **ký số** (Ed25519) → máy quét tự kiểm tra chữ ký, không cần
  mạng cho từng lượt quét; tải trước danh sách vé của sự kiện, ghi lượt quét cục bộ và đồng bộ theo
  lô; nhiều cổng cùng lúc vẫn phát hiện quét trùng. Mục tiêu < 200 ms/lượt quét kể cả mạng yếu.
- **Chọn chỗ ngồi theo sơ đồ** (giữ ghế, chống đặt trùng) và vẽ khu vực đứng trên sơ đồ.
- Chi trả tự động qua **Stripe Connect** (KYC nhà tổ chức, tách phí nền tảng ngay khi thanh toán).

## 7. Cần bàn thêm

- **"AI đè tem"**: hiểu là gì cho đúng ý? Một vài hướng gợi ý:
  - *Tem kỷ niệm AI*: sau khi check-in, vé được "đóng tem" bằng một sticker do AI vẽ theo phong cách
    sự kiện → vé thành vật sưu tầm, chia sẻ lên mạng xã hội.
  - *Poster/hero AI cho nhà tổ chức*: tạo ảnh hero + bảng màu từ mô tả sự kiện.
  - *Thiết kế vé AI*: nhà tổ chức mô tả, AI sinh nền vé cho từng hạng.
- Ngưỡng miễn phí và mức % chính thức.
- Có cho phép org chưa xác minh bán vé có trả tiền không (hay chỉ vé miễn phí).

## 8. Thứ tự triển khai

**Giai đoạn 1 (làm ngay)**: đa tổ chức + phân quyền theo org → tách 3 app → hạng vé & địa điểm &
trang sự kiện tuỳ biến (template) → chuyển nhượng an toàn → phí nền tảng & sổ cái doanh thu → khám phá
sự kiện mới.

**Giai đoạn 2**: soát vé offline-first ký số, phòng chờ & số vé realtime, sơ đồ ghế, Stripe Connect.

**Giai đoạn 3**: tính năng AI (sau khi chốt ý).
