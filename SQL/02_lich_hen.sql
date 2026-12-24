-- Chạy SAU script tạo CSDL. Chạy lại nhiều lần không lỗi.
USE PhongKham;
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'dbo.lich_su_lich_hen', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.lich_su_lich_hen (
        ma_lich_su BIGINT IDENTITY(1,1) PRIMARY KEY,
        ma_lich_hen INT NOT NULL,
        hanh_dong VARCHAR(20) NOT NULL,
        trang_thai_cu VARCHAR(30) NULL,
        trang_thai_moi VARCHAR(30) NOT NULL,
        ma_bac_si_cu INT NULL,
        ma_bac_si_moi INT NOT NULL,
        bat_dau_cu DATETIME2(0) NULL,
        bat_dau_moi DATETIME2(0) NOT NULL,
        ly_do NVARCHAR(255) NULL,
        nguoi_thuc_hien INT NOT NULL,
        thuc_hien_luc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),

        CONSTRAINT fk_lslh_lich_hen FOREIGN KEY (ma_lich_hen) REFERENCES dbo.lich_hen(ma_lich_hen),
        CONSTRAINT fk_lslh_nguoi FOREIGN KEY (nguoi_thuc_hien) REFERENCES dbo.nguoi_dung(ma_nguoi_dung)
    );
    CREATE INDEX ix_lslh_lich_hen ON dbo.lich_su_lich_hen(ma_lich_hen, ma_lich_su);
END
GO

-- Ghi lịch sử "TAO" cùng transaction với sp_tao_lich_hen
CREATE OR ALTER TRIGGER dbo.trg_lich_hen_tao
ON dbo.lich_hen
AFTER INSERT
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO dbo.lich_su_lich_hen
        (ma_lich_hen, hanh_dong, trang_thai_moi, ma_bac_si_moi, bat_dau_moi, ly_do, nguoi_thuc_hien)
    SELECT ma_lich_hen, 'TAO', trang_thai, ma_bac_si, thoi_gian_bat_dau, ly_do_kham, nguoi_tao
    FROM inserted;
END
GO
