-- ============================================================================
-- CƠ SỞ DỮ LIỆU: [HRM] (Bản mở rộng từ HRM.sql gốc của dự án Contellation)
-- MỤC ĐÍCH: Quản lý Nhân sự (HRM) đầy đủ 5 phân hệ:
--   1. Quản lý người dùng / Nhân sự (thông tin, liên hệ, địa chỉ, bằng cấp -
--      chứng chỉ, quyền lợi - bảo hiểm, kinh nghiệm làm việc, chức vụ - chức
--      danh, phòng ban đa cấp)
--   2. Quản lý Ca làm việc & Chấm công (loại ca, ca làm việc, phân ca, chấm
--      công theo ca, ngày lễ, nghỉ phép, tăng ca)
--   3. To-do Task theo cấp bậc / phòng ban (3 bước: Nhiệm vụ được giao ->
--      Kiểm thử -> Hoàn thành; đánh giá thang điểm 10 tương đương 5 sao)
--   4. Tính lương theo tiêu chuẩn Việt Nam (BHXH/BHYT/BHTN có trần, 7 bậc
--      thuế TNCN lũy tiến, OT 150%/200%/300%, ca đêm +30%) & KPI tạm tính
--      theo To-do Task
--   5. Nhắn tin nội bộ trong nền tảng (đặt ở phần cuối theo đúng yêu cầu)
-- TƯƠNG THÍCH: SQL Server 2019+ (15.0) - Thuần T-SQL, 0 thư viện ngoài.
-- GHI CHÚ: Giữ nguyên toàn bộ 19 bảng gốc để tương thích ngược; mọi chỉnh sửa
--          kiểu dữ liệu/khóa ngoại và bảng thêm mới đều có chú thích tiếng Việt
--          giải thích lý do.
-- CẬP NHẬT (theo góp ý): thêm ca Part-time/Ca gãy qua [WorkShiftSegment]; chuẩn hóa
--          địa chỉ bằng [VnProvince] -> [VnDistrict] -> [VnWard]; tinh gọn bảng và bổ sung 8 View tổng hợp.
-- ============================================================================

-- Thêm mới: Tự tạo Database [HRM] nếu chưa có để script chạy lại nhiều lần không lỗi.
IF DB_ID(N'HRM') IS NULL
BEGIN
    CREATE DATABASE [HRM];
END
GO

USE [HRM]
GO

SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- Thêm mới: dọn thủ tục tạm nếu lần chạy trước trong cùng phiên SSMS bị dừng giữa chừng.
DROP PROCEDURE IF EXISTS #ContellationEnsureColumns;
DROP PROCEDURE IF EXISTS #ContellationEnsureForeignKey;
DROP PROCEDURE IF EXISTS #ContellationEnsureIndex;
DROP PROCEDURE IF EXISTS #ContellationEnsureKey;
GO

-- ============================================================================
-- Thêm mới: Các thủ tục tạm hỗ trợ nâng cấp DB cũ. Chỉ tồn tại trong phiên chạy script,
-- không làm thay đổi dữ liệu hiện có và được xóa khi kết thúc.
-- ============================================================================
CREATE PROCEDURE #ContellationEnsureColumns
    @Table SYSNAME,
    @Columns NVARCHAR(MAX)
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Name SYSNAME, @Type NVARCHAR(128), @Nullable BIT, @Default NVARCHAR(400),
            @DefaultName SYSNAME, @Mode NVARCHAR(20), @RefTable SYSNAME, @RefColumn SYSNAME,
            @Sql NVARCHAR(MAX), @HasRows BIT, @TypeSql NVARCHAR(256), @Check NVARCHAR(MAX),
            @CheckName SYSNAME, @Actual NVARCHAR(256), @Msg NVARCHAR(2048);
    DECLARE @Obj INT = OBJECT_ID(N'dbo.' + QUOTENAME(@Table), N'U');
    IF @Obj IS NULL RETURN;

    -- Đọc danh sách cột theo đúng thứ tự đã khai báo trong CREATE TABLE.
    DECLARE col_cursor CURSOR LOCAL FAST_FORWARD FOR
        SELECT JSON_VALUE(value, '$.column'), JSON_VALUE(value, '$.type'),
               CAST(JSON_VALUE(value, '$.nullable') AS BIT), JSON_VALUE(value, '$.default'),
               JSON_VALUE(value, '$.defaultName'), JSON_VALUE(value, '$.mode'),
               JSON_VALUE(value, '$.refTable'), JSON_VALUE(value, '$.refColumn'),
               JSON_VALUE(value, '$.check'), JSON_VALUE(value, '$.checkName')
        FROM OPENJSON(@Columns)
        ORDER BY CAST([key] AS INT);
    BEGIN TRY
        OPEN col_cursor;
        FETCH NEXT FROM col_cursor INTO @Name,@Type,@Nullable,@Default,@DefaultName,@Mode,@RefTable,@RefColumn,@Check,@CheckName;
        WHILE @@FETCH_STATUS = 0
        BEGIN
            IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id=@Obj AND name=@Name)
            BEGIN
                SET @TypeSql = @Type;
                -- Cột khóa ngoại mới lấy đúng kiểu và collation của khóa đang có trong DB.
                IF @RefTable IS NOT NULL
                BEGIN
                    SET @Actual = NULL;
                    SELECT @Actual =
                        CASE
                          WHEN ty.name IN ('varchar','char','varbinary','binary')
                            THEN UPPER(ty.name)+'('+CASE WHEN c.max_length=-1 THEN 'MAX' ELSE CAST(c.max_length AS VARCHAR(10)) END+')'
                          WHEN ty.name IN ('nvarchar','nchar')
                            THEN UPPER(ty.name)+'('+CASE WHEN c.max_length=-1 THEN 'MAX' ELSE CAST(c.max_length/2 AS VARCHAR(10)) END+')'
                          WHEN ty.name IN ('decimal','numeric')
                            THEN UPPER(ty.name)+'('+CAST(c.precision AS VARCHAR(10))+','+CAST(c.scale AS VARCHAR(10))+')'
                          WHEN ty.name IN ('datetime2','datetimeoffset','time')
                            THEN UPPER(ty.name)+'('+CAST(c.scale AS VARCHAR(10))+')'
                          ELSE UPPER(ty.name)
                        END + CASE WHEN c.collation_name IS NOT NULL THEN N' COLLATE '+c.collation_name ELSE N'' END
                    FROM sys.columns c
                    JOIN sys.types ty ON ty.user_type_id=c.system_type_id
                    WHERE c.object_id=OBJECT_ID(N'dbo.'+QUOTENAME(@RefTable),N'U') AND c.name=@RefColumn;
                    IF @Actual IS NOT NULL SET @TypeSql=@Actual;
                END;

                SET @HasRows=0;
                SET @Sql=N'SELECT @h=CASE WHEN EXISTS(SELECT 1 FROM [dbo].'+QUOTENAME(@Table)+N') THEN 1 ELSE 0 END;';
                EXEC sys.sp_executesql @Sql,N'@h BIT OUTPUT',@h=@HasRows OUTPUT;

                IF @Mode IN ('computed','identity')
                    SET @Sql=N'ALTER TABLE [dbo].'+QUOTENAME(@Table)+N' ADD '+QUOTENAME(@Name)+N' '+@Type+N';';
                ELSE IF @Nullable=1
                    SET @Sql=N'ALTER TABLE [dbo].'+QUOTENAME(@Table)+N' ADD '+QUOTENAME(@Name)+N' '+@TypeSql+N' NULL'
                        +CASE WHEN @Default IS NOT NULL THEN N' CONSTRAINT '+QUOTENAME(@DefaultName)+N' DEFAULT '+@Default ELSE N'' END+N';';
                ELSE IF @Default IS NOT NULL
                    SET @Sql=N'ALTER TABLE [dbo].'+QUOTENAME(@Table)+N' ADD '+QUOTENAME(@Name)+N' '+@TypeSql+N' NOT NULL CONSTRAINT '
                        +QUOTENAME(@DefaultName)+N' DEFAULT '+@Default+N' WITH VALUES;';
                ELSE IF @HasRows=0
                    SET @Sql=N'ALTER TABLE [dbo].'+QUOTENAME(@Table)+N' ADD '+QUOTENAME(@Name)+N' '+@TypeSql+N' NOT NULL;';
                ELSE IF @Mode='key'
                BEGIN
                    SET @Msg=N'Bảng [dbo].'+QUOTENAME(@Table)+N' đã có dữ liệu nhưng thiếu cột khóa '+QUOTENAME(@Name)
                        +N'. Cần sao lưu và chuyển đổi thủ công; script không xóa dữ liệu.';
                    THROW 51000,@Msg,1;
                END
                ELSE
                BEGIN
                    -- Không tự bịa giá trị cho dữ liệu cũ: thêm cột NULL để bổ sung dữ liệu sau.
                    SET @Sql=N'ALTER TABLE [dbo].'+QUOTENAME(@Table)+N' ADD '+QUOTENAME(@Name)+N' '+@TypeSql+N' NULL;';
                    SET @Msg=N'Cảnh báo: đã thêm cột '+QUOTENAME(@Table)+N'.'+QUOTENAME(@Name)
                        +N' dạng NULL vì bảng cũ có dữ liệu và cột này không có giá trị mặc định.';
                    PRINT @Msg;
                END;
                EXEC sys.sp_executesql @Sql;

                -- Khôi phục ràng buộc CHECK của cột vừa thêm để dữ liệu mới vẫn hợp lệ.
                IF @Check IS NOT NULL AND @Mode NOT IN ('computed','identity')
                   AND NOT EXISTS(SELECT 1 FROM sys.check_constraints WHERE parent_object_id=@Obj AND name=@CheckName)
                BEGIN
                    SET @Sql=N'ALTER TABLE [dbo].'+QUOTENAME(@Table)+N' WITH CHECK ADD CONSTRAINT '+QUOTENAME(@CheckName)+N' CHECK '+@Check+N';';
                    EXEC sys.sp_executesql @Sql;
                END;
            END;
            FETCH NEXT FROM col_cursor INTO @Name,@Type,@Nullable,@Default,@DefaultName,@Mode,@RefTable,@RefColumn,@Check,@CheckName;
        END;
        CLOSE col_cursor;
        DEALLOCATE col_cursor;
    END TRY
    BEGIN CATCH
        IF CURSOR_STATUS('local','col_cursor')>=0 CLOSE col_cursor;
        IF CURSOR_STATUS('local','col_cursor')>=-1 DEALLOCATE col_cursor;
        THROW;
    END CATCH;
END;
GO
-- Thêm mới: Đảm bảo khóa ngoại khớp chính xác với kiểu của cột được tham chiếu.
-- Chỉ đổi kiểu cột tham chiếu khi giữ nguyên được dữ liệu; không sửa khóa chính của bảng gốc.
CREATE PROCEDURE #ContellationEnsureForeignKey
    @Table SYSNAME,
    @Column SYSNAME,
    @RefTable SYSNAME,
    @RefColumn SYSNAME,
    @Constraint SYSNAME
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @Obj INT=OBJECT_ID(N'dbo.'+QUOTENAME(@Table),N'U'),
            @RefObj INT=OBJECT_ID(N'dbo.'+QUOTENAME(@RefTable),N'U');
    DECLARE @SrcId INT, @DstId INT, @SrcType INT, @DstType INT,
            @SrcLen INT,@DstLen INT,@SrcPrec INT,@DstPrec INT,@SrcScale INT,@DstScale INT,
            @SrcColl SYSNAME,@DstColl SYSNAME,@Nullable BIT,
            @Target NVARCHAR(256),@Sql NVARCHAR(MAX),@Drop NVARCHAR(MAX)=N'',@Create NVARCHAR(MAX)=N'',
            @Mismatch BIT=0,@Bad BIT,@Msg NVARCHAR(2048),@FkExists BIT=0,
            @FkName SYSNAME,@FkObj INT,@IndexId INT;

    SELECT @SrcId=column_id,@SrcType=system_type_id,@SrcLen=max_length,@SrcPrec=precision,
           @SrcScale=scale,@SrcColl=collation_name,@Nullable=is_nullable
    FROM sys.columns WHERE object_id=@Obj AND name=@Column;
    SELECT @DstId=c.column_id,@DstType=c.system_type_id,@DstLen=c.max_length,@DstPrec=c.precision,
           @DstScale=c.scale,@DstColl=c.collation_name,
           @Target=
             CASE
              WHEN ty.name IN ('varchar','char','varbinary','binary')
               THEN UPPER(ty.name)+'('+CASE WHEN c.max_length=-1 THEN 'MAX' ELSE CAST(c.max_length AS VARCHAR(10)) END+')'
              WHEN ty.name IN ('nvarchar','nchar')
               THEN UPPER(ty.name)+'('+CASE WHEN c.max_length=-1 THEN 'MAX' ELSE CAST(c.max_length/2 AS VARCHAR(10)) END+')'
              WHEN ty.name IN ('decimal','numeric')
               THEN UPPER(ty.name)+'('+CAST(c.precision AS VARCHAR(10))+','+CAST(c.scale AS VARCHAR(10))+')'
              WHEN ty.name IN ('datetime2','datetimeoffset','time')
               THEN UPPER(ty.name)+'('+CAST(c.scale AS VARCHAR(10))+')'
              ELSE UPPER(ty.name)
             END + CASE WHEN c.collation_name IS NOT NULL THEN N' COLLATE '+c.collation_name ELSE N'' END
    FROM sys.columns c JOIN sys.types ty ON ty.user_type_id=c.system_type_id
    WHERE c.object_id=@RefObj AND c.name=@RefColumn;

    IF @SrcId IS NULL OR @DstId IS NULL
    BEGIN
        SET @Msg=N'Không thể tạo khóa ngoại '+QUOTENAME(@Constraint)+N' vì thiếu bảng hoặc cột liên quan.';
        THROW 51001,@Msg,1;
    END;

    SET @Mismatch=CASE WHEN @SrcType<>@DstType OR @SrcLen<>@DstLen
        OR ISNULL(@SrcColl,N'')<>ISNULL(@DstColl,N'')
        OR (TYPE_NAME(@DstType) IN ('decimal','numeric') AND (@SrcPrec<>@DstPrec OR @SrcScale<>@DstScale))
        OR (TYPE_NAME(@DstType) IN ('datetime2','datetimeoffset','time') AND @SrcScale<>@DstScale)
        THEN 1 ELSE 0 END;

    IF EXISTS (
        SELECT 1 FROM sys.foreign_key_columns fc
        WHERE fc.parent_object_id=@Obj AND fc.parent_column_id=@SrcId
          AND fc.referenced_object_id=@RefObj AND fc.referenced_column_id=@DstId
    ) SET @FkExists=1;

    IF @Mismatch=0 AND @FkExists=1 RETURN;

    BEGIN TRY
        BEGIN TRANSACTION;

        IF @Mismatch=1
        BEGIN
            -- Không đổi cột identity, cột tính toán hoặc cột đang được bảng khác tham chiếu.
            IF EXISTS(SELECT 1 FROM sys.foreign_key_columns WHERE referenced_object_id=@Obj AND referenced_column_id=@SrcId)
               OR EXISTS(SELECT 1 FROM sys.columns WHERE object_id=@Obj AND column_id=@SrcId AND (is_identity=1 OR is_computed=1))
            BEGIN
                SET @Msg=N'Không tự đổi kiểu '+QUOTENAME(@Table)+N'.'+QUOTENAME(@Column)
                    +N' vì cột này là khóa hoặc có bảng khác tham chiếu. Hãy kiểm tra và chuyển đổi thủ công.';
                THROW 51002,@Msg,1;
            END;

            -- Kiểm tra chuyển đổi không làm mất dữ liệu và mọi giá trị đều tồn tại ở bảng được tham chiếu.
            SET @Sql=N'SELECT @b=CASE WHEN EXISTS (
                SELECT 1 FROM [dbo].'+QUOTENAME(@Table)+N' s
                WHERE s.'+QUOTENAME(@Column)+N' IS NOT NULL
                  AND (
                    TRY_CONVERT('+CASE WHEN CHARINDEX(N' COLLATE ',@Target)>0 THEN LEFT(@Target,CHARINDEX(N' COLLATE ',@Target)-1) ELSE @Target END
                    +N', s.'+QUOTENAME(@Column)+N') IS NULL
                    OR CONVERT(NVARCHAR(MAX),TRY_CONVERT('+CASE WHEN CHARINDEX(N' COLLATE ',@Target)>0 THEN LEFT(@Target,CHARINDEX(N' COLLATE ',@Target)-1) ELSE @Target END
                    +N', s.'+QUOTENAME(@Column)+N')) COLLATE DATABASE_DEFAULT
                       <> CONVERT(NVARCHAR(MAX),s.'+QUOTENAME(@Column)+N') COLLATE DATABASE_DEFAULT
                    OR NOT EXISTS (
                        SELECT 1 FROM [dbo].'+QUOTENAME(@RefTable)+N' r
                        WHERE CONVERT(NVARCHAR(MAX),r.'+QUOTENAME(@RefColumn)+N') COLLATE DATABASE_DEFAULT
                            = CONVERT(NVARCHAR(MAX),s.'+QUOTENAME(@Column)+N') COLLATE DATABASE_DEFAULT
                    )
                  )
            ) THEN 1 ELSE 0 END;';
            EXEC sys.sp_executesql @Sql,N'@b BIT OUTPUT',@b=@Bad OUTPUT;
            IF @Bad=1
            BEGIN
                SET @Msg=N'Không tự đổi kiểu '+QUOTENAME(@Table)+N'.'+QUOTENAME(@Column)
                    +N' vì dữ liệu hiện có sẽ bị mất hoặc không khớp bảng được tham chiếu.';
                THROW 51003,@Msg,1;
            END;

            -- Nếu có khóa ngoại ghép hoặc phụ thuộc đặc biệt thì dừng để tránh làm mất cấu trúc.
            IF EXISTS (
                SELECT 1 FROM sys.foreign_key_columns fc
                JOIN sys.foreign_key_columns fc2 ON fc2.constraint_object_id=fc.constraint_object_id
                   AND fc2.constraint_column_id<>fc.constraint_column_id
                WHERE fc.parent_object_id=@Obj AND fc.parent_column_id=@SrcId
            )
            OR EXISTS (
                SELECT 1 FROM sys.computed_columns cc
                JOIN sys.sql_expression_dependencies d ON d.referencing_id=cc.object_id
                WHERE cc.object_id=@Obj AND d.referenced_id=@Obj AND d.referenced_minor_id=@SrcId
            )
            OR EXISTS (
                SELECT 1 FROM sys.indexes i JOIN sys.index_columns ic ON ic.object_id=i.object_id AND ic.index_id=i.index_id
                WHERE i.object_id=@Obj AND ic.column_id=@SrcId AND (i.type NOT IN (1,2) OR (i.type=1 AND i.is_primary_key=0 AND i.is_unique_constraint=0) OR i.is_hypothetical=1)
            )
            BEGIN
                SET @Msg=N'Cột '+QUOTENAME(@Table)+N'.'+QUOTENAME(@Column)
                    +N' có phụ thuộc đặc biệt; cần chuyển đổi thủ công.';
                THROW 51004,@Msg,1;
            END;

            -- Lưu và gỡ tạm các khóa ngoại đi từ cột này.
            SELECT @Drop += N'ALTER TABLE [dbo].'+QUOTENAME(@Table)+N' DROP CONSTRAINT '+QUOTENAME(f.name)+N';',
                   @Create += N'ALTER TABLE [dbo].'+QUOTENAME(@Table)+N' WITH CHECK ADD CONSTRAINT '+QUOTENAME(f.name)
                     +N' FOREIGN KEY ('+QUOTENAME(@Column)+N') REFERENCES [dbo].'+QUOTENAME(OBJECT_NAME(f.referenced_object_id))
                     +N' ('+QUOTENAME(rc.name)+N')'
                     +CASE f.delete_referential_action WHEN 1 THEN N' ON DELETE CASCADE' WHEN 2 THEN N' ON DELETE SET NULL' WHEN 3 THEN N' ON DELETE SET DEFAULT' ELSE N'' END
                     +CASE f.update_referential_action WHEN 1 THEN N' ON UPDATE CASCADE' WHEN 2 THEN N' ON UPDATE SET NULL' WHEN 3 THEN N' ON UPDATE SET DEFAULT' ELSE N'' END
                     +N';'
                     +CASE WHEN f.is_disabled=1 THEN N'ALTER TABLE [dbo].'+QUOTENAME(@Table)+N' NOCHECK CONSTRAINT '+QUOTENAME(f.name)+N';' ELSE N'' END
            FROM sys.foreign_keys f
            JOIN sys.foreign_key_columns fc ON fc.constraint_object_id=f.object_id
            JOIN sys.columns rc ON rc.object_id=fc.referenced_object_id AND rc.column_id=fc.referenced_column_id
            WHERE f.parent_object_id=@Obj AND fc.parent_column_id=@SrcId;

            -- Lưu và tạo lại khóa chính/UNIQUE của bảng con nếu cột khóa ngoại cũng nằm trong khóa đó.
            SELECT @Drop += N'ALTER TABLE [dbo].'+QUOTENAME(@Table)+N' DROP CONSTRAINT '+QUOTENAME(i.name)+N';',
                   @Create += N'ALTER TABLE [dbo].'+QUOTENAME(@Table)+N' ADD CONSTRAINT '+QUOTENAME(i.name)+N' '
                     +CASE WHEN i.is_primary_key=1 THEN N'PRIMARY KEY ' ELSE N'UNIQUE ' END
                     +CASE WHEN i.type=1 THEN N'CLUSTERED (' ELSE N'NONCLUSTERED (' END
                     +STUFF((SELECT N', '+QUOTENAME(c.name)+CASE WHEN ic.is_descending_key=1 THEN N' DESC' ELSE N' ASC' END
                             FROM sys.index_columns ic JOIN sys.columns c ON c.object_id=ic.object_id AND c.column_id=ic.column_id
                             WHERE ic.object_id=i.object_id AND ic.index_id=i.index_id AND ic.is_included_column=0
                             ORDER BY ic.key_ordinal FOR XML PATH(''),TYPE).value('.','nvarchar(max)'),1,2,N'')
                     +N');'
            FROM sys.indexes i
            WHERE i.object_id=@Obj AND (i.is_primary_key=1 OR i.is_unique_constraint=1)
              AND EXISTS(SELECT 1 FROM sys.index_columns ic WHERE ic.object_id=i.object_id AND ic.index_id=i.index_id AND ic.column_id=@SrcId);

            -- Lưu và gỡ tạm các index phụ thuộc, bao gồm cột INCLUDE và điều kiện lọc.
            SELECT @Drop += N'DROP INDEX '+QUOTENAME(i.name)+N' ON [dbo].'+QUOTENAME(@Table)+N';',
                   @Create += N'CREATE '+CASE WHEN i.is_unique=1 THEN N'UNIQUE ' ELSE N'' END+N'NONCLUSTERED INDEX '+QUOTENAME(i.name)
                     +N' ON [dbo].'+QUOTENAME(@Table)+N' ('
                     +STUFF((SELECT N', '+QUOTENAME(c.name)+CASE WHEN ic.is_descending_key=1 THEN N' DESC' ELSE N' ASC' END
                             FROM sys.index_columns ic JOIN sys.columns c ON c.object_id=ic.object_id AND c.column_id=ic.column_id
                             WHERE ic.object_id=i.object_id AND ic.index_id=i.index_id AND ic.is_included_column=0
                             ORDER BY ic.key_ordinal FOR XML PATH(''),TYPE).value('.','nvarchar(max)'),1,2,N'')
                     +N')'
                     +ISNULL(N' INCLUDE ('+STUFF((SELECT N', '+QUOTENAME(c.name)
                             FROM sys.index_columns ic JOIN sys.columns c ON c.object_id=ic.object_id AND c.column_id=ic.column_id
                             WHERE ic.object_id=i.object_id AND ic.index_id=i.index_id AND ic.is_included_column=1
                             ORDER BY ic.index_column_id FOR XML PATH(''),TYPE).value('.','nvarchar(max)'),1,2,N'')+N')',N'')
                     +CASE WHEN i.has_filter=1 THEN N' WHERE '+i.filter_definition ELSE N'' END+N';'
            FROM sys.indexes i
            WHERE i.object_id=@Obj AND i.is_primary_key=0 AND i.is_unique_constraint=0 AND EXISTS (
                SELECT 1 FROM sys.index_columns ic
                WHERE ic.object_id=i.object_id AND ic.index_id=i.index_id AND ic.column_id=@SrcId
            );

            -- Lưu và gỡ tạm các CHECK phụ thuộc vào cột cần đổi kiểu.
            SELECT @Drop += N'ALTER TABLE [dbo].'+QUOTENAME(@Table)+N' DROP CONSTRAINT '+QUOTENAME(ck.name)+N';',
                   @Create += N'ALTER TABLE [dbo].'+QUOTENAME(@Table)+N' WITH '
                       +CASE WHEN ck.is_not_trusted=1 OR ck.is_disabled=1 THEN N'NOCHECK' ELSE N'CHECK' END
                       +N' ADD CONSTRAINT '+QUOTENAME(ck.name)+N' CHECK '+ck.definition+N';'
                       +CASE WHEN ck.is_disabled=1 THEN N'ALTER TABLE [dbo].'+QUOTENAME(@Table)+N' NOCHECK CONSTRAINT '+QUOTENAME(ck.name)+N';' ELSE N'' END
            FROM sys.check_constraints ck
            WHERE ck.parent_object_id=@Obj
              AND (ck.parent_column_id=@SrcId OR EXISTS (
                  SELECT 1 FROM sys.sql_expression_dependencies d
                  WHERE d.referencing_id=ck.object_id AND d.referenced_id=@Obj AND d.referenced_minor_id=@SrcId));

            IF LEN(@Drop)>0 EXEC sys.sp_executesql @Drop;

            SET @Sql=N'ALTER TABLE [dbo].'+QUOTENAME(@Table)+N' ALTER COLUMN '+QUOTENAME(@Column)+N' '
                +@Target+CASE WHEN @Nullable=1 THEN N' NULL;' ELSE N' NOT NULL;' END;
            EXEC sys.sp_executesql @Sql;

            IF LEN(@Create)>0 EXEC sys.sp_executesql @Create;
        END;

        -- Thêm khóa ngoại nếu bảng cũ chưa có; WITH CHECK bảo đảm không nhận dữ liệu mồ côi.
        IF NOT EXISTS (
            SELECT 1 FROM sys.foreign_key_columns fc
            WHERE fc.parent_object_id=@Obj AND fc.parent_column_id=@SrcId
              AND fc.referenced_object_id=@RefObj AND fc.referenced_column_id=@DstId
        )
        BEGIN
            SET @Sql=N'ALTER TABLE [dbo].'+QUOTENAME(@Table)+N' WITH CHECK ADD CONSTRAINT '+QUOTENAME(@Constraint)
                +N' FOREIGN KEY ('+QUOTENAME(@Column)+N') REFERENCES [dbo].'+QUOTENAME(@RefTable)+N' ('+QUOTENAME(@RefColumn)+N');';
            EXEC sys.sp_executesql @Sql;
        END;
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END;
GO

-- Thêm mới: Tạo lại index còn thiếu trên bảng đã tồn tại từ các phiên bản trước.
CREATE PROCEDURE #ContellationEnsureIndex
    @Table SYSNAME,
    @Index SYSNAME,
    @Sql NVARCHAR(MAX)
AS
BEGIN
    SET NOCOUNT ON;
    IF OBJECT_ID(N'dbo.'+QUOTENAME(@Table),N'U') IS NOT NULL
       AND NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.'+QUOTENAME(@Table),N'U') AND name=@Index)
        EXEC sys.sp_executesql @Sql;
END;
GO

-- Thêm mới: Khôi phục khóa chính và ràng buộc UNIQUE bị thiếu trên các bảng cũ.
CREATE PROCEDURE #ContellationEnsureKey
    @Table SYSNAME,
    @Constraint SYSNAME,
    @Kind NVARCHAR(20),
    @Columns NVARCHAR(1000),
    @Definition NVARCHAR(2000)
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Obj INT=OBJECT_ID(N'dbo.'+QUOTENAME(@Table),N'U');
    IF @Obj IS NULL RETURN;
    IF @Kind=N'PRIMARY KEY' AND EXISTS(SELECT 1 FROM sys.key_constraints WHERE parent_object_id=@Obj AND type='PK') RETURN;
    IF EXISTS(SELECT 1 FROM sys.key_constraints WHERE parent_object_id=@Obj AND name=@Constraint) RETURN;

    -- Nhận diện index/ràng buộc tương đương có tên khác để không tạo trùng.
    DECLARE @Wanted NVARCHAR(1000)=(SELECT STRING_AGG(CAST(value AS NVARCHAR(MAX)),N',') WITHIN GROUP(ORDER BY CAST([key] AS INT)) FROM OPENJSON(@Columns));
    IF EXISTS (
        SELECT 1 FROM sys.indexes i
        WHERE i.object_id=@Obj AND i.is_unique=1 AND i.has_filter=0
          AND (SELECT STRING_AGG(CAST(c.name AS NVARCHAR(MAX)),N',') WITHIN GROUP(ORDER BY ic.key_ordinal)
               FROM sys.index_columns ic JOIN sys.columns c ON c.object_id=ic.object_id AND c.column_id=ic.column_id
               WHERE ic.object_id=i.object_id AND ic.index_id=i.index_id AND ic.is_included_column=0)=@Wanted
    ) RETURN;

    -- Nếu bảng đã có clustered index thì tạo khóa chính mới dạng nonclustered.
    IF @Kind=N'PRIMARY KEY' AND EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=@Obj AND type=1)
    BEGIN
        SET @Definition=REPLACE(@Definition,N'PRIMARY KEY CLUSTERED',N'PRIMARY KEY NONCLUSTERED');
        IF CHARINDEX(N'NONCLUSTERED',@Definition)=0
            SET @Definition=REPLACE(@Definition,N'PRIMARY KEY',N'PRIMARY KEY NONCLUSTERED');
    END;
    DECLARE @Sql NVARCHAR(MAX)=N'ALTER TABLE [dbo].'+QUOTENAME(@Table)+N' ADD '+@Definition+N';';
    EXEC sys.sp_executesql @Sql;
END;
GO


-- ============================================================================
-- PHẦN 0: ĐỒNG BỘ CÁC VAI TRÒ GỐC SQL SERVER TRONG [HRM]
-- Lý do thêm mới: Khớp tên vai trò với [UserManagement] để cấp quyền trực tiếp
-- trên bảng/thủ tục của [HRM] theo mô hình phân quyền SQL Server.
-- ============================================================================

IF DATABASE_PRINCIPAL_ID(N'db_hrm_sysadmin') IS NULL        CREATE ROLE [db_hrm_sysadmin];
IF DATABASE_PRINCIPAL_ID(N'db_hrm_hr_manager') IS NULL      CREATE ROLE [db_hrm_hr_manager];
IF DATABASE_PRINCIPAL_ID(N'db_hrm_payroll_officer') IS NULL CREATE ROLE [db_hrm_payroll_officer];
IF DATABASE_PRINCIPAL_ID(N'db_hrm_dept_manager') IS NULL    CREATE ROLE [db_hrm_dept_manager];
IF DATABASE_PRINCIPAL_ID(N'db_hrm_team_lead') IS NULL       CREATE ROLE [db_hrm_team_lead];
IF DATABASE_PRINCIPAL_ID(N'db_hrm_employee') IS NULL        CREATE ROLE [db_hrm_employee];
IF DATABASE_PRINCIPAL_ID(N'db_hrm_auditor') IS NULL         CREATE ROLE [db_hrm_auditor];
GO

-- ============================================================================
-- PHẦN 0B: NÂNG CẤP NẾU ĐÃ CHẠY BẢN HRM.sql TRƯỚC (commit ff23a7a)
-- Lý do thêm mới: các bảng được tạo bằng IF OBJECT_ID IS NULL nên nếu DB đã có bảng cũ,
-- thay đổi cấu trúc sẽ không được áp dụng. Khối này chỉ chạy khi phát hiện cấu trúc cũ.
-- ============================================================================

-- Nâng cấp [WorkShift]: bỏ [BreakStartTime]/[BreakEndTime] vì khung giờ đã chuyển sang [WorkShiftSegment].
IF COL_LENGTH(N'dbo.WorkShift', N'BreakStartTime') IS NOT NULL
    ALTER TABLE [dbo].[WorkShift] DROP COLUMN [BreakStartTime];
GO
IF COL_LENGTH(N'dbo.WorkShift', N'BreakEndTime') IS NOT NULL
    ALTER TABLE [dbo].[WorkShift] DROP COLUMN [BreakEndTime];
GO

-- Nâng cấp [ChatConversation]: bỏ [LastMessageAt] vì lấy qua [vw_ChatMessageDetail].
IF COL_LENGTH(N'dbo.ChatConversation', N'LastMessageAt') IS NOT NULL
    ALTER TABLE [dbo].[ChatConversation] DROP COLUMN [LastMessageAt];
GO

-- Nâng cấp [EmployeeAddress] cũ (có cột nhập tay [Province]): chỉ tự chuyển đổi khi bảng CHƯA có dữ liệu,
-- để không làm mất địa chỉ đã nhập; nếu đã có dữ liệu thì dừng và báo cần chuyển đổi thủ công.
IF OBJECT_ID(N'[dbo].[EmployeeAddress]', N'U') IS NOT NULL
   AND COL_LENGTH(N'dbo.EmployeeAddress', N'Province') IS NOT NULL
BEGIN
    IF EXISTS (SELECT 1 FROM [dbo].[EmployeeAddress])
    BEGIN
        RAISERROR(N'[EmployeeAddress] bản cũ đang có dữ liệu nhập tay Tỉnh/Quận/Phường. Hãy sao lưu và chuyển đổi sang [WardId] thủ công trước khi chạy tiếp.', 16, 1);
        SET NOEXEC ON;
    END
    ELSE
    BEGIN
        DROP TABLE [dbo].[EmployeeAddress]; -- Tạo lại ở phần 1 với cấu trúc mới dùng [WardId]
    END
END
GO

-- ============================================================================
-- PHẦN 1: QUẢN LÝ NGƯỜI DÙNG / NHÂN SỰ (EMPLOYEE MANAGEMENT)
-- ============================================================================

-- Chỉnh sửa từ bảng gốc [Department]:
--   - Sửa [DisplayName] từ nchar(10) lên nvarchar(150) vì nchar(10) quá ngắn, bị cắt cụt tên phòng ban tiếng Việt.
--   - Thêm [DepartmentCode], [ParentDepartmentId], [HierarchyLevel], [ManagerEmployeeId], [Description], [UpdateTime]
--     để hỗ trợ cây phòng ban nhiều cấp phục vụ giao To-do Task và phân quyền theo phòng ban.
IF OBJECT_ID(N'[dbo].[Department]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[Department] (
        [Id]                 VARCHAR(10)   NOT NULL,
        [DepartmentCode]     VARCHAR(20)   NULL,
        [DisplayName]        NVARCHAR(150) NOT NULL,
        [ParentDepartmentId] VARCHAR(10)   NULL, -- FK tự tham chiếu tạo cây phòng ban nhiều cấp
        [HierarchyLevel]     TINYINT       NOT NULL CONSTRAINT [DF_Department_Level] DEFAULT (1),
        [ManagerEmployeeId]  VARCHAR(12)   NULL, -- Trưởng phòng ban (gắn FK sau khi tạo EmployeeInformation)
        [Description]        NVARCHAR(500) NULL,
        [CreateTime]         DATETIME      NULL CONSTRAINT [DF_Department_CreateTime] DEFAULT (GETDATE()),
        [UpdateTime]         DATETIME      NULL,
        [UpdateBy]           VARCHAR(12)   NULL,
        [IsDeleted]          BIT           NULL CONSTRAINT [DF_Department_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_Department_1] PRIMARY KEY CLUSTERED ([Id] ASC)
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [Department] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'Department', @Columns=N'[
{"column": "Id", "type": "VARCHAR(10)", "nullable": 0, "mode": "key"},
{"column": "DepartmentCode", "type": "VARCHAR(20)", "nullable": 1, "mode": "normal"},
{"column": "DisplayName", "type": "NVARCHAR(150)", "nullable": 0, "mode": "normal"},
{"column": "ParentDepartmentId", "type": "VARCHAR(10)", "nullable": 1, "mode": "normal", "refTable": "Department", "refColumn": "Id"},
{"column": "HierarchyLevel", "type": "TINYINT", "nullable": 0, "mode": "normal", "default": "(1)", "defaultName": "DF_Department_Level"},
{"column": "ManagerEmployeeId", "type": "VARCHAR(12)", "nullable": 1, "mode": "normal", "refTable": "EmployeeInformation", "refColumn": "Id"},
{"column": "Description", "type": "NVARCHAR(500)", "nullable": 1, "mode": "normal"},
{"column": "CreateTime", "type": "DATETIME", "nullable": 1, "mode": "normal", "default": "(GETDATE())", "defaultName": "DF_Department_CreateTime"},
{"column": "UpdateTime", "type": "DATETIME", "nullable": 1, "mode": "normal"},
{"column": "UpdateBy", "type": "VARCHAR(12)", "nullable": 1, "mode": "normal"},
{"column": "IsDeleted", "type": "BIT", "nullable": 1, "mode": "normal", "default": "(0)", "defaultName": "DF_Department_IsDeleted"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [Department].
EXEC #ContellationEnsureKey @Table=N'Department', @Constraint=N'PK_Department_1', @Kind=N'PRIMARY KEY', @Columns=N'["Id"]', @Definition=N'CONSTRAINT [PK_Department_1] PRIMARY KEY CLUSTERED ([Id] ASC)';
GO

-- Chỉnh sửa: tạo khóa ngoại của [Department] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'Department', @Column=N'ParentDepartmentId', @RefTable=N'Department', @RefColumn=N'Id', @Constraint=N'FK_Department_Parent';
GO


-- Chỉnh sửa từ bảng gốc [CompanyPosition]:
--   - Mở rộng [DisplayName] lên nvarchar(100) và bổ sung [JobTitle] (chức danh), [HierarchyLevel] (cấp bậc 1..10),
--     [ParentPositionId], [Description], [UpdateTime], [IsDeleted] để quản lý rõ chức vụ - chức danh và thứ bậc giao việc.
IF OBJECT_ID(N'[dbo].[CompanyPosition]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[CompanyPosition] (
        [Id]               VARCHAR(10)   NOT NULL,
        [DisplayName]      NVARCHAR(100) NOT NULL, -- Tên chức vụ (vd: Giám đốc, Trưởng phòng, Chuyên viên)
        [JobTitle]         NVARCHAR(100) NULL,     -- Chức danh chuyên môn (vd: Senior .NET Developer, HRBP)
        [HierarchyLevel]   TINYINT       NOT NULL CONSTRAINT [DF_CompanyPosition_Level] DEFAULT (5), -- 1 = Cao nhất
        [ParentPositionId] VARCHAR(10)   NULL,
        [Description]      NVARCHAR(500) NULL,
        [CreateTime]       DATETIME      NULL CONSTRAINT [DF_CompanyPosition_CreateTime] DEFAULT (GETDATE()),
        [UpdateTime]       DATETIME      NULL,
        [UpdateBy]         VARCHAR(12)   NULL,
        [IsDeleted]        BIT           NULL CONSTRAINT [DF_CompanyPosition_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_CompanyPosition_1] PRIMARY KEY CLUSTERED ([Id] ASC)
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [CompanyPosition] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'CompanyPosition', @Columns=N'[
{"column": "Id", "type": "VARCHAR(10)", "nullable": 0, "mode": "key"},
{"column": "DisplayName", "type": "NVARCHAR(100)", "nullable": 0, "mode": "normal"},
{"column": "JobTitle", "type": "NVARCHAR(100)", "nullable": 1, "mode": "normal"},
{"column": "HierarchyLevel", "type": "TINYINT", "nullable": 0, "mode": "normal", "default": "(5)", "defaultName": "DF_CompanyPosition_Level"},
{"column": "ParentPositionId", "type": "VARCHAR(10)", "nullable": 1, "mode": "normal", "refTable": "CompanyPosition", "refColumn": "Id"},
{"column": "Description", "type": "NVARCHAR(500)", "nullable": 1, "mode": "normal"},
{"column": "CreateTime", "type": "DATETIME", "nullable": 1, "mode": "normal", "default": "(GETDATE())", "defaultName": "DF_CompanyPosition_CreateTime"},
{"column": "UpdateTime", "type": "DATETIME", "nullable": 1, "mode": "normal"},
{"column": "UpdateBy", "type": "VARCHAR(12)", "nullable": 1, "mode": "normal"},
{"column": "IsDeleted", "type": "BIT", "nullable": 1, "mode": "normal", "default": "(0)", "defaultName": "DF_CompanyPosition_IsDeleted"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [CompanyPosition].
EXEC #ContellationEnsureKey @Table=N'CompanyPosition', @Constraint=N'PK_CompanyPosition_1', @Kind=N'PRIMARY KEY', @Columns=N'["Id"]', @Definition=N'CONSTRAINT [PK_CompanyPosition_1] PRIMARY KEY CLUSTERED ([Id] ASC)';
GO

-- Chỉnh sửa: tạo khóa ngoại của [CompanyPosition] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'CompanyPosition', @Column=N'ParentPositionId', @RefTable=N'CompanyPosition', @RefColumn=N'Id', @Constraint=N'FK_CompanyPosition_Parent';
GO


-- Chỉnh sửa từ bảng gốc [LevelSalary]:
--   - Bảng gốc chỉ có [Id], [CreateTime], [UpdateBy]; thêm [DisplayName], [BaseSalary], [InsuranceSalary],
--     [AllowanceDefault], [EffectiveFrom], [EffectiveTo], [IsDeleted] để tra cứu bậc lương có hiệu lực theo ngày.
IF OBJECT_ID(N'[dbo].[LevelSalary]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[LevelSalary] (
        [Id]               VARCHAR(10)    NOT NULL,
        [DisplayName]      NVARCHAR(100)  NULL,
        [BaseSalary]       DECIMAL(18, 2) NOT NULL CONSTRAINT [DF_LevelSalary_Base] DEFAULT (0),
        [InsuranceSalary]  DECIMAL(18, 2) NOT NULL CONSTRAINT [DF_LevelSalary_Ins] DEFAULT (0),
        [AllowanceDefault] DECIMAL(18, 2) NOT NULL CONSTRAINT [DF_LevelSalary_Allow] DEFAULT (0),
        [EffectiveFrom]    DATE           NULL,
        [EffectiveTo]      DATE           NULL,
        [CreateTime]       DATETIME       NULL CONSTRAINT [DF_LevelSalary_CreateTime] DEFAULT (GETDATE()),
        [UpdateBy]         VARCHAR(12)    NULL,
        [IsDeleted]        BIT            NULL CONSTRAINT [DF_LevelSalary_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_LevelSalary] PRIMARY KEY CLUSTERED ([Id] ASC)
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [LevelSalary] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'LevelSalary', @Columns=N'[
{"column": "Id", "type": "VARCHAR(10)", "nullable": 0, "mode": "key"},
{"column": "DisplayName", "type": "NVARCHAR(100)", "nullable": 1, "mode": "normal"},
{"column": "BaseSalary", "type": "DECIMAL(18, 2)", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_LevelSalary_Base"},
{"column": "InsuranceSalary", "type": "DECIMAL(18, 2)", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_LevelSalary_Ins"},
{"column": "AllowanceDefault", "type": "DECIMAL(18, 2)", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_LevelSalary_Allow"},
{"column": "EffectiveFrom", "type": "DATE", "nullable": 1, "mode": "normal"},
{"column": "EffectiveTo", "type": "DATE", "nullable": 1, "mode": "normal"},
{"column": "CreateTime", "type": "DATETIME", "nullable": 1, "mode": "normal", "default": "(GETDATE())", "defaultName": "DF_LevelSalary_CreateTime"},
{"column": "UpdateBy", "type": "VARCHAR(12)", "nullable": 1, "mode": "normal"},
{"column": "IsDeleted", "type": "BIT", "nullable": 1, "mode": "normal", "default": "(0)", "defaultName": "DF_LevelSalary_IsDeleted"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [LevelSalary].
EXEC #ContellationEnsureKey @Table=N'LevelSalary', @Constraint=N'PK_LevelSalary', @Kind=N'PRIMARY KEY', @Columns=N'["Id"]', @Definition=N'CONSTRAINT [PK_LevelSalary] PRIMARY KEY CLUSTERED ([Id] ASC)';
GO


-- Chỉnh sửa từ bảng gốc [EmployeeInformation]:
--   - Giữ nguyên toàn bộ cột gốc ([Id], [DisplayName], [Birthday], [Gender], [IdDepartment], [Address], [IdLevelSalary], [UpdateBy], [CreateTime]).
--   - Thêm [UserId] liên kết 1-1 với [UserManagement].[dbo].[Users], bổ sung CCCD/CMND, MST TNCN, số sổ BHXH,
--     số người phụ thuộc (phục vụ giảm trừ gia cảnh thuế TNCN VN), tài khoản ngân hàng, quản lý trực tiếp và trạng thái làm việc.
IF OBJECT_ID(N'[dbo].[EmployeeInformation]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[EmployeeInformation] (
        [Id]                  VARCHAR(12)      NOT NULL,
        [UserId]              UNIQUEIDENTIFIER NULL, -- Liên kết 1-1 tới [UserManagement].[dbo].[Users].[UserId]
        [DisplayName]         NVARCHAR(100)    NOT NULL, -- Mở rộng từ 50 lên 100 cho họ tên tiếng Việt đầy đủ
        [FirstName]           NVARCHAR(50)     NULL,
        [LastName]            NVARCHAR(50)     NULL,
        [Birthday]            DATE             NULL,
        [Gender]              BIT              NULL, -- 1 = Nam, 0 = Nữ
        [MaritalStatus]       NVARCHAR(30)     NULL, -- Độc thân, Đã kết hôn, ...
        [Nationality]         NVARCHAR(60)     NULL CONSTRAINT [DF_EmpInfo_Nationality] DEFAULT (N'Việt Nam'),
        [CitizenId]           VARCHAR(20)      NULL, -- Số CCCD / CMND
        [CitizenIdIssueDate]  DATE             NULL,
        [CitizenIdIssuePlace] NVARCHAR(150)    NULL,
        [TaxCode]             VARCHAR(20)      NULL, -- Mã số thuế TNCN cá nhân
        [SocialInsuranceNo]   VARCHAR(20)      NULL, -- Mã số sổ BHXH
        [DependentCount]      INT              NOT NULL CONSTRAINT [DF_EmpInfo_DependentCount] DEFAULT (0), -- Số người phụ thuộc giảm trừ gia cảnh
        [BankName]            NVARCHAR(100)    NULL,
        [BankAccountNo]       VARCHAR(30)      NULL,
        [BankBranch]          NVARCHAR(100)    NULL,
        [AvatarUrl]           NVARCHAR(300)    NULL,
        [IdDepartment]        VARCHAR(10)      NULL,
        [IdPosition]          VARCHAR(10)      NULL, -- Chức vụ hiện tại chính
        [DirectManagerId]     VARCHAR(12)      NULL, -- Quản lý trực tiếp (cây phân cấp quản lý)
        [Address]             NVARCHAR(220)    NULL, -- Giữ lại cột gốc làm địa chỉ hiển thị nhanh
        [IdLevelSalary]       VARCHAR(10)      NULL,
        [HireDate]            DATE             NULL,
        [ProbationEndDate]    DATE             NULL,
        [ResignDate]          DATE             NULL,
        [EmploymentStatus]    VARCHAR(20)      NOT NULL CONSTRAINT [DF_EmpInfo_Status] DEFAULT ('Active'), -- Probation, Active, OnLeave, Resigned
        [UpdateBy]            VARCHAR(12)      NULL,
        [CreateTime]          DATETIME         NULL CONSTRAINT [DF_EmpInfo_CreateTime] DEFAULT (GETDATE()),
        [UpdateTime]          DATETIME         NULL,
        [IsDeleted]           BIT              NOT NULL CONSTRAINT [DF_EmpInfo_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_EmployeeInformation_1] PRIMARY KEY CLUSTERED ([Id] ASC),
        CONSTRAINT [CK_EmployeeInformation_Status]      CHECK ([EmploymentStatus] IN ('Probation', 'Active', 'OnLeave', 'Resigned')),
        CONSTRAINT [CK_EmployeeInformation_Dependents]  CHECK ([DependentCount] >= 0)
    );


END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [EmployeeInformation] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'EmployeeInformation', @Columns=N'[
{"column": "Id", "type": "VARCHAR(12)", "nullable": 0, "mode": "key"},
{"column": "UserId", "type": "UNIQUEIDENTIFIER", "nullable": 1, "mode": "normal"},
{"column": "DisplayName", "type": "NVARCHAR(100)", "nullable": 0, "mode": "normal"},
{"column": "FirstName", "type": "NVARCHAR(50)", "nullable": 1, "mode": "normal"},
{"column": "LastName", "type": "NVARCHAR(50)", "nullable": 1, "mode": "normal"},
{"column": "Birthday", "type": "DATE", "nullable": 1, "mode": "normal"},
{"column": "Gender", "type": "BIT", "nullable": 1, "mode": "normal"},
{"column": "MaritalStatus", "type": "NVARCHAR(30)", "nullable": 1, "mode": "normal"},
{"column": "Nationality", "type": "NVARCHAR(60)", "nullable": 1, "mode": "normal", "default": "(N''Việt Nam'')", "defaultName": "DF_EmpInfo_Nationality"},
{"column": "CitizenId", "type": "VARCHAR(20)", "nullable": 1, "mode": "normal"},
{"column": "CitizenIdIssueDate", "type": "DATE", "nullable": 1, "mode": "normal"},
{"column": "CitizenIdIssuePlace", "type": "NVARCHAR(150)", "nullable": 1, "mode": "normal"},
{"column": "TaxCode", "type": "VARCHAR(20)", "nullable": 1, "mode": "normal"},
{"column": "SocialInsuranceNo", "type": "VARCHAR(20)", "nullable": 1, "mode": "normal"},
{"column": "DependentCount", "type": "INT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_EmpInfo_DependentCount"},
{"column": "BankName", "type": "NVARCHAR(100)", "nullable": 1, "mode": "normal"},
{"column": "BankAccountNo", "type": "VARCHAR(30)", "nullable": 1, "mode": "normal"},
{"column": "BankBranch", "type": "NVARCHAR(100)", "nullable": 1, "mode": "normal"},
{"column": "AvatarUrl", "type": "NVARCHAR(300)", "nullable": 1, "mode": "normal"},
{"column": "IdDepartment", "type": "VARCHAR(10)", "nullable": 1, "mode": "normal", "refTable": "Department", "refColumn": "Id"},
{"column": "IdPosition", "type": "VARCHAR(10)", "nullable": 1, "mode": "normal", "refTable": "CompanyPosition", "refColumn": "Id"},
{"column": "DirectManagerId", "type": "VARCHAR(12)", "nullable": 1, "mode": "normal", "refTable": "EmployeeInformation", "refColumn": "Id"},
{"column": "Address", "type": "NVARCHAR(220)", "nullable": 1, "mode": "normal"},
{"column": "IdLevelSalary", "type": "VARCHAR(10)", "nullable": 1, "mode": "normal", "refTable": "LevelSalary", "refColumn": "Id"},
{"column": "HireDate", "type": "DATE", "nullable": 1, "mode": "normal"},
{"column": "ProbationEndDate", "type": "DATE", "nullable": 1, "mode": "normal"},
{"column": "ResignDate", "type": "DATE", "nullable": 1, "mode": "normal"},
{"column": "EmploymentStatus", "type": "VARCHAR(20)", "nullable": 0, "mode": "normal", "default": "(''Active'')", "defaultName": "DF_EmpInfo_Status"},
{"column": "UpdateBy", "type": "VARCHAR(12)", "nullable": 1, "mode": "normal"},
{"column": "CreateTime", "type": "DATETIME", "nullable": 1, "mode": "normal", "default": "(GETDATE())", "defaultName": "DF_EmpInfo_CreateTime"},
{"column": "UpdateTime", "type": "DATETIME", "nullable": 1, "mode": "normal"},
{"column": "IsDeleted", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_EmpInfo_IsDeleted"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [EmployeeInformation].
EXEC #ContellationEnsureKey @Table=N'EmployeeInformation', @Constraint=N'PK_EmployeeInformation_1', @Kind=N'PRIMARY KEY', @Columns=N'["Id"]', @Definition=N'CONSTRAINT [PK_EmployeeInformation_1] PRIMARY KEY CLUSTERED ([Id] ASC)';
GO

-- Chỉnh sửa: tạo khóa ngoại của [EmployeeInformation] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'EmployeeInformation', @Column=N'IdDepartment', @RefTable=N'Department', @RefColumn=N'Id', @Constraint=N'FK_EmployeeInformation_Department';
EXEC #ContellationEnsureForeignKey @Table=N'EmployeeInformation', @Column=N'IdPosition', @RefTable=N'CompanyPosition', @RefColumn=N'Id', @Constraint=N'FK_EmployeeInformation_Position';
EXEC #ContellationEnsureForeignKey @Table=N'EmployeeInformation', @Column=N'IdLevelSalary', @RefTable=N'LevelSalary', @RefColumn=N'Id', @Constraint=N'FK_EmployeeInformation_LevelSalary';
EXEC #ContellationEnsureForeignKey @Table=N'EmployeeInformation', @Column=N'DirectManagerId', @RefTable=N'EmployeeInformation', @RefColumn=N'Id', @Constraint=N'FK_EmployeeInformation_Manager';
GO

-- Chỉnh sửa: tạo index cả khi [EmployeeInformation] đã tồn tại, nếu index trước đó chưa được tạo.
EXEC #ContellationEnsureIndex @Table=N'EmployeeInformation', @Index=N'UX_EmployeeInformation_UserId', @Sql=N'CREATE UNIQUE NONCLUSTERED INDEX [UX_EmployeeInformation_UserId] ON [dbo].[EmployeeInformation] ([UserId]) WHERE [UserId] IS NOT NULL AND [IsDeleted] = 0;';
EXEC #ContellationEnsureIndex @Table=N'EmployeeInformation', @Index=N'UX_EmployeeInformation_CitizenId', @Sql=N'CREATE UNIQUE NONCLUSTERED INDEX [UX_EmployeeInformation_CitizenId] ON [dbo].[EmployeeInformation] ([CitizenId]) WHERE [CitizenId] IS NOT NULL AND [IsDeleted] = 0;';
GO


-- Thêm mới: Bổ sung khóa ngoại [Department].[ManagerEmployeeId] -> [EmployeeInformation].[Id] sau khi cả 2 bảng đã tạo.
-- Chỉnh sửa: kiểm tra kiểu thực tế và chỉ bổ sung khóa ngoại khi chưa có.
EXEC #ContellationEnsureForeignKey @Table=N'Department', @Column=N'ManagerEmployeeId', @RefTable=N'EmployeeInformation', @RefColumn=N'Id', @Constraint=N'FK_Department_ManagerEmployee';
GO

-- Thêm mới: Bảng [EmployeeContact] quản lý thông tin liên hệ chi tiết (cá nhân, công việc và người liên hệ khẩn cấp).
IF OBJECT_ID(N'[dbo].[EmployeeContact]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[EmployeeContact] (
        [ContactId]             INT           IDENTITY(1,1) NOT NULL,
        [IdEmployee]            VARCHAR(12)   NOT NULL,
        [PersonalPhone]         VARCHAR(20)   NULL,
        [WorkPhone]             VARCHAR(20)   NULL,
        [PersonalEmail]         NVARCHAR(150) NULL,
        [WorkEmail]             NVARCHAR(150) NULL,
        [ZaloOrChatHandle]      NVARCHAR(100) NULL,
        [EmergencyContactName]  NVARCHAR(100) NULL,
        [EmergencyRelationship] NVARCHAR(50)  NULL,
        [EmergencyPhone]        VARCHAR(20)   NULL,
        [IsPrimary]             BIT           NOT NULL CONSTRAINT [DF_EmpContact_IsPrimary] DEFAULT (1),
        [CreateTime]            DATETIME      NOT NULL CONSTRAINT [DF_EmpContact_CreateTime] DEFAULT (GETDATE()),
        [UpdateTime]            DATETIME      NULL,
        [UpdateBy]              VARCHAR(12)   NULL,
        [IsDeleted]             BIT           NOT NULL CONSTRAINT [DF_EmpContact_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_EmployeeContact] PRIMARY KEY CLUSTERED ([ContactId] ASC)
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [EmployeeContact] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'EmployeeContact', @Columns=N'[
{"column": "ContactId", "type": "INT IDENTITY(1,1) NOT NULL", "nullable": 0, "mode": "identity"},
{"column": "IdEmployee", "type": "VARCHAR(12)", "nullable": 0, "mode": "normal", "refTable": "EmployeeInformation", "refColumn": "Id"},
{"column": "PersonalPhone", "type": "VARCHAR(20)", "nullable": 1, "mode": "normal"},
{"column": "WorkPhone", "type": "VARCHAR(20)", "nullable": 1, "mode": "normal"},
{"column": "PersonalEmail", "type": "NVARCHAR(150)", "nullable": 1, "mode": "normal"},
{"column": "WorkEmail", "type": "NVARCHAR(150)", "nullable": 1, "mode": "normal"},
{"column": "ZaloOrChatHandle", "type": "NVARCHAR(100)", "nullable": 1, "mode": "normal"},
{"column": "EmergencyContactName", "type": "NVARCHAR(100)", "nullable": 1, "mode": "normal"},
{"column": "EmergencyRelationship", "type": "NVARCHAR(50)", "nullable": 1, "mode": "normal"},
{"column": "EmergencyPhone", "type": "VARCHAR(20)", "nullable": 1, "mode": "normal"},
{"column": "IsPrimary", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(1)", "defaultName": "DF_EmpContact_IsPrimary"},
{"column": "CreateTime", "type": "DATETIME", "nullable": 0, "mode": "normal", "default": "(GETDATE())", "defaultName": "DF_EmpContact_CreateTime"},
{"column": "UpdateTime", "type": "DATETIME", "nullable": 1, "mode": "normal"},
{"column": "UpdateBy", "type": "VARCHAR(12)", "nullable": 1, "mode": "normal"},
{"column": "IsDeleted", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_EmpContact_IsDeleted"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [EmployeeContact].
EXEC #ContellationEnsureKey @Table=N'EmployeeContact', @Constraint=N'PK_EmployeeContact', @Kind=N'PRIMARY KEY', @Columns=N'["ContactId"]', @Definition=N'CONSTRAINT [PK_EmployeeContact] PRIMARY KEY CLUSTERED ([ContactId] ASC)';
GO

-- Chỉnh sửa: tạo khóa ngoại của [EmployeeContact] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'EmployeeContact', @Column=N'IdEmployee', @RefTable=N'EmployeeInformation', @RefColumn=N'Id', @Constraint=N'FK_EmployeeContact_Employee';
GO


-- Thêm mới (tinh gọn theo góp ý của người dùng): 3 bảng danh mục hành chính Việt Nam [VnProvince] -> [VnDistrict] -> [VnWard]
-- nối với nhau bằng PK/FK, thay cho việc nhập tay tên Tỉnh/Quận/Phường dạng chuỗi ở [EmployeeAddress].
IF OBJECT_ID(N'[dbo].[VnProvince]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[VnProvince] (
        [Id]                 INT           IDENTITY(1,1) NOT NULL,
        [Code]               VARCHAR(3)    NOT NULL, -- Mã tỉnh/thành chính thức (01..96)
        [Name]               NVARCHAR(100) NOT NULL,
        [AdministrativeType] NVARCHAR(30)  NOT NULL, -- Thành phố Trung ương / Tỉnh
        CONSTRAINT [PK_VnProvince] PRIMARY KEY CLUSTERED ([Id] ASC),
        CONSTRAINT [UQ_VnProvince_Code] UNIQUE ([Code]),
        CONSTRAINT [CK_VnProvince_Type] CHECK ([AdministrativeType] IN (N'Thành phố Trung ương', N'Tỉnh'))
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [VnProvince] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'VnProvince', @Columns=N'[
{"column": "Id", "type": "INT IDENTITY(1,1) NOT NULL", "nullable": 0, "mode": "identity"},
{"column": "Code", "type": "VARCHAR(3)", "nullable": 0, "mode": "normal"},
{"column": "Name", "type": "NVARCHAR(100)", "nullable": 0, "mode": "normal"},
{"column": "AdministrativeType", "type": "NVARCHAR(30)", "nullable": 0, "mode": "normal"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [VnProvince].
EXEC #ContellationEnsureKey @Table=N'VnProvince', @Constraint=N'PK_VnProvince', @Kind=N'PRIMARY KEY', @Columns=N'["Id"]', @Definition=N'CONSTRAINT [PK_VnProvince] PRIMARY KEY CLUSTERED ([Id] ASC)';
EXEC #ContellationEnsureKey @Table=N'VnProvince', @Constraint=N'UQ_VnProvince_Code', @Kind=N'UNIQUE', @Columns=N'["Code"]', @Definition=N'CONSTRAINT [UQ_VnProvince_Code] UNIQUE ([Code])';
GO


IF OBJECT_ID(N'[dbo].[VnDistrict]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[VnDistrict] (
        [Id]         INT           IDENTITY(1,1) NOT NULL,
        [ProvinceId] INT           NOT NULL, -- FK -> [VnProvince].[Id]
        [Code]       VARCHAR(5)    NOT NULL, -- Mã quận/huyện chính thức
        [Name]       NVARCHAR(100) NOT NULL,
        CONSTRAINT [PK_VnDistrict] PRIMARY KEY CLUSTERED ([Id] ASC),
        CONSTRAINT [UQ_VnDistrict_Code] UNIQUE ([Code])
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [VnDistrict] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'VnDistrict', @Columns=N'[
{"column": "Id", "type": "INT IDENTITY(1,1) NOT NULL", "nullable": 0, "mode": "identity"},
{"column": "ProvinceId", "type": "INT", "nullable": 0, "mode": "normal", "refTable": "VnProvince", "refColumn": "Id"},
{"column": "Code", "type": "VARCHAR(5)", "nullable": 0, "mode": "normal"},
{"column": "Name", "type": "NVARCHAR(100)", "nullable": 0, "mode": "normal"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [VnDistrict].
EXEC #ContellationEnsureKey @Table=N'VnDistrict', @Constraint=N'PK_VnDistrict', @Kind=N'PRIMARY KEY', @Columns=N'["Id"]', @Definition=N'CONSTRAINT [PK_VnDistrict] PRIMARY KEY CLUSTERED ([Id] ASC)';
EXEC #ContellationEnsureKey @Table=N'VnDistrict', @Constraint=N'UQ_VnDistrict_Code', @Kind=N'UNIQUE', @Columns=N'["Code"]', @Definition=N'CONSTRAINT [UQ_VnDistrict_Code] UNIQUE ([Code])';
GO

-- Chỉnh sửa: tạo khóa ngoại của [VnDistrict] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'VnDistrict', @Column=N'ProvinceId', @RefTable=N'VnProvince', @RefColumn=N'Id', @Constraint=N'FK_VnDistrict_Province';
GO

-- Chỉnh sửa: tạo index cả khi [VnDistrict] đã tồn tại, nếu index trước đó chưa được tạo.
EXEC #ContellationEnsureIndex @Table=N'VnDistrict', @Index=N'IX_VnDistrict_ProvinceId', @Sql=N'CREATE NONCLUSTERED INDEX [IX_VnDistrict_ProvinceId] ON [dbo].[VnDistrict] ([ProvinceId]);';
GO


IF OBJECT_ID(N'[dbo].[VnWard]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[VnWard] (
        [Id]         INT           IDENTITY(1,1) NOT NULL,
        [DistrictId] INT           NOT NULL, -- FK -> [VnDistrict].[Id]
        [Code]       VARCHAR(6)    NOT NULL, -- Mã phường/xã chính thức
        [Name]       NVARCHAR(100) NOT NULL,
        CONSTRAINT [PK_VnWard] PRIMARY KEY CLUSTERED ([Id] ASC),
        CONSTRAINT [UQ_VnWard_Code] UNIQUE ([Code])
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [VnWard] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'VnWard', @Columns=N'[
{"column": "Id", "type": "INT IDENTITY(1,1) NOT NULL", "nullable": 0, "mode": "identity"},
{"column": "DistrictId", "type": "INT", "nullable": 0, "mode": "normal", "refTable": "VnDistrict", "refColumn": "Id"},
{"column": "Code", "type": "VARCHAR(6)", "nullable": 0, "mode": "normal"},
{"column": "Name", "type": "NVARCHAR(100)", "nullable": 0, "mode": "normal"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [VnWard].
EXEC #ContellationEnsureKey @Table=N'VnWard', @Constraint=N'PK_VnWard', @Kind=N'PRIMARY KEY', @Columns=N'["Id"]', @Definition=N'CONSTRAINT [PK_VnWard] PRIMARY KEY CLUSTERED ([Id] ASC)';
EXEC #ContellationEnsureKey @Table=N'VnWard', @Constraint=N'UQ_VnWard_Code', @Kind=N'UNIQUE', @Columns=N'["Code"]', @Definition=N'CONSTRAINT [UQ_VnWard_Code] UNIQUE ([Code])';
GO

-- Chỉnh sửa: tạo khóa ngoại của [VnWard] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'VnWard', @Column=N'DistrictId', @RefTable=N'VnDistrict', @RefColumn=N'Id', @Constraint=N'FK_VnWard_District';
GO

-- Chỉnh sửa: tạo index cả khi [VnWard] đã tồn tại, nếu index trước đó chưa được tạo.
EXEC #ContellationEnsureIndex @Table=N'VnWard', @Index=N'IX_VnWard_DistrictId', @Sql=N'CREATE NONCLUSTERED INDEX [IX_VnWard_DistrictId] ON [dbo].[VnWard] ([DistrictId]);';
GO


-- Chỉnh sửa bảng [EmployeeAddress] (thêm ở bản trước, chưa có dữ liệu thật):
--   - Bỏ 3 cột nhập tay [Province], [District], [Ward] vì trùng lặp, dễ sai chính tả; thay bằng duy nhất [WardId]
--     (FK -> [VnWard]) để suy ra Quận/Huyện và Tỉnh/Thành qua [vw_EmployeeAddressDetail] theo đúng góp ý của người dùng.
--   - Bỏ [UpdateTime], [UpdateBy], [IsDeleted] để bảng gọn, chỉ giữ khóa chính, khóa ngoại và dữ liệu cốt lõi.
--   - Giữ tên khóa [AddressId] và [IdEmployee] theo quy ước đặt tên sẵn có của HRM (thay cho Id/EmployeeId) để đồng bộ với các bảng khác.
IF OBJECT_ID(N'[dbo].[EmployeeAddress]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[EmployeeAddress] (
        [AddressId]     INT           IDENTITY(1,1) NOT NULL,
        [IdEmployee]    VARCHAR(12)   NOT NULL, -- FK -> [EmployeeInformation].[Id]
        [AddressType]   VARCHAR(20)   NOT NULL, -- Permanent (Thường trú), Temporary (Tạm trú), Hometown (Quê quán)
        [WardId]        INT           NOT NULL, -- FK -> [VnWard].[Id]; Quận/Huyện & Tỉnh/Thành lấy qua View
        [StreetAddress] NVARCHAR(250) NOT NULL, -- Số nhà, tên đường
        [IsPrimary]     BIT           NOT NULL CONSTRAINT [DF_EmpAddress_IsPrimary] DEFAULT (0),
        [CreateTime]    DATETIME      NOT NULL CONSTRAINT [DF_EmpAddress_CreateTime] DEFAULT (GETDATE()),
        CONSTRAINT [PK_EmployeeAddress] PRIMARY KEY CLUSTERED ([AddressId] ASC),
        CONSTRAINT [CK_EmployeeAddress_Type] CHECK ([AddressType] IN ('Permanent', 'Temporary', 'Hometown'))
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [EmployeeAddress] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'EmployeeAddress', @Columns=N'[
{"column": "AddressId", "type": "INT IDENTITY(1,1) NOT NULL", "nullable": 0, "mode": "identity"},
{"column": "IdEmployee", "type": "VARCHAR(12)", "nullable": 0, "mode": "normal", "refTable": "EmployeeInformation", "refColumn": "Id"},
{"column": "AddressType", "type": "VARCHAR(20)", "nullable": 0, "mode": "normal"},
{"column": "WardId", "type": "INT", "nullable": 0, "mode": "normal", "refTable": "VnWard", "refColumn": "Id"},
{"column": "StreetAddress", "type": "NVARCHAR(250)", "nullable": 0, "mode": "normal"},
{"column": "IsPrimary", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_EmpAddress_IsPrimary"},
{"column": "CreateTime", "type": "DATETIME", "nullable": 0, "mode": "normal", "default": "(GETDATE())", "defaultName": "DF_EmpAddress_CreateTime"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [EmployeeAddress].
EXEC #ContellationEnsureKey @Table=N'EmployeeAddress', @Constraint=N'PK_EmployeeAddress', @Kind=N'PRIMARY KEY', @Columns=N'["AddressId"]', @Definition=N'CONSTRAINT [PK_EmployeeAddress] PRIMARY KEY CLUSTERED ([AddressId] ASC)';
GO

-- Chỉnh sửa: tạo khóa ngoại của [EmployeeAddress] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'EmployeeAddress', @Column=N'IdEmployee', @RefTable=N'EmployeeInformation', @RefColumn=N'Id', @Constraint=N'FK_EmployeeAddress_Employee';
EXEC #ContellationEnsureForeignKey @Table=N'EmployeeAddress', @Column=N'WardId', @RefTable=N'VnWard', @RefColumn=N'Id', @Constraint=N'FK_EmployeeAddress_Ward';
GO

-- Chỉnh sửa: tạo index cả khi [EmployeeAddress] đã tồn tại, nếu index trước đó chưa được tạo.
EXEC #ContellationEnsureIndex @Table=N'EmployeeAddress', @Index=N'IX_EmployeeAddress_Employee', @Sql=N'CREATE NONCLUSTERED INDEX [IX_EmployeeAddress_Employee] ON [dbo].[EmployeeAddress] ([IdEmployee], [AddressType]);';
GO


-- Chỉnh sửa từ bảng gốc [Education]:
--   - Bổ sung khóa ngoại [FK_Education_EmployeeInformation] (bản gốc bị thiếu) và các cột trình độ/xếp loại/tệp bằng cấp.
IF OBJECT_ID(N'[dbo].[Education]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[Education] (
        [IsOnly]         INT           NOT NULL,
        [IdEmployee]     VARCHAR(12)   NOT NULL,
        [CollegenName]   NVARCHAR(150) NULL, -- Mở rộng từ 50 lên 150 cho tên trường ĐH/CĐ đầy đủ
        [Major]          NVARCHAR(100) NULL,
        [DegreeLevel]    NVARCHAR(50)  NULL, -- Thêm mới: Trung cấp, Cao đẳng, Đại học, Thạc sĩ, Tiến sĩ
        [Grade]          NVARCHAR(50)  NULL, -- Thêm mới: Xuất sắc, Giỏi, Khá, Trung bình
        [GraduationYear] SMALLINT      NULL, -- Thêm mới: Năm tốt nghiệp
        [AttachmentUrl]  NVARCHAR(300) NULL, -- Thêm mới: Bản scan bằng cấp
        [StartDate]      DATE          NULL,
        [EndDate]        DATE          NULL,
        [OrderIndex]     INT           NULL,
        [IsDeleted]      BIT           NULL CONSTRAINT [DF_Education_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_Education] PRIMARY KEY CLUSTERED ([IsOnly] ASC, [IdEmployee] ASC)
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [Education] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'Education', @Columns=N'[
{"column": "IsOnly", "type": "INT", "nullable": 0, "mode": "key"},
{"column": "IdEmployee", "type": "VARCHAR(12)", "nullable": 0, "mode": "key", "refTable": "EmployeeInformation", "refColumn": "Id"},
{"column": "CollegenName", "type": "NVARCHAR(150)", "nullable": 1, "mode": "normal"},
{"column": "Major", "type": "NVARCHAR(100)", "nullable": 1, "mode": "normal"},
{"column": "DegreeLevel", "type": "NVARCHAR(50)", "nullable": 1, "mode": "normal"},
{"column": "Grade", "type": "NVARCHAR(50)", "nullable": 1, "mode": "normal"},
{"column": "GraduationYear", "type": "SMALLINT", "nullable": 1, "mode": "normal"},
{"column": "AttachmentUrl", "type": "NVARCHAR(300)", "nullable": 1, "mode": "normal"},
{"column": "StartDate", "type": "DATE", "nullable": 1, "mode": "normal"},
{"column": "EndDate", "type": "DATE", "nullable": 1, "mode": "normal"},
{"column": "OrderIndex", "type": "INT", "nullable": 1, "mode": "normal"},
{"column": "IsDeleted", "type": "BIT", "nullable": 1, "mode": "normal", "default": "(0)", "defaultName": "DF_Education_IsDeleted"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [Education].
EXEC #ContellationEnsureKey @Table=N'Education', @Constraint=N'PK_Education', @Kind=N'PRIMARY KEY', @Columns=N'["IsOnly","IdEmployee"]', @Definition=N'CONSTRAINT [PK_Education] PRIMARY KEY CLUSTERED ([IsOnly] ASC, [IdEmployee] ASC)';
GO

-- Chỉnh sửa: tạo khóa ngoại của [Education] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'Education', @Column=N'IdEmployee', @RefTable=N'EmployeeInformation', @RefColumn=N'Id', @Constraint=N'FK_Education_EmployeeInformation';
GO


-- Chỉnh sửa từ bảng gốc [Catificate]:
--   - Giữ nguyên tên bảng [Catificate] để không làm gãy code cũ đang truy vấn bảng này.
--   - Bổ sung khóa ngoại [FK_Catificate_EmployeeInformation] (bản gốc bị thiếu), mã chứng chỉ, điểm/xếp hạng và tệp đính kèm.
IF OBJECT_ID(N'[dbo].[Catificate]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[Catificate] (
        [IdEmployee]      VARCHAR(12)   NOT NULL,
        [IsOnly]          INT           NOT NULL,
        [DisplayName]     NVARCHAR(150) NOT NULL, -- Mở rộng từ 50 lên 150
        [CertificateCode] VARCHAR(50)   NULL,     -- Thêm mới: Mã số chứng chỉ
        [Provider]        NVARCHAR(150) NULL,     -- Mở rộng từ 50 lên 150
        [ScoreOrRank]     NVARCHAR(50)  NULL,     -- Thêm mới: Điểm số / Hạng chứng chỉ (vd: IELTS 7.5, AWS SAA)
        [AttachmentUrl]   NVARCHAR(300) NULL,     -- Thêm mới: Bản scan chứng chỉ
        [StartDate]       DATE          NULL,
        [EndDate]         DATE          NULL,
        [OrderIndex]      INT           NULL,
        [IsDeleted]       BIT           NULL CONSTRAINT [DF_Catificate_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_Catificate] PRIMARY KEY CLUSTERED ([IdEmployee] ASC, [IsOnly] ASC)
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [Catificate] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'Catificate', @Columns=N'[
{"column": "IdEmployee", "type": "VARCHAR(12)", "nullable": 0, "mode": "key", "refTable": "EmployeeInformation", "refColumn": "Id"},
{"column": "IsOnly", "type": "INT", "nullable": 0, "mode": "key"},
{"column": "DisplayName", "type": "NVARCHAR(150)", "nullable": 0, "mode": "normal"},
{"column": "CertificateCode", "type": "VARCHAR(50)", "nullable": 1, "mode": "normal"},
{"column": "Provider", "type": "NVARCHAR(150)", "nullable": 1, "mode": "normal"},
{"column": "ScoreOrRank", "type": "NVARCHAR(50)", "nullable": 1, "mode": "normal"},
{"column": "AttachmentUrl", "type": "NVARCHAR(300)", "nullable": 1, "mode": "normal"},
{"column": "StartDate", "type": "DATE", "nullable": 1, "mode": "normal"},
{"column": "EndDate", "type": "DATE", "nullable": 1, "mode": "normal"},
{"column": "OrderIndex", "type": "INT", "nullable": 1, "mode": "normal"},
{"column": "IsDeleted", "type": "BIT", "nullable": 1, "mode": "normal", "default": "(0)", "defaultName": "DF_Catificate_IsDeleted"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [Catificate].
EXEC #ContellationEnsureKey @Table=N'Catificate', @Constraint=N'PK_Catificate', @Kind=N'PRIMARY KEY', @Columns=N'["IdEmployee","IsOnly"]', @Definition=N'CONSTRAINT [PK_Catificate] PRIMARY KEY CLUSTERED ([IdEmployee] ASC, [IsOnly] ASC)';
GO

-- Chỉnh sửa: tạo khóa ngoại của [Catificate] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'Catificate', @Column=N'IdEmployee', @RefTable=N'EmployeeInformation', @RefColumn=N'Id', @Constraint=N'FK_Catificate_EmployeeInformation';
GO


-- Chỉnh sửa từ bảng gốc [WorkHistory]:
--   - Bản gốc bị thiếu Primary Key và Foreign Key; thêm [PK_WorkHistory] và [FK_WorkHistory_EmployeeInformation].
--   - Giữ nguyên tên cột gốc [Postition], [CompaynyName] (mở rộng độ dài) để tương thích ngược, bổ sung mô tả công việc,
--     lý do nghỉ việc và thông tin người tham chiếu.
IF OBJECT_ID(N'[dbo].[WorkHistory]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[WorkHistory] (
        [IdEmployee]       VARCHAR(12)    NOT NULL,
        [IsOnly]           INT            NOT NULL,
        [Postition]        NVARCHAR(100)  NULL,
        [CompaynyName]     NVARCHAR(150)  NULL,
        [JobDescription]   NVARCHAR(1000) NULL, -- Thêm mới: Mô tả công việc đã đảm nhiệm
        [ReasonForLeaving] NVARCHAR(300)  NULL, -- Thêm mới: Lý do nghỉ việc
        [ReferenceName]    NVARCHAR(100)  NULL, -- Thêm mới: Người tham chiếu
        [ReferencePhone]   VARCHAR(20)    NULL, -- Thêm mới: SĐT người tham chiếu
        [StartDate]        DATE           NULL,
        [EndDate]          DATE           NULL,
        [OrderIndex]       INT            NULL,
        [IsDeleted]        BIT            NULL CONSTRAINT [DF_WorkHistory_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_WorkHistory] PRIMARY KEY CLUSTERED ([IdEmployee] ASC, [IsOnly] ASC)
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [WorkHistory] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'WorkHistory', @Columns=N'[
{"column": "IdEmployee", "type": "VARCHAR(12)", "nullable": 0, "mode": "key", "refTable": "EmployeeInformation", "refColumn": "Id"},
{"column": "IsOnly", "type": "INT", "nullable": 0, "mode": "key"},
{"column": "Postition", "type": "NVARCHAR(100)", "nullable": 1, "mode": "normal"},
{"column": "CompaynyName", "type": "NVARCHAR(150)", "nullable": 1, "mode": "normal"},
{"column": "JobDescription", "type": "NVARCHAR(1000)", "nullable": 1, "mode": "normal"},
{"column": "ReasonForLeaving", "type": "NVARCHAR(300)", "nullable": 1, "mode": "normal"},
{"column": "ReferenceName", "type": "NVARCHAR(100)", "nullable": 1, "mode": "normal"},
{"column": "ReferencePhone", "type": "VARCHAR(20)", "nullable": 1, "mode": "normal"},
{"column": "StartDate", "type": "DATE", "nullable": 1, "mode": "normal"},
{"column": "EndDate", "type": "DATE", "nullable": 1, "mode": "normal"},
{"column": "OrderIndex", "type": "INT", "nullable": 1, "mode": "normal"},
{"column": "IsDeleted", "type": "BIT", "nullable": 1, "mode": "normal", "default": "(0)", "defaultName": "DF_WorkHistory_IsDeleted"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [WorkHistory].
EXEC #ContellationEnsureKey @Table=N'WorkHistory', @Constraint=N'PK_WorkHistory', @Kind=N'PRIMARY KEY', @Columns=N'["IdEmployee","IsOnly"]', @Definition=N'CONSTRAINT [PK_WorkHistory] PRIMARY KEY CLUSTERED ([IdEmployee] ASC, [IsOnly] ASC)';
GO

-- Chỉnh sửa: tạo khóa ngoại của [WorkHistory] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'WorkHistory', @Column=N'IdEmployee', @RefTable=N'EmployeeInformation', @RefColumn=N'Id', @Constraint=N'FK_WorkHistory_EmployeeInformation';
GO


-- Chỉnh sửa từ bảng gốc [Insurance]:
--   - Sửa [DisplayName] từ nchar(10) lên nvarchar(150) để chứa đủ tên loại bảo hiểm tiếng Việt.
--   - Thêm [InsuranceType], [EmployeeRate], [EmployerRate] phục vụ cấu hình BHXH/BHYT/BHTN/Bảo hiểm sức khỏe.
IF OBJECT_ID(N'[dbo].[Insurance]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[Insurance] (
        [Id]            VARCHAR(10)   NOT NULL,
        [DisplayName]   NVARCHAR(150) NOT NULL,
        [InsuranceType] VARCHAR(30)   NULL, -- Mandatory (Bắt buộc: BHXH/BHYT/BHTN), Supplemental (Tự nguyện/Sức khỏe)
        [EmployeeRate]  DECIMAL(5, 4) NULL, -- Tỷ lệ NLĐ đóng (vd: 0.0800 = 8%)
        [EmployerRate]  DECIMAL(5, 4) NULL, -- Tỷ lệ DN đóng (vd: 0.1750 = 17.5%)
        [CreateTime]    DATETIME      NULL CONSTRAINT [DF_Insurance_CreateTime] DEFAULT (GETDATE()),
        [UpdateBy]      VARCHAR(12)   NULL,
        [IsDeleted]     BIT           NULL CONSTRAINT [DF_Insurance_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_Insurance_1] PRIMARY KEY CLUSTERED ([Id] ASC)
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [Insurance] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'Insurance', @Columns=N'[
{"column": "Id", "type": "VARCHAR(10)", "nullable": 0, "mode": "key"},
{"column": "DisplayName", "type": "NVARCHAR(150)", "nullable": 0, "mode": "normal"},
{"column": "InsuranceType", "type": "VARCHAR(30)", "nullable": 1, "mode": "normal"},
{"column": "EmployeeRate", "type": "DECIMAL(5, 4)", "nullable": 1, "mode": "normal"},
{"column": "EmployerRate", "type": "DECIMAL(5, 4)", "nullable": 1, "mode": "normal"},
{"column": "CreateTime", "type": "DATETIME", "nullable": 1, "mode": "normal", "default": "(GETDATE())", "defaultName": "DF_Insurance_CreateTime"},
{"column": "UpdateBy", "type": "VARCHAR(12)", "nullable": 1, "mode": "normal"},
{"column": "IsDeleted", "type": "BIT", "nullable": 1, "mode": "normal", "default": "(0)", "defaultName": "DF_Insurance_IsDeleted"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [Insurance].
EXEC #ContellationEnsureKey @Table=N'Insurance', @Constraint=N'PK_Insurance_1', @Kind=N'PRIMARY KEY', @Columns=N'["Id"]', @Definition=N'CONSTRAINT [PK_Insurance_1] PRIMARY KEY CLUSTERED ([Id] ASC)';
GO


-- Chỉnh sửa từ bảng gốc [EmployeeInsurance]:
--   - Thêm [PolicyNumber] (số thẻ BHYT / số hợp đồng BH), [HospitalRegistration] (nơi ĐK KCB ban đầu), [MonthlyPremium], [IsDeleted].
IF OBJECT_ID(N'[dbo].[EmployeeInsurance]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[EmployeeInsurance] (
        [IsOnly]               INT            NOT NULL,
        [IdEmployee]           VARCHAR(12)    NOT NULL,
        [IdInsurance]          VARCHAR(10)    NOT NULL,
        [PolicyNumber]         VARCHAR(50)    NULL, -- Thêm mới: Số thẻ BHYT / số sổ BH
        [HospitalRegistration] NVARCHAR(200)  NULL, -- Thêm mới: Nơi đăng ký khám chữa bệnh ban đầu
        [MonthlyPremium]       DECIMAL(18, 2) NULL, -- Thêm mới: Phí bảo hiểm bổ sung hàng tháng (nếu có)
        [ReleaseDate]          DATE           NULL,
        [ExpirationDate]       DATE           NULL,
        [PlaceRelease]         NVARCHAR(150)  NULL,
        [IsDeleted]            BIT            NULL CONSTRAINT [DF_EmpInsurance_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_EmployeeInsurance] PRIMARY KEY CLUSTERED ([IsOnly] ASC, [IdEmployee] ASC, [IdInsurance] ASC)
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [EmployeeInsurance] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'EmployeeInsurance', @Columns=N'[
{"column": "IsOnly", "type": "INT", "nullable": 0, "mode": "key"},
{"column": "IdEmployee", "type": "VARCHAR(12)", "nullable": 0, "mode": "key", "refTable": "EmployeeInformation", "refColumn": "Id"},
{"column": "IdInsurance", "type": "VARCHAR(10)", "nullable": 0, "mode": "key", "refTable": "Insurance", "refColumn": "Id"},
{"column": "PolicyNumber", "type": "VARCHAR(50)", "nullable": 1, "mode": "normal"},
{"column": "HospitalRegistration", "type": "NVARCHAR(200)", "nullable": 1, "mode": "normal"},
{"column": "MonthlyPremium", "type": "DECIMAL(18, 2)", "nullable": 1, "mode": "normal"},
{"column": "ReleaseDate", "type": "DATE", "nullable": 1, "mode": "normal"},
{"column": "ExpirationDate", "type": "DATE", "nullable": 1, "mode": "normal"},
{"column": "PlaceRelease", "type": "NVARCHAR(150)", "nullable": 1, "mode": "normal"},
{"column": "IsDeleted", "type": "BIT", "nullable": 1, "mode": "normal", "default": "(0)", "defaultName": "DF_EmpInsurance_IsDeleted"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [EmployeeInsurance].
EXEC #ContellationEnsureKey @Table=N'EmployeeInsurance', @Constraint=N'PK_EmployeeInsurance', @Kind=N'PRIMARY KEY', @Columns=N'["IsOnly","IdEmployee","IdInsurance"]', @Definition=N'CONSTRAINT [PK_EmployeeInsurance] PRIMARY KEY CLUSTERED ([IsOnly] ASC, [IdEmployee] ASC, [IdInsurance] ASC)';
GO

-- Chỉnh sửa: tạo khóa ngoại của [EmployeeInsurance] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'EmployeeInsurance', @Column=N'IdEmployee', @RefTable=N'EmployeeInformation', @RefColumn=N'Id', @Constraint=N'FK_EmployeeInsurance_EmployeeInformation';
EXEC #ContellationEnsureForeignKey @Table=N'EmployeeInsurance', @Column=N'IdInsurance', @RefTable=N'Insurance', @RefColumn=N'Id', @Constraint=N'FK_EmployeeInsurance_Insurance';
GO


-- Chỉnh sửa từ bảng gốc [CompanyPolicy] & [EmployeePolicy]:
--   - Mở rộng [DisplayName], bổ sung mô tả quyền lợi/chính sách và giá trị phúc lợi ([BenefitAmount]).
IF OBJECT_ID(N'[dbo].[CompanyPolicy]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[CompanyPolicy] (
        [Id]          VARCHAR(10)   NOT NULL,
        [DisplayName] NVARCHAR(150) NOT NULL,
        [PolicyType]  NVARCHAR(50)  NULL, -- Thêm mới: Phúc lợi, Công đoàn, Khám sức khỏe, Du lịch, Cổ phần
        [Description] NVARCHAR(500) NULL,
        [CreateTime]  DATETIME      NULL CONSTRAINT [DF_CompanyPolicy_CreateTime] DEFAULT (GETDATE()),
        [UpdateBy]    VARCHAR(12)   NULL,
        [IsDeleted]   BIT           NULL CONSTRAINT [DF_CompanyPolicy_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_CompanyPolicy] PRIMARY KEY CLUSTERED ([Id] ASC)
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [CompanyPolicy] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'CompanyPolicy', @Columns=N'[
{"column": "Id", "type": "VARCHAR(10)", "nullable": 0, "mode": "key"},
{"column": "DisplayName", "type": "NVARCHAR(150)", "nullable": 0, "mode": "normal"},
{"column": "PolicyType", "type": "NVARCHAR(50)", "nullable": 1, "mode": "normal"},
{"column": "Description", "type": "NVARCHAR(500)", "nullable": 1, "mode": "normal"},
{"column": "CreateTime", "type": "DATETIME", "nullable": 1, "mode": "normal", "default": "(GETDATE())", "defaultName": "DF_CompanyPolicy_CreateTime"},
{"column": "UpdateBy", "type": "VARCHAR(12)", "nullable": 1, "mode": "normal"},
{"column": "IsDeleted", "type": "BIT", "nullable": 1, "mode": "normal", "default": "(0)", "defaultName": "DF_CompanyPolicy_IsDeleted"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [CompanyPolicy].
EXEC #ContellationEnsureKey @Table=N'CompanyPolicy', @Constraint=N'PK_CompanyPolicy', @Kind=N'PRIMARY KEY', @Columns=N'["Id"]', @Definition=N'CONSTRAINT [PK_CompanyPolicy] PRIMARY KEY CLUSTERED ([Id] ASC)';
GO


IF OBJECT_ID(N'[dbo].[EmployeePolicy]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[EmployeePolicy] (
        [IsOnly]         INT            NOT NULL,
        [IdEmployee]     VARCHAR(12)    NOT NULL,
        [IdPolicy]       VARCHAR(10)    NOT NULL,
        [BenefitAmount]  DECIMAL(18, 2) NULL, -- Thêm mới: Giá trị quyền lợi/phúc lợi được hưởng
        [Note]           NVARCHAR(300)  NULL,
        [ReleaseDate]    DATE           NULL,
        [ExpirationDate] DATE           NULL,
        [IsDeleted]      BIT            NULL CONSTRAINT [DF_EmpPolicy_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_EmployeePolicy] PRIMARY KEY CLUSTERED ([IsOnly] ASC, [IdEmployee] ASC, [IdPolicy] ASC)
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [EmployeePolicy] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'EmployeePolicy', @Columns=N'[
{"column": "IsOnly", "type": "INT", "nullable": 0, "mode": "key"},
{"column": "IdEmployee", "type": "VARCHAR(12)", "nullable": 0, "mode": "key", "refTable": "EmployeeInformation", "refColumn": "Id"},
{"column": "IdPolicy", "type": "VARCHAR(10)", "nullable": 0, "mode": "key", "refTable": "CompanyPolicy", "refColumn": "Id"},
{"column": "BenefitAmount", "type": "DECIMAL(18, 2)", "nullable": 1, "mode": "normal"},
{"column": "Note", "type": "NVARCHAR(300)", "nullable": 1, "mode": "normal"},
{"column": "ReleaseDate", "type": "DATE", "nullable": 1, "mode": "normal"},
{"column": "ExpirationDate", "type": "DATE", "nullable": 1, "mode": "normal"},
{"column": "IsDeleted", "type": "BIT", "nullable": 1, "mode": "normal", "default": "(0)", "defaultName": "DF_EmpPolicy_IsDeleted"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [EmployeePolicy].
EXEC #ContellationEnsureKey @Table=N'EmployeePolicy', @Constraint=N'PK_EmployeePolicy', @Kind=N'PRIMARY KEY', @Columns=N'["IsOnly","IdEmployee","IdPolicy"]', @Definition=N'CONSTRAINT [PK_EmployeePolicy] PRIMARY KEY CLUSTERED ([IsOnly] ASC, [IdEmployee] ASC, [IdPolicy] ASC)';
GO

-- Chỉnh sửa: tạo khóa ngoại của [EmployeePolicy] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'EmployeePolicy', @Column=N'IdPolicy', @RefTable=N'CompanyPolicy', @RefColumn=N'Id', @Constraint=N'FK_EmployeePolicy_CompanyPolicy';
EXEC #ContellationEnsureForeignKey @Table=N'EmployeePolicy', @Column=N'IdEmployee', @RefTable=N'EmployeeInformation', @RefColumn=N'Id', @Constraint=N'FK_EmployeePolicy_EmployeeInformation';
GO


-- Giữ nguyên bảng gốc [EmployeePosition] (lịch sử bổ nhiệm chức vụ theo thời gian) và thêm [IsPrimary].
IF OBJECT_ID(N'[dbo].[EmployeePosition]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[EmployeePosition] (
        [IsOnly]         INT         NOT NULL,
        [IdEmployee]     VARCHAR(12) NOT NULL,
        [IdPosition]     VARCHAR(10) NOT NULL,
        [IsPrimary]      BIT         NOT NULL CONSTRAINT [DF_EmpPosition_IsPrimary] DEFAULT (1), -- Thêm mới: Chức vụ kiêm nhiệm hay chính
        [ReleaseDate]    DATE        NULL,
        [ExpirationDate] DATE        NULL,
        [IsDeleted]      BIT         NULL CONSTRAINT [DF_EmpPosition_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_EmployeePosition] PRIMARY KEY CLUSTERED ([IsOnly] ASC, [IdEmployee] ASC, [IdPosition] ASC)
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [EmployeePosition] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'EmployeePosition', @Columns=N'[
{"column": "IsOnly", "type": "INT", "nullable": 0, "mode": "key"},
{"column": "IdEmployee", "type": "VARCHAR(12)", "nullable": 0, "mode": "key", "refTable": "EmployeeInformation", "refColumn": "Id"},
{"column": "IdPosition", "type": "VARCHAR(10)", "nullable": 0, "mode": "key", "refTable": "CompanyPosition", "refColumn": "Id"},
{"column": "IsPrimary", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(1)", "defaultName": "DF_EmpPosition_IsPrimary"},
{"column": "ReleaseDate", "type": "DATE", "nullable": 1, "mode": "normal"},
{"column": "ExpirationDate", "type": "DATE", "nullable": 1, "mode": "normal"},
{"column": "IsDeleted", "type": "BIT", "nullable": 1, "mode": "normal", "default": "(0)", "defaultName": "DF_EmpPosition_IsDeleted"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [EmployeePosition].
EXEC #ContellationEnsureKey @Table=N'EmployeePosition', @Constraint=N'PK_EmployeePosition', @Kind=N'PRIMARY KEY', @Columns=N'["IsOnly","IdEmployee","IdPosition"]', @Definition=N'CONSTRAINT [PK_EmployeePosition] PRIMARY KEY CLUSTERED ([IsOnly] ASC, [IdEmployee] ASC, [IdPosition] ASC)';
GO

-- Chỉnh sửa: tạo khóa ngoại của [EmployeePosition] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'EmployeePosition', @Column=N'IdPosition', @RefTable=N'CompanyPosition', @RefColumn=N'Id', @Constraint=N'FK_EmployeePosition_CompanyPosition';
EXEC #ContellationEnsureForeignKey @Table=N'EmployeePosition', @Column=N'IdEmployee', @RefTable=N'EmployeeInformation', @RefColumn=N'Id', @Constraint=N'FK_EmployeePosition_EmployeeInformation';
GO


-- Thêm mới: Bảng [EmployeeDepartmentHistory] lưu lịch sử điều chuyển phòng ban có hiệu lực theo ngày (mô hình Effective-Dated của OrangeHRM/Frappe HR).
IF OBJECT_ID(N'[dbo].[EmployeeDepartmentHistory]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[EmployeeDepartmentHistory] (
        [HistoryId]       INT           IDENTITY(1,1) NOT NULL,
        [IdEmployee]      VARCHAR(12)   NOT NULL,
        [IdDepartment]    VARCHAR(10)   NOT NULL,
        [EffectiveFrom]   DATE          NOT NULL,
        [EffectiveTo]     DATE          NULL,
        [TransferReason]  NVARCHAR(300) NULL,
        [DecisionNo]      VARCHAR(50)   NULL, -- Số quyết định điều chuyển
        [CreateTime]      DATETIME      NOT NULL CONSTRAINT [DF_EmpDeptHist_CreateTime] DEFAULT (GETDATE()),
        [UpdateBy]        VARCHAR(12)   NULL,
        CONSTRAINT [PK_EmployeeDepartmentHistory] PRIMARY KEY CLUSTERED ([HistoryId] ASC)
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [EmployeeDepartmentHistory] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'EmployeeDepartmentHistory', @Columns=N'[
{"column": "HistoryId", "type": "INT IDENTITY(1,1) NOT NULL", "nullable": 0, "mode": "identity"},
{"column": "IdEmployee", "type": "VARCHAR(12)", "nullable": 0, "mode": "normal", "refTable": "EmployeeInformation", "refColumn": "Id"},
{"column": "IdDepartment", "type": "VARCHAR(10)", "nullable": 0, "mode": "normal", "refTable": "Department", "refColumn": "Id"},
{"column": "EffectiveFrom", "type": "DATE", "nullable": 0, "mode": "normal"},
{"column": "EffectiveTo", "type": "DATE", "nullable": 1, "mode": "normal"},
{"column": "TransferReason", "type": "NVARCHAR(300)", "nullable": 1, "mode": "normal"},
{"column": "DecisionNo", "type": "VARCHAR(50)", "nullable": 1, "mode": "normal"},
{"column": "CreateTime", "type": "DATETIME", "nullable": 0, "mode": "normal", "default": "(GETDATE())", "defaultName": "DF_EmpDeptHist_CreateTime"},
{"column": "UpdateBy", "type": "VARCHAR(12)", "nullable": 1, "mode": "normal"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [EmployeeDepartmentHistory].
EXEC #ContellationEnsureKey @Table=N'EmployeeDepartmentHistory', @Constraint=N'PK_EmployeeDepartmentHistory', @Kind=N'PRIMARY KEY', @Columns=N'["HistoryId"]', @Definition=N'CONSTRAINT [PK_EmployeeDepartmentHistory] PRIMARY KEY CLUSTERED ([HistoryId] ASC)';
GO

-- Chỉnh sửa: tạo khóa ngoại của [EmployeeDepartmentHistory] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'EmployeeDepartmentHistory', @Column=N'IdEmployee', @RefTable=N'EmployeeInformation', @RefColumn=N'Id', @Constraint=N'FK_EmpDeptHist_Employee';
EXEC #ContellationEnsureForeignKey @Table=N'EmployeeDepartmentHistory', @Column=N'IdDepartment', @RefTable=N'Department', @RefColumn=N'Id', @Constraint=N'FK_EmpDeptHist_Department';
GO


-- Giữ nguyên 5 bảng kỹ năng & ngoại ngữ gốc ([Category], [Technology], [CategoryEmployee], [ForeignLanguage], [EmployeeLanguage])
-- và nâng cấp [DisplayName] từ nchar(10) lên nvarchar(150) để hiển thị đúng tiếng Việt.
IF OBJECT_ID(N'[dbo].[Category]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[Category] (
        [IsOnly]      INT           NOT NULL,
        [CreateTime]  DATETIME      NULL CONSTRAINT [DF_Category_CreateTime] DEFAULT (GETDATE()),
        [UpdateBy]    VARCHAR(12)   NULL,
        [DisplayName] NVARCHAR(150) NOT NULL, -- Sửa từ nchar(10) -> nvarchar(150)
        [IsDeleted]   BIT           NULL CONSTRAINT [DF_Category_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_Category] PRIMARY KEY CLUSTERED ([IsOnly] ASC)
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [Category] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'Category', @Columns=N'[
{"column": "IsOnly", "type": "INT", "nullable": 0, "mode": "key"},
{"column": "CreateTime", "type": "DATETIME", "nullable": 1, "mode": "normal", "default": "(GETDATE())", "defaultName": "DF_Category_CreateTime"},
{"column": "UpdateBy", "type": "VARCHAR(12)", "nullable": 1, "mode": "normal"},
{"column": "DisplayName", "type": "NVARCHAR(150)", "nullable": 0, "mode": "normal"},
{"column": "IsDeleted", "type": "BIT", "nullable": 1, "mode": "normal", "default": "(0)", "defaultName": "DF_Category_IsDeleted"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [Category].
EXEC #ContellationEnsureKey @Table=N'Category', @Constraint=N'PK_Category', @Kind=N'PRIMARY KEY', @Columns=N'["IsOnly"]', @Definition=N'CONSTRAINT [PK_Category] PRIMARY KEY CLUSTERED ([IsOnly] ASC)';
GO


IF OBJECT_ID(N'[dbo].[Technology]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[Technology] (
        [IsOnly]      INT           NOT NULL,
        [IdCatelogy]  INT           NOT NULL, -- Giữ tên cột gốc để tương thích ngược
        [DisplayName] NVARCHAR(100) NOT NULL,
        [IsDeleted]   BIT           NULL CONSTRAINT [DF_Technology_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_Technology] PRIMARY KEY CLUSTERED ([IsOnly] ASC, [IdCatelogy] ASC)
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [Technology] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'Technology', @Columns=N'[
{"column": "IsOnly", "type": "INT", "nullable": 0, "mode": "key"},
{"column": "IdCatelogy", "type": "INT", "nullable": 0, "mode": "key", "refTable": "Category", "refColumn": "IsOnly"},
{"column": "DisplayName", "type": "NVARCHAR(100)", "nullable": 0, "mode": "normal"},
{"column": "IsDeleted", "type": "BIT", "nullable": 1, "mode": "normal", "default": "(0)", "defaultName": "DF_Technology_IsDeleted"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [Technology].
EXEC #ContellationEnsureKey @Table=N'Technology', @Constraint=N'PK_Technology', @Kind=N'PRIMARY KEY', @Columns=N'["IsOnly","IdCatelogy"]', @Definition=N'CONSTRAINT [PK_Technology] PRIMARY KEY CLUSTERED ([IsOnly] ASC, [IdCatelogy] ASC)';
GO

-- Chỉnh sửa: tạo khóa ngoại của [Technology] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'Technology', @Column=N'IdCatelogy', @RefTable=N'Category', @RefColumn=N'IsOnly', @Constraint=N'FK_Technology_Category';
GO


IF OBJECT_ID(N'[dbo].[CategoryEmployee]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[CategoryEmployee] (
        [IsOnly]     INT           NOT NULL,
        [IdEmployee] VARCHAR(12)   NOT NULL,
        [IdCategory] INT           NOT NULL,
        [OrderIndex] INT           NULL,
        [Technology] NVARCHAR(100) NULL,
        [IsDeleted]  BIT           NULL CONSTRAINT [DF_CategoryEmployee_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_CategoryEmployee] PRIMARY KEY CLUSTERED ([IsOnly] ASC, [IdEmployee] ASC, [IdCategory] ASC)
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [CategoryEmployee] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'CategoryEmployee', @Columns=N'[
{"column": "IsOnly", "type": "INT", "nullable": 0, "mode": "key"},
{"column": "IdEmployee", "type": "VARCHAR(12)", "nullable": 0, "mode": "key", "refTable": "EmployeeInformation", "refColumn": "Id"},
{"column": "IdCategory", "type": "INT", "nullable": 0, "mode": "key", "refTable": "Category", "refColumn": "IsOnly"},
{"column": "OrderIndex", "type": "INT", "nullable": 1, "mode": "normal"},
{"column": "Technology", "type": "NVARCHAR(100)", "nullable": 1, "mode": "normal"},
{"column": "IsDeleted", "type": "BIT", "nullable": 1, "mode": "normal", "default": "(0)", "defaultName": "DF_CategoryEmployee_IsDeleted"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [CategoryEmployee].
EXEC #ContellationEnsureKey @Table=N'CategoryEmployee', @Constraint=N'PK_CategoryEmployee', @Kind=N'PRIMARY KEY', @Columns=N'["IsOnly","IdEmployee","IdCategory"]', @Definition=N'CONSTRAINT [PK_CategoryEmployee] PRIMARY KEY CLUSTERED ([IsOnly] ASC, [IdEmployee] ASC, [IdCategory] ASC)';
GO

-- Chỉnh sửa: tạo khóa ngoại của [CategoryEmployee] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'CategoryEmployee', @Column=N'IdCategory', @RefTable=N'Category', @RefColumn=N'IsOnly', @Constraint=N'FK_CategoryEmployee_Category';
EXEC #ContellationEnsureForeignKey @Table=N'CategoryEmployee', @Column=N'IdEmployee', @RefTable=N'EmployeeInformation', @RefColumn=N'Id', @Constraint=N'FK_CategoryEmployee_EmployeeInformation';
GO


IF OBJECT_ID(N'[dbo].[ForeignLanguage]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[ForeignLanguage] (
        [Id]          VARCHAR(10)   NOT NULL,
        [DisplayName] NVARCHAR(150) NOT NULL, -- Sửa từ nchar(10) -> nvarchar(150)
        [CreateTime]  DATETIME      NULL CONSTRAINT [DF_ForeignLanguage_CreateTime] DEFAULT (GETDATE()),
        [UpdateBy]    VARCHAR(12)   NULL,
        CONSTRAINT [PK_ForeignLanguage_1] PRIMARY KEY CLUSTERED ([Id] ASC)
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [ForeignLanguage] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'ForeignLanguage', @Columns=N'[
{"column": "Id", "type": "VARCHAR(10)", "nullable": 0, "mode": "key"},
{"column": "DisplayName", "type": "NVARCHAR(150)", "nullable": 0, "mode": "normal"},
{"column": "CreateTime", "type": "DATETIME", "nullable": 1, "mode": "normal", "default": "(GETDATE())", "defaultName": "DF_ForeignLanguage_CreateTime"},
{"column": "UpdateBy", "type": "VARCHAR(12)", "nullable": 1, "mode": "normal"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [ForeignLanguage].
EXEC #ContellationEnsureKey @Table=N'ForeignLanguage', @Constraint=N'PK_ForeignLanguage_1', @Kind=N'PRIMARY KEY', @Columns=N'["Id"]', @Definition=N'CONSTRAINT [PK_ForeignLanguage_1] PRIMARY KEY CLUSTERED ([Id] ASC)';
GO


IF OBJECT_ID(N'[dbo].[EmployeeLanguage]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[EmployeeLanguage] (
        [IsOnly]         INT          NOT NULL,
        [IdEmployee]     VARCHAR(12)  NOT NULL,
        [IdLanguge]      VARCHAR(10)  NOT NULL, -- Giữ tên cột gốc để tương thích ngược
        [Proficiency]    NVARCHAR(50) NULL,     -- Thêm mới: Trình độ (vd: B2, N2, IELTS 7.0)
        [ReleaseDate]    DATE         NULL,
        [ExpirationDate] DATE         NULL,
        CONSTRAINT [PK_EmployeeLanguage_1] PRIMARY KEY CLUSTERED ([IsOnly] ASC, [IdEmployee] ASC, [IdLanguge] ASC)
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [EmployeeLanguage] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'EmployeeLanguage', @Columns=N'[
{"column": "IsOnly", "type": "INT", "nullable": 0, "mode": "key"},
{"column": "IdEmployee", "type": "VARCHAR(12)", "nullable": 0, "mode": "key", "refTable": "EmployeeInformation", "refColumn": "Id"},
{"column": "IdLanguge", "type": "VARCHAR(10)", "nullable": 0, "mode": "key", "refTable": "ForeignLanguage", "refColumn": "Id"},
{"column": "Proficiency", "type": "NVARCHAR(50)", "nullable": 1, "mode": "normal"},
{"column": "ReleaseDate", "type": "DATE", "nullable": 1, "mode": "normal"},
{"column": "ExpirationDate", "type": "DATE", "nullable": 1, "mode": "normal"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [EmployeeLanguage].
EXEC #ContellationEnsureKey @Table=N'EmployeeLanguage', @Constraint=N'PK_EmployeeLanguage_1', @Kind=N'PRIMARY KEY', @Columns=N'["IsOnly","IdEmployee","IdLanguge"]', @Definition=N'CONSTRAINT [PK_EmployeeLanguage_1] PRIMARY KEY CLUSTERED ([IsOnly] ASC, [IdEmployee] ASC, [IdLanguge] ASC)';
GO

-- Chỉnh sửa: tạo khóa ngoại của [EmployeeLanguage] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'EmployeeLanguage', @Column=N'IdEmployee', @RefTable=N'EmployeeInformation', @RefColumn=N'Id', @Constraint=N'FK_EmployeeLanguage_EmployeeInformation';
EXEC #ContellationEnsureForeignKey @Table=N'EmployeeLanguage', @Column=N'IdLanguge', @RefTable=N'ForeignLanguage', @RefColumn=N'Id', @Constraint=N'FK_EmployeeLanguage_ForeignLanguage';
GO


-- ============================================================================
-- PHẦN 2: QUẢN LÝ CA LÀM VIỆC & CHẤM CÔNG (SHIFTS & ATTENDANCE)
-- ============================================================================

-- Thêm mới: Bảng [ShiftType] phân loại các nhóm ca làm việc (Hành chính, Ca sáng, Ca chiều, Ca đêm, Ca gãy, Ca xoay).
-- Chỉnh sửa (theo góp ý bổ sung Part-time và Ca gãy): dữ liệu mẫu bổ sung loại [ST_PT] Ca bán thời gian (Part-time); cấu trúc bảng giữ nguyên vì đã gọn.
IF OBJECT_ID(N'[dbo].[ShiftType]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[ShiftType] (
        [ShiftTypeId] VARCHAR(10)   NOT NULL,
        [DisplayName] NVARCHAR(100) NOT NULL,
        [Description] NVARCHAR(300) NULL,
        [CreateTime]  DATETIME      NOT NULL CONSTRAINT [DF_ShiftType_CreateTime] DEFAULT (GETDATE()),
        [UpdateBy]    VARCHAR(12)   NULL,
        [IsDeleted]   BIT           NOT NULL CONSTRAINT [DF_ShiftType_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_ShiftType] PRIMARY KEY CLUSTERED ([ShiftTypeId] ASC)
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [ShiftType] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'ShiftType', @Columns=N'[
{"column": "ShiftTypeId", "type": "VARCHAR(10)", "nullable": 0, "mode": "key"},
{"column": "DisplayName", "type": "NVARCHAR(100)", "nullable": 0, "mode": "normal"},
{"column": "Description", "type": "NVARCHAR(300)", "nullable": 1, "mode": "normal"},
{"column": "CreateTime", "type": "DATETIME", "nullable": 0, "mode": "normal", "default": "(GETDATE())", "defaultName": "DF_ShiftType_CreateTime"},
{"column": "UpdateBy", "type": "VARCHAR(12)", "nullable": 1, "mode": "normal"},
{"column": "IsDeleted", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_ShiftType_IsDeleted"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [ShiftType].
EXEC #ContellationEnsureKey @Table=N'ShiftType', @Constraint=N'PK_ShiftType', @Kind=N'PRIMARY KEY', @Columns=N'["ShiftTypeId"]', @Definition=N'CONSTRAINT [PK_ShiftType] PRIMARY KEY CLUSTERED ([ShiftTypeId] ASC)';
GO


-- Thêm mới: Bảng [WorkShift] cấu hình chi tiết giờ vào/ra, phút cho phép đi muộn/về sớm,
-- Chỉnh sửa (tinh gọn theo góp ý của người dùng): bỏ [BreakStartTime]/[BreakEndTime] vì giờ nghỉ giữa ca và các khung giờ
-- của ca gãy/Part-time được lưu chuẩn hóa trong [WorkShiftSegment]; [StartTime]/[EndTime] giữ lại làm giờ bắt đầu/kết thúc tổng của ca.
-- công quy đổi và phụ cấp ca đêm (+30% theo Bộ luật Lao động Việt Nam).
IF OBJECT_ID(N'[dbo].[WorkShift]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[WorkShift] (
        [ShiftId]             VARCHAR(10)   NOT NULL,
        [ShiftTypeId]         VARCHAR(10)   NOT NULL,
        [ShiftCode]           VARCHAR(20)   NOT NULL,
        [DisplayName]         NVARCHAR(100) NOT NULL,
        [StartTime]           TIME(0)       NOT NULL, -- Giờ bắt đầu ca (vd: 08:00:00)
        [EndTime]             TIME(0)       NOT NULL, -- Giờ kết thúc ca (vd: 17:30:00)
        [StandardHours]       DECIMAL(5, 2) NOT NULL CONSTRAINT [DF_WorkShift_StdHours] DEFAULT (8.00),
        [WorkDayCredit]       DECIMAL(4, 2) NOT NULL CONSTRAINT [DF_WorkShift_Credit] DEFAULT (1.00), -- 1.0 = 1 công, 0.5 = nửa công
        [GraceLateMinutes]    INT           NOT NULL CONSTRAINT [DF_WorkShift_GraceLate] DEFAULT (10),
        [GraceEarlyMinutes]   INT           NOT NULL CONSTRAINT [DF_WorkShift_GraceEarly] DEFAULT (5),
        [IsOvernight]         BIT           NOT NULL CONSTRAINT [DF_WorkShift_Overnight] DEFAULT (0), -- Ca qua đêm (vd: 22:00 - 06:00)
        [NightShiftBonusRate] DECIMAL(5, 4) NOT NULL CONSTRAINT [DF_WorkShift_NightRate] DEFAULT (0.0000), -- Ca đêm = 0.3000 (+30%)
        [CreateTime]          DATETIME      NOT NULL CONSTRAINT [DF_WorkShift_CreateTime] DEFAULT (GETDATE()),
        [UpdateBy]            VARCHAR(12)   NULL,
        [IsDeleted]           BIT           NOT NULL CONSTRAINT [DF_WorkShift_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_WorkShift] PRIMARY KEY CLUSTERED ([ShiftId] ASC),
        CONSTRAINT [UQ_WorkShift_Code] UNIQUE ([ShiftCode])
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [WorkShift] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'WorkShift', @Columns=N'[
{"column": "ShiftId", "type": "VARCHAR(10)", "nullable": 0, "mode": "key"},
{"column": "ShiftTypeId", "type": "VARCHAR(10)", "nullable": 0, "mode": "normal", "refTable": "ShiftType", "refColumn": "ShiftTypeId"},
{"column": "ShiftCode", "type": "VARCHAR(20)", "nullable": 0, "mode": "normal"},
{"column": "DisplayName", "type": "NVARCHAR(100)", "nullable": 0, "mode": "normal"},
{"column": "StartTime", "type": "TIME(0)", "nullable": 0, "mode": "normal"},
{"column": "EndTime", "type": "TIME(0)", "nullable": 0, "mode": "normal"},
{"column": "StandardHours", "type": "DECIMAL(5, 2)", "nullable": 0, "mode": "normal", "default": "(8.00)", "defaultName": "DF_WorkShift_StdHours"},
{"column": "WorkDayCredit", "type": "DECIMAL(4, 2)", "nullable": 0, "mode": "normal", "default": "(1.00)", "defaultName": "DF_WorkShift_Credit"},
{"column": "GraceLateMinutes", "type": "INT", "nullable": 0, "mode": "normal", "default": "(10)", "defaultName": "DF_WorkShift_GraceLate"},
{"column": "GraceEarlyMinutes", "type": "INT", "nullable": 0, "mode": "normal", "default": "(5)", "defaultName": "DF_WorkShift_GraceEarly"},
{"column": "IsOvernight", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_WorkShift_Overnight"},
{"column": "NightShiftBonusRate", "type": "DECIMAL(5, 4)", "nullable": 0, "mode": "normal", "default": "(0.0000)", "defaultName": "DF_WorkShift_NightRate"},
{"column": "CreateTime", "type": "DATETIME", "nullable": 0, "mode": "normal", "default": "(GETDATE())", "defaultName": "DF_WorkShift_CreateTime"},
{"column": "UpdateBy", "type": "VARCHAR(12)", "nullable": 1, "mode": "normal"},
{"column": "IsDeleted", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_WorkShift_IsDeleted"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [WorkShift].
EXEC #ContellationEnsureKey @Table=N'WorkShift', @Constraint=N'PK_WorkShift', @Kind=N'PRIMARY KEY', @Columns=N'["ShiftId"]', @Definition=N'CONSTRAINT [PK_WorkShift] PRIMARY KEY CLUSTERED ([ShiftId] ASC)';
EXEC #ContellationEnsureKey @Table=N'WorkShift', @Constraint=N'UQ_WorkShift_Code', @Kind=N'UNIQUE', @Columns=N'["ShiftCode"]', @Definition=N'CONSTRAINT [UQ_WorkShift_Code] UNIQUE ([ShiftCode])';
GO

-- Chỉnh sửa: tạo khóa ngoại của [WorkShift] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'WorkShift', @Column=N'ShiftTypeId', @RefTable=N'ShiftType', @RefColumn=N'ShiftTypeId', @Constraint=N'FK_WorkShift_ShiftType';
GO


-- Thêm mới theo góp ý của người dùng (bổ sung ca Part-time và Ca gãy):
-- Bảng [WorkShiftSegment] lưu từng khung giờ làm việc của một ca, chuẩn hóa thay vì thêm cột SecondStartTime/SecondEndTime.
--   - Ca thường / Part-time: 1 khung giờ.
--   - Ca hành chính có nghỉ trưa: 2 khung giờ (sáng + chiều).
--   - Ca gãy: 2 khung giờ tách rời trong ngày.
-- Nhờ vậy [WorkShift] không cần thêm cột giờ thứ hai và [vw_WorkShiftDetail] ghép được đầy đủ các khung giờ.
IF OBJECT_ID(N'[dbo].[WorkShiftSegment]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[WorkShiftSegment] (
        [SegmentId]    INT       IDENTITY(1,1) NOT NULL,
        [ShiftId]      VARCHAR(10) NOT NULL, -- FK -> [WorkShift].[ShiftId]
        [SegmentOrder] TINYINT   NOT NULL,   -- 1 = khung giờ đầu, 2 = khung giờ thứ hai
        [StartTime]    TIME(0)   NOT NULL,
        [EndTime]      TIME(0)   NOT NULL,
        [IsOvernight]  BIT       NOT NULL CONSTRAINT [DF_WorkShiftSegment_Overnight] DEFAULT (0), -- Khung giờ kết thúc sang ngày hôm sau
        CONSTRAINT [PK_WorkShiftSegment] PRIMARY KEY CLUSTERED ([SegmentId] ASC),
        CONSTRAINT [UQ_WorkShiftSegment_ShiftOrder] UNIQUE ([ShiftId], [SegmentOrder]),
        CONSTRAINT [CK_WorkShiftSegment_Order] CHECK ([SegmentOrder] BETWEEN 1 AND 4)
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [WorkShiftSegment] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'WorkShiftSegment', @Columns=N'[
{"column": "SegmentId", "type": "INT IDENTITY(1,1) NOT NULL", "nullable": 0, "mode": "identity"},
{"column": "ShiftId", "type": "VARCHAR(10)", "nullable": 0, "mode": "normal", "refTable": "WorkShift", "refColumn": "ShiftId"},
{"column": "SegmentOrder", "type": "TINYINT", "nullable": 0, "mode": "normal"},
{"column": "StartTime", "type": "TIME(0)", "nullable": 0, "mode": "normal"},
{"column": "EndTime", "type": "TIME(0)", "nullable": 0, "mode": "normal"},
{"column": "IsOvernight", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_WorkShiftSegment_Overnight"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [WorkShiftSegment].
EXEC #ContellationEnsureKey @Table=N'WorkShiftSegment', @Constraint=N'PK_WorkShiftSegment', @Kind=N'PRIMARY KEY', @Columns=N'["SegmentId"]', @Definition=N'CONSTRAINT [PK_WorkShiftSegment] PRIMARY KEY CLUSTERED ([SegmentId] ASC)';
EXEC #ContellationEnsureKey @Table=N'WorkShiftSegment', @Constraint=N'UQ_WorkShiftSegment_ShiftOrder', @Kind=N'UNIQUE', @Columns=N'["ShiftId","SegmentOrder"]', @Definition=N'CONSTRAINT [UQ_WorkShiftSegment_ShiftOrder] UNIQUE ([ShiftId], [SegmentOrder])';
GO

-- Chỉnh sửa: tạo khóa ngoại của [WorkShiftSegment] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'WorkShiftSegment', @Column=N'ShiftId', @RefTable=N'WorkShift', @RefColumn=N'ShiftId', @Constraint=N'FK_WorkShiftSegment_WorkShift';
GO


-- Thêm mới: Bảng [EmployeeShiftSchedule] phân ca làm việc cho từng nhân viên theo ngày (hỗ trợ ca xoay/linh hoạt).
IF OBJECT_ID(N'[dbo].[EmployeeShiftSchedule]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[EmployeeShiftSchedule] (
        [ScheduleId]  BIGINT        IDENTITY(1,1) NOT NULL,
        [IdEmployee]  VARCHAR(12)   NOT NULL,
        [ShiftId]     VARCHAR(10)   NOT NULL,
        [WorkDate]    DATE          NOT NULL,
        [IsDayOff]    BIT           NOT NULL CONSTRAINT [DF_EmpShiftSched_DayOff] DEFAULT (0),
        [Note]        NVARCHAR(250) NULL,
        [CreateTime]  DATETIME      NOT NULL CONSTRAINT [DF_EmpShiftSched_CreateTime] DEFAULT (GETDATE()),
        [UpdateBy]    VARCHAR(12)   NULL,
        CONSTRAINT [PK_EmployeeShiftSchedule] PRIMARY KEY CLUSTERED ([ScheduleId] ASC),
        CONSTRAINT [UQ_EmployeeShiftSchedule_EmpDateShift] UNIQUE ([IdEmployee], [WorkDate], [ShiftId])
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [EmployeeShiftSchedule] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'EmployeeShiftSchedule', @Columns=N'[
{"column": "ScheduleId", "type": "BIGINT IDENTITY(1,1) NOT NULL", "nullable": 0, "mode": "identity"},
{"column": "IdEmployee", "type": "VARCHAR(12)", "nullable": 0, "mode": "normal", "refTable": "EmployeeInformation", "refColumn": "Id"},
{"column": "ShiftId", "type": "VARCHAR(10)", "nullable": 0, "mode": "normal", "refTable": "WorkShift", "refColumn": "ShiftId"},
{"column": "WorkDate", "type": "DATE", "nullable": 0, "mode": "normal"},
{"column": "IsDayOff", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_EmpShiftSched_DayOff"},
{"column": "Note", "type": "NVARCHAR(250)", "nullable": 1, "mode": "normal"},
{"column": "CreateTime", "type": "DATETIME", "nullable": 0, "mode": "normal", "default": "(GETDATE())", "defaultName": "DF_EmpShiftSched_CreateTime"},
{"column": "UpdateBy", "type": "VARCHAR(12)", "nullable": 1, "mode": "normal"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [EmployeeShiftSchedule].
EXEC #ContellationEnsureKey @Table=N'EmployeeShiftSchedule', @Constraint=N'PK_EmployeeShiftSchedule', @Kind=N'PRIMARY KEY', @Columns=N'["ScheduleId"]', @Definition=N'CONSTRAINT [PK_EmployeeShiftSchedule] PRIMARY KEY CLUSTERED ([ScheduleId] ASC)';
EXEC #ContellationEnsureKey @Table=N'EmployeeShiftSchedule', @Constraint=N'UQ_EmployeeShiftSchedule_EmpDateShift', @Kind=N'UNIQUE', @Columns=N'["IdEmployee","WorkDate","ShiftId"]', @Definition=N'CONSTRAINT [UQ_EmployeeShiftSchedule_EmpDateShift] UNIQUE ([IdEmployee], [WorkDate], [ShiftId])';
GO

-- Chỉnh sửa: tạo khóa ngoại của [EmployeeShiftSchedule] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'EmployeeShiftSchedule', @Column=N'IdEmployee', @RefTable=N'EmployeeInformation', @RefColumn=N'Id', @Constraint=N'FK_EmpShiftSched_Employee';
EXEC #ContellationEnsureForeignKey @Table=N'EmployeeShiftSchedule', @Column=N'ShiftId', @RefTable=N'WorkShift', @RefColumn=N'ShiftId', @Constraint=N'FK_EmpShiftSched_Shift';
GO


-- Thêm mới: Bảng [AttendanceLog] ghi nhận chi tiết thời gian chấm công vào/ra theo từng ca làm việc.
IF OBJECT_ID(N'[dbo].[AttendanceLog]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[AttendanceLog] (
        [AttendanceId]      BIGINT        IDENTITY(1,1) NOT NULL,
        [IdEmployee]        VARCHAR(12)   NOT NULL,
        [ShiftId]           VARCHAR(10)   NOT NULL,
        [WorkDate]          DATE          NOT NULL,
        [CheckInTime]       DATETIME2(0)  NULL,
        [CheckOutTime]      DATETIME2(0)  NULL,
        [CheckInMethod]     VARCHAR(20)   NOT NULL CONSTRAINT [DF_AttLog_Method] DEFAULT ('App'), -- Biometric, FaceID, QR, App, Manual
        [LateMinutes]       INT           NOT NULL CONSTRAINT [DF_AttLog_Late] DEFAULT (0),
        [EarlyLeaveMinutes] INT           NOT NULL CONSTRAINT [DF_AttLog_Early] DEFAULT (0),
        [WorkedHours]       DECIMAL(5, 2) NOT NULL CONSTRAINT [DF_AttLog_Worked] DEFAULT (0),
        [OvertimeHours]     DECIMAL(5, 2) NOT NULL CONSTRAINT [DF_AttLog_OT] DEFAULT (0),
        [OvertimeType]      VARCHAR(20)   NULL, -- Weekday (150%), Weekend (200%), Holiday (300%)
        [NightHours]        DECIMAL(5, 2) NOT NULL CONSTRAINT [DF_AttLog_Night] DEFAULT (0),
        [WorkDayEarned]     DECIMAL(4, 2) NOT NULL CONSTRAINT [DF_AttLog_Earned] DEFAULT (0),
        [AttendanceStatus]  VARCHAR(20)   NOT NULL CONSTRAINT [DF_AttLog_Status] DEFAULT ('Present'), -- Present, Late, EarlyLeave, Absent, Leave, Holiday, BusinessTrip
        [Note]              NVARCHAR(300) NULL,
        [CreateTime]        DATETIME      NOT NULL CONSTRAINT [DF_AttLog_CreateTime] DEFAULT (GETDATE()),
        [UpdateTime]        DATETIME      NULL,
        [UpdateBy]          VARCHAR(12)   NULL,
        CONSTRAINT [PK_AttendanceLog] PRIMARY KEY CLUSTERED ([AttendanceId] ASC),
        CONSTRAINT [CK_AttendanceLog_Status]   CHECK ([AttendanceStatus] IN ('Present', 'Late', 'EarlyLeave', 'Absent', 'Leave', 'Holiday', 'BusinessTrip')),
        CONSTRAINT [CK_AttendanceLog_OTType]   CHECK ([OvertimeType] IS NULL OR [OvertimeType] IN ('Weekday', 'Weekend', 'Holiday'))
    );

END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [AttendanceLog] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'AttendanceLog', @Columns=N'[
{"column": "AttendanceId", "type": "BIGINT IDENTITY(1,1) NOT NULL", "nullable": 0, "mode": "identity"},
{"column": "IdEmployee", "type": "VARCHAR(12)", "nullable": 0, "mode": "normal", "refTable": "EmployeeInformation", "refColumn": "Id"},
{"column": "ShiftId", "type": "VARCHAR(10)", "nullable": 0, "mode": "normal", "refTable": "WorkShift", "refColumn": "ShiftId"},
{"column": "WorkDate", "type": "DATE", "nullable": 0, "mode": "normal"},
{"column": "CheckInTime", "type": "DATETIME2(0)", "nullable": 1, "mode": "normal"},
{"column": "CheckOutTime", "type": "DATETIME2(0)", "nullable": 1, "mode": "normal"},
{"column": "CheckInMethod", "type": "VARCHAR(20)", "nullable": 0, "mode": "normal", "default": "(''App'')", "defaultName": "DF_AttLog_Method"},
{"column": "LateMinutes", "type": "INT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_AttLog_Late"},
{"column": "EarlyLeaveMinutes", "type": "INT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_AttLog_Early"},
{"column": "WorkedHours", "type": "DECIMAL(5, 2)", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_AttLog_Worked"},
{"column": "OvertimeHours", "type": "DECIMAL(5, 2)", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_AttLog_OT"},
{"column": "OvertimeType", "type": "VARCHAR(20)", "nullable": 1, "mode": "normal"},
{"column": "NightHours", "type": "DECIMAL(5, 2)", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_AttLog_Night"},
{"column": "WorkDayEarned", "type": "DECIMAL(4, 2)", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_AttLog_Earned"},
{"column": "AttendanceStatus", "type": "VARCHAR(20)", "nullable": 0, "mode": "normal", "default": "(''Present'')", "defaultName": "DF_AttLog_Status"},
{"column": "Note", "type": "NVARCHAR(300)", "nullable": 1, "mode": "normal"},
{"column": "CreateTime", "type": "DATETIME", "nullable": 0, "mode": "normal", "default": "(GETDATE())", "defaultName": "DF_AttLog_CreateTime"},
{"column": "UpdateTime", "type": "DATETIME", "nullable": 1, "mode": "normal"},
{"column": "UpdateBy", "type": "VARCHAR(12)", "nullable": 1, "mode": "normal"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [AttendanceLog].
EXEC #ContellationEnsureKey @Table=N'AttendanceLog', @Constraint=N'PK_AttendanceLog', @Kind=N'PRIMARY KEY', @Columns=N'["AttendanceId"]', @Definition=N'CONSTRAINT [PK_AttendanceLog] PRIMARY KEY CLUSTERED ([AttendanceId] ASC)';
GO

-- Chỉnh sửa: tạo khóa ngoại của [AttendanceLog] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'AttendanceLog', @Column=N'IdEmployee', @RefTable=N'EmployeeInformation', @RefColumn=N'Id', @Constraint=N'FK_AttendanceLog_Employee';
EXEC #ContellationEnsureForeignKey @Table=N'AttendanceLog', @Column=N'ShiftId', @RefTable=N'WorkShift', @RefColumn=N'ShiftId', @Constraint=N'FK_AttendanceLog_Shift';
GO

-- Chỉnh sửa: tạo index cả khi [AttendanceLog] đã tồn tại, nếu index trước đó chưa được tạo.
EXEC #ContellationEnsureIndex @Table=N'AttendanceLog', @Index=N'IX_AttendanceLog_Emp_Date', @Sql=N'CREATE NONCLUSTERED INDEX [IX_AttendanceLog_Emp_Date] ON [dbo].[AttendanceLog] ([IdEmployee], [WorkDate]);';
GO


-- Chỉnh sửa từ bảng gốc [Timesheet] (bảng tổng hợp công theo kỳ/ngày):
--   - Nâng cấp [WorkDay], [TotalWorkDay], [Absent], [Holiday], [UnpaidLeave] từ decimal(18,0) lên decimal(10,2)
--     để lưu được công lẻ (vd: 0.5 ngày công).
--   - Nâng cấp [TimeSheetJSON] từ nvarchar(50) lên nvarchar(max) để chứa đủ dữ liệu JSON chấm công cả tháng.
--   - Bổ sung [ShiftId], [OvertimeWeekdayHours], [OvertimeWeekendHours], [OvertimeHolidayHours], [NightShiftHours], [LateCount].
IF OBJECT_ID(N'[dbo].[Timesheet]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[Timesheet] (
        [IsOnly]               INT            NOT NULL,
        [IdEmployee]           VARCHAR(12)    NOT NULL,
        [ShiftId]              VARCHAR(10)    NULL, -- Thêm mới: Ca làm việc chính trong kỳ
        [WorkdayIn]            DATETIME       NULL,
        [WorkdayOut]           DATETIME       NULL,
        [WorkDay]              DECIMAL(10, 2) NULL, -- Sửa từ decimal(18,0) -> decimal(10,2)
        [TotalWorkDay]         DECIMAL(10, 2) NULL, -- Sửa từ decimal(18,0) -> decimal(10,2)
        [Absent]               DECIMAL(10, 2) NULL, -- Sửa từ decimal(18,0) -> decimal(10,2)
        [Holiday]              DECIMAL(10, 2) NULL, -- Sửa từ decimal(18,0) -> decimal(10,2)
        [UnpaidLeave]          DECIMAL(10, 2) NULL, -- Sửa từ decimal(18,0) -> decimal(10,2)
        [OvertimeWeekdayHours] DECIMAL(10, 2) NOT NULL CONSTRAINT [DF_Timesheet_OTWeek] DEFAULT (0), -- Thêm mới: Giờ OT ngày thường (150%)
        [OvertimeWeekendHours] DECIMAL(10, 2) NOT NULL CONSTRAINT [DF_Timesheet_OTEnd]  DEFAULT (0), -- Thêm mới: Giờ OT cuối tuần (200%)
        [OvertimeHolidayHours] DECIMAL(10, 2) NOT NULL CONSTRAINT [DF_Timesheet_OTHol]  DEFAULT (0), -- Thêm mới: Giờ OT lễ/Tết (300%)
        [NightShiftHours]      DECIMAL(10, 2) NOT NULL CONSTRAINT [DF_Timesheet_Night]  DEFAULT (0), -- Thêm mới: Giờ làm ca đêm (+30%)
        [LateCount]            INT            NOT NULL CONSTRAINT [DF_Timesheet_Late]   DEFAULT (0), -- Thêm mới: Số lần đi muộn
        [TimeSheetJSON]        NVARCHAR(MAX)  NULL, -- Sửa từ nvarchar(50) -> nvarchar(max)
        [Date]                 DATE           NULL, -- Ngày đại diện kỳ công (vd: ngày 01 của tháng)
        [IsDeleted]            BIT            NULL CONSTRAINT [DF_Timesheet_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_Timesheet] PRIMARY KEY CLUSTERED ([IsOnly] ASC, [IdEmployee] ASC)
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [Timesheet] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'Timesheet', @Columns=N'[
{"column": "IsOnly", "type": "INT", "nullable": 0, "mode": "key"},
{"column": "IdEmployee", "type": "VARCHAR(12)", "nullable": 0, "mode": "key", "refTable": "EmployeeInformation", "refColumn": "Id"},
{"column": "ShiftId", "type": "VARCHAR(10)", "nullable": 1, "mode": "normal", "refTable": "WorkShift", "refColumn": "ShiftId"},
{"column": "WorkdayIn", "type": "DATETIME", "nullable": 1, "mode": "normal"},
{"column": "WorkdayOut", "type": "DATETIME", "nullable": 1, "mode": "normal"},
{"column": "WorkDay", "type": "DECIMAL(10, 2)", "nullable": 1, "mode": "normal"},
{"column": "TotalWorkDay", "type": "DECIMAL(10, 2)", "nullable": 1, "mode": "normal"},
{"column": "Absent", "type": "DECIMAL(10, 2)", "nullable": 1, "mode": "normal"},
{"column": "Holiday", "type": "DECIMAL(10, 2)", "nullable": 1, "mode": "normal"},
{"column": "UnpaidLeave", "type": "DECIMAL(10, 2)", "nullable": 1, "mode": "normal"},
{"column": "OvertimeWeekdayHours", "type": "DECIMAL(10, 2)", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_Timesheet_OTWeek"},
{"column": "OvertimeWeekendHours", "type": "DECIMAL(10, 2)", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_Timesheet_OTEnd"},
{"column": "OvertimeHolidayHours", "type": "DECIMAL(10, 2)", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_Timesheet_OTHol"},
{"column": "NightShiftHours", "type": "DECIMAL(10, 2)", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_Timesheet_Night"},
{"column": "LateCount", "type": "INT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_Timesheet_Late"},
{"column": "TimeSheetJSON", "type": "NVARCHAR(MAX)", "nullable": 1, "mode": "normal"},
{"column": "Date", "type": "DATE", "nullable": 1, "mode": "normal"},
{"column": "IsDeleted", "type": "BIT", "nullable": 1, "mode": "normal", "default": "(0)", "defaultName": "DF_Timesheet_IsDeleted"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [Timesheet].
EXEC #ContellationEnsureKey @Table=N'Timesheet', @Constraint=N'PK_Timesheet', @Kind=N'PRIMARY KEY', @Columns=N'["IsOnly","IdEmployee"]', @Definition=N'CONSTRAINT [PK_Timesheet] PRIMARY KEY CLUSTERED ([IsOnly] ASC, [IdEmployee] ASC)';
GO

-- Chỉnh sửa: tạo khóa ngoại của [Timesheet] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'Timesheet', @Column=N'IdEmployee', @RefTable=N'EmployeeInformation', @RefColumn=N'Id', @Constraint=N'FK_Timesheet_EmployeeInformation';
EXEC #ContellationEnsureForeignKey @Table=N'Timesheet', @Column=N'ShiftId', @RefTable=N'WorkShift', @RefColumn=N'ShiftId', @Constraint=N'FK_Timesheet_WorkShift';
GO


-- Thêm mới: Bảng [PublicHoliday] quản lý các ngày nghỉ lễ, Tết hưởng nguyên lương theo luật Việt Nam.
IF OBJECT_ID(N'[dbo].[PublicHoliday]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[PublicHoliday] (
        [HolidayId]   INT           IDENTITY(1,1) NOT NULL,
        [HolidayDate] DATE          NOT NULL,
        [HolidayName] NVARCHAR(150) NOT NULL,
        [IsPaid]      BIT           NOT NULL CONSTRAINT [DF_PublicHoliday_Paid] DEFAULT (1),
        [YearNum]     SMALLINT      NOT NULL,
        CONSTRAINT [PK_PublicHoliday] PRIMARY KEY CLUSTERED ([HolidayId] ASC),
        CONSTRAINT [UQ_PublicHoliday_Date] UNIQUE ([HolidayDate])
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [PublicHoliday] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'PublicHoliday', @Columns=N'[
{"column": "HolidayId", "type": "INT IDENTITY(1,1) NOT NULL", "nullable": 0, "mode": "identity"},
{"column": "HolidayDate", "type": "DATE", "nullable": 0, "mode": "normal"},
{"column": "HolidayName", "type": "NVARCHAR(150)", "nullable": 0, "mode": "normal"},
{"column": "IsPaid", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(1)", "defaultName": "DF_PublicHoliday_Paid"},
{"column": "YearNum", "type": "SMALLINT", "nullable": 0, "mode": "normal"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [PublicHoliday].
EXEC #ContellationEnsureKey @Table=N'PublicHoliday', @Constraint=N'PK_PublicHoliday', @Kind=N'PRIMARY KEY', @Columns=N'["HolidayId"]', @Definition=N'CONSTRAINT [PK_PublicHoliday] PRIMARY KEY CLUSTERED ([HolidayId] ASC)';
EXEC #ContellationEnsureKey @Table=N'PublicHoliday', @Constraint=N'UQ_PublicHoliday_Date', @Kind=N'UNIQUE', @Columns=N'["HolidayDate"]', @Definition=N'CONSTRAINT [UQ_PublicHoliday_Date] UNIQUE ([HolidayDate])';
GO


-- Thêm mới: Bảng [LeaveType], [LeaveRequest] và [OvertimeRequest] quản lý đơn nghỉ phép và đăng ký tăng ca.
IF OBJECT_ID(N'[dbo].[LeaveType]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[LeaveType] (
        [LeaveTypeId]  VARCHAR(10)   NOT NULL,
        [DisplayName]  NVARCHAR(100) NOT NULL,
        [IsPaid]       BIT           NOT NULL CONSTRAINT [DF_LeaveType_Paid] DEFAULT (1),
        [MaxDaysYear]  DECIMAL(5, 2) NULL,
        [IsDeleted]    BIT           NOT NULL CONSTRAINT [DF_LeaveType_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_LeaveType] PRIMARY KEY CLUSTERED ([LeaveTypeId] ASC)
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [LeaveType] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'LeaveType', @Columns=N'[
{"column": "LeaveTypeId", "type": "VARCHAR(10)", "nullable": 0, "mode": "key"},
{"column": "DisplayName", "type": "NVARCHAR(100)", "nullable": 0, "mode": "normal"},
{"column": "IsPaid", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(1)", "defaultName": "DF_LeaveType_Paid"},
{"column": "MaxDaysYear", "type": "DECIMAL(5, 2)", "nullable": 1, "mode": "normal"},
{"column": "IsDeleted", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_LeaveType_IsDeleted"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [LeaveType].
EXEC #ContellationEnsureKey @Table=N'LeaveType', @Constraint=N'PK_LeaveType', @Kind=N'PRIMARY KEY', @Columns=N'["LeaveTypeId"]', @Definition=N'CONSTRAINT [PK_LeaveType] PRIMARY KEY CLUSTERED ([LeaveTypeId] ASC)';
GO


IF OBJECT_ID(N'[dbo].[LeaveRequest]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[LeaveRequest] (
        [LeaveRequestId] BIGINT        IDENTITY(1,1) NOT NULL,
        [IdEmployee]     VARCHAR(12)   NOT NULL,
        [LeaveTypeId]    VARCHAR(10)   NOT NULL,
        [FromDate]       DATE          NOT NULL,
        [ToDate]         DATE          NOT NULL,
        [TotalDays]      DECIMAL(5, 2) NOT NULL,
        [Reason]         NVARCHAR(500) NULL,
        [Status]         VARCHAR(20)   NOT NULL CONSTRAINT [DF_LeaveReq_Status] DEFAULT ('Pending'), -- Pending, Approved, Rejected, Cancelled
        [ApprovedBy]     VARCHAR(12)   NULL,
        [ApprovedAt]     DATETIME      NULL,
        [CreateTime]     DATETIME      NOT NULL CONSTRAINT [DF_LeaveReq_CreateTime] DEFAULT (GETDATE()),
        CONSTRAINT [PK_LeaveRequest] PRIMARY KEY CLUSTERED ([LeaveRequestId] ASC),
        CONSTRAINT [CK_LeaveReq_Status]    CHECK ([Status] IN ('Pending', 'Approved', 'Rejected', 'Cancelled'))
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [LeaveRequest] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'LeaveRequest', @Columns=N'[
{"column": "LeaveRequestId", "type": "BIGINT IDENTITY(1,1) NOT NULL", "nullable": 0, "mode": "identity"},
{"column": "IdEmployee", "type": "VARCHAR(12)", "nullable": 0, "mode": "normal", "refTable": "EmployeeInformation", "refColumn": "Id"},
{"column": "LeaveTypeId", "type": "VARCHAR(10)", "nullable": 0, "mode": "normal", "refTable": "LeaveType", "refColumn": "LeaveTypeId"},
{"column": "FromDate", "type": "DATE", "nullable": 0, "mode": "normal"},
{"column": "ToDate", "type": "DATE", "nullable": 0, "mode": "normal"},
{"column": "TotalDays", "type": "DECIMAL(5, 2)", "nullable": 0, "mode": "normal"},
{"column": "Reason", "type": "NVARCHAR(500)", "nullable": 1, "mode": "normal"},
{"column": "Status", "type": "VARCHAR(20)", "nullable": 0, "mode": "normal", "default": "(''Pending'')", "defaultName": "DF_LeaveReq_Status"},
{"column": "ApprovedBy", "type": "VARCHAR(12)", "nullable": 1, "mode": "normal", "refTable": "EmployeeInformation", "refColumn": "Id"},
{"column": "ApprovedAt", "type": "DATETIME", "nullable": 1, "mode": "normal"},
{"column": "CreateTime", "type": "DATETIME", "nullable": 0, "mode": "normal", "default": "(GETDATE())", "defaultName": "DF_LeaveReq_CreateTime"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [LeaveRequest].
EXEC #ContellationEnsureKey @Table=N'LeaveRequest', @Constraint=N'PK_LeaveRequest', @Kind=N'PRIMARY KEY', @Columns=N'["LeaveRequestId"]', @Definition=N'CONSTRAINT [PK_LeaveRequest] PRIMARY KEY CLUSTERED ([LeaveRequestId] ASC)';
GO

-- Chỉnh sửa: tạo khóa ngoại của [LeaveRequest] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'LeaveRequest', @Column=N'IdEmployee', @RefTable=N'EmployeeInformation', @RefColumn=N'Id', @Constraint=N'FK_LeaveReq_Employee';
EXEC #ContellationEnsureForeignKey @Table=N'LeaveRequest', @Column=N'LeaveTypeId', @RefTable=N'LeaveType', @RefColumn=N'LeaveTypeId', @Constraint=N'FK_LeaveReq_LeaveType';
EXEC #ContellationEnsureForeignKey @Table=N'LeaveRequest', @Column=N'ApprovedBy', @RefTable=N'EmployeeInformation', @RefColumn=N'Id', @Constraint=N'FK_LeaveReq_Approver';
GO


IF OBJECT_ID(N'[dbo].[OvertimeRequest]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[OvertimeRequest] (
        [OvertimeRequestId] BIGINT        IDENTITY(1,1) NOT NULL,
        [IdEmployee]        VARCHAR(12)   NOT NULL,
        [WorkDate]          DATE          NOT NULL,
        [FromTime]          TIME(0)       NOT NULL,
        [ToTime]            TIME(0)       NOT NULL,
        [OvertimeHours]     DECIMAL(5, 2) NOT NULL,
        [OvertimeType]      VARCHAR(20)   NOT NULL, -- Weekday, Weekend, Holiday
        [IsNightOvertime]   BIT           NOT NULL CONSTRAINT [DF_OTReq_IsNight] DEFAULT (0),
        [Reason]            NVARCHAR(500) NULL,
        [Status]            VARCHAR(20)   NOT NULL CONSTRAINT [DF_OTReq_Status] DEFAULT ('Pending'),
        [ApprovedBy]        VARCHAR(12)   NULL,
        [ApprovedAt]        DATETIME      NULL,
        [CreateTime]        DATETIME      NOT NULL CONSTRAINT [DF_OTReq_CreateTime] DEFAULT (GETDATE()),
        CONSTRAINT [PK_OvertimeRequest] PRIMARY KEY CLUSTERED ([OvertimeRequestId] ASC),
        CONSTRAINT [CK_OTReq_Type]     CHECK ([OvertimeType] IN ('Weekday', 'Weekend', 'Holiday')),
        CONSTRAINT [CK_OTReq_Status]   CHECK ([Status] IN ('Pending', 'Approved', 'Rejected', 'Cancelled'))
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [OvertimeRequest] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'OvertimeRequest', @Columns=N'[
{"column": "OvertimeRequestId", "type": "BIGINT IDENTITY(1,1) NOT NULL", "nullable": 0, "mode": "identity"},
{"column": "IdEmployee", "type": "VARCHAR(12)", "nullable": 0, "mode": "normal", "refTable": "EmployeeInformation", "refColumn": "Id"},
{"column": "WorkDate", "type": "DATE", "nullable": 0, "mode": "normal"},
{"column": "FromTime", "type": "TIME(0)", "nullable": 0, "mode": "normal"},
{"column": "ToTime", "type": "TIME(0)", "nullable": 0, "mode": "normal"},
{"column": "OvertimeHours", "type": "DECIMAL(5, 2)", "nullable": 0, "mode": "normal"},
{"column": "OvertimeType", "type": "VARCHAR(20)", "nullable": 0, "mode": "normal"},
{"column": "IsNightOvertime", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_OTReq_IsNight"},
{"column": "Reason", "type": "NVARCHAR(500)", "nullable": 1, "mode": "normal"},
{"column": "Status", "type": "VARCHAR(20)", "nullable": 0, "mode": "normal", "default": "(''Pending'')", "defaultName": "DF_OTReq_Status"},
{"column": "ApprovedBy", "type": "VARCHAR(12)", "nullable": 1, "mode": "normal", "refTable": "EmployeeInformation", "refColumn": "Id"},
{"column": "ApprovedAt", "type": "DATETIME", "nullable": 1, "mode": "normal"},
{"column": "CreateTime", "type": "DATETIME", "nullable": 0, "mode": "normal", "default": "(GETDATE())", "defaultName": "DF_OTReq_CreateTime"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [OvertimeRequest].
EXEC #ContellationEnsureKey @Table=N'OvertimeRequest', @Constraint=N'PK_OvertimeRequest', @Kind=N'PRIMARY KEY', @Columns=N'["OvertimeRequestId"]', @Definition=N'CONSTRAINT [PK_OvertimeRequest] PRIMARY KEY CLUSTERED ([OvertimeRequestId] ASC)';
GO

-- Chỉnh sửa: tạo khóa ngoại của [OvertimeRequest] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'OvertimeRequest', @Column=N'IdEmployee', @RefTable=N'EmployeeInformation', @RefColumn=N'Id', @Constraint=N'FK_OTReq_Employee';
EXEC #ContellationEnsureForeignKey @Table=N'OvertimeRequest', @Column=N'ApprovedBy', @RefTable=N'EmployeeInformation', @RefColumn=N'Id', @Constraint=N'FK_OTReq_Approver';
GO


-- ============================================================================
-- PHẦN 3: TO-DO TASK THEO CẤP BẬC / PHÒNG BAN
-- Quy trình bắt buộc 3 bước:
--   1. Assigned  (Nhiệm vụ được giao)
--   2. Testing   (Kiểm thử)
--   3. Completed (Hoàn thành - đánh giá thang điểm 10 tương đương 5 sao)
-- ============================================================================

-- Thêm mới: Bảng [TodoTask] hỗ trợ cây nhiệm vụ giao xuống theo cấp bậc hoặc phòng ban,
-- kiểm soát chặt 3 bước trạng thái và tự tính cột [StarRating] (0.00 - 5.00 sao) từ [Score10].
IF OBJECT_ID(N'[dbo].[TodoTask]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[TodoTask] (
        [TaskId]                UNIQUEIDENTIFIER NOT NULL CONSTRAINT [DF_TodoTask_Id] DEFAULT (NEWSEQUENTIALID()),
        [TaskCode]              VARCHAR(20)      NOT NULL,
        [Title]                 NVARCHAR(250)    NOT NULL,
        [Description]           NVARCHAR(MAX)    NULL,
        [ParentTaskId]          UNIQUEIDENTIFIER NULL, -- Giao việc phân rã từ cấp trên xuống cấp dưới
        [AssignedByEmployeeId]  VARCHAR(12)      NOT NULL, -- Người giao việc (cấp trên)
        [AssignedToEmployeeId]  VARCHAR(12)      NULL,     -- Nhân viên trực tiếp thực hiện
        [AssignedDepartmentId]  VARCHAR(10)      NULL,     -- Phòng ban nhận nhiệm vụ
        [HierarchyLevel]        TINYINT          NOT NULL CONSTRAINT [DF_TodoTask_Level] DEFAULT (1), -- Cấp bậc giao việc
        [Priority]              TINYINT          NOT NULL CONSTRAINT [DF_TodoTask_Priority] DEFAULT (2), -- 1=Thấp, 2=TB, 3=Cao, 4=Khẩn cấp
        [Weight]                DECIMAL(5, 2)    NOT NULL CONSTRAINT [DF_TodoTask_Weight] DEFAULT (1.00), -- Trọng số phục vụ tính KPI
        [Status]                VARCHAR(20)      NOT NULL CONSTRAINT [DF_TodoTask_Status] DEFAULT ('Assigned'),
        -- Bước 2: Kiểm thử (Testing)
        [TesterEmployeeId]      VARCHAR(12)      NULL,
        [TestedAt]              DATETIME         NULL,
        [TestResult]            VARCHAR(20)      NULL, -- Passed (Đạt), Returned (Trả lại sửa)
        [TestNote]              NVARCHAR(1000)   NULL,
        -- Bước 3: Hoàn thành & Đánh giá thang điểm 10 tương đương 5 sao
        [Score10]               DECIMAL(4, 2)    NULL, -- Thang điểm 0.00 -> 10.00
        [StarRating]            AS (CAST(ROUND([Score10] / 2.0, 2) AS DECIMAL(3, 2))) PERSISTED, -- Quy đổi tự động 0.00 -> 5.00 sao
        [EvaluatedByEmployeeId] VARCHAR(12)      NULL,
        [EvaluatedAt]           DATETIME         NULL,
        [EvaluationComment]     NVARCHAR(1000)   NULL,
        [StartDate]             DATETIME         NULL,
        [DueDate]               DATETIME         NULL,
        [CompletedAt]           DATETIME         NULL,
        [CreateTime]            DATETIME         NOT NULL CONSTRAINT [DF_TodoTask_CreateTime] DEFAULT (GETDATE()),
        [UpdateTime]            DATETIME         NULL,
        [UpdateBy]              VARCHAR(12)      NULL,
        [IsDeleted]             BIT              NOT NULL CONSTRAINT [DF_TodoTask_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_TodoTask] PRIMARY KEY CLUSTERED ([TaskId] ASC),
        CONSTRAINT [UQ_TodoTask_Code] UNIQUE ([TaskCode]),
        CONSTRAINT [CK_TodoTask_Status]      CHECK ([Status] IN ('Assigned', 'Testing', 'Completed')),
        CONSTRAINT [CK_TodoTask_Priority]    CHECK ([Priority] BETWEEN 1 AND 4),
        CONSTRAINT [CK_TodoTask_Weight]      CHECK ([Weight] > 0),
        CONSTRAINT [CK_TodoTask_TestResult]  CHECK ([TestResult] IS NULL OR [TestResult] IN ('Passed', 'Returned')),
        CONSTRAINT [CK_TodoTask_Score10]     CHECK ([Score10] IS NULL OR ([Score10] >= 0 AND [Score10] <= 10))
    );


END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [TodoTask] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'TodoTask', @Columns=N'[
{"column": "TaskId", "type": "UNIQUEIDENTIFIER", "nullable": 0, "mode": "key", "default": "(NEWSEQUENTIALID())", "defaultName": "DF_TodoTask_Id"},
{"column": "TaskCode", "type": "VARCHAR(20)", "nullable": 0, "mode": "normal"},
{"column": "Title", "type": "NVARCHAR(250)", "nullable": 0, "mode": "normal"},
{"column": "Description", "type": "NVARCHAR(MAX)", "nullable": 1, "mode": "normal"},
{"column": "ParentTaskId", "type": "UNIQUEIDENTIFIER", "nullable": 1, "mode": "normal", "refTable": "TodoTask", "refColumn": "TaskId"},
{"column": "AssignedByEmployeeId", "type": "VARCHAR(12)", "nullable": 0, "mode": "normal", "refTable": "EmployeeInformation", "refColumn": "Id"},
{"column": "AssignedToEmployeeId", "type": "VARCHAR(12)", "nullable": 1, "mode": "normal", "refTable": "EmployeeInformation", "refColumn": "Id"},
{"column": "AssignedDepartmentId", "type": "VARCHAR(10)", "nullable": 1, "mode": "normal", "refTable": "Department", "refColumn": "Id"},
{"column": "HierarchyLevel", "type": "TINYINT", "nullable": 0, "mode": "normal", "default": "(1)", "defaultName": "DF_TodoTask_Level"},
{"column": "Priority", "type": "TINYINT", "nullable": 0, "mode": "normal", "default": "(2)", "defaultName": "DF_TodoTask_Priority"},
{"column": "Weight", "type": "DECIMAL(5, 2)", "nullable": 0, "mode": "normal", "default": "(1.00)", "defaultName": "DF_TodoTask_Weight"},
{"column": "Status", "type": "VARCHAR(20)", "nullable": 0, "mode": "normal", "default": "(''Assigned'')", "defaultName": "DF_TodoTask_Status"},
{"column": "TesterEmployeeId", "type": "VARCHAR(12)", "nullable": 1, "mode": "normal", "refTable": "EmployeeInformation", "refColumn": "Id"},
{"column": "TestedAt", "type": "DATETIME", "nullable": 1, "mode": "normal"},
{"column": "TestResult", "type": "VARCHAR(20)", "nullable": 1, "mode": "normal"},
{"column": "TestNote", "type": "NVARCHAR(1000)", "nullable": 1, "mode": "normal"},
{"column": "Score10", "type": "DECIMAL(4, 2)", "nullable": 1, "mode": "normal"},
{"column": "StarRating", "type": "AS (CAST(ROUND([Score10] / 2.0, 2) AS DECIMAL(3, 2))) PERSISTED", "nullable": 1, "mode": "computed"},
{"column": "EvaluatedByEmployeeId", "type": "VARCHAR(12)", "nullable": 1, "mode": "normal", "refTable": "EmployeeInformation", "refColumn": "Id"},
{"column": "EvaluatedAt", "type": "DATETIME", "nullable": 1, "mode": "normal"},
{"column": "EvaluationComment", "type": "NVARCHAR(1000)", "nullable": 1, "mode": "normal"},
{"column": "StartDate", "type": "DATETIME", "nullable": 1, "mode": "normal"},
{"column": "DueDate", "type": "DATETIME", "nullable": 1, "mode": "normal"},
{"column": "CompletedAt", "type": "DATETIME", "nullable": 1, "mode": "normal"},
{"column": "CreateTime", "type": "DATETIME", "nullable": 0, "mode": "normal", "default": "(GETDATE())", "defaultName": "DF_TodoTask_CreateTime"},
{"column": "UpdateTime", "type": "DATETIME", "nullable": 1, "mode": "normal"},
{"column": "UpdateBy", "type": "VARCHAR(12)", "nullable": 1, "mode": "normal"},
{"column": "IsDeleted", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_TodoTask_IsDeleted"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [TodoTask].
EXEC #ContellationEnsureKey @Table=N'TodoTask', @Constraint=N'PK_TodoTask', @Kind=N'PRIMARY KEY', @Columns=N'["TaskId"]', @Definition=N'CONSTRAINT [PK_TodoTask] PRIMARY KEY CLUSTERED ([TaskId] ASC)';
EXEC #ContellationEnsureKey @Table=N'TodoTask', @Constraint=N'UQ_TodoTask_Code', @Kind=N'UNIQUE', @Columns=N'["TaskCode"]', @Definition=N'CONSTRAINT [UQ_TodoTask_Code] UNIQUE ([TaskCode])';
GO

-- Chỉnh sửa: tạo khóa ngoại của [TodoTask] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'TodoTask', @Column=N'ParentTaskId', @RefTable=N'TodoTask', @RefColumn=N'TaskId', @Constraint=N'FK_TodoTask_Parent';
EXEC #ContellationEnsureForeignKey @Table=N'TodoTask', @Column=N'AssignedByEmployeeId', @RefTable=N'EmployeeInformation', @RefColumn=N'Id', @Constraint=N'FK_TodoTask_AssignedBy';
EXEC #ContellationEnsureForeignKey @Table=N'TodoTask', @Column=N'AssignedToEmployeeId', @RefTable=N'EmployeeInformation', @RefColumn=N'Id', @Constraint=N'FK_TodoTask_AssignedTo';
EXEC #ContellationEnsureForeignKey @Table=N'TodoTask', @Column=N'AssignedDepartmentId', @RefTable=N'Department', @RefColumn=N'Id', @Constraint=N'FK_TodoTask_Department';
EXEC #ContellationEnsureForeignKey @Table=N'TodoTask', @Column=N'TesterEmployeeId', @RefTable=N'EmployeeInformation', @RefColumn=N'Id', @Constraint=N'FK_TodoTask_Tester';
EXEC #ContellationEnsureForeignKey @Table=N'TodoTask', @Column=N'EvaluatedByEmployeeId', @RefTable=N'EmployeeInformation', @RefColumn=N'Id', @Constraint=N'FK_TodoTask_Evaluator';
GO

-- Chỉnh sửa: tạo index cả khi [TodoTask] đã tồn tại, nếu index trước đó chưa được tạo.
EXEC #ContellationEnsureIndex @Table=N'TodoTask', @Index=N'IX_TodoTask_Assignee_Status', @Sql=N'CREATE NONCLUSTERED INDEX [IX_TodoTask_Assignee_Status] ON [dbo].[TodoTask] ([AssignedToEmployeeId], [Status], [DueDate]) WHERE [IsDeleted] = 0;';
EXEC #ContellationEnsureIndex @Table=N'TodoTask', @Index=N'IX_TodoTask_Department_Status', @Sql=N'CREATE NONCLUSTERED INDEX [IX_TodoTask_Department_Status] ON [dbo].[TodoTask] ([AssignedDepartmentId], [Status]) WHERE [IsDeleted] = 0;';
GO


-- Thêm mới: Bảng [TodoTaskHistory] ghi vết mọi lần chuyển bước (Assigned -> Testing -> Completed hoặc trả lại).
IF OBJECT_ID(N'[dbo].[TodoTaskHistory]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[TodoTaskHistory] (
        [HistoryId]  BIGINT           IDENTITY(1,1) NOT NULL,
        [TaskId]     UNIQUEIDENTIFIER NOT NULL,
        [FromStatus] VARCHAR(20)      NULL,
        [ToStatus]   VARCHAR(20)      NOT NULL,
        [ChangedBy]  VARCHAR(12)      NOT NULL,
        [Note]       NVARCHAR(1000)   NULL,
        [ChangedAt]  DATETIME         NOT NULL CONSTRAINT [DF_TodoTaskHist_ChangedAt] DEFAULT (GETDATE()),
        CONSTRAINT [PK_TodoTaskHistory] PRIMARY KEY CLUSTERED ([HistoryId] ASC),
        CONSTRAINT [CK_TodoTaskHist_ToStatus] CHECK ([ToStatus] IN ('Assigned', 'Testing', 'Completed'))
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [TodoTaskHistory] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'TodoTaskHistory', @Columns=N'[
{"column": "HistoryId", "type": "BIGINT IDENTITY(1,1) NOT NULL", "nullable": 0, "mode": "identity"},
{"column": "TaskId", "type": "UNIQUEIDENTIFIER", "nullable": 0, "mode": "normal", "refTable": "TodoTask", "refColumn": "TaskId"},
{"column": "FromStatus", "type": "VARCHAR(20)", "nullable": 1, "mode": "normal"},
{"column": "ToStatus", "type": "VARCHAR(20)", "nullable": 0, "mode": "normal"},
{"column": "ChangedBy", "type": "VARCHAR(12)", "nullable": 0, "mode": "normal", "refTable": "EmployeeInformation", "refColumn": "Id"},
{"column": "Note", "type": "NVARCHAR(1000)", "nullable": 1, "mode": "normal"},
{"column": "ChangedAt", "type": "DATETIME", "nullable": 0, "mode": "normal", "default": "(GETDATE())", "defaultName": "DF_TodoTaskHist_ChangedAt"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [TodoTaskHistory].
EXEC #ContellationEnsureKey @Table=N'TodoTaskHistory', @Constraint=N'PK_TodoTaskHistory', @Kind=N'PRIMARY KEY', @Columns=N'["HistoryId"]', @Definition=N'CONSTRAINT [PK_TodoTaskHistory] PRIMARY KEY CLUSTERED ([HistoryId] ASC)';
GO

-- Chỉnh sửa: tạo khóa ngoại của [TodoTaskHistory] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'TodoTaskHistory', @Column=N'TaskId', @RefTable=N'TodoTask', @RefColumn=N'TaskId', @Constraint=N'FK_TodoTaskHist_Task';
EXEC #ContellationEnsureForeignKey @Table=N'TodoTaskHistory', @Column=N'ChangedBy', @RefTable=N'EmployeeInformation', @RefColumn=N'Id', @Constraint=N'FK_TodoTaskHist_Employee';
GO


-- Thêm mới: Bảng [TodoTaskComment] cho phép trao đổi trực tiếp trên từng nhiệm vụ.
IF OBJECT_ID(N'[dbo].[TodoTaskComment]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[TodoTaskComment] (
        [CommentId]  BIGINT           IDENTITY(1,1) NOT NULL,
        [TaskId]     UNIQUEIDENTIFIER NOT NULL,
        [IdEmployee] VARCHAR(12)      NOT NULL,
        [Content]    NVARCHAR(2000)   NOT NULL,
        [CreateTime] DATETIME         NOT NULL CONSTRAINT [DF_TodoTaskCmt_CreateTime] DEFAULT (GETDATE()),
        [IsDeleted]  BIT              NOT NULL CONSTRAINT [DF_TodoTaskCmt_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_TodoTaskComment] PRIMARY KEY CLUSTERED ([CommentId] ASC)
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [TodoTaskComment] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'TodoTaskComment', @Columns=N'[
{"column": "CommentId", "type": "BIGINT IDENTITY(1,1) NOT NULL", "nullable": 0, "mode": "identity"},
{"column": "TaskId", "type": "UNIQUEIDENTIFIER", "nullable": 0, "mode": "normal", "refTable": "TodoTask", "refColumn": "TaskId"},
{"column": "IdEmployee", "type": "VARCHAR(12)", "nullable": 0, "mode": "normal", "refTable": "EmployeeInformation", "refColumn": "Id"},
{"column": "Content", "type": "NVARCHAR(2000)", "nullable": 0, "mode": "normal"},
{"column": "CreateTime", "type": "DATETIME", "nullable": 0, "mode": "normal", "default": "(GETDATE())", "defaultName": "DF_TodoTaskCmt_CreateTime"},
{"column": "IsDeleted", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_TodoTaskCmt_IsDeleted"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [TodoTaskComment].
EXEC #ContellationEnsureKey @Table=N'TodoTaskComment', @Constraint=N'PK_TodoTaskComment', @Kind=N'PRIMARY KEY', @Columns=N'["CommentId"]', @Definition=N'CONSTRAINT [PK_TodoTaskComment] PRIMARY KEY CLUSTERED ([CommentId] ASC)';
GO

-- Chỉnh sửa: tạo khóa ngoại của [TodoTaskComment] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'TodoTaskComment', @Column=N'TaskId', @RefTable=N'TodoTask', @RefColumn=N'TaskId', @Constraint=N'FK_TodoTaskCmt_Task';
EXEC #ContellationEnsureForeignKey @Table=N'TodoTaskComment', @Column=N'IdEmployee', @RefTable=N'EmployeeInformation', @RefColumn=N'Id', @Constraint=N'FK_TodoTaskCmt_Employee';
GO


-- ============================================================================
-- PHẦN 4: TÍNH LƯƠNG CHUẨN VIỆT NAM & KPI TẠM TÍNH THEO TO-DO TASK
-- ============================================================================

-- Thêm mới: Bảng [VnPayrollConfig] cấu hình các thông số luật lao động, BHXH/BHYT/BHTN và thuế TNCN Việt Nam
-- có ngày hiệu lực để dễ dàng cập nhật khi Nhà nước thay đổi lương cơ sở / mức giảm trừ gia cảnh mà không cần sửa code.
IF OBJECT_ID(N'[dbo].[VnPayrollConfig]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[VnPayrollConfig] (
        [ConfigId]                INT            IDENTITY(1,1) NOT NULL,
        [ConfigName]              NVARCHAR(150)  NOT NULL,
        [EffectiveFrom]           DATE           NOT NULL,
        [EffectiveTo]             DATE           NULL,
        [BaseReferenceSalary]     DECIMAL(18, 2) NOT NULL, -- Lương cơ sở / mức tham chiếu (vd: 2.340.000 VNĐ)
        [SocialHealthCapFactor]   INT            NOT NULL CONSTRAINT [DF_VnPayCfg_CapFactor] DEFAULT (20), -- Trần BHXH/BHYT = 20 x lương cơ sở
        [Region1MinWage]          DECIMAL(18, 2) NOT NULL, -- Lương tối thiểu Vùng 1 (vd: 4.960.000 VNĐ -> trần BHTN = 20 x Vùng 1)
        [PersonalDeduction]       DECIMAL(18, 2) NOT NULL, -- Giảm trừ bản thân (11.000.000 VNĐ; dễ cập nhật nếu lên 15.500.000)
        [DependentDeduction]      DECIMAL(18, 2) NOT NULL, -- Giảm trừ người phụ thuộc (4.400.000 VNĐ; dễ cập nhật nếu lên 6.200.000)
        [EmpSocialInsRate]        DECIMAL(5, 4)  NOT NULL CONSTRAINT [DF_VnPayCfg_EmpSI] DEFAULT (0.0800), -- NLĐ BHXH 8%
        [EmpHealthInsRate]        DECIMAL(5, 4)  NOT NULL CONSTRAINT [DF_VnPayCfg_EmpHI] DEFAULT (0.0150), -- NLĐ BHYT 1.5%
        [EmpUnempInsRate]         DECIMAL(5, 4)  NOT NULL CONSTRAINT [DF_VnPayCfg_EmpUI] DEFAULT (0.0100), -- NLĐ BHTN 1%
        [ErSocialInsRate]         DECIMAL(5, 4)  NOT NULL CONSTRAINT [DF_VnPayCfg_ErSI]  DEFAULT (0.1750), -- DN BHXH 17.5% (gồm 0.5% TNLĐ-BNN)
        [ErHealthInsRate]         DECIMAL(5, 4)  NOT NULL CONSTRAINT [DF_VnPayCfg_ErHI]  DEFAULT (0.0300), -- DN BHYT 3%
        [ErUnempInsRate]          DECIMAL(5, 4)  NOT NULL CONSTRAINT [DF_VnPayCfg_ErUI]  DEFAULT (0.0100), -- DN BHTN 1%
        [TradeUnionRate]          DECIMAL(5, 4)  NOT NULL CONSTRAINT [DF_VnPayCfg_TU]    DEFAULT (0.0200), -- Kinh phí công đoàn DN 2%
        [OtWeekdayMultiplier]     DECIMAL(4, 2)  NOT NULL CONSTRAINT [DF_VnPayCfg_OtWk]  DEFAULT (1.50),   -- OT ngày thường 150%
        [OtWeekendMultiplier]     DECIMAL(4, 2)  NOT NULL CONSTRAINT [DF_VnPayCfg_OtWe]  DEFAULT (2.00),   -- OT ngày nghỉ hàng tuần 200%
        [OtHolidayMultiplier]     DECIMAL(4, 2)  NOT NULL CONSTRAINT [DF_VnPayCfg_OtHo]  DEFAULT (3.00),   -- OT ngày lễ, Tết 300%
        [NightShiftExtraRate]     DECIMAL(4, 2)  NOT NULL CONSTRAINT [DF_VnPayCfg_Night] DEFAULT (0.30),   -- Phụ cấp làm đêm +30%
        [StandardWorkDaysPerMonth] DECIMAL(4, 2) NOT NULL CONSTRAINT [DF_VnPayCfg_StdD]  DEFAULT (26.00),  -- Hoặc 22 ngày tùy doanh nghiệp
        [StandardHoursPerDay]     DECIMAL(4, 2)  NOT NULL CONSTRAINT [DF_VnPayCfg_StdH]  DEFAULT (8.00),
        [IsActive]                BIT            NOT NULL CONSTRAINT [DF_VnPayCfg_Active] DEFAULT (1),
        [CreateTime]              DATETIME       NOT NULL CONSTRAINT [DF_VnPayCfg_CreateTime] DEFAULT (GETDATE()),
        CONSTRAINT [PK_VnPayrollConfig] PRIMARY KEY CLUSTERED ([ConfigId] ASC)
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [VnPayrollConfig] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'VnPayrollConfig', @Columns=N'[
{"column": "ConfigId", "type": "INT IDENTITY(1,1) NOT NULL", "nullable": 0, "mode": "identity"},
{"column": "ConfigName", "type": "NVARCHAR(150)", "nullable": 0, "mode": "normal"},
{"column": "EffectiveFrom", "type": "DATE", "nullable": 0, "mode": "normal"},
{"column": "EffectiveTo", "type": "DATE", "nullable": 1, "mode": "normal"},
{"column": "BaseReferenceSalary", "type": "DECIMAL(18, 2)", "nullable": 0, "mode": "normal"},
{"column": "SocialHealthCapFactor", "type": "INT", "nullable": 0, "mode": "normal", "default": "(20)", "defaultName": "DF_VnPayCfg_CapFactor"},
{"column": "Region1MinWage", "type": "DECIMAL(18, 2)", "nullable": 0, "mode": "normal"},
{"column": "PersonalDeduction", "type": "DECIMAL(18, 2)", "nullable": 0, "mode": "normal"},
{"column": "DependentDeduction", "type": "DECIMAL(18, 2)", "nullable": 0, "mode": "normal"},
{"column": "EmpSocialInsRate", "type": "DECIMAL(5, 4)", "nullable": 0, "mode": "normal", "default": "(0.0800)", "defaultName": "DF_VnPayCfg_EmpSI"},
{"column": "EmpHealthInsRate", "type": "DECIMAL(5, 4)", "nullable": 0, "mode": "normal", "default": "(0.0150)", "defaultName": "DF_VnPayCfg_EmpHI"},
{"column": "EmpUnempInsRate", "type": "DECIMAL(5, 4)", "nullable": 0, "mode": "normal", "default": "(0.0100)", "defaultName": "DF_VnPayCfg_EmpUI"},
{"column": "ErSocialInsRate", "type": "DECIMAL(5, 4)", "nullable": 0, "mode": "normal", "default": "(0.1750)", "defaultName": "DF_VnPayCfg_ErSI"},
{"column": "ErHealthInsRate", "type": "DECIMAL(5, 4)", "nullable": 0, "mode": "normal", "default": "(0.0300)", "defaultName": "DF_VnPayCfg_ErHI"},
{"column": "ErUnempInsRate", "type": "DECIMAL(5, 4)", "nullable": 0, "mode": "normal", "default": "(0.0100)", "defaultName": "DF_VnPayCfg_ErUI"},
{"column": "TradeUnionRate", "type": "DECIMAL(5, 4)", "nullable": 0, "mode": "normal", "default": "(0.0200)", "defaultName": "DF_VnPayCfg_TU"},
{"column": "OtWeekdayMultiplier", "type": "DECIMAL(4, 2)", "nullable": 0, "mode": "normal", "default": "(1.50)", "defaultName": "DF_VnPayCfg_OtWk"},
{"column": "OtWeekendMultiplier", "type": "DECIMAL(4, 2)", "nullable": 0, "mode": "normal", "default": "(2.00)", "defaultName": "DF_VnPayCfg_OtWe"},
{"column": "OtHolidayMultiplier", "type": "DECIMAL(4, 2)", "nullable": 0, "mode": "normal", "default": "(3.00)", "defaultName": "DF_VnPayCfg_OtHo"},
{"column": "NightShiftExtraRate", "type": "DECIMAL(4, 2)", "nullable": 0, "mode": "normal", "default": "(0.30)", "defaultName": "DF_VnPayCfg_Night"},
{"column": "StandardWorkDaysPerMonth", "type": "DECIMAL(4, 2)", "nullable": 0, "mode": "normal", "default": "(26.00)", "defaultName": "DF_VnPayCfg_StdD"},
{"column": "StandardHoursPerDay", "type": "DECIMAL(4, 2)", "nullable": 0, "mode": "normal", "default": "(8.00)", "defaultName": "DF_VnPayCfg_StdH"},
{"column": "IsActive", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(1)", "defaultName": "DF_VnPayCfg_Active"},
{"column": "CreateTime", "type": "DATETIME", "nullable": 0, "mode": "normal", "default": "(GETDATE())", "defaultName": "DF_VnPayCfg_CreateTime"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [VnPayrollConfig].
EXEC #ContellationEnsureKey @Table=N'VnPayrollConfig', @Constraint=N'PK_VnPayrollConfig', @Kind=N'PRIMARY KEY', @Columns=N'["ConfigId"]', @Definition=N'CONSTRAINT [PK_VnPayrollConfig] PRIMARY KEY CLUSTERED ([ConfigId] ASC)';
GO


-- Thêm mới: Bảng [VnPitTaxBracket] lưu biểu thuế TNCN lũy tiến từng phần (7 bậc theo Luật Thuế TNCN Việt Nam).
IF OBJECT_ID(N'[dbo].[VnPitTaxBracket]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[VnPitTaxBracket] (
        [BracketId]      INT            IDENTITY(1,1) NOT NULL,
        [ConfigId]       INT            NOT NULL,
        [BracketNo]      TINYINT        NOT NULL, -- Bậc 1..7
        [FromAmount]     DECIMAL(18, 2) NOT NULL, -- Thu nhập tính thuế từ (VNĐ/tháng)
        [ToAmount]       DECIMAL(18, 2) NULL,     -- Đến (NULL = không giới hạn, bậc cao nhất)
        [TaxRate]        DECIMAL(5, 4)  NOT NULL, -- 0.05, 0.10, 0.15, 0.20, 0.25, 0.30, 0.35
        [QuickDeduction] DECIMAL(18, 2) NOT NULL, -- Số trừ nhanh (VNĐ) theo công thức Tổng cục Thuế
        CONSTRAINT [PK_VnPitTaxBracket] PRIMARY KEY CLUSTERED ([BracketId] ASC),
        CONSTRAINT [UQ_VnPitTaxBracket_CfgNo] UNIQUE ([ConfigId], [BracketNo])
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [VnPitTaxBracket] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'VnPitTaxBracket', @Columns=N'[
{"column": "BracketId", "type": "INT IDENTITY(1,1) NOT NULL", "nullable": 0, "mode": "identity"},
{"column": "ConfigId", "type": "INT", "nullable": 0, "mode": "normal", "refTable": "VnPayrollConfig", "refColumn": "ConfigId"},
{"column": "BracketNo", "type": "TINYINT", "nullable": 0, "mode": "normal"},
{"column": "FromAmount", "type": "DECIMAL(18, 2)", "nullable": 0, "mode": "normal"},
{"column": "ToAmount", "type": "DECIMAL(18, 2)", "nullable": 1, "mode": "normal"},
{"column": "TaxRate", "type": "DECIMAL(5, 4)", "nullable": 0, "mode": "normal"},
{"column": "QuickDeduction", "type": "DECIMAL(18, 2)", "nullable": 0, "mode": "normal"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [VnPitTaxBracket].
EXEC #ContellationEnsureKey @Table=N'VnPitTaxBracket', @Constraint=N'PK_VnPitTaxBracket', @Kind=N'PRIMARY KEY', @Columns=N'["BracketId"]', @Definition=N'CONSTRAINT [PK_VnPitTaxBracket] PRIMARY KEY CLUSTERED ([BracketId] ASC)';
EXEC #ContellationEnsureKey @Table=N'VnPitTaxBracket', @Constraint=N'UQ_VnPitTaxBracket_CfgNo', @Kind=N'UNIQUE', @Columns=N'["ConfigId","BracketNo"]', @Definition=N'CONSTRAINT [UQ_VnPitTaxBracket_CfgNo] UNIQUE ([ConfigId], [BracketNo])';
GO

-- Chỉnh sửa: tạo khóa ngoại của [VnPitTaxBracket] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'VnPitTaxBracket', @Column=N'ConfigId', @RefTable=N'VnPayrollConfig', @RefColumn=N'ConfigId', @Constraint=N'FK_VnPitTaxBracket_Config';
GO


-- Thêm mới: Bảng [EmployeeContract] quản lý hợp đồng lao động (lương cơ bản, lương đóng BHXH, ngày hiệu lực).
IF OBJECT_ID(N'[dbo].[EmployeeContract]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[EmployeeContract] (
        [ContractId]       INT            IDENTITY(1,1) NOT NULL,
        [ContractNo]       VARCHAR(30)    NOT NULL,
        [IdEmployee]       VARCHAR(12)    NOT NULL,
        [ContractType]     NVARCHAR(50)   NOT NULL, -- Thử việc, Xác định thời hạn, Không xác định thời hạn
        [BaseSalary]       DECIMAL(18, 2) NOT NULL, -- Lương thỏa thuận
        [InsuranceSalary]  DECIMAL(18, 2) NOT NULL, -- Mức lương làm căn cứ đóng BHXH/BHYT/BHTN
        [KpiBonusBase]     DECIMAL(18, 2) NOT NULL CONSTRAINT [DF_EmpContract_KpiBase] DEFAULT (0), -- Quỹ thưởng KPI chuẩn/tháng
        [RegionCode]       TINYINT        NOT NULL CONSTRAINT [DF_EmpContract_Region] DEFAULT (1), -- Vùng lương 1..4
        [EffectiveFrom]    DATE           NOT NULL,
        [EffectiveTo]      DATE           NULL,
        [IsActive]         BIT            NOT NULL CONSTRAINT [DF_EmpContract_Active] DEFAULT (1),
        [CreateTime]       DATETIME       NOT NULL CONSTRAINT [DF_EmpContract_CreateTime] DEFAULT (GETDATE()),
        [UpdateBy]         VARCHAR(12)    NULL,
        CONSTRAINT [PK_EmployeeContract] PRIMARY KEY CLUSTERED ([ContractId] ASC),
        CONSTRAINT [UQ_EmployeeContract_No] UNIQUE ([ContractNo])
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [EmployeeContract] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'EmployeeContract', @Columns=N'[
{"column": "ContractId", "type": "INT IDENTITY(1,1) NOT NULL", "nullable": 0, "mode": "identity"},
{"column": "ContractNo", "type": "VARCHAR(30)", "nullable": 0, "mode": "normal"},
{"column": "IdEmployee", "type": "VARCHAR(12)", "nullable": 0, "mode": "normal", "refTable": "EmployeeInformation", "refColumn": "Id"},
{"column": "ContractType", "type": "NVARCHAR(50)", "nullable": 0, "mode": "normal"},
{"column": "BaseSalary", "type": "DECIMAL(18, 2)", "nullable": 0, "mode": "normal"},
{"column": "InsuranceSalary", "type": "DECIMAL(18, 2)", "nullable": 0, "mode": "normal"},
{"column": "KpiBonusBase", "type": "DECIMAL(18, 2)", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_EmpContract_KpiBase"},
{"column": "RegionCode", "type": "TINYINT", "nullable": 0, "mode": "normal", "default": "(1)", "defaultName": "DF_EmpContract_Region"},
{"column": "EffectiveFrom", "type": "DATE", "nullable": 0, "mode": "normal"},
{"column": "EffectiveTo", "type": "DATE", "nullable": 1, "mode": "normal"},
{"column": "IsActive", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(1)", "defaultName": "DF_EmpContract_Active"},
{"column": "CreateTime", "type": "DATETIME", "nullable": 0, "mode": "normal", "default": "(GETDATE())", "defaultName": "DF_EmpContract_CreateTime"},
{"column": "UpdateBy", "type": "VARCHAR(12)", "nullable": 1, "mode": "normal"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [EmployeeContract].
EXEC #ContellationEnsureKey @Table=N'EmployeeContract', @Constraint=N'PK_EmployeeContract', @Kind=N'PRIMARY KEY', @Columns=N'["ContractId"]', @Definition=N'CONSTRAINT [PK_EmployeeContract] PRIMARY KEY CLUSTERED ([ContractId] ASC)';
EXEC #ContellationEnsureKey @Table=N'EmployeeContract', @Constraint=N'UQ_EmployeeContract_No', @Kind=N'UNIQUE', @Columns=N'["ContractNo"]', @Definition=N'CONSTRAINT [UQ_EmployeeContract_No] UNIQUE ([ContractNo])';
GO

-- Chỉnh sửa: tạo khóa ngoại của [EmployeeContract] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'EmployeeContract', @Column=N'IdEmployee', @RefTable=N'EmployeeInformation', @RefColumn=N'Id', @Constraint=N'FK_EmpContract_Employee';
GO


-- Thêm mới: Bảng [EmployeeAllowance] quản lý các khoản phụ cấp (ăn trưa, đi lại, điện thoại, chức vụ...) có phân biệt chịu thuế & đóng BH.
IF OBJECT_ID(N'[dbo].[EmployeeAllowance]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[EmployeeAllowance] (
        [AllowanceId]        INT            IDENTITY(1,1) NOT NULL,
        [IdEmployee]         VARCHAR(12)    NOT NULL,
        [AllowanceName]      NVARCHAR(100)  NOT NULL,
        [Amount]             DECIMAL(18, 2) NOT NULL,
        [IsTaxable]          BIT            NOT NULL CONSTRAINT [DF_EmpAllow_Tax] DEFAULT (1), -- Vd: Ăn trưa <= 730k miễn thuế TNCN
        [IsInsuranceSubject] BIT            NOT NULL CONSTRAINT [DF_EmpAllow_Ins] DEFAULT (0),
        [EffectiveFrom]      DATE           NOT NULL,
        [EffectiveTo]        DATE           NULL,
        [IsDeleted]          BIT            NOT NULL CONSTRAINT [DF_EmpAllow_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_EmployeeAllowance] PRIMARY KEY CLUSTERED ([AllowanceId] ASC)
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [EmployeeAllowance] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'EmployeeAllowance', @Columns=N'[
{"column": "AllowanceId", "type": "INT IDENTITY(1,1) NOT NULL", "nullable": 0, "mode": "identity"},
{"column": "IdEmployee", "type": "VARCHAR(12)", "nullable": 0, "mode": "normal", "refTable": "EmployeeInformation", "refColumn": "Id"},
{"column": "AllowanceName", "type": "NVARCHAR(100)", "nullable": 0, "mode": "normal"},
{"column": "Amount", "type": "DECIMAL(18, 2)", "nullable": 0, "mode": "normal"},
{"column": "IsTaxable", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(1)", "defaultName": "DF_EmpAllow_Tax"},
{"column": "IsInsuranceSubject", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_EmpAllow_Ins"},
{"column": "EffectiveFrom", "type": "DATE", "nullable": 0, "mode": "normal"},
{"column": "EffectiveTo", "type": "DATE", "nullable": 1, "mode": "normal"},
{"column": "IsDeleted", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_EmpAllow_IsDeleted"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [EmployeeAllowance].
EXEC #ContellationEnsureKey @Table=N'EmployeeAllowance', @Constraint=N'PK_EmployeeAllowance', @Kind=N'PRIMARY KEY', @Columns=N'["AllowanceId"]', @Definition=N'CONSTRAINT [PK_EmployeeAllowance] PRIMARY KEY CLUSTERED ([AllowanceId] ASC)';
GO

-- Chỉnh sửa: tạo khóa ngoại của [EmployeeAllowance] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'EmployeeAllowance', @Column=N'IdEmployee', @RefTable=N'EmployeeInformation', @RefColumn=N'Id', @Constraint=N'FK_EmpAllow_Employee';
GO


-- Thêm mới: Bảng [PayrollPeriod] quản lý kỳ tính lương theo Tháng/Năm và trạng thái chốt kỳ.
IF OBJECT_ID(N'[dbo].[PayrollPeriod]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[PayrollPeriod] (
        [PeriodId]         VARCHAR(10)   NOT NULL, -- Vd: '2026-12'
        [YearNum]          SMALLINT      NOT NULL,
        [MonthNum]         TINYINT       NOT NULL,
        [FromDate]         DATE          NOT NULL,
        [ToDate]           DATE          NOT NULL,
        [StandardWorkDays] DECIMAL(4, 2) NOT NULL CONSTRAINT [DF_PayPeriod_StdDays] DEFAULT (26.00),
        [Status]           VARCHAR(20)   NOT NULL CONSTRAINT [DF_PayPeriod_Status] DEFAULT ('Draft'), -- Draft, Calculated, Approved, Paid
        [CreateTime]       DATETIME      NOT NULL CONSTRAINT [DF_PayPeriod_CreateTime] DEFAULT (GETDATE()),
        [ApprovedBy]       VARCHAR(12)   NULL,
        [ApprovedAt]       DATETIME      NULL,
        CONSTRAINT [PK_PayrollPeriod] PRIMARY KEY CLUSTERED ([PeriodId] ASC),
        CONSTRAINT [UQ_PayrollPeriod_YM] UNIQUE ([YearNum], [MonthNum]),
        CONSTRAINT [CK_PayrollPeriod_Month]  CHECK ([MonthNum] BETWEEN 1 AND 12),
        CONSTRAINT [CK_PayrollPeriod_Status] CHECK ([Status] IN ('Draft', 'Calculated', 'Approved', 'Paid'))
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [PayrollPeriod] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'PayrollPeriod', @Columns=N'[
{"column": "PeriodId", "type": "VARCHAR(10)", "nullable": 0, "mode": "key"},
{"column": "YearNum", "type": "SMALLINT", "nullable": 0, "mode": "normal"},
{"column": "MonthNum", "type": "TINYINT", "nullable": 0, "mode": "normal"},
{"column": "FromDate", "type": "DATE", "nullable": 0, "mode": "normal"},
{"column": "ToDate", "type": "DATE", "nullable": 0, "mode": "normal"},
{"column": "StandardWorkDays", "type": "DECIMAL(4, 2)", "nullable": 0, "mode": "normal", "default": "(26.00)", "defaultName": "DF_PayPeriod_StdDays"},
{"column": "Status", "type": "VARCHAR(20)", "nullable": 0, "mode": "normal", "default": "(''Draft'')", "defaultName": "DF_PayPeriod_Status"},
{"column": "CreateTime", "type": "DATETIME", "nullable": 0, "mode": "normal", "default": "(GETDATE())", "defaultName": "DF_PayPeriod_CreateTime"},
{"column": "ApprovedBy", "type": "VARCHAR(12)", "nullable": 1, "mode": "normal"},
{"column": "ApprovedAt", "type": "DATETIME", "nullable": 1, "mode": "normal"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [PayrollPeriod].
EXEC #ContellationEnsureKey @Table=N'PayrollPeriod', @Constraint=N'PK_PayrollPeriod', @Kind=N'PRIMARY KEY', @Columns=N'["PeriodId"]', @Definition=N'CONSTRAINT [PK_PayrollPeriod] PRIMARY KEY CLUSTERED ([PeriodId] ASC)';
EXEC #ContellationEnsureKey @Table=N'PayrollPeriod', @Constraint=N'UQ_PayrollPeriod_YM', @Kind=N'UNIQUE', @Columns=N'["YearNum","MonthNum"]', @Definition=N'CONSTRAINT [UQ_PayrollPeriod_YM] UNIQUE ([YearNum], [MonthNum])';
GO


-- Thêm mới: Bảng [EmployeeKpiSummary] lưu kết quả KPI theo kỳ, tạm thời tổng hợp trực tiếp từ [TodoTask]
-- dựa trên trọng số [Weight], điểm thang 10 ([Score10]) và tỷ lệ hoàn thành đúng hạn.
IF OBJECT_ID(N'[dbo].[EmployeeKpiSummary]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[EmployeeKpiSummary] (
        [KpiSummaryId]   BIGINT         IDENTITY(1,1) NOT NULL,
        [PeriodId]       VARCHAR(10)    NOT NULL,
        [IdEmployee]     VARCHAR(12)    NOT NULL,
        [TotalTasks]     INT            NOT NULL CONSTRAINT [DF_KpiSum_Total] DEFAULT (0),
        [CompletedTasks] INT            NOT NULL CONSTRAINT [DF_KpiSum_Comp]  DEFAULT (0),
        [OnTimeTasks]    INT            NOT NULL CONSTRAINT [DF_KpiSum_OnT]   DEFAULT (0),
        [TotalWeight]    DECIMAL(10, 2) NOT NULL CONSTRAINT [DF_KpiSum_Wt]    DEFAULT (0),
        [KpiScore10]     DECIMAL(4, 2)  NOT NULL CONSTRAINT [DF_KpiSum_Sc10]  DEFAULT (0), -- Điểm KPI bình quân gia quyền (0..10)
        [KpiStar5]       AS (CAST(ROUND([KpiScore10] / 2.0, 2) AS DECIMAL(3, 2))) PERSISTED, -- Quy đổi 0..5 sao
        [KpiGrade]       VARCHAR(5)     NULL, -- A+, A, B, C, D
        [KpiBonusRate]   DECIMAL(5, 4)  NOT NULL CONSTRAINT [DF_KpiSum_Rate]  DEFAULT (0), -- Hệ số thưởng KPI (vd: 1.20 = 120%)
        [KpiBonusAmount] DECIMAL(18, 2) NOT NULL CONSTRAINT [DF_KpiSum_Amt]   DEFAULT (0),
        [CalculatedAt]   DATETIME       NOT NULL CONSTRAINT [DF_KpiSum_Calc]  DEFAULT (GETDATE()),
        [CalculatedBy]   VARCHAR(12)    NULL,
        CONSTRAINT [PK_EmployeeKpiSummary] PRIMARY KEY CLUSTERED ([KpiSummaryId] ASC),
        CONSTRAINT [UQ_EmployeeKpiSummary_PeriodEmp] UNIQUE ([PeriodId], [IdEmployee])
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [EmployeeKpiSummary] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'EmployeeKpiSummary', @Columns=N'[
{"column": "KpiSummaryId", "type": "BIGINT IDENTITY(1,1) NOT NULL", "nullable": 0, "mode": "identity"},
{"column": "PeriodId", "type": "VARCHAR(10)", "nullable": 0, "mode": "normal", "refTable": "PayrollPeriod", "refColumn": "PeriodId"},
{"column": "IdEmployee", "type": "VARCHAR(12)", "nullable": 0, "mode": "normal", "refTable": "EmployeeInformation", "refColumn": "Id"},
{"column": "TotalTasks", "type": "INT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_KpiSum_Total"},
{"column": "CompletedTasks", "type": "INT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_KpiSum_Comp"},
{"column": "OnTimeTasks", "type": "INT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_KpiSum_OnT"},
{"column": "TotalWeight", "type": "DECIMAL(10, 2)", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_KpiSum_Wt"},
{"column": "KpiScore10", "type": "DECIMAL(4, 2)", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_KpiSum_Sc10"},
{"column": "KpiStar5", "type": "AS (CAST(ROUND([KpiScore10] / 2.0, 2) AS DECIMAL(3, 2))) PERSISTED", "nullable": 1, "mode": "computed"},
{"column": "KpiGrade", "type": "VARCHAR(5)", "nullable": 1, "mode": "normal"},
{"column": "KpiBonusRate", "type": "DECIMAL(5, 4)", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_KpiSum_Rate"},
{"column": "KpiBonusAmount", "type": "DECIMAL(18, 2)", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_KpiSum_Amt"},
{"column": "CalculatedAt", "type": "DATETIME", "nullable": 0, "mode": "normal", "default": "(GETDATE())", "defaultName": "DF_KpiSum_Calc"},
{"column": "CalculatedBy", "type": "VARCHAR(12)", "nullable": 1, "mode": "normal"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [EmployeeKpiSummary].
EXEC #ContellationEnsureKey @Table=N'EmployeeKpiSummary', @Constraint=N'PK_EmployeeKpiSummary', @Kind=N'PRIMARY KEY', @Columns=N'["KpiSummaryId"]', @Definition=N'CONSTRAINT [PK_EmployeeKpiSummary] PRIMARY KEY CLUSTERED ([KpiSummaryId] ASC)';
EXEC #ContellationEnsureKey @Table=N'EmployeeKpiSummary', @Constraint=N'UQ_EmployeeKpiSummary_PeriodEmp', @Kind=N'UNIQUE', @Columns=N'["PeriodId","IdEmployee"]', @Definition=N'CONSTRAINT [UQ_EmployeeKpiSummary_PeriodEmp] UNIQUE ([PeriodId], [IdEmployee])';
GO

-- Chỉnh sửa: tạo khóa ngoại của [EmployeeKpiSummary] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'EmployeeKpiSummary', @Column=N'PeriodId', @RefTable=N'PayrollPeriod', @RefColumn=N'PeriodId', @Constraint=N'FK_KpiSum_Period';
EXEC #ContellationEnsureForeignKey @Table=N'EmployeeKpiSummary', @Column=N'IdEmployee', @RefTable=N'EmployeeInformation', @RefColumn=N'Id', @Constraint=N'FK_KpiSum_Employee';
GO


-- Chỉnh sửa từ bảng gốc [Pay]:
--   - Bản gốc chưa có Primary Key và chưa có Foreign Key tới [EmployeeInformation]; bổ sung [PK_Pay], [FK_Pay_EmployeeInformation], [FK_Pay_PayrollPeriod].
--   - Đổi [BaseSalary], [Allowance], [Bonus], [PIT], [SocialInsurance], [HealthInsurance] từ money/real sang decimal(18,2)
--     để tính tiền VNĐ chính xác tuyệt đối, không bị sai số dấu phẩy động của kiểu real.
--   - Bổ sung đầy đủ các cột lương chuẩn VN: BHTN, phần BH DN đóng, tiền OT, thưởng KPI, Gross, thu nhập tính thuế, giảm trừ gia cảnh, NetSalary.
IF OBJECT_ID(N'[dbo].[Pay]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[Pay] (
        [Id]                         VARCHAR(20)    NOT NULL, -- Mở rộng từ varchar(10) -> varchar(20) để chứa mã kỳ + mã NV
        [PeriodId]                   VARCHAR(10)    NULL,     -- Thêm mới: Liên kết kỳ lương
        [IdEmployee]                 VARCHAR(12)    NOT NULL,
        [BaseSalary]                 DECIMAL(18, 2) NULL,
        [InsuranceSalary]            DECIMAL(18, 2) NULL,     -- Thêm mới: Lương đóng bảo hiểm sau áp trần
        [TotalWorkDay]               DECIMAL(10, 2) NULL,     -- Sửa từ decimal(18,0) -> decimal(10,2)
        [ActualBasePay]              DECIMAL(18, 2) NULL,     -- Thêm mới: Lương theo ngày công thực tế
        [OvertimePay]                DECIMAL(18, 2) NULL,     -- Thêm mới: Tổng tiền làm thêm giờ & ca đêm
        [Allowance]                  DECIMAL(18, 2) NULL,     -- Tổng phụ cấp chịu thuế
        [NonTaxableAllowance]        DECIMAL(18, 2) NULL,     -- Thêm mới: Phụ cấp miễn thuế (vd: ăn trưa trong định mức)
        [Bonus]                      DECIMAL(18, 2) NULL,     -- Thưởng khác
        [KpiBonus]                   DECIMAL(18, 2) NULL,     -- Thêm mới: Thưởng KPI tính từ To-do Task
        [GrossSalary]                DECIMAL(18, 2) NULL,     -- Thêm mới: Tổng thu nhập trước khấu trừ
        [SocialInsurance]            DECIMAL(18, 2) NULL,     -- Sửa từ real -> decimal(18,2) (NLĐ 8%)
        [HealthInsurance]            DECIMAL(18, 2) NULL,     -- Sửa từ real -> decimal(18,2) (NLĐ 1.5%)
        [UnemploymentInsurance]      DECIMAL(18, 2) NULL,     -- Thêm mới: BHTN NLĐ 1%
        [EmployerSocialInsurance]    DECIMAL(18, 2) NULL,     -- Thêm mới: BHXH DN đóng 17.5%
        [EmployerHealthInsurance]    DECIMAL(18, 2) NULL,     -- Thêm mới: BHYT DN đóng 3%
        [EmployerUnemploymentIns]    DECIMAL(18, 2) NULL,     -- Thêm mới: BHTN DN đóng 1%
        [PersonalDeduction]          DECIMAL(18, 2) NULL,     -- Thêm mới: Giảm trừ bản thân
        [DependentDeduction]         DECIMAL(18, 2) NULL,     -- Thêm mới: Giảm trừ người phụ thuộc
        [TaxableIncome]              DECIMAL(18, 2) NULL,     -- Thêm mới: Thu nhập tính thuế TNCN
        [PIT]                        DECIMAL(18, 2) NULL,     -- Sửa từ real -> decimal(18,2) (Thuế TNCN 7 bậc)
        [OtherDeduction]             DECIMAL(18, 2) NULL,     -- Thêm mới: Khấu trừ khác (tạm ứng, phạt...)
        [NetSalary]                  DECIMAL(18, 2) NULL,     -- Thêm mới: Lương thực lĩnh
        [PayrollStatus]              VARCHAR(20)    NOT NULL CONSTRAINT [DF_Pay_Status] DEFAULT ('Draft'),
        [Date]                       DATE           NULL,
        [CreateTime]                 DATETIME       NOT NULL CONSTRAINT [DF_Pay_CreateTime] DEFAULT (GETDATE()),
        [UpdateBy]                   VARCHAR(12)    NULL,
        [IsDeleted]                  BIT            NULL CONSTRAINT [DF_Pay_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_Pay] PRIMARY KEY CLUSTERED ([Id] ASC),
        CONSTRAINT [CK_Pay_Status] CHECK ([PayrollStatus] IN ('Draft', 'Calculated', 'Approved', 'Paid'))
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [Pay] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'Pay', @Columns=N'[
{"column": "Id", "type": "VARCHAR(20)", "nullable": 0, "mode": "key"},
{"column": "PeriodId", "type": "VARCHAR(10)", "nullable": 1, "mode": "normal", "refTable": "PayrollPeriod", "refColumn": "PeriodId"},
{"column": "IdEmployee", "type": "VARCHAR(12)", "nullable": 0, "mode": "normal", "refTable": "EmployeeInformation", "refColumn": "Id"},
{"column": "BaseSalary", "type": "DECIMAL(18, 2)", "nullable": 1, "mode": "normal"},
{"column": "InsuranceSalary", "type": "DECIMAL(18, 2)", "nullable": 1, "mode": "normal"},
{"column": "TotalWorkDay", "type": "DECIMAL(10, 2)", "nullable": 1, "mode": "normal"},
{"column": "ActualBasePay", "type": "DECIMAL(18, 2)", "nullable": 1, "mode": "normal"},
{"column": "OvertimePay", "type": "DECIMAL(18, 2)", "nullable": 1, "mode": "normal"},
{"column": "Allowance", "type": "DECIMAL(18, 2)", "nullable": 1, "mode": "normal"},
{"column": "NonTaxableAllowance", "type": "DECIMAL(18, 2)", "nullable": 1, "mode": "normal"},
{"column": "Bonus", "type": "DECIMAL(18, 2)", "nullable": 1, "mode": "normal"},
{"column": "KpiBonus", "type": "DECIMAL(18, 2)", "nullable": 1, "mode": "normal"},
{"column": "GrossSalary", "type": "DECIMAL(18, 2)", "nullable": 1, "mode": "normal"},
{"column": "SocialInsurance", "type": "DECIMAL(18, 2)", "nullable": 1, "mode": "normal"},
{"column": "HealthInsurance", "type": "DECIMAL(18, 2)", "nullable": 1, "mode": "normal"},
{"column": "UnemploymentInsurance", "type": "DECIMAL(18, 2)", "nullable": 1, "mode": "normal"},
{"column": "EmployerSocialInsurance", "type": "DECIMAL(18, 2)", "nullable": 1, "mode": "normal"},
{"column": "EmployerHealthInsurance", "type": "DECIMAL(18, 2)", "nullable": 1, "mode": "normal"},
{"column": "EmployerUnemploymentIns", "type": "DECIMAL(18, 2)", "nullable": 1, "mode": "normal"},
{"column": "PersonalDeduction", "type": "DECIMAL(18, 2)", "nullable": 1, "mode": "normal"},
{"column": "DependentDeduction", "type": "DECIMAL(18, 2)", "nullable": 1, "mode": "normal"},
{"column": "TaxableIncome", "type": "DECIMAL(18, 2)", "nullable": 1, "mode": "normal"},
{"column": "PIT", "type": "DECIMAL(18, 2)", "nullable": 1, "mode": "normal"},
{"column": "OtherDeduction", "type": "DECIMAL(18, 2)", "nullable": 1, "mode": "normal"},
{"column": "NetSalary", "type": "DECIMAL(18, 2)", "nullable": 1, "mode": "normal"},
{"column": "PayrollStatus", "type": "VARCHAR(20)", "nullable": 0, "mode": "normal", "default": "(''Draft'')", "defaultName": "DF_Pay_Status"},
{"column": "Date", "type": "DATE", "nullable": 1, "mode": "normal"},
{"column": "CreateTime", "type": "DATETIME", "nullable": 0, "mode": "normal", "default": "(GETDATE())", "defaultName": "DF_Pay_CreateTime"},
{"column": "UpdateBy", "type": "VARCHAR(12)", "nullable": 1, "mode": "normal"},
{"column": "IsDeleted", "type": "BIT", "nullable": 1, "mode": "normal", "default": "(0)", "defaultName": "DF_Pay_IsDeleted"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [Pay].
EXEC #ContellationEnsureKey @Table=N'Pay', @Constraint=N'PK_Pay', @Kind=N'PRIMARY KEY', @Columns=N'["Id"]', @Definition=N'CONSTRAINT [PK_Pay] PRIMARY KEY CLUSTERED ([Id] ASC)';
GO

-- Chỉnh sửa: tạo khóa ngoại của [Pay] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'Pay', @Column=N'IdEmployee', @RefTable=N'EmployeeInformation', @RefColumn=N'Id', @Constraint=N'FK_Pay_EmployeeInformation';
EXEC #ContellationEnsureForeignKey @Table=N'Pay', @Column=N'PeriodId', @RefTable=N'PayrollPeriod', @RefColumn=N'PeriodId', @Constraint=N'FK_Pay_PayrollPeriod';
GO


-- Thêm mới: Bảng [PayrollDetail] lưu diễn giải chi tiết từng dòng thu nhập/khấu trừ để xuất phiếu lương (Payslip).
IF OBJECT_ID(N'[dbo].[PayrollDetail]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[PayrollDetail] (
        [DetailId]    BIGINT         IDENTITY(1,1) NOT NULL,
        [PayId]       VARCHAR(20)    NOT NULL,
        [ItemType]    VARCHAR(20)    NOT NULL, -- Earning (Thu nhập), Deduction (Khấu trừ), EmployerCost (Chi phí DN)
        [ItemCode]    VARCHAR(30)    NOT NULL,
        [ItemName]    NVARCHAR(150)  NOT NULL,
        [Amount]      DECIMAL(18, 2) NOT NULL,
        [Note]        NVARCHAR(300)  NULL,
        CONSTRAINT [PK_PayrollDetail] PRIMARY KEY CLUSTERED ([DetailId] ASC),
        CONSTRAINT [CK_PayrollDetail_Type] CHECK ([ItemType] IN ('Earning', 'Deduction', 'EmployerCost'))
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [PayrollDetail] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'PayrollDetail', @Columns=N'[
{"column": "DetailId", "type": "BIGINT IDENTITY(1,1) NOT NULL", "nullable": 0, "mode": "identity"},
{"column": "PayId", "type": "VARCHAR(20)", "nullable": 0, "mode": "normal", "refTable": "Pay", "refColumn": "Id"},
{"column": "ItemType", "type": "VARCHAR(20)", "nullable": 0, "mode": "normal"},
{"column": "ItemCode", "type": "VARCHAR(30)", "nullable": 0, "mode": "normal"},
{"column": "ItemName", "type": "NVARCHAR(150)", "nullable": 0, "mode": "normal"},
{"column": "Amount", "type": "DECIMAL(18, 2)", "nullable": 0, "mode": "normal"},
{"column": "Note", "type": "NVARCHAR(300)", "nullable": 1, "mode": "normal"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [PayrollDetail].
EXEC #ContellationEnsureKey @Table=N'PayrollDetail', @Constraint=N'PK_PayrollDetail', @Kind=N'PRIMARY KEY', @Columns=N'["DetailId"]', @Definition=N'CONSTRAINT [PK_PayrollDetail] PRIMARY KEY CLUSTERED ([DetailId] ASC)';
GO

-- Chỉnh sửa: tạo khóa ngoại của [PayrollDetail] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'PayrollDetail', @Column=N'PayId', @RefTable=N'Pay', @RefColumn=N'Id', @Constraint=N'FK_PayrollDetail_Pay';
GO


-- Thêm mới: Stored Procedure [sp_CalculateEmployeeKpiFromTasks] tính KPI tạm thời theo To-do Task
-- cho một nhân viên (hoặc toàn bộ nhân viên đang làm việc) trong kỳ @PeriodId.
CREATE OR ALTER PROCEDURE [dbo].[sp_CalculateEmployeeKpiFromTasks]
    @PeriodId     VARCHAR(10),
    @IdEmployee   VARCHAR(12) = NULL,
    @CalculatedBy VARCHAR(12) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @FromDate DATE, @ToDate DATE;
    SELECT @FromDate = [FromDate], @ToDate = [ToDate]
    FROM [dbo].[PayrollPeriod]
    WHERE [PeriodId] = @PeriodId;

    IF @FromDate IS NULL
    BEGIN
        RAISERROR(N'Không tìm thấy kỳ lương [%s] trong bảng PayrollPeriod.', 16, 1, @PeriodId);
        RETURN;
    END

    ;WITH TaskAgg AS (
        SELECT
            e.[Id] AS [IdEmployee],
            COUNT(t.[TaskId]) AS [TotalTasks],
            SUM(CASE WHEN t.[Status] = 'Completed' THEN 1 ELSE 0 END) AS [CompletedTasks],
            SUM(CASE WHEN t.[Status] = 'Completed' AND (t.[DueDate] IS NULL OR t.[CompletedAt] <= t.[DueDate]) THEN 1 ELSE 0 END) AS [OnTimeTasks],
            ISNULL(SUM(CASE WHEN t.[Status] = 'Completed' AND t.[Score10] IS NOT NULL THEN t.[Weight] ELSE 0 END), 0) AS [TotalWeight],
            CASE
                WHEN ISNULL(SUM(CASE WHEN t.[Status] = 'Completed' AND t.[Score10] IS NOT NULL THEN t.[Weight] ELSE 0 END), 0) > 0
                THEN CAST(ROUND(
                    SUM(CASE WHEN t.[Status] = 'Completed' AND t.[Score10] IS NOT NULL THEN t.[Score10] * t.[Weight] ELSE 0 END)
                    / SUM(CASE WHEN t.[Status] = 'Completed' AND t.[Score10] IS NOT NULL THEN t.[Weight] ELSE 0 END)
                , 2) AS DECIMAL(4, 2))
                ELSE CAST(0.00 AS DECIMAL(4, 2))
            END AS [KpiScore10],
            ISNULL(c.[KpiBonusBase], 0) AS [KpiBonusBase]
        FROM [dbo].[EmployeeInformation] e
        LEFT JOIN [dbo].[TodoTask] t
            ON t.[AssignedToEmployeeId] = e.[Id]
           AND t.[IsDeleted] = 0
           AND (
                (t.[CompletedAt] IS NOT NULL AND CAST(t.[CompletedAt] AS DATE) BETWEEN @FromDate AND @ToDate)
                OR (t.[DueDate] IS NOT NULL AND CAST(t.[DueDate] AS DATE) BETWEEN @FromDate AND @ToDate)
           )
        OUTER APPLY (
            SELECT TOP 1 ec.[KpiBonusBase]
            FROM [dbo].[EmployeeContract] ec
            WHERE ec.[IdEmployee] = e.[Id]
              AND ec.[IsActive] = 1
              AND ec.[EffectiveFrom] <= @ToDate
              AND (ec.[EffectiveTo] IS NULL OR ec.[EffectiveTo] >= @FromDate)
            ORDER BY ec.[EffectiveFrom] DESC
        ) c
        WHERE e.[IsDeleted] = 0
          AND e.[EmploymentStatus] IN ('Probation', 'Active')
          AND (@IdEmployee IS NULL OR e.[Id] = @IdEmployee)
        GROUP BY e.[Id], c.[KpiBonusBase]
    ),
    Scored AS (
        SELECT
            ta.*,
            CASE
                WHEN ta.[KpiScore10] >= 9.00 THEN 'A+'
                WHEN ta.[KpiScore10] >= 8.00 THEN 'A'
                WHEN ta.[KpiScore10] >= 6.50 THEN 'B'
                WHEN ta.[KpiScore10] >= 5.00 THEN 'C'
                ELSE 'D'
            END AS [KpiGrade],
            CASE
                WHEN ta.[KpiScore10] >= 9.00 THEN CAST(1.2000 AS DECIMAL(5, 4)) -- Xuất sắc: 120% quỹ thưởng KPI
                WHEN ta.[KpiScore10] >= 8.00 THEN CAST(1.0000 AS DECIMAL(5, 4)) -- Tốt: 100%
                WHEN ta.[KpiScore10] >= 6.50 THEN CAST(0.8000 AS DECIMAL(5, 4)) -- Khá: 80%
                WHEN ta.[KpiScore10] >= 5.00 THEN CAST(0.5000 AS DECIMAL(5, 4)) -- Trung bình: 50%
                ELSE CAST(0.0000 AS DECIMAL(5, 4))                              -- Chưa đạt: 0%
            END AS [KpiBonusRate]
        FROM TaskAgg ta
    )
    MERGE [dbo].[EmployeeKpiSummary] AS tgt
    USING Scored AS src
    ON tgt.[PeriodId] = @PeriodId AND tgt.[IdEmployee] = src.[IdEmployee]
    WHEN MATCHED THEN
        UPDATE SET
            tgt.[TotalTasks]     = src.[TotalTasks],
            tgt.[CompletedTasks] = src.[CompletedTasks],
            tgt.[OnTimeTasks]    = src.[OnTimeTasks],
            tgt.[TotalWeight]    = src.[TotalWeight],
            tgt.[KpiScore10]     = src.[KpiScore10],
            tgt.[KpiGrade]       = src.[KpiGrade],
            tgt.[KpiBonusRate]   = src.[KpiBonusRate],
            tgt.[KpiBonusAmount] = ROUND(src.[KpiBonusBase] * src.[KpiBonusRate], 0),
            tgt.[CalculatedAt]   = GETDATE(),
            tgt.[CalculatedBy]   = @CalculatedBy
    WHEN NOT MATCHED BY TARGET THEN
        INSERT ([PeriodId], [IdEmployee], [TotalTasks], [CompletedTasks], [OnTimeTasks], [TotalWeight],
                [KpiScore10], [KpiGrade], [KpiBonusRate], [KpiBonusAmount], [CalculatedBy])
        VALUES (@PeriodId, src.[IdEmployee], src.[TotalTasks], src.[CompletedTasks], src.[OnTimeTasks], src.[TotalWeight],
                src.[KpiScore10], src.[KpiGrade], src.[KpiBonusRate], ROUND(src.[KpiBonusBase] * src.[KpiBonusRate], 0), @CalculatedBy);

    SELECT * FROM [dbo].[EmployeeKpiSummary]
    WHERE [PeriodId] = @PeriodId
      AND (@IdEmployee IS NULL OR [IdEmployee] = @IdEmployee);
END
GO

-- Thêm mới: Stored Procedure [sp_CalculateVnPayroll] tính lương chuẩn Việt Nam theo kỳ @PeriodId:
--   - Lương theo ngày công + OT (150%/200%/300%) + Phụ cấp ca đêm (+30%) + Phụ cấp + Thưởng KPI
--   - Trừ BHXH (8%), BHYT (1.5%), BHTN (1%) có áp trần theo lương cơ sở & lương tối thiểu vùng
--   - Tính giảm trừ bản thân & người phụ thuộc -> Thu nhập tính thuế -> Thuế TNCN 7 bậc lũy tiến -> NetSalary.
CREATE OR ALTER PROCEDURE [dbo].[sp_CalculateVnPayroll]
    @PeriodId     VARCHAR(10),
    @IdEmployee   VARCHAR(12) = NULL,
    @CalculatedBy VARCHAR(12) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @FromDate DATE, @ToDate DATE, @StdDays DECIMAL(4, 2);
    SELECT @FromDate = [FromDate], @ToDate = [ToDate], @StdDays = [StandardWorkDays]
    FROM [dbo].[PayrollPeriod]
    WHERE [PeriodId] = @PeriodId;

    IF @FromDate IS NULL
    BEGIN
        RAISERROR(N'Không tìm thấy kỳ lương [%s] trong bảng PayrollPeriod.', 16, 1, @PeriodId);
        RETURN;
    END

    -- Lấy bộ cấu hình luật lương/BH/thuế VN đang có hiệu lực cho kỳ lương
    DECLARE @ConfigId INT, @BaseRef DECIMAL(18,2), @CapFactor INT, @Reg1Min DECIMAL(18,2),
            @PersonalDed DECIMAL(18,2), @DependentDed DECIMAL(18,2),
            @EmpSI DECIMAL(5,4), @EmpHI DECIMAL(5,4), @EmpUI DECIMAL(5,4),
            @ErSI  DECIMAL(5,4), @ErHI  DECIMAL(5,4), @ErUI  DECIMAL(5,4),
            @OtWk DECIMAL(4,2), @OtWe DECIMAL(4,2), @OtHo DECIMAL(4,2), @NightExtra DECIMAL(4,2), @StdHours DECIMAL(4,2);

    SELECT TOP 1
        @ConfigId     = [ConfigId],
        @BaseRef      = [BaseReferenceSalary],
        @CapFactor    = [SocialHealthCapFactor],
        @Reg1Min      = [Region1MinWage],
        @PersonalDed  = [PersonalDeduction],
        @DependentDed = [DependentDeduction],
        @EmpSI        = [EmpSocialInsRate],
        @EmpHI        = [EmpHealthInsRate],
        @EmpUI        = [EmpUnempInsRate],
        @ErSI         = [ErSocialInsRate],
        @ErHI         = [ErHealthInsRate],
        @ErUI         = [ErUnempInsRate],
        @OtWk         = [OtWeekdayMultiplier],
        @OtWe         = [OtWeekendMultiplier],
        @OtHo         = [OtHolidayMultiplier],
        @NightExtra   = [NightShiftExtraRate],
        @StdHours     = [StandardHoursPerDay]
    FROM [dbo].[VnPayrollConfig]
    WHERE [IsActive] = 1
      AND [EffectiveFrom] <= @ToDate
      AND ([EffectiveTo] IS NULL OR [EffectiveTo] >= @FromDate)
    ORDER BY [EffectiveFrom] DESC;

    IF @ConfigId IS NULL
    BEGIN
        RAISERROR(N'Chưa có cấu hình VnPayrollConfig hiệu lực cho kỳ [%s].', 16, 1, @PeriodId);
        RETURN;
    END

    DECLARE @SiHiCap DECIMAL(18, 2) = @BaseRef * @CapFactor; -- Trần đóng BHXH & BHYT = 20 * Lương cơ sở
    DECLARE @UiCap   DECIMAL(18, 2) = @Reg1Min * @CapFactor; -- Trần đóng BHTN = 20 * Lương tối thiểu vùng

    ;WITH EmpBase AS (
        SELECT
            e.[Id] AS [IdEmployee],
            e.[DependentCount],
            ISNULL(c.[BaseSalary], 0) AS [BaseSalary],
            ISNULL(c.[InsuranceSalary], 0) AS [ContractInsSalary],
            ISNULL(ts.[TotalWorkDay], ISNULL(al.[SumWorkDay], @StdDays)) AS [TotalWorkDay],
            ISNULL(ts.[OvertimeWeekdayHours], ISNULL(al.[OtWkHours], 0)) AS [OtWkHours],
            ISNULL(ts.[OvertimeWeekendHours], ISNULL(al.[OtWeHours], 0)) AS [OtWeHours],
            ISNULL(ts.[OvertimeHolidayHours], ISNULL(al.[OtHoHours], 0)) AS [OtHoHours],
            ISNULL(ts.[NightShiftHours],      ISNULL(al.[NightHours], 0)) AS [NightHours],
            ISNULL(aw.[TaxableAllow], 0)    AS [TaxableAllow],
            ISNULL(aw.[NonTaxableAllow], 0) AS [NonTaxableAllow],
            ISNULL(kpi.[KpiBonusAmount], 0) AS [KpiBonus]
        FROM [dbo].[EmployeeInformation] e
        OUTER APPLY (
            SELECT TOP 1 ec.[BaseSalary], ec.[InsuranceSalary]
            FROM [dbo].[EmployeeContract] ec
            WHERE ec.[IdEmployee] = e.[Id]
              AND ec.[IsActive] = 1
              AND ec.[EffectiveFrom] <= @ToDate
              AND (ec.[EffectiveTo] IS NULL OR ec.[EffectiveTo] >= @FromDate)
            ORDER BY ec.[EffectiveFrom] DESC
        ) c
        OUTER APPLY (
            SELECT TOP 1 t.[TotalWorkDay], t.[OvertimeWeekdayHours], t.[OvertimeWeekendHours], t.[OvertimeHolidayHours], t.[NightShiftHours]
            FROM [dbo].[Timesheet] t
            WHERE t.[IdEmployee] = e.[Id]
              AND ISNULL(t.[IsDeleted], 0) = 0
              AND t.[Date] BETWEEN @FromDate AND @ToDate
            ORDER BY t.[Date] DESC
        ) ts
        OUTER APPLY (
            SELECT
                SUM(a.[WorkDayEarned]) AS [SumWorkDay],
                SUM(CASE WHEN a.[OvertimeType] = 'Weekday' THEN a.[OvertimeHours] ELSE 0 END) AS [OtWkHours],
                SUM(CASE WHEN a.[OvertimeType] = 'Weekend' THEN a.[OvertimeHours] ELSE 0 END) AS [OtWeHours],
                SUM(CASE WHEN a.[OvertimeType] = 'Holiday' THEN a.[OvertimeHours] ELSE 0 END) AS [OtHoHours],
                SUM(a.[NightHours]) AS [NightHours]
            FROM [dbo].[AttendanceLog] a
            WHERE a.[IdEmployee] = e.[Id]
              AND a.[WorkDate] BETWEEN @FromDate AND @ToDate
        ) al
        OUTER APPLY (
            SELECT
                SUM(CASE WHEN ea.[IsTaxable] = 1 THEN ea.[Amount] ELSE 0 END) AS [TaxableAllow],
                SUM(CASE WHEN ea.[IsTaxable] = 0 THEN ea.[Amount] ELSE 0 END) AS [NonTaxableAllow]
            FROM [dbo].[EmployeeAllowance] ea
            WHERE ea.[IdEmployee] = e.[Id]
              AND ea.[IsDeleted] = 0
              AND ea.[EffectiveFrom] <= @ToDate
              AND (ea.[EffectiveTo] IS NULL OR ea.[EffectiveTo] >= @FromDate)
        ) aw
        LEFT JOIN [dbo].[EmployeeKpiSummary] kpi
            ON kpi.[PeriodId] = @PeriodId AND kpi.[IdEmployee] = e.[Id]
        WHERE e.[IsDeleted] = 0
          AND e.[EmploymentStatus] IN ('Probation', 'Active')
          AND (@IdEmployee IS NULL OR e.[Id] = @IdEmployee)
    ),
    Calc1 AS (
        SELECT
            eb.*,
            CASE WHEN @StdDays > 0 THEN ROUND(eb.[BaseSalary] * eb.[TotalWorkDay] / @StdDays, 0) ELSE 0 END AS [ActualBasePay],
            CASE WHEN @StdDays > 0 AND @StdHours > 0
                 THEN ROUND((eb.[BaseSalary] / (@StdDays * @StdHours)) * (
                        eb.[OtWkHours] * @OtWk + eb.[OtWeHours] * @OtWe + eb.[OtHoHours] * @OtHo + eb.[NightHours] * @NightExtra
                      ), 0)
                 ELSE 0 END AS [OvertimePay],
            CASE WHEN eb.[ContractInsSalary] > @SiHiCap THEN @SiHiCap ELSE eb.[ContractInsSalary] END AS [SiHiBase],
            CASE WHEN eb.[ContractInsSalary] > @UiCap   THEN @UiCap   ELSE eb.[ContractInsSalary] END AS [UiBase]
        FROM EmpBase eb
    ),
    Calc2 AS (
        SELECT
            c1.*,
            (c1.[ActualBasePay] + c1.[OvertimePay] + c1.[TaxableAllow] + c1.[NonTaxableAllow] + c1.[KpiBonus]) AS [GrossSalary],
            ROUND(c1.[SiHiBase] * @EmpSI, 0) AS [EmpSocialIns],
            ROUND(c1.[SiHiBase] * @EmpHI, 0) AS [EmpHealthIns],
            ROUND(c1.[UiBase]   * @EmpUI, 0) AS [EmpUnempIns],
            ROUND(c1.[SiHiBase] * @ErSI,  0) AS [ErSocialIns],
            ROUND(c1.[SiHiBase] * @ErHI,  0) AS [ErHealthIns],
            ROUND(c1.[UiBase]   * @ErUI,  0) AS [ErUnempIns],
            @PersonalDed AS [PersonalDedAmt],
            (@DependentDed * c1.[DependentCount]) AS [DependentDedAmt]
        FROM Calc1 c1
    ),
    Calc3 AS (
        SELECT
            c2.*,
            -- Thu nhập tính thuế = Gross - Phụ cấp miễn thuế - Phần chênh lệch OT miễn thuế (tạm tính phần trên 100%) - BH bắt buộc - Giảm trừ gia cảnh
            CASE
                WHEN (c2.[ActualBasePay] + c2.[TaxableAllow] + c2.[KpiBonus]
                      - (c2.[EmpSocialIns] + c2.[EmpHealthIns] + c2.[EmpUnempIns])
                      - c2.[PersonalDedAmt] - c2.[DependentDedAmt]) > 0
                THEN (c2.[ActualBasePay] + c2.[TaxableAllow] + c2.[KpiBonus]
                      - (c2.[EmpSocialIns] + c2.[EmpHealthIns] + c2.[EmpUnempIns])
                      - c2.[PersonalDedAmt] - c2.[DependentDedAmt])
                ELSE CAST(0 AS DECIMAL(18, 2))
            END AS [TaxableIncome]
        FROM Calc2 c2
    ),
    CalcFinal AS (
        SELECT
            c3.*,
            ISNULL(ROUND(c3.[TaxableIncome] * tb.[TaxRate] - tb.[QuickDeduction], 0), 0) AS [PIT]
        FROM Calc3 c3
        OUTER APPLY (
            SELECT TOP 1 b.[TaxRate], b.[QuickDeduction]
            FROM [dbo].[VnPitTaxBracket] b
            WHERE b.[ConfigId] = @ConfigId
              AND c3.[TaxableIncome] > b.[FromAmount]
              AND (b.[ToAmount] IS NULL OR c3.[TaxableIncome] <= b.[ToAmount])
            ORDER BY b.[BracketNo] ASC
        ) tb
    )
    MERGE [dbo].[Pay] AS tgt
    USING (
        SELECT
            LEFT(REPLACE(@PeriodId, '-', '') + '_' + [IdEmployee], 20) AS [PayId],
            *
        FROM CalcFinal
    ) AS src
    ON tgt.[Id] = src.[PayId]
    WHEN MATCHED THEN
        UPDATE SET
            tgt.[PeriodId]                = @PeriodId,
            tgt.[BaseSalary]              = src.[BaseSalary],
            tgt.[InsuranceSalary]         = src.[SiHiBase],
            tgt.[TotalWorkDay]            = src.[TotalWorkDay],
            tgt.[ActualBasePay]           = src.[ActualBasePay],
            tgt.[OvertimePay]             = src.[OvertimePay],
            tgt.[Allowance]               = src.[TaxableAllow],
            tgt.[NonTaxableAllowance]     = src.[NonTaxableAllow],
            tgt.[KpiBonus]                = src.[KpiBonus],
            tgt.[GrossSalary]             = src.[GrossSalary],
            tgt.[SocialInsurance]         = src.[EmpSocialIns],
            tgt.[HealthInsurance]         = src.[EmpHealthIns],
            tgt.[UnemploymentInsurance]   = src.[EmpUnempIns],
            tgt.[EmployerSocialInsurance] = src.[ErSocialIns],
            tgt.[EmployerHealthInsurance] = src.[ErHealthIns],
            tgt.[EmployerUnemploymentIns] = src.[ErUnempIns],
            tgt.[PersonalDeduction]       = src.[PersonalDedAmt],
            tgt.[DependentDeduction]      = src.[DependentDedAmt],
            tgt.[TaxableIncome]           = src.[TaxableIncome],
            tgt.[PIT]                     = src.[PIT],
            tgt.[NetSalary]               = src.[GrossSalary] - src.[EmpSocialIns] - src.[EmpHealthIns] - src.[EmpUnempIns] - src.[PIT],
            tgt.[PayrollStatus]           = 'Calculated',
            tgt.[Date]                    = @ToDate,
            tgt.[UpdateBy]                = @CalculatedBy
    WHEN NOT MATCHED BY TARGET THEN
        INSERT (
            [Id], [PeriodId], [IdEmployee], [BaseSalary], [InsuranceSalary], [TotalWorkDay],
            [ActualBasePay], [OvertimePay], [Allowance], [NonTaxableAllowance], [Bonus], [KpiBonus],
            [GrossSalary], [SocialInsurance], [HealthInsurance], [UnemploymentInsurance],
            [EmployerSocialInsurance], [EmployerHealthInsurance], [EmployerUnemploymentIns],
            [PersonalDeduction], [DependentDeduction], [TaxableIncome], [PIT], [OtherDeduction],
            [NetSalary], [PayrollStatus], [Date], [UpdateBy], [IsDeleted]
        )
        VALUES (
            src.[PayId], @PeriodId, src.[IdEmployee], src.[BaseSalary], src.[SiHiBase], src.[TotalWorkDay],
            src.[ActualBasePay], src.[OvertimePay], src.[TaxableAllow], src.[NonTaxableAllow], 0, src.[KpiBonus],
            src.[GrossSalary], src.[EmpSocialIns], src.[EmpHealthIns], src.[EmpUnempIns],
            src.[ErSocialIns], src.[ErHealthIns], src.[ErUnempIns],
            src.[PersonalDedAmt], src.[DependentDedAmt], src.[TaxableIncome], src.[PIT], 0,
            src.[GrossSalary] - src.[EmpSocialIns] - src.[EmpHealthIns] - src.[EmpUnempIns] - src.[PIT],
            'Calculated', @ToDate, @CalculatedBy, 0
        );

    UPDATE [dbo].[PayrollPeriod]
    SET [Status] = 'Calculated'
    WHERE [PeriodId] = @PeriodId AND [Status] = 'Draft';

    SELECT * FROM [dbo].[Pay]
    WHERE [PeriodId] = @PeriodId
      AND (@IdEmployee IS NULL OR [IdEmployee] = @IdEmployee);
END
GO

-- ============================================================================
-- PHẦN 5: DỮ LIỆU KHỞI TẠO MẪU (SEED DATA) CHUẨN VIỆT NAM
-- Lý do thêm mới: Tạo sẵn danh mục loại ca, ca làm việc mẫu, loại bảo hiểm,
-- loại nghỉ phép, ngày lễ VN và bộ thông số lương + 7 bậc thuế TNCN Việt Nam.
-- ============================================================================

-- 5.0. Thêm mới: Danh mục hành chính Việt Nam (63 tỉnh/thành theo mã chính thức 01..96) và dữ liệu mẫu
-- Quận/Huyện, Phường/Xã của Hà Nội, Đà Nẵng, TP. Hồ Chí Minh để kiểm thử ngay [EmployeeAddress] / [vw_EmployeeAddressDetail].
-- Dùng MERGE theo [Code] để chạy lại không bị trùng; danh sách Quận/Huyện, Phường/Xã đầy đủ có thể import bổ sung sau.
MERGE [dbo].[VnProvince] AS tgt
USING (VALUES
    ('01', N'Hà Nội', N'Thành phố Trung ương'),
    ('02', N'Hà Giang', N'Tỉnh'),
    ('04', N'Cao Bằng', N'Tỉnh'),
    ('06', N'Bắc Kạn', N'Tỉnh'),
    ('08', N'Tuyên Quang', N'Tỉnh'),
    ('10', N'Lào Cai', N'Tỉnh'),
    ('11', N'Điện Biên', N'Tỉnh'),
    ('12', N'Lai Châu', N'Tỉnh'),
    ('14', N'Sơn La', N'Tỉnh'),
    ('15', N'Yên Bái', N'Tỉnh'),
    ('17', N'Hòa Bình', N'Tỉnh'),
    ('19', N'Thái Nguyên', N'Tỉnh'),
    ('20', N'Lạng Sơn', N'Tỉnh'),
    ('22', N'Quảng Ninh', N'Tỉnh'),
    ('24', N'Bắc Giang', N'Tỉnh'),
    ('25', N'Phú Thọ', N'Tỉnh'),
    ('26', N'Vĩnh Phúc', N'Tỉnh'),
    ('27', N'Bắc Ninh', N'Tỉnh'),
    ('30', N'Hải Dương', N'Tỉnh'),
    ('31', N'Hải Phòng', N'Thành phố Trung ương'),
    ('33', N'Hưng Yên', N'Tỉnh'),
    ('34', N'Thái Bình', N'Tỉnh'),
    ('35', N'Hà Nam', N'Tỉnh'),
    ('36', N'Nam Định', N'Tỉnh'),
    ('37', N'Ninh Bình', N'Tỉnh'),
    ('38', N'Thanh Hóa', N'Tỉnh'),
    ('40', N'Nghệ An', N'Tỉnh'),
    ('42', N'Hà Tĩnh', N'Tỉnh'),
    ('44', N'Quảng Bình', N'Tỉnh'),
    ('45', N'Quảng Trị', N'Tỉnh'),
    ('46', N'Thừa Thiên Huế', N'Tỉnh'),
    ('48', N'Đà Nẵng', N'Thành phố Trung ương'),
    ('49', N'Quảng Nam', N'Tỉnh'),
    ('51', N'Quảng Ngãi', N'Tỉnh'),
    ('52', N'Bình Định', N'Tỉnh'),
    ('54', N'Phú Yên', N'Tỉnh'),
    ('56', N'Khánh Hòa', N'Tỉnh'),
    ('58', N'Ninh Thuận', N'Tỉnh'),
    ('60', N'Bình Thuận', N'Tỉnh'),
    ('62', N'Kon Tum', N'Tỉnh'),
    ('64', N'Gia Lai', N'Tỉnh'),
    ('66', N'Đắk Lắk', N'Tỉnh'),
    ('67', N'Đắk Nông', N'Tỉnh'),
    ('68', N'Lâm Đồng', N'Tỉnh'),
    ('70', N'Bình Phước', N'Tỉnh'),
    ('72', N'Tây Ninh', N'Tỉnh'),
    ('74', N'Bình Dương', N'Tỉnh'),
    ('75', N'Đồng Nai', N'Tỉnh'),
    ('77', N'Bà Rịa - Vũng Tàu', N'Tỉnh'),
    ('79', N'Hồ Chí Minh', N'Thành phố Trung ương'),
    ('80', N'Long An', N'Tỉnh'),
    ('82', N'Tiền Giang', N'Tỉnh'),
    ('83', N'Bến Tre', N'Tỉnh'),
    ('84', N'Trà Vinh', N'Tỉnh'),
    ('86', N'Vĩnh Long', N'Tỉnh'),
    ('87', N'Đồng Tháp', N'Tỉnh'),
    ('89', N'An Giang', N'Tỉnh'),
    ('91', N'Kiên Giang', N'Tỉnh'),
    ('92', N'Cần Thơ', N'Thành phố Trung ương'),
    ('93', N'Hậu Giang', N'Tỉnh'),
    ('94', N'Sóc Trăng', N'Tỉnh'),
    ('95', N'Bạc Liêu', N'Tỉnh'),
    ('96', N'Cà Mau', N'Tỉnh')
) AS src ([Code], [Name], [AdministrativeType])
ON tgt.[Code] = src.[Code]
WHEN NOT MATCHED BY TARGET THEN
    INSERT ([Code], [Name], [AdministrativeType]) VALUES (src.[Code], src.[Name], src.[AdministrativeType]);
GO

MERGE [dbo].[VnDistrict] AS tgt
USING (
    SELECT d.[Code], p.[Id] AS [ProvinceId], d.[Name]
    FROM (VALUES
    ('001', '01', N'Quận Ba Đình'),
    ('002', '01', N'Quận Hoàn Kiếm'),
    ('003', '01', N'Quận Tây Hồ'),
    ('004', '01', N'Quận Long Biên'),
    ('005', '01', N'Quận Cầu Giấy'),
    ('006', '01', N'Quận Đống Đa'),
    ('007', '01', N'Quận Hai Bà Trưng'),
    ('008', '01', N'Quận Hoàng Mai'),
    ('009', '01', N'Quận Thanh Xuân'),
    ('490', '48', N'Quận Liên Chiểu'),
    ('491', '48', N'Quận Thanh Khê'),
    ('492', '48', N'Quận Hải Châu'),
    ('493', '48', N'Quận Sơn Trà'),
    ('494', '48', N'Quận Ngũ Hành Sơn'),
    ('495', '48', N'Quận Cẩm Lệ'),
    ('760', '79', N'Quận 1'),
    ('761', '79', N'Quận 12'),
    ('764', '79', N'Quận Gò Vấp'),
    ('765', '79', N'Quận Bình Thạnh'),
    ('766', '79', N'Quận Tân Bình'),
    ('767', '79', N'Quận Tân Phú'),
    ('768', '79', N'Quận Phú Nhuận'),
    ('769', '79', N'Thành phố Thủ Đức'),
    ('770', '79', N'Quận 3'),
    ('771', '79', N'Quận 10'),
    ('773', '79', N'Quận 4'),
    ('774', '79', N'Quận 5'),
    ('778', '79', N'Quận 7')
    ) AS d ([Code], [ProvinceCode], [Name])
    INNER JOIN [dbo].[VnProvince] p ON p.[Code] = d.[ProvinceCode]
) AS src
ON tgt.[Code] = src.[Code]
WHEN NOT MATCHED BY TARGET THEN
    INSERT ([ProvinceId], [Code], [Name]) VALUES (src.[ProvinceId], src.[Code], src.[Name]);
GO

MERGE [dbo].[VnWard] AS tgt
USING (
    SELECT w.[Code], d.[Id] AS [DistrictId], w.[Name]
    FROM (VALUES
    ('00001', '001', N'Phường Phúc Xá'),
    ('00004', '001', N'Phường Trúc Bạch'),
    ('00006', '001', N'Phường Vĩnh Phúc'),
    ('00007', '001', N'Phường Cống Vị'),
    ('00008', '001', N'Phường Liễu Giai'),
    ('00010', '001', N'Phường Nguyễn Trung Trực'),
    ('00013', '001', N'Phường Quán Thánh'),
    ('00016', '001', N'Phường Ngọc Hà'),
    ('00019', '001', N'Phường Điện Biên'),
    ('00022', '001', N'Phường Đội Cấn'),
    ('00025', '001', N'Phường Ngọc Khánh'),
    ('00028', '001', N'Phường Kim Mã'),
    ('00031', '001', N'Phường Giảng Võ'),
    ('00034', '001', N'Phường Thành Công'),
    ('00037', '002', N'Phường Phúc Tân'),
    ('00040', '002', N'Phường Đồng Xuân'),
    ('00043', '002', N'Phường Hàng Mã'),
    ('00046', '002', N'Phường Hàng Buồm'),
    ('00049', '002', N'Phường Hàng Đào'),
    ('00052', '002', N'Phường Hàng Bồ'),
    ('00055', '002', N'Phường Cửa Đông'),
    ('00058', '002', N'Phường Lý Thái Tổ'),
    ('00061', '002', N'Phường Hàng Bạc'),
    ('00064', '002', N'Phường Hàng Gai'),
    ('00067', '002', N'Phường Chương Dương'),
    ('00070', '002', N'Phường Hàng Trống'),
    ('00073', '002', N'Phường Cửa Nam'),
    ('00076', '002', N'Phường Hàng Bông'),
    ('00079', '002', N'Phường Tràng Tiền'),
    ('00082', '002', N'Phường Trần Hưng Đạo'),
    ('00085', '002', N'Phường Phan Chu Trinh'),
    ('00088', '002', N'Phường Hàng Bài'),
    ('00157', '005', N'Phường Nghĩa Đô'),
    ('00160', '005', N'Phường Nghĩa Tân'),
    ('00163', '005', N'Phường Mai Dịch'),
    ('00166', '005', N'Phường Dịch Vọng'),
    ('00167', '005', N'Phường Dịch Vọng Hậu'),
    ('00169', '005', N'Phường Quan Hoa'),
    ('00172', '005', N'Phường Yên Hòa'),
    ('00175', '005', N'Phường Trung Hòa'),
    ('20194', '490', N'Phường Hòa Hiệp Bắc'),
    ('20195', '490', N'Phường Hòa Hiệp Nam'),
    ('20197', '490', N'Phường Hòa Khánh Bắc'),
    ('20198', '490', N'Phường Hòa Khánh Nam'),
    ('20200', '490', N'Phường Hòa Minh'),
    ('20209', '492', N'Phường Thanh Bình'),
    ('20210', '492', N'Phường Thuận Phước'),
    ('20212', '492', N'Phường Thạch Thang'),
    ('20213', '492', N'Phường Hải Châu I'),
    ('20215', '492', N'Phường Hải Châu II'),
    ('20218', '492', N'Phường Phước Ninh'),
    ('20224', '492', N'Phường Bình Hiên'),
    ('20233', '492', N'Phường Hòa Thuận Tây'),
    ('26734', '760', N'Phường Tân Định'),
    ('26737', '760', N'Phường Đa Kao'),
    ('26740', '760', N'Phường Bến Nghé'),
    ('26743', '760', N'Phường Bến Thành'),
    ('26746', '760', N'Phường Nguyễn Thái Bình'),
    ('26749', '760', N'Phường Phạm Ngũ Lão'),
    ('26752', '760', N'Phường Cầu Ông Lãnh'),
    ('26755', '760', N'Phường Cô Giang'),
    ('26758', '760', N'Phường Nguyễn Cư Trinh'),
    ('26761', '760', N'Phường Cầu Kho'),
    ('26764', '770', N'Phường Võ Thị Sáu'),
    ('26767', '770', N'Phường 12'),
    ('26770', '770', N'Phường 14')
    ) AS w ([Code], [DistrictCode], [Name])
    INNER JOIN [dbo].[VnDistrict] d ON d.[Code] = w.[DistrictCode]
) AS src
ON tgt.[Code] = src.[Code]
WHEN NOT MATCHED BY TARGET THEN
    INSERT ([DistrictId], [Code], [Name]) VALUES (src.[DistrictId], src.[Code], src.[Name]);
GO

-- 5.1. Loại ca & Ca làm việc mẫu
-- Chỉnh sửa theo góp ý của người dùng: bổ sung loại ca Part-time (ST_PT), đổi giờ ca hành chính thành 08:00 - 17:00,
-- và thêm các ca Part-time / Ca gãy. Giờ nghỉ trưa không còn lưu ở [BreakStartTime]/[BreakEndTime] (đã bỏ khỏi [WorkShift])
-- mà thể hiện bằng khoảng trống giữa 2 khung giờ trong [WorkShiftSegment].
MERGE [dbo].[ShiftType] AS tgt
USING (VALUES
    ('ST_HC',  N'Ca hành chính', N'Làm việc giờ hành chính ban ngày'),
    ('ST_S',   N'Ca sáng',       N'Ca sản xuất / vận hành buổi sáng'),
    ('ST_C',   N'Ca chiều',      N'Ca sản xuất / vận hành buổi chiều'),
    ('ST_D',   N'Ca đêm',        N'Ca làm việc ban đêm (22:00 - 06:00, hưởng +30%)'),
    ('ST_GAY', N'Ca gãy',        N'Ca chia làm 2 khung giờ tách rời trong ngày'),
    ('ST_PT',  N'Ca bán thời gian (Part-time)', N'Ca làm việc dưới số giờ chuẩn, tính công theo tỷ lệ')
) AS src ([ShiftTypeId], [DisplayName], [Description])
ON tgt.[ShiftTypeId] = src.[ShiftTypeId]
WHEN NOT MATCHED BY TARGET THEN
    INSERT ([ShiftTypeId], [DisplayName], [Description]) VALUES (src.[ShiftTypeId], src.[DisplayName], src.[Description]);
GO

MERGE [dbo].[WorkShift] AS tgt
USING (VALUES
    ('SHF_HC',   'ST_HC',  'HC-01',  N'Hành chính 08:00 - 17:00',                 CAST('08:00:00' AS TIME), CAST('17:00:00' AS TIME), 8.00, 1.00, 10, 5, 0, 0.0000),
    ('SHF_S1',   'ST_S',   'CA-S1',  N'Ca sáng 06:00 - 14:00',                    CAST('06:00:00' AS TIME), CAST('14:00:00' AS TIME), 8.00, 1.00, 10, 5, 0, 0.0000),
    ('SHF_C1',   'ST_C',   'CA-C1',  N'Ca chiều 14:00 - 22:00',                   CAST('14:00:00' AS TIME), CAST('22:00:00' AS TIME), 8.00, 1.00, 10, 5, 0, 0.0000),
    ('SHF_D1',   'ST_D',   'CA-D1',  N'Ca đêm 22:00 - 06:00',                     CAST('22:00:00' AS TIME), CAST('06:00:00' AS TIME), 8.00, 1.00, 10, 5, 1, 0.3000),
    ('SHF_PT_S', 'ST_PT',  'PT-S',   N'Part-time Sáng 08:00 - 12:00',             CAST('08:00:00' AS TIME), CAST('12:00:00' AS TIME), 4.00, 0.50, 10, 5, 0, 0.0000),
    ('SHF_PT_C', 'ST_PT',  'PT-C',   N'Part-time Chiều 13:00 - 17:00',            CAST('13:00:00' AS TIME), CAST('17:00:00' AS TIME), 4.00, 0.50, 10, 5, 0, 0.0000),
    ('SHF_PT_T', 'ST_PT',  'PT-T',   N'Part-time Tối 18:00 - 22:00',              CAST('18:00:00' AS TIME), CAST('22:00:00' AS TIME), 4.00, 0.50, 10, 5, 0, 0.0000),
    ('SHF_PT_W', 'ST_PT',  'PT-WE',  N'Part-time Cuối tuần 08:00 - 17:00',        CAST('08:00:00' AS TIME), CAST('17:00:00' AS TIME), 8.00, 1.00, 10, 5, 0, 0.0000),
    ('SHF_G_SC', 'ST_GAY', 'GAY-SC', N'Ca gãy Sáng - Chiều 07:00-11:00 & 14:00-18:00', CAST('07:00:00' AS TIME), CAST('18:00:00' AS TIME), 8.00, 1.00, 10, 5, 0, 0.0000),
    ('SHF_G_ST', 'ST_GAY', 'GAY-ST', N'Ca gãy Sáng - Tối 08:00-12:00 & 17:00-21:00',   CAST('08:00:00' AS TIME), CAST('21:00:00' AS TIME), 8.00, 1.00, 10, 5, 0, 0.0000),
    ('SHF_G_CT', 'ST_GAY', 'GAY-CT', N'Ca gãy Chiều - Tối 11:00-14:00 & 17:00-21:00',  CAST('11:00:00' AS TIME), CAST('21:00:00' AS TIME), 7.00, 1.00, 10, 5, 0, 0.0000)
) AS src ([ShiftId], [ShiftTypeId], [ShiftCode], [DisplayName], [StartTime], [EndTime], [StandardHours], [WorkDayCredit], [GraceLateMinutes], [GraceEarlyMinutes], [IsOvernight], [NightShiftBonusRate])
ON tgt.[ShiftId] = src.[ShiftId]
WHEN NOT MATCHED BY TARGET THEN
    INSERT ([ShiftId], [ShiftTypeId], [ShiftCode], [DisplayName], [StartTime], [EndTime], [StandardHours], [WorkDayCredit], [GraceLateMinutes], [GraceEarlyMinutes], [IsOvernight], [NightShiftBonusRate])
    VALUES (src.[ShiftId], src.[ShiftTypeId], src.[ShiftCode], src.[DisplayName], src.[StartTime], src.[EndTime], src.[StandardHours], src.[WorkDayCredit], src.[GraceLateMinutes], src.[GraceEarlyMinutes], src.[IsOvernight], src.[NightShiftBonusRate]);
GO

-- Thêm mới: Khung giờ chi tiết của từng ca trong [WorkShiftSegment] (ca gãy, ca hành chính và Part-time cuối tuần có 2 khung giờ).
MERGE [dbo].[WorkShiftSegment] AS tgt
USING (VALUES
    ('SHF_HC',   1, CAST('08:00:00' AS TIME), CAST('12:00:00' AS TIME), 0),
    ('SHF_HC',   2, CAST('13:00:00' AS TIME), CAST('17:00:00' AS TIME), 0),
    ('SHF_S1',   1, CAST('06:00:00' AS TIME), CAST('14:00:00' AS TIME), 0),
    ('SHF_C1',   1, CAST('14:00:00' AS TIME), CAST('22:00:00' AS TIME), 0),
    ('SHF_D1',   1, CAST('22:00:00' AS TIME), CAST('06:00:00' AS TIME), 1),
    ('SHF_PT_S', 1, CAST('08:00:00' AS TIME), CAST('12:00:00' AS TIME), 0),
    ('SHF_PT_C', 1, CAST('13:00:00' AS TIME), CAST('17:00:00' AS TIME), 0),
    ('SHF_PT_T', 1, CAST('18:00:00' AS TIME), CAST('22:00:00' AS TIME), 0),
    ('SHF_PT_W', 1, CAST('08:00:00' AS TIME), CAST('12:00:00' AS TIME), 0),
    ('SHF_PT_W', 2, CAST('13:00:00' AS TIME), CAST('17:00:00' AS TIME), 0),
    ('SHF_G_SC', 1, CAST('07:00:00' AS TIME), CAST('11:00:00' AS TIME), 0),
    ('SHF_G_SC', 2, CAST('14:00:00' AS TIME), CAST('18:00:00' AS TIME), 0),
    ('SHF_G_ST', 1, CAST('08:00:00' AS TIME), CAST('12:00:00' AS TIME), 0),
    ('SHF_G_ST', 2, CAST('17:00:00' AS TIME), CAST('21:00:00' AS TIME), 0),
    ('SHF_G_CT', 1, CAST('11:00:00' AS TIME), CAST('14:00:00' AS TIME), 0),
    ('SHF_G_CT', 2, CAST('17:00:00' AS TIME), CAST('21:00:00' AS TIME), 0)
) AS src ([ShiftId], [SegmentOrder], [StartTime], [EndTime], [IsOvernight])
ON tgt.[ShiftId] = src.[ShiftId] AND tgt.[SegmentOrder] = src.[SegmentOrder]
WHEN NOT MATCHED BY TARGET THEN
    INSERT ([ShiftId], [SegmentOrder], [StartTime], [EndTime], [IsOvernight])
    VALUES (src.[ShiftId], src.[SegmentOrder], src.[StartTime], src.[EndTime], src.[IsOvernight]);
GO

-- 5.2. Danh mục bảo hiểm & loại nghỉ phép chuẩn Việt Nam
MERGE [dbo].[Insurance] AS tgt
USING (VALUES
    ('INS_BHXH', N'Bảo hiểm xã hội (BHXH)',        'Mandatory',    0.0800, 0.1750),
    ('INS_BHYT', N'Bảo hiểm y tế (BHYT)',          'Mandatory',    0.0150, 0.0300),
    ('INS_BHTN', N'Bảo hiểm thất nghiệp (BHTN)',   'Mandatory',    0.0100, 0.0100),
    ('INS_PVI',  N'Bảo hiểm sức khỏe bổ sung',     'Supplemental', 0.0000, 0.0000)
) AS src ([Id], [DisplayName], [InsuranceType], [EmployeeRate], [EmployerRate])
ON tgt.[Id] = src.[Id]
WHEN NOT MATCHED BY TARGET THEN
    INSERT ([Id], [DisplayName], [InsuranceType], [EmployeeRate], [EmployerRate])
    VALUES (src.[Id], src.[DisplayName], src.[InsuranceType], src.[EmployeeRate], src.[EmployerRate]);
GO

MERGE [dbo].[LeaveType] AS tgt
USING (VALUES
    ('LV_AL',  N'Nghỉ phép năm',       1, 12.00),
    ('LV_SL',  N'Nghỉ ốm (BHXH)',      0, 30.00),
    ('LV_ML',  N'Nghỉ thai sản',       0, 180.00),
    ('LV_UL',  N'Nghỉ không lương',    0, NULL),
    ('LV_WD',  N'Nghỉ cưới / việc riêng hưởng lương', 1, 3.00)
) AS src ([LeaveTypeId], [DisplayName], [IsPaid], [MaxDaysYear])
ON tgt.[LeaveTypeId] = src.[LeaveTypeId]
WHEN NOT MATCHED BY TARGET THEN
    INSERT ([LeaveTypeId], [DisplayName], [IsPaid], [MaxDaysYear]) VALUES (src.[LeaveTypeId], src.[DisplayName], src.[IsPaid], src.[MaxDaysYear]);
GO

-- 5.3. Cấu hình tính lương Việt Nam & 7 bậc thuế TNCN lũy tiến mặc định
IF NOT EXISTS (SELECT 1 FROM [dbo].[VnPayrollConfig] WHERE [ConfigName] = N'Cấu hình Lương & Thuế TNCN VN chuẩn')
BEGIN
    INSERT INTO [dbo].[VnPayrollConfig] (
        [ConfigName], [EffectiveFrom], [BaseReferenceSalary], [SocialHealthCapFactor],
        [Region1MinWage], [PersonalDeduction], [DependentDeduction]
    )
    VALUES (
        N'Cấu hình Lương & Thuế TNCN VN chuẩn', '2024-07-01', 2340000, 20,
        4960000, 11000000, 4400000
    );

    DECLARE @DefaultCfgId INT = SCOPE_IDENTITY();

    -- 7 bậc thuế TNCN lũy tiến từng phần chuẩn Tổng cục Thuế Việt Nam
    INSERT INTO [dbo].[VnPitTaxBracket] ([ConfigId], [BracketNo], [FromAmount], [ToAmount], [TaxRate], [QuickDeduction])
    VALUES
        (@DefaultCfgId, 1,        0,  5000000, 0.0500,        0),
        (@DefaultCfgId, 2,  5000000, 10000000, 0.1000,   250000),
        (@DefaultCfgId, 3, 10000000, 18000000, 0.1500,   750000),
        (@DefaultCfgId, 4, 18000000, 32000000, 0.2000,  1650000),
        (@DefaultCfgId, 5, 32000000, 52000000, 0.2500,  3250000),
        (@DefaultCfgId, 6, 52000000, 80000000, 0.3000,  5850000),
        (@DefaultCfgId, 7, 80000000,     NULL, 0.3500,  9850000);
END
GO

-- ============================================================================
-- PHẦN 6 (LÀM CUỐI): NHẮN TIN NỘI BỘ TRONG NỀN TẢNG (INTERNAL MESSAGING)
-- Lý do thêm mới: Đặt ở phần cuối theo đúng yêu cầu của người dùng, hỗ trợ
-- chat 1-1, nhóm dự án, kênh phòng ban và thảo luận gắn với To-do Task.
-- ============================================================================

-- Thêm mới: Bảng [ChatConversation] quản lý các cuộc hội thoại (Direct, Group, Department, Task).
-- Chỉnh sửa (tinh gọn theo góp ý của người dùng): bỏ cột [LastMessageAt] vì trùng với dữ liệu tin nhắn, lấy qua View.
IF OBJECT_ID(N'[dbo].[ChatConversation]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[ChatConversation] (
        [ConversationId]   UNIQUEIDENTIFIER NOT NULL CONSTRAINT [DF_ChatConv_Id] DEFAULT (NEWSEQUENTIALID()),
        [ConversationType] VARCHAR(20)      NOT NULL, -- Direct (1-1), Group (Nhóm), Department (Phòng ban), Task (Theo nhiệm vụ)
        [Title]            NVARCHAR(200)    NULL,
        [IdDepartment]     VARCHAR(10)      NULL, -- Gắn với phòng ban nếu ConversationType = 'Department'
        [TaskId]           UNIQUEIDENTIFIER NULL, -- Gắn với To-do Task nếu ConversationType = 'Task'
        [CreatedBy]        VARCHAR(12)      NOT NULL,
        [CreateTime]       DATETIME         NOT NULL CONSTRAINT [DF_ChatConv_CreateTime] DEFAULT (GETDATE()),
        -- Đã bỏ cột [LastMessageAt]: thời điểm tin nhắn cuối được suy ra từ MAX([ChatMessage].[SentAt]) trong [vw_ChatMessageDetail], tránh lưu trùng dữ liệu.
        [IsArchived]       BIT              NOT NULL CONSTRAINT [DF_ChatConv_Archived] DEFAULT (0),
        CONSTRAINT [PK_ChatConversation] PRIMARY KEY CLUSTERED ([ConversationId] ASC),
        CONSTRAINT [CK_ChatConv_Type]       CHECK ([ConversationType] IN ('Direct', 'Group', 'Department', 'Task'))
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [ChatConversation] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'ChatConversation', @Columns=N'[
{"column": "ConversationId", "type": "UNIQUEIDENTIFIER", "nullable": 0, "mode": "key", "default": "(NEWSEQUENTIALID())", "defaultName": "DF_ChatConv_Id"},
{"column": "ConversationType", "type": "VARCHAR(20)", "nullable": 0, "mode": "normal"},
{"column": "Title", "type": "NVARCHAR(200)", "nullable": 1, "mode": "normal"},
{"column": "IdDepartment", "type": "VARCHAR(10)", "nullable": 1, "mode": "normal", "refTable": "Department", "refColumn": "Id"},
{"column": "TaskId", "type": "UNIQUEIDENTIFIER", "nullable": 1, "mode": "normal", "refTable": "TodoTask", "refColumn": "TaskId"},
{"column": "CreatedBy", "type": "VARCHAR(12)", "nullable": 0, "mode": "normal", "refTable": "EmployeeInformation", "refColumn": "Id"},
{"column": "CreateTime", "type": "DATETIME", "nullable": 0, "mode": "normal", "default": "(GETDATE())", "defaultName": "DF_ChatConv_CreateTime"},
{"column": "IsArchived", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_ChatConv_Archived"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [ChatConversation].
EXEC #ContellationEnsureKey @Table=N'ChatConversation', @Constraint=N'PK_ChatConversation', @Kind=N'PRIMARY KEY', @Columns=N'["ConversationId"]', @Definition=N'CONSTRAINT [PK_ChatConversation] PRIMARY KEY CLUSTERED ([ConversationId] ASC)';
GO

-- Chỉnh sửa: tạo khóa ngoại của [ChatConversation] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'ChatConversation', @Column=N'CreatedBy', @RefTable=N'EmployeeInformation', @RefColumn=N'Id', @Constraint=N'FK_ChatConv_Creator';
EXEC #ContellationEnsureForeignKey @Table=N'ChatConversation', @Column=N'IdDepartment', @RefTable=N'Department', @RefColumn=N'Id', @Constraint=N'FK_ChatConv_Department';
EXEC #ContellationEnsureForeignKey @Table=N'ChatConversation', @Column=N'TaskId', @RefTable=N'TodoTask', @RefColumn=N'TaskId', @Constraint=N'FK_ChatConv_Task';
GO


-- Thêm mới: Bảng [ChatMessage] lưu nội dung tin nhắn, hỗ trợ trả lời, chỉnh sửa và thu hồi.
IF OBJECT_ID(N'[dbo].[ChatMessage]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[ChatMessage] (
        [MessageId]        BIGINT           IDENTITY(1,1) NOT NULL,
        [ConversationId]   UNIQUEIDENTIFIER NOT NULL,
        [SenderEmployeeId] VARCHAR(12)      NOT NULL,
        [MessageType]      VARCHAR(20)      NOT NULL CONSTRAINT [DF_ChatMsg_Type] DEFAULT ('Text'), -- Text, Image, File, System
        [Content]          NVARCHAR(MAX)    NULL,
        [ReplyToMessageId] BIGINT           NULL,
        [IsEdited]         BIT              NOT NULL CONSTRAINT [DF_ChatMsg_Edited] DEFAULT (0),
        [IsRecalled]       BIT              NOT NULL CONSTRAINT [DF_ChatMsg_Recalled] DEFAULT (0),
        [SentAt]           DATETIME2(0)     NOT NULL CONSTRAINT [DF_ChatMsg_SentAt] DEFAULT (SYSUTCDATETIME()),
        [EditedAt]         DATETIME2(0)     NULL,
        CONSTRAINT [PK_ChatMessage] PRIMARY KEY CLUSTERED ([MessageId] ASC),
        CONSTRAINT [CK_ChatMsg_Type]         CHECK ([MessageType] IN ('Text', 'Image', 'File', 'System'))
    );

END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [ChatMessage] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'ChatMessage', @Columns=N'[
{"column": "MessageId", "type": "BIGINT IDENTITY(1,1) NOT NULL", "nullable": 0, "mode": "identity"},
{"column": "ConversationId", "type": "UNIQUEIDENTIFIER", "nullable": 0, "mode": "normal", "refTable": "ChatConversation", "refColumn": "ConversationId"},
{"column": "SenderEmployeeId", "type": "VARCHAR(12)", "nullable": 0, "mode": "normal", "refTable": "EmployeeInformation", "refColumn": "Id"},
{"column": "MessageType", "type": "VARCHAR(20)", "nullable": 0, "mode": "normal", "default": "(''Text'')", "defaultName": "DF_ChatMsg_Type"},
{"column": "Content", "type": "NVARCHAR(MAX)", "nullable": 1, "mode": "normal"},
{"column": "ReplyToMessageId", "type": "BIGINT", "nullable": 1, "mode": "normal", "refTable": "ChatMessage", "refColumn": "MessageId"},
{"column": "IsEdited", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_ChatMsg_Edited"},
{"column": "IsRecalled", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_ChatMsg_Recalled"},
{"column": "SentAt", "type": "DATETIME2(0)", "nullable": 0, "mode": "normal", "default": "(SYSUTCDATETIME())", "defaultName": "DF_ChatMsg_SentAt"},
{"column": "EditedAt", "type": "DATETIME2(0)", "nullable": 1, "mode": "normal"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [ChatMessage].
EXEC #ContellationEnsureKey @Table=N'ChatMessage', @Constraint=N'PK_ChatMessage', @Kind=N'PRIMARY KEY', @Columns=N'["MessageId"]', @Definition=N'CONSTRAINT [PK_ChatMessage] PRIMARY KEY CLUSTERED ([MessageId] ASC)';
GO

-- Chỉnh sửa: tạo khóa ngoại của [ChatMessage] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'ChatMessage', @Column=N'ConversationId', @RefTable=N'ChatConversation', @RefColumn=N'ConversationId', @Constraint=N'FK_ChatMsg_Conversation';
EXEC #ContellationEnsureForeignKey @Table=N'ChatMessage', @Column=N'SenderEmployeeId', @RefTable=N'EmployeeInformation', @RefColumn=N'Id', @Constraint=N'FK_ChatMsg_Sender';
EXEC #ContellationEnsureForeignKey @Table=N'ChatMessage', @Column=N'ReplyToMessageId', @RefTable=N'ChatMessage', @RefColumn=N'MessageId', @Constraint=N'FK_ChatMsg_ReplyTo';
GO

-- Chỉnh sửa: tạo index cả khi [ChatMessage] đã tồn tại, nếu index trước đó chưa được tạo.
EXEC #ContellationEnsureIndex @Table=N'ChatMessage', @Index=N'IX_ChatMessage_Conv_SentAt', @Sql=N'CREATE NONCLUSTERED INDEX [IX_ChatMessage_Conv_SentAt] ON [dbo].[ChatMessage] ([ConversationId], [SentAt] DESC);';
GO


-- Thêm mới: Bảng [ChatParticipant] quản lý thành viên, vai trò trong nhóm chat và dấu mốc tin nhắn đã đọc gần nhất.
IF OBJECT_ID(N'[dbo].[ChatParticipant]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[ChatParticipant] (
        [ConversationId]    UNIQUEIDENTIFIER NOT NULL,
        [IdEmployee]        VARCHAR(12)      NOT NULL,
        [MemberRole]        VARCHAR(20)      NOT NULL CONSTRAINT [DF_ChatPart_Role] DEFAULT ('Member'), -- Owner, Admin, Member
        [IsMuted]           BIT              NOT NULL CONSTRAINT [DF_ChatPart_Muted] DEFAULT (0),
        [LastReadMessageId] BIGINT           NULL,
        [JoinedAt]          DATETIME2(0)     NOT NULL CONSTRAINT [DF_ChatPart_JoinedAt] DEFAULT (SYSUTCDATETIME()),
        [LeftAt]            DATETIME2(0)     NULL,
        CONSTRAINT [PK_ChatParticipant] PRIMARY KEY CLUSTERED ([ConversationId] ASC, [IdEmployee] ASC),
        CONSTRAINT [CK_ChatPart_Role]         CHECK ([MemberRole] IN ('Owner', 'Admin', 'Member'))
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [ChatParticipant] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'ChatParticipant', @Columns=N'[
{"column": "ConversationId", "type": "UNIQUEIDENTIFIER", "nullable": 0, "mode": "key", "refTable": "ChatConversation", "refColumn": "ConversationId"},
{"column": "IdEmployee", "type": "VARCHAR(12)", "nullable": 0, "mode": "key", "refTable": "EmployeeInformation", "refColumn": "Id"},
{"column": "MemberRole", "type": "VARCHAR(20)", "nullable": 0, "mode": "normal", "default": "(''Member'')", "defaultName": "DF_ChatPart_Role"},
{"column": "IsMuted", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_ChatPart_Muted"},
{"column": "LastReadMessageId", "type": "BIGINT", "nullable": 1, "mode": "normal", "refTable": "ChatMessage", "refColumn": "MessageId"},
{"column": "JoinedAt", "type": "DATETIME2(0)", "nullable": 0, "mode": "normal", "default": "(SYSUTCDATETIME())", "defaultName": "DF_ChatPart_JoinedAt"},
{"column": "LeftAt", "type": "DATETIME2(0)", "nullable": 1, "mode": "normal"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [ChatParticipant].
EXEC #ContellationEnsureKey @Table=N'ChatParticipant', @Constraint=N'PK_ChatParticipant', @Kind=N'PRIMARY KEY', @Columns=N'["ConversationId","IdEmployee"]', @Definition=N'CONSTRAINT [PK_ChatParticipant] PRIMARY KEY CLUSTERED ([ConversationId] ASC, [IdEmployee] ASC)';
GO

-- Chỉnh sửa: tạo khóa ngoại của [ChatParticipant] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'ChatParticipant', @Column=N'ConversationId', @RefTable=N'ChatConversation', @RefColumn=N'ConversationId', @Constraint=N'FK_ChatPart_Conversation';
EXEC #ContellationEnsureForeignKey @Table=N'ChatParticipant', @Column=N'IdEmployee', @RefTable=N'EmployeeInformation', @RefColumn=N'Id', @Constraint=N'FK_ChatPart_Employee';
EXEC #ContellationEnsureForeignKey @Table=N'ChatParticipant', @Column=N'LastReadMessageId', @RefTable=N'ChatMessage', @RefColumn=N'MessageId', @Constraint=N'FK_ChatPart_LastReadMsg';
GO


-- Thêm mới: Bảng [ChatAttachment] quản lý tệp/hình ảnh đính kèm trong tin nhắn nội bộ.
IF OBJECT_ID(N'[dbo].[ChatAttachment]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[ChatAttachment] (
        [AttachmentId] BIGINT        IDENTITY(1,1) NOT NULL,
        [MessageId]    BIGINT        NOT NULL,
        [FileName]     NVARCHAR(255) NOT NULL,
        [FileUrl]      NVARCHAR(500) NOT NULL,
        [MimeType]     VARCHAR(100)  NULL,
        [FileSizeBytes] BIGINT       NULL,
        [UploadedAt]   DATETIME2(0)  NOT NULL CONSTRAINT [DF_ChatAtt_UploadedAt] DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_ChatAttachment] PRIMARY KEY CLUSTERED ([AttachmentId] ASC)
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [ChatAttachment] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'ChatAttachment', @Columns=N'[
{"column": "AttachmentId", "type": "BIGINT IDENTITY(1,1) NOT NULL", "nullable": 0, "mode": "identity"},
{"column": "MessageId", "type": "BIGINT", "nullable": 0, "mode": "normal", "refTable": "ChatMessage", "refColumn": "MessageId"},
{"column": "FileName", "type": "NVARCHAR(255)", "nullable": 0, "mode": "normal"},
{"column": "FileUrl", "type": "NVARCHAR(500)", "nullable": 0, "mode": "normal"},
{"column": "MimeType", "type": "VARCHAR(100)", "nullable": 1, "mode": "normal"},
{"column": "FileSizeBytes", "type": "BIGINT", "nullable": 1, "mode": "normal"},
{"column": "UploadedAt", "type": "DATETIME2(0)", "nullable": 0, "mode": "normal", "default": "(SYSUTCDATETIME())", "defaultName": "DF_ChatAtt_UploadedAt"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [ChatAttachment].
EXEC #ContellationEnsureKey @Table=N'ChatAttachment', @Constraint=N'PK_ChatAttachment', @Kind=N'PRIMARY KEY', @Columns=N'["AttachmentId"]', @Definition=N'CONSTRAINT [PK_ChatAttachment] PRIMARY KEY CLUSTERED ([AttachmentId] ASC)';
GO

-- Chỉnh sửa: tạo khóa ngoại của [ChatAttachment] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'ChatAttachment', @Column=N'MessageId', @RefTable=N'ChatMessage', @RefColumn=N'MessageId', @Constraint=N'FK_ChatAtt_Message';
GO


-- Thêm mới: Bảng [ChatMessageRead] theo dõi chi tiết thời điểm đã xem của từng thành viên.
IF OBJECT_ID(N'[dbo].[ChatMessageRead]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[ChatMessageRead] (
        [MessageId]  BIGINT       NOT NULL,
        [IdEmployee] VARCHAR(12)  NOT NULL,
        [ReadAt]     DATETIME2(0) NOT NULL CONSTRAINT [DF_ChatMsgRead_ReadAt] DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_ChatMessageRead] PRIMARY KEY CLUSTERED ([MessageId] ASC, [IdEmployee] ASC)
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [ChatMessageRead] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'ChatMessageRead', @Columns=N'[
{"column": "MessageId", "type": "BIGINT", "nullable": 0, "mode": "key", "refTable": "ChatMessage", "refColumn": "MessageId"},
{"column": "IdEmployee", "type": "VARCHAR(12)", "nullable": 0, "mode": "key", "refTable": "EmployeeInformation", "refColumn": "Id"},
{"column": "ReadAt", "type": "DATETIME2(0)", "nullable": 0, "mode": "normal", "default": "(SYSUTCDATETIME())", "defaultName": "DF_ChatMsgRead_ReadAt"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [ChatMessageRead].
EXEC #ContellationEnsureKey @Table=N'ChatMessageRead', @Constraint=N'PK_ChatMessageRead', @Kind=N'PRIMARY KEY', @Columns=N'["MessageId","IdEmployee"]', @Definition=N'CONSTRAINT [PK_ChatMessageRead] PRIMARY KEY CLUSTERED ([MessageId] ASC, [IdEmployee] ASC)';
GO

-- Chỉnh sửa: tạo khóa ngoại của [ChatMessageRead] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'ChatMessageRead', @Column=N'MessageId', @RefTable=N'ChatMessage', @RefColumn=N'MessageId', @Constraint=N'FK_ChatMsgRead_Message';
EXEC #ContellationEnsureForeignKey @Table=N'ChatMessageRead', @Column=N'IdEmployee', @RefTable=N'EmployeeInformation', @RefColumn=N'Id', @Constraint=N'FK_ChatMsgRead_Employee';
GO


-- ============================================================================
-- PHẦN 6B: CÁC VIEW TỔNG HỢP (ĐẶT SAU PHẦN NHẮN TIN ĐỂ KHÔNG ĐẨY PHẦN NHẮN TIN RA KHỎI CUỐI DANH SÁCH BẢNG)
-- Lý do thêm mới theo góp ý của người dùng ("các bảng chỉ cần khóa chính/khóa ngoại, tạo View"):
-- các bảng giữ gọn, còn thông tin hiển thị đầy đủ (tên phòng ban, tên ca, địa chỉ theo Tỉnh/Quận/Phường...)
-- được ghép qua khóa chính/khóa ngoại trong các View dưới đây để API và báo cáo chỉ cần SELECT từ View.
-- ============================================================================

-- View 1: Địa chỉ nhân viên đầy đủ Phường/Xã -> Quận/Huyện -> Tỉnh/Thành từ duy nhất [EmployeeAddress].[WardId].
CREATE OR ALTER VIEW [dbo].[vw_EmployeeAddressDetail]
AS
SELECT
    a.[AddressId],
    a.[IdEmployee],
    e.[DisplayName]  AS [EmployeeName],
    a.[AddressType],
    CASE a.[AddressType]
        WHEN 'Permanent' THEN N'Thường trú'
        WHEN 'Temporary' THEN N'Tạm trú'
        WHEN 'Hometown'  THEN N'Quê quán'
    END              AS [AddressTypeName],
    a.[StreetAddress],
    w.[Id]           AS [WardId],
    w.[Code]         AS [WardCode],
    w.[Name]         AS [WardName],
    d.[Id]           AS [DistrictId],
    d.[Code]         AS [DistrictCode],
    d.[Name]         AS [DistrictName],
    p.[Id]           AS [ProvinceId],
    p.[Code]         AS [ProvinceCode],
    p.[Name]         AS [ProvinceName],
    CONCAT(a.[StreetAddress], N', ', w.[Name], N', ', d.[Name], N', ', p.[Name]) AS [FullAddress],
    a.[IsPrimary],
    a.[CreateTime]
FROM [dbo].[EmployeeAddress] a
INNER JOIN [dbo].[EmployeeInformation] e ON e.[Id] = a.[IdEmployee]
INNER JOIN [dbo].[VnWard] w     ON w.[Id] = a.[WardId]
INNER JOIN [dbo].[VnDistrict] d ON d.[Id] = w.[DistrictId]
INNER JOIN [dbo].[VnProvince] p ON p.[Id] = d.[ProvinceId];
GO

-- View 2: Hồ sơ nhân viên tổng hợp (phòng ban, chức vụ, bậc lương, quản lý trực tiếp, liên hệ chính, địa chỉ chính).
CREATE OR ALTER VIEW [dbo].[vw_EmployeeProfile]
AS
SELECT
    e.[Id]             AS [IdEmployee],
    e.[UserId],
    e.[DisplayName],
    e.[Birthday],
    e.[Gender],
    e.[CitizenId],
    e.[TaxCode],
    e.[SocialInsuranceNo],
    e.[DependentCount],
    e.[HireDate],
    e.[EmploymentStatus],
    e.[IdDepartment],
    dep.[DisplayName]  AS [DepartmentName],
    dep.[ParentDepartmentId],
    e.[IdPosition],
    pos.[DisplayName]  AS [PositionName],
    pos.[JobTitle],
    pos.[HierarchyLevel] AS [PositionLevel],
    e.[IdLevelSalary],
    ls.[DisplayName]   AS [LevelSalaryName],
    e.[DirectManagerId],
    mgr.[DisplayName]  AS [DirectManagerName],
    ct.[PersonalPhone],
    ct.[WorkPhone],
    ct.[PersonalEmail],
    ct.[WorkEmail],
    ct.[EmergencyContactName],
    ct.[EmergencyPhone],
    ad.[AddressTypeName] AS [PrimaryAddressType],
    ad.[FullAddress]     AS [PrimaryAddress]
FROM [dbo].[EmployeeInformation] e
LEFT JOIN [dbo].[Department] dep      ON dep.[Id] = e.[IdDepartment]
LEFT JOIN [dbo].[CompanyPosition] pos ON pos.[Id] = e.[IdPosition]
LEFT JOIN [dbo].[LevelSalary] ls      ON ls.[Id] = e.[IdLevelSalary]
LEFT JOIN [dbo].[EmployeeInformation] mgr ON mgr.[Id] = e.[DirectManagerId]
OUTER APPLY (
    SELECT TOP 1 c.[PersonalPhone], c.[WorkPhone], c.[PersonalEmail], c.[WorkEmail], c.[EmergencyContactName], c.[EmergencyPhone]
    FROM [dbo].[EmployeeContact] c
    WHERE c.[IdEmployee] = e.[Id] AND c.[IsDeleted] = 0
    ORDER BY c.[IsPrimary] DESC, c.[ContactId] ASC
) ct
OUTER APPLY (
    SELECT TOP 1 v.[AddressTypeName], v.[FullAddress]
    FROM [dbo].[vw_EmployeeAddressDetail] v
    WHERE v.[IdEmployee] = e.[Id]
    ORDER BY v.[IsPrimary] DESC, v.[AddressId] ASC
) ad
WHERE e.[IsDeleted] = 0;
GO

-- View 3: Ca làm việc kèm loại ca và danh sách khung giờ (hỗ trợ Part-time và Ca gãy nhiều khung giờ).
CREATE OR ALTER VIEW [dbo].[vw_WorkShiftDetail]
AS
SELECT
    s.[ShiftId],
    s.[ShiftCode],
    s.[DisplayName]    AS [ShiftName],
    s.[ShiftTypeId],
    st.[DisplayName]   AS [ShiftTypeName],
    s.[StartTime],
    s.[EndTime],
    s.[StandardHours],
    s.[WorkDayCredit],
    s.[GraceLateMinutes],
    s.[GraceEarlyMinutes],
    s.[IsOvernight],
    s.[NightShiftBonusRate],
    ISNULL(seg.[SegmentCount], 0) AS [SegmentCount],
    seg.[SegmentTimes],
    s.[IsDeleted]
FROM [dbo].[WorkShift] s
INNER JOIN [dbo].[ShiftType] st ON st.[ShiftTypeId] = s.[ShiftTypeId]
OUTER APPLY (
    SELECT
        COUNT(*) AS [SegmentCount],
        STRING_AGG(CONCAT(CONVERT(VARCHAR(5), g.[StartTime], 108), N'-', CONVERT(VARCHAR(5), g.[EndTime], 108)), N' & ')
            WITHIN GROUP (ORDER BY g.[SegmentOrder]) AS [SegmentTimes]
    FROM [dbo].[WorkShiftSegment] g
    WHERE g.[ShiftId] = s.[ShiftId]
) seg;
GO

-- View 4: Chấm công chi tiết theo ca (nhân viên, phòng ban, ca, loại ca, khung giờ ca).
CREATE OR ALTER VIEW [dbo].[vw_AttendanceDetail]
AS
SELECT
    a.[AttendanceId],
    a.[WorkDate],
    a.[IdEmployee],
    e.[DisplayName]   AS [EmployeeName],
    e.[IdDepartment],
    dep.[DisplayName] AS [DepartmentName],
    a.[ShiftId],
    ws.[ShiftCode],
    ws.[ShiftName],
    ws.[ShiftTypeId],
    ws.[ShiftTypeName],
    ws.[SegmentTimes] AS [ShiftSegmentTimes],
    a.[CheckInTime],
    a.[CheckOutTime],
    a.[CheckInMethod],
    a.[LateMinutes],
    a.[EarlyLeaveMinutes],
    a.[WorkedHours],
    a.[OvertimeHours],
    a.[OvertimeType],
    a.[NightHours],
    a.[WorkDayEarned],
    a.[AttendanceStatus],
    a.[Note]
FROM [dbo].[AttendanceLog] a
INNER JOIN [dbo].[EmployeeInformation] e ON e.[Id] = a.[IdEmployee]
LEFT JOIN [dbo].[Department] dep         ON dep.[Id] = e.[IdDepartment]
INNER JOIN [dbo].[vw_WorkShiftDetail] ws ON ws.[ShiftId] = a.[ShiftId];
GO

-- View 5: To-do Task chi tiết (người giao, người nhận, phòng ban, người kiểm thử, người đánh giá, task cha, điểm 10 & sao 5).
CREATE OR ALTER VIEW [dbo].[vw_TodoTaskDetail]
AS
SELECT
    t.[TaskId],
    t.[TaskCode],
    t.[Title],
    t.[ParentTaskId],
    pt.[TaskCode]      AS [ParentTaskCode],
    pt.[Title]         AS [ParentTaskTitle],
    t.[HierarchyLevel],
    t.[Priority],
    t.[Weight],
    t.[Status],
    CASE t.[Status]
        -- Sửa: Thống nhất tên trạng thái công việc tiếng Việt.
        WHEN 'Assigned'  THEN N'Đã giao'
        WHEN 'Testing'   THEN N'Đang kiểm thử' -- Sửa: Thống nhất tên trạng thái.
        WHEN 'Completed' THEN N'Hoàn thành'
    END                AS [StatusName],
    t.[AssignedByEmployeeId],
    ab.[DisplayName]   AS [AssignedByName],
    t.[AssignedToEmployeeId],
    asn.[DisplayName]   AS [AssignedToName],
    t.[AssignedDepartmentId],
    dep.[DisplayName]  AS [AssignedDepartmentName],
    t.[TesterEmployeeId],
    te.[DisplayName]   AS [TesterName],
    t.[TestedAt],
    t.[TestResult],
    t.[Score10],
    t.[StarRating],
    t.[EvaluatedByEmployeeId],
    ev.[DisplayName]   AS [EvaluatedByName],
    t.[EvaluatedAt],
    t.[EvaluationComment],
    t.[StartDate],
    t.[DueDate],
    t.[CompletedAt],
    CASE WHEN t.[Status] = 'Completed' AND t.[DueDate] IS NOT NULL AND t.[CompletedAt] > t.[DueDate] THEN CAST(1 AS BIT) ELSE CAST(0 AS BIT) END AS [IsLate],
    t.[UpdateBy], -- Thêm mới: Trả thêm cột UpdateBy theo ánh xạ DTO.
    t.[UpdateTime], -- Thêm mới: Trả thêm cột UpdateTime theo ánh xạ DTO.
    t.[IsDeleted], -- Thêm mới: Trả thêm cột IsDeleted theo ánh xạ DTO.
    t.[Description] -- Thêm mới: Trả thêm cột Description theo ánh xạ DTO.
FROM [dbo].[TodoTask] t
LEFT JOIN [dbo].[TodoTask] pt             ON pt.[TaskId] = t.[ParentTaskId]
LEFT JOIN [dbo].[EmployeeInformation] ab  ON ab.[Id] = t.[AssignedByEmployeeId]
LEFT JOIN [dbo].[EmployeeInformation] asn ON asn.[Id] = t.[AssignedToEmployeeId]
LEFT JOIN [dbo].[Department] dep          ON dep.[Id] = t.[AssignedDepartmentId]
LEFT JOIN [dbo].[EmployeeInformation] te  ON te.[Id] = t.[TesterEmployeeId]
LEFT JOIN [dbo].[EmployeeInformation] ev  ON ev.[Id] = t.[EvaluatedByEmployeeId]
WHERE t.[IsDeleted] = 0;
GO

-- View 6: KPI nhân viên theo kỳ kèm thông tin nhân viên, phòng ban và kỳ lương.
CREATE OR ALTER VIEW [dbo].[vw_EmployeeKpiDetail]
AS
SELECT
    k.[KpiSummaryId],
    k.[PeriodId],
    pp.[YearNum],
    pp.[MonthNum],
    pp.[FromDate],
    pp.[ToDate],
    k.[IdEmployee],
    e.[DisplayName]   AS [EmployeeName],
    e.[IdDepartment],
    dep.[DisplayName] AS [DepartmentName],
    k.[TotalTasks],
    k.[CompletedTasks],
    k.[OnTimeTasks],
    k.[TotalWeight],
    k.[KpiScore10],
    k.[KpiStar5],
    k.[KpiGrade],
    k.[KpiBonusRate],
    k.[KpiBonusAmount],
    k.[CalculatedAt]
FROM [dbo].[EmployeeKpiSummary] k
INNER JOIN [dbo].[PayrollPeriod] pp      ON pp.[PeriodId] = k.[PeriodId]
INNER JOIN [dbo].[EmployeeInformation] e ON e.[Id] = k.[IdEmployee]
LEFT JOIN [dbo].[Department] dep         ON dep.[Id] = e.[IdDepartment];
GO

-- View 7: Bảng lương tổng hợp theo kỳ (nhân viên, phòng ban, chức vụ, kỳ lương, KPI).
CREATE OR ALTER VIEW [dbo].[vw_PayrollSummary]
AS
SELECT
    p.[Id]             AS [PayId],
    p.[PeriodId],
    pp.[YearNum],
    pp.[MonthNum],
    pp.[Status]        AS [PeriodStatus],
    p.[IdEmployee],
    e.[DisplayName]    AS [EmployeeName],
    e.[IdDepartment],
    dep.[DisplayName]  AS [DepartmentName],
    e.[IdPosition],
    pos.[DisplayName]  AS [PositionName],
    p.[BaseSalary],
    p.[InsuranceSalary],
    p.[TotalWorkDay],
    p.[ActualBasePay],
    p.[OvertimePay],
    p.[Allowance],
    p.[NonTaxableAllowance],
    p.[Bonus],
    p.[KpiBonus],
    k.[KpiScore10],
    k.[KpiStar5],
    k.[KpiGrade],
    p.[GrossSalary],
    p.[SocialInsurance],
    p.[HealthInsurance],
    p.[UnemploymentInsurance],
    p.[EmployerSocialInsurance],
    p.[EmployerHealthInsurance],
    p.[EmployerUnemploymentIns],
    p.[PersonalDeduction],
    p.[DependentDeduction],
    p.[TaxableIncome],
    p.[PIT],
    p.[OtherDeduction],
    p.[NetSalary],
    p.[PayrollStatus],
    p.[Date]
FROM [dbo].[Pay] p
INNER JOIN [dbo].[EmployeeInformation] e  ON e.[Id] = p.[IdEmployee]
LEFT JOIN [dbo].[Department] dep          ON dep.[Id] = e.[IdDepartment]
LEFT JOIN [dbo].[CompanyPosition] pos     ON pos.[Id] = e.[IdPosition]
LEFT JOIN [dbo].[PayrollPeriod] pp        ON pp.[PeriodId] = p.[PeriodId]
LEFT JOIN [dbo].[EmployeeKpiSummary] k    ON k.[PeriodId] = p.[PeriodId] AND k.[IdEmployee] = p.[IdEmployee]
WHERE ISNULL(p.[IsDeleted], 0) = 0;
GO

-- View 8: Tin nhắn nội bộ chi tiết (hội thoại, người gửi, tin trả lời, tệp đính kèm, thời điểm tin cuối của hội thoại).
CREATE OR ALTER VIEW [dbo].[vw_ChatMessageDetail]
AS
SELECT
    m.[MessageId],
    m.[ConversationId],
    c.[ConversationType],
    c.[Title]          AS [ConversationTitle],
    c.[IdDepartment],
    c.[TaskId],
    m.[SenderEmployeeId],
    se.[DisplayName]   AS [SenderName],
    m.[MessageType],
    CASE WHEN m.[IsRecalled] = 1 THEN N'[Tin nhắn đã được thu hồi]' ELSE m.[Content] END AS [Content],
    m.[ReplyToMessageId],
    m.[IsEdited],
    m.[IsRecalled],
    m.[SentAt],
    m.[EditedAt],
    ISNULL(att.[AttachmentCount], 0) AS [AttachmentCount],
    att.[AttachmentNames],
    lm.[LastMessageAt]
FROM [dbo].[ChatMessage] m
INNER JOIN [dbo].[ChatConversation] c     ON c.[ConversationId] = m.[ConversationId]
INNER JOIN [dbo].[EmployeeInformation] se ON se.[Id] = m.[SenderEmployeeId]
OUTER APPLY (
    SELECT COUNT(*) AS [AttachmentCount],
           STRING_AGG(CAST(x.[FileName] AS NVARCHAR(MAX)), N'; ') AS [AttachmentNames]
    FROM [dbo].[ChatAttachment] x
    WHERE x.[MessageId] = m.[MessageId]
) att
OUTER APPLY (
    SELECT MAX(m2.[SentAt]) AS [LastMessageAt]
    FROM [dbo].[ChatMessage] m2
    WHERE m2.[ConversationId] = m.[ConversationId]
) lm;
GO

-- ============================================================================
-- PHẦN 7: PHÂN QUYỀN SQL SERVER ROLE TRÊN [HRM] (ĐỒNG BỘ VỚI [UserManagement])
-- Lý do thêm mới: Thực thi phân tầng quyền trực tiếp ở tầng SQL Server cho
-- từng vai trò db_hrm_* khớp hoàn toàn với bảng [SqlRoleMappings].
-- ============================================================================

GRANT CONTROL ON SCHEMA::[dbo] TO [db_hrm_sysadmin];
GRANT SELECT, INSERT, UPDATE ON SCHEMA::[dbo] TO [db_hrm_hr_manager];
GRANT SELECT ON SCHEMA::[dbo] TO [db_hrm_auditor];
DENY  INSERT, UPDATE, DELETE ON SCHEMA::[dbo] TO [db_hrm_auditor];

-- Thêm mới: chỉ cấp hoặc từ chối quyền khi đối tượng tồn tại, tránh lỗi dây chuyền.
IF OBJECT_ID(N'[dbo].[sp_CalculateEmployeeKpiFromTasks]') IS NOT NULL GRANT EXECUTE ON OBJECT::[dbo].[sp_CalculateEmployeeKpiFromTasks] TO [db_hrm_hr_manager], [db_hrm_payroll_officer], [db_hrm_dept_manager];
IF OBJECT_ID(N'[dbo].[sp_CalculateVnPayroll]') IS NOT NULL GRANT EXECUTE ON OBJECT::[dbo].[sp_CalculateVnPayroll]            TO [db_hrm_payroll_officer];
IF OBJECT_ID(N'[dbo].[sp_CalculateVnPayroll]') IS NOT NULL DENY  EXECUTE ON OBJECT::[dbo].[sp_CalculateVnPayroll]            TO [db_hrm_employee], [db_hrm_auditor], [db_hrm_team_lead];
GO

-- Cấp quyền SELECT trên các View tổng hợp cho các vai trò SQL Server phù hợp (thêm mới cùng bộ View ở trên).
-- Nhân viên thường không được SELECT trực tiếp các View chứa lương/hồ sơ toàn công ty; dữ liệu cá nhân do API lọc theo EmployeeId.
-- Thêm mới: chỉ cấp hoặc từ chối quyền khi đối tượng tồn tại, tránh lỗi dây chuyền.
IF OBJECT_ID(N'[dbo].[vw_EmployeeAddressDetail]') IS NOT NULL GRANT SELECT ON OBJECT::[dbo].[vw_EmployeeAddressDetail] TO [db_hrm_hr_manager], [db_hrm_dept_manager], [db_hrm_auditor];
IF OBJECT_ID(N'[dbo].[vw_EmployeeProfile]') IS NOT NULL GRANT SELECT ON OBJECT::[dbo].[vw_EmployeeProfile]       TO [db_hrm_hr_manager], [db_hrm_dept_manager], [db_hrm_auditor];
IF OBJECT_ID(N'[dbo].[vw_WorkShiftDetail]') IS NOT NULL GRANT SELECT ON OBJECT::[dbo].[vw_WorkShiftDetail]       TO [db_hrm_hr_manager], [db_hrm_dept_manager], [db_hrm_team_lead], [db_hrm_payroll_officer], [db_hrm_employee], [db_hrm_auditor];
IF OBJECT_ID(N'[dbo].[vw_AttendanceDetail]') IS NOT NULL GRANT SELECT ON OBJECT::[dbo].[vw_AttendanceDetail]      TO [db_hrm_hr_manager], [db_hrm_dept_manager], [db_hrm_team_lead], [db_hrm_payroll_officer], [db_hrm_auditor];
IF OBJECT_ID(N'[dbo].[vw_TodoTaskDetail]') IS NOT NULL GRANT SELECT ON OBJECT::[dbo].[vw_TodoTaskDetail]        TO [db_hrm_hr_manager], [db_hrm_dept_manager], [db_hrm_team_lead], [db_hrm_auditor];
IF OBJECT_ID(N'[dbo].[vw_EmployeeKpiDetail]') IS NOT NULL GRANT SELECT ON OBJECT::[dbo].[vw_EmployeeKpiDetail]     TO [db_hrm_hr_manager], [db_hrm_dept_manager], [db_hrm_payroll_officer], [db_hrm_auditor];
IF OBJECT_ID(N'[dbo].[vw_PayrollSummary]') IS NOT NULL GRANT SELECT ON OBJECT::[dbo].[vw_PayrollSummary]        TO [db_hrm_payroll_officer], [db_hrm_auditor];
IF OBJECT_ID(N'[dbo].[vw_ChatMessageDetail]') IS NOT NULL GRANT SELECT ON OBJECT::[dbo].[vw_ChatMessageDetail]     TO [db_hrm_hr_manager], [db_hrm_dept_manager], [db_hrm_team_lead], [db_hrm_employee];
GO


-- ============================================================================
-- PHẦN MỞ RỘNG: ĐA CÔNG TY (CompanyId) & CÁC PHÂN HỆ HRM BỔ SUNG
-- Thêm mới: Vi phạm & Kỷ luật, Khen thưởng, Hợp đồng lao động, Tài sản cấp phát,
-- Đào tạo, Tuyển dụng cơ bản, Đánh giá định kỳ, Thông báo nội bộ, Nhật ký thay đổi.
-- ============================================================================
USE [HRM];
GO

-- 1. Nâng cấp tương thích ngược: bổ sung cột [CompanyId] cho các bảng nghiệp vụ cốt lõi nếu chưa có
IF COL_LENGTH(N'dbo.Department', N'CompanyId') IS NULL
    ALTER TABLE [dbo].[Department] ADD [CompanyId] VARCHAR(50) NOT NULL CONSTRAINT [DF_Department_CompanyId] DEFAULT 'CMP_A';
IF COL_LENGTH(N'dbo.CompanyPosition', N'CompanyId') IS NULL
    ALTER TABLE [dbo].[CompanyPosition] ADD [CompanyId] VARCHAR(50) NOT NULL CONSTRAINT [DF_CompanyPosition_CompanyId] DEFAULT 'CMP_A';
IF COL_LENGTH(N'dbo.EmployeeInformation', N'CompanyId') IS NULL
    ALTER TABLE [dbo].[EmployeeInformation] ADD [CompanyId] VARCHAR(50) NOT NULL CONSTRAINT [DF_EmployeeInformation_CompanyId] DEFAULT 'CMP_A';
IF COL_LENGTH(N'dbo.WorkShift', N'CompanyId') IS NULL
    ALTER TABLE [dbo].[WorkShift] ADD [CompanyId] VARCHAR(50) NOT NULL CONSTRAINT [DF_WorkShift_CompanyId] DEFAULT 'CMP_A';
-- Đã sửa: [EmployeeShiftAssignment] không tồn tại; bảng thực tế tương ứng là [EmployeeShiftSchedule].
IF COL_LENGTH(N'dbo.EmployeeShiftSchedule', N'CompanyId') IS NULL
BEGIN
    ALTER TABLE [dbo].[EmployeeShiftSchedule] ADD [CompanyId] VARCHAR(50) NOT NULL CONSTRAINT [DF_EmployeeShiftSchedule_CompanyId] DEFAULT 'CMP_A';
    -- Gán dữ liệu cũ theo công ty của nhân viên để giữ đúng phạm vi phân quyền.
    EXEC sys.sp_executesql N'UPDATE x SET [CompanyId] = e.[CompanyId] FROM [dbo].[EmployeeShiftSchedule] x INNER JOIN [dbo].[EmployeeInformation] e ON e.[Id] = x.[IdEmployee];';
END
IF COL_LENGTH(N'dbo.AttendanceLog', N'CompanyId') IS NULL
BEGIN
    ALTER TABLE [dbo].[AttendanceLog] ADD [CompanyId] VARCHAR(50) NOT NULL CONSTRAINT [DF_AttendanceLog_CompanyId] DEFAULT 'CMP_A';
    -- Gán dữ liệu cũ theo công ty của nhân viên để giữ đúng phạm vi phân quyền.
    EXEC sys.sp_executesql N'UPDATE x SET [CompanyId] = e.[CompanyId] FROM [dbo].[AttendanceLog] x INNER JOIN [dbo].[EmployeeInformation] e ON e.[Id] = x.[IdEmployee];';
END
-- Đã sửa: [AttendanceDailySummary] không tồn tại; bảng thực tế tương ứng là [Timesheet].
IF COL_LENGTH(N'dbo.Timesheet', N'CompanyId') IS NULL
BEGIN
    ALTER TABLE [dbo].[Timesheet] ADD [CompanyId] VARCHAR(50) NOT NULL CONSTRAINT [DF_Timesheet_CompanyId] DEFAULT 'CMP_A';
    -- Gán dữ liệu cũ theo công ty của nhân viên để giữ đúng phạm vi phân quyền.
    EXEC sys.sp_executesql N'UPDATE x SET [CompanyId] = e.[CompanyId] FROM [dbo].[Timesheet] x INNER JOIN [dbo].[EmployeeInformation] e ON e.[Id] = x.[IdEmployee];';
END
IF COL_LENGTH(N'dbo.TodoTask', N'CompanyId') IS NULL
    ALTER TABLE [dbo].[TodoTask] ADD [CompanyId] VARCHAR(50) NOT NULL CONSTRAINT [DF_TodoTask_CompanyId] DEFAULT 'CMP_A';
-- Đã sửa: [EmployeeKpi] không tồn tại; bảng thực tế tương ứng là [EmployeeKpiSummary].
IF COL_LENGTH(N'dbo.EmployeeKpiSummary', N'CompanyId') IS NULL
BEGIN
    ALTER TABLE [dbo].[EmployeeKpiSummary] ADD [CompanyId] VARCHAR(50) NOT NULL CONSTRAINT [DF_EmployeeKpiSummary_CompanyId] DEFAULT 'CMP_A';
    -- Gán dữ liệu cũ theo công ty của nhân viên để giữ đúng phạm vi phân quyền.
    EXEC sys.sp_executesql N'UPDATE x SET [CompanyId] = e.[CompanyId] FROM [dbo].[EmployeeKpiSummary] x INNER JOIN [dbo].[EmployeeInformation] e ON e.[Id] = x.[IdEmployee];';
END
IF COL_LENGTH(N'dbo.PayrollPeriod', N'CompanyId') IS NULL
    ALTER TABLE [dbo].[PayrollPeriod] ADD [CompanyId] VARCHAR(50) NOT NULL CONSTRAINT [DF_PayrollPeriod_CompanyId] DEFAULT 'CMP_A';
-- Đã sửa: [PayrollSlip] không tồn tại; bảng thực tế tương ứng là [Pay].
IF COL_LENGTH(N'dbo.Pay', N'CompanyId') IS NULL
BEGIN
    ALTER TABLE [dbo].[Pay] ADD [CompanyId] VARCHAR(50) NOT NULL CONSTRAINT [DF_Pay_CompanyId] DEFAULT 'CMP_A';
    -- Gán dữ liệu cũ theo công ty của nhân viên để giữ đúng phạm vi phân quyền.
    EXEC sys.sp_executesql N'UPDATE x SET [CompanyId] = e.[CompanyId] FROM [dbo].[Pay] x INNER JOIN [dbo].[EmployeeInformation] e ON e.[Id] = x.[IdEmployee];';
END
IF COL_LENGTH(N'dbo.ChatConversation', N'CompanyId') IS NULL
    ALTER TABLE [dbo].[ChatConversation] ADD [CompanyId] VARCHAR(50) NOT NULL CONSTRAINT [DF_ChatConversation_CompanyId] DEFAULT 'CMP_A';
GO

-- 2. Phân hệ Vi phạm & Kỷ luật (liên kết trừ lương và trừ điểm KPI khi được duyệt)
IF OBJECT_ID(N'[dbo].[ViolationType]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[ViolationType] (
        [Id]                      VARCHAR(50)    NOT NULL CONSTRAINT [PK_ViolationType] PRIMARY KEY,
        [CompanyId]               VARCHAR(50)    NOT NULL CONSTRAINT [DF_ViolationType_CompanyId] DEFAULT 'CMP_A',
        [Code]                    VARCHAR(50)    NOT NULL,
        [DisplayName]             NVARCHAR(150)  NOT NULL,
        [SeverityLevel]           INT            NOT NULL CONSTRAINT [DF_ViolationType_Severity] DEFAULT 1,
        [DefaultPenaltyAmount]    DECIMAL(18,2)  NOT NULL CONSTRAINT [DF_ViolationType_Penalty] DEFAULT 0,
        [DefaultKpiPenaltyPoints] DECIMAL(5,2)   NOT NULL CONSTRAINT [DF_ViolationType_KpiPts] DEFAULT 0,
        [IsDeleted]               BIT            NOT NULL CONSTRAINT [DF_ViolationType_IsDeleted] DEFAULT 0,
        [CreateTime]              DATETIME2(0)   NOT NULL CONSTRAINT [DF_ViolationType_CreateTime] DEFAULT SYSDATETIME()
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [ViolationType] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'ViolationType', @Columns=N'[
{"column": "Id", "type": "VARCHAR(50)", "nullable": 0, "mode": "key"},
{"column": "CompanyId", "type": "VARCHAR(50)", "nullable": 0, "mode": "normal", "default": "(''CMP_A'')", "defaultName": "DF_ViolationType_CompanyId"},
{"column": "Code", "type": "VARCHAR(50)", "nullable": 0, "mode": "normal"},
{"column": "DisplayName", "type": "NVARCHAR(150)", "nullable": 0, "mode": "normal"},
{"column": "SeverityLevel", "type": "INT", "nullable": 0, "mode": "normal", "default": "(1)", "defaultName": "DF_ViolationType_Severity"},
{"column": "DefaultPenaltyAmount", "type": "DECIMAL(18, 2)", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_ViolationType_Penalty"},
{"column": "DefaultKpiPenaltyPoints", "type": "DECIMAL(5, 2)", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_ViolationType_KpiPts"},
{"column": "IsDeleted", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_ViolationType_IsDeleted"},
{"column": "CreateTime", "type": "DATETIME2(0)", "nullable": 0, "mode": "normal", "default": "(SYSDATETIME())", "defaultName": "DF_ViolationType_CreateTime"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [ViolationType].
EXEC #ContellationEnsureKey @Table=N'ViolationType', @Constraint=N'PK_ViolationType', @Kind=N'PRIMARY KEY', @Columns=N'["Id"]', @Definition=N'CONSTRAINT [PK_ViolationType] PRIMARY KEY ([Id])';
GO


IF OBJECT_ID(N'[dbo].[EmployeeViolation]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[EmployeeViolation] (
        [Id]                INT IDENTITY(1,1) NOT NULL CONSTRAINT [PK_EmployeeViolation] PRIMARY KEY,
        [CompanyId]         VARCHAR(50)       NOT NULL CONSTRAINT [DF_EmployeeViolation_CompanyId] DEFAULT 'CMP_A',
        [IdEmployee]        VARCHAR(12)       NOT NULL, -- Đã sửa: khớp kiểu và độ dài với [EmployeeInformation].[Id].
        [IdViolationType]   VARCHAR(50)       NOT NULL,
        [ViolationDate]     DATE              NOT NULL,
        [Description]       NVARCHAR(500)     NULL,
        [EvidenceUrl]       NVARCHAR(500)     NULL,
        [PenaltyAmount]     DECIMAL(18,2)     NOT NULL CONSTRAINT [DF_EmployeeViolation_Penalty] DEFAULT 0,
        [KpiPenaltyPoints]  DECIMAL(5,2)      NOT NULL CONSTRAINT [DF_EmployeeViolation_KpiPts] DEFAULT 0,
        [ApprovalStatus]    VARCHAR(20)       NOT NULL CONSTRAINT [DF_EmployeeViolation_Status] DEFAULT 'Pending'
                            CONSTRAINT [CK_EmployeeViolation_Status] CHECK ([ApprovalStatus] IN ('Pending', 'Approved', 'Rejected')),
        [ApprovedBy]        VARCHAR(50)       NULL,
        [ApprovedAt]        DATETIME2(0)      NULL,
        [IsDeleted]         BIT               NOT NULL CONSTRAINT [DF_EmployeeViolation_IsDeleted] DEFAULT 0,
        [CreateTime]        DATETIME2(0)      NOT NULL CONSTRAINT [DF_EmployeeViolation_CreateTime] DEFAULT SYSDATETIME(),
        [UpdateTime]        DATETIME2(0)      NULL,
        [UpdateBy]          VARCHAR(50)       NULL
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [EmployeeViolation] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'EmployeeViolation', @Columns=N'[
{"column": "Id", "type": "INT IDENTITY(1,1) NOT NULL", "nullable": 0, "mode": "identity"},
{"column": "CompanyId", "type": "VARCHAR(50)", "nullable": 0, "mode": "normal", "default": "(''CMP_A'')", "defaultName": "DF_EmployeeViolation_CompanyId"},
{"column": "IdEmployee", "type": "VARCHAR(12)", "nullable": 0, "mode": "normal", "refTable": "EmployeeInformation", "refColumn": "Id"},
{"column": "IdViolationType", "type": "VARCHAR(50)", "nullable": 0, "mode": "normal", "refTable": "ViolationType", "refColumn": "Id"},
{"column": "ViolationDate", "type": "DATE", "nullable": 0, "mode": "normal"},
{"column": "Description", "type": "NVARCHAR(500)", "nullable": 1, "mode": "normal"},
{"column": "EvidenceUrl", "type": "NVARCHAR(500)", "nullable": 1, "mode": "normal"},
{"column": "PenaltyAmount", "type": "DECIMAL(18, 2)", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_EmployeeViolation_Penalty"},
{"column": "KpiPenaltyPoints", "type": "DECIMAL(5, 2)", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_EmployeeViolation_KpiPts"},
{"column": "ApprovalStatus", "type": "VARCHAR(20)", "nullable": 0, "mode": "normal", "default": "(''Pending'')", "defaultName": "DF_EmployeeViolation_Status", "check": "([ApprovalStatus] IN (''Pending'', ''Approved'', ''Rejected''))", "checkName": "CK_EmployeeViolation_Status"},
{"column": "ApprovedBy", "type": "VARCHAR(50)", "nullable": 1, "mode": "normal"},
{"column": "ApprovedAt", "type": "DATETIME2(0)", "nullable": 1, "mode": "normal"},
{"column": "IsDeleted", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_EmployeeViolation_IsDeleted"},
{"column": "CreateTime", "type": "DATETIME2(0)", "nullable": 0, "mode": "normal", "default": "(SYSDATETIME())", "defaultName": "DF_EmployeeViolation_CreateTime"},
{"column": "UpdateTime", "type": "DATETIME2(0)", "nullable": 1, "mode": "normal"},
{"column": "UpdateBy", "type": "VARCHAR(50)", "nullable": 1, "mode": "normal"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [EmployeeViolation].
EXEC #ContellationEnsureKey @Table=N'EmployeeViolation', @Constraint=N'PK_EmployeeViolation', @Kind=N'PRIMARY KEY', @Columns=N'["Id"]', @Definition=N'CONSTRAINT [PK_EmployeeViolation] PRIMARY KEY ([Id])';
GO

-- Chỉnh sửa: tạo khóa ngoại của [EmployeeViolation] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'EmployeeViolation', @Column=N'IdEmployee', @RefTable=N'EmployeeInformation', @RefColumn=N'Id', @Constraint=N'FK_EmployeeViolation_Emp';
EXEC #ContellationEnsureForeignKey @Table=N'EmployeeViolation', @Column=N'IdViolationType', @RefTable=N'ViolationType', @RefColumn=N'Id', @Constraint=N'FK_EmployeeViolation_Type';
GO

-- Chỉnh sửa: tạo index cả khi [EmployeeViolation] đã tồn tại, nếu index trước đó chưa được tạo.
EXEC #ContellationEnsureIndex @Table=N'EmployeeViolation', @Index=N'IX_EmployeeViolation_Company_Emp', @Sql=N'CREATE INDEX [IX_EmployeeViolation_Company_Emp] ON [dbo].[EmployeeViolation]([CompanyId], [IdEmployee], [ViolationDate]);';
GO


-- 3. Phân hệ Khen thưởng (liên kết cộng thưởng lương và cộng điểm KPI khi được duyệt)
IF OBJECT_ID(N'[dbo].[RewardType]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[RewardType] (
        [Id]                     VARCHAR(50)    NOT NULL CONSTRAINT [PK_RewardType] PRIMARY KEY,
        [CompanyId]              VARCHAR(50)    NOT NULL CONSTRAINT [DF_RewardType_CompanyId] DEFAULT 'CMP_A',
        [Code]                   VARCHAR(50)    NOT NULL,
        [DisplayName]            NVARCHAR(150)  NOT NULL,
        [DefaultBonusAmount]     DECIMAL(18,2)  NOT NULL CONSTRAINT [DF_RewardType_Bonus] DEFAULT 0,
        [DefaultKpiBonusPoints]  DECIMAL(5,2)   NOT NULL CONSTRAINT [DF_RewardType_KpiPts] DEFAULT 0,
        [IsDeleted]              BIT            NOT NULL CONSTRAINT [DF_RewardType_IsDeleted] DEFAULT 0,
        [CreateTime]             DATETIME2(0)   NOT NULL CONSTRAINT [DF_RewardType_CreateTime] DEFAULT SYSDATETIME()
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [RewardType] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'RewardType', @Columns=N'[
{"column": "Id", "type": "VARCHAR(50)", "nullable": 0, "mode": "key"},
{"column": "CompanyId", "type": "VARCHAR(50)", "nullable": 0, "mode": "normal", "default": "(''CMP_A'')", "defaultName": "DF_RewardType_CompanyId"},
{"column": "Code", "type": "VARCHAR(50)", "nullable": 0, "mode": "normal"},
{"column": "DisplayName", "type": "NVARCHAR(150)", "nullable": 0, "mode": "normal"},
{"column": "DefaultBonusAmount", "type": "DECIMAL(18, 2)", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_RewardType_Bonus"},
{"column": "DefaultKpiBonusPoints", "type": "DECIMAL(5, 2)", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_RewardType_KpiPts"},
{"column": "IsDeleted", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_RewardType_IsDeleted"},
{"column": "CreateTime", "type": "DATETIME2(0)", "nullable": 0, "mode": "normal", "default": "(SYSDATETIME())", "defaultName": "DF_RewardType_CreateTime"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [RewardType].
EXEC #ContellationEnsureKey @Table=N'RewardType', @Constraint=N'PK_RewardType', @Kind=N'PRIMARY KEY', @Columns=N'["Id"]', @Definition=N'CONSTRAINT [PK_RewardType] PRIMARY KEY ([Id])';
GO


IF OBJECT_ID(N'[dbo].[EmployeeReward]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[EmployeeReward] (
        [Id]                INT IDENTITY(1,1) NOT NULL CONSTRAINT [PK_EmployeeReward] PRIMARY KEY,
        [CompanyId]         VARCHAR(50)       NOT NULL CONSTRAINT [DF_EmployeeReward_CompanyId] DEFAULT 'CMP_A',
        [IdEmployee]        VARCHAR(12)       NOT NULL, -- Đã sửa: khớp kiểu và độ dài với [EmployeeInformation].[Id].
        [IdRewardType]      VARCHAR(50)       NOT NULL,
        [RewardDate]        DATE              NOT NULL,
        [Reason]            NVARCHAR(500)     NULL,
        [BonusAmount]       DECIMAL(18,2)     NOT NULL CONSTRAINT [DF_EmployeeReward_Bonus] DEFAULT 0,
        [KpiBonusPoints]    DECIMAL(5,2)      NOT NULL CONSTRAINT [DF_EmployeeReward_KpiPts] DEFAULT 0,
        [ApprovalStatus]    VARCHAR(20)       NOT NULL CONSTRAINT [DF_EmployeeReward_Status] DEFAULT 'Pending'
                            CONSTRAINT [CK_EmployeeReward_Status] CHECK ([ApprovalStatus] IN ('Pending', 'Approved', 'Rejected')),
        [ApprovedBy]        VARCHAR(50)       NULL,
        [ApprovedAt]        DATETIME2(0)      NULL,
        [IsDeleted]         BIT               NOT NULL CONSTRAINT [DF_EmployeeReward_IsDeleted] DEFAULT 0,
        [CreateTime]        DATETIME2(0)      NOT NULL CONSTRAINT [DF_EmployeeReward_CreateTime] DEFAULT SYSDATETIME(),
        [UpdateTime]        DATETIME2(0)      NULL,
        [UpdateBy]          VARCHAR(50)       NULL
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [EmployeeReward] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'EmployeeReward', @Columns=N'[
{"column": "Id", "type": "INT IDENTITY(1,1) NOT NULL", "nullable": 0, "mode": "identity"},
{"column": "CompanyId", "type": "VARCHAR(50)", "nullable": 0, "mode": "normal", "default": "(''CMP_A'')", "defaultName": "DF_EmployeeReward_CompanyId"},
{"column": "IdEmployee", "type": "VARCHAR(12)", "nullable": 0, "mode": "normal", "refTable": "EmployeeInformation", "refColumn": "Id"},
{"column": "IdRewardType", "type": "VARCHAR(50)", "nullable": 0, "mode": "normal", "refTable": "RewardType", "refColumn": "Id"},
{"column": "RewardDate", "type": "DATE", "nullable": 0, "mode": "normal"},
{"column": "Reason", "type": "NVARCHAR(500)", "nullable": 1, "mode": "normal"},
{"column": "BonusAmount", "type": "DECIMAL(18, 2)", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_EmployeeReward_Bonus"},
{"column": "KpiBonusPoints", "type": "DECIMAL(5, 2)", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_EmployeeReward_KpiPts"},
{"column": "ApprovalStatus", "type": "VARCHAR(20)", "nullable": 0, "mode": "normal", "default": "(''Pending'')", "defaultName": "DF_EmployeeReward_Status", "check": "([ApprovalStatus] IN (''Pending'', ''Approved'', ''Rejected''))", "checkName": "CK_EmployeeReward_Status"},
{"column": "ApprovedBy", "type": "VARCHAR(50)", "nullable": 1, "mode": "normal"},
{"column": "ApprovedAt", "type": "DATETIME2(0)", "nullable": 1, "mode": "normal"},
{"column": "IsDeleted", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_EmployeeReward_IsDeleted"},
{"column": "CreateTime", "type": "DATETIME2(0)", "nullable": 0, "mode": "normal", "default": "(SYSDATETIME())", "defaultName": "DF_EmployeeReward_CreateTime"},
{"column": "UpdateTime", "type": "DATETIME2(0)", "nullable": 1, "mode": "normal"},
{"column": "UpdateBy", "type": "VARCHAR(50)", "nullable": 1, "mode": "normal"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [EmployeeReward].
EXEC #ContellationEnsureKey @Table=N'EmployeeReward', @Constraint=N'PK_EmployeeReward', @Kind=N'PRIMARY KEY', @Columns=N'["Id"]', @Definition=N'CONSTRAINT [PK_EmployeeReward] PRIMARY KEY ([Id])';
GO

-- Chỉnh sửa: tạo khóa ngoại của [EmployeeReward] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'EmployeeReward', @Column=N'IdEmployee', @RefTable=N'EmployeeInformation', @RefColumn=N'Id', @Constraint=N'FK_EmployeeReward_Emp';
EXEC #ContellationEnsureForeignKey @Table=N'EmployeeReward', @Column=N'IdRewardType', @RefTable=N'RewardType', @RefColumn=N'Id', @Constraint=N'FK_EmployeeReward_Type';
GO

-- Chỉnh sửa: tạo index cả khi [EmployeeReward] đã tồn tại, nếu index trước đó chưa được tạo.
EXEC #ContellationEnsureIndex @Table=N'EmployeeReward', @Index=N'IX_EmployeeReward_Company_Emp', @Sql=N'CREATE INDEX [IX_EmployeeReward_Company_Emp] ON [dbo].[EmployeeReward]([CompanyId], [IdEmployee], [RewardDate]);';
GO


-- 4. Phân hệ Hợp đồng lao động (vòng đời & cảnh báo gia hạn)
IF OBJECT_ID(N'[dbo].[EmploymentContract]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[EmploymentContract] (
        [Id]                INT IDENTITY(1,1) NOT NULL CONSTRAINT [PK_EmploymentContract] PRIMARY KEY,
        [CompanyId]         VARCHAR(50)       NOT NULL CONSTRAINT [DF_EmploymentContract_CompanyId] DEFAULT 'CMP_A',
        [IdEmployee]        VARCHAR(12)       NOT NULL, -- Đã sửa: khớp kiểu và độ dài với [EmployeeInformation].[Id].
        [ContractNumber]    VARCHAR(60)       NOT NULL,
        [ContractType]      VARCHAR(40)       NOT NULL,
        [StartDate]         DATE              NOT NULL,
        [EndDate]           DATE              NULL,
        [BaseSalary]        DECIMAL(18,2)     NOT NULL DEFAULT 0,
        [InsuranceSalary]   DECIMAL(18,2)     NOT NULL DEFAULT 0,
        [ContractStatus]    VARCHAR(20)       NOT NULL CONSTRAINT [DF_EmploymentContract_Status] DEFAULT 'Active'
                            CONSTRAINT [CK_EmploymentContract_Status] CHECK ([ContractStatus] IN ('Draft', 'Active', 'ExpiringSoon', 'Expired', 'Terminated', 'Renewed')),
        [SignedDate]        DATE              NULL,
        [RenewalAlertDays]  INT               NOT NULL CONSTRAINT [DF_EmploymentContract_Alert] DEFAULT 30,
        [Note]              NVARCHAR(500)     NULL,
        [IsDeleted]         BIT               NOT NULL CONSTRAINT [DF_EmploymentContract_IsDeleted] DEFAULT 0,
        [CreateTime]        DATETIME2(0)      NOT NULL CONSTRAINT [DF_EmploymentContract_CreateTime] DEFAULT SYSDATETIME(),
        [UpdateTime]        DATETIME2(0)      NULL,
        [UpdateBy]          VARCHAR(50)       NULL
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [EmploymentContract] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'EmploymentContract', @Columns=N'[
{"column": "Id", "type": "INT IDENTITY(1,1) NOT NULL", "nullable": 0, "mode": "identity"},
{"column": "CompanyId", "type": "VARCHAR(50)", "nullable": 0, "mode": "normal", "default": "(''CMP_A'')", "defaultName": "DF_EmploymentContract_CompanyId"},
{"column": "IdEmployee", "type": "VARCHAR(12)", "nullable": 0, "mode": "normal", "refTable": "EmployeeInformation", "refColumn": "Id"},
{"column": "ContractNumber", "type": "VARCHAR(60)", "nullable": 0, "mode": "normal"},
{"column": "ContractType", "type": "VARCHAR(40)", "nullable": 0, "mode": "normal"},
{"column": "StartDate", "type": "DATE", "nullable": 0, "mode": "normal"},
{"column": "EndDate", "type": "DATE", "nullable": 1, "mode": "normal"},
{"column": "BaseSalary", "type": "DECIMAL(18, 2)", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_EmploymentContract_BaseSalary_Upgrade"},
{"column": "InsuranceSalary", "type": "DECIMAL(18, 2)", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_EmploymentContract_InsuranceSalary_Upgrade"},
{"column": "ContractStatus", "type": "VARCHAR(20)", "nullable": 0, "mode": "normal", "default": "(''Active'')", "defaultName": "DF_EmploymentContract_Status", "check": "([ContractStatus] IN (''Draft'', ''Active'', ''ExpiringSoon'', ''Expired'', ''Terminated'', ''Renewed''))", "checkName": "CK_EmploymentContract_Status"},
{"column": "SignedDate", "type": "DATE", "nullable": 1, "mode": "normal"},
{"column": "RenewalAlertDays", "type": "INT", "nullable": 0, "mode": "normal", "default": "(30)", "defaultName": "DF_EmploymentContract_Alert"},
{"column": "Note", "type": "NVARCHAR(500)", "nullable": 1, "mode": "normal"},
{"column": "IsDeleted", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_EmploymentContract_IsDeleted"},
{"column": "CreateTime", "type": "DATETIME2(0)", "nullable": 0, "mode": "normal", "default": "(SYSDATETIME())", "defaultName": "DF_EmploymentContract_CreateTime"},
{"column": "UpdateTime", "type": "DATETIME2(0)", "nullable": 1, "mode": "normal"},
{"column": "UpdateBy", "type": "VARCHAR(50)", "nullable": 1, "mode": "normal"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [EmploymentContract].
EXEC #ContellationEnsureKey @Table=N'EmploymentContract', @Constraint=N'PK_EmploymentContract', @Kind=N'PRIMARY KEY', @Columns=N'["Id"]', @Definition=N'CONSTRAINT [PK_EmploymentContract] PRIMARY KEY ([Id])';
GO

-- Chỉnh sửa: tạo khóa ngoại của [EmploymentContract] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'EmploymentContract', @Column=N'IdEmployee', @RefTable=N'EmployeeInformation', @RefColumn=N'Id', @Constraint=N'FK_EmploymentContract_Emp';
GO

-- Chỉnh sửa: tạo index cả khi [EmploymentContract] đã tồn tại, nếu index trước đó chưa được tạo.
EXEC #ContellationEnsureIndex @Table=N'EmploymentContract', @Index=N'IX_EmploymentContract_Company_EndDate', @Sql=N'CREATE INDEX [IX_EmploymentContract_Company_EndDate] ON [dbo].[EmploymentContract]([CompanyId], [EndDate]);';
GO


-- 5. Phân hệ Tài sản cấp phát & thu hồi
IF OBJECT_ID(N'[dbo].[CompanyAsset]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[CompanyAsset] (
        [Id]                VARCHAR(50)    NOT NULL CONSTRAINT [PK_CompanyAsset] PRIMARY KEY,
        [CompanyId]         VARCHAR(50)    NOT NULL CONSTRAINT [DF_CompanyAsset_CompanyId] DEFAULT 'CMP_A',
        [AssetCode]         VARCHAR(50)    NOT NULL,
        [DisplayName]       NVARCHAR(150)  NOT NULL,
        [Category]          NVARCHAR(80)   NULL,
        [SerialNumber]      VARCHAR(100)   NULL,
        [PurchaseDate]      DATE           NULL,
        [AssetStatus]       VARCHAR(20)    NOT NULL CONSTRAINT [DF_CompanyAsset_Status] DEFAULT 'Available'
                            CONSTRAINT [CK_CompanyAsset_Status] CHECK ([AssetStatus] IN ('Available', 'Assigned', 'Maintenance', 'Retired')),
        [IsDeleted]         BIT            NOT NULL CONSTRAINT [DF_CompanyAsset_IsDeleted] DEFAULT 0,
        [CreateTime]        DATETIME2(0)   NOT NULL CONSTRAINT [DF_CompanyAsset_CreateTime] DEFAULT SYSDATETIME(),
        [UpdateTime]        DATETIME2(0)   NULL,
        [UpdateBy]          VARCHAR(50)    NULL
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [CompanyAsset] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'CompanyAsset', @Columns=N'[
{"column": "Id", "type": "VARCHAR(50)", "nullable": 0, "mode": "key"},
{"column": "CompanyId", "type": "VARCHAR(50)", "nullable": 0, "mode": "normal", "default": "(''CMP_A'')", "defaultName": "DF_CompanyAsset_CompanyId"},
{"column": "AssetCode", "type": "VARCHAR(50)", "nullable": 0, "mode": "normal"},
{"column": "DisplayName", "type": "NVARCHAR(150)", "nullable": 0, "mode": "normal"},
{"column": "Category", "type": "NVARCHAR(80)", "nullable": 1, "mode": "normal"},
{"column": "SerialNumber", "type": "VARCHAR(100)", "nullable": 1, "mode": "normal"},
{"column": "PurchaseDate", "type": "DATE", "nullable": 1, "mode": "normal"},
{"column": "AssetStatus", "type": "VARCHAR(20)", "nullable": 0, "mode": "normal", "default": "(''Available'')", "defaultName": "DF_CompanyAsset_Status", "check": "([AssetStatus] IN (''Available'', ''Assigned'', ''Maintenance'', ''Retired''))", "checkName": "CK_CompanyAsset_Status"},
{"column": "IsDeleted", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_CompanyAsset_IsDeleted"},
{"column": "CreateTime", "type": "DATETIME2(0)", "nullable": 0, "mode": "normal", "default": "(SYSDATETIME())", "defaultName": "DF_CompanyAsset_CreateTime"},
{"column": "UpdateTime", "type": "DATETIME2(0)", "nullable": 1, "mode": "normal"},
{"column": "UpdateBy", "type": "VARCHAR(50)", "nullable": 1, "mode": "normal"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [CompanyAsset].
EXEC #ContellationEnsureKey @Table=N'CompanyAsset', @Constraint=N'PK_CompanyAsset', @Kind=N'PRIMARY KEY', @Columns=N'["Id"]', @Definition=N'CONSTRAINT [PK_CompanyAsset] PRIMARY KEY ([Id])';
GO


IF OBJECT_ID(N'[dbo].[EmployeeAssetAssignment]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[EmployeeAssetAssignment] (
        [Id]                  INT IDENTITY(1,1) NOT NULL CONSTRAINT [PK_EmployeeAssetAssignment] PRIMARY KEY,
        [CompanyId]           VARCHAR(50)       NOT NULL CONSTRAINT [DF_EmployeeAssetAssignment_CompanyId] DEFAULT 'CMP_A',
        [IdAsset]             VARCHAR(50)       NOT NULL,
        [IdEmployee]          VARCHAR(12)       NOT NULL, -- Đã sửa: khớp kiểu và độ dài với [EmployeeInformation].[Id].
        [AssignedDate]        DATE              NOT NULL,
        [ExpectedReturnDate]  DATE              NULL,
        [ReturnedDate]        DATE              NULL,
        [ConditionOnAssign]   NVARCHAR(200)     NULL,
        [ConditionOnReturn]   NVARCHAR(200)     NULL,
        [Status]              VARCHAR(20)       NOT NULL CONSTRAINT [DF_EmployeeAssetAssignment_Status] DEFAULT 'Assigned',
        [IsDeleted]           BIT               NOT NULL CONSTRAINT [DF_EmployeeAssetAssignment_IsDeleted] DEFAULT 0,
        [CreateTime]          DATETIME2(0)      NOT NULL CONSTRAINT [DF_EmployeeAssetAssignment_CreateTime] DEFAULT SYSDATETIME(),
        [UpdateTime]          DATETIME2(0)      NULL,
        [UpdateBy]            VARCHAR(50)       NULL
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [EmployeeAssetAssignment] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'EmployeeAssetAssignment', @Columns=N'[
{"column": "Id", "type": "INT IDENTITY(1,1) NOT NULL", "nullable": 0, "mode": "identity"},
{"column": "CompanyId", "type": "VARCHAR(50)", "nullable": 0, "mode": "normal", "default": "(''CMP_A'')", "defaultName": "DF_EmployeeAssetAssignment_CompanyId"},
{"column": "IdAsset", "type": "VARCHAR(50)", "nullable": 0, "mode": "normal", "refTable": "CompanyAsset", "refColumn": "Id"},
{"column": "IdEmployee", "type": "VARCHAR(12)", "nullable": 0, "mode": "normal", "refTable": "EmployeeInformation", "refColumn": "Id"},
{"column": "AssignedDate", "type": "DATE", "nullable": 0, "mode": "normal"},
{"column": "ExpectedReturnDate", "type": "DATE", "nullable": 1, "mode": "normal"},
{"column": "ReturnedDate", "type": "DATE", "nullable": 1, "mode": "normal"},
{"column": "ConditionOnAssign", "type": "NVARCHAR(200)", "nullable": 1, "mode": "normal"},
{"column": "ConditionOnReturn", "type": "NVARCHAR(200)", "nullable": 1, "mode": "normal"},
{"column": "Status", "type": "VARCHAR(20)", "nullable": 0, "mode": "normal", "default": "(''Assigned'')", "defaultName": "DF_EmployeeAssetAssignment_Status"},
{"column": "IsDeleted", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_EmployeeAssetAssignment_IsDeleted"},
{"column": "CreateTime", "type": "DATETIME2(0)", "nullable": 0, "mode": "normal", "default": "(SYSDATETIME())", "defaultName": "DF_EmployeeAssetAssignment_CreateTime"},
{"column": "UpdateTime", "type": "DATETIME2(0)", "nullable": 1, "mode": "normal"},
{"column": "UpdateBy", "type": "VARCHAR(50)", "nullable": 1, "mode": "normal"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [EmployeeAssetAssignment].
EXEC #ContellationEnsureKey @Table=N'EmployeeAssetAssignment', @Constraint=N'PK_EmployeeAssetAssignment', @Kind=N'PRIMARY KEY', @Columns=N'["Id"]', @Definition=N'CONSTRAINT [PK_EmployeeAssetAssignment] PRIMARY KEY ([Id])';
GO

-- Chỉnh sửa: tạo khóa ngoại của [EmployeeAssetAssignment] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'EmployeeAssetAssignment', @Column=N'IdAsset', @RefTable=N'CompanyAsset', @RefColumn=N'Id', @Constraint=N'FK_EmployeeAssetAssignment_Asset';
EXEC #ContellationEnsureForeignKey @Table=N'EmployeeAssetAssignment', @Column=N'IdEmployee', @RefTable=N'EmployeeInformation', @RefColumn=N'Id', @Constraint=N'FK_EmployeeAssetAssignment_Emp';
GO


-- 6. Phân hệ Đào tạo (khóa học & ghi danh)
IF OBJECT_ID(N'[dbo].[TrainingCourse]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[TrainingCourse] (
        [Id]                VARCHAR(50)    NOT NULL CONSTRAINT [PK_TrainingCourse] PRIMARY KEY,
        [CompanyId]         VARCHAR(50)    NOT NULL CONSTRAINT [DF_TrainingCourse_CompanyId] DEFAULT 'CMP_A',
        [CourseCode]        VARCHAR(50)    NOT NULL,
        [DisplayName]       NVARCHAR(200)  NOT NULL,
        [Trainer]           NVARCHAR(150)  NULL,
        [StartDate]         DATE           NOT NULL,
        [EndDate]           DATE           NULL,
        [Status]            VARCHAR(20)    NOT NULL CONSTRAINT [DF_TrainingCourse_Status] DEFAULT 'Planned',
        [IsDeleted]         BIT            NOT NULL CONSTRAINT [DF_TrainingCourse_IsDeleted] DEFAULT 0,
        [CreateTime]        DATETIME2(0)   NOT NULL CONSTRAINT [DF_TrainingCourse_CreateTime] DEFAULT SYSDATETIME()
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [TrainingCourse] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'TrainingCourse', @Columns=N'[
{"column": "Id", "type": "VARCHAR(50)", "nullable": 0, "mode": "key"},
{"column": "CompanyId", "type": "VARCHAR(50)", "nullable": 0, "mode": "normal", "default": "(''CMP_A'')", "defaultName": "DF_TrainingCourse_CompanyId"},
{"column": "CourseCode", "type": "VARCHAR(50)", "nullable": 0, "mode": "normal"},
{"column": "DisplayName", "type": "NVARCHAR(200)", "nullable": 0, "mode": "normal"},
{"column": "Trainer", "type": "NVARCHAR(150)", "nullable": 1, "mode": "normal"},
{"column": "StartDate", "type": "DATE", "nullable": 0, "mode": "normal"},
{"column": "EndDate", "type": "DATE", "nullable": 1, "mode": "normal"},
{"column": "Status", "type": "VARCHAR(20)", "nullable": 0, "mode": "normal", "default": "(''Planned'')", "defaultName": "DF_TrainingCourse_Status"},
{"column": "IsDeleted", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_TrainingCourse_IsDeleted"},
{"column": "CreateTime", "type": "DATETIME2(0)", "nullable": 0, "mode": "normal", "default": "(SYSDATETIME())", "defaultName": "DF_TrainingCourse_CreateTime"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [TrainingCourse].
EXEC #ContellationEnsureKey @Table=N'TrainingCourse', @Constraint=N'PK_TrainingCourse', @Kind=N'PRIMARY KEY', @Columns=N'["Id"]', @Definition=N'CONSTRAINT [PK_TrainingCourse] PRIMARY KEY ([Id])';
GO


IF OBJECT_ID(N'[dbo].[TrainingEnrollment]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[TrainingEnrollment] (
        [Id]                 INT IDENTITY(1,1) NOT NULL CONSTRAINT [PK_TrainingEnrollment] PRIMARY KEY,
        [CompanyId]          VARCHAR(50)       NOT NULL CONSTRAINT [DF_TrainingEnrollment_CompanyId] DEFAULT 'CMP_A',
        [IdCourse]           VARCHAR(50)       NOT NULL,
        [IdEmployee]         VARCHAR(12)       NOT NULL, -- Đã sửa: khớp kiểu và độ dài với [EmployeeInformation].[Id].
        [EnrollmentStatus]   VARCHAR(20)       NOT NULL CONSTRAINT [DF_TrainingEnrollment_Status] DEFAULT 'Enrolled',
        [Score]              DECIMAL(5,2)      NULL,
        [CertificateIssued]  BIT               NOT NULL CONSTRAINT [DF_TrainingEnrollment_Cert] DEFAULT 0,
        [CompletedAt]        DATETIME2(0)      NULL,
        [IsDeleted]          BIT               NOT NULL CONSTRAINT [DF_TrainingEnrollment_IsDeleted] DEFAULT 0,
        [CreateTime]         DATETIME2(0)      NOT NULL CONSTRAINT [DF_TrainingEnrollment_CreateTime] DEFAULT SYSDATETIME()
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [TrainingEnrollment] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'TrainingEnrollment', @Columns=N'[
{"column": "Id", "type": "INT IDENTITY(1,1) NOT NULL", "nullable": 0, "mode": "identity"},
{"column": "CompanyId", "type": "VARCHAR(50)", "nullable": 0, "mode": "normal", "default": "(''CMP_A'')", "defaultName": "DF_TrainingEnrollment_CompanyId"},
{"column": "IdCourse", "type": "VARCHAR(50)", "nullable": 0, "mode": "normal", "refTable": "TrainingCourse", "refColumn": "Id"},
{"column": "IdEmployee", "type": "VARCHAR(12)", "nullable": 0, "mode": "normal", "refTable": "EmployeeInformation", "refColumn": "Id"},
{"column": "EnrollmentStatus", "type": "VARCHAR(20)", "nullable": 0, "mode": "normal", "default": "(''Enrolled'')", "defaultName": "DF_TrainingEnrollment_Status"},
{"column": "Score", "type": "DECIMAL(5, 2)", "nullable": 1, "mode": "normal"},
{"column": "CertificateIssued", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_TrainingEnrollment_Cert"},
{"column": "CompletedAt", "type": "DATETIME2(0)", "nullable": 1, "mode": "normal"},
{"column": "IsDeleted", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_TrainingEnrollment_IsDeleted"},
{"column": "CreateTime", "type": "DATETIME2(0)", "nullable": 0, "mode": "normal", "default": "(SYSDATETIME())", "defaultName": "DF_TrainingEnrollment_CreateTime"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [TrainingEnrollment].
EXEC #ContellationEnsureKey @Table=N'TrainingEnrollment', @Constraint=N'PK_TrainingEnrollment', @Kind=N'PRIMARY KEY', @Columns=N'["Id"]', @Definition=N'CONSTRAINT [PK_TrainingEnrollment] PRIMARY KEY ([Id])';
GO

-- Chỉnh sửa: tạo khóa ngoại của [TrainingEnrollment] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'TrainingEnrollment', @Column=N'IdCourse', @RefTable=N'TrainingCourse', @RefColumn=N'Id', @Constraint=N'FK_TrainingEnrollment_Course';
EXEC #ContellationEnsureForeignKey @Table=N'TrainingEnrollment', @Column=N'IdEmployee', @RefTable=N'EmployeeInformation', @RefColumn=N'Id', @Constraint=N'FK_TrainingEnrollment_Emp';
GO


-- 7. Phân hệ Tuyển dụng cơ bản
IF OBJECT_ID(N'[dbo].[JobPosting]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[JobPosting] (
        [Id]                VARCHAR(50)    NOT NULL CONSTRAINT [PK_JobPosting] PRIMARY KEY,
        [CompanyId]         VARCHAR(50)    NOT NULL CONSTRAINT [DF_JobPosting_CompanyId] DEFAULT 'CMP_A',
        [IdDepartment]      VARCHAR(10)    NULL, -- Đã sửa: khớp kiểu và độ dài với [Department].[Id].
        [IdPosition]        VARCHAR(10)    NULL, -- Đã sửa: khớp kiểu và độ dài với [CompanyPosition].[Id].
        [Title]             NVARCHAR(200)  NOT NULL,
        [Headcount]         INT            NOT NULL CONSTRAINT [DF_JobPosting_Headcount] DEFAULT 1,
        [Status]            VARCHAR(20)    NOT NULL CONSTRAINT [DF_JobPosting_Status] DEFAULT 'Open',
        [OpenDate]          DATE           NOT NULL,
        [CloseDate]         DATE           NULL,
        [IsDeleted]         BIT            NOT NULL CONSTRAINT [DF_JobPosting_IsDeleted] DEFAULT 0,
        [CreateTime]        DATETIME2(0)   NOT NULL CONSTRAINT [DF_JobPosting_CreateTime] DEFAULT SYSDATETIME()
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [JobPosting] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'JobPosting', @Columns=N'[
{"column": "Id", "type": "VARCHAR(50)", "nullable": 0, "mode": "key"},
{"column": "CompanyId", "type": "VARCHAR(50)", "nullable": 0, "mode": "normal", "default": "(''CMP_A'')", "defaultName": "DF_JobPosting_CompanyId"},
{"column": "IdDepartment", "type": "VARCHAR(10)", "nullable": 1, "mode": "normal", "refTable": "Department", "refColumn": "Id"},
{"column": "IdPosition", "type": "VARCHAR(10)", "nullable": 1, "mode": "normal", "refTable": "CompanyPosition", "refColumn": "Id"},
{"column": "Title", "type": "NVARCHAR(200)", "nullable": 0, "mode": "normal"},
{"column": "Headcount", "type": "INT", "nullable": 0, "mode": "normal", "default": "(1)", "defaultName": "DF_JobPosting_Headcount"},
{"column": "Status", "type": "VARCHAR(20)", "nullable": 0, "mode": "normal", "default": "(''Open'')", "defaultName": "DF_JobPosting_Status"},
{"column": "OpenDate", "type": "DATE", "nullable": 0, "mode": "normal"},
{"column": "CloseDate", "type": "DATE", "nullable": 1, "mode": "normal"},
{"column": "IsDeleted", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_JobPosting_IsDeleted"},
{"column": "CreateTime", "type": "DATETIME2(0)", "nullable": 0, "mode": "normal", "default": "(SYSDATETIME())", "defaultName": "DF_JobPosting_CreateTime"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [JobPosting].
EXEC #ContellationEnsureKey @Table=N'JobPosting', @Constraint=N'PK_JobPosting', @Kind=N'PRIMARY KEY', @Columns=N'["Id"]', @Definition=N'CONSTRAINT [PK_JobPosting] PRIMARY KEY ([Id])';
GO

-- Chỉnh sửa: tạo khóa ngoại của [JobPosting] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'JobPosting', @Column=N'IdDepartment', @RefTable=N'Department', @RefColumn=N'Id', @Constraint=N'FK_JobPosting_Dept';
EXEC #ContellationEnsureForeignKey @Table=N'JobPosting', @Column=N'IdPosition', @RefTable=N'CompanyPosition', @RefColumn=N'Id', @Constraint=N'FK_JobPosting_Pos';
GO


IF OBJECT_ID(N'[dbo].[CandidateApplication]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[CandidateApplication] (
        [Id]                INT IDENTITY(1,1) NOT NULL CONSTRAINT [PK_CandidateApplication] PRIMARY KEY,
        [CompanyId]         VARCHAR(50)       NOT NULL CONSTRAINT [DF_CandidateApplication_CompanyId] DEFAULT 'CMP_A',
        [IdJobPosting]      VARCHAR(50)       NOT NULL,
        [FullName]          NVARCHAR(150)     NOT NULL,
        [Email]             NVARCHAR(150)     NULL,
        [Phone]             VARCHAR(30)       NULL,
        [Stage]             VARCHAR(30)       NOT NULL CONSTRAINT [DF_CandidateApplication_Stage] DEFAULT 'Applied',
        [InterviewScore]    DECIMAL(5,2)      NULL,
        [Note]              NVARCHAR(500)     NULL,
        [IsDeleted]         BIT               NOT NULL CONSTRAINT [DF_CandidateApplication_IsDeleted] DEFAULT 0,
        [CreateTime]        DATETIME2(0)      NOT NULL CONSTRAINT [DF_CandidateApplication_CreateTime] DEFAULT SYSDATETIME()
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [CandidateApplication] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'CandidateApplication', @Columns=N'[
{"column": "Id", "type": "INT IDENTITY(1,1) NOT NULL", "nullable": 0, "mode": "identity"},
{"column": "CompanyId", "type": "VARCHAR(50)", "nullable": 0, "mode": "normal", "default": "(''CMP_A'')", "defaultName": "DF_CandidateApplication_CompanyId"},
{"column": "IdJobPosting", "type": "VARCHAR(50)", "nullable": 0, "mode": "normal", "refTable": "JobPosting", "refColumn": "Id"},
{"column": "FullName", "type": "NVARCHAR(150)", "nullable": 0, "mode": "normal"},
{"column": "Email", "type": "NVARCHAR(150)", "nullable": 1, "mode": "normal"},
{"column": "Phone", "type": "VARCHAR(30)", "nullable": 1, "mode": "normal"},
{"column": "Stage", "type": "VARCHAR(30)", "nullable": 0, "mode": "normal", "default": "(''Applied'')", "defaultName": "DF_CandidateApplication_Stage"},
{"column": "InterviewScore", "type": "DECIMAL(5, 2)", "nullable": 1, "mode": "normal"},
{"column": "Note", "type": "NVARCHAR(500)", "nullable": 1, "mode": "normal"},
{"column": "IsDeleted", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_CandidateApplication_IsDeleted"},
{"column": "CreateTime", "type": "DATETIME2(0)", "nullable": 0, "mode": "normal", "default": "(SYSDATETIME())", "defaultName": "DF_CandidateApplication_CreateTime"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [CandidateApplication].
EXEC #ContellationEnsureKey @Table=N'CandidateApplication', @Constraint=N'PK_CandidateApplication', @Kind=N'PRIMARY KEY', @Columns=N'["Id"]', @Definition=N'CONSTRAINT [PK_CandidateApplication] PRIMARY KEY ([Id])';
GO

-- Chỉnh sửa: tạo khóa ngoại của [CandidateApplication] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'CandidateApplication', @Column=N'IdJobPosting', @RefTable=N'JobPosting', @RefColumn=N'Id', @Constraint=N'FK_CandidateApplication_Job';
GO


-- 8. Phân hệ Đánh giá định kỳ
IF OBJECT_ID(N'[dbo].[PerformanceReviewCycle]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[PerformanceReviewCycle] (
        [Id]                VARCHAR(50)    NOT NULL CONSTRAINT [PK_PerformanceReviewCycle] PRIMARY KEY,
        [CompanyId]         VARCHAR(50)    NOT NULL CONSTRAINT [DF_PerformanceReviewCycle_CompanyId] DEFAULT 'CMP_A',
        [CycleName]         NVARCHAR(150)  NOT NULL,
        [StartDate]         DATE           NOT NULL,
        [EndDate]           DATE           NOT NULL,
        [Status]            VARCHAR(20)    NOT NULL CONSTRAINT [DF_PerformanceReviewCycle_Status] DEFAULT 'Open',
        [IsDeleted]         BIT            NOT NULL CONSTRAINT [DF_PerformanceReviewCycle_IsDeleted] DEFAULT 0,
        [CreateTime]        DATETIME2(0)   NOT NULL CONSTRAINT [DF_PerformanceReviewCycle_CreateTime] DEFAULT SYSDATETIME()
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [PerformanceReviewCycle] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'PerformanceReviewCycle', @Columns=N'[
{"column": "Id", "type": "VARCHAR(50)", "nullable": 0, "mode": "key"},
{"column": "CompanyId", "type": "VARCHAR(50)", "nullable": 0, "mode": "normal", "default": "(''CMP_A'')", "defaultName": "DF_PerformanceReviewCycle_CompanyId"},
{"column": "CycleName", "type": "NVARCHAR(150)", "nullable": 0, "mode": "normal"},
{"column": "StartDate", "type": "DATE", "nullable": 0, "mode": "normal"},
{"column": "EndDate", "type": "DATE", "nullable": 0, "mode": "normal"},
{"column": "Status", "type": "VARCHAR(20)", "nullable": 0, "mode": "normal", "default": "(''Open'')", "defaultName": "DF_PerformanceReviewCycle_Status"},
{"column": "IsDeleted", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_PerformanceReviewCycle_IsDeleted"},
{"column": "CreateTime", "type": "DATETIME2(0)", "nullable": 0, "mode": "normal", "default": "(SYSDATETIME())", "defaultName": "DF_PerformanceReviewCycle_CreateTime"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [PerformanceReviewCycle].
EXEC #ContellationEnsureKey @Table=N'PerformanceReviewCycle', @Constraint=N'PK_PerformanceReviewCycle', @Kind=N'PRIMARY KEY', @Columns=N'["Id"]', @Definition=N'CONSTRAINT [PK_PerformanceReviewCycle] PRIMARY KEY ([Id])';
GO


IF OBJECT_ID(N'[dbo].[PerformanceReview]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[PerformanceReview] (
        [Id]                INT IDENTITY(1,1) NOT NULL CONSTRAINT [PK_PerformanceReview] PRIMARY KEY,
        [CompanyId]         VARCHAR(50)       NOT NULL CONSTRAINT [DF_PerformanceReview_CompanyId] DEFAULT 'CMP_A',
        [IdCycle]           VARCHAR(50)       NOT NULL,
        [IdEmployee]        VARCHAR(12)       NOT NULL, -- Đã sửa: khớp kiểu và độ dài với [EmployeeInformation].[Id].
        [ReviewerId]        VARCHAR(12)       NULL, -- Đã sửa: khớp kiểu và độ dài với [EmployeeInformation].[Id].
        [SelfScore]         DECIMAL(5,2)      NULL,
        [ManagerScore]      DECIMAL(5,2)      NULL,
        [FinalScore]        DECIMAL(5,2)      NULL,
        [Summary]           NVARCHAR(1000)    NULL,
        [Status]            VARCHAR(20)       NOT NULL CONSTRAINT [DF_PerformanceReview_Status] DEFAULT 'Draft',
        [IsDeleted]         BIT               NOT NULL CONSTRAINT [DF_PerformanceReview_IsDeleted] DEFAULT 0,
        [CreateTime]        DATETIME2(0)      NOT NULL CONSTRAINT [DF_PerformanceReview_CreateTime] DEFAULT SYSDATETIME()
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [PerformanceReview] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'PerformanceReview', @Columns=N'[
{"column": "Id", "type": "INT IDENTITY(1,1) NOT NULL", "nullable": 0, "mode": "identity"},
{"column": "CompanyId", "type": "VARCHAR(50)", "nullable": 0, "mode": "normal", "default": "(''CMP_A'')", "defaultName": "DF_PerformanceReview_CompanyId"},
{"column": "IdCycle", "type": "VARCHAR(50)", "nullable": 0, "mode": "normal", "refTable": "PerformanceReviewCycle", "refColumn": "Id"},
{"column": "IdEmployee", "type": "VARCHAR(12)", "nullable": 0, "mode": "normal", "refTable": "EmployeeInformation", "refColumn": "Id"},
{"column": "ReviewerId", "type": "VARCHAR(12)", "nullable": 1, "mode": "normal", "refTable": "EmployeeInformation", "refColumn": "Id"},
{"column": "SelfScore", "type": "DECIMAL(5, 2)", "nullable": 1, "mode": "normal"},
{"column": "ManagerScore", "type": "DECIMAL(5, 2)", "nullable": 1, "mode": "normal"},
{"column": "FinalScore", "type": "DECIMAL(5, 2)", "nullable": 1, "mode": "normal"},
{"column": "Summary", "type": "NVARCHAR(1000)", "nullable": 1, "mode": "normal"},
{"column": "Status", "type": "VARCHAR(20)", "nullable": 0, "mode": "normal", "default": "(''Draft'')", "defaultName": "DF_PerformanceReview_Status"},
{"column": "IsDeleted", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_PerformanceReview_IsDeleted"},
{"column": "CreateTime", "type": "DATETIME2(0)", "nullable": 0, "mode": "normal", "default": "(SYSDATETIME())", "defaultName": "DF_PerformanceReview_CreateTime"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [PerformanceReview].
EXEC #ContellationEnsureKey @Table=N'PerformanceReview', @Constraint=N'PK_PerformanceReview', @Kind=N'PRIMARY KEY', @Columns=N'["Id"]', @Definition=N'CONSTRAINT [PK_PerformanceReview] PRIMARY KEY ([Id])';
GO

-- Chỉnh sửa: tạo khóa ngoại của [PerformanceReview] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'PerformanceReview', @Column=N'IdCycle', @RefTable=N'PerformanceReviewCycle', @RefColumn=N'Id', @Constraint=N'FK_PerformanceReview_Cycle';
EXEC #ContellationEnsureForeignKey @Table=N'PerformanceReview', @Column=N'IdEmployee', @RefTable=N'EmployeeInformation', @RefColumn=N'Id', @Constraint=N'FK_PerformanceReview_Emp';
EXEC #ContellationEnsureForeignKey @Table=N'PerformanceReview', @Column=N'ReviewerId', @RefTable=N'EmployeeInformation', @RefColumn=N'Id', @Constraint=N'FK_PerformanceReview_Reviewer';
GO


-- 9. Thông báo nội bộ & Nhật ký thay đổi (Audit)
IF OBJECT_ID(N'[dbo].[InternalAnnouncement]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[InternalAnnouncement] (
        [Id]                INT IDENTITY(1,1) NOT NULL CONSTRAINT [PK_InternalAnnouncement] PRIMARY KEY,
        [CompanyId]         VARCHAR(50)       NOT NULL CONSTRAINT [DF_InternalAnnouncement_CompanyId] DEFAULT 'CMP_A',
        [Title]             NVARCHAR(200)     NOT NULL,
        [Content]           NVARCHAR(MAX)     NOT NULL,
        [Priority]          VARCHAR(20)       NOT NULL CONSTRAINT [DF_InternalAnnouncement_Priority] DEFAULT 'Normal',
        [PublishedBy]       VARCHAR(50)       NULL,
        [PublishedAt]       DATETIME2(0)      NOT NULL CONSTRAINT [DF_InternalAnnouncement_PublishedAt] DEFAULT SYSDATETIME(),
        [ExpiresAt]         DATETIME2(0)      NULL,
        [IsPinned]          BIT               NOT NULL CONSTRAINT [DF_InternalAnnouncement_IsPinned] DEFAULT 0,
        [IsDeleted]         BIT               NOT NULL CONSTRAINT [DF_InternalAnnouncement_IsDeleted] DEFAULT 0,
        [CreateTime]        DATETIME2(0)      NOT NULL CONSTRAINT [DF_InternalAnnouncement_CreateTime] DEFAULT SYSDATETIME()
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [InternalAnnouncement] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'InternalAnnouncement', @Columns=N'[
{"column": "Id", "type": "INT IDENTITY(1,1) NOT NULL", "nullable": 0, "mode": "identity"},
{"column": "CompanyId", "type": "VARCHAR(50)", "nullable": 0, "mode": "normal", "default": "(''CMP_A'')", "defaultName": "DF_InternalAnnouncement_CompanyId"},
{"column": "Title", "type": "NVARCHAR(200)", "nullable": 0, "mode": "normal"},
{"column": "Content", "type": "NVARCHAR(MAX)", "nullable": 0, "mode": "normal"},
{"column": "Priority", "type": "VARCHAR(20)", "nullable": 0, "mode": "normal", "default": "(''Normal'')", "defaultName": "DF_InternalAnnouncement_Priority"},
{"column": "PublishedBy", "type": "VARCHAR(50)", "nullable": 1, "mode": "normal"},
{"column": "PublishedAt", "type": "DATETIME2(0)", "nullable": 0, "mode": "normal", "default": "(SYSDATETIME())", "defaultName": "DF_InternalAnnouncement_PublishedAt"},
{"column": "ExpiresAt", "type": "DATETIME2(0)", "nullable": 1, "mode": "normal"},
{"column": "IsPinned", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_InternalAnnouncement_IsPinned"},
{"column": "IsDeleted", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_InternalAnnouncement_IsDeleted"},
{"column": "CreateTime", "type": "DATETIME2(0)", "nullable": 0, "mode": "normal", "default": "(SYSDATETIME())", "defaultName": "DF_InternalAnnouncement_CreateTime"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [InternalAnnouncement].
EXEC #ContellationEnsureKey @Table=N'InternalAnnouncement', @Constraint=N'PK_InternalAnnouncement', @Kind=N'PRIMARY KEY', @Columns=N'["Id"]', @Definition=N'CONSTRAINT [PK_InternalAnnouncement] PRIMARY KEY ([Id])';
GO


IF OBJECT_ID(N'[dbo].[HrmAuditLog]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[HrmAuditLog] (
        [Id]                BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT [PK_HrmAuditLog] PRIMARY KEY,
        [CompanyId]         VARCHAR(50)          NOT NULL CONSTRAINT [DF_HrmAuditLog_CompanyId] DEFAULT 'CMP_A',
        [TableName]         VARCHAR(100)         NOT NULL,
        [RecordId]          VARCHAR(100)         NOT NULL,
        [Action]            VARCHAR(30)          NOT NULL,
        [ActorUserId]       UNIQUEIDENTIFIER     NULL,
        [OldValuesJson]     NVARCHAR(MAX)        NULL,
        [NewValuesJson]     NVARCHAR(MAX)        NULL,
        [CreateTime]        DATETIME2(0)         NOT NULL CONSTRAINT [DF_HrmAuditLog_CreateTime] DEFAULT SYSDATETIME()
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [HrmAuditLog] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'HrmAuditLog', @Columns=N'[
{"column": "Id", "type": "BIGINT IDENTITY(1,1) NOT NULL", "nullable": 0, "mode": "identity"},
{"column": "CompanyId", "type": "VARCHAR(50)", "nullable": 0, "mode": "normal", "default": "(''CMP_A'')", "defaultName": "DF_HrmAuditLog_CompanyId"},
{"column": "TableName", "type": "VARCHAR(100)", "nullable": 0, "mode": "normal"},
{"column": "RecordId", "type": "VARCHAR(100)", "nullable": 0, "mode": "normal"},
{"column": "Action", "type": "VARCHAR(30)", "nullable": 0, "mode": "normal"},
{"column": "ActorUserId", "type": "UNIQUEIDENTIFIER", "nullable": 1, "mode": "normal"},
{"column": "OldValuesJson", "type": "NVARCHAR(MAX)", "nullable": 1, "mode": "normal"},
{"column": "NewValuesJson", "type": "NVARCHAR(MAX)", "nullable": 1, "mode": "normal"},
{"column": "CreateTime", "type": "DATETIME2(0)", "nullable": 0, "mode": "normal", "default": "(SYSDATETIME())", "defaultName": "DF_HrmAuditLog_CreateTime"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [HrmAuditLog].
EXEC #ContellationEnsureKey @Table=N'HrmAuditLog', @Constraint=N'PK_HrmAuditLog', @Kind=N'PRIMARY KEY', @Columns=N'["Id"]', @Definition=N'CONSTRAINT [PK_HrmAuditLog] PRIMARY KEY ([Id])';
GO

-- Chỉnh sửa: tạo index cả khi [HrmAuditLog] đã tồn tại, nếu index trước đó chưa được tạo.
EXEC #ContellationEnsureIndex @Table=N'HrmAuditLog', @Index=N'IX_HrmAuditLog_Company_Table', @Sql=N'CREATE INDEX [IX_HrmAuditLog_Company_Table] ON [dbo].[HrmAuditLog]([CompanyId], [TableName], [CreateTime] DESC);';
GO


-- 10. Bộ View tổng hợp cho các phân hệ mới (gắn sẵn CompanyId phục vụ bộ tự sinh truy vấn)
-- ============================================================================
-- Thêm mới: Đồng bộ cấu trúc CSDL với DTO và bộ tự sinh truy vấn; chỉ thêm cột thiếu, giữ nguyên dữ liệu hiện có.
USE [HRM];
GO
-- Thêm mới: Bổ sung [ViolationType].[UpdateTime] để khớp với DTO khi thêm, đọc hoặc cập nhật dữ liệu.
IF COL_LENGTH(N'dbo.ViolationType', N'UpdateTime') IS NULL
    ALTER TABLE [dbo].[ViolationType] ADD [UpdateTime] DATETIME2(0) NULL;
GO
-- Thêm mới: Bổ sung [ViolationType].[UpdateBy] để khớp với DTO khi thêm, đọc hoặc cập nhật dữ liệu.
IF COL_LENGTH(N'dbo.ViolationType', N'UpdateBy') IS NULL
    ALTER TABLE [dbo].[ViolationType] ADD [UpdateBy] NVARCHAR(64) NULL;
GO
-- Thêm mới: Bổ sung [RewardType].[UpdateTime] để khớp với DTO khi thêm, đọc hoặc cập nhật dữ liệu.
IF COL_LENGTH(N'dbo.RewardType', N'UpdateTime') IS NULL
    ALTER TABLE [dbo].[RewardType] ADD [UpdateTime] DATETIME2(0) NULL;
GO
-- Thêm mới: Bổ sung [RewardType].[UpdateBy] để khớp với DTO khi thêm, đọc hoặc cập nhật dữ liệu.
IF COL_LENGTH(N'dbo.RewardType', N'UpdateBy') IS NULL
    ALTER TABLE [dbo].[RewardType] ADD [UpdateBy] NVARCHAR(64) NULL;
GO
-- Thêm mới: Bổ sung [TrainingCourse].[UpdateTime] để khớp với DTO khi thêm, đọc hoặc cập nhật dữ liệu.
IF COL_LENGTH(N'dbo.TrainingCourse', N'UpdateTime') IS NULL
    ALTER TABLE [dbo].[TrainingCourse] ADD [UpdateTime] DATETIME2(0) NULL;
GO
-- Thêm mới: Bổ sung [TrainingCourse].[UpdateBy] để khớp với DTO khi thêm, đọc hoặc cập nhật dữ liệu.
IF COL_LENGTH(N'dbo.TrainingCourse', N'UpdateBy') IS NULL
    ALTER TABLE [dbo].[TrainingCourse] ADD [UpdateBy] NVARCHAR(64) NULL;
GO
-- Thêm mới: Bổ sung [TrainingEnrollment].[UpdateTime] để khớp với DTO khi thêm, đọc hoặc cập nhật dữ liệu.
IF COL_LENGTH(N'dbo.TrainingEnrollment', N'UpdateTime') IS NULL
    ALTER TABLE [dbo].[TrainingEnrollment] ADD [UpdateTime] DATETIME2(0) NULL;
GO
-- Thêm mới: Bổ sung [TrainingEnrollment].[UpdateBy] để khớp với DTO khi thêm, đọc hoặc cập nhật dữ liệu.
IF COL_LENGTH(N'dbo.TrainingEnrollment', N'UpdateBy') IS NULL
    ALTER TABLE [dbo].[TrainingEnrollment] ADD [UpdateBy] NVARCHAR(64) NULL;
GO
-- Thêm mới: Bổ sung [JobPosting].[UpdateTime] để khớp với DTO khi thêm, đọc hoặc cập nhật dữ liệu.
IF COL_LENGTH(N'dbo.JobPosting', N'UpdateTime') IS NULL
    ALTER TABLE [dbo].[JobPosting] ADD [UpdateTime] DATETIME2(0) NULL;
GO
-- Thêm mới: Bổ sung [JobPosting].[UpdateBy] để khớp với DTO khi thêm, đọc hoặc cập nhật dữ liệu.
IF COL_LENGTH(N'dbo.JobPosting', N'UpdateBy') IS NULL
    ALTER TABLE [dbo].[JobPosting] ADD [UpdateBy] NVARCHAR(64) NULL;
GO
-- Thêm mới: Bổ sung [CandidateApplication].[UpdateTime] để khớp với DTO khi thêm, đọc hoặc cập nhật dữ liệu.
IF COL_LENGTH(N'dbo.CandidateApplication', N'UpdateTime') IS NULL
    ALTER TABLE [dbo].[CandidateApplication] ADD [UpdateTime] DATETIME2(0) NULL;
GO
-- Thêm mới: Bổ sung [CandidateApplication].[UpdateBy] để khớp với DTO khi thêm, đọc hoặc cập nhật dữ liệu.
IF COL_LENGTH(N'dbo.CandidateApplication', N'UpdateBy') IS NULL
    ALTER TABLE [dbo].[CandidateApplication] ADD [UpdateBy] NVARCHAR(64) NULL;
GO
-- Thêm mới: Bổ sung [PerformanceReviewCycle].[UpdateTime] để khớp với DTO khi thêm, đọc hoặc cập nhật dữ liệu.
IF COL_LENGTH(N'dbo.PerformanceReviewCycle', N'UpdateTime') IS NULL
    ALTER TABLE [dbo].[PerformanceReviewCycle] ADD [UpdateTime] DATETIME2(0) NULL;
GO
-- Thêm mới: Bổ sung [PerformanceReviewCycle].[UpdateBy] để khớp với DTO khi thêm, đọc hoặc cập nhật dữ liệu.
IF COL_LENGTH(N'dbo.PerformanceReviewCycle', N'UpdateBy') IS NULL
    ALTER TABLE [dbo].[PerformanceReviewCycle] ADD [UpdateBy] NVARCHAR(64) NULL;
GO
-- Thêm mới: Bổ sung [PerformanceReview].[UpdateTime] để khớp với DTO khi thêm, đọc hoặc cập nhật dữ liệu.
IF COL_LENGTH(N'dbo.PerformanceReview', N'UpdateTime') IS NULL
    ALTER TABLE [dbo].[PerformanceReview] ADD [UpdateTime] DATETIME2(0) NULL;
GO
-- Thêm mới: Bổ sung [PerformanceReview].[UpdateBy] để khớp với DTO khi thêm, đọc hoặc cập nhật dữ liệu.
IF COL_LENGTH(N'dbo.PerformanceReview', N'UpdateBy') IS NULL
    ALTER TABLE [dbo].[PerformanceReview] ADD [UpdateBy] NVARCHAR(64) NULL;
GO
-- Thêm mới: Bổ sung [InternalAnnouncement].[UpdateTime] để khớp với DTO khi thêm, đọc hoặc cập nhật dữ liệu.
IF COL_LENGTH(N'dbo.InternalAnnouncement', N'UpdateTime') IS NULL
    ALTER TABLE [dbo].[InternalAnnouncement] ADD [UpdateTime] DATETIME2(0) NULL;
GO
-- Thêm mới: Bổ sung [InternalAnnouncement].[UpdateBy] để khớp với DTO khi thêm, đọc hoặc cập nhật dữ liệu.
IF COL_LENGTH(N'dbo.InternalAnnouncement', N'UpdateBy') IS NULL
    ALTER TABLE [dbo].[InternalAnnouncement] ADD [UpdateBy] NVARCHAR(64) NULL;
GO
-- Thêm mới: Bổ sung [EmployeeShiftSchedule].[IsDeleted] để khớp với DTO khi thêm, đọc hoặc cập nhật dữ liệu.
IF COL_LENGTH(N'dbo.EmployeeShiftSchedule', N'IsDeleted') IS NULL
    ALTER TABLE [dbo].[EmployeeShiftSchedule] ADD [IsDeleted] BIT NOT NULL CONSTRAINT [DF_EmployeeShiftSchedule_IsDeleted] DEFAULT (0) WITH VALUES;
GO
-- Thêm mới: Bổ sung [AttendanceLog].[IsDeleted] để khớp với DTO khi thêm, đọc hoặc cập nhật dữ liệu.
IF COL_LENGTH(N'dbo.AttendanceLog', N'IsDeleted') IS NULL
    ALTER TABLE [dbo].[AttendanceLog] ADD [IsDeleted] BIT NOT NULL CONSTRAINT [DF_AttendanceLog_IsDeleted] DEFAULT (0) WITH VALUES;
GO
-- Thêm mới: Bổ sung [LeaveRequest].[IsDeleted] để khớp với DTO khi thêm, đọc hoặc cập nhật dữ liệu.
IF COL_LENGTH(N'dbo.LeaveRequest', N'IsDeleted') IS NULL
    ALTER TABLE [dbo].[LeaveRequest] ADD [IsDeleted] BIT NOT NULL CONSTRAINT [DF_LeaveRequest_IsDeleted] DEFAULT (0) WITH VALUES;
GO
-- Thêm mới: Bổ sung [OvertimeRequest].[IsDeleted] để khớp với DTO khi thêm, đọc hoặc cập nhật dữ liệu.
IF COL_LENGTH(N'dbo.OvertimeRequest', N'IsDeleted') IS NULL
    ALTER TABLE [dbo].[OvertimeRequest] ADD [IsDeleted] BIT NOT NULL CONSTRAINT [DF_OvertimeRequest_IsDeleted] DEFAULT (0) WITH VALUES;
GO
-- Thêm mới: Bổ sung [ChatParticipant].[ParticipantId] để khớp với DTO khi thêm, đọc hoặc cập nhật dữ liệu.
IF COL_LENGTH(N'dbo.ChatParticipant', N'ParticipantId') IS NULL
    ALTER TABLE [dbo].[ChatParticipant] ADD [ParticipantId] BIGINT IDENTITY(1,1) NOT NULL;
GO
-- Thêm mới: Tạo bảng khách hàng CRM mà API CRM đang sử dụng, tách dữ liệu theo công ty.
IF OBJECT_ID(N'[dbo].[CrmCustomer]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[CrmCustomer] (
        [Id]           VARCHAR(50)    NOT NULL,
        [CompanyId]    VARCHAR(50)    NOT NULL CONSTRAINT [DF_CrmCustomer_CompanyId] DEFAULT ('CMP_A'),
        [CustomerCode] NVARCHAR(50)   NOT NULL,
        [FullName]     NVARCHAR(150)  NOT NULL,
        [Phone]        NVARCHAR(30)   NULL,
        [Email]        NVARCHAR(254)  NULL,
        [Status]       VARCHAR(30)    NOT NULL CONSTRAINT [DF_CrmCustomer_Status] DEFAULT ('Active'),
        [CreateTime]   DATETIME2(0)   NOT NULL CONSTRAINT [DF_CrmCustomer_CreateTime] DEFAULT (SYSDATETIME()),
        [UpdateTime]   DATETIME2(0)   NULL,
        [UpdateBy]     NVARCHAR(64)   NULL,
        [IsDeleted]    BIT            NOT NULL CONSTRAINT [DF_CrmCustomer_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_CrmCustomer] PRIMARY KEY ([Id])
    );
END
GO
-- Thêm mới: Cấp quyền quản trị và quyền truy cập CRM cho nhóm quản lý nhân sự.
GRANT SELECT, INSERT, UPDATE, DELETE ON [dbo].[CrmCustomer] TO [db_hrm_sysadmin], [db_hrm_hr_manager];
GO

CREATE OR ALTER VIEW [dbo].[vw_EmployeeViolationDetail] AS
SELECT
    v.[Id], v.[CompanyId], v.[IdEmployee], e.[DisplayName] AS [EmployeeName],
    v.[IdViolationType], vt.[Code] AS [ViolationCode], vt.[DisplayName] AS [ViolationTypeName],
    vt.[SeverityLevel], v.[ViolationDate], v.[Description], v.[EvidenceUrl],
    v.[PenaltyAmount], v.[KpiPenaltyPoints], v.[ApprovalStatus], v.[ApprovedBy], v.[ApprovedAt],
    v.[IsDeleted], v.[CreateTime],
    v.[UpdateTime], -- Thêm mới: Trả thêm cột UpdateTime theo ánh xạ DTO.
    v.[UpdateBy] -- Thêm mới: Trả thêm cột UpdateBy theo ánh xạ DTO.
FROM [dbo].[EmployeeViolation] v
INNER JOIN [dbo].[EmployeeInformation] e ON e.[Id] = v.[IdEmployee]
INNER JOIN [dbo].[ViolationType] vt ON vt.[Id] = v.[IdViolationType];
GO

CREATE OR ALTER VIEW [dbo].[vw_EmployeeRewardDetail] AS
SELECT
    r.[Id], r.[CompanyId], r.[IdEmployee], e.[DisplayName] AS [EmployeeName],
    r.[IdRewardType], rt.[Code] AS [RewardCode], rt.[DisplayName] AS [RewardTypeName],
    r.[RewardDate], r.[Reason], r.[BonusAmount], r.[KpiBonusPoints],
    r.[ApprovalStatus], r.[ApprovedBy], r.[ApprovedAt], r.[IsDeleted], r.[CreateTime],
    r.[UpdateTime], -- Thêm mới: Trả thêm cột UpdateTime theo ánh xạ DTO.
    r.[UpdateBy] -- Thêm mới: Trả thêm cột UpdateBy theo ánh xạ DTO.
FROM [dbo].[EmployeeReward] r
INNER JOIN [dbo].[EmployeeInformation] e ON e.[Id] = r.[IdEmployee]
INNER JOIN [dbo].[RewardType] rt ON rt.[Id] = r.[IdRewardType];
GO

CREATE OR ALTER VIEW [dbo].[vw_EmploymentContractDetail] AS
SELECT
    c.[Id], c.[CompanyId], c.[IdEmployee], e.[DisplayName] AS [EmployeeName],
    c.[ContractNumber], c.[ContractType], c.[StartDate], c.[EndDate],
    c.[BaseSalary], c.[InsuranceSalary], c.[ContractStatus], c.[SignedDate],
    c.[RenewalAlertDays], c.[Note],
    DATEDIFF(DAY, CAST(GETDATE() AS DATE), c.[EndDate]) AS [DaysUntilExpiry],
    c.[IsDeleted], c.[CreateTime],
    c.[UpdateTime], -- Thêm mới: Trả thêm cột UpdateTime theo ánh xạ DTO.
    c.[UpdateBy] -- Thêm mới: Trả thêm cột UpdateBy theo ánh xạ DTO.
FROM [dbo].[EmploymentContract] c
INNER JOIN [dbo].[EmployeeInformation] e ON e.[Id] = c.[IdEmployee];
GO

CREATE OR ALTER VIEW [dbo].[vw_EmployeeAssetDetail] AS
SELECT
    a.[Id], a.[CompanyId], a.[IdAsset], ca.[AssetCode], ca.[DisplayName] AS [AssetName], ca.[Category],
    a.[IdEmployee], e.[DisplayName] AS [EmployeeName],
    a.[AssignedDate], a.[ExpectedReturnDate], a.[ReturnedDate], a.[Status], a.[IsDeleted], a.[CreateTime],
    a.[ConditionOnAssign], -- Thêm mới: Trả thêm cột ConditionOnAssign theo ánh xạ DTO.
    a.[ConditionOnReturn], -- Thêm mới: Trả thêm cột ConditionOnReturn theo ánh xạ DTO.
    a.[UpdateTime], -- Thêm mới: Trả thêm cột UpdateTime theo ánh xạ DTO.
    a.[UpdateBy] -- Thêm mới: Trả thêm cột UpdateBy theo ánh xạ DTO.
FROM [dbo].[EmployeeAssetAssignment] a
INNER JOIN [dbo].[CompanyAsset] ca ON ca.[Id] = a.[IdAsset]
INNER JOIN [dbo].[EmployeeInformation] e ON e.[Id] = a.[IdEmployee];
GO

CREATE OR ALTER VIEW [dbo].[vw_TrainingEnrollmentDetail] AS
SELECT
    te.[Id], te.[CompanyId], te.[IdCourse], tc.[CourseCode], tc.[DisplayName] AS [CourseName],
    te.[IdEmployee], e.[DisplayName] AS [EmployeeName],
    te.[EnrollmentStatus], te.[Score], te.[CertificateIssued], te.[CompletedAt], te.[IsDeleted], te.[CreateTime],
    te.[UpdateTime], -- Thêm mới: Trả thêm cột UpdateTime theo ánh xạ DTO.
    te.[UpdateBy] -- Thêm mới: Trả thêm cột UpdateBy theo ánh xạ DTO.
FROM [dbo].[TrainingEnrollment] te
INNER JOIN [dbo].[TrainingCourse] tc ON tc.[Id] = te.[IdCourse]
INNER JOIN [dbo].[EmployeeInformation] e ON e.[Id] = te.[IdEmployee];
GO

CREATE OR ALTER VIEW [dbo].[vw_RecruitmentDetail] AS
SELECT
    ca.[Id], ca.[CompanyId], ca.[IdJobPosting], jp.[Title] AS [JobTitle],
    ca.[FullName], ca.[Email], ca.[Phone], ca.[Stage], ca.[InterviewScore], ca.[Note],
    ca.[IsDeleted], ca.[CreateTime],
    ca.[UpdateTime], -- Thêm mới: Trả thêm cột UpdateTime theo ánh xạ DTO.
    ca.[UpdateBy] -- Thêm mới: Trả thêm cột UpdateBy theo ánh xạ DTO.
FROM [dbo].[CandidateApplication] ca
INNER JOIN [dbo].[JobPosting] jp ON jp.[Id] = ca.[IdJobPosting];
GO

CREATE OR ALTER VIEW [dbo].[vw_PerformanceReviewDetail] AS
SELECT
    pr.[Id], pr.[CompanyId], pr.[IdCycle], rc.[CycleName],
    pr.[IdEmployee], e.[DisplayName] AS [EmployeeName],
    pr.[ReviewerId], rv.[DisplayName] AS [ReviewerName],
    pr.[SelfScore], pr.[ManagerScore], pr.[FinalScore], pr.[Summary], pr.[Status],
    pr.[IsDeleted], pr.[CreateTime],
    pr.[UpdateTime], -- Thêm mới: Trả thêm cột UpdateTime theo ánh xạ DTO.
    pr.[UpdateBy] -- Thêm mới: Trả thêm cột UpdateBy theo ánh xạ DTO.
FROM [dbo].[PerformanceReview] pr
INNER JOIN [dbo].[PerformanceReviewCycle] rc ON rc.[Id] = pr.[IdCycle]
INNER JOIN [dbo].[EmployeeInformation] e ON e.[Id] = pr.[IdEmployee]
LEFT JOIN [dbo].[EmployeeInformation] rv ON rv.[Id] = pr.[ReviewerId];
GO

-- 11. Cấp quyền SELECT trên các View mở rộng cho các vai trò SQL Server
-- Thêm mới: chỉ cấp hoặc từ chối quyền khi đối tượng tồn tại, tránh lỗi dây chuyền.
IF OBJECT_ID(N'[dbo].[vw_EmployeeViolationDetail]') IS NOT NULL GRANT SELECT ON OBJECT::[dbo].[vw_EmployeeViolationDetail]  TO [db_hrm_hr_manager], [db_hrm_dept_manager], [db_hrm_payroll_officer], [db_hrm_auditor];
IF OBJECT_ID(N'[dbo].[vw_EmployeeRewardDetail]') IS NOT NULL GRANT SELECT ON OBJECT::[dbo].[vw_EmployeeRewardDetail]     TO [db_hrm_hr_manager], [db_hrm_dept_manager], [db_hrm_payroll_officer], [db_hrm_auditor];
IF OBJECT_ID(N'[dbo].[vw_EmploymentContractDetail]') IS NOT NULL GRANT SELECT ON OBJECT::[dbo].[vw_EmploymentContractDetail] TO [db_hrm_hr_manager], [db_hrm_payroll_officer], [db_hrm_auditor];
IF OBJECT_ID(N'[dbo].[vw_EmployeeAssetDetail]') IS NOT NULL GRANT SELECT ON OBJECT::[dbo].[vw_EmployeeAssetDetail]      TO [db_hrm_hr_manager], [db_hrm_dept_manager], [db_hrm_auditor];
IF OBJECT_ID(N'[dbo].[vw_TrainingEnrollmentDetail]') IS NOT NULL GRANT SELECT ON OBJECT::[dbo].[vw_TrainingEnrollmentDetail] TO [db_hrm_hr_manager], [db_hrm_dept_manager], [db_hrm_auditor];
IF OBJECT_ID(N'[dbo].[vw_RecruitmentDetail]') IS NOT NULL GRANT SELECT ON OBJECT::[dbo].[vw_RecruitmentDetail]        TO [db_hrm_hr_manager], [db_hrm_dept_manager], [db_hrm_auditor];
IF OBJECT_ID(N'[dbo].[vw_PerformanceReviewDetail]') IS NOT NULL GRANT SELECT ON OBJECT::[dbo].[vw_PerformanceReviewDetail]  TO [db_hrm_hr_manager], [db_hrm_dept_manager], [db_hrm_auditor];
IF OBJECT_ID(N'[dbo].[InternalAnnouncement]') IS NOT NULL GRANT SELECT ON OBJECT::[dbo].[InternalAnnouncement]        TO [db_hrm_hr_manager], [db_hrm_dept_manager], [db_hrm_team_lead], [db_hrm_employee], [db_hrm_auditor];
IF OBJECT_ID(N'[dbo].[HrmAuditLog]') IS NOT NULL GRANT SELECT ON OBJECT::[dbo].[HrmAuditLog]                 TO [db_hrm_auditor], [db_hrm_hr_manager];
GO


-- ============================================================================
-- 12. CẬP NHẬT SP TÍNH KPI & LƯƠNG VN TÍCH HỢP VI PHẠM VÀ KHEN THƯỞNG ĐÃ DUYỆT
-- Thêm mới: Tự động cộng điểm/tiền khen thưởng (EmployeeReward) và trừ điểm/tiền phạt vi phạm (EmployeeViolation)
-- đã được phê duyệt (ApprovalStatus = 'Approved') trong khoảng thời gian của kỳ lương @PeriodId.
-- ============================================================================
CREATE OR ALTER PROCEDURE [dbo].[sp_CalculateEmployeeKpiFromTasks]
    @PeriodId     VARCHAR(10),
    @IdEmployee   VARCHAR(12) = NULL,
    @CalculatedBy VARCHAR(12) = NULL,
    -- Thêm mới: Danh sách CompanyId (phân tách bằng dấu phẩy) được phép tính KPI; NULL giữ hành vi cũ cho lời gọi nội bộ.
    @CompanyIds   VARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @FromDate DATE, @ToDate DATE;
    SELECT @FromDate = [FromDate], @ToDate = [ToDate]
    FROM [dbo].[PayrollPeriod]
    WHERE [PeriodId] = @PeriodId;

    IF @FromDate IS NULL
    BEGIN
        RAISERROR(N'Không tìm thấy kỳ lương [%s] trong bảng PayrollPeriod.', 16, 1, @PeriodId);
        RETURN;
    END

    ;WITH TaskAgg AS (
        SELECT
            e.[Id] AS [IdEmployee],
            e.[CompanyId], -- Thêm mới: Mang CompanyId của nhân viên để ghi vào EmployeeKpiSummary.
            COUNT(t.[TaskId]) AS [TotalTasks],
            SUM(CASE WHEN t.[Status] = 'Completed' THEN 1 ELSE 0 END) AS [CompletedTasks],
            SUM(CASE WHEN t.[Status] = 'Completed' AND (t.[DueDate] IS NULL OR t.[CompletedAt] <= t.[DueDate]) THEN 1 ELSE 0 END) AS [OnTimeTasks],
            ISNULL(SUM(CASE WHEN t.[Status] = 'Completed' AND t.[Score10] IS NOT NULL THEN t.[Weight] ELSE 0 END), 0) AS [TotalWeight],
            CASE
                WHEN ISNULL(SUM(CASE WHEN t.[Status] = 'Completed' AND t.[Score10] IS NOT NULL THEN t.[Weight] ELSE 0 END), 0) > 0
                THEN CAST(ROUND(
                    SUM(CASE WHEN t.[Status] = 'Completed' AND t.[Score10] IS NOT NULL THEN t.[Score10] * t.[Weight] ELSE 0 END)
                    / SUM(CASE WHEN t.[Status] = 'Completed' AND t.[Score10] IS NOT NULL THEN t.[Weight] ELSE 0 END)
                , 2) AS DECIMAL(4, 2))
                ELSE CAST(0.00 AS DECIMAL(4, 2))
            END AS [BaseKpiScore10],
            ISNULL(rw.[RewardKpiPts], 0) AS [RewardKpiPts],
            ISNULL(vl.[ViolationKpiPts], 0) AS [ViolationKpiPts],
            ISNULL(c.[KpiBonusBase], 0) AS [KpiBonusBase]
        FROM [dbo].[EmployeeInformation] e
        LEFT JOIN [dbo].[TodoTask] t
            ON t.[AssignedToEmployeeId] = e.[Id]
           AND t.[IsDeleted] = 0
           AND (
                (t.[CompletedAt] IS NOT NULL AND CAST(t.[CompletedAt] AS DATE) BETWEEN @FromDate AND @ToDate)
                OR (t.[DueDate] IS NOT NULL AND CAST(t.[DueDate] AS DATE) BETWEEN @FromDate AND @ToDate)
           )
        OUTER APPLY (
            SELECT SUM(r.[KpiBonusPoints]) AS [RewardKpiPts]
            FROM [dbo].[EmployeeReward] r
            WHERE r.[IdEmployee] = e.[Id] AND r.[IsDeleted] = 0 AND r.[ApprovalStatus] = 'Approved'
              AND r.[RewardDate] BETWEEN @FromDate AND @ToDate
        ) rw
        OUTER APPLY (
            SELECT SUM(v.[KpiPenaltyPoints]) AS [ViolationKpiPts]
            FROM [dbo].[EmployeeViolation] v
            WHERE v.[IdEmployee] = e.[Id] AND v.[IsDeleted] = 0 AND v.[ApprovalStatus] = 'Approved'
              AND v.[ViolationDate] BETWEEN @FromDate AND @ToDate
        ) vl
        OUTER APPLY (
            SELECT TOP 1 ec.[KpiBonusBase]
            FROM [dbo].[EmployeeContract] ec
            WHERE ec.[IdEmployee] = e.[Id]
              AND ec.[IsActive] = 1
              AND ec.[EffectiveFrom] <= @ToDate
              AND (ec.[EffectiveTo] IS NULL OR ec.[EffectiveTo] >= @FromDate)
            ORDER BY ec.[EffectiveFrom] DESC
        ) c
        WHERE e.[IsDeleted] = 0
          AND e.[EmploymentStatus] IN ('Probation', 'Active')
          AND (@IdEmployee IS NULL OR e.[Id] = @IdEmployee)
          -- Thêm mới: Chỉ tính KPI cho nhân viên thuộc phạm vi công ty được truyền vào.
          AND (@CompanyIds IS NULL OR e.[CompanyId] IN (SELECT LTRIM(RTRIM([value])) FROM STRING_SPLIT(@CompanyIds, ',')))
        GROUP BY e.[Id], e.[CompanyId], c.[KpiBonusBase], rw.[RewardKpiPts], vl.[ViolationKpiPts]
    ),
    Adjusted AS (
        SELECT
            ta.*,
            CAST(
                CASE
                    WHEN (ta.[BaseKpiScore10] + ta.[RewardKpiPts] - ta.[ViolationKpiPts]) > 10.00 THEN 10.00
                    WHEN (ta.[BaseKpiScore10] + ta.[RewardKpiPts] - ta.[ViolationKpiPts]) < 0.00  THEN 0.00
                    ELSE (ta.[BaseKpiScore10] + ta.[RewardKpiPts] - ta.[ViolationKpiPts])
                END
            AS DECIMAL(4, 2)) AS [KpiScore10]
        FROM TaskAgg ta
    ),
    Scored AS (
        SELECT
            ad.*,
            CASE
                WHEN ad.[KpiScore10] >= 9.00 THEN 'A+'
                WHEN ad.[KpiScore10] >= 8.00 THEN 'A'
                WHEN ad.[KpiScore10] >= 6.50 THEN 'B'
                WHEN ad.[KpiScore10] >= 5.00 THEN 'C'
                ELSE 'D'
            END AS [KpiGrade],
            CASE
                WHEN ad.[KpiScore10] >= 9.00 THEN CAST(1.2000 AS DECIMAL(5, 4))
                WHEN ad.[KpiScore10] >= 8.00 THEN CAST(1.0000 AS DECIMAL(5, 4))
                WHEN ad.[KpiScore10] >= 6.50 THEN CAST(0.8000 AS DECIMAL(5, 4))
                WHEN ad.[KpiScore10] >= 5.00 THEN CAST(0.5000 AS DECIMAL(5, 4))
                ELSE CAST(0.0000 AS DECIMAL(5, 4))
            END AS [KpiBonusRate]
        FROM Adjusted ad
    )
    MERGE [dbo].[EmployeeKpiSummary] AS tgt
    USING Scored AS src
    ON tgt.[PeriodId] = @PeriodId AND tgt.[IdEmployee] = src.[IdEmployee]
    WHEN MATCHED THEN
        UPDATE SET
            tgt.[TotalTasks]     = src.[TotalTasks],
            tgt.[CompletedTasks] = src.[CompletedTasks],
            tgt.[OnTimeTasks]    = src.[OnTimeTasks],
            tgt.[TotalWeight]    = src.[TotalWeight],
            tgt.[KpiScore10]     = src.[KpiScore10],
            tgt.[KpiGrade]       = src.[KpiGrade],
            tgt.[KpiBonusRate]   = src.[KpiBonusRate],
            tgt.[KpiBonusAmount] = ROUND(src.[KpiBonusBase] * src.[KpiBonusRate], 0),
            tgt.[CalculatedAt]   = GETDATE(),
            tgt.[CalculatedBy]   = @CalculatedBy
            ,tgt.[CompanyId]     = src.[CompanyId] -- Thêm mới: Đồng bộ CompanyId của KPI theo công ty của nhân viên.
    WHEN NOT MATCHED BY TARGET THEN
        INSERT ([PeriodId], [IdEmployee], [TotalTasks], [CompletedTasks], [OnTimeTasks], [TotalWeight],
                [KpiScore10], [KpiGrade], [KpiBonusRate], [KpiBonusAmount], [CalculatedBy], [CompanyId]) -- Sửa: Ghi CompanyId theo nhân viên thay vì để mặc định 'CMP_A'.
        VALUES (@PeriodId, src.[IdEmployee], src.[TotalTasks], src.[CompletedTasks], src.[OnTimeTasks], src.[TotalWeight],
                src.[KpiScore10], src.[KpiGrade], src.[KpiBonusRate], ROUND(src.[KpiBonusBase] * src.[KpiBonusRate], 0), @CalculatedBy, src.[CompanyId]);

    SELECT * FROM [dbo].[EmployeeKpiSummary]
    WHERE [PeriodId] = @PeriodId
      AND (@IdEmployee IS NULL OR [IdEmployee] = @IdEmployee);
END
GO

CREATE OR ALTER PROCEDURE [dbo].[sp_CalculateVnPayroll]
    @PeriodId     VARCHAR(10),
    @IdEmployee   VARCHAR(12) = NULL,
    @CalculatedBy VARCHAR(12) = NULL,
    -- Thêm mới: Danh sách CompanyId (phân tách bằng dấu phẩy) được phép tính lương; NULL giữ hành vi cũ cho lời gọi nội bộ.
    @CompanyIds   VARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @FromDate DATE, @ToDate DATE, @StdDays DECIMAL(4, 2);
    SELECT @FromDate = [FromDate], @ToDate = [ToDate], @StdDays = [StandardWorkDays]
    FROM [dbo].[PayrollPeriod]
    WHERE [PeriodId] = @PeriodId;

    IF @FromDate IS NULL
    BEGIN
        RAISERROR(N'Không tìm thấy kỳ lương [%s] trong bảng PayrollPeriod.', 16, 1, @PeriodId);
        RETURN;
    END

    DECLARE @ConfigId INT, @BaseRef DECIMAL(18,2), @CapFactor INT, @Reg1Min DECIMAL(18,2),
            @PersonalDed DECIMAL(18,2), @DependentDed DECIMAL(18,2),
            @EmpSI DECIMAL(5,4), @EmpHI DECIMAL(5,4), @EmpUI DECIMAL(5,4),
            @ErSI  DECIMAL(5,4), @ErHI  DECIMAL(5,4), @ErUI  DECIMAL(5,4),
            @OtWk DECIMAL(4,2), @OtWe DECIMAL(4,2), @OtHo DECIMAL(4,2), @NightExtra DECIMAL(4,2), @StdHours DECIMAL(4,2);

    SELECT TOP 1
        @ConfigId     = [ConfigId],
        @BaseRef      = [BaseReferenceSalary],
        @CapFactor    = [SocialHealthCapFactor],
        @Reg1Min      = [Region1MinWage],
        @PersonalDed  = [PersonalDeduction],
        @DependentDed = [DependentDeduction],
        @EmpSI        = [EmpSocialInsRate],
        @EmpHI        = [EmpHealthInsRate],
        @EmpUI        = [EmpUnempInsRate],
        @ErSI         = [ErSocialInsRate],
        @ErHI         = [ErHealthInsRate],
        @ErUI         = [ErUnempInsRate],
        @OtWk         = [OtWeekdayMultiplier],
        @OtWe         = [OtWeekendMultiplier],
        @OtHo         = [OtHolidayMultiplier],
        @NightExtra   = [NightShiftExtraRate],
        @StdHours     = [StandardHoursPerDay]
    FROM [dbo].[VnPayrollConfig]
    WHERE [IsActive] = 1
      AND [EffectiveFrom] <= @ToDate
      AND ([EffectiveTo] IS NULL OR [EffectiveTo] >= @FromDate)
    ORDER BY [EffectiveFrom] DESC;

    IF @ConfigId IS NULL
    BEGIN
        RAISERROR(N'Chưa có cấu hình VnPayrollConfig hiệu lực cho kỳ [%s].', 16, 1, @PeriodId);
        RETURN;
    END

    DECLARE @SiHiCap DECIMAL(18, 2) = @BaseRef * @CapFactor;
    DECLARE @UiCap   DECIMAL(18, 2) = @Reg1Min * @CapFactor;

    ;WITH EmpBase AS (
        SELECT
            e.[Id] AS [IdEmployee],
            e.[CompanyId], -- Thêm mới: Mang CompanyId của nhân viên để ghi vào Pay.
            e.[DependentCount],
            ISNULL(c.[BaseSalary], 0) AS [BaseSalary],
            ISNULL(c.[InsuranceSalary], 0) AS [ContractInsSalary],
            ISNULL(ts.[TotalWorkDay], ISNULL(al.[SumWorkDay], @StdDays)) AS [TotalWorkDay],
            ISNULL(ts.[OvertimeWeekdayHours], ISNULL(al.[OtWkHours], 0)) AS [OtWkHours],
            ISNULL(ts.[OvertimeWeekendHours], ISNULL(al.[OtWeHours], 0)) AS [OtWeHours],
            ISNULL(ts.[OvertimeHolidayHours], ISNULL(al.[OtHoHours], 0)) AS [OtHoHours],
            ISNULL(ts.[NightShiftHours],      ISNULL(al.[NightHours], 0)) AS [NightHours],
            ISNULL(aw.[TaxableAllow], 0)    AS [TaxableAllow],
            ISNULL(aw.[NonTaxableAllow], 0) AS [NonTaxableAllow],
            ISNULL(kpi.[KpiBonusAmount], 0) AS [KpiBonus],
            ISNULL(rw.[RewardBonus], 0)     AS [RewardBonus],
            ISNULL(vl.[ViolationPenalty], 0) AS [ViolationPenalty]
        FROM [dbo].[EmployeeInformation] e
        OUTER APPLY (
            SELECT TOP 1 ec.[BaseSalary], ec.[InsuranceSalary]
            FROM [dbo].[EmployeeContract] ec
            WHERE ec.[IdEmployee] = e.[Id] AND ec.[IsActive] = 1
              AND ec.[EffectiveFrom] <= @ToDate AND (ec.[EffectiveTo] IS NULL OR ec.[EffectiveTo] >= @FromDate)
            ORDER BY ec.[EffectiveFrom] DESC
        ) c
        OUTER APPLY (
            SELECT TOP 1 t.[TotalWorkDay], t.[OvertimeWeekdayHours], t.[OvertimeWeekendHours], t.[OvertimeHolidayHours], t.[NightShiftHours]
            FROM [dbo].[Timesheet] t
            WHERE t.[IdEmployee] = e.[Id] AND ISNULL(t.[IsDeleted], 0) = 0 AND t.[Date] BETWEEN @FromDate AND @ToDate
            ORDER BY t.[Date] DESC
        ) ts
        OUTER APPLY (
            SELECT
                SUM(a.[WorkDayEarned]) AS [SumWorkDay],
                SUM(CASE WHEN a.[OvertimeType] = 'Weekday' THEN a.[OvertimeHours] ELSE 0 END) AS [OtWkHours],
                SUM(CASE WHEN a.[OvertimeType] = 'Weekend' THEN a.[OvertimeHours] ELSE 0 END) AS [OtWeHours],
                SUM(CASE WHEN a.[OvertimeType] = 'Holiday' THEN a.[OvertimeHours] ELSE 0 END) AS [OtHoHours],
                SUM(a.[NightHours]) AS [NightHours]
            FROM [dbo].[AttendanceLog] a
            WHERE a.[IdEmployee] = e.[Id] AND a.[WorkDate] BETWEEN @FromDate AND @ToDate
        ) al
        OUTER APPLY (
            SELECT
                SUM(CASE WHEN ea.[IsTaxable] = 1 THEN ea.[Amount] ELSE 0 END) AS [TaxableAllow],
                SUM(CASE WHEN ea.[IsTaxable] = 0 THEN ea.[Amount] ELSE 0 END) AS [NonTaxableAllow]
            FROM [dbo].[EmployeeAllowance] ea
            WHERE ea.[IdEmployee] = e.[Id] AND ea.[IsDeleted] = 0
              AND ea.[EffectiveFrom] <= @ToDate AND (ea.[EffectiveTo] IS NULL OR ea.[EffectiveTo] >= @FromDate)
        ) aw
        OUTER APPLY (
            SELECT SUM(r.[BonusAmount]) AS [RewardBonus]
            FROM [dbo].[EmployeeReward] r
            WHERE r.[IdEmployee] = e.[Id] AND r.[IsDeleted] = 0 AND r.[ApprovalStatus] = 'Approved'
              AND r.[RewardDate] BETWEEN @FromDate AND @ToDate
        ) rw
        OUTER APPLY (
            SELECT SUM(v.[PenaltyAmount]) AS [ViolationPenalty]
            FROM [dbo].[EmployeeViolation] v
            WHERE v.[IdEmployee] = e.[Id] AND v.[IsDeleted] = 0 AND v.[ApprovalStatus] = 'Approved'
              AND v.[ViolationDate] BETWEEN @FromDate AND @ToDate
        ) vl
        LEFT JOIN [dbo].[EmployeeKpiSummary] kpi
            ON kpi.[PeriodId] = @PeriodId AND kpi.[IdEmployee] = e.[Id]
        WHERE e.[IsDeleted] = 0
          AND e.[EmploymentStatus] IN ('Probation', 'Active')
          AND (@IdEmployee IS NULL OR e.[Id] = @IdEmployee)
          -- Thêm mới: Chỉ tính lương cho nhân viên thuộc phạm vi công ty được truyền vào.
          AND (@CompanyIds IS NULL OR e.[CompanyId] IN (SELECT LTRIM(RTRIM([value])) FROM STRING_SPLIT(@CompanyIds, ',')))
    ),
    Calc1 AS (
        SELECT
            eb.*,
            CASE WHEN @StdDays > 0 THEN ROUND(eb.[BaseSalary] * eb.[TotalWorkDay] / @StdDays, 0) ELSE 0 END AS [ActualBasePay],
            CASE WHEN @StdDays > 0 AND @StdHours > 0
                 THEN ROUND((eb.[BaseSalary] / (@StdDays * @StdHours)) * (
                        eb.[OtWkHours] * @OtWk + eb.[OtWeHours] * @OtWe + eb.[OtHoHours] * @OtHo + eb.[NightHours] * @NightExtra
                      ), 0)
                 ELSE 0 END AS [OvertimePay],
            CASE WHEN eb.[ContractInsSalary] > @SiHiCap THEN @SiHiCap ELSE eb.[ContractInsSalary] END AS [SiHiBase],
            CASE WHEN eb.[ContractInsSalary] > @UiCap   THEN @UiCap   ELSE eb.[ContractInsSalary] END AS [UiBase]
        FROM EmpBase eb
    ),
    Calc2 AS (
        SELECT
            c1.*,
            (c1.[ActualBasePay] + c1.[OvertimePay] + c1.[TaxableAllow] + c1.[NonTaxableAllow] + c1.[KpiBonus] + c1.[RewardBonus]) AS [GrossSalary],
            ROUND(c1.[SiHiBase] * @EmpSI, 0) AS [EmpSocialIns],
            ROUND(c1.[SiHiBase] * @EmpHI, 0) AS [EmpHealthIns],
            ROUND(c1.[UiBase]   * @EmpUI, 0) AS [EmpUnempIns],
            ROUND(c1.[SiHiBase] * @ErSI,  0) AS [ErSocialIns],
            ROUND(c1.[SiHiBase] * @ErHI,  0) AS [ErHealthIns],
            ROUND(c1.[UiBase]   * @ErUI,  0) AS [ErUnempIns],
            @PersonalDed AS [PersonalDedAmt],
            (@DependentDed * c1.[DependentCount]) AS [DependentDedAmt]
        FROM Calc1 c1
    ),
    Calc3 AS (
        SELECT
            c2.*,
            CASE
                WHEN (c2.[ActualBasePay] + c2.[TaxableAllow] + c2.[KpiBonus] + c2.[RewardBonus]
                      - (c2.[EmpSocialIns] + c2.[EmpHealthIns] + c2.[EmpUnempIns])
                      - c2.[PersonalDedAmt] - c2.[DependentDedAmt]) > 0
                THEN (c2.[ActualBasePay] + c2.[TaxableAllow] + c2.[KpiBonus] + c2.[RewardBonus]
                      - (c2.[EmpSocialIns] + c2.[EmpHealthIns] + c2.[EmpUnempIns])
                      - c2.[PersonalDedAmt] - c2.[DependentDedAmt])
                ELSE CAST(0 AS DECIMAL(18, 2))
            END AS [TaxableIncome]
        FROM Calc2 c2
    ),
    CalcFinal AS (
        SELECT
            c3.*,
            ISNULL(ROUND(c3.[TaxableIncome] * tb.[TaxRate] - tb.[QuickDeduction], 0), 0) AS [PIT]
        FROM Calc3 c3
        OUTER APPLY (
            SELECT TOP 1 b.[TaxRate], b.[QuickDeduction]
            FROM [dbo].[VnPitTaxBracket] b
            WHERE b.[ConfigId] = @ConfigId
              AND c3.[TaxableIncome] > b.[FromAmount]
              AND (b.[ToAmount] IS NULL OR c3.[TaxableIncome] <= b.[ToAmount])
            ORDER BY b.[BracketNo] ASC
        ) tb
    )
    MERGE [dbo].[Pay] AS tgt
    USING (
        SELECT
            LEFT(REPLACE(@PeriodId, '-', '') + '_' + [IdEmployee], 20) AS [PayId],
            *
        FROM CalcFinal
    ) AS src
    ON tgt.[Id] = src.[PayId]
    WHEN MATCHED THEN
        UPDATE SET
            tgt.[PeriodId]                = @PeriodId,
            tgt.[BaseSalary]              = src.[BaseSalary],
            tgt.[InsuranceSalary]         = src.[SiHiBase],
            tgt.[TotalWorkDay]            = src.[TotalWorkDay],
            tgt.[ActualBasePay]           = src.[ActualBasePay],
            tgt.[OvertimePay]             = src.[OvertimePay],
            tgt.[Allowance]               = src.[TaxableAllow],
            tgt.[NonTaxableAllowance]     = src.[NonTaxableAllow],
            tgt.[Bonus]                   = src.[RewardBonus],
            tgt.[KpiBonus]                = src.[KpiBonus],
            tgt.[GrossSalary]             = src.[GrossSalary],
            tgt.[SocialInsurance]         = src.[EmpSocialIns],
            tgt.[HealthInsurance]         = src.[EmpHealthIns],
            tgt.[UnemploymentInsurance]   = src.[EmpUnempIns],
            tgt.[EmployerSocialInsurance] = src.[ErSocialIns],
            tgt.[EmployerHealthInsurance] = src.[ErHealthIns],
            tgt.[EmployerUnemploymentIns] = src.[ErUnempIns],
            tgt.[PersonalDeduction]       = src.[PersonalDedAmt],
            tgt.[DependentDeduction]      = src.[DependentDedAmt],
            tgt.[TaxableIncome]           = src.[TaxableIncome],
            tgt.[PIT]                     = src.[PIT],
            tgt.[OtherDeduction]          = src.[ViolationPenalty],
            tgt.[NetSalary]               = src.[GrossSalary] - src.[EmpSocialIns] - src.[EmpHealthIns] - src.[EmpUnempIns] - src.[PIT] - src.[ViolationPenalty],
            tgt.[PayrollStatus]           = 'Calculated',
            tgt.[Date]                    = @ToDate,
            tgt.[UpdateBy]                = @CalculatedBy
            ,tgt.[CompanyId]              = src.[CompanyId] -- Thêm mới: Đồng bộ CompanyId của bảng lương theo công ty của nhân viên.
    WHEN NOT MATCHED BY TARGET THEN
        INSERT (
            [Id], [PeriodId], [IdEmployee], [BaseSalary], [InsuranceSalary], [TotalWorkDay],
            [ActualBasePay], [OvertimePay], [Allowance], [NonTaxableAllowance], [Bonus], [KpiBonus],
            [GrossSalary], [SocialInsurance], [HealthInsurance], [UnemploymentInsurance],
            [EmployerSocialInsurance], [EmployerHealthInsurance], [EmployerUnemploymentIns],
            [PersonalDeduction], [DependentDeduction], [TaxableIncome], [PIT], [OtherDeduction],
            [NetSalary], [PayrollStatus], [Date], [UpdateBy], [IsDeleted], [CompanyId] -- Sửa: Ghi CompanyId theo nhân viên thay vì để mặc định 'CMP_A'.
        )
        VALUES (
            src.[PayId], @PeriodId, src.[IdEmployee], src.[BaseSalary], src.[SiHiBase], src.[TotalWorkDay],
            src.[ActualBasePay], src.[OvertimePay], src.[TaxableAllow], src.[NonTaxableAllow], src.[RewardBonus], src.[KpiBonus],
            src.[GrossSalary], src.[EmpSocialIns], src.[EmpHealthIns], src.[EmpUnempIns],
            src.[ErSocialIns], src.[ErHealthIns], src.[ErUnempIns],
            src.[PersonalDedAmt], src.[DependentDedAmt], src.[TaxableIncome], src.[PIT], src.[ViolationPenalty],
            src.[GrossSalary] - src.[EmpSocialIns] - src.[EmpHealthIns] - src.[EmpUnempIns] - src.[PIT] - src.[ViolationPenalty],
            'Calculated', @ToDate, @CalculatedBy, 0, src.[CompanyId]
        );

    UPDATE [dbo].[PayrollPeriod]
    SET [Status] = 'Calculated'
    WHERE [PeriodId] = @PeriodId AND [Status] = 'Draft';

    SELECT * FROM [dbo].[Pay]
    WHERE [PeriodId] = @PeriodId
      AND (@IdEmployee IS NULL OR [IdEmployee] = @IdEmployee);
END
GO

-- Mở lại thực thi nếu khối nâng cấp [EmployeeAddress] đã dừng script do bảng cũ còn dữ liệu.

/* ============================================================================
 * BỔ SUNG ĐỢT 2 (A1 - A6): BẰNG CHỨNG & KHIẾU NẠI VI PHẠM, ĐƠN TỪ CHẤM CÔNG MỞ RỘNG,
 * KHÓA KỲ CÔNG, CHẾ ĐỘ CÔNG, PHÉP NĂM, QUAN HỆ GIA ĐÌNH, NGÂN HÀNG, GIẤY TỜ HẸN NỘP, THỬ VIỆC
 * (Đa công ty qua CompanyId, hỗ trợ xóa mềm IsDeleted, idempotent 100%)
 * ============================================================================ */

-- A1.1. Bảng bằng chứng vi phạm (đính kèm ảnh/tài liệu/biên bản)
IF OBJECT_ID(N'[dbo].[EmployeeViolationEvidence]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[EmployeeViolationEvidence] (
        [Id]           INT            IDENTITY(1,1) NOT NULL,
        [CompanyId]    VARCHAR(50)    NOT NULL CONSTRAINT [DF_EmpViolEvid_Company] DEFAULT ('CMP_A'),
        [ViolationId]  INT            NOT NULL,
        [FileName]     NVARCHAR(255)  NOT NULL,
        [FileUrl]      NVARCHAR(500)  NOT NULL,
        [FileType]     VARCHAR(50)    NULL,
        [Description]  NVARCHAR(500)  NULL,
        [UploadedBy]   VARCHAR(50)    NULL,
        [CreateTime]   DATETIME2(0)   NOT NULL CONSTRAINT [DF_EmpViolEvid_CreateTime] DEFAULT (SYSDATETIME()),
        [UpdateBy]     VARCHAR(50)    NULL,
        [UpdateTime]   DATETIME2(0)   NULL,
        [IsDeleted]    BIT            NOT NULL CONSTRAINT [DF_EmpViolEvid_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_EmployeeViolationEvidence] PRIMARY KEY CLUSTERED ([Id] ASC)
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [EmployeeViolationEvidence] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'EmployeeViolationEvidence', @Columns=N'[
{"column": "Id", "type": "INT IDENTITY(1,1) NOT NULL", "nullable": 0, "mode": "identity"},
{"column": "CompanyId", "type": "VARCHAR(50)", "nullable": 0, "mode": "normal", "default": "(''CMP_A'')", "defaultName": "DF_EmpViolEvid_Company"},
{"column": "ViolationId", "type": "INT", "nullable": 0, "mode": "normal", "refTable": "EmployeeViolation", "refColumn": "Id"},
{"column": "FileName", "type": "NVARCHAR(255)", "nullable": 0, "mode": "normal"},
{"column": "FileUrl", "type": "NVARCHAR(500)", "nullable": 0, "mode": "normal"},
{"column": "FileType", "type": "VARCHAR(50)", "nullable": 1, "mode": "normal"},
{"column": "Description", "type": "NVARCHAR(500)", "nullable": 1, "mode": "normal"},
{"column": "UploadedBy", "type": "VARCHAR(50)", "nullable": 1, "mode": "normal"},
{"column": "CreateTime", "type": "DATETIME2(0)", "nullable": 0, "mode": "normal", "default": "(SYSDATETIME())", "defaultName": "DF_EmpViolEvid_CreateTime"},
{"column": "UpdateBy", "type": "VARCHAR(50)", "nullable": 1, "mode": "normal"},
{"column": "UpdateTime", "type": "DATETIME2(0)", "nullable": 1, "mode": "normal"},
{"column": "IsDeleted", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_EmpViolEvid_IsDeleted"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [EmployeeViolationEvidence].
EXEC #ContellationEnsureKey @Table=N'EmployeeViolationEvidence', @Constraint=N'PK_EmployeeViolationEvidence', @Kind=N'PRIMARY KEY', @Columns=N'["Id"]', @Definition=N'CONSTRAINT [PK_EmployeeViolationEvidence] PRIMARY KEY CLUSTERED ([Id] ASC)';
GO

-- Chỉnh sửa: tạo khóa ngoại của [EmployeeViolationEvidence] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'EmployeeViolationEvidence', @Column=N'ViolationId', @RefTable=N'EmployeeViolation', @RefColumn=N'Id', @Constraint=N'FK_EmployeeViolationEvidence_Violation';
GO

-- Chỉnh sửa: tạo index cả khi [EmployeeViolationEvidence] đã tồn tại, nếu index trước đó chưa được tạo.
EXEC #ContellationEnsureIndex @Table=N'EmployeeViolationEvidence', @Index=N'IX_EmployeeViolationEvidence_Company_Viol', @Sql=N'CREATE INDEX [IX_EmployeeViolationEvidence_Company_Viol] ON [dbo].[EmployeeViolationEvidence]([CompanyId], [ViolationId]);';
GO


-- A1.2. Bảng khiếu nại vi phạm (quy trình: Submitted -> UnderReview -> Approved/Rejected)
IF OBJECT_ID(N'[dbo].[EmployeeViolationAppeal]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[EmployeeViolationAppeal] (
        [Id]                    INT            IDENTITY(1,1) NOT NULL,
        [CompanyId]             VARCHAR(50)    NOT NULL CONSTRAINT [DF_EmpViolAppeal_Company] DEFAULT ('CMP_A'),
        [ViolationId]           INT            NOT NULL,
        [IdEmployee]            VARCHAR(12)    NOT NULL,
        [AppealReason]          NVARCHAR(1000) NOT NULL,
        [EvidenceUrl]           NVARCHAR(500)  NULL,
        [Status]                VARCHAR(20)    NOT NULL CONSTRAINT [DF_EmpViolAppeal_Status] DEFAULT ('Submitted')
                                CONSTRAINT [CK_EmpViolAppeal_Status] CHECK ([Status] IN ('Submitted', 'UnderReview', 'Approved', 'Rejected')),
        [ReviewedBy]            VARCHAR(50)    NULL,
        [ReviewedAt]            DATETIME2(0)   NULL,
        [ResolutionNote]        NVARCHAR(1000) NULL,
        [AdjustedPenaltyAmount] DECIMAL(18, 2) NULL,
        [AdjustedKpiPoints]     DECIMAL(5, 2)  NULL,
        [CreateTime]            DATETIME2(0)   NOT NULL CONSTRAINT [DF_EmpViolAppeal_CreateTime] DEFAULT (SYSDATETIME()),
        [UpdateBy]              VARCHAR(50)    NULL,
        [UpdateTime]            DATETIME2(0)   NULL,
        [IsDeleted]             BIT            NOT NULL CONSTRAINT [DF_EmpViolAppeal_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_EmployeeViolationAppeal] PRIMARY KEY CLUSTERED ([Id] ASC)
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [EmployeeViolationAppeal] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'EmployeeViolationAppeal', @Columns=N'[
{"column": "Id", "type": "INT IDENTITY(1,1) NOT NULL", "nullable": 0, "mode": "identity"},
{"column": "CompanyId", "type": "VARCHAR(50)", "nullable": 0, "mode": "normal", "default": "(''CMP_A'')", "defaultName": "DF_EmpViolAppeal_Company"},
{"column": "ViolationId", "type": "INT", "nullable": 0, "mode": "normal", "refTable": "EmployeeViolation", "refColumn": "Id"},
{"column": "IdEmployee", "type": "VARCHAR(12)", "nullable": 0, "mode": "normal", "refTable": "EmployeeInformation", "refColumn": "Id"},
{"column": "AppealReason", "type": "NVARCHAR(1000)", "nullable": 0, "mode": "normal"},
{"column": "EvidenceUrl", "type": "NVARCHAR(500)", "nullable": 1, "mode": "normal"},
{"column": "Status", "type": "VARCHAR(20)", "nullable": 0, "mode": "normal", "default": "(''Submitted'')", "defaultName": "DF_EmpViolAppeal_Status", "check": "([Status] IN (''Submitted'', ''UnderReview'', ''Approved'', ''Rejected''))", "checkName": "CK_EmpViolAppeal_Status"},
{"column": "ReviewedBy", "type": "VARCHAR(50)", "nullable": 1, "mode": "normal"},
{"column": "ReviewedAt", "type": "DATETIME2(0)", "nullable": 1, "mode": "normal"},
{"column": "ResolutionNote", "type": "NVARCHAR(1000)", "nullable": 1, "mode": "normal"},
{"column": "AdjustedPenaltyAmount", "type": "DECIMAL(18, 2)", "nullable": 1, "mode": "normal"},
{"column": "AdjustedKpiPoints", "type": "DECIMAL(5, 2)", "nullable": 1, "mode": "normal"},
{"column": "CreateTime", "type": "DATETIME2(0)", "nullable": 0, "mode": "normal", "default": "(SYSDATETIME())", "defaultName": "DF_EmpViolAppeal_CreateTime"},
{"column": "UpdateBy", "type": "VARCHAR(50)", "nullable": 1, "mode": "normal"},
{"column": "UpdateTime", "type": "DATETIME2(0)", "nullable": 1, "mode": "normal"},
{"column": "IsDeleted", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_EmpViolAppeal_IsDeleted"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [EmployeeViolationAppeal].
EXEC #ContellationEnsureKey @Table=N'EmployeeViolationAppeal', @Constraint=N'PK_EmployeeViolationAppeal', @Kind=N'PRIMARY KEY', @Columns=N'["Id"]', @Definition=N'CONSTRAINT [PK_EmployeeViolationAppeal] PRIMARY KEY CLUSTERED ([Id] ASC)';
GO

-- Chỉnh sửa: tạo khóa ngoại của [EmployeeViolationAppeal] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'EmployeeViolationAppeal', @Column=N'ViolationId', @RefTable=N'EmployeeViolation', @RefColumn=N'Id', @Constraint=N'FK_EmployeeViolationAppeal_Violation';
EXEC #ContellationEnsureForeignKey @Table=N'EmployeeViolationAppeal', @Column=N'IdEmployee', @RefTable=N'EmployeeInformation', @RefColumn=N'Id', @Constraint=N'FK_EmployeeViolationAppeal_Employee';
GO

-- Chỉnh sửa: tạo index cả khi [EmployeeViolationAppeal] đã tồn tại, nếu index trước đó chưa được tạo.
EXEC #ContellationEnsureIndex @Table=N'EmployeeViolationAppeal', @Index=N'IX_EmployeeViolationAppeal_Company_Viol', @Sql=N'CREATE INDEX [IX_EmployeeViolationAppeal_Company_Viol] ON [dbo].[EmployeeViolationAppeal]([CompanyId], [ViolationId], [Status]);';
GO


-- A3. Bảng kỳ công (mở / khóa / đóng — khi đã khóa hoặc đóng sẽ chặn ghi chấm công & đơn từ)
IF OBJECT_ID(N'[dbo].[AttendancePeriod]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[AttendancePeriod] (
        [Id]           VARCHAR(20)    NOT NULL,
        [CompanyId]    VARCHAR(50)    NOT NULL CONSTRAINT [DF_AttPeriod_Company] DEFAULT ('CMP_A'),
        [PeriodName]   NVARCHAR(100)  NOT NULL,
        [PeriodYear]   INT            NOT NULL,
        [PeriodMonth]  INT            NOT NULL CONSTRAINT [CK_AttPeriod_Month] CHECK ([PeriodMonth] BETWEEN 1 AND 12),
        [FromDate]     DATE           NOT NULL,
        [ToDate]       DATE           NOT NULL,
        [Status]       VARCHAR(20)    NOT NULL CONSTRAINT [DF_AttPeriod_Status] DEFAULT ('Open')
                       CONSTRAINT [CK_AttPeriod_Status] CHECK ([Status] IN ('Open', 'Locked', 'Closed')),
        [LockedBy]     VARCHAR(50)    NULL,
        [LockedAt]     DATETIME2(0)   NULL,
        [LockNote]     NVARCHAR(500)  NULL,
        [CreateTime]   DATETIME2(0)   NOT NULL CONSTRAINT [DF_AttPeriod_CreateTime] DEFAULT (SYSDATETIME()),
        [UpdateBy]     VARCHAR(50)    NULL,
        [UpdateTime]   DATETIME2(0)   NULL,
        [IsDeleted]    BIT            NOT NULL CONSTRAINT [DF_AttPeriod_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_AttendancePeriod] PRIMARY KEY CLUSTERED ([Id] ASC)
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [AttendancePeriod] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'AttendancePeriod', @Columns=N'[
{"column": "Id", "type": "VARCHAR(20)", "nullable": 0, "mode": "key"},
{"column": "CompanyId", "type": "VARCHAR(50)", "nullable": 0, "mode": "normal", "default": "(''CMP_A'')", "defaultName": "DF_AttPeriod_Company"},
{"column": "PeriodName", "type": "NVARCHAR(100)", "nullable": 0, "mode": "normal"},
{"column": "PeriodYear", "type": "INT", "nullable": 0, "mode": "normal"},
{"column": "PeriodMonth", "type": "INT", "nullable": 0, "mode": "normal", "check": "([PeriodMonth] BETWEEN 1 AND 12)", "checkName": "CK_AttPeriod_Month"},
{"column": "FromDate", "type": "DATE", "nullable": 0, "mode": "normal"},
{"column": "ToDate", "type": "DATE", "nullable": 0, "mode": "normal"},
{"column": "Status", "type": "VARCHAR(20)", "nullable": 0, "mode": "normal", "default": "(''Open'')", "defaultName": "DF_AttPeriod_Status", "check": "([Status] IN (''Open'', ''Locked'', ''Closed''))", "checkName": "CK_AttPeriod_Status"},
{"column": "LockedBy", "type": "VARCHAR(50)", "nullable": 1, "mode": "normal"},
{"column": "LockedAt", "type": "DATETIME2(0)", "nullable": 1, "mode": "normal"},
{"column": "LockNote", "type": "NVARCHAR(500)", "nullable": 1, "mode": "normal"},
{"column": "CreateTime", "type": "DATETIME2(0)", "nullable": 0, "mode": "normal", "default": "(SYSDATETIME())", "defaultName": "DF_AttPeriod_CreateTime"},
{"column": "UpdateBy", "type": "VARCHAR(50)", "nullable": 1, "mode": "normal"},
{"column": "UpdateTime", "type": "DATETIME2(0)", "nullable": 1, "mode": "normal"},
{"column": "IsDeleted", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_AttPeriod_IsDeleted"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [AttendancePeriod].
EXEC #ContellationEnsureKey @Table=N'AttendancePeriod', @Constraint=N'PK_AttendancePeriod', @Kind=N'PRIMARY KEY', @Columns=N'["Id"]', @Definition=N'CONSTRAINT [PK_AttendancePeriod] PRIMARY KEY CLUSTERED ([Id] ASC)';
GO

-- Chỉnh sửa: tạo index cả khi [AttendancePeriod] đã tồn tại, nếu index trước đó chưa được tạo.
EXEC #ContellationEnsureIndex @Table=N'AttendancePeriod', @Index=N'IX_AttendancePeriod_Company_Date', @Sql=N'CREATE INDEX [IX_AttendancePeriod_Company_Date] ON [dbo].[AttendancePeriod]([CompanyId], [FromDate], [ToDate], [Status]);';
GO


-- A2. Bảng đơn từ chấm công hợp nhất mở rộng (đi muộn, về sớm, WFH/Online, công tác, xác nhận công, nghỉ luân phiên, nghỉ việc, tạm hoãn...)
IF OBJECT_ID(N'[dbo].[AttendanceRequest]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[AttendanceRequest] (
        [Id]            BIGINT         IDENTITY(1,1) NOT NULL,
        [CompanyId]     VARCHAR(50)    NOT NULL CONSTRAINT [DF_AttReq_Company] DEFAULT ('CMP_A'),
        [IdEmployee]    VARCHAR(12)    NOT NULL,
        [RequestType]   VARCHAR(30)    NOT NULL
                        CONSTRAINT [CK_AttReq_Type] CHECK ([RequestType] IN (
                            'LATE_ARRIVAL', 'EARLY_LEAVE', 'ONLINE_WFH', 'BUSINESS_TRIP',
                            'ATTENDANCE_CONFIRM', 'ROTATIONAL_LEAVE', 'RESIGNATION', 'WORK_SUSPENSION',
                            'LEAVE', 'OVERTIME'
                        )),
        [LeaveTypeId]   VARCHAR(10)    NULL,
        [FromDateTime]  DATETIME2(0)   NOT NULL,
        [ToDateTime]    DATETIME2(0)   NOT NULL,
        [DurationHours] DECIMAL(6, 2)  NOT NULL CONSTRAINT [DF_AttReq_Duration] DEFAULT (0),
        [TotalDays]     DECIMAL(5, 2)  NOT NULL CONSTRAINT [DF_AttReq_TotalDays] DEFAULT (0),
        [Location]      NVARCHAR(200)  NULL,
        [Reason]        NVARCHAR(500)  NOT NULL,
        [AttachmentUrl] NVARCHAR(500)  NULL,
        [Status]        VARCHAR(20)    NOT NULL CONSTRAINT [DF_AttReq_Status] DEFAULT ('Pending')
                        CONSTRAINT [CK_AttReq_Status] CHECK ([Status] IN ('Pending', 'Approved', 'Rejected', 'Cancelled')),
        [ApprovedBy]    VARCHAR(12)    NULL,
        [ApprovedAt]    DATETIME2(0)   NULL,
        [ApprovalNote]  NVARCHAR(500)  NULL,
        [PeriodId]      VARCHAR(20)    NULL,
        [CreateTime]    DATETIME2(0)   NOT NULL CONSTRAINT [DF_AttReq_CreateTime] DEFAULT (SYSDATETIME()),
        [UpdateBy]      VARCHAR(50)    NULL,
        [UpdateTime]    DATETIME2(0)   NULL,
        [IsDeleted]     BIT            NOT NULL CONSTRAINT [DF_AttReq_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_AttendanceRequest] PRIMARY KEY CLUSTERED ([Id] ASC)
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [AttendanceRequest] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'AttendanceRequest', @Columns=N'[
{"column": "Id", "type": "BIGINT IDENTITY(1,1) NOT NULL", "nullable": 0, "mode": "identity"},
{"column": "CompanyId", "type": "VARCHAR(50)", "nullable": 0, "mode": "normal", "default": "(''CMP_A'')", "defaultName": "DF_AttReq_Company"},
{"column": "IdEmployee", "type": "VARCHAR(12)", "nullable": 0, "mode": "normal", "refTable": "EmployeeInformation", "refColumn": "Id"},
{"column": "RequestType", "type": "VARCHAR(30)", "nullable": 0, "mode": "normal", "check": "([RequestType] IN ( ''LATE_ARRIVAL'', ''EARLY_LEAVE'', ''ONLINE_WFH'', ''BUSINESS_TRIP'', ''ATTENDANCE_CONFIRM'', ''ROTATIONAL_LEAVE'', ''RESIGNATION'', ''WORK_SUSPENSION'', ''LEAVE'', ''OVERTIME'' ))", "checkName": "CK_AttReq_Type"},
{"column": "LeaveTypeId", "type": "VARCHAR(10)", "nullable": 1, "mode": "normal", "refTable": "LeaveType", "refColumn": "LeaveTypeId"},
{"column": "FromDateTime", "type": "DATETIME2(0)", "nullable": 0, "mode": "normal"},
{"column": "ToDateTime", "type": "DATETIME2(0)", "nullable": 0, "mode": "normal"},
{"column": "DurationHours", "type": "DECIMAL(6, 2)", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_AttReq_Duration"},
{"column": "TotalDays", "type": "DECIMAL(5, 2)", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_AttReq_TotalDays"},
{"column": "Location", "type": "NVARCHAR(200)", "nullable": 1, "mode": "normal"},
{"column": "Reason", "type": "NVARCHAR(500)", "nullable": 0, "mode": "normal"},
{"column": "AttachmentUrl", "type": "NVARCHAR(500)", "nullable": 1, "mode": "normal"},
{"column": "Status", "type": "VARCHAR(20)", "nullable": 0, "mode": "normal", "default": "(''Pending'')", "defaultName": "DF_AttReq_Status", "check": "([Status] IN (''Pending'', ''Approved'', ''Rejected'', ''Cancelled''))", "checkName": "CK_AttReq_Status"},
{"column": "ApprovedBy", "type": "VARCHAR(12)", "nullable": 1, "mode": "normal"},
{"column": "ApprovedAt", "type": "DATETIME2(0)", "nullable": 1, "mode": "normal"},
{"column": "ApprovalNote", "type": "NVARCHAR(500)", "nullable": 1, "mode": "normal"},
{"column": "PeriodId", "type": "VARCHAR(20)", "nullable": 1, "mode": "normal", "refTable": "AttendancePeriod", "refColumn": "Id"},
{"column": "CreateTime", "type": "DATETIME2(0)", "nullable": 0, "mode": "normal", "default": "(SYSDATETIME())", "defaultName": "DF_AttReq_CreateTime"},
{"column": "UpdateBy", "type": "VARCHAR(50)", "nullable": 1, "mode": "normal"},
{"column": "UpdateTime", "type": "DATETIME2(0)", "nullable": 1, "mode": "normal"},
{"column": "IsDeleted", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_AttReq_IsDeleted"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [AttendanceRequest].
EXEC #ContellationEnsureKey @Table=N'AttendanceRequest', @Constraint=N'PK_AttendanceRequest', @Kind=N'PRIMARY KEY', @Columns=N'["Id"]', @Definition=N'CONSTRAINT [PK_AttendanceRequest] PRIMARY KEY CLUSTERED ([Id] ASC)';
GO

-- Chỉnh sửa: tạo khóa ngoại của [AttendanceRequest] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'AttendanceRequest', @Column=N'IdEmployee', @RefTable=N'EmployeeInformation', @RefColumn=N'Id', @Constraint=N'FK_AttendanceRequest_Employee';
EXEC #ContellationEnsureForeignKey @Table=N'AttendanceRequest', @Column=N'LeaveTypeId', @RefTable=N'LeaveType', @RefColumn=N'LeaveTypeId', @Constraint=N'FK_AttendanceRequest_LeaveType';
EXEC #ContellationEnsureForeignKey @Table=N'AttendanceRequest', @Column=N'PeriodId', @RefTable=N'AttendancePeriod', @RefColumn=N'Id', @Constraint=N'FK_AttendanceRequest_Period';
GO

-- Chỉnh sửa: tạo index cả khi [AttendanceRequest] đã tồn tại, nếu index trước đó chưa được tạo.
EXEC #ContellationEnsureIndex @Table=N'AttendanceRequest', @Index=N'IX_AttendanceRequest_Company_Emp', @Sql=N'CREATE INDEX [IX_AttendanceRequest_Company_Emp] ON [dbo].[AttendanceRequest]([CompanyId], [IdEmployee], [RequestType], [Status]);';
GO


-- A4.1. Bảng chế độ công theo công ty
IF OBJECT_ID(N'[dbo].[WorkRegime]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[WorkRegime] (
        [Id]                       VARCHAR(20)   NOT NULL,
        [CompanyId]                VARCHAR(50)   NOT NULL CONSTRAINT [DF_WorkRegime_Company] DEFAULT ('CMP_A'),
        [RegimeCode]               VARCHAR(30)   NOT NULL,
        [DisplayName]              NVARCHAR(150) NOT NULL,
        [StandardHoursPerDay]      DECIMAL(4, 2) NOT NULL CONSTRAINT [DF_WorkRegime_Hours] DEFAULT (8.00),
        [StandardDaysPerMonth]     DECIMAL(5, 2) NOT NULL CONSTRAINT [DF_WorkRegime_Days]  DEFAULT (22.00),
        [AllowedLateMinutes]       INT           NOT NULL CONSTRAINT [DF_WorkRegime_Late]  DEFAULT (0),
        [AllowedEarlyLeaveMinutes] INT           NOT NULL CONSTRAINT [DF_WorkRegime_Early] DEFAULT (0),
        [WorkDaysOfWeek]           VARCHAR(30)   NOT NULL CONSTRAINT [DF_WorkRegime_Week]  DEFAULT ('Mon,Tue,Wed,Thu,Fri'),
        [Description]              NVARCHAR(500) NULL,
        [IsDefault]                BIT           NOT NULL CONSTRAINT [DF_WorkRegime_Default] DEFAULT (0),
        [CreateTime]               DATETIME2(0)  NOT NULL CONSTRAINT [DF_WorkRegime_CreateTime] DEFAULT (SYSDATETIME()),
        [UpdateBy]                 VARCHAR(50)   NULL,
        [UpdateTime]               DATETIME2(0)  NULL,
        [IsDeleted]                BIT           NOT NULL CONSTRAINT [DF_WorkRegime_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_WorkRegime] PRIMARY KEY CLUSTERED ([Id] ASC)
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [WorkRegime] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'WorkRegime', @Columns=N'[
{"column": "Id", "type": "VARCHAR(20)", "nullable": 0, "mode": "key"},
{"column": "CompanyId", "type": "VARCHAR(50)", "nullable": 0, "mode": "normal", "default": "(''CMP_A'')", "defaultName": "DF_WorkRegime_Company"},
{"column": "RegimeCode", "type": "VARCHAR(30)", "nullable": 0, "mode": "normal"},
{"column": "DisplayName", "type": "NVARCHAR(150)", "nullable": 0, "mode": "normal"},
{"column": "StandardHoursPerDay", "type": "DECIMAL(4, 2)", "nullable": 0, "mode": "normal", "default": "(8.00)", "defaultName": "DF_WorkRegime_Hours"},
{"column": "StandardDaysPerMonth", "type": "DECIMAL(5, 2)", "nullable": 0, "mode": "normal", "default": "(22.00)", "defaultName": "DF_WorkRegime_Days"},
{"column": "AllowedLateMinutes", "type": "INT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_WorkRegime_Late"},
{"column": "AllowedEarlyLeaveMinutes", "type": "INT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_WorkRegime_Early"},
{"column": "WorkDaysOfWeek", "type": "VARCHAR(30)", "nullable": 0, "mode": "normal", "default": "(''Mon,Tue,Wed,Thu,Fri'')", "defaultName": "DF_WorkRegime_Week"},
{"column": "Description", "type": "NVARCHAR(500)", "nullable": 1, "mode": "normal"},
{"column": "IsDefault", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_WorkRegime_Default"},
{"column": "CreateTime", "type": "DATETIME2(0)", "nullable": 0, "mode": "normal", "default": "(SYSDATETIME())", "defaultName": "DF_WorkRegime_CreateTime"},
{"column": "UpdateBy", "type": "VARCHAR(50)", "nullable": 1, "mode": "normal"},
{"column": "UpdateTime", "type": "DATETIME2(0)", "nullable": 1, "mode": "normal"},
{"column": "IsDeleted", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_WorkRegime_IsDeleted"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [WorkRegime].
EXEC #ContellationEnsureKey @Table=N'WorkRegime', @Constraint=N'PK_WorkRegime', @Kind=N'PRIMARY KEY', @Columns=N'["Id"]', @Definition=N'CONSTRAINT [PK_WorkRegime] PRIMARY KEY CLUSTERED ([Id] ASC)';
GO

-- Chỉnh sửa: tạo index cả khi [WorkRegime] đã tồn tại, nếu index trước đó chưa được tạo.
EXEC #ContellationEnsureIndex @Table=N'WorkRegime', @Index=N'IX_WorkRegime_Company', @Sql=N'CREATE INDEX [IX_WorkRegime_Company] ON [dbo].[WorkRegime]([CompanyId], [RegimeCode]);';
GO


-- A4.2. Bảng gán chế độ công cho từng nhân viên theo hiệu lực thời gian
IF OBJECT_ID(N'[dbo].[EmployeeWorkRegime]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[EmployeeWorkRegime] (
        [Id]            INT           IDENTITY(1,1) NOT NULL,
        [CompanyId]     VARCHAR(50)   NOT NULL CONSTRAINT [DF_EmpWorkRegime_Company] DEFAULT ('CMP_A'),
        [IdEmployee]    VARCHAR(12)   NOT NULL,
        [WorkRegimeId]  VARCHAR(20)   NOT NULL,
        [EffectiveFrom] DATE          NOT NULL,
        [EffectiveTo]   DATE          NULL,
        [Note]          NVARCHAR(300) NULL,
        [CreateTime]    DATETIME2(0)  NOT NULL CONSTRAINT [DF_EmpWorkRegime_CreateTime] DEFAULT (SYSDATETIME()),
        [UpdateBy]      VARCHAR(50)   NULL,
        [UpdateTime]    DATETIME2(0)  NULL,
        [IsDeleted]     BIT           NOT NULL CONSTRAINT [DF_EmpWorkRegime_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_EmployeeWorkRegime] PRIMARY KEY CLUSTERED ([Id] ASC)
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [EmployeeWorkRegime] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'EmployeeWorkRegime', @Columns=N'[
{"column": "Id", "type": "INT IDENTITY(1,1) NOT NULL", "nullable": 0, "mode": "identity"},
{"column": "CompanyId", "type": "VARCHAR(50)", "nullable": 0, "mode": "normal", "default": "(''CMP_A'')", "defaultName": "DF_EmpWorkRegime_Company"},
{"column": "IdEmployee", "type": "VARCHAR(12)", "nullable": 0, "mode": "normal", "refTable": "EmployeeInformation", "refColumn": "Id"},
{"column": "WorkRegimeId", "type": "VARCHAR(20)", "nullable": 0, "mode": "normal", "refTable": "WorkRegime", "refColumn": "Id"},
{"column": "EffectiveFrom", "type": "DATE", "nullable": 0, "mode": "normal"},
{"column": "EffectiveTo", "type": "DATE", "nullable": 1, "mode": "normal"},
{"column": "Note", "type": "NVARCHAR(300)", "nullable": 1, "mode": "normal"},
{"column": "CreateTime", "type": "DATETIME2(0)", "nullable": 0, "mode": "normal", "default": "(SYSDATETIME())", "defaultName": "DF_EmpWorkRegime_CreateTime"},
{"column": "UpdateBy", "type": "VARCHAR(50)", "nullable": 1, "mode": "normal"},
{"column": "UpdateTime", "type": "DATETIME2(0)", "nullable": 1, "mode": "normal"},
{"column": "IsDeleted", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_EmpWorkRegime_IsDeleted"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [EmployeeWorkRegime].
EXEC #ContellationEnsureKey @Table=N'EmployeeWorkRegime', @Constraint=N'PK_EmployeeWorkRegime', @Kind=N'PRIMARY KEY', @Columns=N'["Id"]', @Definition=N'CONSTRAINT [PK_EmployeeWorkRegime] PRIMARY KEY CLUSTERED ([Id] ASC)';
GO

-- Chỉnh sửa: tạo khóa ngoại của [EmployeeWorkRegime] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'EmployeeWorkRegime', @Column=N'IdEmployee', @RefTable=N'EmployeeInformation', @RefColumn=N'Id', @Constraint=N'FK_EmployeeWorkRegime_Employee';
EXEC #ContellationEnsureForeignKey @Table=N'EmployeeWorkRegime', @Column=N'WorkRegimeId', @RefTable=N'WorkRegime', @RefColumn=N'Id', @Constraint=N'FK_EmployeeWorkRegime_Regime';
GO

-- Chỉnh sửa: tạo index cả khi [EmployeeWorkRegime] đã tồn tại, nếu index trước đó chưa được tạo.
EXEC #ContellationEnsureIndex @Table=N'EmployeeWorkRegime', @Index=N'IX_EmployeeWorkRegime_Company_Emp', @Sql=N'CREATE INDEX [IX_EmployeeWorkRegime_Company_Emp] ON [dbo].[EmployeeWorkRegime]([CompanyId], [IdEmployee], [EffectiveFrom]);';
GO


-- A5. Bảng số dư phép năm theo nhân viên & năm (tự động cập nhật khi duyệt đơn nghỉ phép)
IF OBJECT_ID(N'[dbo].[EmployeeLeaveBalance]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[EmployeeLeaveBalance] (
        [Id]              INT           IDENTITY(1,1) NOT NULL,
        [CompanyId]       VARCHAR(50)   NOT NULL CONSTRAINT [DF_EmpLeaveBal_Company] DEFAULT ('CMP_A'),
        [IdEmployee]      VARCHAR(12)   NOT NULL,
        [LeaveTypeId]     VARCHAR(10)   NOT NULL,
        [LeaveYear]       INT           NOT NULL,
        [EntitlementDays] DECIMAL(5, 2) NOT NULL CONSTRAINT [DF_EmpLeaveBal_Ent] DEFAULT (12.00),
        [CarriedOverDays] DECIMAL(5, 2) NOT NULL CONSTRAINT [DF_EmpLeaveBal_Carry] DEFAULT (0.00),
        [UsedDays]        DECIMAL(5, 2) NOT NULL CONSTRAINT [DF_EmpLeaveBal_Used] DEFAULT (0.00),
        [RemainingDays]   DECIMAL(5, 2) NOT NULL CONSTRAINT [DF_EmpLeaveBal_Rem] DEFAULT (12.00),
        [Note]            NVARCHAR(300) NULL,
        [CreateTime]      DATETIME2(0)  NOT NULL CONSTRAINT [DF_EmpLeaveBal_CreateTime] DEFAULT (SYSDATETIME()),
        [UpdateBy]        VARCHAR(50)   NULL,
        [UpdateTime]      DATETIME2(0)  NULL,
        [IsDeleted]       BIT           NOT NULL CONSTRAINT [DF_EmpLeaveBal_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_EmployeeLeaveBalance] PRIMARY KEY CLUSTERED ([Id] ASC),
        CONSTRAINT [UQ_EmployeeLeaveBalance_EmpYear]   UNIQUE ([CompanyId], [IdEmployee], [LeaveTypeId], [LeaveYear])
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [EmployeeLeaveBalance] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'EmployeeLeaveBalance', @Columns=N'[
{"column": "Id", "type": "INT IDENTITY(1,1) NOT NULL", "nullable": 0, "mode": "identity"},
{"column": "CompanyId", "type": "VARCHAR(50)", "nullable": 0, "mode": "normal", "default": "(''CMP_A'')", "defaultName": "DF_EmpLeaveBal_Company"},
{"column": "IdEmployee", "type": "VARCHAR(12)", "nullable": 0, "mode": "normal", "refTable": "EmployeeInformation", "refColumn": "Id"},
{"column": "LeaveTypeId", "type": "VARCHAR(10)", "nullable": 0, "mode": "normal", "refTable": "LeaveType", "refColumn": "LeaveTypeId"},
{"column": "LeaveYear", "type": "INT", "nullable": 0, "mode": "normal"},
{"column": "EntitlementDays", "type": "DECIMAL(5, 2)", "nullable": 0, "mode": "normal", "default": "(12.00)", "defaultName": "DF_EmpLeaveBal_Ent"},
{"column": "CarriedOverDays", "type": "DECIMAL(5, 2)", "nullable": 0, "mode": "normal", "default": "(0.00)", "defaultName": "DF_EmpLeaveBal_Carry"},
{"column": "UsedDays", "type": "DECIMAL(5, 2)", "nullable": 0, "mode": "normal", "default": "(0.00)", "defaultName": "DF_EmpLeaveBal_Used"},
{"column": "RemainingDays", "type": "DECIMAL(5, 2)", "nullable": 0, "mode": "normal", "default": "(12.00)", "defaultName": "DF_EmpLeaveBal_Rem"},
{"column": "Note", "type": "NVARCHAR(300)", "nullable": 1, "mode": "normal"},
{"column": "CreateTime", "type": "DATETIME2(0)", "nullable": 0, "mode": "normal", "default": "(SYSDATETIME())", "defaultName": "DF_EmpLeaveBal_CreateTime"},
{"column": "UpdateBy", "type": "VARCHAR(50)", "nullable": 1, "mode": "normal"},
{"column": "UpdateTime", "type": "DATETIME2(0)", "nullable": 1, "mode": "normal"},
{"column": "IsDeleted", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_EmpLeaveBal_IsDeleted"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [EmployeeLeaveBalance].
EXEC #ContellationEnsureKey @Table=N'EmployeeLeaveBalance', @Constraint=N'PK_EmployeeLeaveBalance', @Kind=N'PRIMARY KEY', @Columns=N'["Id"]', @Definition=N'CONSTRAINT [PK_EmployeeLeaveBalance] PRIMARY KEY CLUSTERED ([Id] ASC)';
EXEC #ContellationEnsureKey @Table=N'EmployeeLeaveBalance', @Constraint=N'UQ_EmployeeLeaveBalance_EmpYear', @Kind=N'UNIQUE', @Columns=N'["CompanyId","IdEmployee","LeaveTypeId","LeaveYear"]', @Definition=N'CONSTRAINT [UQ_EmployeeLeaveBalance_EmpYear] UNIQUE ([CompanyId], [IdEmployee], [LeaveTypeId], [LeaveYear])';
GO

-- Chỉnh sửa: tạo khóa ngoại của [EmployeeLeaveBalance] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'EmployeeLeaveBalance', @Column=N'IdEmployee', @RefTable=N'EmployeeInformation', @RefColumn=N'Id', @Constraint=N'FK_EmployeeLeaveBalance_Employee';
EXEC #ContellationEnsureForeignKey @Table=N'EmployeeLeaveBalance', @Column=N'LeaveTypeId', @RefTable=N'LeaveType', @RefColumn=N'LeaveTypeId', @Constraint=N'FK_EmployeeLeaveBalance_LeaveType';
GO


-- A6.1. Bảng quan hệ gia đình / người phụ thuộc / liên hệ khẩn cấp của nhân sự
IF OBJECT_ID(N'[dbo].[EmployeeFamily]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[EmployeeFamily] (
        [Id]                 INT           IDENTITY(1,1) NOT NULL,
        [CompanyId]          VARCHAR(50)   NOT NULL CONSTRAINT [DF_EmpFamily_Company] DEFAULT ('CMP_A'),
        [IdEmployee]         VARCHAR(12)   NOT NULL,
        [FullName]           NVARCHAR(100) NOT NULL,
        [Relationship]       VARCHAR(30)   NOT NULL,
        [DateOfBirth]        DATE          NULL,
        [Phone]              VARCHAR(20)   NULL,
        [CitizenId]          VARCHAR(20)   NULL,
        [Occupation]         NVARCHAR(100) NULL,
        [IsDependent]        BIT           NOT NULL CONSTRAINT [DF_EmpFamily_Dep] DEFAULT (0),
        [IsEmergencyContact] BIT           NOT NULL CONSTRAINT [DF_EmpFamily_Emerg] DEFAULT (0),
        [Address]            NVARCHAR(250) NULL,
        [CreateTime]         DATETIME2(0)  NOT NULL CONSTRAINT [DF_EmpFamily_CreateTime] DEFAULT (SYSDATETIME()),
        [UpdateBy]           VARCHAR(50)   NULL,
        [UpdateTime]         DATETIME2(0)  NULL,
        [IsDeleted]          BIT           NOT NULL CONSTRAINT [DF_EmpFamily_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_EmployeeFamily] PRIMARY KEY CLUSTERED ([Id] ASC)
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [EmployeeFamily] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'EmployeeFamily', @Columns=N'[
{"column": "Id", "type": "INT IDENTITY(1,1) NOT NULL", "nullable": 0, "mode": "identity"},
{"column": "CompanyId", "type": "VARCHAR(50)", "nullable": 0, "mode": "normal", "default": "(''CMP_A'')", "defaultName": "DF_EmpFamily_Company"},
{"column": "IdEmployee", "type": "VARCHAR(12)", "nullable": 0, "mode": "normal", "refTable": "EmployeeInformation", "refColumn": "Id"},
{"column": "FullName", "type": "NVARCHAR(100)", "nullable": 0, "mode": "normal"},
{"column": "Relationship", "type": "VARCHAR(30)", "nullable": 0, "mode": "normal"},
{"column": "DateOfBirth", "type": "DATE", "nullable": 1, "mode": "normal"},
{"column": "Phone", "type": "VARCHAR(20)", "nullable": 1, "mode": "normal"},
{"column": "CitizenId", "type": "VARCHAR(20)", "nullable": 1, "mode": "normal"},
{"column": "Occupation", "type": "NVARCHAR(100)", "nullable": 1, "mode": "normal"},
{"column": "IsDependent", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_EmpFamily_Dep"},
{"column": "IsEmergencyContact", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_EmpFamily_Emerg"},
{"column": "Address", "type": "NVARCHAR(250)", "nullable": 1, "mode": "normal"},
{"column": "CreateTime", "type": "DATETIME2(0)", "nullable": 0, "mode": "normal", "default": "(SYSDATETIME())", "defaultName": "DF_EmpFamily_CreateTime"},
{"column": "UpdateBy", "type": "VARCHAR(50)", "nullable": 1, "mode": "normal"},
{"column": "UpdateTime", "type": "DATETIME2(0)", "nullable": 1, "mode": "normal"},
{"column": "IsDeleted", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_EmpFamily_IsDeleted"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [EmployeeFamily].
EXEC #ContellationEnsureKey @Table=N'EmployeeFamily', @Constraint=N'PK_EmployeeFamily', @Kind=N'PRIMARY KEY', @Columns=N'["Id"]', @Definition=N'CONSTRAINT [PK_EmployeeFamily] PRIMARY KEY CLUSTERED ([Id] ASC)';
GO

-- Chỉnh sửa: tạo khóa ngoại của [EmployeeFamily] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'EmployeeFamily', @Column=N'IdEmployee', @RefTable=N'EmployeeInformation', @RefColumn=N'Id', @Constraint=N'FK_EmployeeFamily_Employee';
GO

-- Chỉnh sửa: tạo index cả khi [EmployeeFamily] đã tồn tại, nếu index trước đó chưa được tạo.
EXEC #ContellationEnsureIndex @Table=N'EmployeeFamily', @Index=N'IX_EmployeeFamily_Company_Emp', @Sql=N'CREATE INDEX [IX_EmployeeFamily_Company_Emp] ON [dbo].[EmployeeFamily]([CompanyId], [IdEmployee]);';
GO


-- A6.2. Bảng tài khoản ngân hàng nhân sự (hỗ trợ nhiều tài khoản & tài khoản nhận lương chính)
IF OBJECT_ID(N'[dbo].[EmployeeBankAccount]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[EmployeeBankAccount] (
        [Id]                INT           IDENTITY(1,1) NOT NULL,
        [CompanyId]         VARCHAR(50)   NOT NULL CONSTRAINT [DF_EmpBank_Company] DEFAULT ('CMP_A'),
        [IdEmployee]        VARCHAR(12)   NOT NULL,
        [BankName]          NVARCHAR(120) NOT NULL,
        [BankCode]          VARCHAR(30)   NULL,
        [BranchName]        NVARCHAR(120) NULL,
        [AccountNumber]     VARCHAR(40)   NOT NULL,
        [AccountHolderName] NVARCHAR(120) NOT NULL,
        [IsPrimary]         BIT           NOT NULL CONSTRAINT [DF_EmpBank_Primary] DEFAULT (0),
        [Note]              NVARCHAR(300) NULL,
        [CreateTime]        DATETIME2(0)  NOT NULL CONSTRAINT [DF_EmpBank_CreateTime] DEFAULT (SYSDATETIME()),
        [UpdateBy]          VARCHAR(50)   NULL,
        [UpdateTime]        DATETIME2(0)  NULL,
        [IsDeleted]         BIT           NOT NULL CONSTRAINT [DF_EmpBank_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_EmployeeBankAccount] PRIMARY KEY CLUSTERED ([Id] ASC)
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [EmployeeBankAccount] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'EmployeeBankAccount', @Columns=N'[
{"column": "Id", "type": "INT IDENTITY(1,1) NOT NULL", "nullable": 0, "mode": "identity"},
{"column": "CompanyId", "type": "VARCHAR(50)", "nullable": 0, "mode": "normal", "default": "(''CMP_A'')", "defaultName": "DF_EmpBank_Company"},
{"column": "IdEmployee", "type": "VARCHAR(12)", "nullable": 0, "mode": "normal", "refTable": "EmployeeInformation", "refColumn": "Id"},
{"column": "BankName", "type": "NVARCHAR(120)", "nullable": 0, "mode": "normal"},
{"column": "BankCode", "type": "VARCHAR(30)", "nullable": 1, "mode": "normal"},
{"column": "BranchName", "type": "NVARCHAR(120)", "nullable": 1, "mode": "normal"},
{"column": "AccountNumber", "type": "VARCHAR(40)", "nullable": 0, "mode": "normal"},
{"column": "AccountHolderName", "type": "NVARCHAR(120)", "nullable": 0, "mode": "normal"},
{"column": "IsPrimary", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_EmpBank_Primary"},
{"column": "Note", "type": "NVARCHAR(300)", "nullable": 1, "mode": "normal"},
{"column": "CreateTime", "type": "DATETIME2(0)", "nullable": 0, "mode": "normal", "default": "(SYSDATETIME())", "defaultName": "DF_EmpBank_CreateTime"},
{"column": "UpdateBy", "type": "VARCHAR(50)", "nullable": 1, "mode": "normal"},
{"column": "UpdateTime", "type": "DATETIME2(0)", "nullable": 1, "mode": "normal"},
{"column": "IsDeleted", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_EmpBank_IsDeleted"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [EmployeeBankAccount].
EXEC #ContellationEnsureKey @Table=N'EmployeeBankAccount', @Constraint=N'PK_EmployeeBankAccount', @Kind=N'PRIMARY KEY', @Columns=N'["Id"]', @Definition=N'CONSTRAINT [PK_EmployeeBankAccount] PRIMARY KEY CLUSTERED ([Id] ASC)';
GO

-- Chỉnh sửa: tạo khóa ngoại của [EmployeeBankAccount] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'EmployeeBankAccount', @Column=N'IdEmployee', @RefTable=N'EmployeeInformation', @RefColumn=N'Id', @Constraint=N'FK_EmployeeBankAccount_Employee';
GO

-- Chỉnh sửa: tạo index cả khi [EmployeeBankAccount] đã tồn tại, nếu index trước đó chưa được tạo.
EXEC #ContellationEnsureIndex @Table=N'EmployeeBankAccount', @Index=N'IX_EmployeeBankAccount_Company_Emp', @Sql=N'CREATE INDEX [IX_EmployeeBankAccount_Company_Emp] ON [dbo].[EmployeeBankAccount]([CompanyId], [IdEmployee]);';
GO


-- A6.3. Bảng hồ sơ giấy tờ hẹn nộp & cảnh báo quá hạn
IF OBJECT_ID(N'[dbo].[EmployeeRequiredDocument]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[EmployeeRequiredDocument] (
        [Id]            INT           IDENTITY(1,1) NOT NULL,
        [CompanyId]     VARCHAR(50)   NOT NULL CONSTRAINT [DF_EmpReqDoc_Company] DEFAULT ('CMP_A'),
        [IdEmployee]    VARCHAR(12)   NOT NULL,
        [DocumentType]  VARCHAR(50)   NOT NULL,
        [DocumentName]  NVARCHAR(150) NOT NULL,
        [IsMandatory]   BIT           NOT NULL CONSTRAINT [DF_EmpReqDoc_Mand] DEFAULT (1),
        [DueDate]       DATE          NOT NULL,
        [SubmittedDate] DATE          NULL,
        [Status]        VARCHAR(20)   NOT NULL CONSTRAINT [DF_EmpReqDoc_Status] DEFAULT ('Pending')
                        CONSTRAINT [CK_EmpReqDoc_Status] CHECK ([Status] IN ('Pending', 'Submitted', 'Verified', 'Overdue', 'Waived')),
        [FileUrl]       NVARCHAR(500) NULL,
        [VerifiedBy]    VARCHAR(50)   NULL,
        [Note]          NVARCHAR(500) NULL,
        [CreateTime]    DATETIME2(0)  NOT NULL CONSTRAINT [DF_EmpReqDoc_CreateTime] DEFAULT (SYSDATETIME()),
        [UpdateBy]      VARCHAR(50)   NULL,
        [UpdateTime]    DATETIME2(0)  NULL,
        [IsDeleted]     BIT           NOT NULL CONSTRAINT [DF_EmpReqDoc_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_EmployeeRequiredDocument] PRIMARY KEY CLUSTERED ([Id] ASC)
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [EmployeeRequiredDocument] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'EmployeeRequiredDocument', @Columns=N'[
{"column": "Id", "type": "INT IDENTITY(1,1) NOT NULL", "nullable": 0, "mode": "identity"},
{"column": "CompanyId", "type": "VARCHAR(50)", "nullable": 0, "mode": "normal", "default": "(''CMP_A'')", "defaultName": "DF_EmpReqDoc_Company"},
{"column": "IdEmployee", "type": "VARCHAR(12)", "nullable": 0, "mode": "normal", "refTable": "EmployeeInformation", "refColumn": "Id"},
{"column": "DocumentType", "type": "VARCHAR(50)", "nullable": 0, "mode": "normal"},
{"column": "DocumentName", "type": "NVARCHAR(150)", "nullable": 0, "mode": "normal"},
{"column": "IsMandatory", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(1)", "defaultName": "DF_EmpReqDoc_Mand"},
{"column": "DueDate", "type": "DATE", "nullable": 0, "mode": "normal"},
{"column": "SubmittedDate", "type": "DATE", "nullable": 1, "mode": "normal"},
{"column": "Status", "type": "VARCHAR(20)", "nullable": 0, "mode": "normal", "default": "(''Pending'')", "defaultName": "DF_EmpReqDoc_Status", "check": "([Status] IN (''Pending'', ''Submitted'', ''Verified'', ''Overdue'', ''Waived''))", "checkName": "CK_EmpReqDoc_Status"},
{"column": "FileUrl", "type": "NVARCHAR(500)", "nullable": 1, "mode": "normal"},
{"column": "VerifiedBy", "type": "VARCHAR(50)", "nullable": 1, "mode": "normal"},
{"column": "Note", "type": "NVARCHAR(500)", "nullable": 1, "mode": "normal"},
{"column": "CreateTime", "type": "DATETIME2(0)", "nullable": 0, "mode": "normal", "default": "(SYSDATETIME())", "defaultName": "DF_EmpReqDoc_CreateTime"},
{"column": "UpdateBy", "type": "VARCHAR(50)", "nullable": 1, "mode": "normal"},
{"column": "UpdateTime", "type": "DATETIME2(0)", "nullable": 1, "mode": "normal"},
{"column": "IsDeleted", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_EmpReqDoc_IsDeleted"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [EmployeeRequiredDocument].
EXEC #ContellationEnsureKey @Table=N'EmployeeRequiredDocument', @Constraint=N'PK_EmployeeRequiredDocument', @Kind=N'PRIMARY KEY', @Columns=N'["Id"]', @Definition=N'CONSTRAINT [PK_EmployeeRequiredDocument] PRIMARY KEY CLUSTERED ([Id] ASC)';
GO

-- Chỉnh sửa: tạo khóa ngoại của [EmployeeRequiredDocument] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'EmployeeRequiredDocument', @Column=N'IdEmployee', @RefTable=N'EmployeeInformation', @RefColumn=N'Id', @Constraint=N'FK_EmployeeRequiredDocument_Employee';
GO

-- Chỉnh sửa: tạo index cả khi [EmployeeRequiredDocument] đã tồn tại, nếu index trước đó chưa được tạo.
EXEC #ContellationEnsureIndex @Table=N'EmployeeRequiredDocument', @Index=N'IX_EmployeeRequiredDocument_Company_Due', @Sql=N'CREATE INDEX [IX_EmployeeRequiredDocument_Company_Due] ON [dbo].[EmployeeRequiredDocument]([CompanyId], [Status], [DueDate]);';
GO


-- A6.4. Bảng đánh giá thử việc nhân sự
IF OBJECT_ID(N'[dbo].[EmployeeProbationEvaluation]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[EmployeeProbationEvaluation] (
        [Id]                 INT            IDENTITY(1,1) NOT NULL,
        [CompanyId]          VARCHAR(50)    NOT NULL CONSTRAINT [DF_EmpProb_Company] DEFAULT ('CMP_A'),
        [IdEmployee]         VARCHAR(12)    NOT NULL,
        [EvaluatorId]        VARCHAR(12)    NOT NULL,
        [ProbationStartDate] DATE           NOT NULL,
        [ProbationEndDate]   DATE           NOT NULL,
        [EvaluationDate]     DATE           NOT NULL,
        [SkillScore]         DECIMAL(5, 2)  NOT NULL CONSTRAINT [DF_EmpProb_Skill] DEFAULT (0),
        [AttitudeScore]      DECIMAL(5, 2)  NOT NULL CONSTRAINT [DF_EmpProb_Att] DEFAULT (0),
        [CultureFitScore]    DECIMAL(5, 2)  NOT NULL CONSTRAINT [DF_EmpProb_Cult] DEFAULT (0),
        [OverallScore]       DECIMAL(5, 2)  NOT NULL CONSTRAINT [DF_EmpProb_Over] DEFAULT (0),
        [Result]             VARCHAR(20)    NOT NULL CONSTRAINT [DF_EmpProb_Res] DEFAULT ('Pending')
                             CONSTRAINT [CK_EmpProb_Res] CHECK ([Result] IN ('Pending', 'Passed', 'Extended', 'Failed')),
        [Comments]           NVARCHAR(1000) NULL,
        [ApprovedBy]         VARCHAR(50)    NULL,
        [ApprovedAt]         DATETIME2(0)   NULL,
        [CreateTime]         DATETIME2(0)   NOT NULL CONSTRAINT [DF_EmpProb_CreateTime] DEFAULT (SYSDATETIME()),
        [UpdateBy]           VARCHAR(50)    NULL,
        [UpdateTime]         DATETIME2(0)   NULL,
        [IsDeleted]          BIT            NOT NULL CONSTRAINT [DF_EmpProb_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_EmployeeProbationEvaluation] PRIMARY KEY CLUSTERED ([Id] ASC)
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [EmployeeProbationEvaluation] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'EmployeeProbationEvaluation', @Columns=N'[
{"column": "Id", "type": "INT IDENTITY(1,1) NOT NULL", "nullable": 0, "mode": "identity"},
{"column": "CompanyId", "type": "VARCHAR(50)", "nullable": 0, "mode": "normal", "default": "(''CMP_A'')", "defaultName": "DF_EmpProb_Company"},
{"column": "IdEmployee", "type": "VARCHAR(12)", "nullable": 0, "mode": "normal", "refTable": "EmployeeInformation", "refColumn": "Id"},
{"column": "EvaluatorId", "type": "VARCHAR(12)", "nullable": 0, "mode": "normal", "refTable": "EmployeeInformation", "refColumn": "Id"},
{"column": "ProbationStartDate", "type": "DATE", "nullable": 0, "mode": "normal"},
{"column": "ProbationEndDate", "type": "DATE", "nullable": 0, "mode": "normal"},
{"column": "EvaluationDate", "type": "DATE", "nullable": 0, "mode": "normal"},
{"column": "SkillScore", "type": "DECIMAL(5, 2)", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_EmpProb_Skill"},
{"column": "AttitudeScore", "type": "DECIMAL(5, 2)", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_EmpProb_Att"},
{"column": "CultureFitScore", "type": "DECIMAL(5, 2)", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_EmpProb_Cult"},
{"column": "OverallScore", "type": "DECIMAL(5, 2)", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_EmpProb_Over"},
{"column": "Result", "type": "VARCHAR(20)", "nullable": 0, "mode": "normal", "default": "(''Pending'')", "defaultName": "DF_EmpProb_Res", "check": "([Result] IN (''Pending'', ''Passed'', ''Extended'', ''Failed''))", "checkName": "CK_EmpProb_Res"},
{"column": "Comments", "type": "NVARCHAR(1000)", "nullable": 1, "mode": "normal"},
{"column": "ApprovedBy", "type": "VARCHAR(50)", "nullable": 1, "mode": "normal"},
{"column": "ApprovedAt", "type": "DATETIME2(0)", "nullable": 1, "mode": "normal"},
{"column": "CreateTime", "type": "DATETIME2(0)", "nullable": 0, "mode": "normal", "default": "(SYSDATETIME())", "defaultName": "DF_EmpProb_CreateTime"},
{"column": "UpdateBy", "type": "VARCHAR(50)", "nullable": 1, "mode": "normal"},
{"column": "UpdateTime", "type": "DATETIME2(0)", "nullable": 1, "mode": "normal"},
{"column": "IsDeleted", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_EmpProb_IsDeleted"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [EmployeeProbationEvaluation].
EXEC #ContellationEnsureKey @Table=N'EmployeeProbationEvaluation', @Constraint=N'PK_EmployeeProbationEvaluation', @Kind=N'PRIMARY KEY', @Columns=N'["Id"]', @Definition=N'CONSTRAINT [PK_EmployeeProbationEvaluation] PRIMARY KEY CLUSTERED ([Id] ASC)';
GO

-- Chỉnh sửa: tạo khóa ngoại của [EmployeeProbationEvaluation] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'EmployeeProbationEvaluation', @Column=N'IdEmployee', @RefTable=N'EmployeeInformation', @RefColumn=N'Id', @Constraint=N'FK_EmployeeProbationEvaluation_Employee';
EXEC #ContellationEnsureForeignKey @Table=N'EmployeeProbationEvaluation', @Column=N'EvaluatorId', @RefTable=N'EmployeeInformation', @RefColumn=N'Id', @Constraint=N'FK_EmployeeProbationEvaluation_Evaluator';
GO

-- Chỉnh sửa: tạo index cả khi [EmployeeProbationEvaluation] đã tồn tại, nếu index trước đó chưa được tạo.
EXEC #ContellationEnsureIndex @Table=N'EmployeeProbationEvaluation', @Index=N'IX_EmployeeProbationEvaluation_Company_Emp', @Sql=N'CREATE INDEX [IX_EmployeeProbationEvaluation_Company_Emp] ON [dbo].[EmployeeProbationEvaluation]([CompanyId], [IdEmployee], [Result]);';
GO


-- ============================================================================
-- VIEWS MÔ HÌNH ĐỌC (READ MODELS) CHO CÁC BẢNG MỚI (A1 - A6)
-- ============================================================================
CREATE OR ALTER VIEW [dbo].[vw_EmployeeViolationEvidenceDetail] AS
SELECT e.*, v.[IdEmployee], emp.[DisplayName] AS [EmployeeName], v.[ViolationDate]
FROM [dbo].[EmployeeViolationEvidence] e
INNER JOIN [dbo].[EmployeeViolation] v ON v.[Id] = e.[ViolationId]
INNER JOIN [dbo].[EmployeeInformation] emp ON emp.[Id] = v.[IdEmployee]
WHERE e.[IsDeleted] = 0;
GO

CREATE OR ALTER VIEW [dbo].[vw_EmployeeViolationAppealDetail] AS
SELECT a.*, emp.[DisplayName] AS [EmployeeName], v.[ViolationDate], v.[PenaltyAmount] AS [OriginalPenaltyAmount], v.[KpiPenaltyPoints] AS [OriginalKpiPenaltyPoints]
FROM [dbo].[EmployeeViolationAppeal] a
INNER JOIN [dbo].[EmployeeViolation] v ON v.[Id] = a.[ViolationId]
INNER JOIN [dbo].[EmployeeInformation] emp ON emp.[Id] = a.[IdEmployee]
WHERE a.[IsDeleted] = 0;
GO

CREATE OR ALTER VIEW [dbo].[vw_AttendanceRequestDetail] AS
SELECT r.*, emp.[DisplayName] AS [EmployeeName], emp.[IdDepartment], lt.[DisplayName] AS [LeaveTypeName]
FROM [dbo].[AttendanceRequest] r
INNER JOIN [dbo].[EmployeeInformation] emp ON emp.[Id] = r.[IdEmployee]
LEFT JOIN [dbo].[LeaveType] lt ON lt.[LeaveTypeId] = r.[LeaveTypeId]
WHERE r.[IsDeleted] = 0;
GO

CREATE OR ALTER VIEW [dbo].[vw_AttendancePeriodDetail] AS
SELECT p.*
FROM [dbo].[AttendancePeriod] p
WHERE p.[IsDeleted] = 0;
GO

CREATE OR ALTER VIEW [dbo].[vw_EmployeeWorkRegimeDetail] AS
SELECT er.*, emp.[DisplayName] AS [EmployeeName], wr.[RegimeCode], wr.[DisplayName] AS [RegimeName], wr.[StandardHoursPerDay], wr.[StandardDaysPerMonth]
FROM [dbo].[EmployeeWorkRegime] er
INNER JOIN [dbo].[EmployeeInformation] emp ON emp.[Id] = er.[IdEmployee]
INNER JOIN [dbo].[WorkRegime] wr ON wr.[Id] = er.[WorkRegimeId]
WHERE er.[IsDeleted] = 0;
GO

CREATE OR ALTER VIEW [dbo].[vw_EmployeeLeaveBalanceDetail] AS
SELECT lb.*, emp.[DisplayName] AS [EmployeeName], lt.[DisplayName] AS [LeaveTypeName]
FROM [dbo].[EmployeeLeaveBalance] lb
INNER JOIN [dbo].[EmployeeInformation] emp ON emp.[Id] = lb.[IdEmployee]
INNER JOIN [dbo].[LeaveType] lt ON lt.[LeaveTypeId] = lb.[LeaveTypeId]
WHERE lb.[IsDeleted] = 0;
GO

CREATE OR ALTER VIEW [dbo].[vw_EmployeeFamilyDetail] AS
SELECT f.*, emp.[DisplayName] AS [EmployeeName]
FROM [dbo].[EmployeeFamily] f
INNER JOIN [dbo].[EmployeeInformation] emp ON emp.[Id] = f.[IdEmployee]
WHERE f.[IsDeleted] = 0;
GO

CREATE OR ALTER VIEW [dbo].[vw_EmployeeBankAccountDetail] AS
SELECT b.*, emp.[DisplayName] AS [EmployeeName]
FROM [dbo].[EmployeeBankAccount] b
INNER JOIN [dbo].[EmployeeInformation] emp ON emp.[Id] = b.[IdEmployee]
WHERE b.[IsDeleted] = 0;
GO

CREATE OR ALTER VIEW [dbo].[vw_EmployeeRequiredDocumentDetail] AS
SELECT d.*, emp.[DisplayName] AS [EmployeeName],
       CAST(CASE WHEN d.[SubmittedDate] IS NULL AND d.[Status] NOT IN ('Verified', 'Waived') AND d.[DueDate] < CAST(GETDATE() AS DATE) THEN 1 ELSE 0 END AS BIT) AS [IsOverdue]
FROM [dbo].[EmployeeRequiredDocument] d
INNER JOIN [dbo].[EmployeeInformation] emp ON emp.[Id] = d.[IdEmployee]
WHERE d.[IsDeleted] = 0;
GO

CREATE OR ALTER VIEW [dbo].[vw_EmployeeProbationEvaluationDetail] AS
SELECT pe.*, emp.[DisplayName] AS [EmployeeName], ev.[DisplayName] AS [EvaluatorName]
FROM [dbo].[EmployeeProbationEvaluation] pe
INNER JOIN [dbo].[EmployeeInformation] emp ON emp.[Id] = pe.[IdEmployee]
INNER JOIN [dbo].[EmployeeInformation] ev  ON ev.[Id]  = pe.[EvaluatorId]
WHERE pe.[IsDeleted] = 0;
GO

-- ============================================================================
-- PHÂN QUYỀN 7 SQL SERVER ROLES CHO CÁC BẢNG & VIEW MỚI (A1 - A6)
-- ============================================================================
-- Thêm mới: chỉ cấp hoặc từ chối quyền khi đối tượng tồn tại, tránh lỗi dây chuyền.
IF OBJECT_ID(N'[dbo].[EmployeeViolationEvidence]') IS NOT NULL GRANT SELECT, INSERT, UPDATE, DELETE ON [dbo].[EmployeeViolationEvidence]   TO [db_hrm_sysadmin], [db_hrm_hr_manager];
IF OBJECT_ID(N'[dbo].[EmployeeViolationEvidence]') IS NOT NULL GRANT SELECT, INSERT                 ON [dbo].[EmployeeViolationEvidence]   TO [db_hrm_dept_manager], [db_hrm_team_lead];
IF OBJECT_ID(N'[dbo].[EmployeeViolationEvidence]') IS NOT NULL GRANT SELECT                         ON [dbo].[EmployeeViolationEvidence]   TO [db_hrm_employee], [db_hrm_auditor], [db_hrm_payroll_officer];

IF OBJECT_ID(N'[dbo].[EmployeeViolationAppeal]') IS NOT NULL GRANT SELECT, INSERT, UPDATE, DELETE ON [dbo].[EmployeeViolationAppeal]     TO [db_hrm_sysadmin], [db_hrm_hr_manager];
IF OBJECT_ID(N'[dbo].[EmployeeViolationAppeal]') IS NOT NULL GRANT SELECT, INSERT, UPDATE         ON [dbo].[EmployeeViolationAppeal]     TO [db_hrm_dept_manager], [db_hrm_employee];
IF OBJECT_ID(N'[dbo].[EmployeeViolationAppeal]') IS NOT NULL GRANT SELECT                         ON [dbo].[EmployeeViolationAppeal]     TO [db_hrm_team_lead], [db_hrm_auditor], [db_hrm_payroll_officer];

IF OBJECT_ID(N'[dbo].[AttendancePeriod]') IS NOT NULL GRANT SELECT, INSERT, UPDATE, DELETE ON [dbo].[AttendancePeriod]            TO [db_hrm_sysadmin], [db_hrm_hr_manager], [db_hrm_payroll_officer];
IF OBJECT_ID(N'[dbo].[AttendancePeriod]') IS NOT NULL GRANT SELECT                         ON [dbo].[AttendancePeriod]            TO [db_hrm_dept_manager], [db_hrm_team_lead], [db_hrm_employee], [db_hrm_auditor];

IF OBJECT_ID(N'[dbo].[AttendanceRequest]') IS NOT NULL GRANT SELECT, INSERT, UPDATE, DELETE ON [dbo].[AttendanceRequest]           TO [db_hrm_sysadmin], [db_hrm_hr_manager];
IF OBJECT_ID(N'[dbo].[AttendanceRequest]') IS NOT NULL GRANT SELECT, INSERT, UPDATE         ON [dbo].[AttendanceRequest]           TO [db_hrm_dept_manager], [db_hrm_team_lead], [db_hrm_employee];
IF OBJECT_ID(N'[dbo].[AttendanceRequest]') IS NOT NULL GRANT SELECT                         ON [dbo].[AttendanceRequest]           TO [db_hrm_payroll_officer], [db_hrm_auditor];

IF OBJECT_ID(N'[dbo].[WorkRegime]') IS NOT NULL GRANT SELECT, INSERT, UPDATE, DELETE ON [dbo].[WorkRegime]                  TO [db_hrm_sysadmin], [db_hrm_hr_manager];
IF OBJECT_ID(N'[dbo].[WorkRegime]') IS NOT NULL GRANT SELECT                         ON [dbo].[WorkRegime]                  TO [db_hrm_payroll_officer], [db_hrm_dept_manager], [db_hrm_team_lead], [db_hrm_employee], [db_hrm_auditor];

IF OBJECT_ID(N'[dbo].[EmployeeWorkRegime]') IS NOT NULL GRANT SELECT, INSERT, UPDATE, DELETE ON [dbo].[EmployeeWorkRegime]          TO [db_hrm_sysadmin], [db_hrm_hr_manager];
IF OBJECT_ID(N'[dbo].[EmployeeWorkRegime]') IS NOT NULL GRANT SELECT                         ON [dbo].[EmployeeWorkRegime]          TO [db_hrm_payroll_officer], [db_hrm_dept_manager], [db_hrm_team_lead], [db_hrm_employee], [db_hrm_auditor];

IF OBJECT_ID(N'[dbo].[EmployeeLeaveBalance]') IS NOT NULL GRANT SELECT, INSERT, UPDATE, DELETE ON [dbo].[EmployeeLeaveBalance]        TO [db_hrm_sysadmin], [db_hrm_hr_manager], [db_hrm_payroll_officer];
IF OBJECT_ID(N'[dbo].[EmployeeLeaveBalance]') IS NOT NULL GRANT SELECT                         ON [dbo].[EmployeeLeaveBalance]        TO [db_hrm_dept_manager], [db_hrm_team_lead], [db_hrm_employee], [db_hrm_auditor];

IF OBJECT_ID(N'[dbo].[EmployeeFamily]') IS NOT NULL GRANT SELECT, INSERT, UPDATE, DELETE ON [dbo].[EmployeeFamily]              TO [db_hrm_sysadmin], [db_hrm_hr_manager];
IF OBJECT_ID(N'[dbo].[EmployeeFamily]') IS NOT NULL GRANT SELECT, INSERT, UPDATE         ON [dbo].[EmployeeFamily]              TO [db_hrm_employee];
IF OBJECT_ID(N'[dbo].[EmployeeFamily]') IS NOT NULL GRANT SELECT                         ON [dbo].[EmployeeFamily]              TO [db_hrm_payroll_officer], [db_hrm_dept_manager], [db_hrm_auditor];

IF OBJECT_ID(N'[dbo].[EmployeeBankAccount]') IS NOT NULL GRANT SELECT, INSERT, UPDATE, DELETE ON [dbo].[EmployeeBankAccount]         TO [db_hrm_sysadmin], [db_hrm_hr_manager], [db_hrm_payroll_officer];
IF OBJECT_ID(N'[dbo].[EmployeeBankAccount]') IS NOT NULL GRANT SELECT                         ON [dbo].[EmployeeBankAccount]         TO [db_hrm_employee], [db_hrm_auditor];

IF OBJECT_ID(N'[dbo].[EmployeeRequiredDocument]') IS NOT NULL GRANT SELECT, INSERT, UPDATE, DELETE ON [dbo].[EmployeeRequiredDocument]    TO [db_hrm_sysadmin], [db_hrm_hr_manager];
IF OBJECT_ID(N'[dbo].[EmployeeRequiredDocument]') IS NOT NULL GRANT SELECT, INSERT                 ON [dbo].[EmployeeRequiredDocument]    TO [db_hrm_employee];
IF OBJECT_ID(N'[dbo].[EmployeeRequiredDocument]') IS NOT NULL GRANT SELECT                         ON [dbo].[EmployeeRequiredDocument]    TO [db_hrm_dept_manager], [db_hrm_auditor];

IF OBJECT_ID(N'[dbo].[EmployeeProbationEvaluation]') IS NOT NULL GRANT SELECT, INSERT, UPDATE, DELETE ON [dbo].[EmployeeProbationEvaluation] TO [db_hrm_sysadmin], [db_hrm_hr_manager];
IF OBJECT_ID(N'[dbo].[EmployeeProbationEvaluation]') IS NOT NULL GRANT SELECT, INSERT, UPDATE         ON [dbo].[EmployeeProbationEvaluation] TO [db_hrm_dept_manager], [db_hrm_team_lead];
IF OBJECT_ID(N'[dbo].[EmployeeProbationEvaluation]') IS NOT NULL GRANT SELECT                         ON [dbo].[EmployeeProbationEvaluation] TO [db_hrm_employee], [db_hrm_auditor];

IF OBJECT_ID(N'[dbo].[vw_EmployeeViolationEvidenceDetail]') IS NOT NULL GRANT SELECT ON [dbo].[vw_EmployeeViolationEvidenceDetail]   TO [db_hrm_sysadmin], [db_hrm_hr_manager], [db_hrm_payroll_officer], [db_hrm_dept_manager], [db_hrm_team_lead], [db_hrm_employee], [db_hrm_auditor];
IF OBJECT_ID(N'[dbo].[vw_EmployeeViolationAppealDetail]') IS NOT NULL GRANT SELECT ON [dbo].[vw_EmployeeViolationAppealDetail]     TO [db_hrm_sysadmin], [db_hrm_hr_manager], [db_hrm_payroll_officer], [db_hrm_dept_manager], [db_hrm_team_lead], [db_hrm_employee], [db_hrm_auditor];
IF OBJECT_ID(N'[dbo].[vw_AttendanceRequestDetail]') IS NOT NULL GRANT SELECT ON [dbo].[vw_AttendanceRequestDetail]           TO [db_hrm_sysadmin], [db_hrm_hr_manager], [db_hrm_payroll_officer], [db_hrm_dept_manager], [db_hrm_team_lead], [db_hrm_employee], [db_hrm_auditor];
IF OBJECT_ID(N'[dbo].[vw_AttendancePeriodDetail]') IS NOT NULL GRANT SELECT ON [dbo].[vw_AttendancePeriodDetail]            TO [db_hrm_sysadmin], [db_hrm_hr_manager], [db_hrm_payroll_officer], [db_hrm_dept_manager], [db_hrm_team_lead], [db_hrm_employee], [db_hrm_auditor];
IF OBJECT_ID(N'[dbo].[vw_EmployeeWorkRegimeDetail]') IS NOT NULL GRANT SELECT ON [dbo].[vw_EmployeeWorkRegimeDetail]          TO [db_hrm_sysadmin], [db_hrm_hr_manager], [db_hrm_payroll_officer], [db_hrm_dept_manager], [db_hrm_team_lead], [db_hrm_employee], [db_hrm_auditor];
IF OBJECT_ID(N'[dbo].[vw_EmployeeLeaveBalanceDetail]') IS NOT NULL GRANT SELECT ON [dbo].[vw_EmployeeLeaveBalanceDetail]        TO [db_hrm_sysadmin], [db_hrm_hr_manager], [db_hrm_payroll_officer], [db_hrm_dept_manager], [db_hrm_team_lead], [db_hrm_employee], [db_hrm_auditor];
IF OBJECT_ID(N'[dbo].[vw_EmployeeFamilyDetail]') IS NOT NULL GRANT SELECT ON [dbo].[vw_EmployeeFamilyDetail]              TO [db_hrm_sysadmin], [db_hrm_hr_manager], [db_hrm_payroll_officer], [db_hrm_dept_manager], [db_hrm_employee], [db_hrm_auditor];
IF OBJECT_ID(N'[dbo].[vw_EmployeeBankAccountDetail]') IS NOT NULL GRANT SELECT ON [dbo].[vw_EmployeeBankAccountDetail]         TO [db_hrm_sysadmin], [db_hrm_hr_manager], [db_hrm_payroll_officer], [db_hrm_employee], [db_hrm_auditor];
IF OBJECT_ID(N'[dbo].[vw_EmployeeRequiredDocumentDetail]') IS NOT NULL GRANT SELECT ON [dbo].[vw_EmployeeRequiredDocumentDetail]    TO [db_hrm_sysadmin], [db_hrm_hr_manager], [db_hrm_dept_manager], [db_hrm_employee], [db_hrm_auditor];
IF OBJECT_ID(N'[dbo].[vw_EmployeeProbationEvaluationDetail]') IS NOT NULL GRANT SELECT ON [dbo].[vw_EmployeeProbationEvaluationDetail] TO [db_hrm_sysadmin], [db_hrm_hr_manager], [db_hrm_dept_manager], [db_hrm_team_lead], [db_hrm_employee], [db_hrm_auditor];
GO

SET NOEXEC OFF;
GO

-- Thêm mới: xóa các thủ tục tạm vì đã hoàn tất nâng cấp.
DROP PROCEDURE IF EXISTS #ContellationEnsureColumns;
DROP PROCEDURE IF EXISTS #ContellationEnsureForeignKey;
DROP PROCEDURE IF EXISTS #ContellationEnsureIndex;
DROP PROCEDURE IF EXISTS #ContellationEnsureKey;
GO

-- Thêm mới: Tạo hồ sơ nhân viên mẫu tương ứng với tài khoản nv001 để kiểm thử giao diện; không ghi đè hồ sơ đã có.
USE [HRM];
GO
INSERT INTO [dbo].[EmployeeInformation] ([Id], [UserId], [DisplayName], [CompanyId], [HireDate], [EmploymentStatus])
SELECT N'NV001', u.[UserId], N'Nguyễn Văn An', 'CMP_AB', '2026-01-01', 'Active'
FROM [UserManagement].[dbo].[Users] u
WHERE u.[Username] = N'nv001' AND u.[EmployeeId] = 'NV001' AND u.[IsDeleted] = 0
  AND NOT EXISTS (SELECT 1 FROM [dbo].[EmployeeInformation] e WHERE e.[Id] = 'NV001');
GO

-- ============================================================================
-- Thêm mới: Bổ sung CompanyId vào các View đọc cũ, đặt sau bước thêm cột CompanyId để script chạy được trên CSDL mới.
CREATE OR ALTER VIEW [dbo].[vw_EmployeeProfile]
AS
SELECT
    e.[Id]             AS [IdEmployee],
    e.[CompanyId], -- Thêm mới: Trả CompanyId của nhân viên để API lọc hồ sơ theo phạm vi công ty.
    e.[UserId],
    e.[DisplayName],
    e.[Birthday],
    e.[Gender],
    e.[CitizenId],
    e.[TaxCode],
    e.[SocialInsuranceNo],
    e.[DependentCount],
    e.[HireDate],
    e.[EmploymentStatus],
    e.[IdDepartment],
    dep.[DisplayName]  AS [DepartmentName],
    dep.[ParentDepartmentId],
    e.[IdPosition],
    pos.[DisplayName]  AS [PositionName],
    pos.[JobTitle],
    pos.[HierarchyLevel] AS [PositionLevel],
    e.[IdLevelSalary],
    ls.[DisplayName]   AS [LevelSalaryName],
    e.[DirectManagerId],
    mgr.[DisplayName]  AS [DirectManagerName],
    ct.[PersonalPhone],
    ct.[WorkPhone],
    ct.[PersonalEmail],
    ct.[WorkEmail],
    ct.[EmergencyContactName],
    ct.[EmergencyPhone],
    ad.[AddressTypeName] AS [PrimaryAddressType],
    ad.[FullAddress]     AS [PrimaryAddress]
FROM [dbo].[EmployeeInformation] e
LEFT JOIN [dbo].[Department] dep      ON dep.[Id] = e.[IdDepartment]
LEFT JOIN [dbo].[CompanyPosition] pos ON pos.[Id] = e.[IdPosition]
LEFT JOIN [dbo].[LevelSalary] ls      ON ls.[Id] = e.[IdLevelSalary]
LEFT JOIN [dbo].[EmployeeInformation] mgr ON mgr.[Id] = e.[DirectManagerId]
OUTER APPLY (
    SELECT TOP 1 c.[PersonalPhone], c.[WorkPhone], c.[PersonalEmail], c.[WorkEmail], c.[EmergencyContactName], c.[EmergencyPhone]
    FROM [dbo].[EmployeeContact] c
    WHERE c.[IdEmployee] = e.[Id] AND c.[IsDeleted] = 0
    ORDER BY c.[IsPrimary] DESC, c.[ContactId] ASC
) ct
OUTER APPLY (
    SELECT TOP 1 v.[AddressTypeName], v.[FullAddress]
    FROM [dbo].[vw_EmployeeAddressDetail] v
    WHERE v.[IdEmployee] = e.[Id]
    ORDER BY v.[IsPrimary] DESC, v.[AddressId] ASC
) ad
WHERE e.[IsDeleted] = 0;
GO

CREATE OR ALTER VIEW [dbo].[vw_AttendanceDetail]
AS
SELECT
    a.[AttendanceId],
    ISNULL(a.[CompanyId], e.[CompanyId]) AS [CompanyId], -- Thêm mới: Trả CompanyId để API lọc chấm công theo phạm vi công ty.
    a.[WorkDate],
    a.[IdEmployee],
    e.[DisplayName]   AS [EmployeeName],
    e.[IdDepartment],
    dep.[DisplayName] AS [DepartmentName],
    a.[ShiftId],
    ws.[ShiftCode],
    ws.[ShiftName],
    ws.[ShiftTypeId],
    ws.[ShiftTypeName],
    ws.[SegmentTimes] AS [ShiftSegmentTimes],
    a.[CheckInTime],
    a.[CheckOutTime],
    a.[CheckInMethod],
    a.[LateMinutes],
    a.[EarlyLeaveMinutes],
    a.[WorkedHours],
    a.[OvertimeHours],
    a.[OvertimeType],
    a.[NightHours],
    a.[WorkDayEarned],
    a.[AttendanceStatus],
    a.[Note]
FROM [dbo].[AttendanceLog] a
INNER JOIN [dbo].[EmployeeInformation] e ON e.[Id] = a.[IdEmployee]
LEFT JOIN [dbo].[Department] dep         ON dep.[Id] = e.[IdDepartment]
INNER JOIN [dbo].[vw_WorkShiftDetail] ws ON ws.[ShiftId] = a.[ShiftId];
GO

CREATE OR ALTER VIEW [dbo].[vw_TodoTaskDetail]
AS
SELECT
    t.[TaskId],
    t.[CompanyId], -- Thêm mới: Trả CompanyId của nhiệm vụ để API lọc theo phạm vi công ty.
    t.[TaskCode],
    t.[Title],
    t.[ParentTaskId],
    pt.[TaskCode]      AS [ParentTaskCode],
    pt.[Title]         AS [ParentTaskTitle],
    t.[HierarchyLevel],
    t.[Priority],
    t.[Weight],
    t.[Status],
    CASE t.[Status]
        -- Sửa: Thống nhất tên trạng thái công việc tiếng Việt.
        WHEN 'Assigned'  THEN N'Đã giao'
        WHEN 'Testing'   THEN N'Đang kiểm thử' -- Sửa: Thống nhất tên trạng thái.
        WHEN 'Completed' THEN N'Hoàn thành'
    END                AS [StatusName],
    t.[AssignedByEmployeeId],
    ab.[DisplayName]   AS [AssignedByName],
    t.[AssignedToEmployeeId],
    asn.[DisplayName]   AS [AssignedToName],
    t.[AssignedDepartmentId],
    dep.[DisplayName]  AS [AssignedDepartmentName],
    t.[TesterEmployeeId],
    te.[DisplayName]   AS [TesterName],
    t.[TestedAt],
    t.[TestResult],
    t.[Score10],
    t.[StarRating],
    t.[EvaluatedByEmployeeId],
    ev.[DisplayName]   AS [EvaluatedByName],
    t.[EvaluatedAt],
    t.[EvaluationComment],
    t.[StartDate],
    t.[DueDate],
    t.[CompletedAt],
    CASE WHEN t.[Status] = 'Completed' AND t.[DueDate] IS NOT NULL AND t.[CompletedAt] > t.[DueDate] THEN CAST(1 AS BIT) ELSE CAST(0 AS BIT) END AS [IsLate],
    t.[UpdateBy], -- Thêm mới: Trả thêm cột UpdateBy theo ánh xạ DTO.
    t.[UpdateTime], -- Thêm mới: Trả thêm cột UpdateTime theo ánh xạ DTO.
    t.[IsDeleted], -- Thêm mới: Trả thêm cột IsDeleted theo ánh xạ DTO.
    t.[Description] -- Thêm mới: Trả thêm cột Description theo ánh xạ DTO.
FROM [dbo].[TodoTask] t
LEFT JOIN [dbo].[TodoTask] pt             ON pt.[TaskId] = t.[ParentTaskId]
LEFT JOIN [dbo].[EmployeeInformation] ab  ON ab.[Id] = t.[AssignedByEmployeeId]
LEFT JOIN [dbo].[EmployeeInformation] asn ON asn.[Id] = t.[AssignedToEmployeeId]
LEFT JOIN [dbo].[Department] dep          ON dep.[Id] = t.[AssignedDepartmentId]
LEFT JOIN [dbo].[EmployeeInformation] te  ON te.[Id] = t.[TesterEmployeeId]
LEFT JOIN [dbo].[EmployeeInformation] ev  ON ev.[Id] = t.[EvaluatedByEmployeeId]
WHERE t.[IsDeleted] = 0;
GO

CREATE OR ALTER VIEW [dbo].[vw_EmployeeKpiDetail]
AS
SELECT
    k.[KpiSummaryId],
    ISNULL(k.[CompanyId], e.[CompanyId]) AS [CompanyId], -- Thêm mới: Trả CompanyId để API lọc KPI theo phạm vi công ty.
    k.[PeriodId],
    pp.[YearNum],
    pp.[MonthNum],
    pp.[FromDate],
    pp.[ToDate],
    k.[IdEmployee],
    e.[DisplayName]   AS [EmployeeName],
    e.[IdDepartment],
    dep.[DisplayName] AS [DepartmentName],
    k.[TotalTasks],
    k.[CompletedTasks],
    k.[OnTimeTasks],
    k.[TotalWeight],
    k.[KpiScore10],
    k.[KpiStar5],
    k.[KpiGrade],
    k.[KpiBonusRate],
    k.[KpiBonusAmount],
    k.[CalculatedAt]
FROM [dbo].[EmployeeKpiSummary] k
INNER JOIN [dbo].[PayrollPeriod] pp      ON pp.[PeriodId] = k.[PeriodId]
INNER JOIN [dbo].[EmployeeInformation] e ON e.[Id] = k.[IdEmployee]
LEFT JOIN [dbo].[Department] dep         ON dep.[Id] = e.[IdDepartment];
GO

CREATE OR ALTER VIEW [dbo].[vw_PayrollSummary]
AS
SELECT
    p.[Id]             AS [PayId],
    ISNULL(p.[CompanyId], e.[CompanyId]) AS [CompanyId], -- Thêm mới: Trả CompanyId để API lọc bảng lương theo phạm vi công ty.
    p.[PeriodId],
    pp.[YearNum],
    pp.[MonthNum],
    pp.[Status]        AS [PeriodStatus],
    p.[IdEmployee],
    e.[DisplayName]    AS [EmployeeName],
    e.[IdDepartment],
    dep.[DisplayName]  AS [DepartmentName],
    e.[IdPosition],
    pos.[DisplayName]  AS [PositionName],
    p.[BaseSalary],
    p.[InsuranceSalary],
    p.[TotalWorkDay],
    p.[ActualBasePay],
    p.[OvertimePay],
    p.[Allowance],
    p.[NonTaxableAllowance],
    p.[Bonus],
    p.[KpiBonus],
    k.[KpiScore10],
    k.[KpiStar5],
    k.[KpiGrade],
    p.[GrossSalary],
    p.[SocialInsurance],
    p.[HealthInsurance],
    p.[UnemploymentInsurance],
    p.[EmployerSocialInsurance],
    p.[EmployerHealthInsurance],
    p.[EmployerUnemploymentIns],
    p.[PersonalDeduction],
    p.[DependentDeduction],
    p.[TaxableIncome],
    p.[PIT],
    p.[OtherDeduction],
    p.[NetSalary],
    p.[PayrollStatus],
    p.[Date]
FROM [dbo].[Pay] p
INNER JOIN [dbo].[EmployeeInformation] e  ON e.[Id] = p.[IdEmployee]
LEFT JOIN [dbo].[Department] dep          ON dep.[Id] = e.[IdDepartment]
LEFT JOIN [dbo].[CompanyPosition] pos     ON pos.[Id] = e.[IdPosition]
LEFT JOIN [dbo].[PayrollPeriod] pp        ON pp.[PeriodId] = p.[PeriodId]
LEFT JOIN [dbo].[EmployeeKpiSummary] k    ON k.[PeriodId] = p.[PeriodId] AND k.[IdEmployee] = p.[IdEmployee]
WHERE ISNULL(p.[IsDeleted], 0) = 0;
GO

CREATE OR ALTER VIEW [dbo].[vw_ChatMessageDetail]
AS
SELECT
    m.[MessageId],
    c.[CompanyId], -- Thêm mới: Trả CompanyId của hội thoại để API lọc tin nhắn theo phạm vi công ty.
    m.[ConversationId],
    c.[ConversationType],
    c.[Title]          AS [ConversationTitle],
    c.[IdDepartment],
    c.[TaskId],
    m.[SenderEmployeeId],
    se.[DisplayName]   AS [SenderName],
    m.[MessageType],
    CASE WHEN m.[IsRecalled] = 1 THEN N'[Tin nhắn đã được thu hồi]' ELSE m.[Content] END AS [Content],
    m.[ReplyToMessageId],
    m.[IsEdited],
    m.[IsRecalled],
    m.[SentAt],
    m.[EditedAt],
    ISNULL(att.[AttachmentCount], 0) AS [AttachmentCount],
    att.[AttachmentNames],
    lm.[LastMessageAt]
FROM [dbo].[ChatMessage] m
INNER JOIN [dbo].[ChatConversation] c     ON c.[ConversationId] = m.[ConversationId]
INNER JOIN [dbo].[EmployeeInformation] se ON se.[Id] = m.[SenderEmployeeId]
OUTER APPLY (
    SELECT COUNT(*) AS [AttachmentCount],
           STRING_AGG(CAST(x.[FileName] AS NVARCHAR(MAX)), N'; ') AS [AttachmentNames]
    FROM [dbo].[ChatAttachment] x
    WHERE x.[MessageId] = m.[MessageId]
) att
OUTER APPLY (
    SELECT MAX(m2.[SentAt]) AS [LastMessageAt]
    FROM [dbo].[ChatMessage] m2
    WHERE m2.[ConversationId] = m.[ConversationId]
) lm;
GO

CREATE OR ALTER VIEW [dbo].[vw_EmployeeAddressDetail]
AS
SELECT
    a.[AddressId],
    e.[CompanyId], -- Thêm mới: Trả CompanyId của nhân viên để API lọc địa chỉ theo phạm vi công ty.
    a.[IdEmployee],
    e.[DisplayName]  AS [EmployeeName],
    a.[AddressType],
    CASE a.[AddressType]
        WHEN 'Permanent' THEN N'Thường trú'
        WHEN 'Temporary' THEN N'Tạm trú'
        WHEN 'Hometown'  THEN N'Quê quán'
    END              AS [AddressTypeName],
    a.[StreetAddress],
    w.[Id]           AS [WardId],
    w.[Code]         AS [WardCode],
    w.[Name]         AS [WardName],
    d.[Id]           AS [DistrictId],
    d.[Code]         AS [DistrictCode],
    d.[Name]         AS [DistrictName],
    p.[Id]           AS [ProvinceId],
    p.[Code]         AS [ProvinceCode],
    p.[Name]         AS [ProvinceName],
    CONCAT(a.[StreetAddress], N', ', w.[Name], N', ', d.[Name], N', ', p.[Name]) AS [FullAddress],
    a.[IsPrimary],
    a.[CreateTime]
FROM [dbo].[EmployeeAddress] a
INNER JOIN [dbo].[EmployeeInformation] e ON e.[Id] = a.[IdEmployee]
INNER JOIN [dbo].[VnWard] w     ON w.[Id] = a.[WardId]
INNER JOIN [dbo].[VnDistrict] d ON d.[Id] = w.[DistrictId]
INNER JOIN [dbo].[VnProvince] p ON p.[Id] = d.[ProvinceId];
GO

-- Thêm mới: Đồng bộ CompanyId của dữ liệu phát sinh theo công ty của nhân viên (sửa các dòng cũ bị mặc định 'CMP_A'),
-- chạy lại nhiều lần vẫn an toàn vì chỉ cập nhật dòng lệch.
-- ============================================================================
UPDATE x SET x.[CompanyId] = e.[CompanyId] FROM [dbo].[AttendanceLog] x INNER JOIN [dbo].[EmployeeInformation] e ON e.[Id] = x.[IdEmployee] WHERE x.[CompanyId] <> e.[CompanyId];
UPDATE x SET x.[CompanyId] = e.[CompanyId] FROM [dbo].[EmployeeKpiSummary] x INNER JOIN [dbo].[EmployeeInformation] e ON e.[Id] = x.[IdEmployee] WHERE x.[CompanyId] <> e.[CompanyId];
UPDATE x SET x.[CompanyId] = e.[CompanyId] FROM [dbo].[Pay] x INNER JOIN [dbo].[EmployeeInformation] e ON e.[Id] = x.[IdEmployee] WHERE x.[CompanyId] <> e.[CompanyId];
UPDATE x SET x.[CompanyId] = e.[CompanyId] FROM [dbo].[EmployeeShiftSchedule] x INNER JOIN [dbo].[EmployeeInformation] e ON e.[Id] = x.[IdEmployee] WHERE x.[CompanyId] <> e.[CompanyId];
GO

