# FoodOrder — Hệ thống gọi món bằng mã QR cho nhà hàng

## 1. Tên dự án

**FoodOrder** — Ứng dụng web ASP.NET Core MVC quản lý gọi món và vận hành nhà hàng theo mô hình QR Menu.
Đồ án môn học: `K24CNT2-G01-DT11`.

## 2. Giới thiệu

FoodOrder số hóa quy trình phục vụ: khách quét QR tại bàn để đặt món (**không đăng nhập, không cài ứng dụng**); đơn đi xuống màn hình bếp, phục vụ xác nhận mang món, thu ngân thu tiền và chốt đơn; quản trị viên quản lý thực đơn, bàn & mã QR, nguyên liệu, nhân viên và doanh thu.

Ứng dụng dùng EF Core DB-first trên cơ sở dữ liệu SQL Server hiện có (không dùng migration), tận dụng stored procedure và view sẵn có.

## 3. Mục tiêu

- **Số hóa gọi món**: thay thực đơn giấy bằng mã QR riêng cho từng bàn và giỏ hàng trực tuyến.
- **Chính xác trạng thái**: mỗi món và mỗi đơn đi qua chuỗi trạng thái được kiểm soát chặt chẽ.
- **Điều phối bếp – phục vụ – thu ngân**: ba màn hình nghiệp vụ tách biệt, dùng chung dữ liệu.
- **Quản trị tập trung**: quản lý thực đơn, tồn kho, nhân viên và báo cáo doanh thu trên một giao diện.
- **An toàn dữ liệu**: phân quyền theo vai trò, chống CSRF, không tự ý thay đổi cấu trúc CSDL.

## 4. Công nghệ sử dụng

| Thành phần | Công nghệ / phiên bản |
|---|---|
| Nền tảng | ASP.NET Core MVC, mục tiêu `net8.0` |
| Giao diện | Razor Views, Bootstrap 5, JavaScript thuần, jQuery Validation |
| SPA vận hành | React 18 + Vite 5 (Dashboard, KDS), gọi Web API cùng ứng dụng |
| Realtime | SignalR 8 (`/hubs/orders`, cookie Identity) |
| ORM | EF Core 8 (DB-first, không migration), truy vấn view không khóa |
| Cơ sở dữ liệu | SQL Server, database `K24CNT2-G01-DT11`, stored procedure + view |
| Xác thực & phân quyền | ASP.NET Core Identity (Admin, Waiter, Kitchen, Cashier) |
| Thư viện | QRCoder 1.6.0 (mã QR), CsvHelper 33.1.0 (nhập CSV), ClosedXML 0.104.2 (Excel), MailKit 5.0.0 (SMTP), Swashbuckle 8.1.4 (Swagger) |
| Thanh toán online | VNPay Sandbox (tùy chọn, HMAC-SHA512 cho ReturnURL và IPN) |
| Kiểm thử | xUnit 2.9 (dự án `tests/FoodOrder.Tests`) |

## 5. Chức năng chính

### 5.1. Khách hàng (quét QR, không cần tài khoản)

- Xem thực đơn theo bàn: tìm kiếm, lọc danh mục, **lọc khoảng giá**, **sắp xếp** (tên / bán chạy / giá tăng / giá giảm), phân trang 12 món/trang, nhãn **Bán chạy**, giá khuyến mãi; chi tiết món (mô tả, thành phần, calo, độ cay, ảnh, tùy chọn bắt buộc, đánh giá gần nhất).
- **So sánh tối đa 3 món** cạnh nhau theo giá, thành phần và calo (tích chọn ngay trên thực đơn).
- Thêm vào giỏ: số lượng 1–50, chọn tùy chọn theo nhóm, ghi chú món tối đa 300 ký tự; sửa/xóa món, cảnh báo hết hàng/ngừng bán.
- Gửi đơn: thanh toán tiền mặt tại quầy hoặc VNPay (nếu đã cấu hình), email tùy chọn (nhận email xác nhận khi SMTP đã cấu hình); mỗi lần gửi tạo **một đơn riêng**, muốn gọi thêm thì tạo đơn mới.
- "Đơn của tôi": theo dõi trạng thái từng món/cả đơn; hủy món còn `Mới`; hủy đơn đang `Chờ thanh toán`.
- Đánh giá món đã gọi trong phiên (1–5 sao, nhận xét ≤ 500 ký tự), mỗi món một lần/phiên bàn.
- QR không hợp lệ hoặc bàn ngừng hoạt động: trả về trang **404 – Không tìm thấy bàn**.

### 5.2. Quản trị viên (Admin)

- **Tổng quan**: doanh thu, số đơn, đơn đang mở, mặt hàng sắp hết, biểu đồ doanh thu theo ngày, top món, giờ cao điểm, mức sử dụng bàn, cảnh báo tồn kho.
- **Danh mục & Sản phẩm**: thêm/sửa, bật/tắt, thứ tự, giá, khuyến mãi, tồn kho, nhiều ảnh, tùy chọn theo nhóm; chống ghi đè đồng thời bằng `RowVersion`.
- **Bàn ăn & QR**: thêm/sửa bàn, khu vực, trạng thái (Trống / Đang phục vụ / Tạm ngưng), tải ảnh QR PNG, in hàng loạt.
- **Nguyên liệu & CSV**: nhập thêm tồn kho (kiểm soát `RowVersion`), công thức món, cảnh báo sắp hết; nhập món từ CSV có xem trước, tối đa 2.000 dòng/lần.
- **Đơn hàng**: lọc trạng thái, tìm mã đơn/tên bàn, xem lịch sử, thanh toán; hủy đơn kèm lý do (chặn khi đơn đã thanh toán hoặc đã có món chế biến xong/phục vụ); **sửa ghi chú nội bộ**; **in phiếu bếp** và **in hóa đơn tạm** (trang in tối giản cho máy in nhiệt/A4); **xuất Excel** danh sách đơn theo bộ lọc.
- **Nhân viên**: tạo tài khoản, sửa họ tên/email/vai trò, khóa/mở khóa, đặt lại mật khẩu; chặn tự khóa và tự bỏ quyền Admin của chính mình.
- **Báo cáo doanh thu**: chọn khoảng ngày (mặc định 7 ngày, tối đa 366 ngày); **xuất Excel** 5 sheet (Tổng quan, Doanh thu theo ngày, Top món, Giờ cao điểm, Cảnh báo tồn kho).
- **SPA React** tại `/spa/`: Dashboard doanh thu có biểu đồ và bộ lọc ngày; tự cập nhật khi có thay đổi đơn qua SignalR.

### 5.3. Bếp (Kitchen)

- Hàng đợi món chưa chế biến, sắp xếp theo thời gian gọi.
- Chuyển trạng thái `Mới → Đang chế biến → Đã xong`.
- Hủy món (`Mới`/`Đang chế biến → Hủy`), tự hoàn tồn kho sản phẩm và nguyên liệu.
- Danh sách món đã xong chờ phục vụ; trang **tự cập nhật tức thời qua SignalR** (dự phòng: làm mới mỗi 30 giây).
- **KDS React** tại `/spa/?tab=kds`: hàng đợi bếp, nút Bắt đầu/Hoàn thành/Hủy cập nhật tại chỗ, nhận sự kiện realtime.

### 5.4. Phục vụ (Waiter)

- Sơ đồ bàn: trạng thái, số đơn đang mở, số tiền chưa thu, số món đã xong.
- **Gọi món hộ bàn** khi bàn không có mã QR hoặc khách không quét được: bấm **Gọi món** tại thẻ bàn, chọn món và gửi đơn như khách (thanh toán tiền mặt tại quầy).
- Đánh dấu món đã phục vụ (`Đã xong → Đã phục vụ`).
- Đóng bàn: chỉ thành công khi không còn đơn chưa hoàn tất/chưa thanh toán; đóng toàn bộ phiên bàn đang mở.

### 5.5. Thu ngân (Cashier)

- Tổng hợp trong ngày: tiền mặt đã thu, số hóa đơn tiền mặt, số đơn VNPay đang chờ.
- Danh sách hóa đơn tiền mặt chưa thu kèm chi tiết món; nút **Xác nhận đã thu tiền mặt**.
- Danh sách giao dịch `Cần hoàn` để hoàn tiền theo quy trình của nhà hàng.

## 6. Cấu trúc thư mục

```text
FoodOrder/
├── Areas/
│   ├── Admin/                 # Quản trị (Controller + View)
│   ├── Cashier/               # Màn hình thu ngân
│   ├── Kitchen/               # Màn hình bếp
│   └── Waiter/                # Màn hình phục vụ
├── Controllers/
│   ├── AccountController.cs   # Đăng nhập / đăng xuất / quên mật khẩu
│   ├── TableContextController.cs # Xác thực mã bàn + phiên bàn dùng chung
│   ├── MenuController.cs      # Thực đơn, chi tiết món, so sánh món
│   ├── CartController.cs      # Giỏ hàng (session)
│   ├── CheckoutController.cs  # Gửi đơn
│   ├── OrdersController.cs    # Đơn của khách, hủy món/đơn, VNPay return
│   ├── ReviewController.cs    # Đánh giá món
│   ├── HomeController.cs      # Trang giới thiệu / lỗi
│   └── Api/                   # Web API cho SPA: dashboard, kitchen, auth CSRF, VNPay IPN
├── Hubs/OrderHub.cs           # SignalR hub thông báo thay đổi đơn
├── Data/FoodOrderContext.cs   # DbContext (DB-first)
├── Helpers/                   # SqlProc, VnPayHash, MoneyHelper, SlugHelper, RowVersionHelper
├── Models/                    # Entity + hằng số trạng thái + quy tắc trạng thái
├── Services/                  # Nghiệp vụ: đơn hàng, thanh toán, bếp, báo cáo, email, Excel, realtime
├── ViewModels/                # DTO cho View (bind + validate)
├── Views/                     # Razor Views (khách + tài khoản + layout)
├── Frontend/                  # Mã nguồn React + Vite (build ra wwwroot/spa)
├── database/                  # Script mẫu 1.000 món (chạy thủ công, cần phê duyệt)
├── tests/FoodOrder.Tests/     # Kiểm thử xUnit
├── wwwroot/                   # CSS/JS/thư viện tĩnh/ảnh tải lên + SPA đã build
├── appsettings.json           # Chuỗi kết nối + cấu hình
├── Program.cs                 # DI, Identity, Session, SignalR, Swagger, routing
└── FoodOrder.csproj
```

## 7. Yêu cầu môi trường

| Thành phần | Yêu cầu |
|---|---|
| Hệ điều hành | Windows 10/11 hoặc Windows Server. |
| .NET SDK | .NET SDK 8.0 trở lên (mục tiêu `net8.0`). |
| SQL Server | SQL Server 2016+ / Express, database `K24CNT2-G01-DT11`. |
| Công cụ | `dotnet` CLI; SSMS hoặc `sqlcmd`. |
| Trình duyệt | Chrome / Edge / Firefox hiện đại. |
| Tùy chọn | Tài khoản VNPay Sandbox (TmnCode, HashSecret) nếu bật thanh toán online. |

## 8. Cài đặt

1. **Lấy mã nguồn** và mở thư mục dự án:

   ```bash
   cd D:\K24CNT2\K24CNT2-G01-DT11-DoAn2\FoodOrder
   ```

2. **Khôi phục gói và build**:

   ```bash
   dotnet restore
   dotnet build
   dotnet test tests/FoodOrder.Tests/FoodOrder.Tests.csproj
   ```

3. **(Tùy chọn) Build lại SPA React** khi sửa mã trong `Frontend/`:

   ```bash
   cd Frontend
   npm install
   npm run build   # kết quả ghi vào ../wwwroot/spa
   ```

4. **Chuẩn bị cơ sở dữ liệu** (một lần trên database mới):

   | Thứ tự | Tệp script | Nội dung |
   |---|---|---|
   | 1 | `E:\SQLbang1.sql` | Tạo bảng, view (`vw_KitchenQueue`, `vw_ReadyToServe`, `vw_RevenueByDay`, `vw_PeakHours`, `vw_TopProducts`, `vw_TableUsage`, `vw_LowStock`) và stored procedure (`sp_UpdateItemStatus`, `sp_RecalcOrderStatus`, `sp_ConfirmCashPayment`, `sp_ExpirePendingOrders`). |
   | 2 | `E:\SQLbang2.sql` | Vai trò, tài khoản nhân viên mẫu, dữ liệu thực đơn/bàn mẫu. |
   | 3 | `E:\SQLbang4.sql` | Bổ sung 4 bảng Identity còn thiếu (`AspNetUserClaims`, `AspNetRoleClaims`, `AspNetUserLogins`, `AspNetUserTokens`); chạy lại an toàn. |
   | 4 (tùy chọn) | `E:\SQLbang3.sql` | Kiểm tra đối chiếu dữ liệu, kết thúc bằng `ROLLBACK`. |

   > `SQLbang1.sql` tạo bảng không kèm điều kiện "nếu chưa tồn tại" — chỉ chạy trên database trống, **không chạy lại** nếu database đã có bảng.
   >
   > Nên tạo trước database bằng SSMS hoặc:
   >
   > ```sql
   > CREATE DATABASE [K24CNT2-G01-DT11] COLLATE Vietnamese_CI_AS;
   > ```

   > **Dữ liệu 1.000 món (tùy chọn)**: `database/seed_1000_products.sql` chèn 1.000 món mẫu để đo hiệu năng danh sách thực đơn. Script chỉ INSERT, bỏ qua nếu đã chạy, **không tự chạy** cùng ứng dụng — cần được phê duyệt trước khi thực thi trên database. Trên máy kiểm chứng, script đã được chạy (database hiện có 2.000 sản phẩm đang bán); kết quả đo ở mục 16.

5. **Cấu hình chuỗi kết nối** (mục 9) rồi chạy ứng dụng (mục 10).

## 9. Cấu hình SQL Server

Cập nhật `ConnectionStrings:Default` trong `appsettings.json` theo máy:

```json
{
  "ConnectionStrings": {
    "Default": "Server=<TÊN_MÁY>\\<TÊN_INSTANCE>; Database=K24CNT2-G01-DT11; Trusted_Connection=True; TrustServerCertificate=True"
  }
}
```

- `Trusted_Connection=True` dùng Windows Authentication; tài khoản chạy ứng dụng cần quyền truy cập database.
- Nếu dùng SQL Authentication, dùng biến môi trường hoặc User Secrets, **không** đưa mật khẩu thật lên kho mã nguồn.
- Ứng dụng không chạy migration và không tự tạo/sửa bảng.

### Cấu hình VNPay (tùy chọn)

```json
{
  "VnPay": {
    "TmnCode": "<mã website VNPay>",
    "HashSecret": "<chuỗi bí mật>",
    "BaseUrl": "https://sandbox.vnpayment.vn/paymentv2/vpcpay.html"
  }
}
```

Ưu tiên biến môi trường (`VnPay__TmnCode`, `VnPay__HashSecret`, `VnPay__BaseUrl`). Khi chưa cấu hình, hệ thống **tắt lựa chọn VNPay** và chỉ nhận tiền mặt.

- ReturnURL: `/Orders/VnPayReturn` (ràng buộc phiên bàn).
- IPN (server-to-server): `GET /api/payments/vnpay-ipn` — trả JSON `{"RspCode","Message"}` theo chuẩn VNPay; kiểm tra chữ ký, mã đơn, số tiền ×100, chống xác nhận lặp.

### Cấu hình SMTP (tùy chọn)

```json
{
  "Email": {
    "SmtpHost": "<smtp.example.com>",
    "SmtpPort": 587,
    "UseStartTls": true,
    "UserName": "<tài khoản SMTP>",
    "Password": "<mật khẩu ứng dụng>",
    "FromAddress": "<email gửi>",
    "FromName": "FoodOrder"
  }
}
```

- Thiếu `SmtpHost` hoặc `FromAddress` → email bị tắt an toàn (đặt món vẫn thành công, không gửi thư).
- Khi bật: gửi email xác nhận đơn (nếu khách nhập email) và email đặt lại mật khẩu (liên kết hết hạn theo token Identity).
- Không lưu mật khẩu SMTP thật trong kho mã nguồn; dùng biến môi trường (`Email__Password`) hoặc User Secrets.

## 10. Chạy chương trình

```bash
dotnet run --launch-profile http
```

Ứng dụng lắng nghe tại `http://localhost:5155` (profile `https` thêm `https://localhost:7050`), hoặc chỉ định cổng trực tiếp:

```bash
dotnet run --urls "http://localhost:5155"
```

Development hiển thị lỗi chi tiết; Production dùng `/Home/Error` và HSTS.

- Swagger UI (chỉ Development): `http://localhost:5155/swagger`.
- SPA React: `http://localhost:5155/spa/` (Dashboard — Admin) và `http://localhost:5155/spa/?tab=kds` (KDS — Admin/Bếp/Phục vụ). SPA dùng chung cookie đăng nhập và header chống CSRF `X-CSRF-TOKEN`.

## 11. Hướng dẫn sử dụng

### 11.1. Khách hàng

1. Quét QR tại bàn (hoặc mở `http://<host>/Menu?table=<MãBàn>`); lọc/sắp xếp thực đơn, tích **So sánh** tối đa 3 món; chọn món → tùy chọn/số lượng/ghi chú → **Thêm vào giỏ**.
2. Mở **Giỏ hàng** → kiểm tra → **Tiến hành đặt món**; chọn phương thức thanh toán, nhập email nếu cần → **Gửi đơn**.
3. Theo dõi tại **Đơn của tôi**: trạng thái món, hủy món còn `Mới`, đánh giá món đã dùng.
4. Thanh toán tại quầy (tiền mặt) hoặc VNPay nếu được bật.

### 11.2. Quản trị viên

1. Đăng nhập, hệ thống chuyển đến `/Admin`; tạo **Danh mục**, **Sản phẩm** (ảnh, tùy chọn, giá, tồn kho), **Bàn ăn** kèm mã QR.
2. Khai báo **Nguyên liệu** và công thức món; quản lý **Nhân viên** (tạo tài khoản, vai trò, khóa/mở khóa, đặt lại mật khẩu).
3. Theo dõi **Đơn hàng**: sửa ghi chú nội bộ, in phiếu bếp/hóa đơn tạm, xuất Excel; xem **Báo cáo doanh thu** và xuất Excel; mở **Dashboard SPA** trong menu tài khoản.

### 11.3. Bếp

1. Đăng nhập → tự chuyển tới `/Kitchen/Queue`; bấm **Bắt đầu** khi nhận món, **Đã xong** khi hoàn tất. Trang nhận cập nhật tức thời qua SignalR (dự phòng tự làm mới 30 giây).
2. Hết nguyên liệu: bấm **Hủy** — hệ thống hoàn tồn kho.
3. Có thể dùng **KDS SPA** (`/spa/?tab=kds`) với các nút cập nhật trạng thái tại chỗ.

### 11.4. Phục vụ

1. Đăng nhập → `/Waiter`; bàn không có QR/khách không quét được: bấm **Gọi món** tại thẻ bàn, chọn món rồi **Gửi đơn** (tiền mặt tại quầy).
2. Theo dõi món đã xong và bấm **Phục vụ** khi mang món tới bàn.
3. Khách dùng xong và đã thanh toán → **Đóng bàn**.

### 11.5. Thu ngân

1. Đăng nhập → `/Cashier`; mở hóa đơn tiền mặt chưa thu, đối chiếu món và số tiền.
2. Bấm **Xác nhận đã thu tiền mặt** — đơn chuyển `Hoàn tất` / `Đã thanh toán`.
3. Theo dõi danh sách `Cần hoàn` để hoàn tiền thủ công.

## 12. Tài khoản và phân quyền

| Vai trò | Tên đăng nhập (dữ liệu mẫu) | Trang mặc định | Quyền chính |
|---|---|---|---|
| Admin | `admin` | `/Admin` | Toàn quyền quản trị, báo cáo, nhân viên. |
| Waiter | `waiter01` | `/Waiter` | Sơ đồ bàn, gọi món hộ, phục vụ, đóng bàn. |
| Kitchen | `kitchen01` | `/Kitchen/Queue` | Hàng đợi bếp, cập nhật trạng thái món. |
| Cashier | `cashier01` | `/Cashier` | Thu tiền mặt, theo dõi VNPay, giao dịch cần hoàn. |

- Mật khẩu tài khoản mẫu nằm trong `E:\SQLbang2.sql`; README không ghi mật khẩu. Đổi mật khẩu ngay sau khi triển khai bằng **Nhân viên → Đặt lại mật khẩu**.
- Khách không cần tài khoản; quyền truy cập xác định bằng mã bàn hợp lệ và phiên bàn (`fo_session`, 4 giờ).
- Đăng nhập: mật khẩu tối thiểu 6 ký tự; khóa 5 phút sau 5 lần sai; cookie 8 giờ tự gia hạn; tài khoản bị khóa bị đăng xuất ở lần kiểm tra kế tiếp.

## 13. Luồng đặt món bằng QR

```text
Admin tạo bàn → in QR (URL: {host}/Menu?table={MãBàn})
        │
Khách quét QR ──► ResolveAsync
        │           ├─ Bàn không tồn tại/ngừng hoạt động/tạm ngưng → 404
        │           └─ Hợp lệ → tạo hoặc tái sử dụng phiên bàn (fo_session)
        ▼
Xem thực đơn → Chi tiết món (tùy chọn, 1–50, ghi chú ≤ 300 ký tự)
        ▼
Giỏ hàng (session) ──► Checkout
        ▼
Gửi đơn (tiền mặt/VNPay) ──► Tạo đơn mới + chi tiết, trừ tồn kho
        ▼
"Đơn của tôi" (chỉ đơn thuộc phiên bàn hiện tại)
```

- Mỗi lần gửi là một đơn độc lập; món đã gửi không sửa được, chỉ hủy theo quy tắc.
- QR mã hóa host đang truy cập — khi triển khai phải tạo QR từ tên miền công khai, không dùng `localhost`.
- Giỏ hàng lưu trong Session (mất sau 30 phút không hoạt động); mọi truy vấn đơn đều ràng buộc `TableSessionId`.

## 14. Luồng xử lý đơn hàng

### 14.1. Trạng thái món

| Từ | Sang | Ai thực hiện | Điều kiện |
|---|---|---|---|
| Mới | Đang chế biến | Bếp | — |
| Mới | Hủy | Khách / nhân viên | Đơn chưa thanh toán |
| Đang chế biến | Đã xong | Bếp | — |
| Đang chế biến | Hủy | Nhân viên (bếp/admin) | Kèm lý do; hoàn tồn kho |
| Đã xong | Đã phục vụ | Phục vụ | — |
| Đã phục vụ | — | — | Không thể hủy/đổi ngược |

Mọi thay đổi đi qua `dbo.sp_UpdateItemStatus`, ghi lịch sử `OrderStatusHistory` và tính lại trạng thái đơn bằng `dbo.sp_RecalcOrderStatus`.

### 14.2. Trạng thái đơn

| Trạng thái | Ý nghĩa |
|---|---|
| Chờ thanh toán | Đơn VNPay chưa thanh toán; tự hủy sau 15 phút. |
| Mới | Đơn tiền mặt vừa gửi, chưa có món nào được bếp nhận. |
| Đang chế biến | Có ít nhất một món đang chế biến. |
| Đã phục vụ | Toàn bộ món còn hiệu lực đã được phục vụ. |
| Hoàn tất | Đã thanh toán và phục vụ xong. |
| Hủy | Đơn bị hủy; tổng tiền về 0, tồn kho được hoàn. |

### 14.3. Quy tắc hủy

- Khách chỉ hủy món `Mới` và đơn đang `Chờ thanh toán`.
- Nhân viên hủy món `Mới`/`Đang chế biến` kèm lý do (tối đa 300 ký tự).
- Không hủy món `Đã xong`/`Đã phục vụ`; đơn đã thanh toán không hủy được — thu ngân xử lý hoàn tiền.
- Hủy món/đơn tự động hoàn tồn kho sản phẩm và nguyên liệu theo công thức.

## 15. Luồng thanh toán

### 15.1. Tiền mặt tại quầy

```text
Khách gửi đơn (Tiền mặt) → Bếp → Phục vụ → Khách dùng xong
        ▼
Thu ngân mở hóa đơn → "Xác nhận đã thu tiền mặt"
        ▼
sp_ConfirmCashPayment: ghi Payment (Thành công) + Đơn → Hoàn tất / Đã thanh toán
```

### 15.2. VNPay (khi đã cấu hình)

```text
Khách chọn VNPay → Đơn "Chờ thanh toán" (hạn 15 phút)
        ▼
Chuyển tới cổng VNPay (URL ký HMAC-SHA512)
        ▼
VNPay gọi ReturnURL (/Orders/VnPayReturn) và IPN (/api/payments/vnpay-ipn)
        ├─ Kiểm tra chữ ký (so sánh an toàn thời gian)
        ├─ Kiểm tra số tiền = TotalAmount × 100
        ├─ Chống xác nhận lặp (đơn đã thanh toán → RspCode 02)
        └─ Thành công → Đã thanh toán; thất bại → giữ chờ/hủy theo mã lỗi
        ▼
ExpireOrdersWorker (mỗi phút): đơn quá hạn → Hủy + hoàn tồn kho
```

- Chưa cấu hình VNPay: nút thanh toán online bị vô hiệu; không có chức năng giả lập thanh toán.
- Sai chữ ký/sai số tiền/thiếu tham số: từ chối, không đổi trạng thái đơn.
- Hệ thống không tự hoàn tiền trực tuyến; giao dịch cần hoàn hiển thị cho thu ngân xử lý thủ công.

## 16. Kiểm thử và trạng thái

- Build hiện tại: `dotnet build` thành công, **0 warning / 0 error**.
- Kiểm thử tự động: `dotnet test tests/FoodOrder.Tests/FoodOrder.Tests.csproj` → **20/20 pass** (HMAC-SHA512, định dạng tiền, slug tiếng Việt, RowVersion, cấu hình email).
- Môi trường kiểm chứng: chạy `http://localhost:5155` trên SQL Server `LAPTOP-N8I0ERNO\SQLEXPRESS03`, database `K24CNT2-G01-DT11`.
- Dữ liệu đo hiệu năng: database có **2.000 sản phẩm đang bán** (1.000 món gốc + 1.000 món mẫu từ `database/seed_1000_products.sql`). Trang thực đơn `/Menu?table=T01` (12 món/trang, kèm đếm bán chạy và ảnh chính) phản hồi **0,026–0,050 giây** qua 5 lần đo liên tiếp; lọc theo từ khóa `?q=Món` **0,103 giây** — đạt yêu cầu dưới 3 giây.
- Email kiểm chứng bằng SMTP sink nội bộ (`smtp-server` trên `127.0.0.1:2525`, `UseStartTls=false`): MailKit gửi thành công email đặt lại mật khẩu (kèm liên kết token) và email xác nhận đơn hàng VNPay. Chưa cấu hình nhà cung cấp SMTP thật.
- VNPay kiểm chứng với thông tin sandbox công khai của VNPay (truyền qua biến môi trường, không ghi vào kho mã nguồn): URL cổng thanh toán được ký HMAC-SHA512 khớp khi tính lại độc lập và `sandbox.vnpayment.vn` trả HTTP 200; IPN giả lập có chữ ký hợp lệ trả `{"RspCode":"00","Message":"Confirm Success"}` và đơn chuyển `Đã thanh toán`/`Mới`, ghi `Payments` `Thành công`/`00`. Chưa thực hiện thao tác thanh toán bằng thẻ trên giao diện VNPay.
- Dữ liệu kiểm thử sinh ra trong các lần kiểm chứng (đơn, chi tiết, thanh toán, phiên bàn, tồn kho) đã được dọn sạch; tồn kho sản phẩm/nguyên liệu trở về đúng mức trước kiểm thử.

| # | Nhóm | Test case | Cách kiểm chứng | Kết quả |
|---|---|---|---|---|
| 1 | Build | Build toàn solution | `dotnet build` | Pass, 0/0 |
| 2 | Unit | HMAC-SHA512 vectơ chuẩn VNPay | xUnit | Pass |
| 3 | Unit | Khác secret/dữ liệu ⇒ khác hash | xUnit | Pass |
| 4 | Unit | Hash trả 128 ký tự hex | xUnit | Pass |
| 5 | Unit | Định dạng tiền vi-VN | xUnit | Pass |
| 6 | Unit | Slug bỏ dấu tiếng Việt | xUnit | Pass |
| 7 | Unit | RowVersion base64 hợp lệ/không hợp lệ | xUnit | Pass |
| 8 | Unit | Email tắt khi thiếu cấu hình | xUnit | Pass |
| 9 | Đăng nhập | Admin đăng nhập đúng | POST form → 302 `/Admin` | Pass |
| 10 | Phân quyền | API ẩn danh bị chặn | `GET /api/dashboard` → 401 | Pass |
| 11 | CSRF | Cấp token CSRF cho SPA | `GET /api/auth/csrf` → 200 | Pass |
| 12 | CSRF | POST thiếu token bị chặn | Gửi form không token → 400 | Pass |
| 13 | SignalR | Negotiate có cookie | `POST /hubs/orders/negotiate` → 200 | Pass |
| 14 | SignalR | Nhận sự kiện realtime | Client Node nhận `ordersChanged` sau khi lưu ghi chú | Pass |
| 15 | Web API | Dashboard doanh thu | `GET /api/dashboard?from&to` → 200 JSON | Pass |
| 16 | Web API | Hàng đợi bếp | `GET /api/kitchen/queue` → 200 | Pass |
| 17 | VNPay | IPN sai chữ ký bị từ chối | `GET /api/payments/vnpay-ipn` giả → `97` | Pass |
| 18 | VNPay | URL cổng thanh toán ký đúng chữ ký | Tạo URL sandbox, tính lại HMAC độc lập → khớp; cổng trả HTTP 200 | Pass |
| 19 | Excel | Báo cáo doanh thu 5 sheet | Tải và mở workbook | Pass |
| 20 | Excel | Danh sách đơn theo bộ lọc | Tải và mở workbook | Pass |
| 21 | Thực đơn | Lọc khoảng giá + sắp xếp giá | Kiểm tra kết quả/giữ bộ lọc | Pass |
| 22 | Thực đơn | Sắp xếp bán chạy + nhãn | Món bán chạy lên đầu, có badge | Pass |
| 23 | Thực đơn | So sánh 3 món | Bảng so sánh 3 cột | Pass |
| 24 | In ấn | In phiếu bếp | `PrintTicket` → 200 | Pass |
| 25 | In ấn | In hóa đơn tạm | `PrintInvoice` → 200 | Pass |
| 26 | Ghi chú | Sửa ghi chú nội bộ | POST có token → 302 | Pass |
| 27 | SPA | Trang `/spa/` và asset | HTTP 200 | Pass |
| 28 | SPA | Dashboard/KDS trên trình duyệt | Kiểm tra thủ công | Pass |
| 29 | Email | Không cấu hình SMTP vẫn đặt món | Đặt đơn thành công, bỏ qua email | Pass |
| 30 | Email | Gửi email qua SMTP thật (sink nội bộ) | MailKit → SMTP sink; nhận đúng thư đặt lại mật khẩu + xác nhận đơn | Pass |
| 31 | Tài khoản | Trang quên mật khẩu | `GET /Account/ForgotPassword` → 200 | Pass |
| 32 | Khách | QR/bàn không hợp lệ | Trả 404 | Pass |
| 33 | Đơn hàng | Chặn đặt quá tồn kho | Kiểm thử thủ công | Pass |
| 34 | Đơn hàng | Hủy món/đơn hoàn tồn kho | Kiểm thử thủ công | Pass |
| 35 | Thanh toán | Thu ngân xác nhận tiền mặt | Đơn → `Hoàn tất`/`Đã thanh toán` | Pass |
| 36 | Đồng thời | RowVersion chống ghi đè | Kiểm thử thủ công | Pass |
| 37 | Bảo mật | Chặn truy cập sai vai trò | Kiểm thử thủ công (403/redirect) | Pass |
| 38 | Hiệu năng | Danh sách thực đơn với 2.000 sản phẩm | `/Menu?table=T01` × 5 lần → 0,026–0,050 giây | Pass |
| 39 | VNPay | IPN chữ ký hợp lệ cập nhật thanh toán | IPN ký đúng → `RspCode 00`, đơn `Đã thanh toán`/`Mới`, Payment `Thành công` | Pass |
| 40 | Email | Email xác nhận đơn VNPay | Nội dung đúng món/tổng tiền, gửi tới địa chỉ khách nhập | Pass |
| 41 | Dọn dẹp | Xóa dữ liệu kiểm thử, hoàn tồn kho | 0 dòng còn lại; tồn kho về mức trước test | Pass |

## 17. Ghi chú triển khai

- **HTTPS & QR**: bật TLS (`UseHttpsRedirection`, HSTS ở Production); QR lấy `scheme://host` hiện tại nên phải tạo/in QR khi truy cập bằng tên miền công khai.
- **Ảnh**: mã QR sinh tại `/Admin/Tables/Qr?id={TableId}` và `/Admin/Tables/PrintQr`; ảnh món do Admin tải lên, lưu trong `wwwroot`.
- **Session & tác vụ nền**: session dùng bộ nhớ trong; chạy nhiều máy chủ cần Redis/SQL cache và sticky session. `ExpireOrdersWorker` chạy trong tiến trình nên nhiều instance cần chuyển sang job riêng.
- **Cơ sở dữ liệu**: DB-first, không migration; thay đổi cấu trúc phải làm bằng script và được phê duyệt trước; sao lưu định kỳ.
- **Bảo mật & tài khoản mẫu**: mọi POST có `ValidateAntiForgeryToken`, phân quyền `[Authorize(Roles=...)]`, truy vấn tham số hóa, không lưu mật khẩu/khóa bí mật trong mã nguồn; đổi mật khẩu và khóa tài khoản không dùng trước khi chạy thật.
- **Nhật ký**: dùng `Logging` mặc định; khi triển khai nên ghi log ra file/dịch vụ tập trung.

## 18. Đối chiếu đề cương, hạn chế và hướng phát triển

| Hạng mục đề cương | Trạng thái |
|---|---|
| MVC Razor + jQuery/Bootstrap, EF Core, Identity, RowVersion, TableSession | Đã triển khai |
| Thực đơn: tìm kiếm/lọc danh mục/lọc giá/sắp xếp/bán chạy; so sánh tối đa 3 món (giá, thành phần, calo) | Đã triển khai |
| ReactJS + Vite SPA + Web API cùng ứng dụng, dùng chung cookie Identity | Đã triển khai (Dashboard doanh thu, KDS) |
| SignalR realtime cho KDS (cập nhật trạng thái tại chỗ) | Đã triển khai (kèm làm mới dự phòng 30 giây) |
| MailKit SMTP: email xác nhận đơn + đặt lại mật khẩu | Đã triển khai; kiểm chứng gửi thật qua SMTP sink nội bộ, chưa cấu hình nhà cung cấp thật |
| VNPay Sandbox HMAC-SHA512 cho ReturnURL và IPN | Đã triển khai; đã kiểm chứng URL ký đúng và IPN ký hợp lệ trên sandbox công khai, **chưa thanh toán bằng thẻ trên giao diện VNPay** |
| Kiểm soát giá/tồn kho phía server, RowVersion, cách ly TableSession | Đã triển khai |
| In phiếu bếp / hóa đơn tạm | Đã triển khai |
| Xuất Excel doanh thu và lịch sử đơn | Đã triển khai (ClosedXML) |
| Ghi chú nội bộ trên đơn | Đã triển khai (nhập khi đặt + sửa ở trang đơn Admin) |
| xUnit + bộ test case kèm kết quả | Có 20 test tự động + bảng 41 test case (mục 16) |
| 1.000 món mẫu, danh sách < 3 giây | Đã chạy script (2.000 sản phẩm đang bán); danh sách thực đơn phản hồi 0,026–0,050 giây |
| Không lưu dữ liệu thẻ, chỉ lưu mã giao dịch | Đã triển khai (chỉ lưu `TransactionRef`/`ResponseCode`) |

Hạn chế đã biết:

- `E:\SQLbang1.sql` kiểm tra `DB_ID` bằng tên `K24CNT2-G02-DT11` (lỗi chính tả) — cần tạo database `K24CNT2-G01-DT11` trước như mục 8.
- VNPay mới kiểm chứng ở mức tạo URL hợp lệ và IPN ký hợp lệ; chưa thao tác thanh toán thẻ trên giao diện sandbox, chưa có ReturnURL công khai (localhost). SMTP mới kiểm chứng với sink nội bộ, chưa gửi qua nhà cung cấp thật.
- Giao diện bếp (Razor) và KDS chưa có ô nhập lý do hủy; lý do do server gán.
- `Models/StatusConstants.cs` không còn được dùng (hằng số thật nằm ở `Models/OrderRules.cs`).

Hướng phát triển: thanh toán thẻ thật trên VNPay sandbox với ReturnURL công khai + hoàn tiền tự động; email template HTML; đo tải ở quy mô lớn hơn và tối ưu chỉ mục; PWA cho khách; phân trang/đánh dấu đã đọc cho màn hình bếp.
