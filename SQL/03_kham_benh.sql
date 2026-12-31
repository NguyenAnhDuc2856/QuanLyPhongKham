-- Chạy SAU 02_lich_hen.sql. Chạy lại nhiều lần không lỗi.
USE PhongKham;
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO
IF COL_LENGTH('dbo.benh_nhan', 'benh_man_tinh') IS NULL
    ALTER TABLE dbo.benh_nhan ADD benh_man_tinh NVARCHAR(MAX) NULL;
IF COL_LENGTH('dbo.luot_kham', 'ket_luan') IS NULL
    ALTER TABLE dbo.luot_kham ADD ket_luan NVARCHAR(1000) NULL;
GO
IF OBJECT_ID(N'dbo.lich_su_luot_kham', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.lich_su_luot_kham (
        ma_lich_su BIGINT IDENTITY(1,1) PRIMARY KEY,
        ma_luot_kham INT NOT NULL,
        hanh_dong VARCHAR(30) NOT NULL,
        ly_do NVARCHAR(255) NULL,
        noi_dung_truoc NVARCHAR(MAX) NULL,   -- bản chụp trước khi mở lại / sửa kết quả
        nguoi_thuc_hien INT NOT NULL,
        thuc_hien_luc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        CONSTRAINT fk_lslk_luot_kham FOREIGN KEY (ma_luot_kham) REFERENCES dbo.luot_kham(ma_luot_kham),
        CONSTRAINT fk_lslk_nguoi FOREIGN KEY (nguoi_thuc_hien) REFERENCES dbo.nguoi_dung(ma_nguoi_dung)
    );
    CREATE INDEX ix_lslk ON dbo.lich_su_luot_kham(ma_luot_kham, ma_lich_su);
END
GO
-- Danh mục mẫu
INSERT INTO dbo.dich_vu (ma_so, ten_dich_vu, loai_dich_vu, don_gia)
SELECT v.ma, v.ten, v.loai, v.gia
FROM (VALUES
    (N'XN001', N'Công thức máu', N'Xét nghiệm', 90000),
    (N'XN002', N'Đường huyết lúc đói', N'Xét nghiệm', 40000),
    (N'CDHA001', N'X-quang ngực thẳng', N'Chẩn đoán hình ảnh', 150000),
    (N'CDHA002', N'Siêu âm bụng tổng quát', N'Chẩn đoán hình ảnh', 200000)
) v(ma, ten, loai, gia)
WHERE NOT EXISTS (SELECT 1 FROM dbo.dich_vu d WHERE d.ma_so = v.ma);
GO
