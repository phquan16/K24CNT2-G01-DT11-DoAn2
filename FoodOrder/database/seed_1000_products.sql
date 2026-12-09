/*
    seed_1000_products.sql
    ------------------------------------------------------------------
    Thêm 1.000 món mẫu để kiểm chứng yêu cầu "danh sách ~1.000 món tải < 3 giây"
    của đề cương. Script này CHỈ được chạy thủ công sau khi chủ dự án đồng ý.

    - Không xóa / không sửa dữ liệu hiện có (chỉ INSERT).
    - Idempotent: nếu đã có món mẫu (tên bắt đầu bằng 'Món mẫu ') thì bỏ qua.
    - Không đụng tới cấu trúc bảng, khóa, cột.
    - RowVersion là cột rowversion nên không chèn giá trị.
    - Món mẫu được gắn vào các danh mục đang hoạt động hiện có.
------------------------------------------------------------------ */

SET NOCOUNT ON;
SET XACT_ABORT ON;

IF EXISTS (SELECT 1 FROM dbo.Products WHERE ProductName LIKE N'Món mẫu %')
BEGIN
    PRINT N'Đã có món mẫu trong dbo.Products - bỏ qua để không tạo trùng.';
    RETURN;
END;

IF NOT EXISTS (SELECT 1 FROM dbo.Categories WHERE IsActive = 1)
BEGIN
    RAISERROR(N'Không có danh mục đang hoạt động; hãy tạo danh mục trước khi seed.', 16, 1);
    RETURN;
END;

BEGIN TRANSACTION;

DECLARE @i INT = 1;
DECLARE @categoryCount INT = (SELECT COUNT(*) FROM dbo.Categories WHERE IsActive = 1);
DECLARE @categoryId INT;
DECLARE @price DECIMAL(18, 0);
DECLARE @stock INT;
DECLARE @name NVARCHAR(200);
DECLARE @categoryIds TABLE (rn INT PRIMARY KEY, CategoryId INT NOT NULL);

INSERT INTO @categoryIds (rn, CategoryId)
SELECT ROW_NUMBER() OVER (ORDER BY CategoryId), CategoryId
FROM dbo.Categories
WHERE IsActive = 1;

WHILE @i <= 1000
BEGIN
    SET @categoryId = (
        SELECT CategoryId FROM @categoryIds
        WHERE rn = ((@i - 1) % @categoryCount) + 1
    );
    SET @price = 20000 + ((@i % 36) * 5000);
    SET @stock = CASE WHEN @i % 17 = 0 THEN 0 ELSE 50 + (@i % 200) END;
    SET @name = N'Món mẫu ' + RIGHT(N'0000' + CAST(@i AS NVARCHAR(4)), 4);

    INSERT INTO dbo.Products
    (
        CategoryId, ProductName, Price, SalePrice, Description, Composition,
        SpiceLevel, Calories, Stock, LowStockThreshold, IsAvailable, IsActive, CreatedAt
    )
    VALUES
    (
        @categoryId,
        @name,
        @price,
        CASE WHEN @i % 9 = 0 THEN @price * 90 / 100 ELSE NULL END,
        N'Món mẫu phục vụ kiểm thử hiệu năng danh sách thực đơn.',
        N'Nguyên liệu mẫu, rau củ, gia vị.',
        CAST(@i % 4 AS TINYINT),
        150 + (@i % 650),
        @stock,
        10,
        1,
        1,
        DATEADD(MINUTE, -@i, GETDATE())
    );

    SET @i += 1;
END;

COMMIT TRANSACTION;

PRINT N'Đã chèn 1.000 món mẫu.';
SELECT COUNT(*) AS SampleProducts FROM dbo.Products WHERE ProductName LIKE N'Món mẫu %';
