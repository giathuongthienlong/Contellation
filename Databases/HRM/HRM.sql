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


-- Thêm mới: Danh mục hành chính 2 cấp áp dụng từ 01/07/2025 (Tỉnh/Thành phố -> Phường/Xã/Đặc khu).
-- Tách bảng riêng vì mã hành chính mới có thể trùng mã cũ nhưng mang ý nghĩa khác.
-- Các bảng [VnProvince], [VnDistrict], [VnWard] được giữ làm danh mục cũ để đọc địa chỉ đã lưu trước đây.
IF OBJECT_ID(N'[dbo].[VnProvince2025]', N'U') IS NULL
BEGIN
    -- Thêm mới: Lưu 34 Tỉnh/Thành phố theo địa giới mới.
    CREATE TABLE [dbo].[VnProvince2025] (
        [Id]                 INT           IDENTITY(1,1) NOT NULL,
        [Code]               VARCHAR(3)    NOT NULL,
        [Name]               NVARCHAR(100) NOT NULL,
        [AdministrativeType] NVARCHAR(30)  NOT NULL,
        CONSTRAINT [PK_VnProvince2025] PRIMARY KEY CLUSTERED ([Id] ASC),
        CONSTRAINT [UQ_VnProvince2025_Code] UNIQUE ([Code])
    );
END
GO
-- Thêm mới: Lưu Phường/Xã/Đặc khu trực thuộc trực tiếp Tỉnh/Thành phố, không còn cấp Quận/Huyện.
IF OBJECT_ID(N'[dbo].[VnWard2025]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[VnWard2025] (
        [Id]         INT           IDENTITY(1,1) NOT NULL,
        [ProvinceId] INT           NOT NULL,
        [Code]       VARCHAR(6)    NOT NULL,
        [Name]       NVARCHAR(100) NOT NULL,
        CONSTRAINT [PK_VnWard2025] PRIMARY KEY CLUSTERED ([Id] ASC),
        CONSTRAINT [UQ_VnWard2025_Code] UNIQUE ([Code])
    );
END
GO
-- Thêm mới: Khôi phục khóa ngoại và index của danh mục mới nếu còn thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'VnWard2025', @Column=N'ProvinceId', @RefTable=N'VnProvince2025', @RefColumn=N'Id', @Constraint=N'FK_VnWard2025_Province';
EXEC #ContellationEnsureIndex @Table=N'VnWard2025', @Index=N'IX_VnWard2025_ProvinceId', @Sql=N'CREATE NONCLUSTERED INDEX [IX_VnWard2025_ProvinceId] ON [dbo].[VnWard2025] ([ProvinceId]);';
GO
-- Thêm mới: Đánh dấu ba bảng cũ là danh mục lịch sử bằng mô tả mở rộng, không sửa dữ liệu bên trong.
DECLARE @LegacyTables TABLE ([Name] SYSNAME NOT NULL);
INSERT INTO @LegacyTables ([Name]) VALUES (N'VnProvince'), (N'VnDistrict'), (N'VnWard');
DECLARE @LegacyTable SYSNAME;
DECLARE legacy_cursor CURSOR LOCAL FAST_FORWARD FOR SELECT [Name] FROM @LegacyTables;
OPEN legacy_cursor;
FETCH NEXT FROM legacy_cursor INTO @LegacyTable;
WHILE @@FETCH_STATUS = 0
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM sys.extended_properties
        WHERE [class] = 1 AND [major_id] = OBJECT_ID(N'dbo.' + QUOTENAME(@LegacyTable))
          AND [minor_id] = 0 AND [name] = N'ContellationLegacyAdministrativeData')
        EXEC sys.sp_addextendedproperty
            @name = N'ContellationLegacyAdministrativeData',
            @value = N'Địa giới 3 cấp trước 01/07/2025; giữ lại để đọc địa chỉ cũ.',
            @level0type = N'SCHEMA', @level0name = N'dbo',
            @level1type = N'TABLE', @level1name = @LegacyTable;
    FETCH NEXT FROM legacy_cursor INTO @LegacyTable;
END
CLOSE legacy_cursor;
DEALLOCATE legacy_cursor;
GO
-- Thêm mới: Địa chỉ mới dùng [Ward2025Id]; địa chỉ cũ tiếp tục dùng [WardId] như trước.
IF COL_LENGTH(N'dbo.EmployeeAddress', N'Ward2025Id') IS NULL
    ALTER TABLE [dbo].[EmployeeAddress] ADD [Ward2025Id] INT NULL;
GO
-- Sửa: Cho phép [WardId] nhận NULL đối với địa chỉ theo mô hình mới; giữ nguyên mọi giá trị cũ.
IF EXISTS (SELECT 1 FROM sys.columns WHERE [object_id] = OBJECT_ID(N'dbo.EmployeeAddress') AND [name] = N'WardId' AND [is_nullable] = 0)
BEGIN
    BEGIN TRY
        BEGIN TRANSACTION;
        DECLARE @WardType NVARCHAR(128), @FkDrop NVARCHAR(MAX) = N'', @FkCreate NVARCHAR(MAX) = N'';
        SELECT @WardType = CASE
            WHEN t.[name] IN (N'int', N'bigint', N'smallint', N'tinyint') THEN UPPER(t.[name])
            ELSE NULL END
        FROM sys.columns c
        INNER JOIN sys.types t ON t.[user_type_id] = c.[user_type_id]
        WHERE c.[object_id] = OBJECT_ID(N'dbo.EmployeeAddress') AND c.[name] = N'WardId';
        IF @WardType IS NULL
            THROW 51010, N'[EmployeeAddress].[WardId] không phải kiểu số nguyên; không tự thay đổi cột này.', 1;

        -- Giữ lại nguyên định nghĩa các khóa ngoại đang gắn với [WardId], vì SQL Server không cho đổi cột khi còn khóa ngoại.
        IF EXISTS (
            SELECT 1 FROM sys.foreign_key_columns fc
            WHERE fc.[parent_object_id] = OBJECT_ID(N'dbo.EmployeeAddress')
              AND fc.[parent_column_id] = COLUMNPROPERTY(OBJECT_ID(N'dbo.EmployeeAddress'), N'WardId', 'ColumnId')
              AND (SELECT COUNT(*) FROM sys.foreign_key_columns x WHERE x.[constraint_object_id] = fc.[constraint_object_id]) > 1)
            THROW 51011, N'[EmployeeAddress].[WardId] có khóa ngoại nhiều cột; không tự thay đổi cột này.', 1;

        SELECT
            @FkDrop = @FkDrop + N'ALTER TABLE [dbo].[EmployeeAddress] DROP CONSTRAINT ' + QUOTENAME(fk.[name]) + N';',
            @FkCreate = @FkCreate + N'ALTER TABLE [dbo].[EmployeeAddress] '
                + CASE WHEN fk.[is_not_trusted] = 1 THEN N'WITH NOCHECK' ELSE N'WITH CHECK' END
                + N' ADD CONSTRAINT ' + QUOTENAME(fk.[name])
                + N' FOREIGN KEY ([WardId]) REFERENCES ' + QUOTENAME(OBJECT_SCHEMA_NAME(fk.[referenced_object_id]))
                + N'.' + QUOTENAME(OBJECT_NAME(fk.[referenced_object_id]))
                + N' (' + QUOTENAME(rc.[name]) + N')'
                + N' ON DELETE ' + REPLACE(fk.[delete_referential_action_desc], N'_', N' ')
                + N' ON UPDATE ' + REPLACE(fk.[update_referential_action_desc], N'_', N' ')
                + CASE WHEN fk.[is_not_for_replication] = 1 THEN N' NOT FOR REPLICATION' ELSE N'' END + N';'
                + CASE WHEN fk.[is_disabled] = 1
                    THEN N'ALTER TABLE [dbo].[EmployeeAddress] NOCHECK CONSTRAINT ' + QUOTENAME(fk.[name]) + N';'
                    ELSE N'' END
        FROM sys.foreign_keys fk
        INNER JOIN sys.foreign_key_columns fc ON fc.[constraint_object_id] = fk.[object_id]
        INNER JOIN sys.columns rc ON rc.[object_id] = fc.[referenced_object_id] AND rc.[column_id] = fc.[referenced_column_id]
        WHERE fc.[parent_object_id] = OBJECT_ID(N'dbo.EmployeeAddress')
          AND fc.[parent_column_id] = COLUMNPROPERTY(OBJECT_ID(N'dbo.EmployeeAddress'), N'WardId', 'ColumnId');

        IF LEN(@FkDrop) > 0 EXEC sys.sp_executesql @FkDrop;
        DECLARE @AlterWard NVARCHAR(MAX) = N'ALTER TABLE [dbo].[EmployeeAddress] ALTER COLUMN [WardId] ' + @WardType + N' NULL;';
        EXEC sys.sp_executesql @AlterWard;
        IF LEN(@FkCreate) > 0 EXEC sys.sp_executesql @FkCreate;
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END
GO
-- Thêm mới: Bảo đảm địa chỉ mới trỏ tới Phường/Xã mới có thật.
EXEC #ContellationEnsureForeignKey @Table=N'EmployeeAddress', @Column=N'Ward2025Id', @RefTable=N'VnWard2025', @RefColumn=N'Id', @Constraint=N'FK_EmployeeAddress_Ward2025';
GO
-- Thêm mới: Mỗi địa chỉ chỉ tham chiếu một mô hình; không cho phép lưu đồng thời cả hai hoặc bỏ trống cả hai.
IF OBJECT_ID(N'[dbo].[CK_EmployeeAddress_AdministrativeModel]', N'C') IS NULL
    EXEC sys.sp_executesql N'ALTER TABLE [dbo].[EmployeeAddress] WITH CHECK ADD CONSTRAINT [CK_EmployeeAddress_AdministrativeModel]
        CHECK (([WardId] IS NOT NULL AND [Ward2025Id] IS NULL) OR ([WardId] IS NULL AND [Ward2025Id] IS NOT NULL));';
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

-- Thêm mới: Bổ sung Quận/Huyện và Phường/Xã theo mô hình 3 cấp trước 01/07/2025 cho các tỉnh/thành còn thiếu,
-- để mỗi tỉnh đều chọn được địa chỉ 3 cấp. Nguồn dữ liệu: provinces.open-api.vn (API v1).
-- Chỉ chèn bản ghi chưa có; giữ nguyên dữ liệu hiện hữu và dữ liệu người dùng đã chỉnh sửa.
-- Bỏ qua các huyện đảo chưa có dữ liệu Phường/Xã trong nguồn: Huyện Bạch Long Vĩ, Huyện Cồn Cỏ, Huyện Hoàng Sa, Huyện Lý Sơn, Huyện Côn Đảo.
-- Thêm mới: Chèn Quận/Huyện còn thiếu theo mã, không tạo trùng tên trong cùng tỉnh.
INSERT INTO [dbo].[VnDistrict] ([ProvinceId], [Code], [Name])
SELECT p.[Id], src.[Code], src.[Name]
FROM (VALUES
('016', '01', N'Huyện Sóc Sơn'),
('017', '01', N'Huyện Đông Anh'),
('018', '01', N'Huyện Gia Lâm'),
('019', '01', N'Quận Nam Từ Liêm'),
('020', '01', N'Huyện Thanh Trì'),
('021', '01', N'Quận Bắc Từ Liêm'),
('250', '01', N'Huyện Mê Linh'),
('268', '01', N'Quận Hà Đông'),
('269', '01', N'Thị xã Sơn Tây'),
('271', '01', N'Huyện Ba Vì'),
('272', '01', N'Huyện Phúc Thọ'),
('273', '01', N'Huyện Đan Phượng'),
('274', '01', N'Huyện Hoài Đức'),
('275', '01', N'Huyện Quốc Oai'),
('276', '01', N'Huyện Thạch Thất'),
('277', '01', N'Huyện Chương Mỹ'),
('278', '01', N'Huyện Thanh Oai'),
('279', '01', N'Huyện Thường Tín'),
('280', '01', N'Huyện Phú Xuyên'),
('281', '01', N'Huyện Ứng Hòa'),
('282', '01', N'Huyện Mỹ Đức'),
('024', '02', N'Thành phố Hà Giang'),
('026', '02', N'Huyện Đồng Văn'),
('027', '02', N'Huyện Mèo Vạc'),
('028', '02', N'Huyện Yên Minh'),
('029', '02', N'Huyện Quản Bạ'),
('030', '02', N'Huyện Vị Xuyên'),
('031', '02', N'Huyện Bắc Mê'),
('032', '02', N'Huyện Hoàng Su Phì'),
('033', '02', N'Huyện Xín Mần'),
('034', '02', N'Huyện Bắc Quang'),
('035', '02', N'Huyện Quang Bình'),
('040', '04', N'Thành phố Cao Bằng'),
('042', '04', N'Huyện Bảo Lâm'),
('043', '04', N'Huyện Bảo Lạc'),
('045', '04', N'Huyện Hà Quảng'),
('047', '04', N'Huyện Trùng Khánh'),
('048', '04', N'Huyện Hạ Lang'),
('049', '04', N'Huyện Quảng Hòa'),
('051', '04', N'Huyện Hoà An'),
('052', '04', N'Huyện Nguyên Bình'),
('053', '04', N'Huyện Thạch An'),
('058', '06', N'Thành Phố Bắc Kạn'),
('060', '06', N'Huyện Pác Nặm'),
('061', '06', N'Huyện Ba Bể'),
('062', '06', N'Huyện Ngân Sơn'),
('063', '06', N'Huyện Bạch Thông'),
('064', '06', N'Huyện Chợ Đồn'),
('065', '06', N'Huyện Chợ Mới'),
('066', '06', N'Huyện Na Rì'),
('070', '08', N'Thành phố Tuyên Quang'),
('071', '08', N'Huyện Lâm Bình'),
('072', '08', N'Huyện Na Hang'),
('073', '08', N'Huyện Chiêm Hóa'),
('074', '08', N'Huyện Hàm Yên'),
('075', '08', N'Huyện Yên Sơn'),
('076', '08', N'Huyện Sơn Dương'),
('080', '10', N'Thành phố Lào Cai'),
('082', '10', N'Huyện Bát Xát'),
('083', '10', N'Huyện Mường Khương'),
('084', '10', N'Huyện Si Ma Cai'),
('085', '10', N'Huyện Bắc Hà'),
('086', '10', N'Huyện Bảo Thắng'),
('087', '10', N'Huyện Bảo Yên'),
('088', '10', N'Thị xã Sa Pa'),
('089', '10', N'Huyện Văn Bàn'),
('094', '11', N'Thành phố Điện Biên Phủ'),
('095', '11', N'Thị xã Mường Lay'),
('096', '11', N'Huyện Mường Nhé'),
('097', '11', N'Huyện Mường Chà'),
('098', '11', N'Huyện Tủa Chùa'),
('099', '11', N'Huyện Tuần Giáo'),
('100', '11', N'Huyện Điện Biên'),
('101', '11', N'Huyện Điện Biên Đông'),
('102', '11', N'Huyện Mường Ảng'),
('103', '11', N'Huyện Nậm Pồ'),
('105', '12', N'Thành phố Lai Châu'),
('106', '12', N'Huyện Tam Đường'),
('107', '12', N'Huyện Mường Tè'),
('108', '12', N'Huyện Sìn Hồ'),
('109', '12', N'Huyện Phong Thổ'),
('110', '12', N'Huyện Than Uyên'),
('111', '12', N'Huyện Tân Uyên'),
('112', '12', N'Huyện Nậm Nhùn'),
('116', '14', N'Thành phố Sơn La'),
('118', '14', N'Huyện Quỳnh Nhai'),
('119', '14', N'Huyện Thuận Châu'),
('120', '14', N'Huyện Mường La'),
('121', '14', N'Huyện Bắc Yên'),
('122', '14', N'Huyện Phù Yên'),
('123', '14', N'Huyện Mộc Châu'),
('124', '14', N'Huyện Yên Châu'),
('125', '14', N'Huyện Mai Sơn'),
('126', '14', N'Huyện Sông Mã'),
('127', '14', N'Huyện Sốp Cộp'),
('128', '14', N'Huyện Vân Hồ'),
('132', '15', N'Thành phố Yên Bái'),
('133', '15', N'Thị xã Nghĩa Lộ'),
('135', '15', N'Huyện Lục Yên'),
('136', '15', N'Huyện Văn Yên'),
('137', '15', N'Huyện Mù Căng Chải'),
('138', '15', N'Huyện Trấn Yên'),
('139', '15', N'Huyện Trạm Tấu'),
('140', '15', N'Huyện Văn Chấn'),
('141', '15', N'Huyện Yên Bình'),
('148', '17', N'Thành phố Hòa Bình'),
('150', '17', N'Huyện Đà Bắc'),
('152', '17', N'Huyện Lương Sơn'),
('153', '17', N'Huyện Kim Bôi'),
('154', '17', N'Huyện Cao Phong'),
('155', '17', N'Huyện Tân Lạc'),
('156', '17', N'Huyện Mai Châu'),
('157', '17', N'Huyện Lạc Sơn'),
('158', '17', N'Huyện Yên Thủy'),
('159', '17', N'Huyện Lạc Thủy'),
('164', '19', N'Thành phố Thái Nguyên'),
('165', '19', N'Thành phố Sông Công'),
('167', '19', N'Huyện Định Hóa'),
('168', '19', N'Huyện Phú Lương'),
('169', '19', N'Huyện Đồng Hỷ'),
('170', '19', N'Huyện Võ Nhai'),
('171', '19', N'Huyện Đại Từ'),
('172', '19', N'Thành phố Phổ Yên'),
('173', '19', N'Huyện Phú Bình'),
('178', '20', N'Thành phố Lạng Sơn'),
('180', '20', N'Huyện Tràng Định'),
('181', '20', N'Huyện Bình Gia'),
('182', '20', N'Huyện Văn Lãng'),
('183', '20', N'Huyện Cao Lộc'),
('184', '20', N'Huyện Văn Quan'),
('185', '20', N'Huyện Bắc Sơn'),
('186', '20', N'Huyện Hữu Lũng'),
('187', '20', N'Huyện Chi Lăng'),
('188', '20', N'Huyện Lộc Bình'),
('189', '20', N'Huyện Đình Lập'),
('193', '22', N'Thành phố Hạ Long'),
('194', '22', N'Thành phố Móng Cái'),
('195', '22', N'Thành phố Cẩm Phả'),
('196', '22', N'Thành phố Uông Bí'),
('198', '22', N'Huyện Bình Liêu'),
('199', '22', N'Huyện Tiên Yên'),
('200', '22', N'Huyện Đầm Hà'),
('201', '22', N'Huyện Hải Hà'),
('202', '22', N'Huyện Ba Chẽ'),
('203', '22', N'Huyện Vân Đồn'),
('205', '22', N'Thành phố Đông Triều'),
('206', '22', N'Thị xã Quảng Yên'),
('207', '22', N'Huyện Cô Tô'),
('213', '24', N'Thành phố Bắc Giang'),
('215', '24', N'Huyện Yên Thế'),
('216', '24', N'Huyện Tân Yên'),
('217', '24', N'Huyện Lạng Giang'),
('218', '24', N'Huyện Lục Nam'),
('219', '24', N'Huyện Lục Ngạn'),
('220', '24', N'Huyện Sơn Động'),
('222', '24', N'Thị xã Việt Yên'),
('223', '24', N'Huyện Hiệp Hòa'),
('224', '24', N'Thị xã Chũ'),
('227', '25', N'Thành phố Việt Trì'),
('228', '25', N'Thị xã Phú Thọ'),
('230', '25', N'Huyện Đoan Hùng'),
('231', '25', N'Huyện Hạ Hoà'),
('232', '25', N'Huyện Thanh Ba'),
('233', '25', N'Huyện Phù Ninh'),
('234', '25', N'Huyện Yên Lập'),
('235', '25', N'Huyện Cẩm Khê'),
('236', '25', N'Huyện Tam Nông'),
('237', '25', N'Huyện Lâm Thao'),
('238', '25', N'Huyện Thanh Sơn'),
('239', '25', N'Huyện Thanh Thuỷ'),
('240', '25', N'Huyện Tân Sơn'),
('243', '26', N'Thành phố Vĩnh Yên'),
('244', '26', N'Thành phố Phúc Yên'),
('246', '26', N'Huyện Lập Thạch'),
('247', '26', N'Huyện Tam Dương'),
('248', '26', N'Huyện Tam Đảo'),
('249', '26', N'Huyện Bình Xuyên'),
('251', '26', N'Huyện Yên Lạc'),
('252', '26', N'Huyện Vĩnh Tường'),
('253', '26', N'Huyện Sông Lô'),
('256', '27', N'Thành phố Bắc Ninh'),
('258', '27', N'Huyện Yên Phong'),
('259', '27', N'Thị xã Quế Võ'),
('260', '27', N'Huyện Tiên Du'),
('261', '27', N'Thành phố Từ Sơn'),
('262', '27', N'Thị xã Thuận Thành'),
('263', '27', N'Huyện Gia Bình'),
('264', '27', N'Huyện Lương Tài'),
('288', '30', N'Thành phố Hải Dương'),
('290', '30', N'Thành phố Chí Linh'),
('291', '30', N'Huyện Nam Sách'),
('292', '30', N'Thị xã Kinh Môn'),
('293', '30', N'Huyện Kim Thành'),
('294', '30', N'Huyện Thanh Hà'),
('295', '30', N'Huyện Cẩm Giàng'),
('296', '30', N'Huyện Bình Giang'),
('297', '30', N'Huyện Gia Lộc'),
('298', '30', N'Huyện Tứ Kỳ'),
('299', '30', N'Huyện Ninh Giang'),
('300', '30', N'Huyện Thanh Miện'),
('303', '31', N'Quận Hồng Bàng'),
('304', '31', N'Quận Ngô Quyền'),
('305', '31', N'Quận Lê Chân'),
('306', '31', N'Quận Hải An'),
('307', '31', N'Quận Kiến An'),
('308', '31', N'Quận Đồ Sơn'),
('309', '31', N'Quận Dương Kinh'),
('311', '31', N'Thành phố Thuỷ Nguyên'),
('312', '31', N'Quận An Dương'),
('313', '31', N'Huyện An Lão'),
('314', '31', N'Huyện Kiến Thuỵ'),
('315', '31', N'Huyện Tiên Lãng'),
('316', '31', N'Huyện Vĩnh Bảo'),
('317', '31', N'Huyện Cát Hải'),
('323', '33', N'Thành phố Hưng Yên'),
('325', '33', N'Huyện Văn Lâm'),
('326', '33', N'Huyện Văn Giang'),
('327', '33', N'Huyện Yên Mỹ'),
('328', '33', N'Thị xã Mỹ Hào'),
('329', '33', N'Huyện Ân Thi'),
('330', '33', N'Huyện Khoái Châu'),
('331', '33', N'Huyện Kim Động'),
('332', '33', N'Huyện Tiên Lữ'),
('333', '33', N'Huyện Phù Cừ'),
('336', '34', N'Thành phố Thái Bình'),
('338', '34', N'Huyện Quỳnh Phụ'),
('339', '34', N'Huyện Hưng Hà'),
('340', '34', N'Huyện Đông Hưng'),
('341', '34', N'Huyện Thái Thụy'),
('342', '34', N'Huyện Tiền Hải'),
('343', '34', N'Huyện Kiến Xương'),
('344', '34', N'Huyện Vũ Thư'),
('347', '35', N'Thành phố Phủ Lý'),
('349', '35', N'Thị xã Duy Tiên'),
('350', '35', N'Thị xã Kim Bảng'),
('351', '35', N'Huyện Thanh Liêm'),
('352', '35', N'Huyện Bình Lục'),
('353', '35', N'Huyện Lý Nhân'),
('356', '36', N'Thành phố Nam Định'),
('359', '36', N'Huyện Vụ Bản'),
('360', '36', N'Huyện Ý Yên'),
('361', '36', N'Huyện Nghĩa Hưng'),
('362', '36', N'Huyện Nam Trực'),
('363', '36', N'Huyện Trực Ninh'),
('364', '36', N'Huyện Xuân Trường'),
('365', '36', N'Huyện Giao Thủy'),
('366', '36', N'Huyện Hải Hậu'),
('370', '37', N'Thành phố Tam Điệp'),
('372', '37', N'Huyện Nho Quan'),
('373', '37', N'Huyện Gia Viễn'),
('374', '37', N'Thành phố Hoa Lư'),
('375', '37', N'Huyện Yên Khánh'),
('376', '37', N'Huyện Kim Sơn'),
('377', '37', N'Huyện Yên Mô'),
('380', '38', N'Thành phố Thanh Hóa'),
('381', '38', N'Thị xã Bỉm Sơn'),
('382', '38', N'Thành phố Sầm Sơn'),
('384', '38', N'Huyện Mường Lát'),
('385', '38', N'Huyện Quan Hóa'),
('386', '38', N'Huyện Bá Thước'),
('387', '38', N'Huyện Quan Sơn'),
('388', '38', N'Huyện Lang Chánh'),
('389', '38', N'Huyện Ngọc Lặc'),
('390', '38', N'Huyện Cẩm Thủy'),
('391', '38', N'Huyện Thạch Thành'),
('392', '38', N'Huyện Hà Trung'),
('393', '38', N'Huyện Vĩnh Lộc'),
('394', '38', N'Huyện Yên Định'),
('395', '38', N'Huyện Thọ Xuân'),
('396', '38', N'Huyện Thường Xuân'),
('397', '38', N'Huyện Triệu Sơn'),
('398', '38', N'Huyện Thiệu Hóa'),
('399', '38', N'Huyện Hoằng Hóa'),
('400', '38', N'Huyện Hậu Lộc'),
('401', '38', N'Huyện Nga Sơn'),
('402', '38', N'Huyện Như Xuân'),
('403', '38', N'Huyện Như Thanh'),
('404', '38', N'Huyện Nông Cống'),
('406', '38', N'Huyện Quảng Xương'),
('407', '38', N'Thị xã Nghi Sơn'),
('412', '40', N'Thành phố Vinh'),
('414', '40', N'Thị xã Thái Hoà'),
('415', '40', N'Huyện Quế Phong'),
('416', '40', N'Huyện Quỳ Châu'),
('417', '40', N'Huyện Kỳ Sơn'),
('418', '40', N'Huyện Tương Dương'),
('419', '40', N'Huyện Nghĩa Đàn'),
('420', '40', N'Huyện Quỳ Hợp'),
('421', '40', N'Huyện Quỳnh Lưu'),
('422', '40', N'Huyện Con Cuông'),
('423', '40', N'Huyện Tân Kỳ'),
('424', '40', N'Huyện Anh Sơn'),
('425', '40', N'Huyện Diễn Châu'),
('426', '40', N'Huyện Yên Thành'),
('427', '40', N'Huyện Đô Lương'),
('428', '40', N'Huyện Thanh Chương'),
('429', '40', N'Huyện Nghi Lộc'),
('430', '40', N'Huyện Nam Đàn'),
('431', '40', N'Huyện Hưng Nguyên'),
('432', '40', N'Thị xã Hoàng Mai'),
('436', '42', N'Thành phố Hà Tĩnh'),
('437', '42', N'Thị xã Hồng Lĩnh'),
('439', '42', N'Huyện Hương Sơn'),
('440', '42', N'Huyện Đức Thọ'),
('441', '42', N'Huyện Vũ Quang'),
('442', '42', N'Huyện Nghi Xuân'),
('443', '42', N'Huyện Can Lộc'),
('444', '42', N'Huyện Hương Khê'),
('445', '42', N'Huyện Thạch Hà'),
('446', '42', N'Huyện Cẩm Xuyên'),
('447', '42', N'Huyện Kỳ Anh'),
('449', '42', N'Thị xã Kỳ Anh'),
('450', '44', N'Thành Phố Đồng Hới'),
('452', '44', N'Huyện Minh Hóa'),
('453', '44', N'Huyện Tuyên Hóa'),
('454', '44', N'Huyện Quảng Trạch'),
('455', '44', N'Huyện Bố Trạch'),
('456', '44', N'Huyện Quảng Ninh'),
('457', '44', N'Huyện Lệ Thủy'),
('458', '44', N'Thị xã Ba Đồn'),
('461', '45', N'Thành phố Đông Hà'),
('462', '45', N'Thị xã Quảng Trị'),
('464', '45', N'Huyện Vĩnh Linh'),
('465', '45', N'Huyện Hướng Hóa'),
('466', '45', N'Huyện Gio Linh'),
('467', '45', N'Huyện Đa Krông'),
('468', '45', N'Huyện Cam Lộ'),
('469', '45', N'Huyện Triệu Phong'),
('470', '45', N'Huyện Hải Lăng'),
('474', '46', N'Quận Thuận Hóa'),
('475', '46', N'Quận Phú Xuân'),
('476', '46', N'Thị xã Phong Điền'),
('477', '46', N'Huyện Quảng Điền'),
('478', '46', N'Huyện Phú Vang'),
('479', '46', N'Thị xã Hương Thủy'),
('480', '46', N'Thị xã Hương Trà'),
('481', '46', N'Huyện A Lưới'),
('482', '46', N'Huyện Phú Lộc'),
('497', '48', N'Huyện Hòa Vang'),
('502', '49', N'Thành phố Tam Kỳ'),
('503', '49', N'Thành phố Hội An'),
('504', '49', N'Huyện Tây Giang'),
('505', '49', N'Huyện Đông Giang'),
('506', '49', N'Huyện Đại Lộc'),
('507', '49', N'Thị xã Điện Bàn'),
('508', '49', N'Huyện Duy Xuyên'),
('509', '49', N'Huyện Quế Sơn'),
('510', '49', N'Huyện Nam Giang'),
('511', '49', N'Huyện Phước Sơn'),
('512', '49', N'Huyện Hiệp Đức'),
('513', '49', N'Huyện Thăng Bình'),
('514', '49', N'Huyện Tiên Phước'),
('515', '49', N'Huyện Bắc Trà My'),
('516', '49', N'Huyện Nam Trà My'),
('517', '49', N'Huyện Núi Thành'),
('518', '49', N'Huyện Phú Ninh'),
('522', '51', N'Thành phố Quảng Ngãi'),
('524', '51', N'Huyện Bình Sơn'),
('525', '51', N'Huyện Trà Bồng'),
('527', '51', N'Huyện Sơn Tịnh'),
('528', '51', N'Huyện Tư Nghĩa'),
('529', '51', N'Huyện Sơn Hà'),
('530', '51', N'Huyện Sơn Tây'),
('531', '51', N'Huyện Minh Long'),
('532', '51', N'Huyện Nghĩa Hành'),
('533', '51', N'Huyện Mộ Đức'),
('534', '51', N'Thị xã Đức Phổ'),
('535', '51', N'Huyện Ba Tơ'),
('540', '52', N'Thành phố Quy Nhơn'),
('542', '52', N'Huyện An Lão'),
('543', '52', N'Thị xã Hoài Nhơn'),
('544', '52', N'Huyện Hoài Ân'),
('545', '52', N'Huyện Phù Mỹ'),
('546', '52', N'Huyện Vĩnh Thạnh'),
('547', '52', N'Huyện Tây Sơn'),
('548', '52', N'Huyện Phù Cát'),
('549', '52', N'Thị xã An Nhơn'),
('550', '52', N'Huyện Tuy Phước'),
('551', '52', N'Huyện Vân Canh'),
('555', '54', N'Thành phố Tuy Hoà'),
('557', '54', N'Thị xã Sông Cầu'),
('558', '54', N'Huyện Đồng Xuân'),
('559', '54', N'Huyện Tuy An'),
('560', '54', N'Huyện Sơn Hòa'),
('561', '54', N'Huyện Sông Hinh'),
('562', '54', N'Huyện Tây Hoà'),
('563', '54', N'Huyện Phú Hoà'),
('564', '54', N'Thị xã Đông Hòa'),
('568', '56', N'Thành phố Nha Trang'),
('569', '56', N'Thành phố Cam Ranh'),
('570', '56', N'Huyện Cam Lâm'),
('571', '56', N'Huyện Vạn Ninh'),
('572', '56', N'Thị xã Ninh Hòa'),
('573', '56', N'Huyện Khánh Vĩnh'),
('574', '56', N'Huyện Diên Khánh'),
('575', '56', N'Huyện Khánh Sơn'),
('576', '56', N'Huyện Trường Sa'),
('582', '58', N'Thành phố Phan Rang - Tháp Chàm'),
('584', '58', N'Huyện Bác Ái'),
('585', '58', N'Huyện Ninh Sơn'),
('586', '58', N'Huyện Ninh Hải'),
('587', '58', N'Huyện Ninh Phước'),
('588', '58', N'Huyện Thuận Bắc'),
('589', '58', N'Huyện Thuận Nam'),
('593', '60', N'Thành phố Phan Thiết'),
('594', '60', N'Thị xã La Gi'),
('595', '60', N'Huyện Tuy Phong'),
('596', '60', N'Huyện Bắc Bình'),
('597', '60', N'Huyện Hàm Thuận Bắc'),
('598', '60', N'Huyện Hàm Thuận Nam'),
('599', '60', N'Huyện Tánh Linh'),
('600', '60', N'Huyện Đức Linh'),
('601', '60', N'Huyện Hàm Tân'),
('602', '60', N'Huyện Phú Quí'),
('608', '62', N'Thành phố Kon Tum'),
('610', '62', N'Huyện Đắk Glei'),
('611', '62', N'Huyện Ngọc Hồi'),
('612', '62', N'Huyện Đắk Tô'),
('613', '62', N'Huyện Kon Plông'),
('614', '62', N'Huyện Kon Rẫy'),
('615', '62', N'Huyện Đắk Hà'),
('616', '62', N'Huyện Sa Thầy'),
('617', '62', N'Huyện Tu Mơ Rông'),
('618', '62', N'Huyện Ia H'' Drai'),
('622', '64', N'Thành phố Pleiku'),
('623', '64', N'Thị xã An Khê'),
('624', '64', N'Thị xã Ayun Pa'),
('625', '64', N'Huyện KBang'),
('626', '64', N'Huyện Đăk Đoa'),
('627', '64', N'Huyện Chư Păh'),
('628', '64', N'Huyện Ia Grai'),
('629', '64', N'Huyện Mang Yang'),
('630', '64', N'Huyện Kông Chro'),
('631', '64', N'Huyện Đức Cơ'),
('632', '64', N'Huyện Chư Prông'),
('633', '64', N'Huyện Chư Sê'),
('634', '64', N'Huyện Đăk Pơ'),
('635', '64', N'Huyện Ia Pa'),
('637', '64', N'Huyện Krông Pa'),
('638', '64', N'Huyện Phú Thiện'),
('639', '64', N'Huyện Chư Pưh'),
('643', '66', N'Thành phố Buôn Ma Thuột'),
('644', '66', N'Thị xã Buôn Hồ'),
('645', '66', N'Huyện Ea H''leo'),
('646', '66', N'Huyện Ea Súp'),
('647', '66', N'Huyện Buôn Đôn'),
('648', '66', N'Huyện Cư M''gar'),
('649', '66', N'Huyện Krông Búk'),
('650', '66', N'Huyện Krông Năng'),
('651', '66', N'Huyện Ea Kar'),
('652', '66', N'Huyện M''Đrắk'),
('653', '66', N'Huyện Krông Bông'),
('654', '66', N'Huyện Krông Pắc'),
('655', '66', N'Huyện Krông A Na'),
('656', '66', N'Huyện Lắk'),
('657', '66', N'Huyện Cư Kuin'),
('660', '67', N'Thành phố Gia Nghĩa'),
('661', '67', N'Huyện Đăk Glong'),
('662', '67', N'Huyện Cư Jút'),
('663', '67', N'Huyện Đắk Mil'),
('664', '67', N'Huyện Krông Nô'),
('665', '67', N'Huyện Đắk Song'),
('666', '67', N'Huyện Đắk R''Lấp'),
('667', '67', N'Huyện Tuy Đức'),
('672', '68', N'Thành phố Đà Lạt'),
('673', '68', N'Thành phố Bảo Lộc'),
('674', '68', N'Huyện Đam Rông'),
('675', '68', N'Huyện Lạc Dương'),
('676', '68', N'Huyện Lâm Hà'),
('677', '68', N'Huyện Đơn Dương'),
('678', '68', N'Huyện Đức Trọng'),
('679', '68', N'Huyện Di Linh'),
('680', '68', N'Huyện Bảo Lâm'),
('682', '68', N'Huyện Đạ Huoai'),
('688', '70', N'Thị xã Phước Long'),
('689', '70', N'Thành phố Đồng Xoài'),
('690', '70', N'Thị xã Bình Long'),
('691', '70', N'Huyện Bù Gia Mập'),
('692', '70', N'Huyện Lộc Ninh'),
('693', '70', N'Huyện Bù Đốp'),
('694', '70', N'Huyện Hớn Quản'),
('695', '70', N'Huyện Đồng Phú'),
('696', '70', N'Huyện Bù Đăng'),
('697', '70', N'Thị xã Chơn Thành'),
('698', '70', N'Huyện Phú Riềng'),
('703', '72', N'Thành phố Tây Ninh'),
('705', '72', N'Huyện Tân Biên'),
('706', '72', N'Huyện Tân Châu'),
('707', '72', N'Huyện Dương Minh Châu'),
('708', '72', N'Huyện Châu Thành'),
('709', '72', N'Thị xã Hòa Thành'),
('710', '72', N'Huyện Gò Dầu'),
('711', '72', N'Huyện Bến Cầu'),
('712', '72', N'Thị xã Trảng Bàng'),
('718', '74', N'Thành phố Thủ Dầu Một'),
('719', '74', N'Huyện Bàu Bàng'),
('720', '74', N'Huyện Dầu Tiếng'),
('721', '74', N'Thành phố Bến Cát'),
('722', '74', N'Huyện Phú Giáo'),
('723', '74', N'Thành phố Tân Uyên')
) AS src ([Code], [ProvinceCode], [Name])
INNER JOIN [dbo].[VnProvince] p ON p.[Code] = src.[ProvinceCode]
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[VnDistrict] d WHERE d.[Code] = src.[Code])
  AND NOT EXISTS (SELECT 1 FROM [dbo].[VnDistrict] d WHERE d.[ProvinceId] = p.[Id] AND d.[Name] = src.[Name]);
GO

-- Thêm mới: Chèn Quận/Huyện còn thiếu theo mã, không tạo trùng tên trong cùng tỉnh.
INSERT INTO [dbo].[VnDistrict] ([ProvinceId], [Code], [Name])
SELECT p.[Id], src.[Code], src.[Name]
FROM (VALUES
('724', '74', N'Thành phố Dĩ An'),
('725', '74', N'Thành phố Thuận An'),
('726', '74', N'Huyện Bắc Tân Uyên'),
('731', '75', N'Thành phố Biên Hòa'),
('732', '75', N'Thành phố Long Khánh'),
('734', '75', N'Huyện Tân Phú'),
('735', '75', N'Huyện Vĩnh Cửu'),
('736', '75', N'Huyện Định Quán'),
('737', '75', N'Huyện Trảng Bom'),
('738', '75', N'Huyện Thống Nhất'),
('739', '75', N'Huyện Cẩm Mỹ'),
('740', '75', N'Huyện Long Thành'),
('741', '75', N'Huyện Xuân Lộc'),
('742', '75', N'Huyện Nhơn Trạch'),
('747', '77', N'Thành phố Vũng Tàu'),
('748', '77', N'Thành phố Bà Rịa'),
('750', '77', N'Huyện Châu Đức'),
('751', '77', N'Huyện Xuyên Mộc'),
('753', '77', N'Huyện Long Đất'),
('754', '77', N'Thị xã Phú Mỹ'),
('772', '79', N'Quận 11'),
('775', '79', N'Quận 6'),
('776', '79', N'Quận 8'),
('777', '79', N'Quận Bình Tân'),
('783', '79', N'Huyện Củ Chi'),
('784', '79', N'Huyện Hóc Môn'),
('785', '79', N'Huyện Bình Chánh'),
('786', '79', N'Huyện Nhà Bè'),
('787', '79', N'Huyện Cần Giờ'),
('794', '80', N'Thành phố Tân An'),
('795', '80', N'Thị xã Kiến Tường'),
('796', '80', N'Huyện Tân Hưng'),
('797', '80', N'Huyện Vĩnh Hưng'),
('798', '80', N'Huyện Mộc Hóa'),
('799', '80', N'Huyện Tân Thạnh'),
('800', '80', N'Huyện Thạnh Hóa'),
('801', '80', N'Huyện Đức Huệ'),
('802', '80', N'Huyện Đức Hòa'),
('803', '80', N'Huyện Bến Lức'),
('804', '80', N'Huyện Thủ Thừa'),
('805', '80', N'Huyện Tân Trụ'),
('806', '80', N'Huyện Cần Đước'),
('807', '80', N'Huyện Cần Giuộc'),
('808', '80', N'Huyện Châu Thành'),
('815', '82', N'Thành phố Mỹ Tho'),
('816', '82', N'Thành phố Gò Công'),
('817', '82', N'Thị xã Cai Lậy'),
('818', '82', N'Huyện Tân Phước'),
('819', '82', N'Huyện Cái Bè'),
('820', '82', N'Huyện Cai Lậy'),
('821', '82', N'Huyện Châu Thành'),
('822', '82', N'Huyện Chợ Gạo'),
('823', '82', N'Huyện Gò Công Tây'),
('824', '82', N'Huyện Gò Công Đông'),
('825', '82', N'Huyện Tân Phú Đông'),
('829', '83', N'Thành phố Bến Tre'),
('831', '83', N'Huyện Châu Thành'),
('832', '83', N'Huyện Chợ Lách'),
('833', '83', N'Huyện Mỏ Cày Nam'),
('834', '83', N'Huyện Giồng Trôm'),
('835', '83', N'Huyện Bình Đại'),
('836', '83', N'Huyện Ba Tri'),
('837', '83', N'Huyện Thạnh Phú'),
('838', '83', N'Huyện Mỏ Cày Bắc'),
('842', '84', N'Thành phố Trà Vinh'),
('844', '84', N'Huyện Càng Long'),
('845', '84', N'Huyện Cầu Kè'),
('846', '84', N'Huyện Tiểu Cần'),
('847', '84', N'Huyện Châu Thành'),
('848', '84', N'Huyện Cầu Ngang'),
('849', '84', N'Huyện Trà Cú'),
('850', '84', N'Huyện Duyên Hải'),
('851', '84', N'Thị xã Duyên Hải'),
('855', '86', N'Thành phố Vĩnh Long'),
('857', '86', N'Huyện Long Hồ'),
('858', '86', N'Huyện Mang Thít'),
('859', '86', N'Huyện Vũng Liêm'),
('860', '86', N'Huyện Tam Bình'),
('861', '86', N'Thị xã Bình Minh'),
('862', '86', N'Huyện Trà Ôn'),
('863', '86', N'Huyện Bình Tân'),
('866', '87', N'Thành phố Cao Lãnh'),
('867', '87', N'Thành phố Sa Đéc'),
('868', '87', N'Thành phố Hồng Ngự'),
('869', '87', N'Huyện Tân Hồng'),
('870', '87', N'Huyện Hồng Ngự'),
('871', '87', N'Huyện Tam Nông'),
('872', '87', N'Huyện Tháp Mười'),
('873', '87', N'Huyện Cao Lãnh'),
('874', '87', N'Huyện Thanh Bình'),
('875', '87', N'Huyện Lấp Vò'),
('876', '87', N'Huyện Lai Vung'),
('877', '87', N'Huyện Châu Thành'),
('883', '89', N'Thành phố Long Xuyên'),
('884', '89', N'Thành phố Châu Đốc'),
('886', '89', N'Huyện An Phú'),
('887', '89', N'Thị xã Tân Châu'),
('888', '89', N'Huyện Phú Tân'),
('889', '89', N'Huyện Châu Phú'),
('890', '89', N'Thị xã Tịnh Biên'),
('891', '89', N'Huyện Tri Tôn'),
('892', '89', N'Huyện Châu Thành'),
('893', '89', N'Huyện Chợ Mới'),
('894', '89', N'Huyện Thoại Sơn'),
('899', '91', N'Thành phố Rạch Giá'),
('900', '91', N'Thành phố Hà Tiên'),
('902', '91', N'Huyện Kiên Lương'),
('903', '91', N'Huyện Hòn Đất'),
('904', '91', N'Huyện Tân Hiệp'),
('905', '91', N'Huyện Châu Thành'),
('906', '91', N'Huyện Giồng Riềng'),
('907', '91', N'Huyện Gò Quao'),
('908', '91', N'Huyện An Biên'),
('909', '91', N'Huyện An Minh'),
('910', '91', N'Huyện Vĩnh Thuận'),
('911', '91', N'Thành phố Phú Quốc'),
('912', '91', N'Huyện Kiên Hải'),
('913', '91', N'Huyện U Minh Thượng'),
('914', '91', N'Huyện Giang Thành'),
('916', '92', N'Quận Ninh Kiều'),
('917', '92', N'Quận Ô Môn'),
('918', '92', N'Quận Bình Thuỷ'),
('919', '92', N'Quận Cái Răng'),
('923', '92', N'Quận Thốt Nốt'),
('924', '92', N'Huyện Vĩnh Thạnh'),
('925', '92', N'Huyện Cờ Đỏ'),
('926', '92', N'Huyện Phong Điền'),
('927', '92', N'Huyện Thới Lai'),
('930', '93', N'Thành phố Vị Thanh'),
('931', '93', N'Thành phố Ngã Bảy'),
('932', '93', N'Huyện Châu Thành A'),
('933', '93', N'Huyện Châu Thành'),
('934', '93', N'Huyện Phụng Hiệp'),
('935', '93', N'Huyện Vị Thuỷ'),
('936', '93', N'Huyện Long Mỹ'),
('937', '93', N'Thị xã Long Mỹ'),
('941', '94', N'Thành phố Sóc Trăng'),
('942', '94', N'Huyện Châu Thành'),
('943', '94', N'Huyện Kế Sách'),
('944', '94', N'Huyện Mỹ Tú'),
('945', '94', N'Huyện Cù Lao Dung'),
('946', '94', N'Huyện Long Phú'),
('947', '94', N'Huyện Mỹ Xuyên'),
('948', '94', N'Thị xã Ngã Năm'),
('949', '94', N'Huyện Thạnh Trị'),
('950', '94', N'Thị xã Vĩnh Châu'),
('951', '94', N'Huyện Trần Đề'),
('954', '95', N'Thành phố Bạc Liêu'),
('956', '95', N'Huyện Hồng Dân'),
('957', '95', N'Huyện Phước Long'),
('958', '95', N'Huyện Vĩnh Lợi'),
('959', '95', N'Thị xã Giá Rai'),
('960', '95', N'Huyện Đông Hải'),
('961', '95', N'Huyện Hoà Bình'),
('964', '96', N'Thành phố Cà Mau'),
('966', '96', N'Huyện U Minh'),
('967', '96', N'Huyện Thới Bình'),
('968', '96', N'Huyện Trần Văn Thời'),
('969', '96', N'Huyện Cái Nước'),
('970', '96', N'Huyện Đầm Dơi'),
('971', '96', N'Huyện Năm Căn'),
('972', '96', N'Huyện Phú Tân'),
('973', '96', N'Huyện Ngọc Hiển')
) AS src ([Code], [ProvinceCode], [Name])
INNER JOIN [dbo].[VnProvince] p ON p.[Code] = src.[ProvinceCode]
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[VnDistrict] d WHERE d.[Code] = src.[Code])
  AND NOT EXISTS (SELECT 1 FROM [dbo].[VnDistrict] d WHERE d.[ProvinceId] = p.[Id] AND d.[Name] = src.[Name]);
GO

-- Thêm mới: Chèn Phường/Xã còn thiếu vào đúng Quận/Huyện và Tỉnh/Thành phố, không ghi đè dữ liệu cũ.
INSERT INTO [dbo].[VnWard] ([DistrictId], [Code], [Name])
SELECT d.[Id], src.[Code], src.[Name]
FROM (VALUES
('00091', '003', '01', N'Phường Phú Thượng'),
('00094', '003', '01', N'Phường Nhật Tân'),
('00097', '003', '01', N'Phường Tứ Liên'),
('00100', '003', '01', N'Phường Quảng An'),
('00103', '003', '01', N'Phường Xuân La'),
('00106', '003', '01', N'Phường Yên Phụ'),
('00109', '003', '01', N'Phường Bưởi'),
('00112', '003', '01', N'Phường Thụy Khuê'),
('00115', '004', '01', N'Phường Thượng Thanh'),
('00118', '004', '01', N'Phường Ngọc Thụy'),
('00121', '004', '01', N'Phường Giang Biên'),
('00124', '004', '01', N'Phường Đức Giang'),
('00127', '004', '01', N'Phường Việt Hưng'),
('00130', '004', '01', N'Phường Gia Thụy'),
('00133', '004', '01', N'Phường Ngọc Lâm'),
('00136', '004', '01', N'Phường Phúc Lợi'),
('00139', '004', '01', N'Phường Bồ Đề'),
('00145', '004', '01', N'Phường Long Biên'),
('00148', '004', '01', N'Phường Thạch Bàn'),
('00151', '004', '01', N'Phường Phúc Đồng'),
('00154', '004', '01', N'Phường Cự Khối'),
('00178', '006', '01', N'Phường Cát Linh'),
('00181', '006', '01', N'Phường Văn Miếu - Quốc Tử Giám'),
('00187', '006', '01', N'Phường Láng Thượng'),
('00190', '006', '01', N'Phường Ô Chợ Dừa'),
('00193', '006', '01', N'Phường Văn Chương'),
('00196', '006', '01', N'Phường Hàng Bột'),
('00199', '006', '01', N'Phường Láng Hạ'),
('00202', '006', '01', N'Phường Khâm Thiên'),
('00205', '006', '01', N'Phường Thổ Quan'),
('00208', '006', '01', N'Phường Nam Đồng'),
('00214', '006', '01', N'Phường Quang Trung'),
('00217', '006', '01', N'Phường Trung Liệt'),
('00226', '006', '01', N'Phường Phương Liên - Trung Tự'),
('00229', '006', '01', N'Phường Kim Liên'),
('00232', '006', '01', N'Phường Phương Mai'),
('00235', '006', '01', N'Phường Thịnh Quang'),
('00238', '006', '01', N'Phường Khương Thượng'),
('00241', '007', '01', N'Phường Nguyễn Du'),
('00244', '007', '01', N'Phường Bạch Đằng'),
('00247', '007', '01', N'Phường Phạm Đình Hổ'),
('00256', '007', '01', N'Phường Lê Đại Hành'),
('00259', '007', '01', N'Phường Đồng Nhân'),
('00262', '007', '01', N'Phường Phố Huế'),
('00268', '007', '01', N'Phường Thanh Lương'),
('00271', '007', '01', N'Phường Thanh Nhàn'),
('00277', '007', '01', N'Phường Bách Khoa'),
('00280', '007', '01', N'Phường Đồng Tâm'),
('00283', '007', '01', N'Phường Vĩnh Tuy'),
('00289', '007', '01', N'Phường Quỳnh Mai'),
('00292', '007', '01', N'Phường Bạch Mai'),
('00295', '007', '01', N'Phường Minh Khai'),
('00298', '007', '01', N'Phường Trương Định'),
('00301', '008', '01', N'Phường Thanh Trì'),
('00304', '008', '01', N'Phường Vĩnh Hưng'),
('00307', '008', '01', N'Phường Định Công'),
('00310', '008', '01', N'Phường Mai Động'),
('00313', '008', '01', N'Phường Tương Mai'),
('00316', '008', '01', N'Phường Đại Kim'),
('00319', '008', '01', N'Phường Tân Mai'),
('00322', '008', '01', N'Phường Hoàng Văn Thụ'),
('00325', '008', '01', N'Phường Giáp Bát'),
('00328', '008', '01', N'Phường Lĩnh Nam'),
('00331', '008', '01', N'Phường Thịnh Liệt'),
('00334', '008', '01', N'Phường Trần Phú'),
('00337', '008', '01', N'Phường Hoàng Liệt'),
('00340', '008', '01', N'Phường Yên Sở'),
('00343', '009', '01', N'Phường Nhân Chính'),
('00346', '009', '01', N'Phường Thượng Đình'),
('00349', '009', '01', N'Phường Khương Trung'),
('00352', '009', '01', N'Phường Khương Mai'),
('00355', '009', '01', N'Phường Thanh Xuân Trung'),
('00358', '009', '01', N'Phường Phương Liệt'),
('00364', '009', '01', N'Phường Khương Đình'),
('00367', '009', '01', N'Phường Thanh Xuân Bắc'),
('00373', '009', '01', N'Phường Hạ Đình'),
('00376', '016', '01', N'Thị trấn Sóc Sơn'),
('00379', '016', '01', N'Xã Bắc Sơn'),
('00382', '016', '01', N'Xã Minh Trí'),
('00385', '016', '01', N'Xã Hồng Kỳ'),
('00388', '016', '01', N'Xã Nam Sơn'),
('00391', '016', '01', N'Xã Trung Giã'),
('00394', '016', '01', N'Xã Tân Hưng'),
('00397', '016', '01', N'Xã Minh Phú'),
('00400', '016', '01', N'Xã Phù Linh'),
('00403', '016', '01', N'Xã Bắc Phú'),
('00406', '016', '01', N'Xã Tân Minh'),
('00409', '016', '01', N'Xã Quang Tiến'),
('00412', '016', '01', N'Xã Hiền Ninh'),
('00415', '016', '01', N'Xã Tân Dân'),
('00418', '016', '01', N'Xã Tiên Dược'),
('00421', '016', '01', N'Xã Việt Long'),
('00424', '016', '01', N'Xã Xuân Giang'),
('00427', '016', '01', N'Xã Mai Đình'),
('00430', '016', '01', N'Xã Đức Hoà'),
('00433', '016', '01', N'Xã Thanh Xuân'),
('00436', '016', '01', N'Xã Đông Xuân'),
('00439', '016', '01', N'Xã Kim Lũ'),
('00442', '016', '01', N'Xã Phú Cường'),
('00445', '016', '01', N'Xã Phú Minh'),
('00448', '016', '01', N'Xã Phù Lỗ'),
('00451', '016', '01', N'Xã Xuân Thu'),
('00454', '017', '01', N'Thị trấn Đông Anh'),
('00457', '017', '01', N'Xã Xuân Nộn'),
('00460', '017', '01', N'Xã Thuỵ Lâm'),
('00463', '017', '01', N'Xã Bắc Hồng'),
('00466', '017', '01', N'Xã Nguyên Khê'),
('00469', '017', '01', N'Xã Nam Hồng'),
('00472', '017', '01', N'Xã Tiên Dương'),
('00475', '017', '01', N'Xã Vân Hà'),
('00478', '017', '01', N'Xã Uy Nỗ'),
('00481', '017', '01', N'Xã Vân Nội'),
('00484', '017', '01', N'Xã Liên Hà'),
('00487', '017', '01', N'Xã Việt Hùng'),
('00490', '017', '01', N'Xã Kim Nỗ'),
('00493', '017', '01', N'Xã Kim Chung'),
('00496', '017', '01', N'Xã Dục Tú'),
('00499', '017', '01', N'Xã Đại Mạch'),
('00502', '017', '01', N'Xã Vĩnh Ngọc'),
('00505', '017', '01', N'Xã Cổ Loa'),
('00508', '017', '01', N'Xã Hải Bối'),
('00511', '017', '01', N'Xã Xuân Canh'),
('00514', '017', '01', N'Xã Võng La'),
('00517', '017', '01', N'Xã Tàm Xá'),
('00520', '017', '01', N'Xã Mai Lâm'),
('00523', '017', '01', N'Xã Đông Hội'),
('00526', '018', '01', N'Thị trấn Yên Viên'),
('00529', '018', '01', N'Xã Yên Thường'),
('00532', '018', '01', N'Xã Yên Viên'),
('00535', '018', '01', N'Xã Ninh Hiệp'),
('00541', '018', '01', N'Xã Thiên Đức'),
('00544', '018', '01', N'Xã Phù Đổng'),
('00550', '018', '01', N'Xã Lệ Chi'),
('00553', '018', '01', N'Xã Cổ Bi'),
('00556', '018', '01', N'Xã Đặng Xá'),
('00562', '018', '01', N'Xã Phú Sơn'),
('00565', '018', '01', N'Thị trấn Trâu Quỳ'),
('00568', '018', '01', N'Xã Dương Quang'),
('00571', '018', '01', N'Xã Dương Xá'),
('00577', '018', '01', N'Xã Đa Tốn'),
('00580', '018', '01', N'Xã Kiêu Kỵ'),
('00583', '018', '01', N'Xã Bát Tràng'),
('00589', '018', '01', N'Xã Kim Đức'),
('00592', '019', '01', N'Phường Cầu Diễn'),
('00622', '019', '01', N'Phường Xuân Phương'),
('00623', '019', '01', N'Phường Phương Canh'),
('00625', '019', '01', N'Phường Mỹ Đình 1'),
('00626', '019', '01', N'Phường Mỹ Đình 2'),
('00628', '019', '01', N'Phường Tây Mỗ'),
('00631', '019', '01', N'Phường Mễ Trì'),
('00632', '019', '01', N'Phường Phú Đô'),
('00634', '019', '01', N'Phường Đại Mỗ'),
('00637', '019', '01', N'Phường Trung Văn'),
('00640', '020', '01', N'Thị trấn Văn Điển'),
('00643', '020', '01', N'Xã Tân Triều'),
('00646', '020', '01', N'Xã Thanh Liệt'),
('00649', '020', '01', N'Xã Tả Thanh Oai'),
('00652', '020', '01', N'Xã Hữu Hoà'),
('00655', '020', '01', N'Xã Tam Hiệp'),
('00658', '020', '01', N'Xã Tứ Hiệp'),
('00661', '020', '01', N'Xã Yên Mỹ'),
('00664', '020', '01', N'Xã Vĩnh Quỳnh'),
('00667', '020', '01', N'Xã Ngũ Hiệp'),
('00670', '020', '01', N'Xã Duyên Hà'),
('00673', '020', '01', N'Xã Ngọc Hồi'),
('00676', '020', '01', N'Xã Vạn Phúc'),
('00679', '020', '01', N'Xã Đại áng'),
('00682', '020', '01', N'Xã Liên Ninh'),
('00685', '020', '01', N'Xã Đông Mỹ'),
('00595', '021', '01', N'Phường Thượng Cát'),
('00598', '021', '01', N'Phường Liên Mạc'),
('00601', '021', '01', N'Phường Đông Ngạc'),
('00602', '021', '01', N'Phường Đức Thắng'),
('00604', '021', '01', N'Phường Thụy Phương'),
('00607', '021', '01', N'Phường Tây Tựu'),
('00610', '021', '01', N'Phường Xuân Đỉnh'),
('00611', '021', '01', N'Phường Xuân Tảo'),
('00613', '021', '01', N'Phường Minh Khai'),
('00616', '021', '01', N'Phường Cổ Nhuế 1'),
('00617', '021', '01', N'Phường Cổ Nhuế 2'),
('00619', '021', '01', N'Phường Phú Diễn'),
('00620', '021', '01', N'Phường Phúc Diễn'),
('08973', '250', '01', N'Thị trấn Chi Đông'),
('08974', '250', '01', N'Xã Đại Thịnh'),
('08977', '250', '01', N'Xã Kim Hoa'),
('08980', '250', '01', N'Xã Thạch Đà'),
('08983', '250', '01', N'Xã Tiến Thắng'),
('08986', '250', '01', N'Xã Tự Lập'),
('08989', '250', '01', N'Thị trấn Quang Minh'),
('08992', '250', '01', N'Xã Thanh Lâm'),
('08995', '250', '01', N'Xã Tam Đồng'),
('08998', '250', '01', N'Xã Liên Mạc'),
('09004', '250', '01', N'Xã Chu Phan'),
('09007', '250', '01', N'Xã Tiến Thịnh'),
('09010', '250', '01', N'Xã Mê Linh'),
('09013', '250', '01', N'Xã Văn Khê'),
('09016', '250', '01', N'Xã Hoàng Kim'),
('09019', '250', '01', N'Xã Tiền Phong'),
('09022', '250', '01', N'Xã Tráng Việt'),
('09538', '268', '01', N'Phường Quang Trung'),
('09541', '268', '01', N'Phường Mộ Lao'),
('09542', '268', '01', N'Phường Văn Quán'),
('09544', '268', '01', N'Phường Vạn Phúc'),
('09551', '268', '01', N'Phường La Khê'),
('09552', '268', '01', N'Phường Phú La'),
('09553', '268', '01', N'Phường Phúc La'),
('09556', '268', '01', N'Phường Hà Cầu'),
('09562', '268', '01', N'Phường Yên Nghĩa'),
('09565', '268', '01', N'Phường Kiến Hưng'),
('09568', '268', '01', N'Phường Phú Lãm'),
('09571', '268', '01', N'Phường Phú Lương'),
('09886', '268', '01', N'Phường Dương Nội'),
('10117', '268', '01', N'Phường Đồng Mai'),
('10123', '268', '01', N'Phường Biên Giang'),
('09574', '269', '01', N'Phường Ngô Quyền'),
('09577', '269', '01', N'Phường Phú Thịnh'),
('09586', '269', '01', N'Phường Sơn Lộc'),
('09589', '269', '01', N'Phường Xuân Khanh'),
('09592', '269', '01', N'Xã Đường Lâm'),
('09595', '269', '01', N'Phường Viên Sơn'),
('09598', '269', '01', N'Xã Xuân Sơn'),
('09601', '269', '01', N'Phường Trung Hưng'),
('09604', '269', '01', N'Xã Thanh Mỹ'),
('09607', '269', '01', N'Phường Trung Sơn Trầm'),
('09610', '269', '01', N'Xã Kim Sơn'),
('09613', '269', '01', N'Xã Sơn Đông'),
('09616', '269', '01', N'Xã Cổ Đông'),
('09619', '271', '01', N'Thị trấn Tây Đằng'),
('09625', '271', '01', N'Xã Phú Cường'),
('09628', '271', '01', N'Xã Cổ Đô'),
('09634', '271', '01', N'Xã Vạn Thắng'),
('09640', '271', '01', N'Xã Phong Vân'),
('09643', '271', '01', N'Xã Phú Đông'),
('09646', '271', '01', N'Xã Phú Hồng'),
('09649', '271', '01', N'Xã Phú Châu'),
('09652', '271', '01', N'Xã Thái Hòa'),
('09655', '271', '01', N'Xã Đồng Thái'),
('09658', '271', '01', N'Xã Phú Sơn'),
('09661', '271', '01', N'Xã Minh Châu'),
('09664', '271', '01', N'Xã Vật Lại'),
('09667', '271', '01', N'Xã Chu Minh'),
('09670', '271', '01', N'Xã Tòng Bạt'),
('09673', '271', '01', N'Xã Cẩm Lĩnh'),
('09676', '271', '01', N'Xã Sơn Đà'),
('09679', '271', '01', N'Xã Đông Quang'),
('09682', '271', '01', N'Xã Tiên Phong'),
('09685', '271', '01', N'Xã Thụy An'),
('09688', '271', '01', N'Xã Cam Thượng'),
('09691', '271', '01', N'Xã Thuần Mỹ'),
('09694', '271', '01', N'Xã Tản Lĩnh'),
('09697', '271', '01', N'Xã Ba Trại'),
('09700', '271', '01', N'Xã Minh Quang'),
('09703', '271', '01', N'Xã Ba Vì'),
('09706', '271', '01', N'Xã Vân Hòa'),
('09709', '271', '01', N'Xã Yên Bài'),
('09712', '271', '01', N'Xã Khánh Thượng'),
('09715', '272', '01', N'Thị trấn Phúc Thọ'),
('09721', '272', '01', N'Xã Vân Phúc'),
('09724', '272', '01', N'Xã Nam Hà'),
('09727', '272', '01', N'Xã Xuân Đình'),
('09733', '272', '01', N'Xã Sen Phương'),
('09739', '272', '01', N'Xã Võng Xuyên'),
('09742', '272', '01', N'Xã Tích Lộc'),
('09745', '272', '01', N'Xã Long Thượng'),
('09751', '272', '01', N'Xã Hát Môn'),
('09757', '272', '01', N'Xã Thanh Đa'),
('09760', '272', '01', N'Xã Trạch Mỹ Lộc'),
('09763', '272', '01', N'Xã Phúc Hòa'),
('09766', '272', '01', N'Xã Ngọc Tảo'),
('09769', '272', '01', N'Xã Phụng Thượng'),
('09772', '272', '01', N'Xã Tam Thuấn'),
('09775', '272', '01', N'Xã Tam Hiệp'),
('09778', '272', '01', N'Xã Hiệp Thuận'),
('09781', '272', '01', N'Xã Liên Hiệp'),
('09784', '273', '01', N'Thị trấn Phùng'),
('09787', '273', '01', N'Xã Trung Châu'),
('09790', '273', '01', N'Xã Thọ An'),
('09793', '273', '01', N'Xã Thọ Xuân'),
('09796', '273', '01', N'Xã Hồng Hà'),
('09799', '273', '01', N'Xã Liên Hồng'),
('09802', '273', '01', N'Xã Liên Hà'),
('09805', '273', '01', N'Xã Hạ Mỗ'),
('09808', '273', '01', N'Xã Liên Trung'),
('09811', '273', '01', N'Xã Phương Đình'),
('09814', '273', '01', N'Xã Thượng Mỗ'),
('09817', '273', '01', N'Xã Tân Hội'),
('09820', '273', '01', N'Xã Tân Lập'),
('09823', '273', '01', N'Xã Đan Phượng'),
('09826', '273', '01', N'Xã Đồng Tháp'),
('09829', '273', '01', N'Xã Song Phượng'),
('09832', '274', '01', N'Thị trấn Trạm Trôi'),
('09835', '274', '01', N'Xã Đức Thượng'),
('09838', '274', '01', N'Xã Minh Khai'),
('09841', '274', '01', N'Xã Dương Liễu'),
('09844', '274', '01', N'Xã Di Trạch'),
('09847', '274', '01', N'Xã Đức Giang'),
('09850', '274', '01', N'Xã Cát Quế'),
('09853', '274', '01', N'Xã Kim Chung'),
('09856', '274', '01', N'Xã Yên Sở'),
('09859', '274', '01', N'Xã Sơn Đồng'),
('09862', '274', '01', N'Xã Vân Canh'),
('09865', '274', '01', N'Xã Đắc Sở'),
('09868', '274', '01', N'Xã Lại Yên'),
('09871', '274', '01', N'Xã Tiền Yên'),
('09874', '274', '01', N'Xã Song Phương'),
('09877', '274', '01', N'Xã An Khánh'),
('09880', '274', '01', N'Xã An Thượng'),
('09883', '274', '01', N'Xã Vân Côn'),
('09889', '274', '01', N'Xã La Phù'),
('09892', '274', '01', N'Xã Đông La'),
('04939', '275', '01', N'Xã Đông Xuân'),
('09895', '275', '01', N'Thị trấn Quốc Oai'),
('09898', '275', '01', N'Xã Sài Sơn'),
('09904', '275', '01', N'Xã Phượng Sơn'),
('09907', '275', '01', N'Xã Ngọc Liệp'),
('09910', '275', '01', N'Xã Ngọc Mỹ'),
('09916', '275', '01', N'Xã Thạch Thán'),
('09919', '275', '01', N'Xã Đồng Quang'),
('09922', '275', '01', N'Xã Phú Cát'),
('09925', '275', '01', N'Xã Tuyết Nghĩa'),
('09928', '275', '01', N'Xã Liệp Nghĩa'),
('09931', '275', '01', N'Xã Cộng Hòa'),
('09934', '275', '01', N'Xã Hưng Đạo'),
('09940', '275', '01', N'Xã Phú Mãn'),
('09943', '275', '01', N'Xã Cấn Hữu'),
('09949', '275', '01', N'Xã Hòa Thạch'),
('09952', '275', '01', N'Xã Đông Yên'),
('04927', '276', '01', N'Xã Yên Trung'),
('04930', '276', '01', N'Xã Yên Bình'),
('04936', '276', '01', N'Xã Tiến Xuân'),
('09955', '276', '01', N'Thị trấn Liên Quan'),
('09958', '276', '01', N'Xã Đại Đồng'),
('09961', '276', '01', N'Xã Cẩm Yên'),
('09964', '276', '01', N'Xã Lại Thượng'),
('09967', '276', '01', N'Xã Phú Kim'),
('09970', '276', '01', N'Xã Hương Ngải'),
('09973', '276', '01', N'Xã Lam Sơn'),
('09976', '276', '01', N'Xã Kim Quan'),
('09982', '276', '01', N'Xã Bình Yên'),
('09988', '276', '01', N'Xã Thạch Hoà'),
('09991', '276', '01', N'Xã Cần Kiệm'),
('09997', '276', '01', N'Xã Phùng Xá'),
('10000', '276', '01', N'Xã Tân Xã'),
('10003', '276', '01', N'Xã Thạch Xá'),
('10006', '276', '01', N'Xã Quang Trung'),
('10009', '276', '01', N'Xã Hạ Bằng'),
('10012', '276', '01', N'Xã Đồng Trúc'),
('10015', '277', '01', N'Thị trấn Chúc Sơn'),
('10018', '277', '01', N'Thị trấn Xuân Mai'),
('10021', '277', '01', N'Xã Phụng Châu'),
('10024', '277', '01', N'Xã Tiên Phương'),
('10027', '277', '01', N'Xã Đông Sơn'),
('10030', '277', '01', N'Xã Đông Phương Yên'),
('10033', '277', '01', N'Xã Phú Nghĩa'),
('10039', '277', '01', N'Xã Trường Yên'),
('10042', '277', '01', N'Xã Ngọc Hòa'),
('10045', '277', '01', N'Xã Thủy Xuân Tiên'),
('10048', '277', '01', N'Xã Thanh Bình'),
('10051', '277', '01', N'Xã Trung Hòa'),
('10054', '277', '01', N'Xã Đại Yên'),
('10057', '277', '01', N'Xã Thụy Hương'),
('10060', '277', '01', N'Xã Tốt Động'),
('10063', '277', '01', N'Xã Lam Điền'),
('10066', '277', '01', N'Xã Tân Tiến'),
('10069', '277', '01', N'Xã Nam Phương Tiến'),
('10072', '277', '01', N'Xã Hợp Đồng'),
('10075', '277', '01', N'Xã Hoàng Văn Thụ'),
('10078', '277', '01', N'Xã Hoàng Diệu'),
('10081', '277', '01', N'Xã Hữu Văn'),
('10084', '277', '01', N'Xã Quảng Bị'),
('10087', '277', '01', N'Xã Mỹ Lương'),
('10090', '277', '01', N'Xã Thượng Vực'),
('10096', '277', '01', N'Xã Hồng Phú'),
('10099', '277', '01', N'Xã Trần Phú'),
('10102', '277', '01', N'Xã Văn Võ'),
('10105', '277', '01', N'Xã Đồng Lạc'),
('10108', '277', '01', N'Xã Hòa Phú'),
('10114', '278', '01', N'Thị trấn Kim Bài'),
('10120', '278', '01', N'Xã Cự Khê'),
('10126', '278', '01', N'Xã Bích Hòa'),
('10129', '278', '01', N'Xã Mỹ Hưng'),
('10132', '278', '01', N'Xã Cao Viên'),
('10135', '278', '01', N'Xã Bình Minh'),
('10138', '278', '01', N'Xã Tam Hưng'),
('10141', '278', '01', N'Xã Thanh Cao'),
('10144', '278', '01', N'Xã Thanh Thùy'),
('10147', '278', '01', N'Xã Thanh Mai'),
('10150', '278', '01', N'Xã Thanh Văn'),
('10153', '278', '01', N'Xã Đỗ Động'),
('10156', '278', '01', N'Xã Kim An'),
('10159', '278', '01', N'Xã Kim Thư'),
('10162', '278', '01', N'Xã Phương Trung'),
('10165', '278', '01', N'Xã Tân Ước'),
('10168', '278', '01', N'Xã Dân Hòa'),
('10171', '278', '01', N'Xã Liên Châu'),
('10174', '278', '01', N'Xã Cao Xuân Dương'),
('10180', '278', '01', N'Xã Hồng Dương'),
('10183', '279', '01', N'Thị trấn Thường Tín'),
('10186', '279', '01', N'Xã Ninh Sở'),
('10189', '279', '01', N'Xã Nhị Khê'),
('10192', '279', '01', N'Xã Duyên Thái'),
('10195', '279', '01', N'Xã Khánh Hà'),
('10198', '279', '01', N'Xã Hòa Bình'),
('10201', '279', '01', N'Xã Văn Bình'),
('10204', '279', '01', N'Xã Hiền Giang'),
('10207', '279', '01', N'Xã Hồng Vân'),
('10210', '279', '01', N'Xã Vân Tảo'),
('10213', '279', '01', N'Xã Liên Phương'),
('10216', '279', '01', N'Xã Văn Phú'),
('10219', '279', '01', N'Xã Tự Nhiên'),
('10222', '279', '01', N'Xã Tiền Phong'),
('10225', '279', '01', N'Xã Hà Hồi'),
('10231', '279', '01', N'Xã Nguyễn Trãi'),
('10234', '279', '01', N'Xã Quất Động'),
('10237', '279', '01', N'Xã Chương Dương'),
('10240', '279', '01', N'Xã Tân Minh'),
('10243', '279', '01', N'Xã Lê Lợi'),
('10246', '279', '01', N'Xã Thắng Lợi'),
('10249', '279', '01', N'Xã Dũng Tiến'),
('10255', '279', '01', N'Xã Nghiêm Xuyên'),
('10258', '279', '01', N'Xã Tô Hiệu'),
('10261', '279', '01', N'Xã Văn Tự'),
('10264', '279', '01', N'Xã Vạn Nhất'),
('10267', '279', '01', N'Xã Minh Cường'),
('10270', '280', '01', N'Thị trấn Phú Minh'),
('10273', '280', '01', N'Thị trấn Phú Xuyên'),
('10276', '280', '01', N'Xã Hồng Minh'),
('10279', '280', '01', N'Xã Phượng Dực'),
('10282', '280', '01', N'Xã Nam Tiến'),
('10291', '280', '01', N'Xã Văn Hoàng'),
('10294', '280', '01', N'Xã Phú Túc'),
('10300', '280', '01', N'Xã Hồng Thái'),
('10303', '280', '01', N'Xã Hoàng Long'),
('10312', '280', '01', N'Xã Nam Phong'),
('10315', '280', '01', N'Xã Tân Dân'),
('10318', '280', '01', N'Xã Quang Hà'),
('10321', '280', '01', N'Xã Chuyên Mỹ'),
('10324', '280', '01', N'Xã Khai Thái'),
('10327', '280', '01', N'Xã Phúc Tiến'),
('10330', '280', '01', N'Xã Vân Từ'),
('10333', '280', '01', N'Xã Tri Thủy'),
('10336', '280', '01', N'Xã Đại Xuyên'),
('10339', '280', '01', N'Xã Phú Yên'),
('10342', '280', '01', N'Xã Bạch Hạ'),
('10345', '280', '01', N'Xã Quang Lãng'),
('10348', '280', '01', N'Xã Châu Can'),
('10351', '280', '01', N'Xã Minh Tân'),
('10354', '281', '01', N'Thị trấn Vân Đình'),
('10363', '281', '01', N'Xã Hoa Viên'),
('10366', '281', '01', N'Xã Quảng Phú Cầu'),
('10369', '281', '01', N'Xã Trường Thịnh'),
('10375', '281', '01', N'Xã Liên Bạt'),
('10378', '281', '01', N'Xã Cao Sơn Tiến'),
('10384', '281', '01', N'Xã Phương Tú'),
('10387', '281', '01', N'Xã Trung Tú'),
('10390', '281', '01', N'Xã Đồng Tân'),
('10393', '281', '01', N'Xã Tảo Dương Văn'),
('10396', '281', '01', N'Xã Thái Hòa'),
('10399', '281', '01', N'Xã Minh Đức'),
('10402', '281', '01', N'Xã Trầm Lộng'),
('10411', '281', '01', N'Xã Kim Đường'),
('10417', '281', '01', N'Xã Hòa Phú'),
('10423', '281', '01', N'Xã Đại Hùng'),
('10426', '281', '01', N'Xã Đông Lỗ'),
('10429', '281', '01', N'Xã Phù Lưu'),
('10432', '281', '01', N'Xã Đại Cường'),
('10435', '281', '01', N'Xã Bình Lưu Quang'),
('10441', '282', '01', N'Thị trấn Đại Nghĩa'),
('10444', '282', '01', N'Xã Đồng Tâm'),
('10447', '282', '01', N'Xã Thượng Lâm'),
('10450', '282', '01', N'Xã Tuy Lai'),
('10453', '282', '01', N'Xã Phúc Lâm'),
('10459', '282', '01', N'Xã Mỹ Xuyên'),
('10462', '282', '01', N'Xã An Mỹ'),
('10465', '282', '01', N'Xã Hồng Sơn'),
('10468', '282', '01', N'Xã Lê Thanh'),
('10471', '282', '01', N'Xã Xuy Xá'),
('10474', '282', '01', N'Xã Phùng Xá'),
('10477', '282', '01', N'Xã Phù Lưu Tế'),
('10480', '282', '01', N'Xã Đại Hưng'),
('10483', '282', '01', N'Xã Vạn Tín'),
('10489', '282', '01', N'Xã Hương Sơn'),
('10492', '282', '01', N'Xã Hùng Tiến'),
('10495', '282', '01', N'Xã An Tiến'),
('10498', '282', '01', N'Xã Hợp Tiến'),
('10501', '282', '01', N'Xã Hợp Thanh'),
('10504', '282', '01', N'Xã An Phú'),
('00688', '024', '02', N'Phường Quang Trung'),
('00691', '024', '02', N'Phường Trần Phú'),
('00692', '024', '02', N'Phường Ngọc Hà'),
('00694', '024', '02', N'Phường Nguyễn Trãi'),
('00697', '024', '02', N'Phường Minh Khai'),
('00700', '024', '02', N'Xã Ngọc Đường'),
('00946', '024', '02', N'Xã Phương Độ'),
('00949', '024', '02', N'Xã Phương Thiện'),
('00712', '026', '02', N'Thị trấn Phó Bảng'),
('00715', '026', '02', N'Xã Lũng Cú'),
('00718', '026', '02', N'Xã Má Lé'),
('00721', '026', '02', N'Thị trấn Đồng Văn'),
('00724', '026', '02', N'Xã Lũng Táo')
) AS src ([Code], [DistrictCode], [ProvinceCode], [Name])
INNER JOIN [dbo].[VnDistrict] d ON d.[Code] = src.[DistrictCode]
INNER JOIN [dbo].[VnProvince] p ON p.[Id] = d.[ProvinceId] AND p.[Code] = src.[ProvinceCode]
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[VnWard] w WHERE w.[Code] = src.[Code])
  AND NOT EXISTS (SELECT 1 FROM [dbo].[VnWard] w WHERE w.[DistrictId] = d.[Id] AND w.[Name] = src.[Name]);
GO

-- Thêm mới: Chèn Phường/Xã còn thiếu vào đúng Quận/Huyện và Tỉnh/Thành phố, không ghi đè dữ liệu cũ.
INSERT INTO [dbo].[VnWard] ([DistrictId], [Code], [Name])
SELECT d.[Id], src.[Code], src.[Name]
FROM (VALUES
('00727', '026', '02', N'Xã Phố Là'),
('00730', '026', '02', N'Xã Thài Phìn Tủng'),
('00733', '026', '02', N'Xã Sủng Là'),
('00736', '026', '02', N'Xã Xà Phìn'),
('00739', '026', '02', N'Xã Tả Phìn'),
('00742', '026', '02', N'Xã Tả Lủng'),
('00745', '026', '02', N'Xã Phố Cáo'),
('00748', '026', '02', N'Xã Sính Lủng'),
('00751', '026', '02', N'Xã Sảng Tủng'),
('00754', '026', '02', N'Xã Lũng Thầu'),
('00757', '026', '02', N'Xã Hố Quáng Phìn'),
('00760', '026', '02', N'Xã Vần Chải'),
('00763', '026', '02', N'Xã Lũng Phìn'),
('00766', '026', '02', N'Xã Sủng Trái'),
('00769', '027', '02', N'Thị trấn Mèo Vạc'),
('00772', '027', '02', N'Xã Thượng Phùng'),
('00775', '027', '02', N'Xã Pải Lủng'),
('00778', '027', '02', N'Xã Xín Cái'),
('00781', '027', '02', N'Xã Pả Vi'),
('00784', '027', '02', N'Xã Giàng Chu Phìn'),
('00787', '027', '02', N'Xã Sủng Trà'),
('00790', '027', '02', N'Xã Sủng Máng'),
('00793', '027', '02', N'Xã Sơn Vĩ'),
('00796', '027', '02', N'Xã Tả Lủng'),
('00799', '027', '02', N'Xã Cán Chu Phìn'),
('00802', '027', '02', N'Xã Lũng Pù'),
('00805', '027', '02', N'Xã Lũng Chinh'),
('00808', '027', '02', N'Xã Tát Ngà'),
('00811', '027', '02', N'Xã Nậm Ban'),
('00814', '027', '02', N'Xã Khâu Vai'),
('00815', '027', '02', N'Xã Niêm Tòng'),
('00817', '027', '02', N'Xã Niêm Sơn'),
('00820', '028', '02', N'Thị trấn Yên Minh'),
('00823', '028', '02', N'Xã Thắng Mố'),
('00826', '028', '02', N'Xã Phú Lũng'),
('00829', '028', '02', N'Xã Sủng Tráng'),
('00832', '028', '02', N'Xã Bạch Đích'),
('00835', '028', '02', N'Xã Na Khê'),
('00838', '028', '02', N'Xã Sủng Thài'),
('00841', '028', '02', N'Xã Hữu Vinh'),
('00844', '028', '02', N'Xã Lao Và Chải'),
('00847', '028', '02', N'Xã Mậu Duệ'),
('00850', '028', '02', N'Xã Đông Minh'),
('00853', '028', '02', N'Xã Mậu Long'),
('00856', '028', '02', N'Xã Ngam La'),
('00859', '028', '02', N'Xã Ngọc Long'),
('00862', '028', '02', N'Xã Đường Thượng'),
('00865', '028', '02', N'Xã Lũng Hồ'),
('00868', '028', '02', N'Xã Du Tiến'),
('00871', '028', '02', N'Xã Du Già'),
('00874', '029', '02', N'Thị trấn Tam Sơn'),
('00877', '029', '02', N'Xã Bát Đại Sơn'),
('00880', '029', '02', N'Xã Nghĩa Thuận'),
('00883', '029', '02', N'Xã Cán Tỷ'),
('00886', '029', '02', N'Xã Cao Mã Pờ'),
('00889', '029', '02', N'Xã Thanh Vân'),
('00892', '029', '02', N'Xã Tùng Vài'),
('00895', '029', '02', N'Xã Đông Hà'),
('00898', '029', '02', N'Xã Quản Bạ'),
('00901', '029', '02', N'Xã Lùng Tám'),
('00904', '029', '02', N'Xã Quyết Tiến'),
('00907', '029', '02', N'Xã Tả Ván'),
('00910', '029', '02', N'Xã Thái An'),
('00703', '030', '02', N'Xã Kim Thạch'),
('00706', '030', '02', N'Xã Phú Linh'),
('00709', '030', '02', N'Xã Kim Linh'),
('00913', '030', '02', N'Thị trấn Vị Xuyên'),
('00916', '030', '02', N'Thị trấn Nông Trường Việt Lâm'),
('00919', '030', '02', N'Xã Minh Tân'),
('00922', '030', '02', N'Xã Thuận Hoà'),
('00925', '030', '02', N'Xã Tùng Bá'),
('00928', '030', '02', N'Xã Thanh Thủy'),
('00931', '030', '02', N'Xã Thanh Đức'),
('00934', '030', '02', N'Xã Phong Quang'),
('00937', '030', '02', N'Xã Xín Chải'),
('00940', '030', '02', N'Xã Phương Tiến'),
('00943', '030', '02', N'Xã Lao Chải'),
('00952', '030', '02', N'Xã Cao Bồ'),
('00955', '030', '02', N'Xã Đạo Đức'),
('00958', '030', '02', N'Xã Thượng Sơn'),
('00961', '030', '02', N'Xã Linh Hồ'),
('00964', '030', '02', N'Xã Quảng Ngần'),
('00967', '030', '02', N'Xã Việt Lâm'),
('00970', '030', '02', N'Xã Ngọc Linh'),
('00973', '030', '02', N'Xã Ngọc Minh'),
('00976', '030', '02', N'Xã Bạch Ngọc'),
('00979', '030', '02', N'Xã Trung Thành'),
('00982', '031', '02', N'Xã Minh Sơn'),
('00985', '031', '02', N'Xã Giáp Trung'),
('00988', '031', '02', N'Xã Yên Định'),
('00991', '031', '02', N'Thị trấn Yên Phú'),
('00994', '031', '02', N'Xã Minh Ngọc'),
('00997', '031', '02', N'Xã Yên Phong'),
('01000', '031', '02', N'Xã Lạc Nông'),
('01003', '031', '02', N'Xã Phú Nam'),
('01006', '031', '02', N'Xã Yên Cường'),
('01009', '031', '02', N'Xã Thượng Tân'),
('01012', '031', '02', N'Xã Đường Âm'),
('01015', '031', '02', N'Xã Đường Hồng'),
('01018', '031', '02', N'Xã Phiêng Luông'),
('01021', '032', '02', N'Thị trấn Vinh Quang'),
('01024', '032', '02', N'Xã Bản Máy'),
('01027', '032', '02', N'Xã Thàng Tín'),
('01030', '032', '02', N'Xã Thèn Chu Phìn'),
('01033', '032', '02', N'Xã Pố Lồ'),
('01036', '032', '02', N'Xã Bản Phùng'),
('01039', '032', '02', N'Xã Túng Sán'),
('01042', '032', '02', N'Xã Chiến Phố'),
('01045', '032', '02', N'Xã Đản Ván'),
('01048', '032', '02', N'Xã Tụ Nhân'),
('01051', '032', '02', N'Xã Tân Tiến'),
('01054', '032', '02', N'Xã Nàng Đôn'),
('01057', '032', '02', N'Xã Pờ Ly Ngài'),
('01060', '032', '02', N'Xã Sán Xả Hồ'),
('01063', '032', '02', N'Xã Bản Luốc'),
('01066', '032', '02', N'Xã Ngàm Đăng Vài'),
('01069', '032', '02', N'Xã Bản Nhùng'),
('01072', '032', '02', N'Xã Tả Sử Choóng'),
('01075', '032', '02', N'Xã Nậm Dịch'),
('01081', '032', '02', N'Xã Hồ Thầu'),
('01084', '032', '02', N'Xã Nam Sơn'),
('01087', '032', '02', N'Xã Nậm Tỵ'),
('01090', '032', '02', N'Xã Thông Nguyên'),
('01093', '032', '02', N'Xã Nậm Khòa'),
('01096', '033', '02', N'Thị trấn Cốc Pài'),
('01099', '033', '02', N'Xã Nàn Xỉn'),
('01102', '033', '02', N'Xã Bản Díu'),
('01105', '033', '02', N'Xã Chí Cà'),
('01108', '033', '02', N'Xã Xín Mần'),
('01114', '033', '02', N'Xã Thèn Phàng'),
('01117', '033', '02', N'Xã Trung Thịnh'),
('01120', '033', '02', N'Xã Pà Vầy Sủ'),
('01123', '033', '02', N'Xã Cốc Rế'),
('01126', '033', '02', N'Xã Thu Tà'),
('01129', '033', '02', N'Xã Nàn Ma'),
('01132', '033', '02', N'Xã Tả Nhìu'),
('01135', '033', '02', N'Xã Bản Ngò'),
('01138', '033', '02', N'Xã Chế Là'),
('01141', '033', '02', N'Xã Nấm Dẩn'),
('01144', '033', '02', N'Xã Quảng Nguyên'),
('01147', '033', '02', N'Xã Nà Chì'),
('01150', '033', '02', N'Xã Khuôn Lùng'),
('01153', '034', '02', N'Thị trấn Việt Quang'),
('01156', '034', '02', N'Thị trấn Vĩnh Tuy'),
('01159', '034', '02', N'Xã Tân Lập'),
('01162', '034', '02', N'Xã Tân Thành'),
('01165', '034', '02', N'Xã Đồng Tiến'),
('01168', '034', '02', N'Xã Đồng Tâm'),
('01171', '034', '02', N'Xã Tân Quang'),
('01174', '034', '02', N'Xã Thượng Bình'),
('01177', '034', '02', N'Xã Hữu Sản'),
('01180', '034', '02', N'Xã Kim Ngọc'),
('01183', '034', '02', N'Xã Việt Vinh'),
('01186', '034', '02', N'Xã Bằng Hành'),
('01189', '034', '02', N'Xã Quang Minh'),
('01192', '034', '02', N'Xã Liên Hiệp'),
('01195', '034', '02', N'Xã Vô Điếm'),
('01198', '034', '02', N'Xã Việt Hồng'),
('01201', '034', '02', N'Xã Hùng An'),
('01204', '034', '02', N'Xã Đức Xuân'),
('01207', '034', '02', N'Xã Tiên Kiều'),
('01210', '034', '02', N'Xã Vĩnh Hảo'),
('01213', '034', '02', N'Xã Vĩnh Phúc'),
('01216', '034', '02', N'Xã Đồng Yên'),
('01219', '034', '02', N'Xã Đông Thành'),
('01222', '035', '02', N'Xã Xuân Minh'),
('01225', '035', '02', N'Xã Tiên Nguyên'),
('01228', '035', '02', N'Xã Tân Nam'),
('01231', '035', '02', N'Xã Bản Rịa'),
('01234', '035', '02', N'Xã Yên Thành'),
('01237', '035', '02', N'Thị trấn Yên Bình'),
('01240', '035', '02', N'Xã Tân Trịnh'),
('01243', '035', '02', N'Xã Tân Bắc'),
('01246', '035', '02', N'Xã Bằng Lang'),
('01249', '035', '02', N'Xã Yên Hà'),
('01252', '035', '02', N'Xã Hương Sơn'),
('01255', '035', '02', N'Xã Xuân Giang'),
('01258', '035', '02', N'Xã Nà Khương'),
('01261', '035', '02', N'Xã Tiên Yên'),
('01264', '035', '02', N'Xã Vĩ Thượng'),
('01267', '040', '04', N'Phường Sông Hiến'),
('01270', '040', '04', N'Phường Sông Bằng'),
('01273', '040', '04', N'Phường Hợp Giang'),
('01276', '040', '04', N'Phường Tân Giang'),
('01279', '040', '04', N'Phường Ngọc Xuân'),
('01282', '040', '04', N'Phường Đề Thám'),
('01285', '040', '04', N'Phường Hoà Chung'),
('01288', '040', '04', N'Phường Duyệt Trung'),
('01693', '040', '04', N'Xã Vĩnh Quang'),
('01705', '040', '04', N'Xã Hưng Đạo'),
('01720', '040', '04', N'Xã Chu Trinh'),
('01290', '042', '04', N'Thị trấn Pác Miầu'),
('01291', '042', '04', N'Xã Đức Hạnh'),
('01294', '042', '04', N'Xã Lý Bôn'),
('01296', '042', '04', N'Xã Nam Cao'),
('01297', '042', '04', N'Xã Nam Quang'),
('01300', '042', '04', N'Xã Vĩnh Quang'),
('01303', '042', '04', N'Xã Quảng Lâm'),
('01304', '042', '04', N'Xã Thạch Lâm'),
('01309', '042', '04', N'Xã Vĩnh Phong'),
('01312', '042', '04', N'Xã Mông Ân'),
('01315', '042', '04', N'Xã Thái Học'),
('01316', '042', '04', N'Xã Thái Sơn'),
('01318', '042', '04', N'Xã Yên Thổ'),
('01321', '043', '04', N'Thị trấn Bảo Lạc'),
('01324', '043', '04', N'Xã Cốc Pàng'),
('01327', '043', '04', N'Xã Thượng Hà'),
('01330', '043', '04', N'Xã Cô Ba'),
('01333', '043', '04', N'Xã Bảo Toàn'),
('01336', '043', '04', N'Xã Khánh Xuân'),
('01339', '043', '04', N'Xã Xuân Trường'),
('01342', '043', '04', N'Xã Hồng Trị'),
('01343', '043', '04', N'Xã Kim Cúc'),
('01345', '043', '04', N'Xã Phan Thanh'),
('01348', '043', '04', N'Xã Hồng An'),
('01351', '043', '04', N'Xã Hưng Đạo'),
('01352', '043', '04', N'Xã Hưng Thịnh'),
('01354', '043', '04', N'Xã Huy Giáp'),
('01357', '043', '04', N'Xã Đình Phùng'),
('01359', '043', '04', N'Xã Sơn Lập'),
('01360', '043', '04', N'Xã Sơn Lộ'),
('01363', '045', '04', N'Thị trấn Thông Nông'),
('01366', '045', '04', N'Xã Cần Yên'),
('01367', '045', '04', N'Xã Cần Nông'),
('01372', '045', '04', N'Xã Lương Thông'),
('01375', '045', '04', N'Xã Đa Thông'),
('01378', '045', '04', N'Xã Ngọc Động'),
('01381', '045', '04', N'Xã Yên Sơn'),
('01384', '045', '04', N'Xã Lương Can'),
('01387', '045', '04', N'Xã Thanh Long'),
('01392', '045', '04', N'Thị trấn Xuân Hòa'),
('01393', '045', '04', N'Xã Lũng Nặm'),
('01399', '045', '04', N'Xã Trường Hà'),
('01402', '045', '04', N'Xã Cải Viên'),
('01411', '045', '04', N'Xã Nội Thôn'),
('01414', '045', '04', N'Xã Tổng Cọt'),
('01417', '045', '04', N'Xã Sóc Hà'),
('01420', '045', '04', N'Xã Thượng Thôn'),
('01429', '045', '04', N'Xã Hồng Sỹ'),
('01432', '045', '04', N'Xã Quý Quân'),
('01435', '045', '04', N'Xã Mã Ba'),
('01438', '045', '04', N'Xã Ngọc Đào'),
('01447', '047', '04', N'Thị trấn Trà Lĩnh'),
('01453', '047', '04', N'Xã Tri Phương'),
('01456', '047', '04', N'Xã Quang Hán'),
('01462', '047', '04', N'Xã Xuân Nội'),
('01465', '047', '04', N'Xã Quang Trung'),
('01468', '047', '04', N'Xã Quang Vinh'),
('01471', '047', '04', N'Xã Cao Chương'),
('01477', '047', '04', N'Thị trấn Trùng Khánh'),
('01480', '047', '04', N'Xã Ngọc Khê'),
('01481', '047', '04', N'Xã Ngọc Côn'),
('01483', '047', '04', N'Xã Phong Nậm'),
('01489', '047', '04', N'Xã Đình Phong'),
('01495', '047', '04', N'Xã Đàm Thuỷ'),
('01498', '047', '04', N'Xã Khâm Thành'),
('01501', '047', '04', N'Xã Chí Viễn'),
('01504', '047', '04', N'Xã Lăng Hiếu'),
('01507', '047', '04', N'Xã Phong Châu'),
('01516', '047', '04', N'Xã Trung Phúc'),
('01519', '047', '04', N'Xã Cao Thăng'),
('01522', '047', '04', N'Xã Đức Hồng'),
('01525', '047', '04', N'Xã Đoài Dương'),
('01534', '048', '04', N'Xã Minh Long'),
('01537', '048', '04', N'Xã Lý Quốc'),
('01540', '048', '04', N'Xã Thắng Lợi'),
('01543', '048', '04', N'Xã Đồng Loan'),
('01546', '048', '04', N'Xã Đức Quang'),
('01549', '048', '04', N'Xã Kim Loan'),
('01552', '048', '04', N'Xã Quang Long'),
('01555', '048', '04', N'Xã An Lạc'),
('01558', '048', '04', N'Thị trấn Thanh Nhật'),
('01561', '048', '04', N'Xã Vinh Quý'),
('01564', '048', '04', N'Xã Thống Nhất'),
('01567', '048', '04', N'Xã Cô Ngân'),
('01573', '048', '04', N'Xã Thị Hoa'),
('01474', '049', '04', N'Xã Quốc Toản'),
('01576', '049', '04', N'Thị trấn Quảng Uyên'),
('01579', '049', '04', N'Xã Phi Hải'),
('01582', '049', '04', N'Xã Quảng Hưng'),
('01594', '049', '04', N'Xã Độc Lập'),
('01597', '049', '04', N'Xã Cai Bộ'),
('01603', '049', '04', N'Xã Phúc Sen'),
('01606', '049', '04', N'Xã Chí Thảo'),
('01609', '049', '04', N'Xã Tự Do'),
('01615', '049', '04', N'Xã Hồng Quang'),
('01618', '049', '04', N'Xã Ngọc Động'),
('01624', '049', '04', N'Xã Hạnh Phúc'),
('01627', '049', '04', N'Thị trấn Tà Lùng'),
('01630', '049', '04', N'Xã Bế Văn Đàn'),
('01636', '049', '04', N'Xã Cách Linh'),
('01639', '049', '04', N'Xã Đại Sơn'),
('01645', '049', '04', N'Xã Tiên Thành'),
('01648', '049', '04', N'Thị trấn Hoà Thuận'),
('01651', '049', '04', N'Xã Mỹ Hưng'),
('01654', '051', '04', N'Thị trấn Nước Hai'),
('01657', '051', '04', N'Xã Dân Chủ'),
('01660', '051', '04', N'Xã Nam Tuấn'),
('01666', '051', '04', N'Xã Đại Tiến'),
('01669', '051', '04', N'Xã Đức Long'),
('01672', '051', '04', N'Xã Ngũ Lão'),
('01675', '051', '04', N'Xã Trương Lương'),
('01687', '051', '04', N'Xã Hồng Việt'),
('01696', '051', '04', N'Xã Hoàng Tung'),
('01699', '051', '04', N'Xã Nguyễn Huệ'),
('01702', '051', '04', N'Xã Quang Trung'),
('01708', '051', '04', N'Xã Bạch Đằng'),
('01711', '051', '04', N'Xã Bình Dương'),
('01714', '051', '04', N'Xã Lê Chung'),
('01723', '051', '04', N'Xã Hồng Nam'),
('01726', '052', '04', N'Thị trấn Nguyên Bình'),
('01729', '052', '04', N'Thị trấn Tĩnh Túc'),
('01732', '052', '04', N'Xã Yên Lạc'),
('01735', '052', '04', N'Xã Triệu Nguyên'),
('01738', '052', '04', N'Xã Ca Thành'),
('01744', '052', '04', N'Xã Vũ Nông'),
('01747', '052', '04', N'Xã Minh Tâm'),
('01750', '052', '04', N'Xã Thể Dục'),
('01756', '052', '04', N'Xã Mai Long'),
('01762', '052', '04', N'Xã Vũ Minh'),
('01765', '052', '04', N'Xã Hoa Thám'),
('01768', '052', '04', N'Xã Phan Thanh'),
('01771', '052', '04', N'Xã Quang Thành'),
('01774', '052', '04', N'Xã Tam Kim'),
('01777', '052', '04', N'Xã Thành Công'),
('01780', '052', '04', N'Xã Thịnh Vượng'),
('01783', '052', '04', N'Xã Hưng Đạo'),
('01786', '053', '04', N'Thị trấn Đông Khê'),
('01789', '053', '04', N'Xã Canh Tân'),
('01792', '053', '04', N'Xã Kim Đồng'),
('01795', '053', '04', N'Xã Minh Khai'),
('01801', '053', '04', N'Xã Đức Thông'),
('01804', '053', '04', N'Xã Thái Cường'),
('01807', '053', '04', N'Xã Vân Trình'),
('01810', '053', '04', N'Xã Thụy Hùng'),
('01813', '053', '04', N'Xã Quang Trọng'),
('01816', '053', '04', N'Xã Trọng Con'),
('01819', '053', '04', N'Xã Lê Lai'),
('01822', '053', '04', N'Xã Đức Long'),
('01828', '053', '04', N'Xã Lê Lợi'),
('01831', '053', '04', N'Xã Đức Xuân'),
('01834', '058', '06', N'Phường Nguyễn Thị Minh Khai'),
('01837', '058', '06', N'Phường Sông Cầu'),
('01840', '058', '06', N'Phường Đức Xuân'),
('01843', '058', '06', N'Phường Phùng Chí Kiên'),
('01846', '058', '06', N'Phường Huyền Tụng'),
('01849', '058', '06', N'Xã Dương Quang'),
('01852', '058', '06', N'Xã Nông Thượng'),
('01855', '058', '06', N'Phường Xuất Hóa'),
('01858', '060', '06', N'Xã Bằng Thành'),
('01861', '060', '06', N'Xã Nhạn Môn'),
('01864', '060', '06', N'Xã Bộc Bố'),
('01867', '060', '06', N'Xã Công Bằng'),
('01870', '060', '06', N'Xã Giáo Hiệu'),
('01873', '060', '06', N'Xã Xuân La'),
('01876', '060', '06', N'Xã An Thắng'),
('01879', '060', '06', N'Xã Cổ Linh'),
('01882', '060', '06', N'Xã Nghiên Loan'),
('01885', '060', '06', N'Xã Cao Tân'),
('01888', '061', '06', N'Thị trấn Chợ Rã'),
('01891', '061', '06', N'Xã Bành Trạch'),
('01894', '061', '06', N'Xã Phúc Lộc'),
('01897', '061', '06', N'Xã Hà Hiệu'),
('01900', '061', '06', N'Xã Cao Thượng'),
('01906', '061', '06', N'Xã Khang Ninh'),
('01909', '061', '06', N'Xã Nam Mẫu'),
('01912', '061', '06', N'Xã Thượng Giáo'),
('01915', '061', '06', N'Xã Địa Linh'),
('01918', '061', '06', N'Xã Yến Dương'),
('01921', '061', '06', N'Xã Chu Hương'),
('01924', '061', '06', N'Xã Quảng Khê'),
('01927', '061', '06', N'Xã Mỹ Phương'),
('01930', '061', '06', N'Xã Hoàng Trĩ'),
('01933', '061', '06', N'Xã Đồng Phúc'),
('01936', '062', '06', N'Thị trấn Nà Phặc'),
('01939', '062', '06', N'Xã Thượng Ân'),
('01942', '062', '06', N'Xã Bằng Vân'),
('01945', '062', '06', N'Xã Cốc Đán'),
('01948', '062', '06', N'Xã Trung Hoà'),
('01951', '062', '06', N'Xã Đức Vân'),
('01954', '062', '06', N'Thị trấn Vân Tùng'),
('01957', '062', '06', N'Xã Thượng Quan'),
('01960', '062', '06', N'Xã Hiệp Lực'),
('01963', '062', '06', N'Xã Thuần Mang'),
('01969', '063', '06', N'Thị trấn Phủ Thông'),
('01975', '063', '06', N'Xã Vi Hương'),
('01978', '063', '06', N'Xã Sĩ Bình'),
('01981', '063', '06', N'Xã Vũ Muộn'),
('01984', '063', '06', N'Xã Đôn Phong'),
('01990', '063', '06', N'Xã Lục Bình'),
('01993', '063', '06', N'Xã Tân Tú'),
('01999', '063', '06', N'Xã Nguyên Phúc'),
('02002', '063', '06', N'Xã Cao Sơn'),
('02005', '063', '06', N'Xã Quân Hà'),
('02008', '063', '06', N'Xã Cẩm Giàng'),
('02011', '063', '06', N'Xã Mỹ Thanh'),
('02014', '063', '06', N'Xã Dương Phong'),
('02017', '063', '06', N'Xã Quang Thuận'),
('02020', '064', '06', N'Thị trấn Bằng Lũng'),
('02023', '064', '06', N'Xã Xuân Lạc'),
('02026', '064', '06', N'Xã Nam Cường'),
('02029', '064', '06', N'Xã Đồng Lạc'),
('02032', '064', '06', N'Xã Tân Lập'),
('02035', '064', '06', N'Xã Bản Thi'),
('02038', '064', '06', N'Xã Quảng Bạch'),
('02041', '064', '06', N'Xã Bằng Phúc'),
('02044', '064', '06', N'Xã Yên Thịnh'),
('02047', '064', '06', N'Xã Yên Thượng'),
('02050', '064', '06', N'Xã Phương Viên'),
('02053', '064', '06', N'Xã Ngọc Phái'),
('02059', '064', '06', N'Xã Đồng Thắng'),
('02062', '064', '06', N'Xã Lương Bằng'),
('02065', '064', '06', N'Xã Bằng Lãng'),
('02068', '064', '06', N'Xã Đại Sảo'),
('02071', '064', '06', N'Xã Nghĩa Tá'),
('02077', '064', '06', N'Xã Yên Mỹ'),
('02080', '064', '06', N'Xã Bình Trung'),
('02083', '064', '06', N'Xã Yên Phong'),
('02086', '065', '06', N'Thị trấn Đồng Tâm'),
('02089', '065', '06', N'Xã Tân Sơn'),
('02092', '065', '06', N'Xã Thanh Vận'),
('02095', '065', '06', N'Xã Mai Lạp'),
('02098', '065', '06', N'Xã Hoà Mục'),
('02101', '065', '06', N'Xã Thanh Mai'),
('02104', '065', '06', N'Xã Cao Kỳ'),
('02107', '065', '06', N'Xã Nông Hạ'),
('02110', '065', '06', N'Xã Yên Cư'),
('02113', '065', '06', N'Xã Thanh Thịnh'),
('02116', '065', '06', N'Xã Yên Hân'),
('02122', '065', '06', N'Xã Như Cố'),
('02125', '065', '06', N'Xã Bình Văn'),
('02131', '065', '06', N'Xã Quảng Chu'),
('02137', '066', '06', N'Xã Văn Vũ'),
('02140', '066', '06', N'Xã Văn Lang'),
('02143', '066', '06', N'Xã Lương Thượng'),
('02146', '066', '06', N'Xã Kim Hỷ'),
('02152', '066', '06', N'Xã Cường Lợi'),
('02155', '066', '06', N'Thị trấn Yến Lạc'),
('02158', '066', '06', N'Xã Kim Lư'),
('02161', '066', '06', N'Xã Sơn Thành'),
('02170', '066', '06', N'Xã Văn Minh'),
('02173', '066', '06', N'Xã Côn Minh'),
('02176', '066', '06', N'Xã Cư Lễ'),
('02179', '066', '06', N'Xã Trần Phú'),
('02185', '066', '06', N'Xã Quang Phong'),
('02188', '066', '06', N'Xã Dương Sơn'),
('02191', '066', '06', N'Xã Xuân Dương'),
('02194', '066', '06', N'Xã Đổng Xá'),
('02197', '066', '06', N'Xã Liêm Thuỷ'),
('02200', '070', '08', N'Phường Phan Thiết'),
('02203', '070', '08', N'Phường Minh Xuân'),
('02206', '070', '08', N'Phường Tân Quang'),
('02209', '070', '08', N'Xã Tràng Đà'),
('02212', '070', '08', N'Phường Nông Tiến'),
('02215', '070', '08', N'Phường Ỷ La'),
('02216', '070', '08', N'Phường Tân Hà'),
('02218', '070', '08', N'Phường Hưng Thành'),
('02497', '070', '08', N'Xã Kim Phú'),
('02503', '070', '08', N'Xã An Khang'),
('02509', '070', '08', N'Phường Mỹ Lâm'),
('02512', '070', '08', N'Phường An Tường'),
('02515', '070', '08', N'Xã Lưỡng Vượng'),
('02521', '070', '08', N'Xã Thái Long'),
('02524', '070', '08', N'Phường Đội Cấn'),
('02233', '071', '08', N'Xã Phúc Yên'),
('02242', '071', '08', N'Xã Xuân Lập'),
('02251', '071', '08', N'Xã Khuôn Hà'),
('02266', '071', '08', N'Thị trấn Lăng Can'),
('02269', '071', '08', N'Xã Thượng Lâm'),
('02290', '071', '08', N'Xã Bình An'),
('02293', '071', '08', N'Xã Hồng Quang'),
('02296', '071', '08', N'Xã Thổ Bình'),
('02299', '071', '08', N'Xã Phúc Sơn'),
('02302', '071', '08', N'Xã Minh Quang'),
('02221', '072', '08', N'Thị trấn Na Hang'),
('02227', '072', '08', N'Xã Sinh Long'),
('02230', '072', '08', N'Xã Thượng Giáp'),
('02239', '072', '08', N'Xã Thượng Nông'),
('02245', '072', '08', N'Xã Côn Lôn'),
('02248', '072', '08', N'Xã Yên Hoa'),
('02254', '072', '08', N'Xã Hồng Thái'),
('02260', '072', '08', N'Xã Đà Vị'),
('02263', '072', '08', N'Xã Khau Tinh'),
('02275', '072', '08', N'Xã Sơn Phú'),
('02281', '072', '08', N'Xã Năng Khả'),
('02284', '072', '08', N'Xã Thanh Tương'),
('02287', '073', '08', N'Thị trấn Vĩnh Lộc'),
('02305', '073', '08', N'Xã Trung Hà'),
('02308', '073', '08', N'Xã Tân Mỹ'),
('02311', '073', '08', N'Xã Hà Lang'),
('02314', '073', '08', N'Xã Hùng Mỹ'),
('02317', '073', '08', N'Xã Yên Lập'),
('02320', '073', '08', N'Xã Tân An'),
('02323', '073', '08', N'Xã Bình Phú'),
('02326', '073', '08', N'Xã Xuân Quang'),
('02329', '073', '08', N'Xã Ngọc Hội'),
('02332', '073', '08', N'Xã Phú Bình'),
('02335', '073', '08', N'Xã Hòa Phú'),
('02338', '073', '08', N'Xã Phúc Thịnh'),
('02341', '073', '08', N'Xã Kiên Đài')
) AS src ([Code], [DistrictCode], [ProvinceCode], [Name])
INNER JOIN [dbo].[VnDistrict] d ON d.[Code] = src.[DistrictCode]
INNER JOIN [dbo].[VnProvince] p ON p.[Id] = d.[ProvinceId] AND p.[Code] = src.[ProvinceCode]
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[VnWard] w WHERE w.[Code] = src.[Code])
  AND NOT EXISTS (SELECT 1 FROM [dbo].[VnWard] w WHERE w.[DistrictId] = d.[Id] AND w.[Name] = src.[Name]);
GO

-- Thêm mới: Chèn Phường/Xã còn thiếu vào đúng Quận/Huyện và Tỉnh/Thành phố, không ghi đè dữ liệu cũ.
INSERT INTO [dbo].[VnWard] ([DistrictId], [Code], [Name])
SELECT d.[Id], src.[Code], src.[Name]
FROM (VALUES
('02344', '073', '08', N'Xã Tân Thịnh'),
('02347', '073', '08', N'Xã Trung Hòa'),
('02350', '073', '08', N'Xã Kim Bình'),
('02353', '073', '08', N'Xã Hòa An'),
('02356', '073', '08', N'Xã Vinh Quang'),
('02359', '073', '08', N'Xã Tri Phú'),
('02362', '073', '08', N'Xã Nhân Lý'),
('02365', '073', '08', N'Xã Yên Nguyên'),
('02368', '073', '08', N'Xã Linh Phú'),
('02371', '073', '08', N'Xã Bình Nhân'),
('02374', '074', '08', N'Thị trấn Tân Yên'),
('02377', '074', '08', N'Xã Yên Thuận'),
('02380', '074', '08', N'Xã Bạch Xa'),
('02383', '074', '08', N'Xã Minh Khương'),
('02386', '074', '08', N'Xã Yên Lâm'),
('02389', '074', '08', N'Xã Minh Dân'),
('02392', '074', '08', N'Xã Phù Lưu'),
('02395', '074', '08', N'Xã Minh Hương'),
('02398', '074', '08', N'Xã Yên Phú'),
('02401', '074', '08', N'Xã Tân Thành'),
('02404', '074', '08', N'Xã Bình Xa'),
('02407', '074', '08', N'Xã Thái Sơn'),
('02410', '074', '08', N'Xã Nhân Mục'),
('02413', '074', '08', N'Xã Thành Long'),
('02416', '074', '08', N'Xã Bằng Cốc'),
('02419', '074', '08', N'Xã Thái Hòa'),
('02422', '074', '08', N'Xã Đức Ninh'),
('02425', '074', '08', N'Xã Hùng Đức'),
('02431', '075', '08', N'Xã Quí Quân'),
('02434', '075', '08', N'Xã Lực Hành'),
('02437', '075', '08', N'Xã Kiến Thiết'),
('02440', '075', '08', N'Xã Trung Minh'),
('02443', '075', '08', N'Xã Chiêu Yên'),
('02446', '075', '08', N'Xã Trung Trực'),
('02449', '075', '08', N'Xã Xuân Vân'),
('02452', '075', '08', N'Xã Phúc Ninh'),
('02455', '075', '08', N'Xã Hùng Lợi'),
('02458', '075', '08', N'Xã Trung Sơn'),
('02461', '075', '08', N'Xã Tân Tiến'),
('02464', '075', '08', N'Xã Tứ Quận'),
('02467', '075', '08', N'Xã Đạo Viện'),
('02470', '075', '08', N'Xã Tân Long'),
('02473', '075', '08', N'Thị trấn Yên Sơn'),
('02476', '075', '08', N'Xã Kim Quan'),
('02479', '075', '08', N'Xã Lang Quán'),
('02482', '075', '08', N'Xã Phú Thịnh'),
('02485', '075', '08', N'Xã Công Đa'),
('02488', '075', '08', N'Xã Trung Môn'),
('02491', '075', '08', N'Xã Chân Sơn'),
('02494', '075', '08', N'Xã Thái Bình'),
('02500', '075', '08', N'Xã Tiến Bộ'),
('02506', '075', '08', N'Xã Mỹ Bằng'),
('02518', '075', '08', N'Xã Hoàng Khai'),
('02527', '075', '08', N'Xã Nhữ Hán'),
('02530', '075', '08', N'Xã Nhữ Khê'),
('02533', '075', '08', N'Xã Đội Bình'),
('02536', '076', '08', N'Thị trấn Sơn Dương'),
('02539', '076', '08', N'Xã Trung Yên'),
('02542', '076', '08', N'Xã Minh Thanh'),
('02545', '076', '08', N'Xã Tân Trào'),
('02548', '076', '08', N'Xã Vĩnh Lợi'),
('02551', '076', '08', N'Xã Thượng Ấm'),
('02554', '076', '08', N'Xã Bình Yên'),
('02557', '076', '08', N'Xã Lương Thiện'),
('02560', '076', '08', N'Xã Tú Thịnh'),
('02563', '076', '08', N'Xã Cấp Tiến'),
('02566', '076', '08', N'Xã Hợp Thành'),
('02569', '076', '08', N'Xã Phúc Ứng'),
('02572', '076', '08', N'Xã Đông Thọ'),
('02575', '076', '08', N'Xã Kháng Nhật'),
('02578', '076', '08', N'Xã Hợp Hòa'),
('02584', '076', '08', N'Xã Quyết Thắng'),
('02587', '076', '08', N'Xã Đồng Quý'),
('02590', '076', '08', N'Xã Tân Thanh'),
('02596', '076', '08', N'Xã Văn Phú'),
('02599', '076', '08', N'Xã Chi Thiết'),
('02602', '076', '08', N'Xã Đông Lợi'),
('02605', '076', '08', N'Xã Thiện Kế'),
('02608', '076', '08', N'Xã Hồng Sơn'),
('02611', '076', '08', N'Xã Phú Lương'),
('02614', '076', '08', N'Xã Ninh Lai'),
('02617', '076', '08', N'Xã Đại Phú'),
('02620', '076', '08', N'Xã Sơn Nam'),
('02623', '076', '08', N'Xã Hào Phú'),
('02626', '076', '08', N'Xã Tam Đa'),
('02632', '076', '08', N'Xã Trường Sinh'),
('02635', '080', '10', N'Phường Duyên Hải'),
('02641', '080', '10', N'Phường Lào Cai'),
('02644', '080', '10', N'Phường Cốc Lếu'),
('02647', '080', '10', N'Phường Kim Tân'),
('02650', '080', '10', N'Phường Bắc Lệnh'),
('02653', '080', '10', N'Phường Pom Hán'),
('02656', '080', '10', N'Phường Xuân Tăng'),
('02658', '080', '10', N'Phường Bình Minh'),
('02659', '080', '10', N'Xã Thống Nhất'),
('02662', '080', '10', N'Xã Đồng Tuyển'),
('02665', '080', '10', N'Xã Vạn Hoà'),
('02668', '080', '10', N'Phường Bắc Cường'),
('02671', '080', '10', N'Phường Nam Cường'),
('02674', '080', '10', N'Xã Cam Đường'),
('02677', '080', '10', N'Xã Tả Phời'),
('02680', '080', '10', N'Xã Hợp Thành'),
('02746', '080', '10', N'Xã Cốc San'),
('02683', '082', '10', N'Thị trấn Bát Xát'),
('02686', '082', '10', N'Xã A Mú Sung'),
('02689', '082', '10', N'Xã Nậm Chạc'),
('02692', '082', '10', N'Xã A Lù'),
('02695', '082', '10', N'Xã Trịnh Tường'),
('02701', '082', '10', N'Xã Y Tý'),
('02704', '082', '10', N'Xã Cốc Mỳ'),
('02707', '082', '10', N'Xã Dền Sáng'),
('02710', '082', '10', N'Xã Bản Vược'),
('02713', '082', '10', N'Xã Sàng Ma Sáo'),
('02716', '082', '10', N'Xã Bản Qua'),
('02719', '082', '10', N'Xã Mường Vi'),
('02722', '082', '10', N'Xã Dền Thàng'),
('02725', '082', '10', N'Xã Bản Xèo'),
('02728', '082', '10', N'Xã Mường Hum'),
('02731', '082', '10', N'Xã Trung Lèng Hồ'),
('02734', '082', '10', N'Xã Quang Kim'),
('02737', '082', '10', N'Xã Pa Cheo'),
('02740', '082', '10', N'Xã Nậm Pung'),
('02743', '082', '10', N'Xã Phìn Ngan'),
('02749', '082', '10', N'Xã Tòng Sành'),
('02752', '083', '10', N'Xã Pha Long'),
('02755', '083', '10', N'Xã Tả Ngải Chồ'),
('02758', '083', '10', N'Xã Tung Chung Phố'),
('02761', '083', '10', N'Thị trấn Mường Khương'),
('02764', '083', '10', N'Xã Dìn Chin'),
('02767', '083', '10', N'Xã Tả Gia Khâu'),
('02770', '083', '10', N'Xã Nậm Chảy'),
('02773', '083', '10', N'Xã Nấm Lư'),
('02776', '083', '10', N'Xã Lùng Khấu Nhin'),
('02779', '083', '10', N'Xã Thanh Bình'),
('02782', '083', '10', N'Xã Cao Sơn'),
('02785', '083', '10', N'Xã Lùng Vai'),
('02788', '083', '10', N'Xã Bản Lầu'),
('02791', '083', '10', N'Xã La Pan Tẩn'),
('02794', '083', '10', N'Xã Tả Thàng'),
('02797', '083', '10', N'Xã Bản Sen'),
('02800', '084', '10', N'Xã Nàn Sán'),
('02803', '084', '10', N'Xã Thào Chư Phìn'),
('02806', '084', '10', N'Xã Bản Mế'),
('02809', '084', '10', N'Thị trấn Si Ma Cai'),
('02812', '084', '10', N'Xã Sán Chải'),
('02818', '084', '10', N'Xã Lùng Thẩn'),
('02821', '084', '10', N'Xã Cán Cấu'),
('02824', '084', '10', N'Xã Sín Chéng'),
('02827', '084', '10', N'Xã Quan Hồ Thẩn'),
('02836', '084', '10', N'Xã Nàn Xín'),
('02839', '085', '10', N'Thị trấn Bắc Hà'),
('02842', '085', '10', N'Xã Lùng Cải'),
('02848', '085', '10', N'Xã Lùng Phình'),
('02851', '085', '10', N'Xã Tả Van Chư'),
('02854', '085', '10', N'Xã Tả Củ Tỷ'),
('02857', '085', '10', N'Xã Thải Giàng Phố'),
('02863', '085', '10', N'Xã Hoàng Thu Phố'),
('02866', '085', '10', N'Xã Bản Phố'),
('02869', '085', '10', N'Xã Bản Liền'),
('02875', '085', '10', N'Xã Na Hối'),
('02878', '085', '10', N'Xã Cốc Ly'),
('02881', '085', '10', N'Xã Nậm Mòn'),
('02884', '085', '10', N'Xã Nậm Đét'),
('02887', '085', '10', N'Xã Nậm Khánh'),
('02890', '085', '10', N'Xã Bảo Nhai'),
('02893', '085', '10', N'Xã Nậm Lúc'),
('02896', '085', '10', N'Xã Cốc Lầu'),
('02899', '085', '10', N'Xã Bản Cái'),
('02902', '086', '10', N'Thị trấn N.T Phong Hải'),
('02905', '086', '10', N'Thị trấn Phố Lu'),
('02908', '086', '10', N'Thị trấn Tằng Loỏng'),
('02911', '086', '10', N'Xã Bản Phiệt'),
('02914', '086', '10', N'Xã Bản Cầm'),
('02917', '086', '10', N'Xã Thái Niên'),
('02920', '086', '10', N'Xã Phong Niên'),
('02923', '086', '10', N'Xã Gia Phú'),
('02926', '086', '10', N'Xã Xuân Quang'),
('02929', '086', '10', N'Xã Sơn Hải'),
('02932', '086', '10', N'Xã Xuân Giao'),
('02935', '086', '10', N'Xã Trì Quang'),
('02938', '086', '10', N'Xã Sơn Hà'),
('02944', '086', '10', N'Xã Phú Nhuận'),
('02947', '087', '10', N'Thị trấn Phố Ràng'),
('02950', '087', '10', N'Xã Tân Tiến'),
('02953', '087', '10', N'Xã Nghĩa Đô'),
('02956', '087', '10', N'Xã Vĩnh Yên'),
('02959', '087', '10', N'Xã Điện Quan'),
('02962', '087', '10', N'Xã Xuân Hoà'),
('02965', '087', '10', N'Xã Tân Dương'),
('02968', '087', '10', N'Xã Thượng Hà'),
('02971', '087', '10', N'Xã Kim Sơn'),
('02974', '087', '10', N'Xã Cam Cọn'),
('02977', '087', '10', N'Xã Minh Tân'),
('02980', '087', '10', N'Xã Xuân Thượng'),
('02983', '087', '10', N'Xã Việt Tiến'),
('02986', '087', '10', N'Xã Yên Sơn'),
('02989', '087', '10', N'Xã Bảo Hà'),
('02992', '087', '10', N'Xã Lương Sơn'),
('02998', '087', '10', N'Xã Phúc Khánh'),
('03001', '088', '10', N'Phường Sa Pa'),
('03002', '088', '10', N'Phường Sa Pả'),
('03003', '088', '10', N'Phường Ô Quý Hồ'),
('03004', '088', '10', N'Xã Ngũ Chỉ Sơn'),
('03006', '088', '10', N'Phường Phan Si Păng'),
('03010', '088', '10', N'Xã Trung Chải'),
('03013', '088', '10', N'Xã Tả Phìn'),
('03016', '088', '10', N'Phường Hàm Rồng'),
('03019', '088', '10', N'Xã Hoàng Liên'),
('03022', '088', '10', N'Xã Thanh Bình'),
('03028', '088', '10', N'Phường Cầu Mây'),
('03037', '088', '10', N'Xã Mường Hoa'),
('03040', '088', '10', N'Xã Tả Van'),
('03043', '088', '10', N'Xã Mường Bo'),
('03046', '088', '10', N'Xã Bản Hồ'),
('03052', '088', '10', N'Xã Liên Minh'),
('03055', '089', '10', N'Thị trấn Khánh Yên'),
('03061', '089', '10', N'Xã Võ Lao'),
('03064', '089', '10', N'Xã Sơn Thuỷ'),
('03067', '089', '10', N'Xã Nậm Mả'),
('03070', '089', '10', N'Xã Tân Thượng'),
('03073', '089', '10', N'Xã Nậm Rạng'),
('03076', '089', '10', N'Xã Nậm Chầy'),
('03079', '089', '10', N'Xã Tân An'),
('03082', '089', '10', N'Xã Khánh Yên Thượng'),
('03085', '089', '10', N'Xã Nậm Xé'),
('03088', '089', '10', N'Xã Dần Thàng'),
('03091', '089', '10', N'Xã Chiềng Ken'),
('03094', '089', '10', N'Xã Làng Giàng'),
('03097', '089', '10', N'Xã Hoà Mạc'),
('03100', '089', '10', N'Xã Khánh Yên Trung'),
('03103', '089', '10', N'Xã Khánh Yên Hạ'),
('03106', '089', '10', N'Xã Dương Quỳ'),
('03109', '089', '10', N'Xã Nậm Tha'),
('03112', '089', '10', N'Xã Minh Lương'),
('03115', '089', '10', N'Xã Thẩm Dương'),
('03118', '089', '10', N'Xã Liêm Phú'),
('03121', '089', '10', N'Xã Nậm Xây'),
('03124', '094', '11', N'Phường Noong Bua'),
('03127', '094', '11', N'Phường Him Lam'),
('03130', '094', '11', N'Phường Thanh Bình'),
('03133', '094', '11', N'Phường Tân Thanh'),
('03136', '094', '11', N'Phường Mường Thanh'),
('03139', '094', '11', N'Phường Nam Thanh'),
('03142', '094', '11', N'Phường Thanh Trường'),
('03145', '094', '11', N'Xã Thanh Minh'),
('03316', '094', '11', N'Xã Nà Tấu'),
('03317', '094', '11', N'Xã Nà Nhạn'),
('03325', '094', '11', N'Xã Mường Phăng'),
('03326', '094', '11', N'Xã Pá Khoang'),
('03148', '095', '11', N'Phường Sông Đà'),
('03151', '095', '11', N'Phường Na Lay'),
('03184', '095', '11', N'Xã Lay Nưa'),
('03154', '096', '11', N'Xã Sín Thầu'),
('03155', '096', '11', N'Xã Sen Thượng'),
('03157', '096', '11', N'Xã Chung Chải'),
('03158', '096', '11', N'Xã Leng Su Sìn'),
('03159', '096', '11', N'Xã Pá Mỳ'),
('03160', '096', '11', N'Xã Mường Nhé'),
('03161', '096', '11', N'Xã Nậm Vì'),
('03162', '096', '11', N'Xã Nậm Kè'),
('03163', '096', '11', N'Xã Mường Toong'),
('03164', '096', '11', N'Xã Quảng Lâm'),
('03177', '096', '11', N'Xã Huổi Lếnh'),
('03172', '097', '11', N'Thị trấn Mường Chà'),
('03178', '097', '11', N'Xã Xá Tổng'),
('03181', '097', '11', N'Xã Mường Tùng'),
('03190', '097', '11', N'Xã Hừa Ngài'),
('03191', '097', '11', N'Xã Huổi Mí'),
('03193', '097', '11', N'Xã Pa Ham'),
('03194', '097', '11', N'Xã Nậm Nèn'),
('03196', '097', '11', N'Xã Huổi Lèng'),
('03197', '097', '11', N'Xã Sa Lông'),
('03200', '097', '11', N'Xã Ma Thì Hồ'),
('03201', '097', '11', N'Xã Na Sang'),
('03202', '097', '11', N'Xã Mường Mươn'),
('03217', '098', '11', N'Thị trấn Tủa Chùa'),
('03220', '098', '11', N'Xã Huổi Só'),
('03223', '098', '11', N'Xã Xín Chải'),
('03226', '098', '11', N'Xã Tả Sìn Thàng'),
('03229', '098', '11', N'Xã Lao Xả Phình'),
('03232', '098', '11', N'Xã Tả Phìn'),
('03235', '098', '11', N'Xã Tủa Thàng'),
('03238', '098', '11', N'Xã Trung Thu'),
('03241', '098', '11', N'Xã Sính Phình'),
('03244', '098', '11', N'Xã Sáng Nhè'),
('03247', '098', '11', N'Xã Mường Đun'),
('03250', '098', '11', N'Xã Mường Báng'),
('03253', '099', '11', N'Thị trấn Tuần Giáo'),
('03259', '099', '11', N'Xã Phình Sáng'),
('03260', '099', '11', N'Xã Rạng Đông'),
('03262', '099', '11', N'Xã Mùn Chung'),
('03263', '099', '11', N'Xã Nà Tòng'),
('03265', '099', '11', N'Xã Ta Ma'),
('03268', '099', '11', N'Xã Mường Mùn'),
('03269', '099', '11', N'Xã Pú Xi'),
('03271', '099', '11', N'Xã Pú Nhung'),
('03274', '099', '11', N'Xã Quài Nưa'),
('03277', '099', '11', N'Xã Mường Thín'),
('03280', '099', '11', N'Xã Tỏa Tình'),
('03283', '099', '11', N'Xã Nà Sáy'),
('03284', '099', '11', N'Xã Mường Khong'),
('03289', '099', '11', N'Xã Quài Cang'),
('03295', '099', '11', N'Xã Quài Tở'),
('03298', '099', '11', N'Xã Chiềng Sinh'),
('03299', '099', '11', N'Xã Chiềng Đông'),
('03304', '099', '11', N'Xã Tênh Phông'),
('03319', '100', '11', N'Xã Mường Pồn'),
('03322', '100', '11', N'Xã Thanh Nưa'),
('03323', '100', '11', N'Xã Hua Thanh'),
('03328', '100', '11', N'Xã Thanh Luông'),
('03331', '100', '11', N'Xã Thanh Hưng'),
('03334', '100', '11', N'Xã Thanh Xương'),
('03337', '100', '11', N'Xã Thanh Chăn'),
('03340', '100', '11', N'Xã Pa Thơm'),
('03343', '100', '11', N'Xã Thanh An'),
('03346', '100', '11', N'Xã Thanh Yên'),
('03349', '100', '11', N'Xã Noong Luống'),
('03352', '100', '11', N'Xã Noọng Hẹt'),
('03355', '100', '11', N'Xã Sam Mứn'),
('03356', '100', '11', N'Xã Pom Lót'),
('03358', '100', '11', N'Xã Núa Ngam'),
('03359', '100', '11', N'Xã Hẹ Muông'),
('03361', '100', '11', N'Xã Na Ư'),
('03364', '100', '11', N'Xã Mường Nhà'),
('03365', '100', '11', N'Xã Na Tông'),
('03367', '100', '11', N'Xã Mường Lói'),
('03368', '100', '11', N'Xã Phu Luông'),
('03203', '101', '11', N'Thị trấn Điện Biên Đông'),
('03205', '101', '11', N'Xã Na Son'),
('03208', '101', '11', N'Xã Phì Nhừ'),
('03211', '101', '11', N'Xã Chiềng Sơ'),
('03214', '101', '11', N'Xã Mường Luân'),
('03370', '101', '11', N'Xã Pú Nhi'),
('03371', '101', '11', N'Xã Nong U'),
('03373', '101', '11', N'Xã Xa Dung'),
('03376', '101', '11', N'Xã Keo Lôm'),
('03379', '101', '11', N'Xã Luân Giới'),
('03382', '101', '11', N'Xã Phình Giàng'),
('03383', '101', '11', N'Xã Pú Hồng'),
('03384', '101', '11', N'Xã Tìa Dình'),
('03385', '101', '11', N'Xã Háng Lìa'),
('03256', '102', '11', N'Thị trấn Mường Ảng'),
('03286', '102', '11', N'Xã Mường Đăng'),
('03287', '102', '11', N'Xã Ngối Cáy'),
('03292', '102', '11', N'Xã Ẳng Tở'),
('03301', '102', '11', N'Xã Búng Lao'),
('03302', '102', '11', N'Xã Xuân Lao'),
('03307', '102', '11', N'Xã Ẳng Nưa'),
('03310', '102', '11', N'Xã Ẳng Cang'),
('03312', '102', '11', N'Xã Nặm Lịch'),
('03313', '102', '11', N'Xã Mường Lạn'),
('03156', '103', '11', N'Xã Nậm Tin'),
('03165', '103', '11', N'Xã Pa Tần'),
('03166', '103', '11', N'Xã Chà Cang'),
('03167', '103', '11', N'Xã Na Cô Sa'),
('03168', '103', '11', N'Xã Nà Khoa'),
('03169', '103', '11', N'Xã Nà Hỳ'),
('03170', '103', '11', N'Xã Nà Bủng'),
('03171', '103', '11', N'Xã Nậm Nhừ'),
('03173', '103', '11', N'Xã Nậm Chua'),
('03174', '103', '11', N'Xã Nậm Khăn'),
('03175', '103', '11', N'Xã Chà Tở'),
('03176', '103', '11', N'Xã Vàng Đán'),
('03187', '103', '11', N'Xã Chà Nưa'),
('03198', '103', '11', N'Xã Phìn Hồ'),
('03199', '103', '11', N'Xã Si Pa Phìn'),
('03386', '105', '12', N'Phường Quyết Thắng'),
('03387', '105', '12', N'Phường Tân Phong'),
('03388', '105', '12', N'Phường Quyết Tiến'),
('03389', '105', '12', N'Phường Đoàn Kết'),
('03403', '105', '12', N'Xã Sùng Phài'),
('03408', '105', '12', N'Phường Đông Phong'),
('03409', '105', '12', N'Xã San Thàng'),
('03390', '106', '12', N'Thị trấn Tam Đường'),
('03394', '106', '12', N'Xã Thèn Sin'),
('03400', '106', '12', N'Xã Tả Lèng'),
('03405', '106', '12', N'Xã Giang Ma'),
('03406', '106', '12', N'Xã Hồ Thầu'),
('03412', '106', '12', N'Xã Bình Lư'),
('03413', '106', '12', N'Xã Sơn Bình'),
('03415', '106', '12', N'Xã Nùng Nàng'),
('03418', '106', '12', N'Xã Bản Giang'),
('03421', '106', '12', N'Xã Bản Hon'),
('03424', '106', '12', N'Xã Bản Bo'),
('03427', '106', '12', N'Xã Nà Tăm'),
('03430', '106', '12', N'Xã Khun Há'),
('03433', '107', '12', N'Thị trấn Mường Tè'),
('03436', '107', '12', N'Xã Thu Lũm'),
('03439', '107', '12', N'Xã Ka Lăng'),
('03440', '107', '12', N'Xã Tá Bạ'),
('03442', '107', '12', N'Xã Pa ủ'),
('03445', '107', '12', N'Xã Mường Tè'),
('03448', '107', '12', N'Xã Pa Vệ Sử'),
('03451', '107', '12', N'Xã Mù Cả'),
('03454', '107', '12', N'Xã Bum Tở'),
('03457', '107', '12', N'Xã Nậm Khao'),
('03463', '107', '12', N'Xã Tà Tổng'),
('03466', '107', '12', N'Xã Bum Nưa'),
('03467', '107', '12', N'Xã Vàng San'),
('03469', '107', '12', N'Xã Kan Hồ'),
('03478', '108', '12', N'Thị trấn Sìn Hồ'),
('03487', '108', '12', N'Xã Chăn Nưa'),
('03493', '108', '12', N'Xã Pa Tần'),
('03496', '108', '12', N'Xã Phìn Hồ'),
('03499', '108', '12', N'Xã Hồng Thu'),
('03505', '108', '12', N'Xã Phăng Sô Lin'),
('03508', '108', '12', N'Xã Ma Quai'),
('03509', '108', '12', N'Xã Lùng Thàng'),
('03511', '108', '12', N'Xã Tả Phìn'),
('03514', '108', '12', N'Xã Sà Dề Phìn'),
('03517', '108', '12', N'Xã Nậm Tăm'),
('03520', '108', '12', N'Xã Tả Ngảo'),
('03523', '108', '12', N'Xã Pu Sam Cáp'),
('03526', '108', '12', N'Xã Nậm Cha'),
('03527', '108', '12', N'Xã Pa Khoá'),
('03529', '108', '12', N'Xã Làng Mô'),
('03532', '108', '12', N'Xã Noong Hẻo'),
('03535', '108', '12', N'Xã Nậm Mạ'),
('03538', '108', '12', N'Xã Căn Co'),
('03541', '108', '12', N'Xã Tủa Sín Chải'),
('03544', '108', '12', N'Xã Nậm Cuổi'),
('03547', '108', '12', N'Xã Nậm Hăn'),
('03391', '109', '12', N'Xã Lả Nhì Thàng'),
('03490', '109', '12', N'Xã Huổi Luông'),
('03549', '109', '12', N'Thị trấn Phong Thổ'),
('03550', '109', '12', N'Xã Sì Lở Lầu'),
('03553', '109', '12', N'Xã Mồ Sì San'),
('03559', '109', '12', N'Xã Pa Vây Sử'),
('03562', '109', '12', N'Xã Vàng Ma Chải'),
('03565', '109', '12', N'Xã Tông Qua Lìn'),
('03568', '109', '12', N'Xã Mù Sang'),
('03571', '109', '12', N'Xã Dào San'),
('03574', '109', '12', N'Xã Ma Ly Pho'),
('03577', '109', '12', N'Xã Bản Lang'),
('03580', '109', '12', N'Xã Hoang Thèn'),
('03583', '109', '12', N'Xã Khổng Lào'),
('03586', '109', '12', N'Xã Nậm Xe'),
('03589', '109', '12', N'Xã Mường So'),
('03592', '109', '12', N'Xã Sin Suối Hồ'),
('03595', '110', '12', N'Thị trấn Than Uyên'),
('03618', '110', '12', N'Xã Phúc Than'),
('03619', '110', '12', N'Xã Mường Than'),
('03625', '110', '12', N'Xã Mường Mít'),
('03628', '110', '12', N'Xã Pha Mu'),
('03631', '110', '12', N'Xã Mường Cang'),
('03632', '110', '12', N'Xã Hua Nà'),
('03634', '110', '12', N'Xã Tà Hừa'),
('03637', '110', '12', N'Xã Mường Kim'),
('03638', '110', '12', N'Xã Tà Mung'),
('03640', '110', '12', N'Xã Tà Gia'),
('03643', '110', '12', N'Xã Khoen On'),
('03598', '111', '12', N'Thị trấn Tân Uyên'),
('03601', '111', '12', N'Xã Mường Khoa'),
('03602', '111', '12', N'Xã Phúc Khoa'),
('03604', '111', '12', N'Xã Thân Thuộc'),
('03605', '111', '12', N'Xã Trung Đồng'),
('03607', '111', '12', N'Xã Hố Mít'),
('03610', '111', '12', N'Xã Nậm Cần'),
('03613', '111', '12', N'Xã Nậm Sỏ'),
('03616', '111', '12', N'Xã Pắc Ta'),
('03622', '111', '12', N'Xã Tà Mít'),
('03434', '112', '12', N'Thị trấn Nậm Nhùn'),
('03460', '112', '12', N'Xã Hua Bun'),
('03472', '112', '12', N'Xã Mường Mô'),
('03473', '112', '12', N'Xã Nậm Chà'),
('03474', '112', '12', N'Xã Nậm Manh'),
('03475', '112', '12', N'Xã Nậm Hàng'),
('03481', '112', '12', N'Xã Lê Lợi'),
('03484', '112', '12', N'Xã Pú Đao'),
('03488', '112', '12', N'Xã Nậm Pì'),
('03502', '112', '12', N'Xã Nậm Ban'),
('03503', '112', '12', N'Xã Trung Chải'),
('03646', '116', '14', N'Phường Chiềng Lề'),
('03649', '116', '14', N'Phường Tô Hiệu'),
('03652', '116', '14', N'Phường Quyết Thắng'),
('03655', '116', '14', N'Phường Quyết Tâm'),
('03658', '116', '14', N'Xã Chiềng Cọ'),
('03661', '116', '14', N'Xã Chiềng Đen'),
('03664', '116', '14', N'Xã Chiềng Xôm'),
('03667', '116', '14', N'Phường Chiềng An'),
('03670', '116', '14', N'Phường Chiềng Cơi'),
('03673', '116', '14', N'Xã Chiềng Ngần'),
('03676', '116', '14', N'Xã Hua La'),
('03679', '116', '14', N'Phường Chiềng Sinh'),
('03682', '118', '14', N'Xã Mường Chiên'),
('03685', '118', '14', N'Xã Cà Nàng'),
('03688', '118', '14', N'Xã Chiềng Khay'),
('03694', '118', '14', N'Xã Mường Giôn'),
('03697', '118', '14', N'Xã Pá Ma Pha Khinh'),
('03700', '118', '14', N'Xã Chiềng Ơn'),
('03703', '118', '14', N'Xã Mường Giàng'),
('03706', '118', '14', N'Xã Chiềng Bằng'),
('03709', '118', '14', N'Xã Mường Sại'),
('03712', '118', '14', N'Xã Nậm ét'),
('03718', '118', '14', N'Xã Chiềng Khoang'),
('03721', '119', '14', N'Thị trấn Thuận Châu'),
('03724', '119', '14', N'Xã Phổng Lái'),
('03727', '119', '14', N'Xã Mường é'),
('03730', '119', '14', N'Xã Chiềng Pha'),
('03733', '119', '14', N'Xã Chiềng La')
) AS src ([Code], [DistrictCode], [ProvinceCode], [Name])
INNER JOIN [dbo].[VnDistrict] d ON d.[Code] = src.[DistrictCode]
INNER JOIN [dbo].[VnProvince] p ON p.[Id] = d.[ProvinceId] AND p.[Code] = src.[ProvinceCode]
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[VnWard] w WHERE w.[Code] = src.[Code])
  AND NOT EXISTS (SELECT 1 FROM [dbo].[VnWard] w WHERE w.[DistrictId] = d.[Id] AND w.[Name] = src.[Name]);
GO

-- Thêm mới: Chèn Phường/Xã còn thiếu vào đúng Quận/Huyện và Tỉnh/Thành phố, không ghi đè dữ liệu cũ.
INSERT INTO [dbo].[VnWard] ([DistrictId], [Code], [Name])
SELECT d.[Id], src.[Code], src.[Name]
FROM (VALUES
('03736', '119', '14', N'Xã Chiềng Ngàm'),
('03739', '119', '14', N'Xã Liệp Tè'),
('03742', '119', '14', N'Xã é Tòng'),
('03745', '119', '14', N'Xã Phổng Lập'),
('03748', '119', '14', N'Xã Phổng Lăng'),
('03751', '119', '14', N'Xã Chiềng Ly'),
('03754', '119', '14', N'Xã Noong Lay'),
('03757', '119', '14', N'Xã Mường Khiêng'),
('03760', '119', '14', N'Xã Mường Bám'),
('03763', '119', '14', N'Xã Long Hẹ'),
('03766', '119', '14', N'Xã Chiềng Bôm'),
('03769', '119', '14', N'Xã Thôm Mòn'),
('03772', '119', '14', N'Xã Tông Lạnh'),
('03775', '119', '14', N'Xã Tông Cọ'),
('03778', '119', '14', N'Xã Bó Mười'),
('03781', '119', '14', N'Xã Co Mạ'),
('03784', '119', '14', N'Xã Púng Tra'),
('03787', '119', '14', N'Xã Chiềng Pấc'),
('03790', '119', '14', N'Xã Nậm Lầu'),
('03793', '119', '14', N'Xã Bon Phặng'),
('03796', '119', '14', N'Xã Co Tòng'),
('03799', '119', '14', N'Xã Muổi Nọi'),
('03802', '119', '14', N'Xã Pá Lông'),
('03805', '119', '14', N'Xã Bản Lầm'),
('03808', '120', '14', N'Thị trấn Ít Ong'),
('03811', '120', '14', N'Xã Nậm Giôn'),
('03814', '120', '14', N'Xã Chiềng Lao'),
('03817', '120', '14', N'Xã Hua Trai'),
('03820', '120', '14', N'Xã Ngọc Chiến'),
('03823', '120', '14', N'Xã Mường Trai'),
('03826', '120', '14', N'Xã Nậm Păm'),
('03829', '120', '14', N'Xã Chiềng Muôn'),
('03832', '120', '14', N'Xã Chiềng Ân'),
('03835', '120', '14', N'Xã Pi Toong'),
('03838', '120', '14', N'Xã Chiềng Công'),
('03841', '120', '14', N'Xã Tạ Bú'),
('03844', '120', '14', N'Xã Chiềng San'),
('03847', '120', '14', N'Xã Mường Bú'),
('03850', '120', '14', N'Xã Chiềng Hoa'),
('03853', '120', '14', N'Xã Mường Chùm'),
('03856', '121', '14', N'Thị trấn Bắc Yên'),
('03859', '121', '14', N'Xã Phiêng Ban'),
('03862', '121', '14', N'Xã Hang Chú'),
('03865', '121', '14', N'Xã Xím Vàng'),
('03868', '121', '14', N'Xã Tà Xùa'),
('03869', '121', '14', N'Xã Háng Đồng'),
('03871', '121', '14', N'Xã Pắc Ngà'),
('03874', '121', '14', N'Xã Làng Chếu'),
('03877', '121', '14', N'Xã Chim Vàn'),
('03880', '121', '14', N'Xã Mường Khoa'),
('03883', '121', '14', N'Xã Song Pe'),
('03886', '121', '14', N'Xã Hồng Ngài'),
('03889', '121', '14', N'Xã Tạ Khoa'),
('03890', '121', '14', N'Xã Hua Nhàn'),
('03892', '121', '14', N'Xã Phiêng Côn'),
('03895', '121', '14', N'Xã Chiềng Sại'),
('03898', '122', '14', N'Thị trấn Phù Yên'),
('03901', '122', '14', N'Xã Suối Tọ'),
('03904', '122', '14', N'Xã Mường Thải'),
('03907', '122', '14', N'Xã Mường Cơi'),
('03910', '122', '14', N'Xã Quang Huy'),
('03913', '122', '14', N'Xã Huy Bắc'),
('03916', '122', '14', N'Xã Huy Thượng'),
('03919', '122', '14', N'Xã Tân Lang'),
('03922', '122', '14', N'Xã Gia Phù'),
('03925', '122', '14', N'Xã Tường Phù'),
('03928', '122', '14', N'Xã Huy Hạ'),
('03931', '122', '14', N'Xã Huy Tân'),
('03934', '122', '14', N'Xã Mường Lang'),
('03937', '122', '14', N'Xã Suối Bau'),
('03940', '122', '14', N'Xã Huy Tường'),
('03943', '122', '14', N'Xã Mường Do'),
('03946', '122', '14', N'Xã Sập Xa'),
('03949', '122', '14', N'Xã Tường Thượng'),
('03952', '122', '14', N'Xã Tường Tiến'),
('03955', '122', '14', N'Xã Tường Phong'),
('03958', '122', '14', N'Xã Tường Hạ'),
('03961', '122', '14', N'Xã Kim Bon'),
('03964', '122', '14', N'Xã Mường Bang'),
('03967', '122', '14', N'Xã Đá Đỏ'),
('03970', '122', '14', N'Xã Tân Phong'),
('03973', '122', '14', N'Xã Nam Phong'),
('03976', '122', '14', N'Xã Bắc Phong'),
('03979', '123', '14', N'Thị trấn Mộc Châu'),
('03982', '123', '14', N'Thị trấn NT Mộc Châu'),
('03985', '123', '14', N'Xã Chiềng Sơn'),
('03988', '123', '14', N'Xã Tân Hợp'),
('03991', '123', '14', N'Xã Qui Hướng'),
('03997', '123', '14', N'Xã Tân Lập'),
('04000', '123', '14', N'Xã Nà Mường'),
('04003', '123', '14', N'Xã Tà Lai'),
('04012', '123', '14', N'Xã Chiềng Hắc'),
('04015', '123', '14', N'Xã Hua Păng'),
('04024', '123', '14', N'Xã Chiềng Khừa'),
('04027', '123', '14', N'Xã Mường Sang'),
('04030', '123', '14', N'Xã Đông Sang'),
('04033', '123', '14', N'Xã Phiêng Luông'),
('04045', '123', '14', N'Xã Lóng Sập'),
('04060', '124', '14', N'Thị trấn Yên Châu'),
('04063', '124', '14', N'Xã Chiềng Đông'),
('04066', '124', '14', N'Xã Sập Vạt'),
('04069', '124', '14', N'Xã Chiềng Sàng'),
('04072', '124', '14', N'Xã Chiềng Pằn'),
('04075', '124', '14', N'Xã Viêng Lán'),
('04078', '124', '14', N'Xã Chiềng Hặc'),
('04081', '124', '14', N'Xã Mường Lựm'),
('04084', '124', '14', N'Xã Chiềng On'),
('04087', '124', '14', N'Xã Yên Sơn'),
('04090', '124', '14', N'Xã Chiềng Khoi'),
('04093', '124', '14', N'Xã Tú Nang'),
('04096', '124', '14', N'Xã Lóng Phiêng'),
('04099', '124', '14', N'Xã Phiêng Khoài'),
('04102', '124', '14', N'Xã Chiềng Tương'),
('04105', '125', '14', N'Thị trấn Hát Lót'),
('04108', '125', '14', N'Xã Chiềng Sung'),
('04111', '125', '14', N'Xã Mường Bằng'),
('04114', '125', '14', N'Xã Chiềng Chăn'),
('04117', '125', '14', N'Xã Mương Chanh'),
('04120', '125', '14', N'Xã Chiềng Ban'),
('04123', '125', '14', N'Xã Chiềng Mung'),
('04126', '125', '14', N'Xã Mường Bon'),
('04129', '125', '14', N'Xã Chiềng Chung'),
('04132', '125', '14', N'Xã Chiềng Mai'),
('04135', '125', '14', N'Xã Hát Lót'),
('04136', '125', '14', N'Xã Nà Pó'),
('04138', '125', '14', N'Xã Cò Nòi'),
('04141', '125', '14', N'Xã Chiềng Nơi'),
('04144', '125', '14', N'Xã Phiêng Cằm'),
('04147', '125', '14', N'Xã Chiềng Dong'),
('04150', '125', '14', N'Xã Chiềng Kheo'),
('04153', '125', '14', N'Xã Chiềng Ve'),
('04156', '125', '14', N'Xã Chiềng Lương'),
('04159', '125', '14', N'Xã Phiêng Pằn'),
('04162', '125', '14', N'Xã Nà Ơt'),
('04165', '125', '14', N'Xã Tà Hộc'),
('04168', '126', '14', N'Thị trấn Sông Mã'),
('04171', '126', '14', N'Xã Bó Sinh'),
('04174', '126', '14', N'Xã Pú Pẩu'),
('04177', '126', '14', N'Xã Chiềng Phung'),
('04180', '126', '14', N'Xã Chiềng En'),
('04183', '126', '14', N'Xã Mường Lầm'),
('04186', '126', '14', N'Xã Nậm Ty'),
('04189', '126', '14', N'Xã Đứa Mòn'),
('04192', '126', '14', N'Xã Yên Hưng'),
('04195', '126', '14', N'Xã Chiềng Sơ'),
('04198', '126', '14', N'Xã Nà Nghịu'),
('04201', '126', '14', N'Xã Nậm Mằn'),
('04204', '126', '14', N'Xã Chiềng Khoong'),
('04207', '126', '14', N'Xã Chiềng Cang'),
('04210', '126', '14', N'Xã Huổi Một'),
('04213', '126', '14', N'Xã Mường Sai'),
('04216', '126', '14', N'Xã Mường Cai'),
('04219', '126', '14', N'Xã Mường Hung'),
('04222', '126', '14', N'Xã Chiềng Khương'),
('04225', '127', '14', N'Xã Sam Kha'),
('04228', '127', '14', N'Xã Púng Bánh'),
('04231', '127', '14', N'Xã Sốp Cộp'),
('04234', '127', '14', N'Xã Dồm Cang'),
('04237', '127', '14', N'Xã Nậm Lạnh'),
('04240', '127', '14', N'Xã Mường Lèo'),
('04243', '127', '14', N'Xã Mường Và'),
('04246', '127', '14', N'Xã Mường Lạn'),
('03994', '128', '14', N'Xã Suối Bàng'),
('04006', '128', '14', N'Xã Song Khủa'),
('04009', '128', '14', N'Xã Liên Hoà'),
('04018', '128', '14', N'Xã Tô Múa'),
('04021', '128', '14', N'Xã Mường Tè'),
('04036', '128', '14', N'Xã Chiềng Khoa'),
('04039', '128', '14', N'Xã Mường Men'),
('04042', '128', '14', N'Xã Quang Minh'),
('04048', '128', '14', N'Xã Vân Hồ'),
('04051', '128', '14', N'Xã Lóng Luông'),
('04054', '128', '14', N'Xã Chiềng Yên'),
('04056', '128', '14', N'Xã Chiềng Xuân'),
('04057', '128', '14', N'Xã Xuân Nha'),
('04058', '128', '14', N'Xã Tân Xuân'),
('04249', '132', '15', N'Phường Yên Thịnh'),
('04252', '132', '15', N'Phường Yên Ninh'),
('04255', '132', '15', N'Phường Minh Tân'),
('04258', '132', '15', N'Phường Nguyễn Thái Học'),
('04261', '132', '15', N'Phường Đồng Tâm'),
('04264', '132', '15', N'Phường Hồng Hà'),
('04270', '132', '15', N'Xã Minh Bảo'),
('04273', '132', '15', N'Phường Nam Cường'),
('04276', '132', '15', N'Xã Tuy Lộc'),
('04279', '132', '15', N'Xã Tân Thịnh'),
('04540', '132', '15', N'Xã Âu Lâu'),
('04543', '132', '15', N'Xã Giới Phiên'),
('04546', '132', '15', N'Phường Hợp Minh'),
('04558', '132', '15', N'Xã Văn Phú'),
('04282', '133', '15', N'Phường Pú Trạng'),
('04285', '133', '15', N'Phường Trung Tâm'),
('04288', '133', '15', N'Phường Tân An'),
('04291', '133', '15', N'Phường Cầu Thia'),
('04294', '133', '15', N'Xã Nghĩa Lợi'),
('04297', '133', '15', N'Xã Nghĩa Phúc'),
('04300', '133', '15', N'Xã Nghĩa An'),
('04624', '133', '15', N'Xã Nghĩa Lộ'),
('04660', '133', '15', N'Xã Sơn A'),
('04663', '133', '15', N'Xã Phù Nham'),
('04675', '133', '15', N'Xã Thanh Lương'),
('04678', '133', '15', N'Xã Hạnh Sơn'),
('04681', '133', '15', N'Xã Phúc Sơn'),
('04684', '133', '15', N'Xã Thạch Lương'),
('04303', '135', '15', N'Thị trấn Yên Thế'),
('04306', '135', '15', N'Xã Tân Phượng'),
('04309', '135', '15', N'Xã Lâm Thượng'),
('04312', '135', '15', N'Xã Khánh Thiện'),
('04315', '135', '15', N'Xã Minh Chuẩn'),
('04318', '135', '15', N'Xã Mai Sơn'),
('04321', '135', '15', N'Xã Khai Trung'),
('04324', '135', '15', N'Xã Mường Lai'),
('04327', '135', '15', N'Xã An Lạc'),
('04330', '135', '15', N'Xã Minh Xuân'),
('04333', '135', '15', N'Xã Tô Mậu'),
('04336', '135', '15', N'Xã Tân Lĩnh'),
('04339', '135', '15', N'Xã Yên Thắng'),
('04342', '135', '15', N'Xã Khánh Hoà'),
('04345', '135', '15', N'Xã Vĩnh Lạc'),
('04348', '135', '15', N'Xã Liễu Đô'),
('04351', '135', '15', N'Xã Động Quan'),
('04354', '135', '15', N'Xã Tân Lập'),
('04357', '135', '15', N'Xã Minh Tiến'),
('04360', '135', '15', N'Xã Trúc Lâu'),
('04363', '135', '15', N'Xã Phúc Lợi'),
('04366', '135', '15', N'Xã Phan Thanh'),
('04369', '135', '15', N'Xã An Phú'),
('04372', '135', '15', N'Xã Trung Tâm'),
('04375', '136', '15', N'Thị trấn Mậu A'),
('04378', '136', '15', N'Xã Lang Thíp'),
('04381', '136', '15', N'Xã Lâm Giang'),
('04384', '136', '15', N'Xã Châu Quế Thượng'),
('04387', '136', '15', N'Xã Châu Quế Hạ'),
('04390', '136', '15', N'Xã An Bình'),
('04393', '136', '15', N'Xã Quang Minh'),
('04396', '136', '15', N'Xã Đông An'),
('04399', '136', '15', N'Xã Đông Cuông'),
('04402', '136', '15', N'Xã Phong Dụ Hạ'),
('04405', '136', '15', N'Xã Mậu Đông'),
('04408', '136', '15', N'Xã Ngòi A'),
('04411', '136', '15', N'Xã Xuân Tầm'),
('04414', '136', '15', N'Xã Tân Hợp'),
('04417', '136', '15', N'Xã An Thịnh'),
('04420', '136', '15', N'Xã Yên Thái'),
('04423', '136', '15', N'Xã Phong Dụ Thượng'),
('04426', '136', '15', N'Xã Yên Hợp'),
('04429', '136', '15', N'Xã Đại Sơn'),
('04435', '136', '15', N'Xã Đại Phác'),
('04438', '136', '15', N'Xã Yên Phú'),
('04441', '136', '15', N'Xã Xuân Ái'),
('04447', '136', '15', N'Xã Viễn Sơn'),
('04450', '136', '15', N'Xã Mỏ Vàng'),
('04453', '136', '15', N'Xã Nà Hẩu'),
('04456', '137', '15', N'Thị trấn Mù Căng Chải'),
('04459', '137', '15', N'Xã Hồ Bốn'),
('04462', '137', '15', N'Xã Nậm Có'),
('04465', '137', '15', N'Xã Khao Mang'),
('04468', '137', '15', N'Xã Mồ Dề'),
('04471', '137', '15', N'Xã Chế Cu Nha'),
('04474', '137', '15', N'Xã Lao Chải'),
('04477', '137', '15', N'Xã Kim Nọi'),
('04480', '137', '15', N'Xã Cao Phạ'),
('04483', '137', '15', N'Xã La Pán Tẩn'),
('04486', '137', '15', N'Xã Dế Su Phình'),
('04489', '137', '15', N'Xã Chế Tạo'),
('04492', '137', '15', N'Xã Púng Luông'),
('04495', '137', '15', N'Xã Nậm Khắt'),
('04498', '138', '15', N'Thị trấn Cổ Phúc'),
('04501', '138', '15', N'Xã Tân Đồng'),
('04504', '138', '15', N'Xã Báo Đáp'),
('04510', '138', '15', N'Xã Thành Thịnh'),
('04513', '138', '15', N'Xã Hòa Cuông'),
('04516', '138', '15', N'Xã Minh Quán'),
('04519', '138', '15', N'Xã Quy Mông'),
('04522', '138', '15', N'Xã Cường Thịnh'),
('04525', '138', '15', N'Xã Kiên Thành'),
('04531', '138', '15', N'Xã Y Can'),
('04537', '138', '15', N'Xã Lương Thịnh'),
('04564', '138', '15', N'Xã Việt Cường'),
('04567', '138', '15', N'Xã Minh Quân'),
('04570', '138', '15', N'Xã Hồng Ca'),
('04573', '138', '15', N'Xã Hưng Thịnh'),
('04576', '138', '15', N'Xã Hưng Khánh'),
('04579', '138', '15', N'Xã Việt Hồng'),
('04582', '138', '15', N'Xã Vân Hội'),
('04585', '139', '15', N'Thị trấn Trạm Tấu'),
('04588', '139', '15', N'Xã Túc Đán'),
('04591', '139', '15', N'Xã Pá Lau'),
('04594', '139', '15', N'Xã Xà Hồ'),
('04597', '139', '15', N'Xã Phình Hồ'),
('04600', '139', '15', N'Xã Trạm Tấu'),
('04603', '139', '15', N'Xã Tà Si Láng'),
('04606', '139', '15', N'Xã Pá Hu'),
('04609', '139', '15', N'Xã Làng Nhì'),
('04612', '139', '15', N'Xã Bản Công'),
('04615', '139', '15', N'Xã Bản Mù'),
('04618', '139', '15', N'Xã Hát Lìu'),
('04621', '140', '15', N'Thị trấn NT Liên Sơn'),
('04627', '140', '15', N'Thị trấn NT Trần Phú'),
('04630', '140', '15', N'Xã Tú Lệ'),
('04633', '140', '15', N'Xã Nậm Búng'),
('04636', '140', '15', N'Xã Gia Hội'),
('04639', '140', '15', N'Xã Sùng Đô'),
('04642', '140', '15', N'Xã Nậm Mười'),
('04645', '140', '15', N'Xã An Lương'),
('04648', '140', '15', N'Xã Nậm Lành'),
('04651', '140', '15', N'Xã Sơn Lương'),
('04654', '140', '15', N'Xã Suối Quyền'),
('04657', '140', '15', N'Xã Suối Giàng'),
('04666', '140', '15', N'Xã Nghĩa Sơn'),
('04669', '140', '15', N'Xã Suối Bu'),
('04672', '140', '15', N'Thị trấn Sơn Thịnh'),
('04687', '140', '15', N'Xã Đại Lịch'),
('04690', '140', '15', N'Xã Đồng Khê'),
('04693', '140', '15', N'Xã Cát Thịnh'),
('04696', '140', '15', N'Xã Tân Thịnh'),
('04699', '140', '15', N'Xã Chấn Thịnh'),
('04702', '140', '15', N'Xã Bình Thuận'),
('04705', '140', '15', N'Xã Thượng Bằng La'),
('04708', '140', '15', N'Xã Minh An'),
('04711', '140', '15', N'Xã Nghĩa Tâm'),
('04714', '141', '15', N'Thị trấn Yên Bình'),
('04717', '141', '15', N'Thị trấn Thác Bà'),
('04720', '141', '15', N'Xã Xuân Long'),
('04726', '141', '15', N'Xã Cảm Nhân'),
('04729', '141', '15', N'Xã Ngọc Chấn'),
('04732', '141', '15', N'Xã Tân Nguyên'),
('04735', '141', '15', N'Xã Phúc Ninh'),
('04738', '141', '15', N'Xã Bảo Ái'),
('04741', '141', '15', N'Xã Mỹ Gia'),
('04744', '141', '15', N'Xã Xuân Lai'),
('04747', '141', '15', N'Xã Mông Sơn'),
('04750', '141', '15', N'Xã Cảm Ân'),
('04753', '141', '15', N'Xã Yên Thành'),
('04756', '141', '15', N'Xã Tân Hương'),
('04759', '141', '15', N'Xã Phúc An'),
('04762', '141', '15', N'Xã Bạch Hà'),
('04765', '141', '15', N'Xã Vũ Linh'),
('04768', '141', '15', N'Xã Đại Đồng'),
('04771', '141', '15', N'Xã Vĩnh Kiên'),
('04777', '141', '15', N'Xã Thịnh Hưng'),
('04780', '141', '15', N'Xã Hán Đà'),
('04783', '141', '15', N'Xã Phú Thịnh'),
('04786', '141', '15', N'Xã Đại Minh'),
('04789', '148', '17', N'Phường Thái Bình'),
('04792', '148', '17', N'Phường Tân Hòa'),
('04795', '148', '17', N'Phường Thịnh Lang'),
('04798', '148', '17', N'Phường Hữu Nghị'),
('04801', '148', '17', N'Phường Tân Thịnh'),
('04804', '148', '17', N'Phường Đồng Tiến'),
('04807', '148', '17', N'Phường Phương Lâm'),
('04813', '148', '17', N'Xã Yên Mông'),
('04816', '148', '17', N'Phường Quỳnh Lâm'),
('04819', '148', '17', N'Phường Dân Chủ'),
('04825', '148', '17', N'Xã Hòa Bình'),
('04828', '148', '17', N'Phường Thống Nhất'),
('04894', '148', '17', N'Phường Kỳ Sơn'),
('04897', '148', '17', N'Xã Thịnh Minh'),
('04903', '148', '17', N'Xã Hợp Thành'),
('04906', '148', '17', N'Xã Quang Tiến'),
('04912', '148', '17', N'Xã Mông Hóa'),
('04918', '148', '17', N'Phường Trung Minh'),
('04921', '148', '17', N'Xã Độc Lập'),
('04831', '150', '17', N'Thị trấn Đà Bắc'),
('04834', '150', '17', N'Xã Nánh Nghê'),
('04840', '150', '17', N'Xã Giáp Đắt'),
('04846', '150', '17', N'Xã Mường Chiềng'),
('04849', '150', '17', N'Xã Tân Pheo'),
('04852', '150', '17', N'Xã Đồng Chum'),
('04855', '150', '17', N'Xã Tân Minh'),
('04858', '150', '17', N'Xã Đoàn Kết'),
('04861', '150', '17', N'Xã Đồng Ruộng'),
('04867', '150', '17', N'Xã Tú Lý'),
('04870', '150', '17', N'Xã Trung Thành'),
('04873', '150', '17', N'Xã Yên Hòa'),
('04876', '150', '17', N'Xã Cao Sơn'),
('04879', '150', '17', N'Xã Toàn Sơn'),
('04885', '150', '17', N'Xã Hiền Lương'),
('04888', '150', '17', N'Xã Tiền Phong'),
('04891', '150', '17', N'Xã Vầy Nưa'),
('04924', '152', '17', N'Thị trấn Lương Sơn'),
('04942', '152', '17', N'Xã Lâm Sơn'),
('04945', '152', '17', N'Xã Hòa Sơn'),
('04951', '152', '17', N'Xã Tân Vinh'),
('04954', '152', '17', N'Xã Nhuận Trạch'),
('04957', '152', '17', N'Xã Cao Sơn'),
('04960', '152', '17', N'Xã Cư Yên'),
('04969', '152', '17', N'Xã Liên Sơn'),
('05008', '152', '17', N'Xã Cao Dương'),
('05041', '152', '17', N'Xã Thanh Sơn'),
('05047', '152', '17', N'Xã Thanh Cao'),
('04978', '153', '17', N'Thị trấn Bo'),
('04984', '153', '17', N'Xã Đú Sáng'),
('04987', '153', '17', N'Xã Hùng Sơn'),
('04990', '153', '17', N'Xã Bình Sơn'),
('04999', '153', '17', N'Xã Tú Sơn'),
('05005', '153', '17', N'Xã Vĩnh Tiến'),
('05014', '153', '17', N'Xã Đông Bắc'),
('05017', '153', '17', N'Xã Xuân Thủy'),
('05026', '153', '17', N'Xã Vĩnh Đồng'),
('05035', '153', '17', N'Xã Kim Lập'),
('05038', '153', '17', N'Xã Hợp Tiến'),
('05065', '153', '17', N'Xã Kim Bôi'),
('05068', '153', '17', N'Xã Nam Thượng'),
('05077', '153', '17', N'Xã Cuối Hạ'),
('05080', '153', '17', N'Xã Sào Báy'),
('05083', '153', '17', N'Xã Mi Hòa'),
('05086', '153', '17', N'Xã Nuông Dăm'),
('05089', '154', '17', N'Thị trấn Cao Phong'),
('05092', '154', '17', N'Xã Bình Thanh'),
('05095', '154', '17', N'Xã Thung Nai'),
('05098', '154', '17', N'Xã Bắc Phong'),
('05101', '154', '17', N'Xã Thu Phong'),
('05104', '154', '17', N'Xã Hợp Phong'),
('05110', '154', '17', N'Xã Tây Phong'),
('05116', '154', '17', N'Xã Dũng Phong'),
('05119', '154', '17', N'Xã Nam Phong'),
('05125', '154', '17', N'Xã Thạch Yên'),
('05128', '155', '17', N'Thị trấn Mãn Đức'),
('05134', '155', '17', N'Xã Suối Hoa'),
('05137', '155', '17', N'Xã Phú Vinh'),
('05140', '155', '17', N'Xã Phú Cường'),
('05143', '155', '17', N'Xã Mỹ Hòa'),
('05152', '155', '17', N'Xã Quyết Chiến'),
('05158', '155', '17', N'Xã Phong Phú'),
('05164', '155', '17', N'Xã Tử Nê'),
('05167', '155', '17', N'Xã Thanh Hối'),
('05170', '155', '17', N'Xã Ngọc Mỹ'),
('05173', '155', '17', N'Xã Đông Lai'),
('05176', '155', '17', N'Xã Vân Sơn'),
('05182', '155', '17', N'Xã Nhân Mỹ'),
('05191', '155', '17', N'Xã Lỗ Sơn'),
('05194', '155', '17', N'Xã Ngổ Luông'),
('05197', '155', '17', N'Xã Gia Mô'),
('04882', '156', '17', N'Xã Tân Thành'),
('05200', '156', '17', N'Thị trấn Mai Châu'),
('05206', '156', '17', N'Xã Sơn Thủy'),
('05209', '156', '17', N'Xã Pà Cò'),
('05212', '156', '17', N'Xã Hang Kia'),
('05221', '156', '17', N'Xã Đồng Tân'),
('05224', '156', '17', N'Xã Cun Pheo'),
('05227', '156', '17', N'Xã Bao La'),
('05233', '156', '17', N'Xã Tòng Đậu'),
('05242', '156', '17', N'Xã Nà Phòn'),
('05245', '156', '17', N'Xã Săm Khóe'),
('05248', '156', '17', N'Xã Chiềng Châu'),
('05251', '156', '17', N'Xã Mai Hạ'),
('05254', '156', '17', N'Xã Thành Sơn'),
('05257', '156', '17', N'Xã Mai Hịch'),
('05263', '156', '17', N'Xã Vạn Mai'),
('05266', '157', '17', N'Thị trấn Vụ Bản'),
('05269', '157', '17', N'Xã Quý Hòa'),
('05272', '157', '17', N'Xã Miền Đồi'),
('05275', '157', '17', N'Xã Mỹ Thành'),
('05278', '157', '17', N'Xã Tuân Đạo'),
('05281', '157', '17', N'Xã Văn Nghĩa'),
('05284', '157', '17', N'Xã Văn Sơn'),
('05287', '157', '17', N'Xã Tân Lập'),
('05290', '157', '17', N'Xã Nhân Nghĩa'),
('05293', '157', '17', N'Xã Thượng Cốc'),
('05299', '157', '17', N'Xã Quyết Thắng'),
('05302', '157', '17', N'Xã Xuất Hóa'),
('05305', '157', '17', N'Xã Yên Phú'),
('05308', '157', '17', N'Xã Bình Hẻm'),
('05320', '157', '17', N'Xã Định Cư'),
('05323', '157', '17', N'Xã Chí Đạo'),
('05329', '157', '17', N'Xã Ngọc Sơn'),
('05332', '157', '17', N'Xã Hương Nhượng'),
('05335', '157', '17', N'Xã Vũ Bình'),
('05338', '157', '17', N'Xã Tự Do'),
('05341', '157', '17', N'Xã Yên Nghiệp'),
('05344', '157', '17', N'Xã Tân Mỹ'),
('05347', '157', '17', N'Xã Ân Nghĩa'),
('05350', '157', '17', N'Xã Ngọc Lâu'),
('05353', '158', '17', N'Thị trấn Hàng Trạm'),
('05356', '158', '17', N'Xã Lạc Sỹ'),
('05362', '158', '17', N'Xã Lạc Lương'),
('05365', '158', '17', N'Xã Bảo Hiệu'),
('05368', '158', '17', N'Xã Đa Phúc'),
('05371', '158', '17', N'Xã Hữu Lợi'),
('05374', '158', '17', N'Xã Lạc Thịnh'),
('05380', '158', '17', N'Xã Đoàn Kết'),
('05383', '158', '17', N'Xã Phú Lai'),
('05386', '158', '17', N'Xã Yên Trị'),
('05389', '158', '17', N'Xã Ngọc Lương'),
('04981', '159', '17', N'Thị trấn Ba Hàng Đồi'),
('05392', '159', '17', N'Thị trấn Chi Nê'),
('05395', '159', '17', N'Xã Phú Nghĩa'),
('05398', '159', '17', N'Xã Phú Thành'),
('05404', '159', '17', N'Xã Hưng Thi'),
('05413', '159', '17', N'Xã Khoan Dụ'),
('05419', '159', '17', N'Xã Đồng Tâm'),
('05422', '159', '17', N'Xã Yên Bồng'),
('05425', '159', '17', N'Xã Thống Nhất'),
('05428', '159', '17', N'Xã An Bình'),
('05431', '164', '19', N'Phường Quán Triều'),
('05434', '164', '19', N'Phường Quang Vinh'),
('05437', '164', '19', N'Phường Túc Duyên'),
('05440', '164', '19', N'Phường Hoàng Văn Thụ'),
('05443', '164', '19', N'Phường Trưng Vương')
) AS src ([Code], [DistrictCode], [ProvinceCode], [Name])
INNER JOIN [dbo].[VnDistrict] d ON d.[Code] = src.[DistrictCode]
INNER JOIN [dbo].[VnProvince] p ON p.[Id] = d.[ProvinceId] AND p.[Code] = src.[ProvinceCode]
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[VnWard] w WHERE w.[Code] = src.[Code])
  AND NOT EXISTS (SELECT 1 FROM [dbo].[VnWard] w WHERE w.[DistrictId] = d.[Id] AND w.[Name] = src.[Name]);
GO

-- Thêm mới: Chèn Phường/Xã còn thiếu vào đúng Quận/Huyện và Tỉnh/Thành phố, không ghi đè dữ liệu cũ.
INSERT INTO [dbo].[VnWard] ([DistrictId], [Code], [Name])
SELECT d.[Id], src.[Code], src.[Name]
FROM (VALUES
('05446', '164', '19', N'Phường Quang Trung'),
('05449', '164', '19', N'Phường Phan Đình Phùng'),
('05452', '164', '19', N'Phường Tân Thịnh'),
('05455', '164', '19', N'Phường Thịnh Đán'),
('05458', '164', '19', N'Phường Đồng Quang'),
('05461', '164', '19', N'Phường Gia Sàng'),
('05464', '164', '19', N'Phường Tân Lập'),
('05467', '164', '19', N'Phường Cam Giá'),
('05470', '164', '19', N'Phường Phú Xá'),
('05473', '164', '19', N'Phường Hương Sơn'),
('05476', '164', '19', N'Phường Trung Thành'),
('05479', '164', '19', N'Phường Tân Thành'),
('05482', '164', '19', N'Phường Tân Long'),
('05485', '164', '19', N'Xã Phúc Hà'),
('05488', '164', '19', N'Xã Phúc Xuân'),
('05491', '164', '19', N'Xã Quyết Thắng'),
('05494', '164', '19', N'Xã Phúc Trìu'),
('05497', '164', '19', N'Xã Thịnh Đức'),
('05500', '164', '19', N'Phường Tích Lương'),
('05503', '164', '19', N'Xã Tân Cương'),
('05653', '164', '19', N'Xã Sơn Cẩm'),
('05659', '164', '19', N'Phường Chùa Hang'),
('05695', '164', '19', N'Xã Cao Ngạn'),
('05701', '164', '19', N'Xã Linh Sơn'),
('05710', '164', '19', N'Phường Đồng Bẩm'),
('05713', '164', '19', N'Xã Huống Thượng'),
('05914', '164', '19', N'Xã Đồng Liên'),
('05506', '165', '19', N'Phường Lương Sơn'),
('05509', '165', '19', N'Phường Châu Sơn'),
('05512', '165', '19', N'Phường Mỏ Chè'),
('05515', '165', '19', N'Phường Cải Đan'),
('05518', '165', '19', N'Phường Thắng Lợi'),
('05521', '165', '19', N'Phường Phố Cò'),
('05527', '165', '19', N'Xã Tân Quang'),
('05528', '165', '19', N'Phường Bách Quang'),
('05530', '165', '19', N'Xã Bình Sơn'),
('05533', '165', '19', N'Xã Bá Xuyên'),
('05539', '167', '19', N'Xã Linh Thông'),
('05542', '167', '19', N'Xã Lam Vỹ'),
('05545', '167', '19', N'Xã Quy Kỳ'),
('05548', '167', '19', N'Xã Tân Thịnh'),
('05551', '167', '19', N'Xã Kim Phượng'),
('05554', '167', '19', N'Xã Bảo Linh'),
('05560', '167', '19', N'Xã Phúc Chu'),
('05563', '167', '19', N'Xã Tân Dương'),
('05566', '167', '19', N'Xã Phượng Tiến'),
('05569', '167', '19', N'Thị trấn Chợ Chu'),
('05572', '167', '19', N'Xã Đồng Thịnh'),
('05575', '167', '19', N'Xã Định Biên'),
('05578', '167', '19', N'Xã Thanh Định'),
('05581', '167', '19', N'Xã Trung Hội'),
('05584', '167', '19', N'Xã Trung Lương'),
('05587', '167', '19', N'Xã Bình Yên'),
('05590', '167', '19', N'Xã Điềm Mặc'),
('05593', '167', '19', N'Xã Phú Tiến'),
('05596', '167', '19', N'Xã Bộc Nhiêu'),
('05599', '167', '19', N'Xã Sơn Phú'),
('05602', '167', '19', N'Xã Phú Đình'),
('05605', '167', '19', N'Xã Bình Thành'),
('05611', '168', '19', N'Thị trấn Đu'),
('05614', '168', '19', N'Xã Yên Ninh'),
('05617', '168', '19', N'Xã Yên Trạch'),
('05620', '168', '19', N'Xã Yên Đổ'),
('05623', '168', '19', N'Xã Yên Lạc'),
('05626', '168', '19', N'Xã Ôn Lương'),
('05629', '168', '19', N'Xã Động Đạt'),
('05632', '168', '19', N'Xã Phủ Lý'),
('05635', '168', '19', N'Xã Phú Đô'),
('05638', '168', '19', N'Xã Hợp Thành'),
('05641', '168', '19', N'Xã Tức Tranh'),
('05644', '168', '19', N'Thị trấn Giang Tiên'),
('05647', '168', '19', N'Xã Vô Tranh'),
('05650', '168', '19', N'Xã Cổ Lũng'),
('05656', '169', '19', N'Thị trấn Sông Cầu'),
('05662', '169', '19', N'Thị trấn Trại Cau'),
('05665', '169', '19', N'Xã Văn Lăng'),
('05668', '169', '19', N'Xã Tân Long'),
('05671', '169', '19', N'Xã Hòa Bình'),
('05674', '169', '19', N'Xã Quang Sơn'),
('05677', '169', '19', N'Xã Minh Lập'),
('05680', '169', '19', N'Xã Văn Hán'),
('05683', '169', '19', N'Xã Hóa Trung'),
('05686', '169', '19', N'Xã Khe Mo'),
('05689', '169', '19', N'Xã Cây Thị'),
('05692', '169', '19', N'Thị trấn Hóa Thượng'),
('05698', '169', '19', N'Xã Hợp Tiến'),
('05707', '169', '19', N'Xã Nam Hòa'),
('05716', '170', '19', N'Thị trấn Đình Cả'),
('05719', '170', '19', N'Xã Sảng Mộc'),
('05722', '170', '19', N'Xã Nghinh Tường'),
('05725', '170', '19', N'Xã Thần Xa'),
('05728', '170', '19', N'Xã Vũ Chấn'),
('05731', '170', '19', N'Xã Thượng Nung'),
('05734', '170', '19', N'Xã Phú Thượng'),
('05737', '170', '19', N'Xã Cúc Đường'),
('05740', '170', '19', N'Xã La Hiên'),
('05743', '170', '19', N'Xã Lâu Thượng'),
('05746', '170', '19', N'Xã Tràng Xá'),
('05749', '170', '19', N'Xã Phương Giao'),
('05752', '170', '19', N'Xã Liên Minh'),
('05755', '170', '19', N'Xã Dân Tiến'),
('05758', '170', '19', N'Xã Bình Long'),
('05761', '171', '19', N'Thị trấn Hùng Sơn'),
('05767', '171', '19', N'Xã Phúc Lương'),
('05770', '171', '19', N'Xã Minh Tiến'),
('05773', '171', '19', N'Xã Yên Lãng'),
('05776', '171', '19', N'Xã Đức Lương'),
('05779', '171', '19', N'Xã Phú Cường'),
('05785', '171', '19', N'Xã Phú Lạc'),
('05788', '171', '19', N'Xã Tân Linh'),
('05791', '171', '19', N'Xã Phú Thịnh'),
('05794', '171', '19', N'Xã Phục Linh'),
('05797', '171', '19', N'Xã Phú Xuyên'),
('05800', '171', '19', N'Xã Bản Ngoại'),
('05803', '171', '19', N'Xã Tiên Hội'),
('05809', '171', '19', N'Xã Cù Vân'),
('05812', '171', '19', N'Xã Hà Thượng'),
('05815', '171', '19', N'Xã La Bằng'),
('05818', '171', '19', N'Xã Hoàng Nông'),
('05821', '171', '19', N'Xã Khôi Kỳ'),
('05824', '171', '19', N'Xã An Khánh'),
('05827', '171', '19', N'Xã Tân Thái'),
('05830', '171', '19', N'Xã Bình Thuận'),
('05833', '171', '19', N'Xã Lục Ba'),
('05836', '171', '19', N'Xã Mỹ Yên'),
('05842', '171', '19', N'Xã Văn Yên'),
('05845', '171', '19', N'Xã Vạn Phú'),
('05848', '171', '19', N'Xã Cát Nê'),
('05851', '171', '19', N'Thị trấn Quân Chu'),
('05854', '172', '19', N'Phường Bãi Bông'),
('05857', '172', '19', N'Phường Bắc Sơn'),
('05860', '172', '19', N'Phường Ba Hàng'),
('05863', '172', '19', N'Xã Phúc Tân'),
('05866', '172', '19', N'Xã Phúc Thuận'),
('05869', '172', '19', N'Phường Hồng Tiến'),
('05872', '172', '19', N'Xã Minh Đức'),
('05875', '172', '19', N'Phường Đắc Sơn'),
('05878', '172', '19', N'Phường Đồng Tiến'),
('05881', '172', '19', N'Xã Thành Công'),
('05884', '172', '19', N'Phường Tiên Phong'),
('05887', '172', '19', N'Xã Vạn Phái'),
('05890', '172', '19', N'Phường Nam Tiến'),
('05893', '172', '19', N'Phường Tân Hương'),
('05896', '172', '19', N'Phường Đông Cao'),
('05899', '172', '19', N'Phường Trung Thành'),
('05902', '172', '19', N'Phường Tân Phú'),
('05905', '172', '19', N'Phường Thuận Thành'),
('05908', '173', '19', N'Thị trấn Hương Sơn'),
('05911', '173', '19', N'Xã Bàn Đạt'),
('05917', '173', '19', N'Xã Tân Khánh'),
('05920', '173', '19', N'Xã Tân Kim'),
('05923', '173', '19', N'Xã Tân Thành'),
('05926', '173', '19', N'Xã Đào Xá'),
('05929', '173', '19', N'Xã Bảo Lý'),
('05932', '173', '19', N'Xã Thượng Đình'),
('05935', '173', '19', N'Xã Tân Hòa'),
('05938', '173', '19', N'Xã Nhã Lộng'),
('05941', '173', '19', N'Xã Điềm Thụy'),
('05944', '173', '19', N'Xã Xuân Phương'),
('05947', '173', '19', N'Xã Tân Đức'),
('05950', '173', '19', N'Xã Úc Kỳ'),
('05953', '173', '19', N'Xã Lương Phú'),
('05956', '173', '19', N'Xã Nga My'),
('05959', '173', '19', N'Xã Kha Sơn'),
('05962', '173', '19', N'Xã Thanh Ninh'),
('05965', '173', '19', N'Xã Dương Thành'),
('05968', '173', '19', N'Xã Hà Châu'),
('05971', '178', '20', N'Phường Hoàng Văn Thụ'),
('05974', '178', '20', N'Phường Tam Thanh'),
('05977', '178', '20', N'Phường Vĩnh Trại'),
('05980', '178', '20', N'Phường Đông Kinh'),
('05983', '178', '20', N'Phường Chi Lăng'),
('05986', '178', '20', N'Xã Hoàng Đồng'),
('05989', '178', '20', N'Xã Quảng Lạc'),
('05992', '178', '20', N'Xã Mai Pha'),
('05998', '180', '20', N'Xã Khánh Long'),
('06001', '180', '20', N'Xã Đoàn Kết'),
('06004', '180', '20', N'Xã Quốc Khánh'),
('06010', '180', '20', N'Xã Cao Minh'),
('06013', '180', '20', N'Xã Chí Minh'),
('06016', '180', '20', N'Xã Tri Phương'),
('06019', '180', '20', N'Xã Tân Tiến'),
('06022', '180', '20', N'Xã Tân Yên'),
('06025', '180', '20', N'Xã Đội Cấn'),
('06028', '180', '20', N'Xã Tân Minh'),
('06031', '180', '20', N'Xã Kim Đồng'),
('06034', '180', '20', N'Xã Chi Lăng'),
('06037', '180', '20', N'Xã Trung Thành'),
('06040', '180', '20', N'Thị trấn Thất Khê'),
('06043', '180', '20', N'Xã Đào Viên'),
('06046', '180', '20', N'Xã Đề Thám'),
('06049', '180', '20', N'Xã Kháng Chiến'),
('06055', '180', '20', N'Xã Hùng Sơn'),
('06058', '180', '20', N'Xã Quốc Việt'),
('06061', '180', '20', N'Xã Hùng Việt'),
('06067', '181', '20', N'Xã Hưng Đạo'),
('06070', '181', '20', N'Xã Vĩnh Yên'),
('06073', '181', '20', N'Xã Hoa Thám'),
('06076', '181', '20', N'Xã Quý Hòa'),
('06079', '181', '20', N'Xã Hồng Phong'),
('06082', '181', '20', N'Xã Yên Lỗ'),
('06085', '181', '20', N'Xã Thiện Hòa'),
('06088', '181', '20', N'Xã Quang Trung'),
('06091', '181', '20', N'Xã Thiện Thuật'),
('06094', '181', '20', N'Xã Minh Khai'),
('06097', '181', '20', N'Xã Thiện Long'),
('06100', '181', '20', N'Xã Hoàng Văn Thụ'),
('06103', '181', '20', N'Xã Hòa Bình'),
('06106', '181', '20', N'Xã Mông Ân'),
('06109', '181', '20', N'Xã Tân Hòa'),
('06112', '181', '20', N'Thị trấn Bình Gia'),
('06115', '181', '20', N'Xã Hồng Thái'),
('06118', '181', '20', N'Xã Bình La'),
('06121', '181', '20', N'Xã Tân Văn'),
('06124', '182', '20', N'Thị trấn Na Sầm'),
('06127', '182', '20', N'Xã Trùng Khánh'),
('06133', '182', '20', N'Xã Bắc La'),
('06136', '182', '20', N'Xã Thụy Hùng'),
('06139', '182', '20', N'Xã Bắc Hùng'),
('06142', '182', '20', N'Xã Tân Tác'),
('06148', '182', '20', N'Xã Thanh Long'),
('06151', '182', '20', N'Xã Hội Hoan'),
('06154', '182', '20', N'Xã Bắc Việt'),
('06157', '182', '20', N'Xã Hoàng Việt'),
('06160', '182', '20', N'Xã Gia Miễn'),
('06163', '182', '20', N'Xã Thành Hòa'),
('06166', '182', '20', N'Xã Tân Thanh'),
('06172', '182', '20', N'Xã Tân Mỹ'),
('06175', '182', '20', N'Xã Hồng Thái'),
('06178', '182', '20', N'Xã Hoàng Văn Thụ'),
('06181', '182', '20', N'Xã Nhạc Kỳ'),
('06184', '183', '20', N'Thị trấn Đồng Đăng'),
('06187', '183', '20', N'Thị trấn Cao Lộc'),
('06190', '183', '20', N'Xã Bảo Lâm'),
('06193', '183', '20', N'Xã Thanh Lòa'),
('06196', '183', '20', N'Xã Cao Lâu'),
('06199', '183', '20', N'Xã Thạch Đạn'),
('06202', '183', '20', N'Xã Xuất Lễ'),
('06205', '183', '20', N'Xã Hồng Phong'),
('06208', '183', '20', N'Xã Thụy Hùng'),
('06211', '183', '20', N'Xã Lộc Yên'),
('06214', '183', '20', N'Xã Phú Xá'),
('06217', '183', '20', N'Xã Bình Trung'),
('06220', '183', '20', N'Xã Hải Yến'),
('06223', '183', '20', N'Xã Hòa Cư'),
('06226', '183', '20', N'Xã Hợp Thành'),
('06232', '183', '20', N'Xã Công Sơn'),
('06235', '183', '20', N'Xã Gia Cát'),
('06238', '183', '20', N'Xã Mẫu Sơn'),
('06241', '183', '20', N'Xã Xuân Long'),
('06244', '183', '20', N'Xã Tân Liên'),
('06247', '183', '20', N'Xã Yên Trạch'),
('06250', '183', '20', N'Xã Tân Thành'),
('06253', '184', '20', N'Thị trấn Văn Quan'),
('06256', '184', '20', N'Xã Trấn Ninh'),
('06268', '184', '20', N'Xã Liên Hội'),
('06274', '184', '20', N'Xã Hòa Bình'),
('06277', '184', '20', N'Xã Tú Xuyên'),
('06280', '184', '20', N'Xã Điềm He'),
('06283', '184', '20', N'Xã An Sơn'),
('06286', '184', '20', N'Xã Khánh Khê'),
('06292', '184', '20', N'Xã Lương Năng'),
('06298', '184', '20', N'Xã Bình Phúc'),
('06307', '184', '20', N'Xã Tân Đoàn'),
('06313', '184', '20', N'Xã Tri Lễ'),
('06316', '184', '20', N'Xã Tràng Phái'),
('06319', '184', '20', N'Xã Yên Phúc'),
('06322', '184', '20', N'Xã Hữu Lễ'),
('06325', '185', '20', N'Thị trấn Bắc Sơn'),
('06328', '185', '20', N'Xã Long Đống'),
('06331', '185', '20', N'Xã Vạn Thủy'),
('06337', '185', '20', N'Xã Đồng ý'),
('06340', '185', '20', N'Xã Tân Tri'),
('06343', '185', '20', N'Xã Bắc Quỳnh'),
('06349', '185', '20', N'Xã Hưng Vũ'),
('06352', '185', '20', N'Xã Tân Lập'),
('06355', '185', '20', N'Xã Vũ Sơn'),
('06358', '185', '20', N'Xã Chiêu Vũ'),
('06361', '185', '20', N'Xã Tân Hương'),
('06364', '185', '20', N'Xã Chiến Thắng'),
('06367', '185', '20', N'Xã Vũ Lăng'),
('06370', '185', '20', N'Xã Trấn Yên'),
('06373', '185', '20', N'Xã Vũ Lễ'),
('06376', '185', '20', N'Xã Nhất Hòa'),
('06379', '185', '20', N'Xã Tân Thành'),
('06382', '185', '20', N'Xã Nhất Tiến'),
('06385', '186', '20', N'Thị trấn Hữu Lũng'),
('06388', '186', '20', N'Xã Hữu Liên'),
('06391', '186', '20', N'Xã Yên Bình'),
('06394', '186', '20', N'Xã Quyết Thắng'),
('06397', '186', '20', N'Xã Hòa Bình'),
('06400', '186', '20', N'Xã Yên Thịnh'),
('06403', '186', '20', N'Xã Yên Sơn'),
('06406', '186', '20', N'Xã Thiện Tân'),
('06412', '186', '20', N'Xã Yên Vượng'),
('06415', '186', '20', N'Xã Minh Tiến'),
('06418', '186', '20', N'Xã Nhật Tiến'),
('06421', '186', '20', N'Xã Thanh Sơn'),
('06424', '186', '20', N'Xã Đồng Tân'),
('06427', '186', '20', N'Xã Cai Kinh'),
('06430', '186', '20', N'Xã Hòa Lạc'),
('06433', '186', '20', N'Xã Vân Nham'),
('06436', '186', '20', N'Xã Đồng Tiến'),
('06442', '186', '20', N'Xã Tân Thành'),
('06445', '186', '20', N'Xã Hòa Sơn'),
('06448', '186', '20', N'Xã Minh Sơn'),
('06451', '186', '20', N'Xã Hồ Sơn'),
('06457', '186', '20', N'Xã Minh Hòa'),
('06460', '186', '20', N'Xã Hòa Thắng'),
('06463', '187', '20', N'Thị trấn Đồng Mỏ'),
('06466', '187', '20', N'Thị trấn Chi Lăng'),
('06469', '187', '20', N'Xã Vân An'),
('06472', '187', '20', N'Xã Vân Thủy'),
('06475', '187', '20', N'Xã Gia Lộc'),
('06478', '187', '20', N'Xã Bắc Thủy'),
('06481', '187', '20', N'Xã Chiến Thắng'),
('06484', '187', '20', N'Xã Mai Sao'),
('06487', '187', '20', N'Xã Bằng Hữu'),
('06490', '187', '20', N'Xã Thượng Cường'),
('06493', '187', '20', N'Xã Bằng Mạc'),
('06496', '187', '20', N'Xã Nhân Lý'),
('06499', '187', '20', N'Xã Lâm Sơn'),
('06502', '187', '20', N'Xã Liên Sơn'),
('06505', '187', '20', N'Xã Vạn Linh'),
('06508', '187', '20', N'Xã Hòa Bình'),
('06514', '187', '20', N'Xã Hữu Kiên'),
('06517', '187', '20', N'Xã Quan Sơn'),
('06520', '187', '20', N'Xã Y Tịch'),
('06523', '187', '20', N'Xã Chi Lăng'),
('06526', '188', '20', N'Thị trấn Na Dương'),
('06529', '188', '20', N'Thị trấn Lộc Bình'),
('06532', '188', '20', N'Xã Mẫu Sơn'),
('06541', '188', '20', N'Xã Yên Khoái'),
('06544', '188', '20', N'Xã Khánh Xuân'),
('06547', '188', '20', N'Xã Tú Mịch'),
('06550', '188', '20', N'Xã Hữu Khánh'),
('06553', '188', '20', N'Xã Đồng Bục'),
('06559', '188', '20', N'Xã Tam Gia'),
('06562', '188', '20', N'Xã Tú Đoạn'),
('06565', '188', '20', N'Xã Khuất Xá'),
('06577', '188', '20', N'Xã Thống Nhất'),
('06589', '188', '20', N'Xã Sàn Viên'),
('06592', '188', '20', N'Xã Đông Quan'),
('06595', '188', '20', N'Xã Minh Hiệp'),
('06598', '188', '20', N'Xã Hữu Lân'),
('06601', '188', '20', N'Xã Lợi Bác'),
('06604', '188', '20', N'Xã Nam Quan'),
('06607', '188', '20', N'Xã Xuân Dương'),
('06610', '188', '20', N'Xã Ái Quốc'),
('06613', '189', '20', N'Thị trấn Đình Lập'),
('06616', '189', '20', N'Thị trấn NT Thái Bình'),
('06619', '189', '20', N'Xã Bắc Xa'),
('06622', '189', '20', N'Xã Bính Xá'),
('06625', '189', '20', N'Xã Kiên Mộc'),
('06628', '189', '20', N'Xã Đình Lập'),
('06631', '189', '20', N'Xã Thái Bình'),
('06634', '189', '20', N'Xã Cường Lợi'),
('06637', '189', '20', N'Xã Châu Sơn'),
('06640', '189', '20', N'Xã Lâm Ca'),
('06643', '189', '20', N'Xã Đồng Thắng'),
('06646', '189', '20', N'Xã Bắc Lãng'),
('06649', '193', '22', N'Phường Hà Khánh'),
('06652', '193', '22', N'Phường Hà Phong'),
('06655', '193', '22', N'Phường Hà Khẩu'),
('06658', '193', '22', N'Phường Cao Xanh'),
('06661', '193', '22', N'Phường Giếng Đáy'),
('06664', '193', '22', N'Phường Hà Tu'),
('06667', '193', '22', N'Phường Hà Trung'),
('06670', '193', '22', N'Phường Hà Lầm'),
('06673', '193', '22', N'Phường Bãi Cháy'),
('06676', '193', '22', N'Phường Cao Thắng'),
('06679', '193', '22', N'Phường Hùng Thắng'),
('06685', '193', '22', N'Phường Trần Hưng Đạo'),
('06688', '193', '22', N'Phường Hồng Hải'),
('06691', '193', '22', N'Phường Hồng Gai'),
('06694', '193', '22', N'Phường Bạch Đằng'),
('06697', '193', '22', N'Phường Hồng Hà'),
('06700', '193', '22', N'Phường Tuần Châu'),
('06703', '193', '22', N'Phường Việt Hưng'),
('06706', '193', '22', N'Phường Đại Yên'),
('07030', '193', '22', N'Phường Hoành Bồ'),
('07033', '193', '22', N'Xã Kỳ Thượng'),
('07036', '193', '22', N'Xã Đồng Sơn'),
('07039', '193', '22', N'Xã Tân Dân'),
('07042', '193', '22', N'Xã Đồng Lâm'),
('07045', '193', '22', N'Xã Hòa Bình'),
('07048', '193', '22', N'Xã Vũ Oai'),
('07051', '193', '22', N'Xã Dân Chủ'),
('07054', '193', '22', N'Xã Quảng La'),
('07057', '193', '22', N'Xã Bằng Cả'),
('07060', '193', '22', N'Xã Thống Nhất'),
('07063', '193', '22', N'Xã Sơn Dương'),
('07066', '193', '22', N'Xã Lê Lợi'),
('06709', '194', '22', N'Phường Ka Long'),
('06712', '194', '22', N'Phường Trần Phú'),
('06715', '194', '22', N'Phường Ninh Dương'),
('06721', '194', '22', N'Phường Trà Cổ'),
('06724', '194', '22', N'Xã Hải Sơn'),
('06727', '194', '22', N'Xã Bắc Sơn'),
('06730', '194', '22', N'Xã Hải Đông'),
('06733', '194', '22', N'Xã Hải Tiến'),
('06736', '194', '22', N'Phường Hải Yên'),
('06739', '194', '22', N'Xã Quảng Nghĩa'),
('06742', '194', '22', N'Phường Hải Hoà'),
('06745', '194', '22', N'Xã Hải Xuân'),
('06748', '194', '22', N'Xã Vạn Ninh'),
('06751', '194', '22', N'Phường Bình Ngọc'),
('06754', '194', '22', N'Xã Vĩnh Trung'),
('06757', '194', '22', N'Xã Vĩnh Thực'),
('06760', '195', '22', N'Phường Mông Dương'),
('06763', '195', '22', N'Phường Cửa Ông'),
('06766', '195', '22', N'Phường Cẩm Sơn'),
('06769', '195', '22', N'Phường Cẩm Đông'),
('06772', '195', '22', N'Phường Cẩm Phú'),
('06775', '195', '22', N'Phường Cẩm Tây'),
('06778', '195', '22', N'Phường Quang Hanh'),
('06781', '195', '22', N'Phường Cẩm Thịnh'),
('06784', '195', '22', N'Phường Cẩm Thủy'),
('06787', '195', '22', N'Phường Cẩm Thạch'),
('06790', '195', '22', N'Phường Cẩm Thành'),
('06793', '195', '22', N'Phường Cẩm Trung'),
('06796', '195', '22', N'Phường Cẩm Bình'),
('06799', '195', '22', N'Xã Hải Hòa'),
('06805', '195', '22', N'Xã Dương Huy'),
('06808', '196', '22', N'Phường Vàng Danh'),
('06811', '196', '22', N'Phường Thanh Sơn'),
('06814', '196', '22', N'Phường Bắc Sơn'),
('06817', '196', '22', N'Phường Quang Trung'),
('06820', '196', '22', N'Phường Trưng Vương'),
('06823', '196', '22', N'Phường Nam Khê'),
('06826', '196', '22', N'Phường Yên Thanh'),
('06829', '196', '22', N'Xã Thượng Yên Công'),
('06832', '196', '22', N'Phường Phương Đông'),
('06835', '196', '22', N'Phường Phương Nam'),
('06838', '198', '22', N'Thị trấn Bình Liêu'),
('06841', '198', '22', N'Xã Hoành Mô'),
('06844', '198', '22', N'Xã Đồng Tâm'),
('06847', '198', '22', N'Xã Đồng Văn'),
('06853', '198', '22', N'Xã Vô Ngại'),
('06856', '198', '22', N'Xã Lục Hồn'),
('06859', '198', '22', N'Xã Húc Động'),
('06862', '199', '22', N'Thị trấn Tiên Yên'),
('06865', '199', '22', N'Xã Hà Lâu'),
('06868', '199', '22', N'Xã Đại Dực'),
('06871', '199', '22', N'Xã Phong Dụ'),
('06874', '199', '22', N'Xã Điền Xá'),
('06877', '199', '22', N'Xã Đông Ngũ'),
('06880', '199', '22', N'Xã Yên Than'),
('06883', '199', '22', N'Xã Đông Hải'),
('06886', '199', '22', N'Xã Hải Lạng'),
('06889', '199', '22', N'Xã Tiên Lãng'),
('06892', '199', '22', N'Xã Đồng Rui'),
('06895', '200', '22', N'Thị trấn Đầm Hà'),
('06898', '200', '22', N'Xã Quảng Lâm'),
('06901', '200', '22', N'Xã Quảng An'),
('06904', '200', '22', N'Xã Tân Bình'),
('06910', '200', '22', N'Xã Dực Yên'),
('06913', '200', '22', N'Xã Quảng Tân'),
('06916', '200', '22', N'Xã Đầm Hà'),
('06917', '200', '22', N'Xã Tân Lập'),
('06919', '200', '22', N'Xã Đại Bình'),
('06922', '201', '22', N'Thị trấn Quảng Hà'),
('06925', '201', '22', N'Xã Quảng Đức'),
('06928', '201', '22', N'Xã Quảng Sơn'),
('06931', '201', '22', N'Xã Quảng Thành'),
('06937', '201', '22', N'Xã Quảng Thịnh'),
('06940', '201', '22', N'Xã Quảng Minh'),
('06943', '201', '22', N'Xã Quảng Chính'),
('06946', '201', '22', N'Xã Quảng Long'),
('06949', '201', '22', N'Xã Đường Hoa'),
('06952', '201', '22', N'Xã Quảng Phong'),
('06967', '201', '22', N'Xã Cái Chiên'),
('06970', '202', '22', N'Thị trấn Ba Chẽ'),
('06973', '202', '22', N'Xã Thanh Sơn'),
('06976', '202', '22', N'Xã Thanh Lâm'),
('06979', '202', '22', N'Xã Đạp Thanh'),
('06982', '202', '22', N'Xã Nam Sơn'),
('06985', '202', '22', N'Xã Lương Minh'),
('06988', '202', '22', N'Xã Đồn Đạc'),
('06994', '203', '22', N'Thị trấn Cái Rồng'),
('06997', '203', '22', N'Xã Đài Xuyên'),
('07000', '203', '22', N'Xã Bình Dân'),
('07003', '203', '22', N'Xã Vạn Yên'),
('07006', '203', '22', N'Xã Minh Châu'),
('07009', '203', '22', N'Xã Đoàn Kết'),
('07012', '203', '22', N'Xã Hạ Long'),
('07015', '203', '22', N'Xã Đông Xá'),
('07018', '203', '22', N'Xã Bản Sen'),
('07021', '203', '22', N'Xã Thắng Lợi'),
('07024', '203', '22', N'Xã Quan Lạn'),
('07027', '203', '22', N'Xã Ngọc Vừng'),
('07069', '205', '22', N'Phường Mạo Khê'),
('07075', '205', '22', N'Xã An Sinh'),
('07078', '205', '22', N'Xã Tràng Lương'),
('07081', '205', '22', N'Phường Bình Khê'),
('07084', '205', '22', N'Xã Việt Dân'),
('07090', '205', '22', N'Phường Bình Dương'),
('07093', '205', '22', N'Phường Đức Chính'),
('07096', '205', '22', N'Phường Tràng An'),
('07099', '205', '22', N'Xã Nguyễn Huệ')
) AS src ([Code], [DistrictCode], [ProvinceCode], [Name])
INNER JOIN [dbo].[VnDistrict] d ON d.[Code] = src.[DistrictCode]
INNER JOIN [dbo].[VnProvince] p ON p.[Id] = d.[ProvinceId] AND p.[Code] = src.[ProvinceCode]
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[VnWard] w WHERE w.[Code] = src.[Code])
  AND NOT EXISTS (SELECT 1 FROM [dbo].[VnWard] w WHERE w.[DistrictId] = d.[Id] AND w.[Name] = src.[Name]);
GO

-- Thêm mới: Chèn Phường/Xã còn thiếu vào đúng Quận/Huyện và Tỉnh/Thành phố, không ghi đè dữ liệu cũ.
INSERT INTO [dbo].[VnWard] ([DistrictId], [Code], [Name])
SELECT d.[Id], src.[Code], src.[Name]
FROM (VALUES
('07102', '205', '22', N'Phường Thủy An'),
('07105', '205', '22', N'Phường Xuân Sơn'),
('07108', '205', '22', N'Xã Hồng Thái Tây'),
('07111', '205', '22', N'Xã Hồng Thái Đông'),
('07114', '205', '22', N'Phường Hoàng Quế'),
('07117', '205', '22', N'Phường Yên Thọ'),
('07120', '205', '22', N'Phường Hồng Phong'),
('07123', '205', '22', N'Phường Kim Sơn'),
('07126', '205', '22', N'Phường Hưng Đạo'),
('07129', '205', '22', N'Phường Yên Đức'),
('07132', '206', '22', N'Phường Quảng Yên'),
('07135', '206', '22', N'Phường Đông Mai'),
('07138', '206', '22', N'Phường Minh Thành'),
('07144', '206', '22', N'Xã Sông Khoai'),
('07147', '206', '22', N'Xã Hiệp Hòa'),
('07150', '206', '22', N'Phường Cộng Hòa'),
('07153', '206', '22', N'Xã Tiền An'),
('07156', '206', '22', N'Xã Hoàng Tân'),
('07159', '206', '22', N'Phường Tân An'),
('07162', '206', '22', N'Phường Yên Giang'),
('07165', '206', '22', N'Phường Nam Hoà'),
('07168', '206', '22', N'Phường Hà An'),
('07171', '206', '22', N'Xã Cẩm La'),
('07174', '206', '22', N'Phường Phong Hải'),
('07177', '206', '22', N'Phường Yên Hải'),
('07180', '206', '22', N'Xã Liên Hòa'),
('07183', '206', '22', N'Phường Phong Cốc'),
('07186', '206', '22', N'Xã Liên Vị'),
('07189', '206', '22', N'Xã Tiền Phong'),
('07192', '207', '22', N'Thị trấn Cô Tô'),
('07195', '207', '22', N'Xã Đồng Tiến'),
('07198', '207', '22', N'Xã Thanh Lân'),
('07201', '213', '24', N'Phường Thọ Xương'),
('07207', '213', '24', N'Phường Ngô Quyền'),
('07210', '213', '24', N'Phường Hoàng Văn Thụ'),
('07213', '213', '24', N'Phường Trần Phú'),
('07216', '213', '24', N'Phường Mỹ Độ'),
('07222', '213', '24', N'Phường Song Mai'),
('07225', '213', '24', N'Phường Xương Giang'),
('07228', '213', '24', N'Phường Đa Mai'),
('07231', '213', '24', N'Phường Dĩnh Kế'),
('07441', '213', '24', N'Phường Dĩnh Trì'),
('07681', '213', '24', N'Phường Nham Biền'),
('07682', '213', '24', N'Phường Tân An'),
('07687', '213', '24', N'Phường Tân Mỹ'),
('07690', '213', '24', N'Phường Hương Gián'),
('07693', '213', '24', N'Xã Tân An'),
('07696', '213', '24', N'Phường Đồng Sơn'),
('07699', '213', '24', N'Phường Tân Tiến'),
('07702', '213', '24', N'Xã Quỳnh Sơn'),
('07705', '213', '24', N'Phường Song Khê'),
('07708', '213', '24', N'Phường Nội Hoàng'),
('07711', '213', '24', N'Phường Tiền Phong'),
('07714', '213', '24', N'Xã Xuân Phú'),
('07717', '213', '24', N'Phường Tân Liễu'),
('07720', '213', '24', N'Xã Trí Yên'),
('07723', '213', '24', N'Xã Lãng Sơn'),
('07726', '213', '24', N'Xã Yên Lư'),
('07729', '213', '24', N'Xã Tiến Dũng'),
('07732', '213', '24', N'Xã Nham Sơn'),
('07735', '213', '24', N'Xã Đức Giang'),
('07738', '213', '24', N'Phường Cảnh Thụy'),
('07741', '213', '24', N'Xã Tư Mại'),
('07744', '213', '24', N'Xã Thắng Cương'),
('07747', '213', '24', N'Xã Đồng Việt'),
('07750', '213', '24', N'Xã Đồng Phúc'),
('07243', '215', '24', N'Xã Đồng Tiến'),
('07246', '215', '24', N'Xã Canh Nậu'),
('07249', '215', '24', N'Xã Xuân Lương'),
('07252', '215', '24', N'Xã Tam Tiến'),
('07255', '215', '24', N'Xã Đồng Vương'),
('07258', '215', '24', N'Xã Đồng Hưu'),
('07260', '215', '24', N'Xã Đồng Tâm'),
('07261', '215', '24', N'Xã Tân Hiệp'),
('07264', '215', '24', N'Xã Tiến Thắng'),
('07270', '215', '24', N'Xã Đồng Lạc'),
('07273', '215', '24', N'Xã Đông Sơn'),
('07279', '215', '24', N'Xã Hương Vĩ'),
('07282', '215', '24', N'Xã Đồng Kỳ'),
('07285', '215', '24', N'Xã An Thượng'),
('07288', '215', '24', N'Thị trấn Phồn Xương'),
('07291', '215', '24', N'Xã Tân Sỏi'),
('07294', '215', '24', N'Thị trấn Bố Hạ'),
('07306', '216', '24', N'Thị trấn Nhã Nam'),
('07309', '216', '24', N'Xã Tân Trung'),
('07315', '216', '24', N'Xã Quang Trung'),
('07321', '216', '24', N'Xã An Dương'),
('07324', '216', '24', N'Xã Phúc Hòa'),
('07327', '216', '24', N'Xã Liên Sơn'),
('07330', '216', '24', N'Xã Hợp Đức'),
('07333', '216', '24', N'Xã Lam Sơn'),
('07336', '216', '24', N'Xã Cao Xá'),
('07339', '216', '24', N'Thị trấn Cao Thượng'),
('07342', '216', '24', N'Xã Việt Ngọc'),
('07345', '216', '24', N'Xã Song Vân'),
('07348', '216', '24', N'Xã Ngọc Châu'),
('07351', '216', '24', N'Xã Ngọc Vân'),
('07354', '216', '24', N'Xã Việt Lập'),
('07357', '216', '24', N'Xã Liên Chung'),
('07360', '216', '24', N'Xã Ngọc Thiện'),
('07363', '216', '24', N'Xã Ngọc Lý'),
('07366', '216', '24', N'Xã Quế Nham'),
('07375', '217', '24', N'Thị trấn Vôi'),
('07378', '217', '24', N'Xã Nghĩa Hòa'),
('07381', '217', '24', N'Xã Nghĩa Hưng'),
('07384', '217', '24', N'Xã Quang Thịnh'),
('07387', '217', '24', N'Xã Hương Sơn'),
('07390', '217', '24', N'Xã Đào Mỹ'),
('07393', '217', '24', N'Xã Tiên Lục'),
('07396', '217', '24', N'Xã An Hà'),
('07399', '217', '24', N'Thị trấn Kép'),
('07405', '217', '24', N'Xã Hương Lạc'),
('07408', '217', '24', N'Xã Dương Đức'),
('07411', '217', '24', N'Xã Tân Thanh'),
('07417', '217', '24', N'Xã Tân Hưng'),
('07420', '217', '24', N'Xã Mỹ Thái'),
('07426', '217', '24', N'Xã Xương Lâm'),
('07429', '217', '24', N'Xã Xuân Hương'),
('07432', '217', '24', N'Xã Tân Dĩnh'),
('07435', '217', '24', N'Xã Đại Lâm'),
('07438', '217', '24', N'Xã Thái Đào'),
('07444', '218', '24', N'Thị trấn Đồi Ngô'),
('07450', '218', '24', N'Xã Đông Hưng'),
('07453', '218', '24', N'Xã Đông Phú'),
('07456', '218', '24', N'Xã Tam Dị'),
('07459', '218', '24', N'Xã Bảo Sơn'),
('07462', '218', '24', N'Xã Bảo Đài'),
('07465', '218', '24', N'Xã Thanh Lâm'),
('07468', '218', '24', N'Xã Tiên Nha'),
('07471', '218', '24', N'Xã Trường Giang'),
('07477', '218', '24', N'Thị trấn Phương Sơn'),
('07480', '218', '24', N'Xã Chu Điện'),
('07483', '218', '24', N'Xã Cương Sơn'),
('07486', '218', '24', N'Xã Nghĩa Phương'),
('07489', '218', '24', N'Xã Vô Tranh'),
('07492', '218', '24', N'Xã Bình Sơn'),
('07495', '218', '24', N'Xã Lan Mẫu'),
('07498', '218', '24', N'Xã Yên Sơn'),
('07501', '218', '24', N'Xã Khám Lạng'),
('07504', '218', '24', N'Xã Huyền Sơn'),
('07507', '218', '24', N'Xã Trường Sơn'),
('07510', '218', '24', N'Xã Lục Sơn'),
('07513', '218', '24', N'Xã Bắc Lũng'),
('07519', '218', '24', N'Xã Cẩm Lý'),
('07522', '218', '24', N'Xã Đan Hội'),
('07528', '219', '24', N'Xã Cấm Sơn'),
('07531', '219', '24', N'Xã Tân Sơn'),
('07534', '219', '24', N'Xã Phong Minh'),
('07537', '219', '24', N'Xã Phong Vân'),
('07540', '219', '24', N'Xã Xa Lý'),
('07543', '219', '24', N'Xã Hộ Đáp'),
('07546', '219', '24', N'Xã Sơn Hải'),
('07555', '219', '24', N'Xã Biên Sơn'),
('07564', '219', '24', N'Xã Kim Sơn'),
('07567', '219', '24', N'Xã Tân Hoa'),
('07570', '219', '24', N'Xã Giáp Sơn'),
('07573', '219', '24', N'Thị trấn Biển Động'),
('07582', '219', '24', N'Thị trấn Phì Điền'),
('07588', '219', '24', N'Xã Tân Quang'),
('07591', '219', '24', N'Xã Đồng Cốc'),
('07594', '219', '24', N'Xã Tân Lập'),
('07597', '219', '24', N'Xã Phú Nhuận'),
('07606', '219', '24', N'Xã Tân Mộc'),
('07609', '219', '24', N'Xã Đèo Gia'),
('07615', '220', '24', N'Thị trấn An Châu'),
('07616', '220', '24', N'Thị trấn Tây Yên Tử'),
('07621', '220', '24', N'Xã Vân Sơn'),
('07624', '220', '24', N'Xã Hữu Sản'),
('07627', '220', '24', N'Xã Đại Sơn'),
('07630', '220', '24', N'Xã Phúc Sơn'),
('07636', '220', '24', N'Xã Giáo Liêm'),
('07642', '220', '24', N'Xã Cẩm Đàn'),
('07645', '220', '24', N'Xã An Lạc'),
('07648', '220', '24', N'Xã Vĩnh An'),
('07651', '220', '24', N'Xã Yên Định'),
('07654', '220', '24', N'Xã Lệ Viễn'),
('07660', '220', '24', N'Xã An Bá'),
('07663', '220', '24', N'Xã Tuấn Đạo'),
('07666', '220', '24', N'Xã Dương Hưu'),
('07672', '220', '24', N'Xã Long Sơn'),
('07678', '220', '24', N'Xã Thanh Luận'),
('07759', '222', '24', N'Xã Thượng Lan'),
('07762', '222', '24', N'Xã Việt Tiến'),
('07765', '222', '24', N'Xã Nghĩa Trung'),
('07768', '222', '24', N'Xã Minh Đức'),
('07771', '222', '24', N'Xã Hương Mai'),
('07774', '222', '24', N'Phường Tự Lạn'),
('07777', '222', '24', N'Phường Bích Động'),
('07780', '222', '24', N'Xã Trung Sơn'),
('07783', '222', '24', N'Phường Hồng Thái'),
('07786', '222', '24', N'Xã Tiên Sơn'),
('07789', '222', '24', N'Phường Tăng Tiến'),
('07792', '222', '24', N'Phường Quảng Minh'),
('07795', '222', '24', N'Phường Nếnh'),
('07798', '222', '24', N'Phường Ninh Sơn'),
('07801', '222', '24', N'Phường Vân Trung'),
('07804', '222', '24', N'Xã Vân Hà'),
('07807', '222', '24', N'Phường Quang Châu'),
('07816', '223', '24', N'Xã Đồng Tiến'),
('07822', '223', '24', N'Xã Hoàng Vân'),
('07825', '223', '24', N'Xã Toàn Thắng'),
('07831', '223', '24', N'Xã Ngọc Sơn'),
('07840', '223', '24', N'Thị trấn Thắng'),
('07843', '223', '24', N'Xã Sơn Thịnh'),
('07846', '223', '24', N'Xã Lương Phong'),
('07849', '223', '24', N'Xã Hùng Thái'),
('07855', '223', '24', N'Xã Thường Thắng'),
('07858', '223', '24', N'Xã Hợp Thịnh'),
('07861', '223', '24', N'Xã Danh Thắng'),
('07864', '223', '24', N'Xã Mai Trung'),
('07867', '223', '24', N'Xã Đoan Bái'),
('07870', '223', '24', N'Thị trấn Bắc Lý'),
('07873', '223', '24', N'Xã Xuân Cẩm'),
('07876', '223', '24', N'Xã Hương Lâm'),
('07879', '223', '24', N'Xã Đông Lỗ'),
('07882', '223', '24', N'Xã Châu Minh'),
('07885', '223', '24', N'Xã Mai Đình'),
('07525', '224', '24', N'Phường Chũ'),
('07549', '224', '24', N'Phường Thanh Hải'),
('07552', '224', '24', N'Xã Kiên Lao'),
('07558', '224', '24', N'Xã Kiên Thành'),
('07561', '224', '24', N'Phường Hồng Giang'),
('07576', '224', '24', N'Xã Quý Sơn'),
('07579', '224', '24', N'Phường Trù Hựu'),
('07600', '224', '24', N'Xã Mỹ An'),
('07603', '224', '24', N'Xã Nam Dương'),
('07612', '224', '24', N'Phường Phượng Sơn'),
('07888', '227', '25', N'Phường Dữu Lâu'),
('07894', '227', '25', N'Phường Nông Trang'),
('07897', '227', '25', N'Phường Tân Dân'),
('07900', '227', '25', N'Phường Gia Cẩm'),
('07903', '227', '25', N'Phường Tiên Cát'),
('07906', '227', '25', N'Phường Thọ Sơn'),
('07909', '227', '25', N'Phường Thanh Miếu'),
('07912', '227', '25', N'Phường Bạch Hạc'),
('07918', '227', '25', N'Phường Vân Phú'),
('07921', '227', '25', N'Xã Phượng Lâu'),
('07924', '227', '25', N'Xã Thụy Vân'),
('07927', '227', '25', N'Phường Minh Phương'),
('07930', '227', '25', N'Xã Trưng Vương'),
('07933', '227', '25', N'Phường Minh Nông'),
('07936', '227', '25', N'Xã Sông Lô'),
('08281', '227', '25', N'Xã Kim Đức'),
('08287', '227', '25', N'Xã Hùng Lô'),
('08503', '227', '25', N'Xã Hy Cương'),
('08506', '227', '25', N'Xã Chu Hóa'),
('08515', '227', '25', N'Xã Thanh Đình'),
('07942', '228', '25', N'Phường Hùng Vương'),
('07945', '228', '25', N'Phường Phong Châu'),
('07948', '228', '25', N'Phường Âu Cơ'),
('07951', '228', '25', N'Xã Hà Lộc'),
('07954', '228', '25', N'Xã Phú Hộ'),
('07957', '228', '25', N'Xã Văn Lung'),
('07960', '228', '25', N'Xã Thanh Minh'),
('07963', '228', '25', N'Xã Hà Thạch'),
('07966', '228', '25', N'Phường Thanh Vinh'),
('07969', '230', '25', N'Thị trấn Đoan Hùng'),
('07975', '230', '25', N'Xã Hùng Xuyên'),
('07981', '230', '25', N'Xã Bằng Luân'),
('07987', '230', '25', N'Xã Phú Lâm'),
('07996', '230', '25', N'Xã Bằng Doãn'),
('07999', '230', '25', N'Xã Chí Đám'),
('08005', '230', '25', N'Xã Phúc Lai'),
('08008', '230', '25', N'Xã Ngọc Quan'),
('08014', '230', '25', N'Xã Hợp Nhất'),
('08023', '230', '25', N'Xã Tây Cốc'),
('08035', '230', '25', N'Xã Hùng Long'),
('08038', '230', '25', N'Xã Yên Kiện'),
('08044', '230', '25', N'Xã Chân Mộng'),
('08050', '230', '25', N'Xã Ca Đình'),
('08053', '231', '25', N'Thị trấn Hạ Hoà'),
('08056', '231', '25', N'Xã Đại Phạm'),
('08062', '231', '25', N'Xã Đan Thượng'),
('08065', '231', '25', N'Xã Hà Lương'),
('08071', '231', '25', N'Xã Tứ Hiệp'),
('08080', '231', '25', N'Xã Hiền Lương'),
('08089', '231', '25', N'Xã Phương Viên'),
('08092', '231', '25', N'Xã Gia Điền'),
('08095', '231', '25', N'Xã Ấm Hạ'),
('08104', '231', '25', N'Xã Hương Xạ'),
('08110', '231', '25', N'Xã Xuân Áng'),
('08113', '231', '25', N'Xã Yên Kỳ'),
('08119', '231', '25', N'Xã Minh Hạc'),
('08122', '231', '25', N'Xã Lang Sơn'),
('08125', '231', '25', N'Xã Bằng Giã'),
('08128', '231', '25', N'Xã Yên Luật'),
('08131', '231', '25', N'Xã Vô Tranh'),
('08134', '231', '25', N'Xã Văn Lang'),
('08140', '231', '25', N'Xã Minh Côi'),
('08143', '231', '25', N'Xã Vĩnh Chân'),
('08152', '232', '25', N'Thị trấn Thanh Ba'),
('08156', '232', '25', N'Xã Vân Lĩnh'),
('08158', '232', '25', N'Xã Đông Lĩnh'),
('08161', '232', '25', N'Xã Đại An'),
('08164', '232', '25', N'Xã Hanh Cù'),
('08170', '232', '25', N'Xã Đồng Xuân'),
('08173', '232', '25', N'Xã Quảng Yên'),
('08179', '232', '25', N'Xã Ninh Dân'),
('08194', '232', '25', N'Xã Võ Lao'),
('08197', '232', '25', N'Xã Khải Xuân'),
('08200', '232', '25', N'Xã Mạn Lạn'),
('08203', '232', '25', N'Xã Hoàng Cương'),
('08206', '232', '25', N'Xã Chí Tiên'),
('08209', '232', '25', N'Xã Đông Thành'),
('08215', '232', '25', N'Xã Sơn Cương'),
('08218', '232', '25', N'Xã Thanh Hà'),
('08221', '232', '25', N'Xã Đỗ Sơn'),
('08224', '232', '25', N'Xã Đỗ Xuyên'),
('08227', '232', '25', N'Xã Lương Lỗ'),
('08230', '233', '25', N'Thị trấn Phong Châu'),
('08233', '233', '25', N'Xã Phú Mỹ'),
('08234', '233', '25', N'Xã Lệ Mỹ'),
('08236', '233', '25', N'Xã Liên Hoa'),
('08239', '233', '25', N'Xã Trạm Thản'),
('08242', '233', '25', N'Xã Trị Quận'),
('08245', '233', '25', N'Xã Trung Giáp'),
('08248', '233', '25', N'Xã Tiên Phú'),
('08251', '233', '25', N'Xã Hạ Giáp'),
('08254', '233', '25', N'Xã Bảo Thanh'),
('08257', '233', '25', N'Xã Phú Lộc'),
('08260', '233', '25', N'Xã Gia Thanh'),
('08263', '233', '25', N'Xã Tiên Du'),
('08266', '233', '25', N'Xã Phú Nham'),
('08272', '233', '25', N'Xã An Đạo'),
('08275', '233', '25', N'Xã Bình Phú'),
('08278', '233', '25', N'Xã Phù Ninh'),
('08290', '234', '25', N'Thị trấn Yên Lập'),
('08293', '234', '25', N'Xã Mỹ Lung'),
('08296', '234', '25', N'Xã Mỹ Lương'),
('08299', '234', '25', N'Xã Lương Sơn'),
('08302', '234', '25', N'Xã Xuân An'),
('08305', '234', '25', N'Xã Xuân Viên'),
('08308', '234', '25', N'Xã Xuân Thủy'),
('08311', '234', '25', N'Xã Trung Sơn'),
('08314', '234', '25', N'Xã Hưng Long'),
('08317', '234', '25', N'Xã Nga Hoàng'),
('08320', '234', '25', N'Xã Đồng Lạc'),
('08323', '234', '25', N'Xã Thượng Long'),
('08326', '234', '25', N'Xã Đồng Thịnh'),
('08329', '234', '25', N'Xã Phúc Khánh'),
('08332', '234', '25', N'Xã Minh Hòa'),
('08335', '234', '25', N'Xã Ngọc Lập'),
('08338', '234', '25', N'Xã Ngọc Đồng'),
('08341', '235', '25', N'Thị trấn Cẩm Khê'),
('08344', '235', '25', N'Xã Tiên Lương'),
('08350', '235', '25', N'Xã Minh Thắng'),
('08353', '235', '25', N'Xã Minh Tân'),
('08356', '235', '25', N'Xã Phượng Vĩ'),
('08374', '235', '25', N'Xã Tùng Khê'),
('08377', '235', '25', N'Xã Tam Sơn'),
('08380', '235', '25', N'Xã Văn Bán'),
('08389', '235', '25', N'Xã Phong Thịnh'),
('08398', '235', '25', N'Xã Phú Khê'),
('08401', '235', '25', N'Xã Hương Lung'),
('08413', '235', '25', N'Xã Nhật Tiến'),
('08416', '235', '25', N'Xã Hùng Việt'),
('08422', '235', '25', N'Xã Yên Dưỡng'),
('08428', '235', '25', N'Xã Điêu Lương'),
('08431', '235', '25', N'Xã Đồng Lương'),
('08434', '236', '25', N'Thị trấn Hưng Hoá'),
('08440', '236', '25', N'Xã Hiền Quan'),
('08443', '236', '25', N'Xã Bắc Sơn'),
('08446', '236', '25', N'Xã Thanh Uyên'),
('08461', '236', '25', N'Xã Lam Sơn'),
('08467', '236', '25', N'Xã Vạn Xuân'),
('08470', '236', '25', N'Xã Quang Húc'),
('08473', '236', '25', N'Xã Hương Nộn'),
('08476', '236', '25', N'Xã Tề Lễ'),
('08479', '236', '25', N'Xã Thọ Văn'),
('08482', '236', '25', N'Xã Dị Nậu'),
('08491', '236', '25', N'Xã Dân Quyền'),
('08494', '237', '25', N'Thị trấn Lâm Thao'),
('08497', '237', '25', N'Xã Tiên Kiên'),
('08498', '237', '25', N'Thị trấn Hùng Sơn'),
('08500', '237', '25', N'Xã Xuân Lũng'),
('08509', '237', '25', N'Xã Xuân Huy'),
('08512', '237', '25', N'Xã Thạch Sơn'),
('08518', '237', '25', N'Xã Sơn Vi'),
('08521', '237', '25', N'Xã Phùng Nguyên'),
('08527', '237', '25', N'Xã Cao Xá'),
('08533', '237', '25', N'Xã Vĩnh Lại'),
('08536', '237', '25', N'Xã Tứ Xã'),
('08539', '237', '25', N'Xã Bản Nguyên'),
('08542', '238', '25', N'Thị trấn Thanh Sơn'),
('08563', '238', '25', N'Xã Sơn Hùng'),
('08572', '238', '25', N'Xã Địch Quả'),
('08575', '238', '25', N'Xã Giáp Lai'),
('08581', '238', '25', N'Xã Thục Luyện'),
('08584', '238', '25', N'Xã Võ Miếu'),
('08587', '238', '25', N'Xã Thạch Khoán'),
('08602', '238', '25', N'Xã Cự Thắng'),
('08605', '238', '25', N'Xã Tất Thắng'),
('08611', '238', '25', N'Xã Văn Miếu'),
('08614', '238', '25', N'Xã Cự Đồng'),
('08623', '238', '25', N'Xã Thắng Sơn'),
('08629', '238', '25', N'Xã Tân Minh'),
('08632', '238', '25', N'Xã Hương Cần'),
('08635', '238', '25', N'Xã Khả Cửu'),
('08638', '238', '25', N'Xã Đông Cửu'),
('08641', '238', '25', N'Xã Tân Lập'),
('08644', '238', '25', N'Xã Yên Lãng'),
('08647', '238', '25', N'Xã Yên Lương'),
('08650', '238', '25', N'Xã Thượng Cửu'),
('08653', '238', '25', N'Xã Lương Nha'),
('08656', '238', '25', N'Xã Yên Sơn'),
('08659', '238', '25', N'Xã Tinh Nhuệ'),
('08662', '239', '25', N'Xã Đào Xá'),
('08665', '239', '25', N'Xã Thạch Đồng'),
('08668', '239', '25', N'Xã Xuân Lộc'),
('08671', '239', '25', N'Xã Tân Phương'),
('08674', '239', '25', N'Thị trấn Thanh Thủy'),
('08677', '239', '25', N'Xã Sơn Thủy'),
('08680', '239', '25', N'Xã Bảo Yên'),
('08683', '239', '25', N'Xã Đoan Hạ'),
('08686', '239', '25', N'Xã Đồng Trung'),
('08689', '239', '25', N'Xã Hoàng Xá'),
('08701', '239', '25', N'Xã Tu Vũ'),
('08545', '240', '25', N'Xã Thu Cúc'),
('08548', '240', '25', N'Xã Thạch Kiệt'),
('08551', '240', '25', N'Xã Thu Ngạc'),
('08554', '240', '25', N'Xã Kiệt Sơn'),
('08557', '240', '25', N'Xã Đồng Sơn'),
('08560', '240', '25', N'Xã Lai Đồng'),
('08566', '240', '25', N'Thị trấn Tân Phú'),
('08569', '240', '25', N'Xã Mỹ Thuận'),
('08578', '240', '25', N'Xã Tân Sơn'),
('08590', '240', '25', N'Xã Xuân Đài'),
('08593', '240', '25', N'Xã Minh Đài'),
('08596', '240', '25', N'Xã Văn Luông'),
('08599', '240', '25', N'Xã Xuân Sơn'),
('08608', '240', '25', N'Xã Long Cốc'),
('08617', '240', '25', N'Xã Kim Thượng'),
('08620', '240', '25', N'Xã Tam Thanh'),
('08626', '240', '25', N'Xã Vinh Tiền'),
('08707', '243', '26', N'Phường Tích Sơn'),
('08710', '243', '26', N'Phường Liên Bảo'),
('08713', '243', '26', N'Phường Hội Hợp'),
('08716', '243', '26', N'Phường Đống Đa'),
('08719', '243', '26', N'Phường Ngô Quyền'),
('08722', '243', '26', N'Phường Đồng Tâm'),
('08725', '243', '26', N'Phường Định Trung'),
('08728', '243', '26', N'Phường Khai Quang'),
('08731', '243', '26', N'Xã Thanh Trù'),
('08737', '244', '26', N'Phường Hùng Vương'),
('08740', '244', '26', N'Phường Hai Bà Trưng'),
('08743', '244', '26', N'Phường Phúc Thắng'),
('08746', '244', '26', N'Phường Xuân Hoà'),
('08747', '244', '26', N'Phường Đồng Xuân'),
('08749', '244', '26', N'Xã Ngọc Thanh'),
('08752', '244', '26', N'Xã Cao Minh'),
('08755', '244', '26', N'Phường Nam Viêm'),
('08758', '244', '26', N'Phường Tiền Châu'),
('08761', '246', '26', N'Thị trấn Lập Thạch'),
('08764', '246', '26', N'Xã Quang Sơn'),
('08767', '246', '26', N'Xã Ngọc Mỹ'),
('08770', '246', '26', N'Xã Hợp Lý'),
('08785', '246', '26', N'Xã Bắc Bình'),
('08788', '246', '26', N'Xã Thái Hòa'),
('08789', '246', '26', N'Thị trấn Hoa Sơn'),
('08791', '246', '26', N'Xã Liễn Sơn'),
('08794', '246', '26', N'Xã Xuân Hòa'),
('08797', '246', '26', N'Xã Vân Trục'),
('08812', '246', '26', N'Xã Liên Hòa'),
('08815', '246', '26', N'Xã Tử Du'),
('08833', '246', '26', N'Xã Bàn Giản'),
('08836', '246', '26', N'Xã Xuân Lôi'),
('08839', '246', '26', N'Xã Đồng Ích'),
('08842', '246', '26', N'Xã Tiên Lữ'),
('08845', '246', '26', N'Xã Văn Quán'),
('08863', '246', '26', N'Xã Tây Sơn'),
('08866', '246', '26', N'Xã Sơn Đông'),
('08869', '247', '26', N'Thị trấn Hợp Hòa'),
('08872', '247', '26', N'Xã Hoàng Hoa'),
('08875', '247', '26', N'Xã Đồng Tĩnh'),
('08878', '247', '26', N'Thị trấn Kim Long'),
('08881', '247', '26', N'Xã Hướng Đạo'),
('08884', '247', '26', N'Xã Đạo Tú'),
('08887', '247', '26', N'Xã An Hòa'),
('08890', '247', '26', N'Xã Thanh Vân'),
('08893', '247', '26', N'Xã Duy Phiên'),
('08896', '247', '26', N'Xã Hoàng Đan'),
('08899', '247', '26', N'Xã Hoàng Lâu'),
('08905', '247', '26', N'Xã Hội Thịnh'),
('08908', '248', '26', N'Thị trấn Tam Đảo'),
('08911', '248', '26', N'Thị trấn Hợp Châu'),
('08914', '248', '26', N'Xã Đạo Trù'),
('08917', '248', '26', N'Xã Yên Dương'),
('08920', '248', '26', N'Xã Bồ Lý'),
('08923', '248', '26', N'Thị trấn Đại Đình'),
('08926', '248', '26', N'Xã Tam Quan'),
('08929', '248', '26', N'Xã Hồ Sơn'),
('08932', '248', '26', N'Xã Minh Quang'),
('08935', '249', '26', N'Thị trấn Hương Canh'),
('08936', '249', '26', N'Thị trấn Gia Khánh'),
('08938', '249', '26', N'Xã Trung Mỹ'),
('08944', '249', '26', N'Thị trấn Bá Hiến'),
('08947', '249', '26', N'Xã Thiện Kế'),
('08950', '249', '26', N'Xã Hương Sơn'),
('08953', '249', '26', N'Xã Tam Hợp'),
('08956', '249', '26', N'Xã Quất Lưu')
) AS src ([Code], [DistrictCode], [ProvinceCode], [Name])
INNER JOIN [dbo].[VnDistrict] d ON d.[Code] = src.[DistrictCode]
INNER JOIN [dbo].[VnProvince] p ON p.[Id] = d.[ProvinceId] AND p.[Code] = src.[ProvinceCode]
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[VnWard] w WHERE w.[Code] = src.[Code])
  AND NOT EXISTS (SELECT 1 FROM [dbo].[VnWard] w WHERE w.[DistrictId] = d.[Id] AND w.[Name] = src.[Name]);
GO

-- Thêm mới: Chèn Phường/Xã còn thiếu vào đúng Quận/Huyện và Tỉnh/Thành phố, không ghi đè dữ liệu cũ.
INSERT INTO [dbo].[VnWard] ([DistrictId], [Code], [Name])
SELECT d.[Id], src.[Code], src.[Name]
FROM (VALUES
('08959', '249', '26', N'Xã Sơn Lôi'),
('08962', '249', '26', N'Thị trấn Đạo Đức'),
('08965', '249', '26', N'Xã Tân Phong'),
('08968', '249', '26', N'Thị trấn Thanh Lãng'),
('08971', '249', '26', N'Xã Phú Xuân'),
('09025', '251', '26', N'Thị trấn Yên Lạc'),
('09028', '251', '26', N'Xã Đồng Cương'),
('09031', '251', '26', N'Xã Đồng Văn'),
('09034', '251', '26', N'Xã Bình Định'),
('09037', '251', '26', N'Xã Trung Nguyên'),
('09040', '251', '26', N'Xã Tề Lỗ'),
('09043', '251', '26', N'Thị trấn Tam Hồng'),
('09046', '251', '26', N'Xã Yên Đồng'),
('09049', '251', '26', N'Xã Văn Tiến'),
('09052', '251', '26', N'Xã Nguyệt Đức'),
('09055', '251', '26', N'Xã Yên Phương'),
('09061', '251', '26', N'Xã Trung Kiên'),
('09064', '251', '26', N'Xã Liên Châu'),
('09067', '251', '26', N'Xã Đại Tự'),
('09070', '251', '26', N'Xã Hồng Châu'),
('09073', '251', '26', N'Xã Trung Hà'),
('09076', '252', '26', N'Thị trấn Vĩnh Tường'),
('09079', '252', '26', N'Xã Kim Xá'),
('09082', '252', '26', N'Xã Yên Bình'),
('09085', '252', '26', N'Xã Chấn Hưng'),
('09088', '252', '26', N'Xã Nghĩa Hưng'),
('09091', '252', '26', N'Xã Yên Lập'),
('09097', '252', '26', N'Xã Sao Đại Việt'),
('09100', '252', '26', N'Xã Đại Đồng'),
('09106', '252', '26', N'Xã Lũng Hoà'),
('09112', '252', '26', N'Thị trấn Thổ Tang'),
('09118', '252', '26', N'Xã Lương Điền'),
('09124', '252', '26', N'Xã Tân Phú'),
('09127', '252', '26', N'Xã Thượng Trưng'),
('09130', '252', '26', N'Xã Vũ Di'),
('09136', '252', '26', N'Xã Tuân Chính'),
('09145', '252', '26', N'Thị trấn Tứ Trưng'),
('09148', '252', '26', N'Xã Ngũ Kiên'),
('09151', '252', '26', N'Xã An Nhân'),
('09154', '252', '26', N'Xã Vĩnh Thịnh'),
('09157', '252', '26', N'Xã Vĩnh Phú'),
('08773', '253', '26', N'Xã Lãng Công'),
('08776', '253', '26', N'Xã Quang Yên'),
('08782', '253', '26', N'Xã Hải Lựu'),
('08800', '253', '26', N'Xã Đồng Quế'),
('08803', '253', '26', N'Xã Nhân Đạo'),
('08806', '253', '26', N'Xã Đôn Nhân'),
('08809', '253', '26', N'Xã Phương Khoan'),
('08818', '253', '26', N'Xã Tân Lập'),
('08824', '253', '26', N'Thị trấn Tam Sơn'),
('08830', '253', '26', N'Xã Yên Thạch'),
('08848', '253', '26', N'Xã Đồng Thịnh'),
('08851', '253', '26', N'Xã Tứ Yên'),
('08854', '253', '26', N'Xã Đức Bác'),
('08860', '253', '26', N'Xã Cao Phong'),
('09163', '256', '27', N'Phường Vũ Ninh'),
('09166', '256', '27', N'Phường Đáp Cầu'),
('09169', '256', '27', N'Phường Thị Cầu'),
('09172', '256', '27', N'Phường Kinh Bắc'),
('09181', '256', '27', N'Phường Đại Phúc'),
('09184', '256', '27', N'Phường Tiền Ninh Vệ'),
('09187', '256', '27', N'Phường Suối Hoa'),
('09190', '256', '27', N'Phường Võ Cường'),
('09214', '256', '27', N'Phường Hòa Long'),
('09226', '256', '27', N'Phường Vạn An'),
('09235', '256', '27', N'Phường Khúc Xuyên'),
('09244', '256', '27', N'Phường Phong Khê'),
('09256', '256', '27', N'Phường Kim Chân'),
('09271', '256', '27', N'Phường Vân Dương'),
('09286', '256', '27', N'Phường Nam Sơn'),
('09325', '256', '27', N'Phường Khắc Niệm'),
('09331', '256', '27', N'Phường Hạp Lĩnh'),
('09193', '258', '27', N'Thị trấn Chờ'),
('09196', '258', '27', N'Xã Dũng Liệt'),
('09199', '258', '27', N'Xã Tam Đa'),
('09202', '258', '27', N'Xã Tam Giang'),
('09205', '258', '27', N'Xã Yên Trung'),
('09208', '258', '27', N'Xã Thụy Hòa'),
('09211', '258', '27', N'Xã Hòa Tiến'),
('09217', '258', '27', N'Xã Đông Tiến'),
('09220', '258', '27', N'Xã Yên Phụ'),
('09223', '258', '27', N'Xã Trung Nghĩa'),
('09229', '258', '27', N'Xã Đông Phong'),
('09232', '258', '27', N'Xã Long Châu'),
('09238', '258', '27', N'Xã Văn Môn'),
('09241', '258', '27', N'Xã Đông Thọ'),
('09247', '259', '27', N'Phường Phố Mới'),
('09250', '259', '27', N'Xã Việt Thống'),
('09253', '259', '27', N'Phường Đại Xuân'),
('09259', '259', '27', N'Phường Nhân Hòa'),
('09262', '259', '27', N'Phường Bằng An'),
('09265', '259', '27', N'Phường Phương Liễu'),
('09268', '259', '27', N'Phường Quế Tân'),
('09274', '259', '27', N'Phường Phù Lương'),
('09277', '259', '27', N'Xã Phù Lãng'),
('09280', '259', '27', N'Phường Phượng Mao'),
('09283', '259', '27', N'Phường Việt Hùng'),
('09289', '259', '27', N'Xã Ngọc Xá'),
('09292', '259', '27', N'Xã Châu Phong'),
('09295', '259', '27', N'Phường Bồng Lai'),
('09298', '259', '27', N'Phường Cách Bi'),
('09301', '259', '27', N'Xã Đào Viên'),
('09304', '259', '27', N'Xã Yên Giả'),
('09307', '259', '27', N'Xã Mộ Đạo'),
('09310', '259', '27', N'Xã Đức Long'),
('09313', '259', '27', N'Xã Chi Lăng'),
('09319', '260', '27', N'Thị trấn Lim'),
('09322', '260', '27', N'Xã Phú Lâm'),
('09328', '260', '27', N'Xã Nội Duệ'),
('09334', '260', '27', N'Xã Liên Bão'),
('09337', '260', '27', N'Xã Hiên Vân'),
('09340', '260', '27', N'Xã Hoàn Sơn'),
('09343', '260', '27', N'Xã Lạc Vệ'),
('09346', '260', '27', N'Xã Việt Đoàn'),
('09349', '260', '27', N'Xã Phật Tích'),
('09352', '260', '27', N'Xã Tân Chi'),
('09355', '260', '27', N'Xã Đại Đồng'),
('09358', '260', '27', N'Xã Tri Phương'),
('09361', '260', '27', N'Xã Minh Đạo'),
('09364', '260', '27', N'Xã Cảnh Hưng'),
('09367', '261', '27', N'Phường Đông Ngàn'),
('09370', '261', '27', N'Phường Tam Sơn'),
('09373', '261', '27', N'Phường Hương Mạc'),
('09376', '261', '27', N'Phường Tương Giang'),
('09379', '261', '27', N'Phường Phù Khê'),
('09382', '261', '27', N'Phường Đồng Kỵ'),
('09383', '261', '27', N'Phường Trang Hạ'),
('09385', '261', '27', N'Phường Đồng Nguyên'),
('09388', '261', '27', N'Phường Châu Khê'),
('09391', '261', '27', N'Phường Tân Hồng'),
('09394', '261', '27', N'Phường Đình Bảng'),
('09397', '261', '27', N'Phường Phù Chẩn'),
('09400', '262', '27', N'Phường Hồ'),
('09403', '262', '27', N'Xã Hoài Thượng'),
('09406', '262', '27', N'Xã Đại Đồng Thành'),
('09409', '262', '27', N'Xã Mão Điền'),
('09412', '262', '27', N'Phường Song Hồ'),
('09415', '262', '27', N'Xã Đình Tổ'),
('09418', '262', '27', N'Phường An Bình'),
('09421', '262', '27', N'Phường Trí Quả'),
('09424', '262', '27', N'Phường Gia Đông'),
('09427', '262', '27', N'Phường Thanh Khương'),
('09430', '262', '27', N'Phường Trạm Lộ'),
('09433', '262', '27', N'Phường Xuân Lâm'),
('09436', '262', '27', N'Phường Hà Mãn'),
('09439', '262', '27', N'Xã Ngũ Thái'),
('09442', '262', '27', N'Xã Nguyệt Đức'),
('09445', '262', '27', N'Phường Ninh Xá'),
('09448', '262', '27', N'Xã Nghĩa Đạo'),
('09451', '262', '27', N'Xã Song Liễu'),
('09454', '263', '27', N'Thị trấn Gia Bình'),
('09457', '263', '27', N'Xã Vạn Ninh'),
('09460', '263', '27', N'Xã Thái Bảo'),
('09463', '263', '27', N'Xã Giang Sơn'),
('09466', '263', '27', N'Xã Cao Đức'),
('09469', '263', '27', N'Xã Đại Lai'),
('09472', '263', '27', N'Xã Song Giang'),
('09475', '263', '27', N'Xã Bình Dương'),
('09478', '263', '27', N'Xã Lãng Ngâm'),
('09481', '263', '27', N'Thị trấn Nhân Thắng'),
('09484', '263', '27', N'Xã Xuân Lai'),
('09487', '263', '27', N'Xã Đông Cứu'),
('09490', '263', '27', N'Xã Đại Bái'),
('09493', '263', '27', N'Xã Quỳnh Phú'),
('09496', '264', '27', N'Thị trấn Thứa'),
('09499', '264', '27', N'Xã An Thịnh'),
('09502', '264', '27', N'Xã Trung Kênh'),
('09505', '264', '27', N'Xã Phú Hòa'),
('09508', '264', '27', N'Xã An Tập'),
('09511', '264', '27', N'Xã Tân Lãng'),
('09514', '264', '27', N'Xã Quảng Phú'),
('09517', '264', '27', N'Xã Quang Minh'),
('09523', '264', '27', N'Xã Trung Chính'),
('09529', '264', '27', N'Xã Bình Định'),
('09532', '264', '27', N'Xã Phú Lương'),
('09535', '264', '27', N'Xã Lâm Thao'),
('10507', '288', '30', N'Phường Cẩm Thượng'),
('10510', '288', '30', N'Phường Bình Hàn'),
('10513', '288', '30', N'Phường Ngọc Châu'),
('10514', '288', '30', N'Phường Nhị Châu'),
('10516', '288', '30', N'Phường Quang Trung'),
('10519', '288', '30', N'Phường Nguyễn Trãi'),
('10525', '288', '30', N'Phường Trần Hưng Đạo'),
('10528', '288', '30', N'Phường Trần Phú'),
('10531', '288', '30', N'Phường Thanh Bình'),
('10532', '288', '30', N'Phường Tân Bình'),
('10534', '288', '30', N'Phường Lê Thanh Nghị'),
('10537', '288', '30', N'Phường Hải Tân'),
('10540', '288', '30', N'Phường Tứ Minh'),
('10543', '288', '30', N'Phường Việt Hoà'),
('10660', '288', '30', N'Phường Ái Quốc'),
('10663', '288', '30', N'Xã An Thượng'),
('10672', '288', '30', N'Phường Nam Đồng'),
('10822', '288', '30', N'Xã Quyết Thắng'),
('10837', '288', '30', N'Xã Tiền Tiến'),
('11002', '288', '30', N'Phường Thạch Khôi'),
('11005', '288', '30', N'Xã Liên Hồng'),
('11011', '288', '30', N'Phường Tân Hưng'),
('11017', '288', '30', N'Xã Gia Xuyên'),
('11077', '288', '30', N'Xã Ngọc Sơn'),
('10546', '290', '30', N'Phường Phả Lại'),
('10549', '290', '30', N'Phường Sao Đỏ'),
('10552', '290', '30', N'Phường Bến Tắm'),
('10555', '290', '30', N'Xã Hoàng Hoa Thám'),
('10558', '290', '30', N'Xã Bắc An'),
('10561', '290', '30', N'Xã Hưng Đạo'),
('10564', '290', '30', N'Xã Lê Lợi'),
('10567', '290', '30', N'Phường Hoàng Tiến'),
('10570', '290', '30', N'Phường Cộng Hoà'),
('10573', '290', '30', N'Phường Hoàng Tân'),
('10576', '290', '30', N'Phường Cổ Thành'),
('10579', '290', '30', N'Phường Văn An'),
('10582', '290', '30', N'Phường Chí Minh'),
('10585', '290', '30', N'Phường Văn Đức'),
('10588', '290', '30', N'Phường Thái Học'),
('10591', '290', '30', N'Xã Nhân Huệ'),
('10594', '290', '30', N'Phường An Lạc'),
('10600', '290', '30', N'Phường Đồng Lạc'),
('10603', '290', '30', N'Phường Tân Dân'),
('10606', '291', '30', N'Thị trấn Nam Sách'),
('10609', '291', '30', N'Xã Nam Hưng'),
('10612', '291', '30', N'Xã Nam Tân'),
('10615', '291', '30', N'Xã Hợp Tiến'),
('10618', '291', '30', N'Xã Hiệp Cát'),
('10621', '291', '30', N'Xã Quốc Tuấn'),
('10630', '291', '30', N'Xã An Bình'),
('10633', '291', '30', N'Xã Trần Phú'),
('10636', '291', '30', N'Xã An Sơn'),
('10639', '291', '30', N'Xã Cộng Hòa'),
('10642', '291', '30', N'Xã Thái Tân'),
('10645', '291', '30', N'Xã An Phú'),
('10654', '291', '30', N'Xã Hồng Phong'),
('10657', '291', '30', N'Xã Đồng Lạc'),
('10666', '291', '30', N'Xã Minh Tân'),
('10675', '292', '30', N'Phường An Lưu'),
('10678', '292', '30', N'Xã Bạch Đằng'),
('10681', '292', '30', N'Phường Thất Hùng'),
('10684', '292', '30', N'Xã Lê Ninh'),
('10693', '292', '30', N'Phường Phạm Thái'),
('10696', '292', '30', N'Phường Duy Tân'),
('10699', '292', '30', N'Phường Tân Dân'),
('10702', '292', '30', N'Phường Minh Tân'),
('10705', '292', '30', N'Xã Quang Thành'),
('10708', '292', '30', N'Xã Hiệp Hòa'),
('10714', '292', '30', N'Phường Phú Thứ'),
('10717', '292', '30', N'Xã Thăng Long'),
('10720', '292', '30', N'Xã Lạc Long'),
('10723', '292', '30', N'Phường An Sinh'),
('10726', '292', '30', N'Phường Hiệp Sơn'),
('10729', '292', '30', N'Xã Thượng Quận'),
('10732', '292', '30', N'Phường An Phụ'),
('10735', '292', '30', N'Phường Hiệp An'),
('10738', '292', '30', N'Phường Long Xuyên'),
('10741', '292', '30', N'Phường Thái Thịnh'),
('10744', '292', '30', N'Phường Hiến Thành'),
('10747', '292', '30', N'Xã Minh Hòa'),
('10750', '293', '30', N'Thị trấn Phú Thái'),
('10756', '293', '30', N'Xã Lai Khê'),
('10762', '293', '30', N'Xã Vũ Dũng'),
('10768', '293', '30', N'Xã Tuấn Việt'),
('10771', '293', '30', N'Xã Kim Xuyên'),
('10777', '293', '30', N'Xã Ngũ Phúc'),
('10780', '293', '30', N'Xã Kim Anh'),
('10783', '293', '30', N'Xã Kim Liên'),
('10786', '293', '30', N'Xã Kim Tân'),
('10792', '293', '30', N'Xã Kim Đính'),
('10798', '293', '30', N'Xã Hòa Bình'),
('10801', '293', '30', N'Xã Tam Kỳ'),
('10804', '293', '30', N'Xã Đồng Cẩm'),
('10810', '293', '30', N'Xã Đại Đức'),
('10813', '294', '30', N'Thị trấn Thanh Hà'),
('10816', '294', '30', N'Xã Hồng Lạc'),
('10825', '294', '30', N'Xã Tân Việt'),
('10828', '294', '30', N'Xã Cẩm Việt'),
('10831', '294', '30', N'Xã Thanh An'),
('10834', '294', '30', N'Xã Thanh Lang'),
('10840', '294', '30', N'Xã Tân An'),
('10843', '294', '30', N'Xã Liên Mạc'),
('10846', '294', '30', N'Xã Thanh Hải'),
('10855', '294', '30', N'Xã Thanh Xuân'),
('10861', '294', '30', N'Xã Thanh Tân'),
('10864', '294', '30', N'Xã An Phượng'),
('10867', '294', '30', N'Xã Thanh Sơn'),
('10876', '294', '30', N'Xã Thanh Quang'),
('10879', '294', '30', N'Xã Thanh Hồng'),
('10882', '294', '30', N'Xã Vĩnh Cường'),
('10888', '295', '30', N'Thị trấn Cẩm Giang'),
('10891', '295', '30', N'Thị trấn Lai Cách'),
('10894', '295', '30', N'Xã Cẩm Hưng'),
('10897', '295', '30', N'Xã Cẩm Hoàng'),
('10900', '295', '30', N'Xã Cẩm Văn'),
('10903', '295', '30', N'Xã Ngọc Liên'),
('10909', '295', '30', N'Xã Cẩm Vũ'),
('10912', '295', '30', N'Xã Đức Chính'),
('10918', '295', '30', N'Xã Định Sơn'),
('10924', '295', '30', N'Xã Lương Điền'),
('10927', '295', '30', N'Xã Cao An'),
('10930', '295', '30', N'Xã Tân Trường'),
('10933', '295', '30', N'Xã Phúc Điền'),
('10939', '295', '30', N'Xã Cẩm Đông'),
('10942', '295', '30', N'Xã Cẩm Đoài'),
('10945', '296', '30', N'Thị trấn Kẻ Sặt'),
('10951', '296', '30', N'Xã Vĩnh Hưng'),
('10954', '296', '30', N'Xã Hùng Thắng'),
('10960', '296', '30', N'Xã Vĩnh Hồng'),
('10963', '296', '30', N'Xã Long Xuyên'),
('10966', '296', '30', N'Xã Tân Việt'),
('10969', '296', '30', N'Xã Thúc Kháng'),
('10972', '296', '30', N'Xã Tân Hồng'),
('10978', '296', '30', N'Xã Hồng Khê'),
('10981', '296', '30', N'Xã Thái Minh'),
('10984', '296', '30', N'Xã Cổ Bì'),
('10987', '296', '30', N'Xã Nhân Quyền'),
('10990', '296', '30', N'Xã Thái Dương'),
('10993', '296', '30', N'Xã Thái Hòa'),
('10996', '296', '30', N'Xã Bình Xuyên'),
('10999', '297', '30', N'Thị trấn Gia Lộc'),
('11008', '297', '30', N'Xã Thống Nhất'),
('11020', '297', '30', N'Xã Yết Kiêu'),
('11035', '297', '30', N'Xã Gia Phúc'),
('11038', '297', '30', N'Xã Gia Tiến'),
('11041', '297', '30', N'Xã Lê Lợi'),
('11044', '297', '30', N'Xã Toàn Thắng'),
('11047', '297', '30', N'Xã Hoàng Diệu'),
('11050', '297', '30', N'Xã Hồng Hưng'),
('11053', '297', '30', N'Xã Phạm Trấn'),
('11056', '297', '30', N'Xã Đoàn Thượng'),
('11059', '297', '30', N'Xã Thống Kênh'),
('11065', '297', '30', N'Xã Nhật Quang'),
('11071', '297', '30', N'Xã Quang Đức'),
('11074', '298', '30', N'Thị trấn Tứ Kỳ'),
('11083', '298', '30', N'Xã Đại Sơn'),
('11086', '298', '30', N'Xã Hưng Đạo'),
('11092', '298', '30', N'Xã Bình Lăng'),
('11095', '298', '30', N'Xã Chí Minh'),
('11098', '298', '30', N'Xã Kỳ Sơn'),
('11101', '298', '30', N'Xã Quang Phục'),
('11113', '298', '30', N'Xã Tân Kỳ'),
('11116', '298', '30', N'Xã Quang Khải'),
('11119', '298', '30', N'Xã Đại Hợp'),
('11122', '298', '30', N'Xã Dân An'),
('11125', '298', '30', N'Xã An Thanh'),
('11128', '298', '30', N'Xã Minh Đức'),
('11131', '298', '30', N'Xã Văn Tố'),
('11134', '298', '30', N'Xã Quang Trung'),
('11140', '298', '30', N'Xã Lạc Phượng'),
('11143', '298', '30', N'Xã Tiên Động'),
('11146', '298', '30', N'Xã Nguyên Giáp'),
('11149', '298', '30', N'Xã Hà Kỳ'),
('11152', '298', '30', N'Xã Hà Thanh'),
('11161', '299', '30', N'Xã Ứng Hoè'),
('11164', '299', '30', N'Xã Nghĩa An'),
('11167', '299', '30', N'Xã Đức Phúc'),
('11173', '299', '30', N'Xã An Đức'),
('11179', '299', '30', N'Xã Tân Hương'),
('11185', '299', '30', N'Xã Vĩnh Hòa'),
('11188', '299', '30', N'Xã Bình Xuyên'),
('11197', '299', '30', N'Xã Tân Phong'),
('11203', '299', '30', N'Thị trấn Ninh Giang'),
('11206', '299', '30', N'Xã Tân Quang'),
('11215', '299', '30', N'Xã Hồng Dụ'),
('11218', '299', '30', N'Xã Văn Hội'),
('11224', '299', '30', N'Xã Hồng Phong'),
('11227', '299', '30', N'Xã Hiệp Lực'),
('11230', '299', '30', N'Xã Kiến Phúc'),
('11233', '299', '30', N'Xã Hưng Long'),
('11239', '300', '30', N'Thị trấn Thanh Miện'),
('11242', '300', '30', N'Xã Thanh Tùng'),
('11245', '300', '30', N'Xã Phạm Kha'),
('11248', '300', '30', N'Xã Ngô Quyền'),
('11251', '300', '30', N'Xã Đoàn Tùng'),
('11254', '300', '30', N'Xã Hồng Quang'),
('11257', '300', '30', N'Xã Tân Trào'),
('11260', '300', '30', N'Xã Lam Sơn'),
('11263', '300', '30', N'Xã Đoàn Kết'),
('11266', '300', '30', N'Xã Lê Hồng'),
('11269', '300', '30', N'Xã Tứ Cường'),
('11275', '300', '30', N'Xã Ngũ Hùng'),
('11278', '300', '30', N'Xã Cao Thắng'),
('11281', '300', '30', N'Xã Chi Lăng Bắc'),
('11284', '300', '30', N'Xã Chi Lăng Nam'),
('11287', '300', '30', N'Xã Thanh Giang'),
('11293', '300', '30', N'Xã Hồng Phong'),
('11296', '303', '31', N'Phường Quán Toan'),
('11299', '303', '31', N'Phường Hùng Vương'),
('11302', '303', '31', N'Phường Sở Dầu'),
('11305', '303', '31', N'Phường Thượng Lý'),
('11311', '303', '31', N'Phường Minh Khai'),
('11320', '303', '31', N'Phường Hoàng Văn Thụ'),
('11323', '303', '31', N'Phường Phan Bội Châu'),
('11587', '303', '31', N'Phường Đại Bản'),
('11599', '303', '31', N'Phường An Hưng'),
('11602', '303', '31', N'Phường An Hồng'),
('11329', '304', '31', N'Phường Máy Chai'),
('11335', '304', '31', N'Phường Vạn Mỹ'),
('11338', '304', '31', N'Phường Cầu Tre'),
('11341', '304', '31', N'Phường Gia Viên'),
('11344', '304', '31', N'Phường Cầu Đất'),
('11350', '304', '31', N'Phường Đông Khê'),
('11359', '304', '31', N'Phường Đằng Giang'),
('11365', '304', '31', N'Phường Lạch Tray'),
('11371', '305', '31', N'Phường An Biên'),
('11383', '305', '31', N'Phường Trần Nguyên Hãn'),
('11395', '305', '31', N'Phường Hàng Kênh'),
('11401', '305', '31', N'Phường An Dương'),
('11404', '305', '31', N'Phường Dư Hàng Kênh'),
('11405', '305', '31', N'Phường Kênh Dương'),
('11407', '305', '31', N'Phường Vĩnh Niệm'),
('11410', '306', '31', N'Phường Đông Hải 1'),
('11411', '306', '31', N'Phường Đông Hải 2'),
('11413', '306', '31', N'Phường Đằng Lâm'),
('11414', '306', '31', N'Phường Thành Tô'),
('11416', '306', '31', N'Phường Đằng Hải'),
('11419', '306', '31', N'Phường Nam Hải'),
('11422', '306', '31', N'Phường Cát Bi'),
('11425', '306', '31', N'Phường Tràng Cát'),
('11431', '307', '31', N'Phường Đồng Hoà'),
('11434', '307', '31', N'Phường Bắc Sơn'),
('11437', '307', '31', N'Phường Nam Sơn'),
('11440', '307', '31', N'Phường Ngọc Sơn'),
('11443', '307', '31', N'Phường Trần Thành Ngọ'),
('11446', '307', '31', N'Phường Văn Đẩu'),
('11449', '307', '31', N'Phường Bắc Hà'),
('11455', '308', '31', N'Phường Ngọc Xuyên'),
('11458', '308', '31', N'Phường Hải Sơn'),
('11461', '308', '31', N'Phường Vạn Hương'),
('11465', '308', '31', N'Phường Minh Đức'),
('11467', '308', '31', N'Phường Bàng La'),
('11737', '308', '31', N'Phường Hợp Đức'),
('11683', '309', '31', N'Phường Đa Phúc'),
('11686', '309', '31', N'Phường Hưng Đạo'),
('11689', '309', '31', N'Phường Anh Dũng'),
('11692', '309', '31', N'Phường Hải Thành'),
('11707', '309', '31', N'Phường Hoà Nghĩa'),
('11740', '309', '31', N'Phường Tân Thành'),
('11473', '311', '31', N'Phường Minh Đức'),
('11485', '311', '31', N'Xã Liên Xuân'),
('11488', '311', '31', N'Phường Lưu Kiếm'),
('11500', '311', '31', N'Xã Bạch Đằng'),
('11503', '311', '31', N'Xã Ninh Sơn'),
('11506', '311', '31', N'Phường Quảng Thanh'),
('11512', '311', '31', N'Phường Trần Hưng Đạo'),
('11518', '311', '31', N'Xã Quang Trung'),
('11521', '311', '31', N'Phường Lê Hồng Phong'),
('11527', '311', '31', N'Phường Hoà Bình'),
('11530', '311', '31', N'Phường Thủy Hà'),
('11533', '311', '31', N'Phường An Lư'),
('11539', '311', '31', N'Phường Phạm Ngũ Lão'),
('11542', '311', '31', N'Phường Nam Triệu Giang'),
('11545', '311', '31', N'Phường Tam Hưng'),
('11551', '311', '31', N'Phường Lập Lễ'),
('11557', '311', '31', N'Phường Thiên Hương'),
('11560', '311', '31', N'Phường Thuỷ Đường'),
('11569', '311', '31', N'Phường Hoàng Lâm'),
('11572', '311', '31', N'Phường Hoa Động'),
('11578', '311', '31', N'Phường Dương Quan'),
('11581', '312', '31', N'Phường Lê Lợi'),
('11584', '312', '31', N'Phường Lê Thiện'),
('11590', '312', '31', N'Phường An Hoà'),
('11593', '312', '31', N'Phường Hồng Phong'),
('11596', '312', '31', N'Phường Tân Tiến'),
('11608', '312', '31', N'Phường Nam Sơn'),
('11614', '312', '31', N'Phường An Hải'),
('11617', '312', '31', N'Phường Đồng Thái'),
('11623', '312', '31', N'Phường An Đồng'),
('11626', '312', '31', N'Phường Hồng Thái'),
('11629', '313', '31', N'Thị trấn An Lão'),
('11632', '313', '31', N'Xã Bát Trang'),
('11635', '313', '31', N'Xã Trường Thọ'),
('11638', '313', '31', N'Xã Trường Thành'),
('11641', '313', '31', N'Xã An Tiến'),
('11644', '313', '31', N'Xã Quang Hưng'),
('11647', '313', '31', N'Xã Quang Trung'),
('11650', '313', '31', N'Xã Quốc Tuấn'),
('11653', '313', '31', N'Xã An Thắng'),
('11656', '313', '31', N'Thị trấn Trường Sơn'),
('11659', '313', '31', N'Xã Tân Dân'),
('11662', '313', '31', N'Xã Thái Sơn'),
('11665', '313', '31', N'Xã Tân Viên'),
('11668', '313', '31', N'Xã Mỹ Đức'),
('11671', '313', '31', N'Xã Chiến Thắng'),
('11674', '313', '31', N'Xã An Thọ'),
('11677', '313', '31', N'Xã An Thái'),
('11680', '314', '31', N'Thị trấn Núi Đối'),
('11695', '314', '31', N'Xã Đông Phương'),
('11698', '314', '31', N'Xã Thuận Thiên'),
('11701', '314', '31', N'Xã Hữu Bằng'),
('11704', '314', '31', N'Xã Đại Đồng'),
('11710', '314', '31', N'Xã Ngũ Phúc'),
('11713', '314', '31', N'Xã Kiến Quốc'),
('11716', '314', '31', N'Xã Du Lễ'),
('11722', '314', '31', N'Xã Thanh Sơn'),
('11725', '314', '31', N'Xã Minh Tân'),
('11728', '314', '31', N'Xã Kiến Hưng'),
('11734', '314', '31', N'Xã Tân Phong'),
('11743', '314', '31', N'Xã Tân Trào'),
('11746', '314', '31', N'Xã Đoàn Xá'),
('11749', '314', '31', N'Xã Tú Sơn'),
('11752', '314', '31', N'Xã Đại Hợp'),
('11755', '315', '31', N'Thị trấn Tiên Lãng')
) AS src ([Code], [DistrictCode], [ProvinceCode], [Name])
INNER JOIN [dbo].[VnDistrict] d ON d.[Code] = src.[DistrictCode]
INNER JOIN [dbo].[VnProvince] p ON p.[Id] = d.[ProvinceId] AND p.[Code] = src.[ProvinceCode]
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[VnWard] w WHERE w.[Code] = src.[Code])
  AND NOT EXISTS (SELECT 1 FROM [dbo].[VnWard] w WHERE w.[DistrictId] = d.[Id] AND w.[Name] = src.[Name]);
GO

-- Thêm mới: Chèn Phường/Xã còn thiếu vào đúng Quận/Huyện và Tỉnh/Thành phố, không ghi đè dữ liệu cũ.
INSERT INTO [dbo].[VnWard] ([DistrictId], [Code], [Name])
SELECT d.[Id], src.[Code], src.[Name]
FROM (VALUES
('11758', '315', '31', N'Xã Đại Thắng'),
('11761', '315', '31', N'Xã Tiên Cường'),
('11764', '315', '31', N'Xã Tự Cường'),
('11770', '315', '31', N'Xã Quyết Tiến'),
('11773', '315', '31', N'Xã Khởi Nghĩa'),
('11776', '315', '31', N'Xã Tiên Thanh'),
('11779', '315', '31', N'Xã Cấp Tiến'),
('11782', '315', '31', N'Xã Kiến Thiết'),
('11785', '315', '31', N'Xã Đoàn Lập'),
('11791', '315', '31', N'Xã Tân Minh'),
('11797', '315', '31', N'Xã Tiên Thắng'),
('11800', '315', '31', N'Xã Tiên Minh'),
('11803', '315', '31', N'Xã Bắc Hưng'),
('11806', '315', '31', N'Xã Nam Hưng'),
('11809', '315', '31', N'Xã Hùng Thắng'),
('11812', '315', '31', N'Xã Tây Hưng'),
('11815', '315', '31', N'Xã Đông Hưng'),
('11821', '315', '31', N'Xã Vinh Quang'),
('11824', '316', '31', N'Thị trấn Vĩnh Bảo'),
('11827', '316', '31', N'Xã Dũng Tiến'),
('11830', '316', '31', N'Xã Giang Biên'),
('11833', '316', '31', N'Xã Thắng Thuỷ'),
('11836', '316', '31', N'Xã Trung Lập'),
('11839', '316', '31', N'Xã Việt Tiến'),
('11842', '316', '31', N'Xã Vĩnh An'),
('11848', '316', '31', N'Xã Vĩnh Hoà'),
('11851', '316', '31', N'Xã Hùng Tiến'),
('11857', '316', '31', N'Xã Tân Hưng'),
('11860', '316', '31', N'Xã Tân Liên'),
('11866', '316', '31', N'Xã Vĩnh Hưng'),
('11875', '316', '31', N'Xã Vĩnh Hải'),
('11881', '316', '31', N'Xã Liên Am'),
('11884', '316', '31', N'Xã Lý Học'),
('11887', '316', '31', N'Xã Tam Cường'),
('11890', '316', '31', N'Xã Hoà Bình'),
('11893', '316', '31', N'Xã Tiền Phong'),
('11902', '316', '31', N'Xã Cao Minh'),
('11911', '316', '31', N'Xã Trấn Dương'),
('11914', '317', '31', N'Thị trấn Cát Bà'),
('11917', '317', '31', N'Thị trấn Cát Hải'),
('11920', '317', '31', N'Xã Nghĩa Lộ'),
('11923', '317', '31', N'Xã Đồng Bài'),
('11926', '317', '31', N'Xã Hoàng Châu'),
('11929', '317', '31', N'Xã Văn Phong'),
('11932', '317', '31', N'Xã Phù Long'),
('11935', '317', '31', N'Xã Gia Luận'),
('11938', '317', '31', N'Xã Hiền Hào'),
('11941', '317', '31', N'Xã Trân Châu'),
('11944', '317', '31', N'Xã Việt Hải'),
('11947', '317', '31', N'Xã Xuân Đám'),
('11950', '323', '33', N'Phường Lam Sơn'),
('11953', '323', '33', N'Phường Hiến Nam'),
('11956', '323', '33', N'Phường An Tảo'),
('11959', '323', '33', N'Phường Lê Lợi'),
('11962', '323', '33', N'Phường Minh Khai'),
('11968', '323', '33', N'Phường Hồng Châu'),
('11971', '323', '33', N'Xã Trung Nghĩa'),
('11974', '323', '33', N'Xã Liên Phương'),
('11977', '323', '33', N'Xã Phương Nam'),
('11980', '323', '33', N'Xã Quảng Châu'),
('11983', '323', '33', N'Xã Bảo Khê'),
('12331', '323', '33', N'Xã Phú Cường'),
('12334', '323', '33', N'Xã Hùng Cường'),
('12385', '323', '33', N'Xã Tân Hưng'),
('12388', '323', '33', N'Xã Hoàng Hanh'),
('11986', '325', '33', N'Thị trấn Như Quỳnh'),
('11989', '325', '33', N'Xã Lạc Đạo'),
('11992', '325', '33', N'Xã Chỉ Đạo'),
('11995', '325', '33', N'Xã Đại Đồng'),
('11998', '325', '33', N'Xã Việt Hưng'),
('12001', '325', '33', N'Xã Tân Quang'),
('12004', '325', '33', N'Xã Đình Dù'),
('12007', '325', '33', N'Xã Minh Hải'),
('12010', '325', '33', N'Xã Lương Tài'),
('12013', '325', '33', N'Xã Trưng Trắc'),
('12016', '325', '33', N'Xã Lạc Hồng'),
('12019', '326', '33', N'Thị trấn Văn Giang'),
('12022', '326', '33', N'Xã Xuân Quan'),
('12025', '326', '33', N'Xã Cửu Cao'),
('12028', '326', '33', N'Xã Phụng Công'),
('12031', '326', '33', N'Xã Nghĩa Trụ'),
('12034', '326', '33', N'Xã Long Hưng'),
('12037', '326', '33', N'Xã Vĩnh Khúc'),
('12040', '326', '33', N'Xã Liên Nghĩa'),
('12043', '326', '33', N'Xã Tân Tiến'),
('12046', '326', '33', N'Xã Thắng Lợi'),
('12049', '326', '33', N'Xã Mễ Sở'),
('12052', '327', '33', N'Thị trấn Yên Mỹ'),
('12055', '327', '33', N'Xã Nguyễn Văn Linh'),
('12061', '327', '33', N'Xã Đồng Than'),
('12064', '327', '33', N'Xã Ngọc Long'),
('12067', '327', '33', N'Xã Liêu Xá'),
('12070', '327', '33', N'Xã Hoàn Long'),
('12073', '327', '33', N'Xã Tân Lập'),
('12076', '327', '33', N'Xã Thanh Long'),
('12079', '327', '33', N'Xã Yên Phú'),
('12085', '327', '33', N'Xã Trung Hòa'),
('12091', '327', '33', N'Xã Việt Yên'),
('12100', '327', '33', N'Xã Tân Minh'),
('12103', '328', '33', N'Phường Bần Yên Nhân'),
('12106', '328', '33', N'Phường Phan Đình Phùng'),
('12109', '328', '33', N'Xã Cẩm Xá'),
('12112', '328', '33', N'Xã Dương Quang'),
('12115', '328', '33', N'Xã Hòa Phong'),
('12118', '328', '33', N'Phường Nhân Hòa'),
('12121', '328', '33', N'Phường Dị Sử'),
('12124', '328', '33', N'Phường Bạch Sam'),
('12127', '328', '33', N'Phường Minh Đức'),
('12130', '328', '33', N'Phường Phùng Chí Kiên'),
('12133', '328', '33', N'Xã Xuân Dục'),
('12136', '328', '33', N'Xã Ngọc Lâm'),
('12139', '328', '33', N'Xã Hưng Long'),
('12142', '329', '33', N'Thị trấn Ân Thi'),
('12145', '329', '33', N'Xã Phù Ủng'),
('12148', '329', '33', N'Xã Bắc Sơn'),
('12151', '329', '33', N'Xã Bãi Sậy'),
('12154', '329', '33', N'Xã Đào Dương'),
('12157', '329', '33', N'Xã Quang Vinh'),
('12160', '329', '33', N'Xã Vân Du'),
('12166', '329', '33', N'Xã Xuân Trúc'),
('12169', '329', '33', N'Xã Hoàng Hoa Thám'),
('12172', '329', '33', N'Xã Quảng Lãng'),
('12175', '329', '33', N'Xã Đa Lộc'),
('12178', '329', '33', N'Xã Đặng Lễ'),
('12181', '329', '33', N'Xã Cẩm Ninh'),
('12184', '329', '33', N'Xã Nguyễn Trãi'),
('12190', '329', '33', N'Xã Hồ Tùng Mậu'),
('12193', '329', '33', N'Xã Tiền Phong'),
('12196', '329', '33', N'Xã Hồng Quang'),
('12202', '329', '33', N'Xã Hạ Lễ'),
('12205', '330', '33', N'Thị trấn Khoái Châu'),
('12208', '330', '33', N'Xã Đông Tảo'),
('12211', '330', '33', N'Xã Bình Minh'),
('12214', '330', '33', N'Xã Phạm Hồng Thái'),
('12220', '330', '33', N'Xã Ông Đình'),
('12223', '330', '33', N'Xã Tân Dân'),
('12226', '330', '33', N'Xã Tứ Dân'),
('12229', '330', '33', N'Xã An Vĩ'),
('12232', '330', '33', N'Xã Đông Kết'),
('12238', '330', '33', N'Xã Dân Tiến'),
('12244', '330', '33', N'Xã Đồng Tiến'),
('12247', '330', '33', N'Xã Tân Châu'),
('12250', '330', '33', N'Xã Liên Khê'),
('12253', '330', '33', N'Xã Phùng Hưng'),
('12256', '330', '33', N'Xã Việt Hòa'),
('12259', '330', '33', N'Xã Đông Ninh'),
('12262', '330', '33', N'Xã Đại Tập'),
('12265', '330', '33', N'Xã Chí Minh'),
('12271', '330', '33', N'Xã Thuần Hưng'),
('12274', '330', '33', N'Xã Nguyễn Huệ'),
('12280', '331', '33', N'Thị trấn Lương Bằng'),
('12283', '331', '33', N'Xã Nghĩa Dân'),
('12286', '331', '33', N'Xã Toàn Thắng'),
('12289', '331', '33', N'Xã Vĩnh Xá'),
('12292', '331', '33', N'Xã Phạm Ngũ Lão'),
('12295', '331', '33', N'Xã Phú Thọ'),
('12298', '331', '33', N'Xã Đồng Thanh'),
('12301', '331', '33', N'Xã Song Mai'),
('12304', '331', '33', N'Xã Chính Nghĩa'),
('12313', '331', '33', N'Xã Mai Động'),
('12316', '331', '33', N'Xã Đức Hợp'),
('12319', '331', '33', N'Xã Hùng An'),
('12322', '331', '33', N'Xã Ngọc Thanh'),
('12325', '331', '33', N'Xã Diên Hồng'),
('12328', '331', '33', N'Xã Hiệp Cường'),
('12337', '332', '33', N'Thị trấn Vương'),
('12340', '332', '33', N'Xã Hưng Đạo'),
('12346', '332', '33', N'Xã Nhật Tân'),
('12352', '332', '33', N'Xã Lệ Xá'),
('12355', '332', '33', N'Xã An Viên'),
('12361', '332', '33', N'Xã Trung Dũng'),
('12364', '332', '33', N'Xã Hải Thắng'),
('12367', '332', '33', N'Xã Thủ Sỹ'),
('12370', '332', '33', N'Xã Thiện Phiến'),
('12373', '332', '33', N'Xã Thụy Lôi'),
('12376', '332', '33', N'Xã Cương Chính'),
('12391', '333', '33', N'Thị trấn Trần Cao'),
('12394', '333', '33', N'Xã Minh Tân'),
('12397', '333', '33', N'Xã Phan Sào Nam'),
('12400', '333', '33', N'Xã Quang Hưng'),
('12403', '333', '33', N'Xã Minh Hoàng'),
('12406', '333', '33', N'Xã Đoàn Đào'),
('12409', '333', '33', N'Xã Tống Phan'),
('12412', '333', '33', N'Xã Đình Cao'),
('12415', '333', '33', N'Xã Nhật Quang'),
('12421', '333', '33', N'Xã Tam Đa'),
('12424', '333', '33', N'Xã Tiên Tiến'),
('12427', '333', '33', N'Xã Nguyên Hòa'),
('12430', '333', '33', N'Xã Tống Trân'),
('12433', '336', '34', N'Phường Lê Hồng Phong'),
('12436', '336', '34', N'Phường Bồ Xuyên'),
('12439', '336', '34', N'Phường Đề Thám'),
('12442', '336', '34', N'Phường Kỳ Bá'),
('12445', '336', '34', N'Phường Quang Trung'),
('12448', '336', '34', N'Phường Phú Khánh'),
('12451', '336', '34', N'Phường Tiền Phong'),
('12452', '336', '34', N'Phường Trần Hưng Đạo'),
('12454', '336', '34', N'Phường Trần Lãm'),
('12457', '336', '34', N'Xã Đông Hòa'),
('12460', '336', '34', N'Phường Hoàng Diệu'),
('12463', '336', '34', N'Xã Phú Xuân'),
('12466', '336', '34', N'Xã Vũ Phúc'),
('12469', '336', '34', N'Xã Vũ Chính'),
('12817', '336', '34', N'Xã Đông Mỹ'),
('12820', '336', '34', N'Xã Đông Thọ'),
('13084', '336', '34', N'Xã Vũ Đông'),
('13108', '336', '34', N'Xã Vũ Lạc'),
('13225', '336', '34', N'Xã Tân Bình'),
('12472', '338', '34', N'Thị trấn Quỳnh Côi'),
('12475', '338', '34', N'Xã An Khê'),
('12478', '338', '34', N'Xã An Đồng'),
('12481', '338', '34', N'Xã Quỳnh Hoa'),
('12484', '338', '34', N'Xã Quỳnh Lâm'),
('12487', '338', '34', N'Xã Quỳnh Thọ'),
('12490', '338', '34', N'Xã An Hiệp'),
('12493', '338', '34', N'Xã Quỳnh Hoàng'),
('12496', '338', '34', N'Xã Quỳnh Giao'),
('12499', '338', '34', N'Xã An Thái'),
('12502', '338', '34', N'Xã An Cầu'),
('12505', '338', '34', N'Xã Quỳnh Hồng'),
('12508', '338', '34', N'Xã Quỳnh Khê'),
('12511', '338', '34', N'Xã Quỳnh Minh'),
('12514', '338', '34', N'Xã An Ninh'),
('12517', '338', '34', N'Xã Quỳnh Ngọc'),
('12520', '338', '34', N'Xã Quỳnh Hải'),
('12523', '338', '34', N'Thị trấn An Bài'),
('12526', '338', '34', N'Xã An Ấp'),
('12529', '338', '34', N'Xã Quỳnh Hội'),
('12532', '338', '34', N'Xã Châu Sơn'),
('12535', '338', '34', N'Xã Quỳnh Mỹ'),
('12538', '338', '34', N'Xã An Quí'),
('12541', '338', '34', N'Xã An Thanh'),
('12547', '338', '34', N'Xã An Vũ'),
('12550', '338', '34', N'Xã An Lễ'),
('12553', '338', '34', N'Xã Quỳnh Hưng'),
('12559', '338', '34', N'Xã An Mỹ'),
('12562', '338', '34', N'Xã Quỳnh Nguyên'),
('12565', '338', '34', N'Xã An Vinh'),
('12571', '338', '34', N'Xã An Dục'),
('12574', '338', '34', N'Xã Đông Hải'),
('12577', '338', '34', N'Xã Trang Bảo Xá'),
('12580', '338', '34', N'Xã An Tràng'),
('12583', '338', '34', N'Xã Đồng Tiến'),
('12586', '339', '34', N'Thị trấn Hưng Hà'),
('12589', '339', '34', N'Xã Quang Trung'),
('12592', '339', '34', N'Xã Tân Lễ'),
('12595', '339', '34', N'Xã Cộng Hòa'),
('12601', '339', '34', N'Xã Canh Tân'),
('12604', '339', '34', N'Xã Hòa Tiến'),
('12610', '339', '34', N'Xã Tân Tiến'),
('12613', '339', '34', N'Thị trấn Hưng Nhân'),
('12616', '339', '34', N'Xã Đoan Hùng'),
('12619', '339', '34', N'Xã Duyên Hải'),
('12622', '339', '34', N'Xã Tân Hòa'),
('12625', '339', '34', N'Xã Văn Cẩm'),
('12628', '339', '34', N'Xã Bắc Sơn'),
('12631', '339', '34', N'Xã Đông Đô'),
('12634', '339', '34', N'Xã Phúc Khánh'),
('12637', '339', '34', N'Xã Liên Hiệp'),
('12640', '339', '34', N'Xã Tây Đô'),
('12643', '339', '34', N'Xã Thống Nhất'),
('12646', '339', '34', N'Xã Tiến Đức'),
('12649', '339', '34', N'Xã Thái Hưng'),
('12652', '339', '34', N'Xã Thái Phương'),
('12655', '339', '34', N'Xã Hòa Bình'),
('12656', '339', '34', N'Xã Chi Lăng'),
('12658', '339', '34', N'Xã Minh Khai'),
('12661', '339', '34', N'Xã Hồng An'),
('12664', '339', '34', N'Xã Kim Chung'),
('12667', '339', '34', N'Xã Hồng Lĩnh'),
('12670', '339', '34', N'Xã Minh Tân'),
('12673', '339', '34', N'Xã Văn Lang'),
('12676', '339', '34', N'Xã Độc Lập'),
('12679', '339', '34', N'Xã Chí Hòa'),
('12682', '339', '34', N'Xã Minh Hòa'),
('12685', '339', '34', N'Xã Hồng Minh'),
('12688', '340', '34', N'Thị trấn Đông Hưng'),
('12694', '340', '34', N'Xã Đông Phương'),
('12700', '340', '34', N'Xã Liên An Đô'),
('12703', '340', '34', N'Xã Đông Sơn'),
('12706', '340', '34', N'Xã Đông Cường'),
('12709', '340', '34', N'Xã Phú Lương'),
('12712', '340', '34', N'Xã Mê Linh'),
('12715', '340', '34', N'Xã Lô Giang'),
('12718', '340', '34', N'Xã Đông La'),
('12721', '340', '34', N'Xã Minh Tân'),
('12724', '340', '34', N'Xã Đông Xá'),
('12730', '340', '34', N'Xã Nguyên Xá'),
('12736', '340', '34', N'Xã Phong Dương Tiến'),
('12739', '340', '34', N'Xã Hồng Việt'),
('12745', '340', '34', N'Xã Hà Giang'),
('12748', '340', '34', N'Xã Đông Kinh'),
('12751', '340', '34', N'Xã Đông Hợp'),
('12754', '340', '34', N'Xã Thăng Long'),
('12757', '340', '34', N'Xã Đông Các'),
('12760', '340', '34', N'Xã Phú Châu'),
('12763', '340', '34', N'Xã Liên Hoa'),
('12769', '340', '34', N'Xã Đông Tân'),
('12772', '340', '34', N'Xã Đông Vinh'),
('12775', '340', '34', N'Xã Xuân Quang Động'),
('12778', '340', '34', N'Xã Hồng Bạch'),
('12784', '340', '34', N'Xã Trọng Quan'),
('12790', '340', '34', N'Xã Hồng Giang'),
('12793', '340', '34', N'Xã Đông Quan'),
('12802', '340', '34', N'Xã Đông Á'),
('12808', '340', '34', N'Xã Đông Hoàng'),
('12811', '340', '34', N'Xã Đông Dương'),
('12823', '340', '34', N'Xã Minh Phú'),
('12826', '341', '34', N'Thị trấn Diêm Điền'),
('12832', '341', '34', N'Xã Thụy Trường'),
('12841', '341', '34', N'Xã Hồng Dũng'),
('12844', '341', '34', N'Xã Thụy Quỳnh'),
('12847', '341', '34', N'Xã An Tân'),
('12850', '341', '34', N'Xã Thụy Ninh'),
('12853', '341', '34', N'Xã Thụy Hưng'),
('12856', '341', '34', N'Xã Thụy Việt'),
('12859', '341', '34', N'Xã Thụy Văn'),
('12862', '341', '34', N'Xã Thụy Xuân'),
('12865', '341', '34', N'Xã Dương Phúc'),
('12868', '341', '34', N'Xã Thụy Trình'),
('12871', '341', '34', N'Xã Thụy Bình'),
('12874', '341', '34', N'Xã Thụy Chính'),
('12877', '341', '34', N'Xã Thụy Dân'),
('12880', '341', '34', N'Xã Thụy Hải'),
('12889', '341', '34', N'Xã Thụy Liên'),
('12892', '341', '34', N'Xã Thụy Duyên'),
('12898', '341', '34', N'Xã Thụy Thanh'),
('12901', '341', '34', N'Xã Thụy Sơn'),
('12904', '341', '34', N'Xã Thụy Phong'),
('12907', '341', '34', N'Xã Thái Thượng'),
('12910', '341', '34', N'Xã Thái Nguyên'),
('12916', '341', '34', N'Xã Dương Hồng Thủy'),
('12919', '341', '34', N'Xã Thái Giang'),
('12922', '341', '34', N'Xã Hòa An'),
('12925', '341', '34', N'Xã Sơn Hà'),
('12934', '341', '34', N'Xã Thái Phúc'),
('12937', '341', '34', N'Xã Thái Hưng'),
('12940', '341', '34', N'Xã Thái Đô'),
('12943', '341', '34', N'Xã Thái Xuyên'),
('12949', '341', '34', N'Xã Mỹ Lộc'),
('12958', '341', '34', N'Xã Tân Học'),
('12961', '341', '34', N'Xã Thái Thịnh'),
('12964', '341', '34', N'Xã Thuần Thành'),
('12967', '341', '34', N'Xã Thái Thọ'),
('12970', '342', '34', N'Thị trấn Tiền Hải'),
('12976', '342', '34', N'Xã Đông Trà'),
('12979', '342', '34', N'Xã Đông Long'),
('12985', '342', '34', N'Xã Vũ Lăng'),
('12988', '342', '34', N'Xã Đông Xuyên'),
('12991', '342', '34', N'Xã Tây Lương'),
('12994', '342', '34', N'Xã Tây Ninh'),
('12997', '342', '34', N'Xã Đông Quang'),
('13000', '342', '34', N'Xã Đông Hoàng'),
('13003', '342', '34', N'Xã Đông Minh'),
('13012', '342', '34', N'Xã An Ninh'),
('13018', '342', '34', N'Xã Đông Cơ'),
('13021', '342', '34', N'Xã Tây Giang'),
('13024', '342', '34', N'Xã Đông Lâm'),
('13027', '342', '34', N'Xã Phương Công'),
('13030', '342', '34', N'Xã Ái Quốc'),
('13036', '342', '34', N'Xã Nam Cường'),
('13039', '342', '34', N'Xã Vân Trường'),
('13045', '342', '34', N'Xã Nam Chính'),
('13048', '342', '34', N'Xã Bắc Hải'),
('13051', '342', '34', N'Xã Nam Thịnh'),
('13054', '342', '34', N'Xã Nam Hà'),
('13057', '342', '34', N'Xã Nam Tiến'),
('13060', '342', '34', N'Xã Nam Trung'),
('13063', '342', '34', N'Xã Nam Hồng'),
('13066', '342', '34', N'Xã Nam Hưng'),
('13069', '342', '34', N'Xã Nam Hải'),
('13072', '342', '34', N'Xã Nam Phú'),
('13075', '343', '34', N'Thị trấn Kiến Xương'),
('13078', '343', '34', N'Xã Trà Giang'),
('13081', '343', '34', N'Xã Quốc Tuấn'),
('13087', '343', '34', N'Xã An Bình'),
('13090', '343', '34', N'Xã Tây Sơn'),
('13093', '343', '34', N'Xã Hồng Thái'),
('13096', '343', '34', N'Xã Bình Nguyên'),
('13102', '343', '34', N'Xã Lê Lợi'),
('13111', '343', '34', N'Xã Vũ Lễ'),
('13114', '343', '34', N'Xã Thanh Tân'),
('13120', '343', '34', N'Xã Thống Nhất'),
('13126', '343', '34', N'Xã Vũ Ninh'),
('13129', '343', '34', N'Xã Vũ An'),
('13132', '343', '34', N'Xã Quang Lịch'),
('13135', '343', '34', N'Xã Hòa Bình'),
('13138', '343', '34', N'Xã Bình Minh'),
('13141', '343', '34', N'Xã Vũ Quí'),
('13144', '343', '34', N'Xã Quang Bình'),
('13150', '343', '34', N'Xã Vũ Trung'),
('13156', '343', '34', N'Xã Vũ Công'),
('13159', '343', '34', N'Xã Hồng Vũ'),
('13162', '343', '34', N'Xã Quang Minh'),
('13165', '343', '34', N'Xã Quang Trung'),
('13171', '343', '34', N'Xã Minh Quang'),
('13177', '343', '34', N'Xã Minh Tân'),
('13180', '343', '34', N'Xã Nam Bình'),
('13183', '343', '34', N'Xã Bình Thanh'),
('13186', '343', '34', N'Xã Bình Định'),
('13189', '343', '34', N'Xã Hồng Tiến'),
('13192', '344', '34', N'Thị trấn Vũ Thư'),
('13195', '344', '34', N'Xã Hồng Lý'),
('13198', '344', '34', N'Xã Đồng Thanh'),
('13201', '344', '34', N'Xã Xuân Hòa'),
('13204', '344', '34', N'Xã Hiệp Hòa'),
('13207', '344', '34', N'Xã Phúc Thành'),
('13210', '344', '34', N'Xã Tân Phong'),
('13213', '344', '34', N'Xã Song Lãng'),
('13216', '344', '34', N'Xã Tân Hòa'),
('13219', '344', '34', N'Xã Việt Hùng'),
('13222', '344', '34', N'Xã Minh Lãng'),
('13228', '344', '34', N'Xã Minh Khai'),
('13231', '344', '34', N'Xã Dũng Nghĩa'),
('13234', '344', '34', N'Xã Minh Quang'),
('13237', '344', '34', N'Xã Tam Quang'),
('13240', '344', '34', N'Xã Tân Lập'),
('13243', '344', '34', N'Xã Bách Thuận'),
('13246', '344', '34', N'Xã Tự Tân'),
('13249', '344', '34', N'Xã Song An'),
('13252', '344', '34', N'Xã Trung An'),
('13255', '344', '34', N'Xã Vũ Hội'),
('13258', '344', '34', N'Xã Hòa Bình'),
('13261', '344', '34', N'Xã Nguyên Xá'),
('13264', '344', '34', N'Xã Việt Thuận'),
('13267', '344', '34', N'Xã Vũ Vinh'),
('13270', '344', '34', N'Xã Vũ Đoài'),
('13273', '344', '34', N'Xã Vũ Tiến'),
('13276', '344', '34', N'Xã Vũ Vân'),
('13279', '344', '34', N'Xã Duy Nhất'),
('13282', '344', '34', N'Xã Hồng Phong'),
('13285', '347', '35', N'Phường Quang Trung'),
('13291', '347', '35', N'Phường Lê Hồng Phong'),
('13294', '347', '35', N'Phường Châu Cầu'),
('13303', '347', '35', N'Phường Lam Hạ'),
('13306', '347', '35', N'Xã Phù Vân'),
('13309', '347', '35', N'Phường Liêm Chính'),
('13315', '347', '35', N'Phường Thanh Châu'),
('13318', '347', '35', N'Phường Châu Sơn'),
('13366', '347', '35', N'Phường Tân Hiệp'),
('13426', '347', '35', N'Xã Kim Bình'),
('13444', '347', '35', N'Phường Tân Liêm'),
('13459', '347', '35', N'Phường Thanh Tuyền'),
('13507', '347', '35', N'Xã Đinh Xá'),
('13513', '347', '35', N'Xã Trịnh Xá'),
('13321', '349', '35', N'Phường Đồng Văn'),
('13324', '349', '35', N'Phường Hòa Mạc'),
('13327', '349', '35', N'Xã Mộc Hoàn'),
('13330', '349', '35', N'Phường Châu Giang'),
('13333', '349', '35', N'Phường Bạch Thượng'),
('13336', '349', '35', N'Phường Duy Minh'),
('13342', '349', '35', N'Phường Duy Hải'),
('13345', '349', '35', N'Xã Chuyên Ngoại'),
('13348', '349', '35', N'Phường Yên Bắc'),
('13351', '349', '35', N'Xã Trác Văn'),
('13354', '349', '35', N'Phường Tiên Nội'),
('13357', '349', '35', N'Phường Hoàng Đông'),
('13360', '349', '35', N'Xã Yên Nam'),
('13363', '349', '35', N'Xã Tiên Ngoại'),
('13369', '349', '35', N'Xã Tiên Sơn'),
('13384', '350', '35', N'Phường Quế'),
('13387', '350', '35', N'Xã Nguyễn Úy'),
('13390', '350', '35', N'Phường Đại Cương'),
('13393', '350', '35', N'Phường Lê Hồ'),
('13396', '350', '35', N'Phường Tượng Lĩnh'),
('13402', '350', '35', N'Phường Tân Tựu'),
('13405', '350', '35', N'Phường Đồng Hóa'),
('13408', '350', '35', N'Xã Hoàng Tây'),
('13411', '350', '35', N'Phường Tân Sơn'),
('13414', '350', '35', N'Xã Thụy Lôi'),
('13417', '350', '35', N'Xã Văn Xá'),
('13420', '350', '35', N'Xã Khả Phong'),
('13423', '350', '35', N'Phường Ngọc Sơn'),
('13429', '350', '35', N'Phường Ba Sao'),
('13432', '350', '35', N'Xã Liên Sơn'),
('13435', '350', '35', N'Phường Thi Sơn'),
('13438', '350', '35', N'Xã Thanh Sơn'),
('13441', '351', '35', N'Thị trấn Kiện Khê'),
('13450', '351', '35', N'Xã Liêm Phong'),
('13453', '351', '35', N'Xã Thanh Hà'),
('13456', '351', '35', N'Xã Liêm Cần'),
('13465', '351', '35', N'Xã Liêm Thuận'),
('13468', '351', '35', N'Xã Thanh Thủy'),
('13471', '351', '35', N'Xã Thanh Phong'),
('13474', '351', '35', N'Thị trấn Tân Thanh'),
('13477', '351', '35', N'Xã Thanh Tân'),
('13480', '351', '35', N'Xã Liêm Túc'),
('13483', '351', '35', N'Xã Liêm Sơn'),
('13486', '351', '35', N'Xã Thanh Hương'),
('13489', '351', '35', N'Xã Thanh Nghị'),
('13492', '351', '35', N'Xã Thanh Tâm'),
('13495', '351', '35', N'Xã Thanh Nguyên'),
('13498', '351', '35', N'Xã Thanh Hải'),
('13501', '352', '35', N'Thị trấn Bình Mỹ'),
('13504', '352', '35', N'Xã Bình Nghĩa'),
('13510', '352', '35', N'Xã Tràng An'),
('13516', '352', '35', N'Xã Đồng Du'),
('13519', '352', '35', N'Xã Ngọc Lũ'),
('13525', '352', '35', N'Xã Đồn Xá'),
('13528', '352', '35', N'Xã An Ninh')
) AS src ([Code], [DistrictCode], [ProvinceCode], [Name])
INNER JOIN [dbo].[VnDistrict] d ON d.[Code] = src.[DistrictCode]
INNER JOIN [dbo].[VnProvince] p ON p.[Id] = d.[ProvinceId] AND p.[Code] = src.[ProvinceCode]
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[VnWard] w WHERE w.[Code] = src.[Code])
  AND NOT EXISTS (SELECT 1 FROM [dbo].[VnWard] w WHERE w.[DistrictId] = d.[Id] AND w.[Name] = src.[Name]);
GO

-- Thêm mới: Chèn Phường/Xã còn thiếu vào đúng Quận/Huyện và Tỉnh/Thành phố, không ghi đè dữ liệu cũ.
INSERT INTO [dbo].[VnWard] ([DistrictId], [Code], [Name])
SELECT d.[Id], src.[Code], src.[Name]
FROM (VALUES
('13531', '352', '35', N'Xã Bồ Đề'),
('13540', '352', '35', N'Xã Bình An'),
('13543', '352', '35', N'Xã Vũ Bản'),
('13546', '352', '35', N'Xã Trung Lương'),
('13552', '352', '35', N'Xã An Đổ'),
('13555', '352', '35', N'Xã La Sơn'),
('13558', '352', '35', N'Xã Tiêu Động'),
('13561', '352', '35', N'Xã An Lão'),
('13567', '353', '35', N'Xã Hợp Lý'),
('13570', '353', '35', N'Xã Nguyên Lý'),
('13573', '353', '35', N'Xã Chính Lý'),
('13576', '353', '35', N'Xã Chân Lý'),
('13579', '353', '35', N'Xã Đạo Lý'),
('13582', '353', '35', N'Xã Công Lý'),
('13585', '353', '35', N'Xã Văn Lý'),
('13588', '353', '35', N'Xã Bắc Lý'),
('13591', '353', '35', N'Xã Đức Lý'),
('13594', '353', '35', N'Xã Trần Hưng Đạo'),
('13597', '353', '35', N'Thị trấn Vĩnh Trụ'),
('13600', '353', '35', N'Xã Nhân Thịnh'),
('13606', '353', '35', N'Xã Nhân Khang'),
('13609', '353', '35', N'Xã Nhân Mỹ'),
('13612', '353', '35', N'Xã Nhân Nghĩa'),
('13615', '353', '35', N'Xã Nhân Chính'),
('13618', '353', '35', N'Xã Nhân Bình'),
('13621', '353', '35', N'Xã Phú Phúc'),
('13624', '353', '35', N'Xã Xuân Khê'),
('13627', '353', '35', N'Xã Tiến Thắng'),
('13630', '353', '35', N'Xã Hòa Hậu'),
('13636', '356', '36', N'Phường Vị Xuyên'),
('13657', '356', '36', N'Phường Trường Thi'),
('13666', '356', '36', N'Phường Trần Hưng Đạo'),
('13669', '356', '36', N'Phường Cửa Bắc'),
('13678', '356', '36', N'Phường Năng Tĩnh'),
('13681', '356', '36', N'Phường Quang Trung'),
('13684', '356', '36', N'Phường Lộc Hạ'),
('13687', '356', '36', N'Phường Lộc Vượng'),
('13690', '356', '36', N'Phường Cửa Nam'),
('13693', '356', '36', N'Phường Lộc Hòa'),
('13696', '356', '36', N'Phường Nam Phong'),
('13699', '356', '36', N'Phường Mỹ Xá'),
('13705', '356', '36', N'Phường Nam Vân'),
('13708', '356', '36', N'Phường Hưng Lộc'),
('13711', '356', '36', N'Xã Mỹ Hà'),
('13717', '356', '36', N'Xã Mỹ Thắng'),
('13720', '356', '36', N'Xã Mỹ Trung'),
('13723', '356', '36', N'Xã Mỹ Tân'),
('13726', '356', '36', N'Xã Mỹ Phúc'),
('13732', '356', '36', N'Xã Mỹ Thuận'),
('13735', '356', '36', N'Xã Mỹ Lộc'),
('13741', '359', '36', N'Thị trấn Gôi'),
('13747', '359', '36', N'Xã Hiển Khánh'),
('13750', '359', '36', N'Xã Minh Tân'),
('13753', '359', '36', N'Xã Hợp Hưng'),
('13756', '359', '36', N'Xã Đại An'),
('13762', '359', '36', N'Xã Cộng Hòa'),
('13765', '359', '36', N'Xã Trung Thành'),
('13768', '359', '36', N'Xã Quang Trung'),
('13777', '359', '36', N'Xã Thành Lợi'),
('13780', '359', '36', N'Xã Kim Thái'),
('13783', '359', '36', N'Xã Liên Minh'),
('13786', '359', '36', N'Xã Đại Thắng'),
('13789', '359', '36', N'Xã Tam Thanh'),
('13792', '359', '36', N'Xã Vĩnh Hào'),
('13795', '360', '36', N'Thị trấn Lâm'),
('13801', '360', '36', N'Xã Trung Nghĩa'),
('13807', '360', '36', N'Xã Tân Minh'),
('13810', '360', '36', N'Xã Yên Thọ'),
('13819', '360', '36', N'Xã Phú Hưng'),
('13822', '360', '36', N'Xã Yên Chính'),
('13825', '360', '36', N'Xã Yên Bình'),
('13831', '360', '36', N'Xã Yên Mỹ'),
('13834', '360', '36', N'Xã Yên Dương'),
('13843', '360', '36', N'Xã Yên Khánh'),
('13846', '360', '36', N'Xã Yên Phong'),
('13849', '360', '36', N'Xã Yên Ninh'),
('13852', '360', '36', N'Xã Yên Lương'),
('13861', '360', '36', N'Xã Yên Tiến'),
('13864', '360', '36', N'Xã Yên Thắng'),
('13867', '360', '36', N'Xã Yên Phúc'),
('13870', '360', '36', N'Xã Yên Cường'),
('13873', '360', '36', N'Xã Yên Lộc'),
('13876', '360', '36', N'Xã Hồng Quang'),
('13879', '360', '36', N'Xã Yên Đồng'),
('13882', '360', '36', N'Xã Yên Khang'),
('13885', '360', '36', N'Xã Yên Nhân'),
('13888', '360', '36', N'Xã Yên Trị'),
('13891', '361', '36', N'Thị trấn Liễu Đề'),
('13894', '361', '36', N'Thị trấn Rạng Đông'),
('13900', '361', '36', N'Xã Đồng Thịnh'),
('13906', '361', '36', N'Xã Nghĩa Thái'),
('13909', '361', '36', N'Xã Hoàng Nam'),
('13912', '361', '36', N'Xã Nghĩa Châu'),
('13915', '361', '36', N'Xã Nghĩa Trung'),
('13918', '361', '36', N'Xã Nghĩa Sơn'),
('13921', '361', '36', N'Xã Nghĩa Lạc'),
('13924', '361', '36', N'Xã Nghĩa Hồng'),
('13927', '361', '36', N'Xã Nghĩa Phong'),
('13930', '361', '36', N'Xã Nghĩa Phú'),
('13939', '361', '36', N'Thị trấn Quỹ Nhất'),
('13942', '361', '36', N'Xã Nghĩa Hùng'),
('13945', '361', '36', N'Xã Nghĩa Lâm'),
('13948', '361', '36', N'Xã Nghĩa Thành'),
('13951', '361', '36', N'Xã Phúc Thắng'),
('13954', '361', '36', N'Xã Nghĩa Lợi'),
('13957', '361', '36', N'Xã Nghĩa Hải'),
('13963', '361', '36', N'Xã Nam Điền'),
('13966', '362', '36', N'Thị trấn Nam Giang'),
('13972', '362', '36', N'Xã Nam Điền'),
('13975', '362', '36', N'Xã Nghĩa An'),
('13978', '362', '36', N'Xã Nam Thắng'),
('13984', '362', '36', N'Xã Hồng Quang'),
('13987', '362', '36', N'Xã Tân Thịnh'),
('13990', '362', '36', N'Xã Nam Cường'),
('13993', '362', '36', N'Xã Nam Hồng'),
('13996', '362', '36', N'Xã Nam Hùng'),
('13999', '362', '36', N'Xã Nam Hoa'),
('14002', '362', '36', N'Xã Nam Dương'),
('14005', '362', '36', N'Xã Nam Thanh'),
('14008', '362', '36', N'Xã Nam Lợi'),
('14011', '362', '36', N'Xã Bình Minh'),
('14014', '362', '36', N'Xã Đồng Sơn'),
('14017', '362', '36', N'Xã Nam Tiến'),
('14020', '362', '36', N'Xã Nam Hải'),
('14023', '362', '36', N'Xã Nam Thái'),
('14026', '363', '36', N'Thị trấn Cổ Lễ'),
('14029', '363', '36', N'Xã Phương Định'),
('14032', '363', '36', N'Xã Trực Chính'),
('14035', '363', '36', N'Xã Trung Đông'),
('14038', '363', '36', N'Xã Liêm Hải'),
('14041', '363', '36', N'Xã Trực Tuấn'),
('14044', '363', '36', N'Xã Việt Hùng'),
('14047', '363', '36', N'Xã Trực Đạo'),
('14050', '363', '36', N'Xã Trực Hưng'),
('14053', '363', '36', N'Xã Trực Nội'),
('14056', '363', '36', N'Thị trấn Cát Thành'),
('14059', '363', '36', N'Xã Trực Thanh'),
('14062', '363', '36', N'Xã Trực Khang'),
('14065', '363', '36', N'Xã Trực Thuận'),
('14068', '363', '36', N'Xã Trực Mỹ'),
('14071', '363', '36', N'Xã Trực Đại'),
('14074', '363', '36', N'Xã Trực Cường'),
('14077', '363', '36', N'Thị trấn Ninh Cường'),
('14080', '363', '36', N'Xã Trực Thái'),
('14083', '363', '36', N'Xã Trực Hùng'),
('14086', '363', '36', N'Xã Trực Thắng'),
('14089', '364', '36', N'Thị trấn Xuân Trường'),
('14092', '364', '36', N'Xã Xuân Châu'),
('14095', '364', '36', N'Xã Xuân Hồng'),
('14098', '364', '36', N'Xã Xuân Thành'),
('14101', '364', '36', N'Xã Xuân Thượng'),
('14104', '364', '36', N'Xã Xuân Giang'),
('14110', '364', '36', N'Xã Xuân Tân'),
('14116', '364', '36', N'Xã Xuân Ngọc'),
('14122', '364', '36', N'Xã Trà Lũ'),
('14125', '364', '36', N'Xã Thọ Nghiệp'),
('14128', '364', '36', N'Xã Xuân Phú'),
('14134', '364', '36', N'Xã Xuân Vinh'),
('14143', '364', '36', N'Xã Xuân Ninh'),
('14146', '364', '36', N'Xã Xuân Phúc'),
('14152', '365', '36', N'Thị trấn Quất Lâm'),
('14155', '365', '36', N'Xã Giao Hương'),
('14158', '365', '36', N'Xã Hồng Thuận'),
('14161', '365', '36', N'Xã Giao Thiện'),
('14164', '365', '36', N'Xã Giao Thanh'),
('14167', '365', '36', N'Thị trấn Giao Thủy'),
('14170', '365', '36', N'Xã Bình Hòa'),
('14176', '365', '36', N'Xã Giao Hà'),
('14179', '365', '36', N'Xã Giao Nhân'),
('14182', '365', '36', N'Xã Giao An'),
('14185', '365', '36', N'Xã Giao Lạc'),
('14188', '365', '36', N'Xã Giao Châu'),
('14191', '365', '36', N'Xã Giao Tân'),
('14194', '365', '36', N'Xã Giao Yến'),
('14197', '365', '36', N'Xã Giao Xuân'),
('14200', '365', '36', N'Xã Giao Thịnh'),
('14203', '365', '36', N'Xã Giao Hải'),
('14206', '365', '36', N'Xã Bạch Long'),
('14209', '365', '36', N'Xã Giao Long'),
('14212', '365', '36', N'Xã Giao Phong'),
('14215', '366', '36', N'Thị trấn Yên Định'),
('14218', '366', '36', N'Thị trấn Cồn'),
('14221', '366', '36', N'Thị trấn Thịnh Long'),
('14224', '366', '36', N'Xã Hải Nam'),
('14227', '366', '36', N'Xã Hải Trung'),
('14233', '366', '36', N'Xã Hải Minh'),
('14236', '366', '36', N'Xã Hải Anh'),
('14248', '366', '36', N'Xã Hải Hưng'),
('14254', '366', '36', N'Xã Hải Long'),
('14260', '366', '36', N'Xã Hải Đường'),
('14263', '366', '36', N'Xã Hải Lộc'),
('14266', '366', '36', N'Xã Hải Quang'),
('14269', '366', '36', N'Xã Hải Đông'),
('14272', '366', '36', N'Xã Hải Sơn'),
('14275', '366', '36', N'Xã Hải Tân'),
('14281', '366', '36', N'Xã Hải Phong'),
('14284', '366', '36', N'Xã Hải An'),
('14287', '366', '36', N'Xã Hải Tây'),
('14293', '366', '36', N'Xã Hải Phú'),
('14296', '366', '36', N'Xã Hải Giang'),
('14302', '366', '36', N'Xã Hải Ninh'),
('14308', '366', '36', N'Xã Hải Xuân'),
('14311', '366', '36', N'Xã Hải Châu'),
('14317', '366', '36', N'Xã Hải Hòa'),
('14362', '370', '37', N'Phường Bắc Sơn'),
('14365', '370', '37', N'Phường Trung Sơn'),
('14368', '370', '37', N'Phường Nam Sơn'),
('14369', '370', '37', N'Phường Tây Sơn'),
('14371', '370', '37', N'Xã Yên Sơn'),
('14374', '370', '37', N'Phường Yên Bình'),
('14375', '370', '37', N'Phường Tân Bình'),
('14377', '370', '37', N'Xã Quang Sơn'),
('14380', '370', '37', N'Xã Đông Sơn'),
('14386', '372', '37', N'Xã Xích Thổ'),
('14389', '372', '37', N'Xã Gia Lâm'),
('14392', '372', '37', N'Xã Gia Sơn'),
('14395', '372', '37', N'Xã Thạch Bình'),
('14398', '372', '37', N'Xã Gia Thủy'),
('14401', '372', '37', N'Xã Gia Tường'),
('14404', '372', '37', N'Xã Cúc Phương'),
('14407', '372', '37', N'Xã Phú Sơn'),
('14410', '372', '37', N'Xã Đức Long'),
('14413', '372', '37', N'Xã Lạc Vân'),
('14416', '372', '37', N'Xã Đồng Phong'),
('14419', '372', '37', N'Xã Yên Quang'),
('14425', '372', '37', N'Xã Thượng Hòa'),
('14428', '372', '37', N'Thị trấn Nho Quan'),
('14431', '372', '37', N'Xã Văn Phương'),
('14434', '372', '37', N'Xã Thanh Sơn'),
('14437', '372', '37', N'Xã Phúc Sơn'),
('14443', '372', '37', N'Xã Văn Phú'),
('14446', '372', '37', N'Xã Phú Lộc'),
('14449', '372', '37', N'Xã Kỳ Phú'),
('14452', '372', '37', N'Xã Quỳnh Lưu'),
('14458', '372', '37', N'Xã Phú Long'),
('14461', '372', '37', N'Xã Quảng Lạc'),
('14464', '373', '37', N'Thị trấn Thịnh Vượng'),
('14467', '373', '37', N'Xã Gia Hòa'),
('14470', '373', '37', N'Xã Gia Hưng'),
('14473', '373', '37', N'Xã Liên Sơn'),
('14476', '373', '37', N'Xã Gia Thanh'),
('14479', '373', '37', N'Xã Gia Vân'),
('14482', '373', '37', N'Xã Gia Phú'),
('14485', '373', '37', N'Xã Gia Xuân'),
('14488', '373', '37', N'Xã Gia Lập'),
('14494', '373', '37', N'Xã Gia Trấn'),
('14500', '373', '37', N'Xã Gia Phương'),
('14503', '373', '37', N'Xã Gia Tân'),
('14506', '373', '37', N'Xã Tiến Thắng'),
('14509', '373', '37', N'Xã Gia Trung'),
('14512', '373', '37', N'Xã Gia Minh'),
('14515', '373', '37', N'Xã Gia Lạc'),
('14521', '373', '37', N'Xã Gia Sinh'),
('14524', '373', '37', N'Xã Gia Phong'),
('14320', '374', '37', N'Phường Đông Thành'),
('14323', '374', '37', N'Phường Tân Thành'),
('14329', '374', '37', N'Phường Vân Giang'),
('14332', '374', '37', N'Phường Bích Đào'),
('14338', '374', '37', N'Phường Nam Bình'),
('14341', '374', '37', N'Phường Nam Thành'),
('14344', '374', '37', N'Phường Ninh Khánh'),
('14347', '374', '37', N'Xã Ninh Nhất'),
('14350', '374', '37', N'Xã Ninh Tiến'),
('14353', '374', '37', N'Phường Ninh Phúc'),
('14356', '374', '37', N'Phường Ninh Sơn'),
('14359', '374', '37', N'Phường Ninh Phong'),
('14527', '374', '37', N'Phường Ninh Mỹ'),
('14530', '374', '37', N'Phường Ninh Giang'),
('14533', '374', '37', N'Xã Trường Yên'),
('14536', '374', '37', N'Xã Ninh Khang'),
('14542', '374', '37', N'Xã Ninh Hòa'),
('14551', '374', '37', N'Xã Ninh Hải'),
('14554', '374', '37', N'Xã Ninh Vân'),
('14557', '374', '37', N'Xã Ninh An'),
('14560', '375', '37', N'Thị trấn Yên Ninh'),
('14563', '375', '37', N'Xã Khánh Thiện'),
('14566', '375', '37', N'Xã Khánh Phú'),
('14569', '375', '37', N'Xã Khánh Hòa'),
('14572', '375', '37', N'Xã Khánh Lợi'),
('14575', '375', '37', N'Xã Khánh An'),
('14578', '375', '37', N'Xã Khánh Cường'),
('14581', '375', '37', N'Xã Khánh Cư'),
('14587', '375', '37', N'Xã Khánh Hải'),
('14590', '375', '37', N'Xã Khánh Trung'),
('14593', '375', '37', N'Xã Khánh Mậu'),
('14596', '375', '37', N'Xã Khánh Vân'),
('14599', '375', '37', N'Xã Khánh Hội'),
('14602', '375', '37', N'Xã Khánh Công'),
('14608', '375', '37', N'Xã Khánh Thành'),
('14611', '375', '37', N'Xã Khánh Nhạc'),
('14614', '375', '37', N'Xã Khánh Thủy'),
('14617', '375', '37', N'Xã Khánh Hồng'),
('14620', '376', '37', N'Thị trấn Phát Diệm'),
('14623', '376', '37', N'Thị trấn Bình Minh'),
('14629', '376', '37', N'Xã Hồi Ninh'),
('14632', '376', '37', N'Xã Xuân Chính'),
('14635', '376', '37', N'Xã Kim Định'),
('14638', '376', '37', N'Xã Ân Hòa'),
('14641', '376', '37', N'Xã Hùng Tiến'),
('14647', '376', '37', N'Xã Quang Thiện'),
('14650', '376', '37', N'Xã Như Hòa'),
('14653', '376', '37', N'Xã Chất Bình'),
('14656', '376', '37', N'Xã Đồng Hướng'),
('14659', '376', '37', N'Xã Kim Chính'),
('14662', '376', '37', N'Xã Thượng Kiệm'),
('14668', '376', '37', N'Xã Tân Thành'),
('14671', '376', '37', N'Xã Yên Lộc'),
('14674', '376', '37', N'Xã Lai Thành'),
('14677', '376', '37', N'Xã Định Hóa'),
('14680', '376', '37', N'Xã Văn Hải'),
('14683', '376', '37', N'Xã Kim Tân'),
('14686', '376', '37', N'Xã Kim Mỹ'),
('14689', '376', '37', N'Xã Cồn Thoi'),
('14695', '376', '37', N'Xã Kim Trung'),
('14698', '376', '37', N'Xã Kim Đông'),
('14701', '377', '37', N'Thị trấn Yên Thịnh'),
('14704', '377', '37', N'Xã Khánh Thượng'),
('14707', '377', '37', N'Xã Khánh Dương'),
('14719', '377', '37', N'Xã Yên Phong'),
('14722', '377', '37', N'Xã Yên Hòa'),
('14725', '377', '37', N'Xã Yên Thắng'),
('14728', '377', '37', N'Xã Yên Từ'),
('14734', '377', '37', N'Xã Yên Thành'),
('14737', '377', '37', N'Xã Yên Nhân'),
('14740', '377', '37', N'Xã Yên Mỹ'),
('14743', '377', '37', N'Xã Yên Mạc'),
('14746', '377', '37', N'Xã Yên Đồng'),
('14749', '377', '37', N'Xã Yên Thái'),
('14752', '377', '37', N'Xã Yên Lâm'),
('14755', '380', '38', N'Phường Hàm Rồng'),
('14758', '380', '38', N'Phường Đông Thọ'),
('14761', '380', '38', N'Phường Nam Ngạn'),
('14764', '380', '38', N'Phường Trường Thi'),
('14767', '380', '38', N'Phường Điện Biên'),
('14770', '380', '38', N'Phường Phú Sơn'),
('14773', '380', '38', N'Phường Lam Sơn'),
('14776', '380', '38', N'Phường Ba Đình'),
('14779', '380', '38', N'Phường Ngọc Trạo'),
('14782', '380', '38', N'Phường Đông Vệ'),
('14785', '380', '38', N'Phường Đông Sơn'),
('14791', '380', '38', N'Phường Đông Cương'),
('14794', '380', '38', N'Phường Đông Hương'),
('14797', '380', '38', N'Phường Đông Hải'),
('14800', '380', '38', N'Phường Quảng Hưng'),
('14803', '380', '38', N'Phường Quảng Thắng'),
('14806', '380', '38', N'Phường Quảng Thành'),
('15850', '380', '38', N'Xã Thiệu Vân'),
('15856', '380', '38', N'Phường Thiệu Khánh'),
('15859', '380', '38', N'Phường Thiệu Dương'),
('15913', '380', '38', N'Phường Tào Xuyên'),
('15922', '380', '38', N'Phường Long Anh'),
('15925', '380', '38', N'Phường Hoằng Quang'),
('15970', '380', '38', N'Phường Hoằng Đại'),
('16378', '380', '38', N'Phường Rừng Thông'),
('16381', '380', '38', N'Xã Đông Hoàng'),
('16384', '380', '38', N'Xã Đông Ninh'),
('16387', '380', '38', N'Xã Đông Khê'),
('16390', '380', '38', N'Xã Đông Hòa'),
('16393', '380', '38', N'Xã Đông Yên'),
('16396', '380', '38', N'Phường Đông Lĩnh'),
('16399', '380', '38', N'Xã Đông Minh'),
('16402', '380', '38', N'Xã Đông Thanh'),
('16405', '380', '38', N'Xã Đông Tiến'),
('16408', '380', '38', N'Xã Đông Khê'),
('16411', '380', '38', N'Xã Đông Xuân'),
('16414', '380', '38', N'Phường Đông Thịnh'),
('16417', '380', '38', N'Xã Đông Văn'),
('16420', '380', '38', N'Xã Đông Phú'),
('16423', '380', '38', N'Xã Đông Nam'),
('16426', '380', '38', N'Xã Đông Quang'),
('16429', '380', '38', N'Xã Đông Vinh'),
('16432', '380', '38', N'Phường Đông Tân'),
('16435', '380', '38', N'Phường An Hưng'),
('16441', '380', '38', N'Phường Quảng Thịnh'),
('16459', '380', '38', N'Phường Quảng Đông'),
('16507', '380', '38', N'Phường Quảng Cát'),
('16522', '380', '38', N'Phường Quảng Phú'),
('16525', '380', '38', N'Phường Quảng Tâm'),
('14809', '381', '38', N'Phường Bắc Sơn'),
('14812', '381', '38', N'Phường Ba Đình'),
('14815', '381', '38', N'Phường Lam Sơn'),
('14818', '381', '38', N'Phường Ngọc Trạo'),
('14821', '381', '38', N'Phường Đông Sơn'),
('14823', '381', '38', N'Phường Phú Sơn'),
('14824', '381', '38', N'Xã Quang Trung'),
('14830', '382', '38', N'Phường Trung Sơn'),
('14833', '382', '38', N'Phường Bắc Sơn'),
('14836', '382', '38', N'Phường Trường Sơn'),
('14839', '382', '38', N'Phường Quảng Cư'),
('14842', '382', '38', N'Phường Quảng Tiến'),
('16513', '382', '38', N'Xã Quảng Minh'),
('16516', '382', '38', N'Xã Đại Hùng'),
('16528', '382', '38', N'Phường Quảng Thọ'),
('16531', '382', '38', N'Phường Quảng Châu'),
('16534', '382', '38', N'Phường Quảng Vinh'),
('14845', '384', '38', N'Thị trấn Mường Lát'),
('14848', '384', '38', N'Xã Tam Chung'),
('14854', '384', '38', N'Xã Mường Lý'),
('14857', '384', '38', N'Xã Trung Lý'),
('14860', '384', '38', N'Xã Quang Chiểu'),
('14863', '384', '38', N'Xã Pù Nhi'),
('14864', '384', '38', N'Xã Nhi Sơn'),
('14866', '384', '38', N'Xã Mường Chanh'),
('14869', '385', '38', N'Thị trấn Hồi Xuân'),
('14872', '385', '38', N'Xã Thành Sơn'),
('14875', '385', '38', N'Xã Trung Sơn'),
('14878', '385', '38', N'Xã Phú Thanh'),
('14881', '385', '38', N'Xã Trung Thành'),
('14884', '385', '38', N'Xã Phú Lệ'),
('14887', '385', '38', N'Xã Phú Sơn'),
('14890', '385', '38', N'Xã Phú Xuân'),
('14896', '385', '38', N'Xã Hiền Chung'),
('14899', '385', '38', N'Xã Hiền Kiệt'),
('14902', '385', '38', N'Xã Nam Tiến'),
('14908', '385', '38', N'Xã Thiên Phủ'),
('14911', '385', '38', N'Xã Phú Nghiêm'),
('14914', '385', '38', N'Xã Nam Xuân'),
('14917', '385', '38', N'Xã Nam Động'),
('14923', '386', '38', N'Thị trấn Cành Nàng'),
('14926', '386', '38', N'Xã Điền Thượng'),
('14929', '386', '38', N'Xã Điền Hạ'),
('14932', '386', '38', N'Xã Điền Quang'),
('14935', '386', '38', N'Xã Điền Trung'),
('14938', '386', '38', N'Xã Thành Sơn'),
('14941', '386', '38', N'Xã Lương Ngoại'),
('14944', '386', '38', N'Xã Ái Thượng'),
('14947', '386', '38', N'Xã Lương Nội'),
('14950', '386', '38', N'Xã Điền Lư'),
('14953', '386', '38', N'Xã Lương Trung'),
('14956', '386', '38', N'Xã Lũng Niêm'),
('14959', '386', '38', N'Xã Lũng Cao'),
('14962', '386', '38', N'Xã Hạ Trung'),
('14965', '386', '38', N'Xã Cổ Lũng'),
('14968', '386', '38', N'Xã Thành Lâm'),
('14971', '386', '38', N'Xã Ban Công'),
('14974', '386', '38', N'Xã Kỳ Tân'),
('14977', '386', '38', N'Xã Văn Nho'),
('14980', '386', '38', N'Xã Thiết Ống'),
('14986', '386', '38', N'Xã Thiết Kế'),
('14995', '387', '38', N'Xã Trung Xuân'),
('14998', '387', '38', N'Xã Trung Thượng'),
('14999', '387', '38', N'Xã Trung Tiến'),
('15001', '387', '38', N'Xã Trung Hạ'),
('15004', '387', '38', N'Xã Sơn Hà'),
('15007', '387', '38', N'Xã Tam Thanh'),
('15010', '387', '38', N'Xã Sơn Thủy'),
('15013', '387', '38', N'Xã Na Mèo'),
('15016', '387', '38', N'Thị trấn Sơn Lư'),
('15019', '387', '38', N'Xã Tam Lư'),
('15022', '387', '38', N'Xã Sơn Điện'),
('15025', '387', '38', N'Xã Mường Mìn'),
('15031', '388', '38', N'Xã Yên Khương'),
('15034', '388', '38', N'Xã Yên Thắng'),
('15037', '388', '38', N'Xã Trí Nang'),
('15040', '388', '38', N'Xã Giao An'),
('15043', '388', '38', N'Xã Giao Thiện'),
('15046', '388', '38', N'Xã Tân Phúc'),
('15049', '388', '38', N'Xã Tam Văn'),
('15052', '388', '38', N'Xã Lâm Phú'),
('15055', '388', '38', N'Thị trấn Lang Chánh'),
('15058', '388', '38', N'Xã Đồng Lương'),
('15061', '389', '38', N'Thị trấn Ngọc Lặc'),
('15064', '389', '38', N'Xã Lam Sơn'),
('15067', '389', '38', N'Xã Mỹ Tân'),
('15070', '389', '38', N'Xã Thúy Sơn'),
('15073', '389', '38', N'Xã Thạch Lập'),
('15076', '389', '38', N'Xã Vân Âm'),
('15079', '389', '38', N'Xã Cao Ngọc'),
('15085', '389', '38', N'Xã Quang Trung'),
('15088', '389', '38', N'Xã Đồng Thịnh'),
('15091', '389', '38', N'Xã Ngọc Liên'),
('15094', '389', '38', N'Xã Ngọc Sơn'),
('15097', '389', '38', N'Xã Lộc Thịnh'),
('15100', '389', '38', N'Xã Cao Thịnh'),
('15103', '389', '38', N'Xã Ngọc Trung'),
('15106', '389', '38', N'Xã Phùng Giáo'),
('15109', '389', '38', N'Xã Phùng Minh'),
('15112', '389', '38', N'Xã Phúc Thịnh'),
('15115', '389', '38', N'Xã Nguyệt Ấn'),
('15118', '389', '38', N'Xã Kiên Thọ'),
('15121', '389', '38', N'Xã Minh Tiến'),
('15124', '389', '38', N'Xã Minh Sơn'),
('15127', '390', '38', N'Thị trấn Phong Sơn'),
('15133', '390', '38', N'Xã Cẩm Thành'),
('15136', '390', '38', N'Xã Cẩm Quý'),
('15139', '390', '38', N'Xã Cẩm Lương'),
('15142', '390', '38', N'Xã Cẩm Thạch'),
('15145', '390', '38', N'Xã Cẩm Liên'),
('15148', '390', '38', N'Xã Cẩm Giang'),
('15151', '390', '38', N'Xã Cẩm Bình'),
('15154', '390', '38', N'Xã Cẩm Tú'),
('15160', '390', '38', N'Xã Cẩm Châu'),
('15163', '390', '38', N'Xã Cẩm Tâm'),
('15169', '390', '38', N'Xã Cẩm Ngọc'),
('15172', '390', '38', N'Xã Cẩm Long'),
('15175', '390', '38', N'Xã Cẩm Yên'),
('15178', '390', '38', N'Xã Cẩm Tân'),
('15181', '390', '38', N'Xã Cẩm Phú'),
('15184', '390', '38', N'Xã Cẩm Vân'),
('15187', '391', '38', N'Thị trấn Kim Tân')
) AS src ([Code], [DistrictCode], [ProvinceCode], [Name])
INNER JOIN [dbo].[VnDistrict] d ON d.[Code] = src.[DistrictCode]
INNER JOIN [dbo].[VnProvince] p ON p.[Id] = d.[ProvinceId] AND p.[Code] = src.[ProvinceCode]
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[VnWard] w WHERE w.[Code] = src.[Code])
  AND NOT EXISTS (SELECT 1 FROM [dbo].[VnWard] w WHERE w.[DistrictId] = d.[Id] AND w.[Name] = src.[Name]);
GO

-- Thêm mới: Chèn Phường/Xã còn thiếu vào đúng Quận/Huyện và Tỉnh/Thành phố, không ghi đè dữ liệu cũ.
INSERT INTO [dbo].[VnWard] ([DistrictId], [Code], [Name])
SELECT d.[Id], src.[Code], src.[Name]
FROM (VALUES
('15190', '391', '38', N'Thị trấn Vân Du'),
('15196', '391', '38', N'Xã Thạch Lâm'),
('15199', '391', '38', N'Xã Thạch Quảng'),
('15202', '391', '38', N'Xã Thạch Tượng'),
('15205', '391', '38', N'Xã Thạch Cẩm'),
('15208', '391', '38', N'Xã Thạch Sơn'),
('15211', '391', '38', N'Xã Thạch Bình'),
('15214', '391', '38', N'Xã Thạch Định'),
('15220', '391', '38', N'Xã Thạch Long'),
('15223', '391', '38', N'Xã Thành Mỹ'),
('15226', '391', '38', N'Xã Thành Yên'),
('15229', '391', '38', N'Xã Thành Vinh'),
('15232', '391', '38', N'Xã Thành Minh'),
('15235', '391', '38', N'Xã Thành Công'),
('15238', '391', '38', N'Xã Thành Tân'),
('15241', '391', '38', N'Xã Thành Trực'),
('15247', '391', '38', N'Xã Thành Tâm'),
('15250', '391', '38', N'Xã Thành An'),
('15253', '391', '38', N'Xã Thành Thọ'),
('15256', '391', '38', N'Xã Thành Tiến'),
('15259', '391', '38', N'Xã Thành Long'),
('15265', '391', '38', N'Xã Thành Hưng'),
('15268', '391', '38', N'Xã Ngọc Trạo'),
('15271', '392', '38', N'Thị trấn Hà Trung'),
('15274', '392', '38', N'Thị trấn Hà Long'),
('15277', '392', '38', N'Xã Hà Vinh'),
('15280', '392', '38', N'Xã Hà Bắc'),
('15283', '392', '38', N'Xã Hoạt Giang'),
('15286', '392', '38', N'Xã Yên Dương'),
('15292', '392', '38', N'Xã Hà Giang'),
('15298', '392', '38', N'Xã Lĩnh Toại'),
('15304', '392', '38', N'Xã Hà Ngọc'),
('15307', '392', '38', N'Xã Yến Sơn'),
('15313', '392', '38', N'Xã Hà Sơn'),
('15316', '392', '38', N'Thị trấn Hà Lĩnh'),
('15319', '392', '38', N'Xã Hà Đông'),
('15322', '392', '38', N'Xã Hà Tân'),
('15325', '392', '38', N'Xã Hà Tiến'),
('15328', '392', '38', N'Xã Hà Bình'),
('15331', '392', '38', N'Xã Thái Lai'),
('15334', '392', '38', N'Xã Hà Châu'),
('15343', '392', '38', N'Xã Hà Hải'),
('15349', '393', '38', N'Thị trấn Vĩnh Lộc'),
('15352', '393', '38', N'Xã Vĩnh Quang'),
('15355', '393', '38', N'Xã Vĩnh Yên'),
('15358', '393', '38', N'Xã Vĩnh Tiến'),
('15361', '393', '38', N'Xã Vĩnh Long'),
('15364', '393', '38', N'Xã Vĩnh Phúc'),
('15367', '393', '38', N'Xã Vĩnh Hưng'),
('15376', '393', '38', N'Xã Vĩnh Hòa'),
('15379', '393', '38', N'Xã Vĩnh Hùng'),
('15382', '393', '38', N'Xã Minh Tân'),
('15385', '393', '38', N'Xã Ninh Khang'),
('15388', '393', '38', N'Xã Vĩnh Thịnh'),
('15391', '393', '38', N'Xã Vĩnh An'),
('15397', '394', '38', N'Thị trấn Thống Nhất'),
('15403', '394', '38', N'Thị trấn Yên Lâm'),
('15406', '394', '38', N'Xã Yên Tâm'),
('15409', '394', '38', N'Xã Yên Phú'),
('15412', '394', '38', N'Thị trấn Quý Lộc'),
('15415', '394', '38', N'Xã Yên Thọ'),
('15418', '394', '38', N'Xã Yên Trung'),
('15421', '394', '38', N'Xã Yên Trường'),
('15427', '394', '38', N'Xã Yên Phong'),
('15430', '394', '38', N'Xã Yên Thái'),
('15433', '394', '38', N'Xã Yên Hùng'),
('15436', '394', '38', N'Xã Yên Thịnh'),
('15442', '394', '38', N'Xã Yên Ninh'),
('15445', '394', '38', N'Xã Định Tăng'),
('15448', '394', '38', N'Xã Định Hòa'),
('15451', '394', '38', N'Xã Định Thành'),
('15454', '394', '38', N'Xã Định Công'),
('15457', '394', '38', N'Xã Định Tân'),
('15460', '394', '38', N'Xã Định Tiến'),
('15463', '394', '38', N'Xã Định Long'),
('15466', '394', '38', N'Xã Định Liên'),
('15469', '394', '38', N'Thị trấn Quán Lào'),
('15472', '394', '38', N'Xã Định Hưng'),
('15475', '394', '38', N'Xã Định Hải'),
('15478', '394', '38', N'Xã Định Bình'),
('15493', '395', '38', N'Xã Xuân Hồng'),
('15499', '395', '38', N'Thị trấn Thọ Xuân'),
('15502', '395', '38', N'Xã Bắc Lương'),
('15505', '395', '38', N'Xã Nam Giang'),
('15508', '395', '38', N'Xã Xuân Phong'),
('15511', '395', '38', N'Xã Thọ Lộc'),
('15514', '395', '38', N'Xã Xuân Trường'),
('15517', '395', '38', N'Xã Xuân Hòa'),
('15520', '395', '38', N'Xã Thọ Hải'),
('15523', '395', '38', N'Xã Tây Hồ'),
('15526', '395', '38', N'Xã Xuân Giang'),
('15532', '395', '38', N'Xã Xuân Sinh'),
('15535', '395', '38', N'Xã Xuân Hưng'),
('15538', '395', '38', N'Xã Thọ Diên'),
('15541', '395', '38', N'Xã Thọ Lâm'),
('15544', '395', '38', N'Xã Thọ Xương'),
('15547', '395', '38', N'Xã Xuân Bái'),
('15550', '395', '38', N'Xã Xuân Phú'),
('15553', '395', '38', N'Thị trấn Sao Vàng'),
('15556', '395', '38', N'Thị trấn Lam Sơn'),
('15559', '395', '38', N'Xã Xuân Thiên'),
('15565', '395', '38', N'Xã Thuận Minh'),
('15568', '395', '38', N'Xã Thọ Lập'),
('15571', '395', '38', N'Xã Quảng Phú'),
('15574', '395', '38', N'Xã Xuân Tín'),
('15577', '395', '38', N'Xã Phú Xuân'),
('15583', '395', '38', N'Xã Xuân Lai'),
('15586', '395', '38', N'Xã Xuân Lập'),
('15592', '395', '38', N'Xã Xuân Minh'),
('15598', '395', '38', N'Xã Trường Xuân'),
('15607', '396', '38', N'Xã Bát Mọt'),
('15610', '396', '38', N'Xã Yên Nhân'),
('15619', '396', '38', N'Xã Xuân Lẹ'),
('15622', '396', '38', N'Xã Vạn Xuân'),
('15628', '396', '38', N'Xã Lương Sơn'),
('15631', '396', '38', N'Xã Xuân Cao'),
('15634', '396', '38', N'Xã Luận Thành'),
('15637', '396', '38', N'Xã Luận Khê'),
('15640', '396', '38', N'Xã Xuân Thắng'),
('15643', '396', '38', N'Xã Xuân Lộc'),
('15646', '396', '38', N'Thị trấn Thường Xuân'),
('15649', '396', '38', N'Xã Xuân Dương'),
('15652', '396', '38', N'Xã Thọ Thanh'),
('15655', '396', '38', N'Xã Ngọc Phụng'),
('15658', '396', '38', N'Xã Xuân Chinh'),
('15661', '396', '38', N'Xã Tân Thành'),
('15664', '397', '38', N'Thị trấn Triệu Sơn'),
('15667', '397', '38', N'Xã Thọ Sơn'),
('15670', '397', '38', N'Xã Thọ Bình'),
('15673', '397', '38', N'Xã Thọ Tiến'),
('15676', '397', '38', N'Xã Hợp Lý'),
('15679', '397', '38', N'Xã Hợp Tiến'),
('15682', '397', '38', N'Xã Hợp Thành'),
('15685', '397', '38', N'Xã Triệu Thành'),
('15688', '397', '38', N'Xã Hợp Thắng'),
('15691', '397', '38', N'Xã Minh Sơn'),
('15700', '397', '38', N'Xã Dân Lực'),
('15703', '397', '38', N'Xã Dân Lý'),
('15706', '397', '38', N'Xã Dân Quyền'),
('15709', '397', '38', N'Xã An Nông'),
('15712', '397', '38', N'Xã Văn Sơn'),
('15715', '397', '38', N'Xã Thái Hòa'),
('15718', '397', '38', N'Thị trấn Nưa'),
('15721', '397', '38', N'Xã Đồng Lợi'),
('15724', '397', '38', N'Xã Đồng Tiến'),
('15727', '397', '38', N'Xã Đồng Thắng'),
('15730', '397', '38', N'Xã Tiến Nông'),
('15733', '397', '38', N'Xã Khuyến Nông'),
('15736', '397', '38', N'Xã Xuân Lộc'),
('15742', '397', '38', N'Xã Thọ Dân'),
('15745', '397', '38', N'Xã Xuân Thọ'),
('15748', '397', '38', N'Xã Thọ Tân'),
('15751', '397', '38', N'Xã Thọ Ngọc'),
('15754', '397', '38', N'Xã Thọ Cường'),
('15760', '397', '38', N'Xã Thọ Phú'),
('15763', '397', '38', N'Xã Thọ Thế'),
('15766', '397', '38', N'Xã Nông Trường'),
('15769', '397', '38', N'Xã Bình Sơn'),
('15772', '398', '38', N'Thị trấn Thiệu Hóa'),
('15775', '398', '38', N'Xã Thiệu Ngọc'),
('15778', '398', '38', N'Xã Thiệu Vũ'),
('15781', '398', '38', N'Xã Thiệu Phúc'),
('15784', '398', '38', N'Xã Thiệu Tiến'),
('15787', '398', '38', N'Xã Thiệu Công'),
('15793', '398', '38', N'Xã Thiệu Long'),
('15796', '398', '38', N'Xã Thiệu Giang'),
('15799', '398', '38', N'Xã Thiệu Duy'),
('15802', '398', '38', N'Xã Thiệu Nguyên'),
('15805', '398', '38', N'Xã Thiệu Hợp'),
('15808', '398', '38', N'Xã Thiệu Thịnh'),
('15811', '398', '38', N'Xã Thiệu Quang'),
('15814', '398', '38', N'Xã Thiệu Thành'),
('15817', '398', '38', N'Xã Thiệu Toán'),
('15820', '398', '38', N'Xã Thiệu Chính'),
('15823', '398', '38', N'Xã Thiệu Hòa'),
('15829', '398', '38', N'Thị trấn Hậu Hiền'),
('15832', '398', '38', N'Xã Thiệu Viên'),
('15835', '398', '38', N'Xã Thiệu Lý'),
('15838', '398', '38', N'Xã Thiệu Vận'),
('15841', '398', '38', N'Xã Thiệu Trung'),
('15847', '398', '38', N'Xã Tân Châu'),
('15853', '398', '38', N'Xã Thiệu Giao'),
('15865', '399', '38', N'Thị trấn Bút Sơn'),
('15877', '399', '38', N'Xã Hoằng Xuân'),
('15880', '399', '38', N'Xã Hoằng Giang'),
('15883', '399', '38', N'Xã Hoằng Phú'),
('15886', '399', '38', N'Xã Hoằng Quỳ'),
('15889', '399', '38', N'Xã Hoằng Kim'),
('15892', '399', '38', N'Xã Hoằng Trung'),
('15895', '399', '38', N'Xã Hoằng Trinh'),
('15901', '399', '38', N'Xã Hoằng Sơn'),
('15907', '399', '38', N'Xã Hoằng Cát'),
('15910', '399', '38', N'Xã Hoằng Xuyên'),
('15916', '399', '38', N'Xã Hoằng Quý'),
('15919', '399', '38', N'Xã Hoằng Hợp'),
('15928', '399', '38', N'Xã Hoằng Đức'),
('15937', '399', '38', N'Xã Hoằng Hà'),
('15940', '399', '38', N'Xã Hoằng Đạt'),
('15946', '399', '38', N'Xã Hoằng Đạo'),
('15949', '399', '38', N'Xã Hoằng Thắng'),
('15952', '399', '38', N'Xã Hoằng Đồng'),
('15955', '399', '38', N'Xã Hoằng Thái'),
('15958', '399', '38', N'Xã Hoằng Thịnh'),
('15961', '399', '38', N'Xã Hoằng Thành'),
('15964', '399', '38', N'Xã Hoằng Lộc'),
('15967', '399', '38', N'Xã Hoằng Trạch'),
('15973', '399', '38', N'Xã Hoằng Phong'),
('15976', '399', '38', N'Xã Hoằng Lưu'),
('15979', '399', '38', N'Xã Hoằng Châu'),
('15982', '399', '38', N'Xã Hoằng Tân'),
('15985', '399', '38', N'Xã Hoằng Yến'),
('15988', '399', '38', N'Xã Hoằng Tiến'),
('15991', '399', '38', N'Xã Hoằng Hải'),
('15994', '399', '38', N'Xã Hoằng Ngọc'),
('15997', '399', '38', N'Xã Hoằng Đông'),
('16000', '399', '38', N'Xã Hoằng Thanh'),
('16003', '399', '38', N'Xã Hoằng Phụ'),
('16006', '399', '38', N'Xã Hoằng Trường'),
('16012', '400', '38', N'Thị trấn Hậu Lộc'),
('16015', '400', '38', N'Xã Đồng Lộc'),
('16018', '400', '38', N'Xã Đại Lộc'),
('16021', '400', '38', N'Xã Triệu Lộc'),
('16027', '400', '38', N'Xã Tiến Lộc'),
('16030', '400', '38', N'Xã Lộc Sơn'),
('16033', '400', '38', N'Xã Cầu Lộc'),
('16036', '400', '38', N'Xã Thành Lộc'),
('16042', '400', '38', N'Xã Tuy Lộc'),
('16045', '400', '38', N'Xã Mỹ Lộc'),
('16048', '400', '38', N'Xã Thuần Lộc'),
('16057', '400', '38', N'Xã Xuân Lộc'),
('16063', '400', '38', N'Xã Hoa Lộc'),
('16066', '400', '38', N'Xã Liên Lộc'),
('16069', '400', '38', N'Xã Quang Lộc'),
('16072', '400', '38', N'Xã Phú Lộc'),
('16075', '400', '38', N'Xã Hòa Lộc'),
('16078', '400', '38', N'Xã Minh Lộc'),
('16081', '400', '38', N'Xã Hưng Lộc'),
('16084', '400', '38', N'Xã Hải Lộc'),
('16087', '400', '38', N'Xã Đa Lộc'),
('16090', '400', '38', N'Xã Ngư Lộc'),
('16093', '401', '38', N'Thị trấn Nga Sơn'),
('16096', '401', '38', N'Xã Ba Đình'),
('16099', '401', '38', N'Xã Nga Vịnh'),
('16102', '401', '38', N'Xã Nga Văn'),
('16105', '401', '38', N'Xã Nga Thiện'),
('16108', '401', '38', N'Xã Nga Tiến'),
('16114', '401', '38', N'Xã Nga Phượng'),
('16120', '401', '38', N'Xã Nga Hiệp'),
('16123', '401', '38', N'Xã Nga Thanh'),
('16132', '401', '38', N'Xã Nga Yên'),
('16135', '401', '38', N'Xã Nga Giáp'),
('16138', '401', '38', N'Xã Nga Hải'),
('16141', '401', '38', N'Xã Nga Thành'),
('16144', '401', '38', N'Xã Nga An'),
('16147', '401', '38', N'Xã Nga Phú'),
('16150', '401', '38', N'Xã Nga Điền'),
('16153', '401', '38', N'Xã Nga Tân'),
('16156', '401', '38', N'Xã Nga Thủy'),
('16159', '401', '38', N'Xã Nga Liên'),
('16162', '401', '38', N'Xã Nga Thái'),
('16165', '401', '38', N'Xã Nga Thạch'),
('16168', '401', '38', N'Xã Nga Thắng'),
('16171', '401', '38', N'Xã Nga Trường'),
('16174', '402', '38', N'Thị trấn Yên Cát'),
('16177', '402', '38', N'Xã Bãi Trành'),
('16180', '402', '38', N'Xã Xuân Hòa'),
('16183', '402', '38', N'Xã Xuân Bình'),
('16186', '402', '38', N'Xã Hóa Quỳ'),
('16195', '402', '38', N'Xã Cát Vân'),
('16198', '402', '38', N'Xã Cát Tân'),
('16201', '402', '38', N'Xã Tân Bình'),
('16204', '402', '38', N'Xã Bình Lương'),
('16207', '402', '38', N'Xã Thanh Quân'),
('16210', '402', '38', N'Xã Thanh Xuân'),
('16213', '402', '38', N'Xã Thanh Hòa'),
('16216', '402', '38', N'Xã Thanh Phong'),
('16219', '402', '38', N'Xã Thanh Lâm'),
('16222', '402', '38', N'Xã Thanh Sơn'),
('16225', '402', '38', N'Xã Thượng Ninh'),
('16228', '403', '38', N'Thị trấn Bến Sung'),
('16231', '403', '38', N'Xã Cán Khê'),
('16234', '403', '38', N'Xã Xuân Du'),
('16240', '403', '38', N'Xã Phượng Nghi'),
('16243', '403', '38', N'Xã Mậu Lâm'),
('16246', '403', '38', N'Xã Xuân Khang'),
('16249', '403', '38', N'Xã Phú Nhuận'),
('16252', '403', '38', N'Xã Hải Long'),
('16258', '403', '38', N'Xã Xuân Thái'),
('16261', '403', '38', N'Xã Xuân Phúc'),
('16264', '403', '38', N'Xã Yên Thọ'),
('16267', '403', '38', N'Xã Yên Lạc'),
('16273', '403', '38', N'Xã Thanh Tân'),
('16276', '403', '38', N'Xã Thanh Kỳ'),
('16279', '404', '38', N'Thị trấn Nông Cống'),
('16282', '404', '38', N'Xã Tân Phúc'),
('16285', '404', '38', N'Xã Tân Thọ'),
('16288', '404', '38', N'Xã Hoàng Sơn'),
('16291', '404', '38', N'Xã Tân Khang'),
('16294', '404', '38', N'Xã Hoàng Giang'),
('16297', '404', '38', N'Xã Trung Chính'),
('16303', '404', '38', N'Xã Trung Thành'),
('16309', '404', '38', N'Xã Tế Thắng'),
('16315', '404', '38', N'Xã Tế Lợi'),
('16318', '404', '38', N'Xã Tế Nông'),
('16321', '404', '38', N'Xã Minh Nghĩa'),
('16324', '404', '38', N'Xã Minh Khôi'),
('16327', '404', '38', N'Xã Vạn Hòa'),
('16330', '404', '38', N'Xã Trường Trung'),
('16333', '404', '38', N'Xã Vạn Thắng'),
('16336', '404', '38', N'Xã Trường Giang'),
('16339', '404', '38', N'Xã Vạn Thiện'),
('16342', '404', '38', N'Xã Thăng Long'),
('16345', '404', '38', N'Xã Trường Minh'),
('16348', '404', '38', N'Xã Trường Sơn'),
('16351', '404', '38', N'Xã Thăng Bình'),
('16354', '404', '38', N'Xã Công Liêm'),
('16357', '404', '38', N'Xã Tượng Văn'),
('16360', '404', '38', N'Xã Thăng Thọ'),
('16363', '404', '38', N'Xã Tượng Lĩnh'),
('16366', '404', '38', N'Xã Tượng Sơn'),
('16369', '404', '38', N'Xã Công Chính'),
('16375', '404', '38', N'Xã Yên Mỹ'),
('16438', '406', '38', N'Thị trấn Tân Phong'),
('16447', '406', '38', N'Xã Quảng Trạch'),
('16453', '406', '38', N'Xã Quảng Đức'),
('16456', '406', '38', N'Xã Quảng Định'),
('16462', '406', '38', N'Xã Quảng Nhân'),
('16465', '406', '38', N'Xã Quảng Ninh'),
('16468', '406', '38', N'Xã Quảng Bình'),
('16471', '406', '38', N'Xã Quảng Hợp'),
('16474', '406', '38', N'Xã Quảng Văn'),
('16477', '406', '38', N'Xã Quảng Long'),
('16480', '406', '38', N'Xã Quảng Yên'),
('16483', '406', '38', N'Xã Quảng Hòa'),
('16489', '406', '38', N'Xã Quảng Khê'),
('16492', '406', '38', N'Xã Quảng Trung'),
('16495', '406', '38', N'Xã Quảng Chính'),
('16498', '406', '38', N'Xã Quảng Ngọc'),
('16501', '406', '38', N'Xã Quảng Trường'),
('16510', '406', '38', N'Xã Quảng Phúc'),
('16519', '406', '38', N'Xã Quảng Giao'),
('16540', '406', '38', N'Xã Quảng Hải'),
('16543', '406', '38', N'Xã Quảng Lưu'),
('16546', '406', '38', N'Xã Quảng Lộc'),
('16549', '406', '38', N'Xã Tiên Trang'),
('16552', '406', '38', N'Xã Quảng Nham'),
('16555', '406', '38', N'Xã Quảng Thạch'),
('16558', '406', '38', N'Xã Quảng Thái'),
('16561', '407', '38', N'Phường Hải Hòa'),
('16564', '407', '38', N'Phường Hải Châu'),
('16567', '407', '38', N'Xã Thanh Thủy'),
('16570', '407', '38', N'Xã Thanh Sơn'),
('16576', '407', '38', N'Phường Hải Ninh'),
('16579', '407', '38', N'Xã Anh Sơn'),
('16582', '407', '38', N'Xã Ngọc Lĩnh'),
('16585', '407', '38', N'Phường Hải An'),
('16591', '407', '38', N'Xã Các Sơn'),
('16594', '407', '38', N'Phường Tân Dân'),
('16597', '407', '38', N'Phường Hải Lĩnh'),
('16600', '407', '38', N'Xã Định Hải'),
('16603', '407', '38', N'Xã Phú Sơn'),
('16606', '407', '38', N'Phường Ninh Hải'),
('16609', '407', '38', N'Phường Nguyên Bình'),
('16612', '407', '38', N'Xã Hải Nhân'),
('16618', '407', '38', N'Phường Bình Minh'),
('16621', '407', '38', N'Phường Hải Thanh'),
('16624', '407', '38', N'Xã Phú Lâm'),
('16627', '407', '38', N'Phường Xuân Lâm'),
('16630', '407', '38', N'Phường Trúc Lâm'),
('16633', '407', '38', N'Phường Hải Bình'),
('16636', '407', '38', N'Xã Tân Trường'),
('16639', '407', '38', N'Xã Tùng Lâm'),
('16642', '407', '38', N'Phường Tĩnh Hải'),
('16645', '407', '38', N'Phường Mai Lâm'),
('16648', '407', '38', N'Xã Trường Lâm'),
('16654', '407', '38', N'Phường Hải Thượng'),
('16657', '407', '38', N'Xã Nghi Sơn'),
('16660', '407', '38', N'Xã Hải Hà'),
('16663', '412', '40', N'Phường Đông Vĩnh'),
('16666', '412', '40', N'Phường Hà Huy Tập'),
('16669', '412', '40', N'Phường Lê Lợi'),
('16670', '412', '40', N'Phường Quán Bàu'),
('16672', '412', '40', N'Phường Hưng Bình'),
('16673', '412', '40', N'Phường Hưng Phúc'),
('16675', '412', '40', N'Phường Hưng Dũng'),
('16678', '412', '40', N'Phường Cửa Nam'),
('16681', '412', '40', N'Phường Quang Trung'),
('16690', '412', '40', N'Phường Trường Thi'),
('16693', '412', '40', N'Phường Bến Thủy'),
('16699', '412', '40', N'Phường Trung Đô'),
('16702', '412', '40', N'Phường Nghi Phú'),
('16705', '412', '40', N'Phường Hưng Đông'),
('16708', '412', '40', N'Phường Hưng Lộc'),
('16711', '412', '40', N'Xã Hưng Hòa'),
('16714', '412', '40', N'Phường Vinh Tân'),
('16717', '412', '40', N'Phường Nghi Thuỷ'),
('16720', '412', '40', N'Phường Nghi Tân'),
('16723', '412', '40', N'Phường Thu Thuỷ'),
('16726', '412', '40', N'Phường Nghi Hòa'),
('16729', '412', '40', N'Phường Nghi Hải'),
('16732', '412', '40', N'Phường Nghi Hương'),
('16735', '412', '40', N'Phường Nghi Thu'),
('17902', '412', '40', N'Xã Nghi Phong'),
('17905', '412', '40', N'Xã Nghi Xuân'),
('17908', '412', '40', N'Xã Nghi Liên'),
('17914', '412', '40', N'Xã Nghi Ân'),
('17917', '412', '40', N'Xã Phúc Thọ'),
('17920', '412', '40', N'Xã Nghi Kim'),
('17923', '412', '40', N'Phường Nghi Đức'),
('17926', '412', '40', N'Xã Nghi Thái'),
('18013', '412', '40', N'Xã Hưng Chính'),
('16939', '414', '40', N'Phường Hoà Hiếu'),
('16993', '414', '40', N'Phường Quang Phong'),
('16994', '414', '40', N'Phường Quang Tiến'),
('17003', '414', '40', N'Phường Long Sơn'),
('17005', '414', '40', N'Xã Nghĩa Tiến'),
('17008', '414', '40', N'Xã Nghĩa Mỹ'),
('17011', '414', '40', N'Xã Tây Hiếu'),
('17014', '414', '40', N'Xã Nghĩa Thuận'),
('17017', '414', '40', N'Xã Đông Hiếu'),
('16738', '415', '40', N'Thị trấn Kim Sơn'),
('16741', '415', '40', N'Xã Thông Thụ'),
('16744', '415', '40', N'Xã Đồng Văn'),
('16747', '415', '40', N'Xã Hạnh Dịch'),
('16750', '415', '40', N'Xã Tiền Phong'),
('16753', '415', '40', N'Xã Nậm Giải'),
('16756', '415', '40', N'Xã Tri Lễ'),
('16759', '415', '40', N'Xã Châu Kim'),
('16763', '415', '40', N'Xã Mường Nọc'),
('16765', '415', '40', N'Xã Châu Thôn'),
('16768', '415', '40', N'Xã Nậm Nhoóng'),
('16771', '415', '40', N'Xã Quang Phong'),
('16774', '415', '40', N'Xã Căm Muộn'),
('16777', '416', '40', N'Thị trấn Tân Lạc'),
('16780', '416', '40', N'Xã Châu Bính'),
('16783', '416', '40', N'Xã Châu Thuận'),
('16786', '416', '40', N'Xã Châu Hội'),
('16789', '416', '40', N'Xã Châu Nga'),
('16792', '416', '40', N'Xã Châu Tiến'),
('16795', '416', '40', N'Xã Châu Hạnh'),
('16798', '416', '40', N'Xã Châu Thắng'),
('16801', '416', '40', N'Xã Châu Phong'),
('16804', '416', '40', N'Xã Châu Bình'),
('16807', '416', '40', N'Xã Châu Hoàn'),
('16810', '416', '40', N'Xã Diên Lãm'),
('16813', '417', '40', N'Thị trấn Mường Xén'),
('16816', '417', '40', N'Xã Mỹ Lý'),
('16819', '417', '40', N'Xã Bắc Lý'),
('16822', '417', '40', N'Xã Keng Đu'),
('16825', '417', '40', N'Xã Đoọc Mạy'),
('16828', '417', '40', N'Xã Huồi Tụ'),
('16831', '417', '40', N'Xã Mường Lống'),
('16834', '417', '40', N'Xã Na Loi'),
('16837', '417', '40', N'Xã Nậm Cắn'),
('16840', '417', '40', N'Xã Bảo Nam'),
('16843', '417', '40', N'Xã Phà Đánh'),
('16846', '417', '40', N'Xã Bảo Thắng'),
('16849', '417', '40', N'Xã Hữu Lập'),
('16852', '417', '40', N'Xã Tà Cạ'),
('16855', '417', '40', N'Xã Chiêu Lưu'),
('16858', '417', '40', N'Xã Mường Típ'),
('16861', '417', '40', N'Xã Hữu Kiệm'),
('16864', '417', '40', N'Xã Tây Sơn'),
('16867', '417', '40', N'Xã Mường Ải'),
('16870', '417', '40', N'Xã Na Ngoi'),
('16873', '417', '40', N'Xã Nậm Càn'),
('16876', '418', '40', N'Thị trấn Thạch Giám'),
('16879', '418', '40', N'Xã Mai Sơn'),
('16882', '418', '40', N'Xã Nhôn Mai'),
('16885', '418', '40', N'Xã Hữu Khuông'),
('16900', '418', '40', N'Xã Yên Tĩnh'),
('16903', '418', '40', N'Xã Nga My'),
('16904', '418', '40', N'Xã Xiêng My'),
('16906', '418', '40', N'Xã Lưỡng Minh'),
('16909', '418', '40', N'Xã Yên Hòa'),
('16912', '418', '40', N'Xã Yên Na'),
('16915', '418', '40', N'Xã Lưu Kiền'),
('16921', '418', '40', N'Xã Xá Lượng'),
('16924', '418', '40', N'Xã Tam Thái'),
('16927', '418', '40', N'Xã Tam Đình'),
('16930', '418', '40', N'Xã Yên Thắng'),
('16933', '418', '40', N'Xã Tam Quang'),
('16936', '418', '40', N'Xã Tam Hợp'),
('16941', '419', '40', N'Thị trấn Nghĩa Đàn'),
('16942', '419', '40', N'Xã Nghĩa Mai'),
('16945', '419', '40', N'Xã Nghĩa Yên'),
('16948', '419', '40', N'Xã Nghĩa Lạc'),
('16951', '419', '40', N'Xã Nghĩa Lâm'),
('16954', '419', '40', N'Xã Nghĩa Sơn'),
('16957', '419', '40', N'Xã Nghĩa Lợi'),
('16960', '419', '40', N'Xã Nghĩa Bình'),
('16966', '419', '40', N'Xã Nghĩa Minh'),
('16969', '419', '40', N'Xã Nghĩa Thọ'),
('16972', '419', '40', N'Xã Nghĩa Hưng'),
('16975', '419', '40', N'Xã Nghĩa Hồng'),
('16981', '419', '40', N'Xã Nghĩa Trung'),
('16984', '419', '40', N'Xã Nghĩa Hội'),
('16987', '419', '40', N'Xã Nghĩa Thành'),
('17020', '419', '40', N'Xã Nghĩa Đức'),
('17023', '419', '40', N'Xã Nghĩa An')
) AS src ([Code], [DistrictCode], [ProvinceCode], [Name])
INNER JOIN [dbo].[VnDistrict] d ON d.[Code] = src.[DistrictCode]
INNER JOIN [dbo].[VnProvince] p ON p.[Id] = d.[ProvinceId] AND p.[Code] = src.[ProvinceCode]
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[VnWard] w WHERE w.[Code] = src.[Code])
  AND NOT EXISTS (SELECT 1 FROM [dbo].[VnWard] w WHERE w.[DistrictId] = d.[Id] AND w.[Name] = src.[Name]);
GO

-- Thêm mới: Chèn Phường/Xã còn thiếu vào đúng Quận/Huyện và Tỉnh/Thành phố, không ghi đè dữ liệu cũ.
INSERT INTO [dbo].[VnWard] ([DistrictId], [Code], [Name])
SELECT d.[Id], src.[Code], src.[Name]
FROM (VALUES
('17026', '419', '40', N'Xã Nghĩa Long'),
('17029', '419', '40', N'Xã Nghĩa Lộc'),
('17032', '419', '40', N'Xã Nghĩa Khánh'),
('17035', '420', '40', N'Thị trấn Quỳ Hợp'),
('17038', '420', '40', N'Xã Yên Hợp'),
('17041', '420', '40', N'Xã Châu Tiến'),
('17044', '420', '40', N'Xã Châu Hồng'),
('17047', '420', '40', N'Xã Đồng Hợp'),
('17050', '420', '40', N'Xã Châu Thành'),
('17053', '420', '40', N'Xã Liên Hợp'),
('17056', '420', '40', N'Xã Châu Lộc'),
('17059', '420', '40', N'Xã Tam Hợp'),
('17062', '420', '40', N'Xã Châu Cường'),
('17065', '420', '40', N'Xã Châu Quang'),
('17068', '420', '40', N'Xã Thọ Hợp'),
('17071', '420', '40', N'Xã Minh Hợp'),
('17074', '420', '40', N'Xã Nghĩa Xuân'),
('17077', '420', '40', N'Xã Châu Thái'),
('17080', '420', '40', N'Xã Châu Đình'),
('17083', '420', '40', N'Xã Văn Lợi'),
('17086', '420', '40', N'Xã Nam Sơn'),
('17089', '420', '40', N'Xã Châu Lý'),
('17092', '420', '40', N'Xã Hạ Sơn'),
('17095', '420', '40', N'Xã Bắc Sơn'),
('17101', '421', '40', N'Xã Quỳnh Thắng'),
('17119', '421', '40', N'Xã Quỳnh Tân'),
('17122', '421', '40', N'Xã Quỳnh Châu'),
('17140', '421', '40', N'Xã Tân Sơn'),
('17143', '421', '40', N'Xã Quỳnh Văn'),
('17146', '421', '40', N'Xã Ngọc Sơn'),
('17149', '421', '40', N'Xã Quỳnh Tam'),
('17152', '421', '40', N'Xã Quỳnh Sơn'),
('17155', '421', '40', N'Xã Quỳnh Thạch'),
('17158', '421', '40', N'Xã Quỳnh Bảng'),
('17164', '421', '40', N'Xã Quỳnh Thanh'),
('17167', '421', '40', N'Xã Quỳnh Hậu'),
('17170', '421', '40', N'Xã Quỳnh Lâm'),
('17173', '421', '40', N'Xã Quỳnh Đôi'),
('17176', '421', '40', N'Xã Minh Lương'),
('17179', '421', '40', N'Thị trấn Cầu Giát'),
('17182', '421', '40', N'Xã Quỳnh Yên'),
('17185', '421', '40', N'Xã Bình Sơn'),
('17191', '421', '40', N'Xã Quỳnh Diễn'),
('17197', '421', '40', N'Xã Quỳnh Giang'),
('17206', '421', '40', N'Xã An Hòa'),
('17209', '421', '40', N'Xã Phú Nghĩa'),
('17212', '421', '40', N'Xã Văn Hải'),
('17218', '421', '40', N'Xã Thuận Long'),
('17224', '421', '40', N'Xã Tân Thắng'),
('17230', '422', '40', N'Xã Bình Chuẩn'),
('17233', '422', '40', N'Xã Lạng Khê'),
('17236', '422', '40', N'Xã Cam Lâm'),
('17239', '422', '40', N'Xã Thạch Ngàn'),
('17242', '422', '40', N'Xã Đôn Phục'),
('17245', '422', '40', N'Xã Mậu Đức'),
('17248', '422', '40', N'Xã Châu Khê'),
('17251', '422', '40', N'Xã Chi Khê'),
('17254', '422', '40', N'Thị trấn Trà Lân'),
('17257', '422', '40', N'Xã Yên Khê'),
('17260', '422', '40', N'Xã Lục Dạ'),
('17263', '422', '40', N'Xã Môn Sơn'),
('17266', '423', '40', N'Thị trấn Tân Kỳ'),
('17269', '423', '40', N'Xã Tân Hợp'),
('17272', '423', '40', N'Xã Tân Phú'),
('17275', '423', '40', N'Xã Tân Xuân'),
('17278', '423', '40', N'Xã Giai Xuân'),
('17281', '423', '40', N'Xã Bình Hợp'),
('17284', '423', '40', N'Xã Nghĩa Đồng'),
('17287', '423', '40', N'Xã Đồng Văn'),
('17290', '423', '40', N'Xã Nghĩa Thái'),
('17296', '423', '40', N'Xã Hoàn Long'),
('17299', '423', '40', N'Xã Nghĩa Phúc'),
('17302', '423', '40', N'Xã Tiên Kỳ'),
('17305', '423', '40', N'Xã Tân An'),
('17308', '423', '40', N'Xã Nghĩa Dũng'),
('17314', '423', '40', N'Xã Kỳ Sơn'),
('17317', '423', '40', N'Xã Hương Sơn'),
('17320', '423', '40', N'Xã Kỳ Tân'),
('17323', '423', '40', N'Xã Phú Sơn'),
('17325', '423', '40', N'Xã Tân Hương'),
('17326', '423', '40', N'Xã Nghĩa Hành'),
('17329', '424', '40', N'Thị trấn Kim Nhan'),
('17332', '424', '40', N'Xã Thọ Sơn'),
('17335', '424', '40', N'Xã Thành Sơn'),
('17338', '424', '40', N'Xã Bình Sơn'),
('17344', '424', '40', N'Xã Tam Đỉnh'),
('17347', '424', '40', N'Xã Hùng Sơn'),
('17350', '424', '40', N'Xã Cẩm Sơn'),
('17353', '424', '40', N'Xã Đức Sơn'),
('17356', '424', '40', N'Xã Tường Sơn'),
('17357', '424', '40', N'Xã Hoa Sơn'),
('17359', '424', '40', N'Xã Tào Sơn'),
('17362', '424', '40', N'Xã Vĩnh Sơn'),
('17365', '424', '40', N'Xã Lạng Sơn'),
('17368', '424', '40', N'Xã Hội Sơn'),
('17374', '424', '40', N'Xã Phúc Sơn'),
('17377', '424', '40', N'Xã Long Sơn'),
('17380', '424', '40', N'Xã Khai Sơn'),
('17383', '424', '40', N'Xã Lĩnh Sơn'),
('17386', '424', '40', N'Xã Cao Sơn'),
('17392', '425', '40', N'Xã Diễn Lâm'),
('17395', '425', '40', N'Xã Diễn Đoài'),
('17398', '425', '40', N'Xã Diễn Trường'),
('17401', '425', '40', N'Xã Diễn Yên'),
('17404', '425', '40', N'Xã Diễn Hoàng'),
('17410', '425', '40', N'Xã Diễn Mỹ'),
('17413', '425', '40', N'Xã Diễn Hồng'),
('17416', '425', '40', N'Xã Diễn Phong'),
('17419', '425', '40', N'Xã Hùng Hải'),
('17425', '425', '40', N'Xã Diễn Liên'),
('17428', '425', '40', N'Xã Diễn Vạn'),
('17431', '425', '40', N'Xã Diễn Kim'),
('17434', '425', '40', N'Xã Diễn Kỷ'),
('17437', '425', '40', N'Xã Xuân Tháp'),
('17440', '425', '40', N'Xã Diễn Thái'),
('17443', '425', '40', N'Xã Diễn Đồng'),
('17449', '425', '40', N'Xã Hạnh Quảng'),
('17452', '425', '40', N'Xã Ngọc Bích'),
('17458', '425', '40', N'Xã Diễn Nguyên'),
('17461', '425', '40', N'Xã Diễn Hoa'),
('17464', '425', '40', N'Thị trấn Diễn Thành'),
('17467', '425', '40', N'Xã Diễn Phúc'),
('17476', '425', '40', N'Xã Diễn Cát'),
('17479', '425', '40', N'Xã Diễn Thịnh'),
('17482', '425', '40', N'Xã Diễn Tân'),
('17485', '425', '40', N'Xã Minh Châu'),
('17488', '425', '40', N'Xã Diễn Thọ'),
('17491', '425', '40', N'Xã Diễn Lợi'),
('17494', '425', '40', N'Xã Diễn Lộc'),
('17497', '425', '40', N'Xã Diễn Trung'),
('17500', '425', '40', N'Xã Diễn An'),
('17503', '425', '40', N'Xã Diễn Phú'),
('17506', '426', '40', N'Thị trấn Hoa Thành'),
('17509', '426', '40', N'Xã Mã Thành'),
('17510', '426', '40', N'Xã Tiến Thành'),
('17512', '426', '40', N'Xã Lăng Thành'),
('17515', '426', '40', N'Xã Tân Thành'),
('17518', '426', '40', N'Xã Đức Thành'),
('17521', '426', '40', N'Xã Kim Thành'),
('17524', '426', '40', N'Xã Hậu Thành'),
('17527', '426', '40', N'Xã Đô Thành'),
('17530', '426', '40', N'Xã Thọ Thành'),
('17533', '426', '40', N'Xã Quang Thành'),
('17536', '426', '40', N'Xã Tây Thành'),
('17539', '426', '40', N'Xã Phúc Thành'),
('17542', '426', '40', N'Xã Phú Thành'),
('17545', '426', '40', N'Xã Đồng Thành'),
('17554', '426', '40', N'Xã Tăng Thành'),
('17557', '426', '40', N'Xã Văn Thành'),
('17560', '426', '40', N'Xã Thịnh Thành'),
('17566', '426', '40', N'Xã Xuân Thành'),
('17569', '426', '40', N'Xã Bắc Thành'),
('17572', '426', '40', N'Xã Đông Thành'),
('17575', '426', '40', N'Xã Trung Thành'),
('17578', '426', '40', N'Xã Long Thành'),
('17581', '426', '40', N'Xã Minh Thành'),
('17584', '426', '40', N'Xã Nam Thành'),
('17587', '426', '40', N'Xã Vĩnh Thành'),
('17596', '426', '40', N'Xã Viên Thành'),
('17602', '426', '40', N'Xã Liên Thành'),
('17605', '426', '40', N'Xã Bảo Thành'),
('17608', '426', '40', N'Xã Mỹ Thành'),
('17611', '426', '40', N'Xã Vân Tụ'),
('17614', '426', '40', N'Xã Sơn Thành'),
('17617', '427', '40', N'Thị trấn Đô Lương'),
('17619', '427', '40', N'Xã Giang Sơn Đông'),
('17620', '427', '40', N'Xã Giang Sơn Tây'),
('17623', '427', '40', N'Xã Bạch Ngọc'),
('17626', '427', '40', N'Xã Bồi Sơn'),
('17629', '427', '40', N'Xã Hồng Sơn'),
('17632', '427', '40', N'Xã Bài Sơn'),
('17638', '427', '40', N'Xã Bắc Sơn'),
('17641', '427', '40', N'Xã Tràng Sơn'),
('17644', '427', '40', N'Xã Thượng Sơn'),
('17647', '427', '40', N'Xã Hòa Sơn'),
('17650', '427', '40', N'Xã Đặng Sơn'),
('17653', '427', '40', N'Xã Đông Sơn'),
('17656', '427', '40', N'Xã Nam Sơn'),
('17659', '427', '40', N'Xã Lưu Sơn'),
('17662', '427', '40', N'Xã Yên Sơn'),
('17665', '427', '40', N'Xã Văn Sơn'),
('17668', '427', '40', N'Xã Đà Sơn'),
('17671', '427', '40', N'Xã Lạc Sơn'),
('17674', '427', '40', N'Xã Tân Sơn'),
('17677', '427', '40', N'Xã Thái Sơn'),
('17680', '427', '40', N'Xã Quang Sơn'),
('17683', '427', '40', N'Xã Thịnh Sơn'),
('17686', '427', '40', N'Xã Trung Sơn'),
('17689', '427', '40', N'Xã Xuân Sơn'),
('17692', '427', '40', N'Xã Minh Sơn'),
('17695', '427', '40', N'Xã Thuận Sơn'),
('17698', '427', '40', N'Xã Nhân Sơn'),
('17701', '427', '40', N'Xã Hiến Sơn'),
('17704', '427', '40', N'Xã Mỹ Sơn'),
('17707', '427', '40', N'Xã Trù Sơn'),
('17710', '427', '40', N'Xã Đại Sơn'),
('17713', '428', '40', N'Thị trấn Dùng'),
('17716', '428', '40', N'Xã Cát Văn'),
('17719', '428', '40', N'Xã Minh Sơn'),
('17722', '428', '40', N'Xã Hạnh Lâm'),
('17723', '428', '40', N'Xã Thanh Sơn'),
('17728', '428', '40', N'Xã Phong Thịnh'),
('17731', '428', '40', N'Xã Thanh Phong'),
('17734', '428', '40', N'Xã Thanh Mỹ'),
('17737', '428', '40', N'Xã Thanh Tiên'),
('17743', '428', '40', N'Xã Thanh Liên'),
('17749', '428', '40', N'Xã Đại Đồng'),
('17755', '428', '40', N'Xã Thanh Ngọc'),
('17758', '428', '40', N'Xã Thanh Hương'),
('17759', '428', '40', N'Xã Ngọc Lâm'),
('17764', '428', '40', N'Xã Đồng Văn'),
('17767', '428', '40', N'Xã Ngọc Sơn'),
('17770', '428', '40', N'Xã Thanh Thịnh'),
('17773', '428', '40', N'Xã Thanh An'),
('17776', '428', '40', N'Xã Thanh Quả'),
('17779', '428', '40', N'Xã Xuân Dương'),
('17785', '428', '40', N'Xã Minh Tiến'),
('17791', '428', '40', N'Xã Kim Bảng'),
('17797', '428', '40', N'Xã Thanh Thủy'),
('17806', '428', '40', N'Xã Thanh Hà'),
('17812', '428', '40', N'Xã Thanh Tùng'),
('17815', '428', '40', N'Xã Thanh Lâm'),
('17818', '428', '40', N'Xã Mai Giang'),
('17821', '428', '40', N'Xã Thanh Xuân'),
('17824', '428', '40', N'Xã Thanh Đức'),
('17827', '429', '40', N'Thị trấn Quán Hành'),
('17830', '429', '40', N'Xã Nghi Văn'),
('17833', '429', '40', N'Xã Nghi Yên'),
('17836', '429', '40', N'Xã Nghi Tiến'),
('17839', '429', '40', N'Xã Nghi Hưng'),
('17842', '429', '40', N'Xã Nghi Đồng'),
('17845', '429', '40', N'Xã Nghi Thiết'),
('17848', '429', '40', N'Xã Nghi Lâm'),
('17851', '429', '40', N'Xã Nghi Quang'),
('17854', '429', '40', N'Xã Nghi Kiều'),
('17857', '429', '40', N'Xã Nghi Mỹ'),
('17860', '429', '40', N'Xã Nghi Phương'),
('17863', '429', '40', N'Xã Nghi Thuận'),
('17866', '429', '40', N'Xã Nghi Long'),
('17869', '429', '40', N'Xã Nghi Xá'),
('17878', '429', '40', N'Xã Khánh Hợp'),
('17884', '429', '40', N'Xã Nghi Công Bắc'),
('17887', '429', '40', N'Xã Nghi Công Nam'),
('17890', '429', '40', N'Xã Nghi Thạch'),
('17893', '429', '40', N'Xã Nghi Trung'),
('17896', '429', '40', N'Xã Thịnh Trường'),
('17899', '429', '40', N'Xã Diên Hoa'),
('17911', '429', '40', N'Xã Nghi Vạn'),
('17932', '430', '40', N'Xã Nam Hưng'),
('17935', '430', '40', N'Xã Nghĩa Thái'),
('17938', '430', '40', N'Xã Nam Thanh'),
('17941', '430', '40', N'Xã Nam Anh'),
('17944', '430', '40', N'Xã Nam Xuân'),
('17950', '430', '40', N'Thị trấn Nam Đàn'),
('17953', '430', '40', N'Xã Nam Lĩnh'),
('17956', '430', '40', N'Xã Nam Giang'),
('17959', '430', '40', N'Xã Xuân Hòa'),
('17962', '430', '40', N'Xã Hùng Tiến'),
('17968', '430', '40', N'Xã Thượng Tân Lộc'),
('17971', '430', '40', N'Xã Kim Liên'),
('17980', '430', '40', N'Xã Xuân Hồng'),
('17983', '430', '40', N'Xã Nam Cát'),
('17986', '430', '40', N'Xã Khánh Sơn'),
('17989', '430', '40', N'Xã Trung Phúc Cường'),
('17998', '430', '40', N'Xã Nam Kim'),
('18001', '431', '40', N'Thị trấn Hưng Nguyên'),
('18004', '431', '40', N'Xã Hưng Trung'),
('18007', '431', '40', N'Xã Hưng Yên'),
('18008', '431', '40', N'Xã Hưng Yên Bắc'),
('18010', '431', '40', N'Xã Hưng Tây'),
('18016', '431', '40', N'Xã Hưng Đạo'),
('18022', '431', '40', N'Xã Thịnh Mỹ'),
('18025', '431', '40', N'Xã Hưng Lĩnh'),
('18028', '431', '40', N'Xã Thông Tân'),
('18037', '431', '40', N'Xã Hưng Nghĩa'),
('18040', '431', '40', N'Xã Phúc Lợi'),
('18043', '431', '40', N'Xã Long Xá'),
('18052', '431', '40', N'Xã Châu Nhân'),
('18055', '431', '40', N'Xã Xuân Lam'),
('18064', '431', '40', N'Xã Hưng Thành'),
('17104', '432', '40', N'Xã Quỳnh Vinh'),
('17107', '432', '40', N'Xã Quỳnh Lộc'),
('17110', '432', '40', N'Phường Quỳnh Thiện'),
('17113', '432', '40', N'Xã Quỳnh Lập'),
('17116', '432', '40', N'Xã Quỳnh Trang'),
('17125', '432', '40', N'Phường Mai Hùng'),
('17128', '432', '40', N'Phường Quỳnh Dị'),
('17131', '432', '40', N'Phường Quỳnh Xuân'),
('17134', '432', '40', N'Phường Quỳnh Phương'),
('17137', '432', '40', N'Xã Quỳnh Liên'),
('18073', '436', '42', N'Phường Nam Hà'),
('18077', '436', '42', N'Phường Bắc Hà'),
('18079', '436', '42', N'Phường Tân Giang'),
('18082', '436', '42', N'Phường Đại Nài'),
('18085', '436', '42', N'Phường Hà Huy Tập'),
('18088', '436', '42', N'Phường Thạch Trung'),
('18091', '436', '42', N'Phường Thạch Quý'),
('18094', '436', '42', N'Phường Trần Phú'),
('18097', '436', '42', N'Phường Văn Yên'),
('18100', '436', '42', N'Phường Thạch Hạ'),
('18103', '436', '42', N'Phường Đồng Môn'),
('18109', '436', '42', N'Phường Thạch Hưng'),
('18112', '436', '42', N'Xã Thạch Bình'),
('18571', '436', '42', N'Xã Thạch Hải'),
('18595', '436', '42', N'Xã Đỉnh Bàn'),
('18598', '436', '42', N'Xã Hộ Độ'),
('18604', '436', '42', N'Xã Thạch Khê'),
('18619', '436', '42', N'Xã Thạch Trị'),
('18622', '436', '42', N'Xã Thạch Lạc'),
('18628', '436', '42', N'Xã Tượng Sơn'),
('18631', '436', '42', N'Xã Thạch Văn'),
('18637', '436', '42', N'Xã Thạch Thắng'),
('18643', '436', '42', N'Xã Thạch Đài'),
('18649', '436', '42', N'Xã Thạch Hội'),
('18652', '436', '42', N'Xã Tân Lâm Hương'),
('18685', '436', '42', N'Xã Cẩm Bình'),
('18691', '436', '42', N'Xã Cẩm Vịnh'),
('18115', '437', '42', N'Phường Bắc Hồng'),
('18118', '437', '42', N'Phường Nam Hồng'),
('18121', '437', '42', N'Phường Trung Lương'),
('18124', '437', '42', N'Phường Đức Thuận'),
('18127', '437', '42', N'Phường Đậu Liêu'),
('18130', '437', '42', N'Xã Thuận Lộc'),
('18133', '439', '42', N'Thị trấn Phố Châu'),
('18136', '439', '42', N'Thị trấn Tây Sơn'),
('18139', '439', '42', N'Xã Sơn Hồng'),
('18142', '439', '42', N'Xã Sơn Tiến'),
('18145', '439', '42', N'Xã Sơn Lâm'),
('18148', '439', '42', N'Xã Sơn Lễ'),
('18157', '439', '42', N'Xã Sơn Giang'),
('18160', '439', '42', N'Xã Sơn Lĩnh'),
('18163', '439', '42', N'Xã An Hòa Thịnh'),
('18172', '439', '42', N'Xã Sơn Tây'),
('18175', '439', '42', N'Xã Sơn Ninh'),
('18178', '439', '42', N'Xã Châu Bình'),
('18181', '439', '42', N'Xã Tân Mỹ Hà'),
('18184', '439', '42', N'Xã Quang Diệm'),
('18187', '439', '42', N'Xã Sơn Trung'),
('18190', '439', '42', N'Xã Sơn Bằng'),
('18196', '439', '42', N'Xã Sơn Kim 1'),
('18199', '439', '42', N'Xã Sơn Kim 2'),
('18202', '439', '42', N'Xã Mỹ Long'),
('18211', '439', '42', N'Xã Kim Hoa'),
('18217', '439', '42', N'Xã Sơn Phú'),
('18223', '439', '42', N'Xã Hàm Trường'),
('18229', '440', '42', N'Thị trấn Đức Thọ'),
('18235', '440', '42', N'Xã Quang Vĩnh'),
('18241', '440', '42', N'Xã Tùng Châu'),
('18244', '440', '42', N'Xã Trường Sơn'),
('18247', '440', '42', N'Xã Liên Minh'),
('18253', '440', '42', N'Xã Yên Hồ'),
('18259', '440', '42', N'Xã Tùng Ảnh'),
('18262', '440', '42', N'Xã Bùi La Nhân'),
('18274', '440', '42', N'Xã Thanh Bình Thịnh'),
('18277', '440', '42', N'Xã Lâm Trung Thủy'),
('18280', '440', '42', N'Xã Hòa Lạc'),
('18283', '440', '42', N'Xã Tân Dân'),
('18298', '440', '42', N'Xã An Dũng'),
('18304', '440', '42', N'Xã Đức Đồng'),
('18307', '440', '42', N'Xã Đức Lạng'),
('18310', '440', '42', N'Xã Tân Hương'),
('18313', '441', '42', N'Thị trấn Vũ Quang'),
('18316', '441', '42', N'Xã Ân Phú'),
('18319', '441', '42', N'Xã Đức Giang'),
('18322', '441', '42', N'Xã Đức Lĩnh'),
('18325', '441', '42', N'Xã Thọ Điền'),
('18328', '441', '42', N'Xã Đức Hương'),
('18331', '441', '42', N'Xã Đức Bồng'),
('18334', '441', '42', N'Xã Đức Liên'),
('18340', '441', '42', N'Xã Hương Minh'),
('18343', '441', '42', N'Xã Quang Thọ'),
('18352', '442', '42', N'Thị trấn Xuân An'),
('18355', '442', '42', N'Xã Xuân Hội'),
('18358', '442', '42', N'Xã Đan Trường'),
('18364', '442', '42', N'Xã Xuân Phổ'),
('18367', '442', '42', N'Xã Xuân Hải'),
('18370', '442', '42', N'Xã Xuân Giang'),
('18373', '442', '42', N'Thị trấn Tiên Điền'),
('18376', '442', '42', N'Xã Xuân Yên'),
('18379', '442', '42', N'Xã Xuân Mỹ'),
('18382', '442', '42', N'Xã Xuân Thành'),
('18385', '442', '42', N'Xã Xuân Viên'),
('18388', '442', '42', N'Xã Xuân Hồng'),
('18391', '442', '42', N'Xã Cỗ Đạm'),
('18394', '442', '42', N'Xã Xuân Liên'),
('18397', '442', '42', N'Xã Xuân Lĩnh'),
('18400', '442', '42', N'Xã Xuân Lam'),
('18403', '442', '42', N'Xã Cương Gián'),
('18406', '443', '42', N'Thị trấn Nghèn'),
('18415', '443', '42', N'Xã Thiên Lộc'),
('18418', '443', '42', N'Xã Thuần Thiện'),
('18427', '443', '42', N'Xã Vượng Lộc'),
('18433', '443', '42', N'Xã Thanh Lộc'),
('18436', '443', '42', N'Xã Kim Song Trường'),
('18439', '443', '42', N'Xã Thường Nga'),
('18445', '443', '42', N'Xã Tùng Lộc'),
('18454', '443', '42', N'Xã Phú Lộc'),
('18463', '443', '42', N'Xã Gia Hanh'),
('18466', '443', '42', N'Xã Khánh Vĩnh Yên'),
('18475', '443', '42', N'Xã Xuân Lộc'),
('18478', '443', '42', N'Xã Thượng Lộc'),
('18481', '443', '42', N'Xã Quang Lộc'),
('18484', '443', '42', N'Thị trấn Đồng Lộc'),
('18487', '443', '42', N'Xã Mỹ Lộc'),
('18490', '443', '42', N'Xã Sơn Lộc'),
('18496', '444', '42', N'Thị trấn Hương Khê'),
('18499', '444', '42', N'Xã Điền Mỹ'),
('18502', '444', '42', N'Xã Hà Linh'),
('18505', '444', '42', N'Xã Hương Thủy'),
('18508', '444', '42', N'Xã Hòa Hải'),
('18514', '444', '42', N'Xã Phúc Đồng'),
('18517', '444', '42', N'Xã Hương Giang'),
('18520', '444', '42', N'Xã Lộc Yên'),
('18523', '444', '42', N'Xã Hương Bình'),
('18526', '444', '42', N'Xã Hương Long'),
('18529', '444', '42', N'Xã Phú Gia'),
('18532', '444', '42', N'Xã Gia Phố'),
('18538', '444', '42', N'Xã Hương Đô'),
('18541', '444', '42', N'Xã Hương Vĩnh'),
('18544', '444', '42', N'Xã Hương Xuân'),
('18547', '444', '42', N'Xã Phúc Trạch'),
('18550', '444', '42', N'Xã Hương Trà'),
('18553', '444', '42', N'Xã Hương Trạch'),
('18556', '444', '42', N'Xã Hương Lâm'),
('18559', '444', '42', N'Xã Hương Liên'),
('18409', '445', '42', N'Xã Tân Lộc'),
('18412', '445', '42', N'Xã Hồng Lộc'),
('18421', '445', '42', N'Xã Thịnh Lộc'),
('18430', '445', '42', N'Xã Bình An'),
('18448', '445', '42', N'Xã Bình Lộc'),
('18457', '445', '42', N'Xã Ích Hậu'),
('18493', '445', '42', N'Xã Phù Lưu'),
('18562', '445', '42', N'Thị trấn Thạch Hà'),
('18565', '445', '42', N'Xã Ngọc Sơn'),
('18568', '445', '42', N'Thị trấn Lộc Hà'),
('18577', '445', '42', N'Xã Thạch Mỹ'),
('18580', '445', '42', N'Xã Thạch Kim'),
('18583', '445', '42', N'Xã Thạch Châu'),
('18586', '445', '42', N'Xã Thạch Kênh'),
('18589', '445', '42', N'Xã Thạch Sơn'),
('18592', '445', '42', N'Xã Thạch Liên'),
('18601', '445', '42', N'Xã Việt Tiến'),
('18607', '445', '42', N'Xã Thạch Long'),
('18625', '445', '42', N'Xã Thạch Ngọc'),
('18634', '445', '42', N'Xã Lưu Vĩnh Sơn'),
('18658', '445', '42', N'Xã Thạch Xuân'),
('18667', '445', '42', N'Xã Nam Điền'),
('18670', '445', '42', N'Xã Mai Phụ'),
('18673', '446', '42', N'Thị trấn Cẩm Xuyên'),
('18676', '446', '42', N'Thị trấn Thiên Cầm'),
('18679', '446', '42', N'Xã Yên Hòa'),
('18682', '446', '42', N'Xã Cẩm Dương'),
('18694', '446', '42', N'Xã Cẩm Thành'),
('18697', '446', '42', N'Xã Cẩm Quang'),
('18706', '446', '42', N'Xã Cẩm Thạch'),
('18709', '446', '42', N'Xã Cẩm Nhượng'),
('18712', '446', '42', N'Xã Nam Phúc Thăng'),
('18715', '446', '42', N'Xã Cẩm Duệ'),
('18721', '446', '42', N'Xã Cẩm Lĩnh'),
('18724', '446', '42', N'Xã Cẩm Quan'),
('18727', '446', '42', N'Xã Cẩm Hà'),
('18730', '446', '42', N'Xã Cẩm Lộc'),
('18733', '446', '42', N'Xã Cẩm Hưng'),
('18736', '446', '42', N'Xã Cẩm Thịnh'),
('18739', '446', '42', N'Xã Cẩm Mỹ'),
('18742', '446', '42', N'Xã Cẩm Trung'),
('18745', '446', '42', N'Xã Cẩm Sơn'),
('18748', '446', '42', N'Xã Cẩm Lạc'),
('18751', '446', '42', N'Xã Cẩm Minh'),
('18757', '447', '42', N'Xã Kỳ Xuân'),
('18760', '447', '42', N'Xã Kỳ Bắc'),
('18763', '447', '42', N'Xã Kỳ Phú'),
('18766', '447', '42', N'Xã Kỳ Phong'),
('18769', '447', '42', N'Xã Kỳ Tiến'),
('18772', '447', '42', N'Xã Kỳ Giang'),
('18775', '447', '42', N'Thị trấn Kỳ Đồng'),
('18778', '447', '42', N'Xã Kỳ Khang'),
('18784', '447', '42', N'Xã Kỳ Văn'),
('18787', '447', '42', N'Xã Kỳ Trung'),
('18790', '447', '42', N'Xã Kỳ Thọ'),
('18793', '447', '42', N'Xã Kỳ Tây'),
('18799', '447', '42', N'Xã Kỳ Thượng'),
('18802', '447', '42', N'Xã Kỳ Hải'),
('18805', '447', '42', N'Xã Kỳ Thư'),
('18811', '447', '42', N'Xã Kỳ Châu'),
('18814', '447', '42', N'Xã Kỳ Tân'),
('18838', '447', '42', N'Xã Lâm Hợp'),
('18844', '447', '42', N'Xã Kỳ Sơn'),
('18850', '447', '42', N'Xã Kỳ Lạc'),
('18754', '449', '42', N'Phường Hưng Trí'),
('18781', '449', '42', N'Phường Kỳ Ninh'),
('18796', '449', '42', N'Xã Kỳ Lợi'),
('18808', '449', '42', N'Xã Kỳ Hà'),
('18820', '449', '42', N'Phường Kỳ Trinh'),
('18823', '449', '42', N'Phường Kỳ Thịnh'),
('18829', '449', '42', N'Xã Kỳ Hoa'),
('18832', '449', '42', N'Phường Kỳ Phương'),
('18835', '449', '42', N'Phường Kỳ Long'),
('18841', '449', '42', N'Phường Kỳ Liên'),
('18847', '449', '42', N'Phường Kỳ Nam')
) AS src ([Code], [DistrictCode], [ProvinceCode], [Name])
INNER JOIN [dbo].[VnDistrict] d ON d.[Code] = src.[DistrictCode]
INNER JOIN [dbo].[VnProvince] p ON p.[Id] = d.[ProvinceId] AND p.[Code] = src.[ProvinceCode]
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[VnWard] w WHERE w.[Code] = src.[Code])
  AND NOT EXISTS (SELECT 1 FROM [dbo].[VnWard] w WHERE w.[DistrictId] = d.[Id] AND w.[Name] = src.[Name]);
GO

-- Thêm mới: Chèn Phường/Xã còn thiếu vào đúng Quận/Huyện và Tỉnh/Thành phố, không ghi đè dữ liệu cũ.
INSERT INTO [dbo].[VnWard] ([DistrictId], [Code], [Name])
SELECT d.[Id], src.[Code], src.[Name]
FROM (VALUES
('18853', '450', '44', N'Phường Hải Thành'),
('18856', '450', '44', N'Phường Đồng Phú'),
('18859', '450', '44', N'Phường Bắc Lý'),
('18865', '450', '44', N'Phường Nam Lý'),
('18868', '450', '44', N'Phường Đồng Hải'),
('18871', '450', '44', N'Phường Đồng Sơn'),
('18874', '450', '44', N'Phường Phú Hải'),
('18877', '450', '44', N'Phường Bắc Nghĩa'),
('18880', '450', '44', N'Phường Đức Ninh Đông'),
('18883', '450', '44', N'Xã Quang Phú'),
('18886', '450', '44', N'Xã Lộc Ninh'),
('18889', '450', '44', N'Xã Bảo Ninh'),
('18892', '450', '44', N'Xã Nghĩa Ninh'),
('18895', '450', '44', N'Xã Thuận Đức'),
('18898', '450', '44', N'Xã Đức Ninh'),
('18901', '452', '44', N'Thị trấn Quy Đạt'),
('18904', '452', '44', N'Xã Dân Hóa'),
('18907', '452', '44', N'Xã Trọng Hóa'),
('18913', '452', '44', N'Xã Hồng Hóa'),
('18919', '452', '44', N'Xã Tân Thành'),
('18922', '452', '44', N'Xã Hóa Hợp'),
('18925', '452', '44', N'Xã Xuân Hóa'),
('18928', '452', '44', N'Xã Yên Hóa'),
('18931', '452', '44', N'Xã Minh Hóa'),
('18934', '452', '44', N'Xã Tân Hóa'),
('18937', '452', '44', N'Xã Hóa Sơn'),
('18943', '452', '44', N'Xã Trung Hóa'),
('18946', '452', '44', N'Xã Thượng Hóa'),
('18949', '453', '44', N'Thị trấn Đồng Lê'),
('18952', '453', '44', N'Xã Hương Hóa'),
('18955', '453', '44', N'Xã Kim Hóa'),
('18958', '453', '44', N'Xã Thanh Hóa'),
('18961', '453', '44', N'Xã Thanh Thạch'),
('18964', '453', '44', N'Xã Thuận Hóa'),
('18967', '453', '44', N'Xã Lâm Hóa'),
('18970', '453', '44', N'Xã Lê Hóa'),
('18973', '453', '44', N'Xã Sơn Hóa'),
('18976', '453', '44', N'Xã Đồng Hóa'),
('18979', '453', '44', N'Xã Ngư Hóa'),
('18985', '453', '44', N'Xã Thạch Hóa'),
('18988', '453', '44', N'Xã Đức Hóa'),
('18991', '453', '44', N'Xã Phong Hóa'),
('18994', '453', '44', N'Xã Mai Hóa'),
('18997', '453', '44', N'Xã Tiến Hóa'),
('19000', '453', '44', N'Xã Châu Hóa'),
('19003', '453', '44', N'Xã Cao Quảng'),
('19006', '453', '44', N'Xã Văn Hóa'),
('19012', '454', '44', N'Xã Quảng Hợp'),
('19015', '454', '44', N'Xã Quảng Kim'),
('19018', '454', '44', N'Xã Quảng Đông'),
('19021', '454', '44', N'Xã Quảng Phú'),
('19024', '454', '44', N'Xã Quảng Châu'),
('19027', '454', '44', N'Xã Quảng Thạch'),
('19030', '454', '44', N'Xã Quảng Lưu'),
('19033', '454', '44', N'Xã Quảng Tùng'),
('19036', '454', '44', N'Xã Cảnh Dương'),
('19039', '454', '44', N'Xã Quảng Tiến'),
('19042', '454', '44', N'Xã Quảng Hưng'),
('19045', '454', '44', N'Xã Quảng Xuân'),
('19051', '454', '44', N'Xã Liên Trường'),
('19057', '454', '44', N'Xã Quảng Phương'),
('19063', '454', '44', N'Xã Phù Cảnh'),
('19072', '454', '44', N'Xã Quảng Thanh'),
('19111', '455', '44', N'Thị trấn Hoàn Lão'),
('19114', '455', '44', N'Thị trấn NT Việt Trung'),
('19117', '455', '44', N'Xã Xuân Trạch'),
('19123', '455', '44', N'Xã Hạ Mỹ'),
('19126', '455', '44', N'Xã Bắc Trạch'),
('19129', '455', '44', N'Xã Lâm Trạch'),
('19132', '455', '44', N'Xã Thanh Trạch'),
('19135', '455', '44', N'Xã Liên Trạch'),
('19138', '455', '44', N'Xã Phúc Trạch'),
('19141', '455', '44', N'Xã Cự Nẫm'),
('19144', '455', '44', N'Xã Hải Phú'),
('19147', '455', '44', N'Xã Thượng Trạch'),
('19150', '455', '44', N'Xã Sơn Lộc'),
('19156', '455', '44', N'Xã Hưng Trạch'),
('19159', '455', '44', N'Xã Đồng Trạch'),
('19162', '455', '44', N'Xã Đức Trạch'),
('19165', '455', '44', N'Thị trấn Phong Nha'),
('19168', '455', '44', N'Xã Vạn Trạch'),
('19174', '455', '44', N'Xã Phú Định'),
('19177', '455', '44', N'Xã Trung Trạch'),
('19180', '455', '44', N'Xã Tây Trạch'),
('19183', '455', '44', N'Xã Hòa Trạch'),
('19186', '455', '44', N'Xã Đại Trạch'),
('19189', '455', '44', N'Xã Nhân Trạch'),
('19192', '455', '44', N'Xã Tân Trạch'),
('19198', '455', '44', N'Xã Lý Nam'),
('19204', '456', '44', N'Xã Trường Sơn'),
('19207', '456', '44', N'Thị trấn Quán Hàu'),
('19210', '456', '44', N'Xã Vĩnh Ninh'),
('19213', '456', '44', N'Xã Võ Ninh'),
('19216', '456', '44', N'Xã Hải Ninh'),
('19219', '456', '44', N'Xã Hàm Ninh'),
('19222', '456', '44', N'Xã Duy Ninh'),
('19225', '456', '44', N'Xã Gia Ninh'),
('19228', '456', '44', N'Xã Trường Xuân'),
('19231', '456', '44', N'Xã Hiền Ninh'),
('19234', '456', '44', N'Xã Tân Ninh'),
('19237', '456', '44', N'Xã Xuân Ninh'),
('19240', '456', '44', N'Xã An Ninh'),
('19243', '456', '44', N'Xã Vạn Ninh'),
('19246', '457', '44', N'Thị trấn NT Lệ Ninh'),
('19249', '457', '44', N'Thị trấn Kiến Giang'),
('19252', '457', '44', N'Xã Hồng Thủy'),
('19255', '457', '44', N'Xã Ngư Thủy Bắc'),
('19258', '457', '44', N'Xã Hoa Thủy'),
('19261', '457', '44', N'Xã Thanh Thủy'),
('19264', '457', '44', N'Xã An Thủy'),
('19267', '457', '44', N'Xã Phong Thủy'),
('19270', '457', '44', N'Xã Cam Thủy'),
('19273', '457', '44', N'Xã Ngân Thủy'),
('19276', '457', '44', N'Xã Sơn Thủy'),
('19279', '457', '44', N'Xã Lộc Thủy'),
('19285', '457', '44', N'Xã Liên Thủy'),
('19288', '457', '44', N'Xã Hưng Thủy'),
('19291', '457', '44', N'Xã Dương Thủy'),
('19294', '457', '44', N'Xã Tân Thủy'),
('19297', '457', '44', N'Xã Phú Thủy'),
('19300', '457', '44', N'Xã Xuân Thủy'),
('19303', '457', '44', N'Xã Mỹ Thủy'),
('19306', '457', '44', N'Xã Ngư Thủy'),
('19309', '457', '44', N'Xã Mai Thủy'),
('19312', '457', '44', N'Xã Sen Thủy'),
('19315', '457', '44', N'Xã Thái Thủy'),
('19318', '457', '44', N'Xã Kim Thủy'),
('19321', '457', '44', N'Xã Trường Thủy'),
('19327', '457', '44', N'Xã Lâm Thủy'),
('19009', '458', '44', N'Phường Ba Đồn'),
('19060', '458', '44', N'Phường Quảng Long'),
('19066', '458', '44', N'Phường Quảng Thọ'),
('19069', '458', '44', N'Xã Quảng Tiên'),
('19075', '458', '44', N'Xã Quảng Trung'),
('19078', '458', '44', N'Phường Quảng Phong'),
('19081', '458', '44', N'Phường Quảng Thuận'),
('19084', '458', '44', N'Xã Quảng Tân'),
('19087', '458', '44', N'Xã Quảng Hải'),
('19090', '458', '44', N'Xã Quảng Sơn'),
('19093', '458', '44', N'Xã Quảng Lộc'),
('19096', '458', '44', N'Xã Quảng Thủy'),
('19099', '458', '44', N'Xã Quảng Văn'),
('19102', '458', '44', N'Phường Quảng Phúc'),
('19105', '458', '44', N'Xã Quảng Hòa'),
('19108', '458', '44', N'Xã Quảng Minh'),
('19330', '461', '45', N'Phường Đông Giang'),
('19333', '461', '45', N'Phường 1'),
('19336', '461', '45', N'Phường Đông Lễ'),
('19339', '461', '45', N'Phường Đông Thanh'),
('19342', '461', '45', N'Phường 2'),
('19345', '461', '45', N'Phường 4'),
('19348', '461', '45', N'Phường 5'),
('19351', '461', '45', N'Phường Đông Lương'),
('19354', '461', '45', N'Phường 3'),
('19357', '462', '45', N'Phường 1'),
('19358', '462', '45', N'Phường An Đôn'),
('19360', '462', '45', N'Phường 2'),
('19361', '462', '45', N'Phường 3'),
('19705', '462', '45', N'Xã Hải Lệ'),
('19363', '464', '45', N'Thị trấn Hồ Xá'),
('19366', '464', '45', N'Thị trấn Bến Quan'),
('19369', '464', '45', N'Xã Vĩnh Thái'),
('19372', '464', '45', N'Xã Vĩnh Tú'),
('19375', '464', '45', N'Xã Vĩnh Chấp'),
('19378', '464', '45', N'Xã Trung Nam'),
('19384', '464', '45', N'Xã Kim Thạch'),
('19387', '464', '45', N'Xã Vĩnh Long'),
('19393', '464', '45', N'Xã Vĩnh Khê'),
('19396', '464', '45', N'Xã Vĩnh Hòa'),
('19402', '464', '45', N'Xã Vĩnh Thủy'),
('19405', '464', '45', N'Xã Vĩnh Lâm'),
('19408', '464', '45', N'Xã Hiền Thành'),
('19414', '464', '45', N'Thị trấn Cửa Tùng'),
('19417', '464', '45', N'Xã Vĩnh Hà'),
('19420', '464', '45', N'Xã Vĩnh Sơn'),
('19423', '464', '45', N'Xã Vĩnh Giang'),
('19426', '464', '45', N'Xã Vĩnh Ô'),
('19429', '465', '45', N'Thị trấn Khe Sanh'),
('19432', '465', '45', N'Thị trấn Lao Bảo'),
('19435', '465', '45', N'Xã Hướng Lập'),
('19438', '465', '45', N'Xã Hướng Việt'),
('19441', '465', '45', N'Xã Hướng Phùng'),
('19444', '465', '45', N'Xã Hướng Sơn'),
('19447', '465', '45', N'Xã Hướng Linh'),
('19450', '465', '45', N'Xã Tân Hợp'),
('19453', '465', '45', N'Xã Hướng Tân'),
('19456', '465', '45', N'Xã Tân Thành'),
('19459', '465', '45', N'Xã Tân Long'),
('19462', '465', '45', N'Xã Tân Lập'),
('19465', '465', '45', N'Xã Tân Liên'),
('19468', '465', '45', N'Xã Húc'),
('19471', '465', '45', N'Xã Thuận'),
('19474', '465', '45', N'Xã Hướng Lộc'),
('19477', '465', '45', N'Xã Ba Tầng'),
('19480', '465', '45', N'Xã Thanh'),
('19483', '465', '45', N'Xã A Dơi'),
('19489', '465', '45', N'Xã Lìa'),
('19492', '465', '45', N'Xã Xy'),
('19495', '466', '45', N'Thị trấn Gio Linh'),
('19496', '466', '45', N'Thị trấn Cửa Việt'),
('19498', '466', '45', N'Xã Trung Giang'),
('19501', '466', '45', N'Xã Trung Hải'),
('19504', '466', '45', N'Xã Trung Sơn'),
('19507', '466', '45', N'Xã Phong Bình'),
('19510', '466', '45', N'Xã Gio Mỹ'),
('19519', '466', '45', N'Xã Gio Hải'),
('19522', '466', '45', N'Xã Gio An'),
('19534', '466', '45', N'Xã Linh Trường'),
('19537', '466', '45', N'Xã Gio Sơn'),
('19543', '466', '45', N'Xã Gio Mai'),
('19546', '466', '45', N'Xã Hải Thái'),
('19552', '466', '45', N'Xã Gio Quang'),
('19555', '467', '45', N'Thị trấn Krông Klang'),
('19558', '467', '45', N'Xã Mò Ó'),
('19561', '467', '45', N'Xã Hướng Hiệp'),
('19564', '467', '45', N'Xã Đa Krông'),
('19567', '467', '45', N'Xã Triệu Nguyên'),
('19570', '467', '45', N'Xã Ba Lòng'),
('19576', '467', '45', N'Xã Ba Nang'),
('19579', '467', '45', N'Xã Tà Long'),
('19582', '467', '45', N'Xã Húc Nghì'),
('19585', '467', '45', N'Xã A Vao'),
('19588', '467', '45', N'Xã Tà Rụt'),
('19591', '467', '45', N'Xã A Bung'),
('19594', '467', '45', N'Xã A Ngo'),
('19597', '468', '45', N'Thị trấn Cam Lộ'),
('19600', '468', '45', N'Xã Cam Tuyền'),
('19603', '468', '45', N'Xã Thanh An'),
('19606', '468', '45', N'Xã Cam Thủy'),
('19612', '468', '45', N'Xã Cam Thành'),
('19615', '468', '45', N'Xã Cam Hiếu'),
('19618', '468', '45', N'Xã Cam Chính'),
('19621', '468', '45', N'Xã Cam Nghĩa'),
('19624', '469', '45', N'Thị trấn Ái Tử'),
('19627', '469', '45', N'Xã Triệu Tân'),
('19633', '469', '45', N'Xã Triệu Phước'),
('19636', '469', '45', N'Xã Triệu Độ'),
('19639', '469', '45', N'Xã Triệu Trạch'),
('19642', '469', '45', N'Xã Triệu Thuận'),
('19645', '469', '45', N'Xã Triệu Đại'),
('19648', '469', '45', N'Xã Triệu Hòa'),
('19654', '469', '45', N'Xã Triệu Cơ'),
('19657', '469', '45', N'Xã Triệu Long'),
('19660', '469', '45', N'Xã Triệu Tài'),
('19666', '469', '45', N'Xã Triệu Trung'),
('19669', '469', '45', N'Xã Triệu Ái'),
('19672', '469', '45', N'Xã Triệu Thượng'),
('19675', '469', '45', N'Xã Triệu Giang'),
('19678', '469', '45', N'Xã Triệu Thành'),
('19681', '470', '45', N'Thị trấn Diên Sanh'),
('19684', '470', '45', N'Xã Hải An'),
('19687', '470', '45', N'Xã Hải Bình'),
('19693', '470', '45', N'Xã Hải Quy'),
('19699', '470', '45', N'Xã Hải Hưng'),
('19702', '470', '45', N'Xã Hải Phú'),
('19708', '470', '45', N'Xã Hải Thượng'),
('19711', '470', '45', N'Xã Hải Dương'),
('19714', '470', '45', N'Xã Hải Định'),
('19717', '470', '45', N'Xã Hải Lâm'),
('19726', '470', '45', N'Xã Hải Phong'),
('19729', '470', '45', N'Xã Hải Trường'),
('19735', '470', '45', N'Xã Hải Sơn'),
('19738', '470', '45', N'Xã Hải Chánh'),
('19741', '470', '45', N'Xã Hải Khê'),
('19777', '474', '46', N'Phường Vỹ Dạ'),
('19780', '474', '46', N'Phường Phường Đúc'),
('19783', '474', '46', N'Phường Vĩnh Ninh'),
('19786', '474', '46', N'Phường Phú Hội'),
('19789', '474', '46', N'Phường Phú Nhuận'),
('19792', '474', '46', N'Phường Xuân Phú'),
('19795', '474', '46', N'Phường Trường An'),
('19798', '474', '46', N'Phường Phước Vĩnh'),
('19801', '474', '46', N'Phường An Cựu'),
('19807', '474', '46', N'Phường Thuỷ Biều'),
('19813', '474', '46', N'Phường Thuỷ Xuân'),
('19815', '474', '46', N'Phường An Đông'),
('19816', '474', '46', N'Phường An Tây'),
('19900', '474', '46', N'Phường Thuận An'),
('19909', '474', '46', N'Phường Dương Nỗ'),
('19930', '474', '46', N'Phường Phú Thượng'),
('19963', '474', '46', N'Phường Thủy Vân'),
('19981', '474', '46', N'Phường Thủy Bằng'),
('20002', '474', '46', N'Phường Hương Phong'),
('19750', '475', '46', N'Phường Tây Lộc'),
('19753', '475', '46', N'Phường Thuận Lộc'),
('19756', '475', '46', N'Phường Gia Hội'),
('19759', '475', '46', N'Phường Phú Hậu'),
('19762', '475', '46', N'Phường Thuận Hòa'),
('19768', '475', '46', N'Phường Đông Ba'),
('19774', '475', '46', N'Phường Kim Long'),
('19803', '475', '46', N'Phường An Hòa'),
('19804', '475', '46', N'Phường Hương Sơ'),
('19810', '475', '46', N'Phường Hương Long'),
('20014', '475', '46', N'Phường Hương Vinh'),
('20023', '475', '46', N'Phường Hương An'),
('20029', '475', '46', N'Phường Long Hồ'),
('19819', '476', '46', N'Phường Phong Thu'),
('19825', '476', '46', N'Xã Phong Thạnh'),
('19828', '476', '46', N'Phường Phong Phú'),
('19831', '476', '46', N'Xã Phong Bình'),
('19837', '476', '46', N'Xã Phong Chương'),
('19843', '476', '46', N'Phường Phong Hải'),
('19846', '476', '46', N'Phường Phong Hòa'),
('19852', '476', '46', N'Phường Phong Hiền'),
('19855', '476', '46', N'Xã Phong Mỹ'),
('19858', '476', '46', N'Phường Phong An'),
('19861', '476', '46', N'Xã Phong Xuân'),
('19864', '476', '46', N'Xã Phong Sơn'),
('19867', '477', '46', N'Thị trấn Sịa'),
('19870', '477', '46', N'Xã Quảng Thái'),
('19873', '477', '46', N'Xã Quảng Ngạn'),
('19876', '477', '46', N'Xã Quảng Lợi'),
('19879', '477', '46', N'Xã Quảng Công'),
('19882', '477', '46', N'Xã Quảng Phước'),
('19885', '477', '46', N'Xã Quảng Vinh'),
('19888', '477', '46', N'Xã Quảng An'),
('19891', '477', '46', N'Xã Quảng Thành'),
('19894', '477', '46', N'Xã Quảng Thọ'),
('19897', '477', '46', N'Xã Quảng Phú'),
('19903', '478', '46', N'Xã Phú Thuận'),
('19912', '478', '46', N'Xã Phú An'),
('19915', '478', '46', N'Xã Phú Hải'),
('19918', '478', '46', N'Xã Phú Xuân'),
('19921', '478', '46', N'Xã Phú Diên'),
('19927', '478', '46', N'Xã Phú Mỹ'),
('19933', '478', '46', N'Xã Phú Hồ'),
('19936', '478', '46', N'Xã Vinh Xuân'),
('19939', '478', '46', N'Xã Phú Lương'),
('19942', '478', '46', N'Thị trấn Phú Đa'),
('19945', '478', '46', N'Xã Vinh Thanh'),
('19948', '478', '46', N'Xã Vinh An'),
('19954', '478', '46', N'Xã Phú Gia'),
('19957', '478', '46', N'Xã Vinh Hà'),
('19960', '479', '46', N'Phường Phú Bài'),
('19966', '479', '46', N'Xã Thủy Thanh'),
('19969', '479', '46', N'Phường Thủy Dương'),
('19972', '479', '46', N'Phường Thủy Phương'),
('19975', '479', '46', N'Phường Thủy Châu'),
('19978', '479', '46', N'Phường Thủy Lương'),
('19984', '479', '46', N'Xã Thủy Tân'),
('19987', '479', '46', N'Xã Thủy Phù'),
('19990', '479', '46', N'Xã Phú Sơn'),
('19993', '479', '46', N'Xã Dương Hòa'),
('19996', '480', '46', N'Phường Tứ Hạ'),
('20005', '480', '46', N'Xã Hương Toàn'),
('20008', '480', '46', N'Phường Hương Vân'),
('20011', '480', '46', N'Phường Hương Văn'),
('20017', '480', '46', N'Phường Hương Xuân'),
('20020', '480', '46', N'Phường Hương Chữ'),
('20026', '480', '46', N'Xã Hương Bình'),
('20035', '480', '46', N'Xã Bình Tiến'),
('20041', '480', '46', N'Xã Bình Thành'),
('20044', '481', '46', N'Thị trấn A Lưới'),
('20047', '481', '46', N'Xã Hồng Vân'),
('20050', '481', '46', N'Xã Hồng Hạ'),
('20053', '481', '46', N'Xã Hồng Kim'),
('20056', '481', '46', N'Xã Trung Sơn'),
('20059', '481', '46', N'Xã Hương Nguyên'),
('20065', '481', '46', N'Xã Hồng Bắc'),
('20068', '481', '46', N'Xã A Ngo'),
('20071', '481', '46', N'Xã Sơn Thủy'),
('20074', '481', '46', N'Xã Phú Vinh'),
('20080', '481', '46', N'Xã Hương Phong'),
('20083', '481', '46', N'Xã Quảng Nhâm'),
('20086', '481', '46', N'Xã Hồng Thượng'),
('20089', '481', '46', N'Xã Hồng Thái'),
('20095', '481', '46', N'Xã A Roàng'),
('20098', '481', '46', N'Xã Đông Sơn'),
('20101', '481', '46', N'Xã Lâm Đớt'),
('20104', '481', '46', N'Xã Hồng Thủy'),
('20107', '482', '46', N'Thị trấn Phú Lộc'),
('20110', '482', '46', N'Thị trấn Lăng Cô'),
('20113', '482', '46', N'Xã Vinh Mỹ'),
('20116', '482', '46', N'Xã Vinh Hưng'),
('20122', '482', '46', N'Xã Giang Hải'),
('20125', '482', '46', N'Xã Vinh Hiền'),
('20128', '482', '46', N'Xã Lộc Bổn'),
('20131', '482', '46', N'Thị trấn Lộc Sơn'),
('20134', '482', '46', N'Xã Lộc Bình'),
('20137', '482', '46', N'Xã Lộc Vĩnh'),
('20140', '482', '46', N'Xã Lộc An'),
('20143', '482', '46', N'Xã Lộc Điền'),
('20146', '482', '46', N'Xã Lộc Thủy'),
('20149', '482', '46', N'Xã Lộc Trì'),
('20152', '482', '46', N'Xã Lộc Tiến'),
('20155', '482', '46', N'Xã Lộc Hòa'),
('20158', '482', '46', N'Xã Xuân Lộc'),
('20161', '482', '46', N'Thị trấn Khe Tre'),
('20164', '482', '46', N'Xã Hương Phú'),
('20167', '482', '46', N'Xã Hương Sơn'),
('20170', '482', '46', N'Xã Hương Lộc'),
('20173', '482', '46', N'Xã Thượng Quảng'),
('20176', '482', '46', N'Xã Hương Hòa'),
('20179', '482', '46', N'Xã Hương Xuân'),
('20182', '482', '46', N'Xã Hương Hữu'),
('20185', '482', '46', N'Xã Thượng Lộ'),
('20188', '482', '46', N'Xã Thượng Long'),
('20191', '482', '46', N'Xã Thượng Nhật'),
('20206', '491', '48', N'Phường Thanh Khê Tây'),
('20207', '491', '48', N'Phường Thanh Khê Đông'),
('20227', '492', '48', N'Phường Thanh Bình'),
('20230', '492', '48', N'Phường Thuận Phước'),
('20236', '492', '48', N'Phường Hải Châu'),
('20242', '492', '48', N'Phường Phước Ninh'),
('20245', '492', '48', N'Phường Hòa Thuận Tây'),
('20254', '492', '48', N'Phường Bình Thuận'),
('20257', '492', '48', N'Phường Hòa Cường Bắc'),
('20258', '492', '48', N'Phường Hòa Cường Nam'),
('20263', '493', '48', N'Phường Thọ Quang'),
('20266', '493', '48', N'Phường Nại Hiên Đông'),
('20269', '493', '48', N'Phường Mân Thái'),
('20272', '493', '48', N'Phường An Hải Bắc'),
('20275', '493', '48', N'Phường Phước Mỹ'),
('20278', '493', '48', N'Phường An Hải Nam'),
('20284', '494', '48', N'Phường Mỹ An'),
('20285', '494', '48', N'Phường Khuê Mỹ'),
('20287', '494', '48', N'Phường Hoà Quý'),
('20290', '494', '48', N'Phường Hoà Hải'),
('20260', '495', '48', N'Phường Khuê Trung'),
('20305', '495', '48', N'Phường Hòa Phát'),
('20306', '495', '48', N'Phường Hòa An'),
('20311', '495', '48', N'Phường Hòa Thọ Tây'),
('20312', '495', '48', N'Phường Hòa Thọ Đông'),
('20314', '495', '48', N'Phường Hòa Xuân'),
('20293', '497', '48', N'Xã Hòa Bắc'),
('20296', '497', '48', N'Xã Hòa Liên'),
('20299', '497', '48', N'Xã Hòa Ninh'),
('20302', '497', '48', N'Xã Hòa Sơn'),
('20308', '497', '48', N'Xã Hòa Nhơn'),
('20317', '497', '48', N'Xã Hòa Phú'),
('20320', '497', '48', N'Xã Hòa Phong'),
('20323', '497', '48', N'Xã Hòa Châu'),
('20326', '497', '48', N'Xã Hòa Tiến'),
('20329', '497', '48', N'Xã Hòa Phước'),
('20332', '497', '48', N'Xã Hòa Khương'),
('20335', '502', '49', N'Phường Tân Thạnh'),
('20341', '502', '49', N'Phường An Mỹ'),
('20344', '502', '49', N'Phường Hòa Hương'),
('20347', '502', '49', N'Phường An Xuân'),
('20350', '502', '49', N'Phường An Sơn'),
('20353', '502', '49', N'Phường Trường Xuân'),
('20356', '502', '49', N'Phường An Phú'),
('20359', '502', '49', N'Xã Tam Thanh'),
('20362', '502', '49', N'Xã Tam Thăng'),
('20371', '502', '49', N'Xã Tam Phú'),
('20375', '502', '49', N'Phường Hoà Thuận'),
('20389', '502', '49', N'Xã Tam Ngọc'),
('20398', '503', '49', N'Phường Minh An'),
('20401', '503', '49', N'Phường Tân An'),
('20404', '503', '49', N'Phường Cẩm Phô'),
('20407', '503', '49', N'Phường Thanh Hà'),
('20410', '503', '49', N'Phường Sơn Phong'),
('20413', '503', '49', N'Phường Cẩm Châu'),
('20416', '503', '49', N'Phường Cửa Đại'),
('20419', '503', '49', N'Phường Cẩm An'),
('20422', '503', '49', N'Xã Cẩm Hà'),
('20425', '503', '49', N'Xã Cẩm Kim'),
('20428', '503', '49', N'Phường Cẩm Nam'),
('20431', '503', '49', N'Xã Cẩm Thanh'),
('20434', '503', '49', N'Xã Tân Hiệp'),
('20437', '504', '49', N'Xã Ch''ơm'),
('20440', '504', '49', N'Xã Ga Ri'),
('20443', '504', '49', N'Xã A Xan'),
('20446', '504', '49', N'Xã Tr''Hy'),
('20449', '504', '49', N'Xã Lăng'),
('20452', '504', '49', N'Xã A Nông'),
('20455', '504', '49', N'Xã A Tiêng'),
('20458', '504', '49', N'Xã Bha Lê'),
('20461', '504', '49', N'Xã A Vương'),
('20464', '504', '49', N'Xã Dang'),
('20467', '505', '49', N'Thị trấn P Rao'),
('20470', '505', '49', N'Xã Tà Lu'),
('20473', '505', '49', N'Xã Sông Kôn'),
('20476', '505', '49', N'Xã Jơ Ngây'),
('20479', '505', '49', N'Xã A Ting'),
('20482', '505', '49', N'Xã Tư'),
('20485', '505', '49', N'Xã Ba'),
('20488', '505', '49', N'Xã A Rooi'),
('20491', '505', '49', N'Xã Za Hung'),
('20494', '505', '49', N'Xã Mà Cooi'),
('20497', '505', '49', N'Xã Ka Dăng'),
('20500', '506', '49', N'Thị trấn Ái Nghĩa'),
('20503', '506', '49', N'Xã Đại Sơn'),
('20506', '506', '49', N'Xã Đại Lãnh'),
('20509', '506', '49', N'Xã Đại Hưng'),
('20512', '506', '49', N'Xã Đại Hồng'),
('20515', '506', '49', N'Xã Đại Đồng'),
('20518', '506', '49', N'Xã Đại Quang'),
('20521', '506', '49', N'Xã Đại Nghĩa'),
('20524', '506', '49', N'Xã Đại Hiệp'),
('20527', '506', '49', N'Xã Đại Thạnh'),
('20530', '506', '49', N'Xã Đại Chánh'),
('20533', '506', '49', N'Xã Đại Tân'),
('20536', '506', '49', N'Xã Đại Phong'),
('20539', '506', '49', N'Xã Đại Minh'),
('20542', '506', '49', N'Xã Đại Thắng'),
('20545', '506', '49', N'Xã Đại Cường'),
('20547', '506', '49', N'Xã Đại An'),
('20548', '506', '49', N'Xã Đại Hòa'),
('20551', '507', '49', N'Phường Vĩnh Điện')
) AS src ([Code], [DistrictCode], [ProvinceCode], [Name])
INNER JOIN [dbo].[VnDistrict] d ON d.[Code] = src.[DistrictCode]
INNER JOIN [dbo].[VnProvince] p ON p.[Id] = d.[ProvinceId] AND p.[Code] = src.[ProvinceCode]
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[VnWard] w WHERE w.[Code] = src.[Code])
  AND NOT EXISTS (SELECT 1 FROM [dbo].[VnWard] w WHERE w.[DistrictId] = d.[Id] AND w.[Name] = src.[Name]);
GO

-- Thêm mới: Chèn Phường/Xã còn thiếu vào đúng Quận/Huyện và Tỉnh/Thành phố, không ghi đè dữ liệu cũ.
INSERT INTO [dbo].[VnWard] ([DistrictId], [Code], [Name])
SELECT d.[Id], src.[Code], src.[Name]
FROM (VALUES
('20554', '507', '49', N'Xã Điện Tiến'),
('20557', '507', '49', N'Xã Điện Hòa'),
('20560', '507', '49', N'Phường Điện Thắng Bắc'),
('20561', '507', '49', N'Phường Điện Thắng Trung'),
('20562', '507', '49', N'Phường Điện Thắng Nam'),
('20563', '507', '49', N'Phường Điện Ngọc'),
('20566', '507', '49', N'Xã Điện Hồng'),
('20569', '507', '49', N'Xã Điện Thọ'),
('20572', '507', '49', N'Xã Điện Phước'),
('20575', '507', '49', N'Phường Điện An'),
('20578', '507', '49', N'Phường Điện Nam Bắc'),
('20579', '507', '49', N'Phường Điện Nam Trung'),
('20580', '507', '49', N'Phường Điện Nam Đông'),
('20581', '507', '49', N'Phường Điện Dương'),
('20584', '507', '49', N'Xã Điện Quang'),
('20587', '507', '49', N'Xã Điện Trung'),
('20590', '507', '49', N'Xã Điện Phong'),
('20593', '507', '49', N'Phường Điện Minh'),
('20596', '507', '49', N'Phường Điện Phương'),
('20599', '508', '49', N'Thị trấn Nam Phước'),
('20605', '508', '49', N'Xã Duy Phú'),
('20608', '508', '49', N'Xã Duy Tân'),
('20611', '508', '49', N'Xã Duy Hòa'),
('20614', '508', '49', N'Xã Duy Châu'),
('20617', '508', '49', N'Xã Duy Trinh'),
('20620', '508', '49', N'Xã Duy Sơn'),
('20623', '508', '49', N'Xã Duy Trung'),
('20626', '508', '49', N'Xã Duy Phước'),
('20629', '508', '49', N'Xã Duy Thành'),
('20632', '508', '49', N'Xã Duy Vinh'),
('20635', '508', '49', N'Xã Duy Nghĩa'),
('20638', '508', '49', N'Xã Duy Hải'),
('20641', '509', '49', N'Thị trấn Đông Phú'),
('20644', '509', '49', N'Xã Quế Xuân 1'),
('20647', '509', '49', N'Xã Quế Xuân 2'),
('20650', '509', '49', N'Xã Quế Phú'),
('20651', '509', '49', N'Thị trấn Hương An'),
('20656', '509', '49', N'Thị trấn Trung Phước'),
('20659', '509', '49', N'Xã Quế Hiệp'),
('20662', '509', '49', N'Xã Quế Thuận'),
('20665', '509', '49', N'Xã Quế Mỹ'),
('20668', '509', '49', N'Xã Ninh Phước'),
('20669', '509', '49', N'Xã Phước Ninh'),
('20671', '509', '49', N'Xã Quế Lộc'),
('20674', '509', '49', N'Xã Quế Phước'),
('20677', '509', '49', N'Xã Quế Long'),
('20680', '509', '49', N'Xã Quế Châu'),
('20683', '509', '49', N'Xã Quế Phong'),
('20686', '509', '49', N'Xã Quế An'),
('20689', '509', '49', N'Xã Quế Minh'),
('20692', '509', '49', N'Xã Quế Lâm'),
('20695', '510', '49', N'Thị trấn Thạnh Mỹ'),
('20698', '510', '49', N'Xã Laêê'),
('20699', '510', '49', N'Xã Chơ Chun'),
('20701', '510', '49', N'Xã Zuôich'),
('20702', '510', '49', N'Xã Tà Pơơ'),
('20704', '510', '49', N'Xã La Dêê'),
('20705', '510', '49', N'Xã Đắc Tôi'),
('20707', '510', '49', N'Xã Chà Vàl'),
('20710', '510', '49', N'Xã Tà Bhinh'),
('20713', '510', '49', N'Xã Cà Dy'),
('20716', '510', '49', N'Xã Đắc Pre'),
('20719', '510', '49', N'Xã Đắc Pring'),
('20722', '511', '49', N'Thị trấn Khâm Đức'),
('20725', '511', '49', N'Xã Phước Xuân'),
('20728', '511', '49', N'Xã Phước Hiệp'),
('20729', '511', '49', N'Xã Phước Hoà'),
('20731', '511', '49', N'Xã Phước Đức'),
('20734', '511', '49', N'Xã Phước Năng'),
('20737', '511', '49', N'Xã Phước Mỹ'),
('20740', '511', '49', N'Xã Phước Chánh'),
('20743', '511', '49', N'Xã Phước Công'),
('20746', '511', '49', N'Xã Phước Kim'),
('20749', '511', '49', N'Xã Phước Lộc'),
('20752', '511', '49', N'Xã Phước Thành'),
('20758', '512', '49', N'Xã Quế Tân'),
('20764', '512', '49', N'Xã Quế Thọ'),
('20767', '512', '49', N'Xã Bình Lâm'),
('20770', '512', '49', N'Xã Sông Trà'),
('20773', '512', '49', N'Xã Phước Trà'),
('20776', '512', '49', N'Xã Phước Gia'),
('20779', '512', '49', N'Thị trấn Tân Bình'),
('20782', '512', '49', N'Xã Quế Lưu'),
('20785', '512', '49', N'Xã Thăng Phước'),
('20788', '512', '49', N'Xã Bình Sơn'),
('20791', '513', '49', N'Thị trấn Hà Lam'),
('20794', '513', '49', N'Xã Bình Dương'),
('20797', '513', '49', N'Xã Bình Giang'),
('20800', '513', '49', N'Xã Bình Nguyên'),
('20803', '513', '49', N'Xã Bình Phục'),
('20806', '513', '49', N'Xã Bình Triều'),
('20809', '513', '49', N'Xã Bình Đào'),
('20812', '513', '49', N'Xã Bình Minh'),
('20815', '513', '49', N'Xã Bình Lãnh'),
('20818', '513', '49', N'Xã Bình Trị'),
('20821', '513', '49', N'Xã Bình Định'),
('20824', '513', '49', N'Xã Bình Quý'),
('20827', '513', '49', N'Xã Bình Phú'),
('20833', '513', '49', N'Xã Bình Tú'),
('20836', '513', '49', N'Xã Bình Sa'),
('20839', '513', '49', N'Xã Bình Hải'),
('20842', '513', '49', N'Xã Bình Quế'),
('20845', '513', '49', N'Xã Bình An'),
('20848', '513', '49', N'Xã Bình Trung'),
('20851', '513', '49', N'Xã Bình Nam'),
('20854', '514', '49', N'Thị trấn Tiên Kỳ'),
('20857', '514', '49', N'Xã Tiên Sơn'),
('20860', '514', '49', N'Xã Tiên Hà'),
('20866', '514', '49', N'Xã Tiên Châu'),
('20869', '514', '49', N'Xã Tiên Lãnh'),
('20872', '514', '49', N'Xã Tiên Ngọc'),
('20875', '514', '49', N'Xã Tiên Hiệp'),
('20878', '514', '49', N'Xã Tiên Cảnh'),
('20881', '514', '49', N'Xã Tiên Mỹ'),
('20884', '514', '49', N'Xã Tiên Phong'),
('20887', '514', '49', N'Xã Tiên Thọ'),
('20890', '514', '49', N'Xã Tiên An'),
('20893', '514', '49', N'Xã Tiên Lộc'),
('20896', '514', '49', N'Xã Tiên Lập'),
('20899', '515', '49', N'Thị trấn Trà My'),
('20900', '515', '49', N'Xã Trà Sơn'),
('20902', '515', '49', N'Xã Trà Kót'),
('20905', '515', '49', N'Xã Trà Nú'),
('20908', '515', '49', N'Xã Trà Đông'),
('20911', '515', '49', N'Xã Trà Dương'),
('20914', '515', '49', N'Xã Trà Giang'),
('20917', '515', '49', N'Xã Trà Bui'),
('20920', '515', '49', N'Xã Trà Đốc'),
('20923', '515', '49', N'Xã Trà Tân'),
('20926', '515', '49', N'Xã Trà Giác'),
('20929', '515', '49', N'Xã Trà Giáp'),
('20932', '515', '49', N'Xã Trà Ka'),
('20935', '516', '49', N'Xã Trà Leng'),
('20938', '516', '49', N'Xã Trà Dơn'),
('20941', '516', '49', N'Xã Trà Tập'),
('20944', '516', '49', N'Xã Trà Mai'),
('20947', '516', '49', N'Xã Trà Cang'),
('20950', '516', '49', N'Xã Trà Linh'),
('20953', '516', '49', N'Xã Trà Nam'),
('20956', '516', '49', N'Xã Trà Don'),
('20959', '516', '49', N'Xã Trà Vân'),
('20962', '516', '49', N'Xã Trà Vinh'),
('20965', '517', '49', N'Thị trấn Núi Thành'),
('20968', '517', '49', N'Xã Tam Xuân I'),
('20971', '517', '49', N'Xã Tam Xuân II'),
('20974', '517', '49', N'Xã Tam Tiến'),
('20977', '517', '49', N'Xã Tam Sơn'),
('20980', '517', '49', N'Xã Tam Thạnh'),
('20983', '517', '49', N'Xã Tam Anh Bắc'),
('20984', '517', '49', N'Xã Tam Anh Nam'),
('20986', '517', '49', N'Xã Tam Hòa'),
('20989', '517', '49', N'Xã Tam Hiệp'),
('20992', '517', '49', N'Xã Tam Hải'),
('20995', '517', '49', N'Xã Tam Giang'),
('20998', '517', '49', N'Xã Tam Quang'),
('21001', '517', '49', N'Xã Tam Nghĩa'),
('21004', '517', '49', N'Xã Tam Mỹ Tây'),
('21005', '517', '49', N'Xã Tam Mỹ Đông'),
('21007', '517', '49', N'Xã Tam Trà'),
('20364', '518', '49', N'Thị trấn Phú Thịnh'),
('20365', '518', '49', N'Xã Tam Thành'),
('20368', '518', '49', N'Xã Tam An'),
('20374', '518', '49', N'Xã Tam Đàn'),
('20377', '518', '49', N'Xã Tam Lộc'),
('20380', '518', '49', N'Xã Tam Phước'),
('20386', '518', '49', N'Xã Tam Thái'),
('20387', '518', '49', N'Xã Tam Đại'),
('20392', '518', '49', N'Xã Tam Dân'),
('20395', '518', '49', N'Xã Tam Lãnh'),
('21010', '522', '51', N'Phường Lê Hồng Phong'),
('21013', '522', '51', N'Phường Trần Phú'),
('21016', '522', '51', N'Phường Quảng Phú'),
('21019', '522', '51', N'Phường Nghĩa Chánh'),
('21022', '522', '51', N'Phường Trần Hưng Đạo'),
('21025', '522', '51', N'Phường Nguyễn Nghiêm'),
('21028', '522', '51', N'Phường Nghĩa Lộ'),
('21031', '522', '51', N'Phường Chánh Lộ'),
('21034', '522', '51', N'Xã Nghĩa Dũng'),
('21037', '522', '51', N'Xã Nghĩa Dõng'),
('21172', '522', '51', N'Phường Trương Quang Trọng'),
('21187', '522', '51', N'Xã Tịnh Hòa'),
('21190', '522', '51', N'Xã Tịnh Kỳ'),
('21199', '522', '51', N'Xã Tịnh Thiện'),
('21202', '522', '51', N'Xã Tịnh Ấn Đông'),
('21208', '522', '51', N'Xã Tịnh Châu'),
('21211', '522', '51', N'Xã Tịnh Khê'),
('21214', '522', '51', N'Xã Tịnh Long'),
('21223', '522', '51', N'Xã Tịnh Ấn Tây'),
('21232', '522', '51', N'Xã Tịnh An'),
('21256', '522', '51', N'Xã Nghĩa Hà'),
('21262', '522', '51', N'Xã An Phú'),
('21040', '524', '51', N'Thị trấn Châu Ổ'),
('21043', '524', '51', N'Xã Bình Thuận'),
('21046', '524', '51', N'Xã Bình Thạnh'),
('21049', '524', '51', N'Xã Bình Đông'),
('21052', '524', '51', N'Xã Bình Chánh'),
('21055', '524', '51', N'Xã Bình Nguyên'),
('21058', '524', '51', N'Xã Bình Khương'),
('21061', '524', '51', N'Xã Bình Trị'),
('21064', '524', '51', N'Xã Bình An'),
('21067', '524', '51', N'Xã Bình Hải'),
('21070', '524', '51', N'Xã Bình Dương'),
('21073', '524', '51', N'Xã Bình Phước'),
('21079', '524', '51', N'Xã Bình Hòa'),
('21082', '524', '51', N'Xã Bình Trung'),
('21085', '524', '51', N'Xã Bình Minh'),
('21088', '524', '51', N'Xã Bình Long'),
('21091', '524', '51', N'Xã Bình Thanh'),
('21100', '524', '51', N'Xã Bình Chương'),
('21103', '524', '51', N'Xã Bình Hiệp'),
('21106', '524', '51', N'Xã Bình Mỹ'),
('21109', '524', '51', N'Xã Bình Tân Phú'),
('21112', '524', '51', N'Xã Bình Châu'),
('21115', '525', '51', N'Thị trấn Trà Xuân'),
('21118', '525', '51', N'Xã Trà Giang'),
('21121', '525', '51', N'Xã Trà Thủy'),
('21124', '525', '51', N'Xã Trà Hiệp'),
('21127', '525', '51', N'Xã Trà Bình'),
('21130', '525', '51', N'Xã Trà Phú'),
('21133', '525', '51', N'Xã Trà Lâm'),
('21136', '525', '51', N'Xã Trà Tân'),
('21139', '525', '51', N'Xã Trà Sơn'),
('21142', '525', '51', N'Xã Trà Bùi'),
('21145', '525', '51', N'Xã Trà Thanh'),
('21148', '525', '51', N'Xã Sơn Trà'),
('21154', '525', '51', N'Xã Trà Phong'),
('21157', '525', '51', N'Xã Hương Trà'),
('21163', '525', '51', N'Xã Trà Xinh'),
('21166', '525', '51', N'Xã Trà Tây'),
('21175', '527', '51', N'Xã Tịnh Thọ'),
('21178', '527', '51', N'Xã Tịnh Trà'),
('21181', '527', '51', N'Xã Tịnh Phong'),
('21184', '527', '51', N'Xã Tịnh Hiệp'),
('21193', '527', '51', N'Xã Tịnh Bình'),
('21196', '527', '51', N'Xã Tịnh Đông'),
('21205', '527', '51', N'Xã Tịnh Bắc'),
('21217', '527', '51', N'Xã Tịnh Sơn'),
('21220', '527', '51', N'Thị trấn Tịnh Hà'),
('21226', '527', '51', N'Xã Tịnh Giang'),
('21229', '527', '51', N'Xã Tịnh Minh'),
('21235', '528', '51', N'Thị trấn La Hà'),
('21238', '528', '51', N'Thị trấn Sông Vệ'),
('21241', '528', '51', N'Xã Nghĩa Lâm'),
('21244', '528', '51', N'Xã Nghĩa Thắng'),
('21247', '528', '51', N'Xã Nghĩa Thuận'),
('21250', '528', '51', N'Xã Nghĩa Kỳ'),
('21259', '528', '51', N'Xã Nghĩa Sơn'),
('21268', '528', '51', N'Xã Nghĩa Hòa'),
('21271', '528', '51', N'Xã Nghĩa Điền'),
('21274', '528', '51', N'Xã Nghĩa Thương'),
('21277', '528', '51', N'Xã Nghĩa Trung'),
('21280', '528', '51', N'Xã Nghĩa Hiệp'),
('21283', '528', '51', N'Xã Nghĩa Phương'),
('21289', '529', '51', N'Thị trấn Di Lăng'),
('21292', '529', '51', N'Xã Sơn Hạ'),
('21295', '529', '51', N'Xã Sơn Thành'),
('21298', '529', '51', N'Xã Sơn Nham'),
('21301', '529', '51', N'Xã Sơn Bao'),
('21304', '529', '51', N'Xã Sơn Linh'),
('21307', '529', '51', N'Xã Sơn Giang'),
('21310', '529', '51', N'Xã Sơn Trung'),
('21313', '529', '51', N'Xã Sơn Thượng'),
('21316', '529', '51', N'Xã Sơn Cao'),
('21319', '529', '51', N'Xã Sơn Hải'),
('21322', '529', '51', N'Xã Sơn Thủy'),
('21325', '529', '51', N'Xã Sơn Kỳ'),
('21328', '529', '51', N'Xã Sơn Ba'),
('21331', '530', '51', N'Xã Sơn Bua'),
('21334', '530', '51', N'Xã Sơn Mùa'),
('21335', '530', '51', N'Xã Sơn Liên'),
('21337', '530', '51', N'Xã Sơn Tân'),
('21338', '530', '51', N'Xã Sơn Màu'),
('21340', '530', '51', N'Xã Sơn Dung'),
('21341', '530', '51', N'Xã Sơn Long'),
('21343', '530', '51', N'Xã Sơn Tinh'),
('21346', '530', '51', N'Xã Sơn Lập'),
('21349', '531', '51', N'Xã Long Sơn'),
('21352', '531', '51', N'Xã Long Mai'),
('21355', '531', '51', N'Xã Thanh An'),
('21358', '531', '51', N'Xã Long Môn'),
('21361', '531', '51', N'Xã Long Hiệp'),
('21364', '532', '51', N'Thị trấn Chợ Chùa'),
('21367', '532', '51', N'Xã Hành Thuận'),
('21370', '532', '51', N'Xã Hành Dũng'),
('21373', '532', '51', N'Xã Hành Trung'),
('21376', '532', '51', N'Xã Hành Nhân'),
('21379', '532', '51', N'Xã Hành Đức'),
('21382', '532', '51', N'Xã Hành Minh'),
('21385', '532', '51', N'Xã Hành Phước'),
('21388', '532', '51', N'Xã Hành Thiện'),
('21391', '532', '51', N'Xã Hành Thịnh'),
('21394', '532', '51', N'Xã Hành Tín Tây'),
('21397', '532', '51', N'Xã Hành Tín Đông'),
('21400', '533', '51', N'Thị trấn Mộ Đức'),
('21406', '533', '51', N'Xã Thắng Lợi'),
('21409', '533', '51', N'Xã Đức Nhuận'),
('21412', '533', '51', N'Xã Đức Chánh'),
('21415', '533', '51', N'Xã Đức Hiệp'),
('21418', '533', '51', N'Xã Đức Minh'),
('21421', '533', '51', N'Xã Đức Thạnh'),
('21424', '533', '51', N'Xã Đức Hòa'),
('21427', '533', '51', N'Xã Đức Tân'),
('21430', '533', '51', N'Xã Đức Phú'),
('21433', '533', '51', N'Xã Đức Phong'),
('21436', '533', '51', N'Xã Đức Lân'),
('21439', '534', '51', N'Phường Nguyễn Nghiêm'),
('21442', '534', '51', N'Xã Phổ An'),
('21445', '534', '51', N'Xã Phổ Phong'),
('21448', '534', '51', N'Xã Phổ Thuận'),
('21451', '534', '51', N'Phường Phổ Văn'),
('21454', '534', '51', N'Phường Phổ Quang'),
('21457', '534', '51', N'Xã Phổ Nhơn'),
('21460', '534', '51', N'Phường Phổ Ninh'),
('21463', '534', '51', N'Phường Phổ Minh'),
('21466', '534', '51', N'Phường Phổ Vinh'),
('21469', '534', '51', N'Phường Phổ Hòa'),
('21472', '534', '51', N'Xã Phổ Cường'),
('21475', '534', '51', N'Xã Phổ Khánh'),
('21478', '534', '51', N'Phường Phổ Thạnh'),
('21481', '534', '51', N'Xã Phổ Châu'),
('21484', '535', '51', N'Thị trấn Ba Tơ'),
('21487', '535', '51', N'Xã Ba Điền'),
('21490', '535', '51', N'Xã Ba Vinh'),
('21493', '535', '51', N'Xã Ba Thành'),
('21496', '535', '51', N'Xã Ba Động'),
('21499', '535', '51', N'Xã Ba Dinh'),
('21500', '535', '51', N'Xã Ba Giang'),
('21502', '535', '51', N'Xã Ba Liên'),
('21505', '535', '51', N'Xã Ba Ngạc'),
('21508', '535', '51', N'Xã Ba Khâm'),
('21511', '535', '51', N'Xã Ba Cung'),
('21517', '535', '51', N'Xã Ba Tiêu'),
('21520', '535', '51', N'Xã Ba Trang'),
('21523', '535', '51', N'Xã Ba Tô'),
('21526', '535', '51', N'Xã Ba Bích'),
('21529', '535', '51', N'Xã Ba Vì'),
('21532', '535', '51', N'Xã Ba Lế'),
('21535', '535', '51', N'Xã Ba Nam'),
('21538', '535', '51', N'Xã Ba Xa'),
('21550', '540', '52', N'Phường Nhơn Bình'),
('21553', '540', '52', N'Phường Nhơn Phú'),
('21556', '540', '52', N'Phường Đống Đa'),
('21559', '540', '52', N'Phường Trần Quang Diệu'),
('21562', '540', '52', N'Phường Hải Cảng'),
('21565', '540', '52', N'Phường Quang Trung'),
('21577', '540', '52', N'Phường Ngô Mây'),
('21580', '540', '52', N'Phường Trần Phú'),
('21583', '540', '52', N'Phường Thị Nại'),
('21589', '540', '52', N'Phường Bùi Thị Xuân'),
('21592', '540', '52', N'Phường Nguyễn Văn Cừ'),
('21595', '540', '52', N'Phường Ghềnh Ráng'),
('21598', '540', '52', N'Xã Nhơn Lý'),
('21601', '540', '52', N'Xã Nhơn Hội'),
('21604', '540', '52', N'Xã Nhơn Hải'),
('21607', '540', '52', N'Xã Nhơn Châu'),
('21991', '540', '52', N'Xã Phước Mỹ'),
('21609', '542', '52', N'Thị trấn An Lão'),
('21610', '542', '52', N'Xã An Hưng'),
('21613', '542', '52', N'Xã An Trung'),
('21616', '542', '52', N'Xã An Dũng'),
('21619', '542', '52', N'Xã An Vinh'),
('21622', '542', '52', N'Xã An Toàn'),
('21625', '542', '52', N'Xã An Tân'),
('21628', '542', '52', N'Xã An Hòa'),
('21631', '542', '52', N'Xã An Quang'),
('21634', '542', '52', N'Xã An Nghĩa'),
('21637', '543', '52', N'Phường Tam Quan'),
('21640', '543', '52', N'Phường Bồng Sơn'),
('21643', '543', '52', N'Xã Hoài Sơn'),
('21646', '543', '52', N'Xã Hoài Châu Bắc'),
('21649', '543', '52', N'Xã Hoài Châu'),
('21652', '543', '52', N'Xã Hoài Phú'),
('21655', '543', '52', N'Phường Tam Quan Bắc'),
('21658', '543', '52', N'Phường Tam Quan Nam'),
('21661', '543', '52', N'Phường Hoài Hảo'),
('21664', '543', '52', N'Phường Hoài Thanh Tây'),
('21667', '543', '52', N'Phường Hoài Thanh'),
('21670', '543', '52', N'Phường Hoài Hương'),
('21673', '543', '52', N'Phường Hoài Tân'),
('21676', '543', '52', N'Xã Hoài Hải'),
('21679', '543', '52', N'Phường Hoài Xuân'),
('21682', '543', '52', N'Xã Hoài Mỹ'),
('21685', '543', '52', N'Phường Hoài Đức'),
('21688', '544', '52', N'Thị trấn Tăng Bạt Hổ'),
('21690', '544', '52', N'Xã Ân Hảo Tây'),
('21691', '544', '52', N'Xã Ân Hảo Đông'),
('21694', '544', '52', N'Xã Ân Sơn'),
('21697', '544', '52', N'Xã Ân Mỹ'),
('21700', '544', '52', N'Xã Đak Mang'),
('21703', '544', '52', N'Xã Ân Tín'),
('21706', '544', '52', N'Xã Ân Thạnh'),
('21709', '544', '52', N'Xã Ân Phong'),
('21712', '544', '52', N'Xã Ân Đức'),
('21715', '544', '52', N'Xã Ân Hữu'),
('21718', '544', '52', N'Xã Bok Tới'),
('21721', '544', '52', N'Xã Ân Tường Tây'),
('21724', '544', '52', N'Xã Ân Tường Đông'),
('21727', '544', '52', N'Xã Ân Nghĩa'),
('21730', '545', '52', N'Thị trấn Phù Mỹ'),
('21733', '545', '52', N'Thị trấn Bình Dương'),
('21736', '545', '52', N'Xã Mỹ Đức'),
('21739', '545', '52', N'Xã Mỹ Châu'),
('21742', '545', '52', N'Xã Mỹ Thắng'),
('21745', '545', '52', N'Xã Mỹ Lộc'),
('21748', '545', '52', N'Xã Mỹ Lợi'),
('21751', '545', '52', N'Xã Mỹ An'),
('21754', '545', '52', N'Xã Mỹ Phong'),
('21757', '545', '52', N'Xã Mỹ Trinh'),
('21760', '545', '52', N'Xã Mỹ Thọ'),
('21763', '545', '52', N'Xã Mỹ Hòa'),
('21766', '545', '52', N'Xã Mỹ Thành'),
('21769', '545', '52', N'Xã Mỹ Chánh'),
('21772', '545', '52', N'Xã Mỹ Quang'),
('21775', '545', '52', N'Xã Mỹ Hiệp'),
('21778', '545', '52', N'Xã Mỹ Tài'),
('21781', '545', '52', N'Xã Mỹ Cát'),
('21784', '545', '52', N'Xã Mỹ Chánh Tây'),
('21786', '546', '52', N'Thị trấn Vĩnh Thạnh'),
('21787', '546', '52', N'Xã Vĩnh Sơn'),
('21790', '546', '52', N'Xã Vĩnh Kim'),
('21796', '546', '52', N'Xã Vĩnh Hiệp'),
('21799', '546', '52', N'Xã Vĩnh Hảo'),
('21801', '546', '52', N'Xã Vĩnh Hòa'),
('21802', '546', '52', N'Xã Vĩnh Thịnh'),
('21804', '546', '52', N'Xã Vĩnh Thuận'),
('21805', '546', '52', N'Xã Vĩnh Quang'),
('21808', '547', '52', N'Thị trấn Phú Phong'),
('21811', '547', '52', N'Xã Bình Tân'),
('21814', '547', '52', N'Xã Tây Thuận'),
('21817', '547', '52', N'Xã Bình Thuận'),
('21820', '547', '52', N'Xã Tây Giang'),
('21823', '547', '52', N'Xã Bình Thành'),
('21826', '547', '52', N'Xã Tây An'),
('21829', '547', '52', N'Xã Bình Hòa'),
('21832', '547', '52', N'Xã Tây Bình'),
('21835', '547', '52', N'Xã Bình Tường'),
('21838', '547', '52', N'Xã Tây Vinh'),
('21841', '547', '52', N'Xã Vĩnh An'),
('21844', '547', '52', N'Xã Tây Xuân'),
('21847', '547', '52', N'Xã Bình Nghi'),
('21850', '547', '52', N'Xã Tây Phú'),
('21853', '548', '52', N'Thị trấn Ngô Mây'),
('21856', '548', '52', N'Xã Cát Sơn'),
('21859', '548', '52', N'Xã Cát Minh'),
('21862', '548', '52', N'Thị trấn Cát Khánh'),
('21865', '548', '52', N'Xã Cát Tài'),
('21868', '548', '52', N'Xã Cát Lâm'),
('21871', '548', '52', N'Xã Cát Hanh'),
('21874', '548', '52', N'Xã Cát Thành'),
('21877', '548', '52', N'Xã Cát Trinh'),
('21880', '548', '52', N'Xã Cát Hải'),
('21883', '548', '52', N'Xã Cát Hiệp'),
('21886', '548', '52', N'Xã Cát Nhơn'),
('21889', '548', '52', N'Xã Cát Hưng'),
('21892', '548', '52', N'Xã Cát Tường'),
('21895', '548', '52', N'Xã Cát Tân'),
('21898', '548', '52', N'Thị trấn Cát Tiến'),
('21901', '548', '52', N'Xã Cát Thắng'),
('21904', '548', '52', N'Xã Cát Chánh'),
('21907', '549', '52', N'Phường Bình Định'),
('21910', '549', '52', N'Phường Đập Đá'),
('21913', '549', '52', N'Xã Nhơn Mỹ'),
('21916', '549', '52', N'Phường Nhơn Thành'),
('21919', '549', '52', N'Xã Nhơn Hạnh'),
('21922', '549', '52', N'Xã Nhơn Hậu'),
('21925', '549', '52', N'Xã Nhơn Phong'),
('21928', '549', '52', N'Xã Nhơn An'),
('21931', '549', '52', N'Xã Nhơn Phúc'),
('21934', '549', '52', N'Phường Nhơn Hưng'),
('21937', '549', '52', N'Xã Nhơn Khánh'),
('21940', '549', '52', N'Xã Nhơn Lộc'),
('21943', '549', '52', N'Phường Nhơn Hoà'),
('21946', '549', '52', N'Xã Nhơn Tân'),
('21949', '549', '52', N'Xã Nhơn Thọ'),
('21952', '550', '52', N'Thị trấn Tuy Phước'),
('21955', '550', '52', N'Thị trấn Diêu Trì'),
('21958', '550', '52', N'Xã Phước Thắng'),
('21961', '550', '52', N'Xã Phước Hưng'),
('21964', '550', '52', N'Xã Phước Quang'),
('21967', '550', '52', N'Xã Phước Hòa'),
('21970', '550', '52', N'Xã Phước Sơn'),
('21973', '550', '52', N'Xã Phước Hiệp'),
('21976', '550', '52', N'Xã Phước Lộc'),
('21979', '550', '52', N'Xã Phước Nghĩa'),
('21982', '550', '52', N'Xã Phước Thuận'),
('21985', '550', '52', N'Xã Phước An'),
('21988', '550', '52', N'Xã Phước Thành'),
('21994', '551', '52', N'Thị trấn Vân Canh'),
('21997', '551', '52', N'Xã Canh Liên'),
('22000', '551', '52', N'Xã Canh Hiệp'),
('22003', '551', '52', N'Xã Canh Vinh'),
('22006', '551', '52', N'Xã Canh Hiển'),
('22009', '551', '52', N'Xã Canh Thuận'),
('22012', '551', '52', N'Xã Canh Hòa'),
('22015', '555', '54', N'Phường 1'),
('22018', '555', '54', N'Phường 2'),
('22024', '555', '54', N'Phường 9'),
('22030', '555', '54', N'Phường 4'),
('22033', '555', '54', N'Phường 5'),
('22036', '555', '54', N'Phường 7')
) AS src ([Code], [DistrictCode], [ProvinceCode], [Name])
INNER JOIN [dbo].[VnDistrict] d ON d.[Code] = src.[DistrictCode]
INNER JOIN [dbo].[VnProvince] p ON p.[Id] = d.[ProvinceId] AND p.[Code] = src.[ProvinceCode]
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[VnWard] w WHERE w.[Code] = src.[Code])
  AND NOT EXISTS (SELECT 1 FROM [dbo].[VnWard] w WHERE w.[DistrictId] = d.[Id] AND w.[Name] = src.[Name]);
GO

-- Thêm mới: Chèn Phường/Xã còn thiếu vào đúng Quận/Huyện và Tỉnh/Thành phố, không ghi đè dữ liệu cũ.
INSERT INTO [dbo].[VnWard] ([DistrictId], [Code], [Name])
SELECT d.[Id], src.[Code], src.[Name]
FROM (VALUES
('22040', '555', '54', N'Phường Phú Thạnh'),
('22041', '555', '54', N'Phường Phú Đông'),
('22042', '555', '54', N'Xã Hòa Kiến'),
('22045', '555', '54', N'Xã Bình Kiến'),
('22162', '555', '54', N'Xã An Phú'),
('22240', '555', '54', N'Phường Phú Lâm'),
('22051', '557', '54', N'Phường Xuân Phú'),
('22052', '557', '54', N'Xã Xuân Lâm'),
('22053', '557', '54', N'Phường Xuân Thành'),
('22054', '557', '54', N'Xã Xuân Hải'),
('22057', '557', '54', N'Xã Xuân Lộc'),
('22060', '557', '54', N'Xã Xuân Bình'),
('22066', '557', '54', N'Xã Xuân Cảnh'),
('22069', '557', '54', N'Xã Xuân Thịnh'),
('22072', '557', '54', N'Xã Xuân Phương'),
('22073', '557', '54', N'Phường Xuân Yên'),
('22075', '557', '54', N'Xã Xuân Thọ 1'),
('22076', '557', '54', N'Phường Xuân Đài'),
('22078', '557', '54', N'Xã Xuân Thọ 2'),
('22081', '558', '54', N'Thị trấn La Hai'),
('22084', '558', '54', N'Xã Đa Lộc'),
('22087', '558', '54', N'Xã Phú Mỡ'),
('22090', '558', '54', N'Xã Xuân Lãnh'),
('22093', '558', '54', N'Xã Xuân Long'),
('22096', '558', '54', N'Xã Xuân Quang 1'),
('22099', '558', '54', N'Xã Xuân Sơn Bắc'),
('22102', '558', '54', N'Xã Xuân Quang 2'),
('22105', '558', '54', N'Xã Xuân Sơn Nam'),
('22108', '558', '54', N'Xã Xuân Quang 3'),
('22111', '558', '54', N'Xã Xuân Phước'),
('22114', '559', '54', N'Thị trấn Chí Thạnh'),
('22117', '559', '54', N'Xã An Dân'),
('22120', '559', '54', N'Xã An Ninh Tây'),
('22123', '559', '54', N'Xã An Ninh Đông'),
('22126', '559', '54', N'Xã An Thạch'),
('22129', '559', '54', N'Xã An Định'),
('22132', '559', '54', N'Xã An Nghiệp'),
('22138', '559', '54', N'Xã An Cư'),
('22141', '559', '54', N'Xã An Xuân'),
('22144', '559', '54', N'Xã An Lĩnh'),
('22147', '559', '54', N'Xã An Hòa Hải'),
('22150', '559', '54', N'Xã An Hiệp'),
('22153', '559', '54', N'Xã An Mỹ'),
('22156', '559', '54', N'Xã An Chấn'),
('22159', '559', '54', N'Xã An Thọ'),
('22165', '560', '54', N'Thị trấn Củng Sơn'),
('22168', '560', '54', N'Xã Phước Tân'),
('22171', '560', '54', N'Xã Sơn Hội'),
('22174', '560', '54', N'Xã Sơn Định'),
('22177', '560', '54', N'Xã Sơn Long'),
('22180', '560', '54', N'Xã Cà Lúi'),
('22183', '560', '54', N'Xã Sơn Phước'),
('22186', '560', '54', N'Xã Sơn Xuân'),
('22189', '560', '54', N'Xã Sơn Nguyên'),
('22192', '560', '54', N'Xã Eachà Rang'),
('22195', '560', '54', N'Xã Krông Pa'),
('22198', '560', '54', N'Xã Suối Bạc'),
('22201', '560', '54', N'Xã Sơn Hà'),
('22204', '560', '54', N'Xã Suối Trai'),
('22207', '561', '54', N'Thị trấn Hai Riêng'),
('22210', '561', '54', N'Xã Ea Lâm'),
('22213', '561', '54', N'Xã Đức Bình Tây'),
('22216', '561', '54', N'Xã Ea Bá'),
('22219', '561', '54', N'Xã Sơn Giang'),
('22222', '561', '54', N'Xã Đức Bình Đông'),
('22225', '561', '54', N'Xã EaBar'),
('22228', '561', '54', N'Xã EaBia'),
('22231', '561', '54', N'Xã EaTrol'),
('22234', '561', '54', N'Xã Sông Hinh'),
('22237', '561', '54', N'Xã Ealy'),
('22249', '562', '54', N'Xã Sơn Thành Tây'),
('22250', '562', '54', N'Xã Sơn Thành Đông'),
('22252', '562', '54', N'Xã Hòa Bình 1'),
('22255', '562', '54', N'Thị trấn Phú Thứ'),
('22264', '562', '54', N'Xã Hòa Phong'),
('22270', '562', '54', N'Xã Hòa Phú'),
('22273', '562', '54', N'Xã Hòa Tân Tây'),
('22276', '562', '54', N'Xã Hòa Đồng'),
('22285', '562', '54', N'Xã Hòa Mỹ Đông'),
('22288', '562', '54', N'Xã Hòa Mỹ Tây'),
('22294', '562', '54', N'Xã Hòa Thịnh'),
('22303', '563', '54', N'Xã Hòa Quang Bắc'),
('22306', '563', '54', N'Xã Hòa Quang Nam'),
('22309', '563', '54', N'Xã Hòa Hội'),
('22312', '563', '54', N'Xã Hòa Trị'),
('22315', '563', '54', N'Xã Hòa An'),
('22318', '563', '54', N'Xã Hòa Định Đông'),
('22319', '563', '54', N'Thị trấn Phú Hoà'),
('22321', '563', '54', N'Xã Hòa Định Tây'),
('22324', '563', '54', N'Xã Hòa Thắng'),
('22243', '564', '54', N'Xã Hòa Thành'),
('22246', '564', '54', N'Phường Hòa Hiệp Bắc'),
('22258', '564', '54', N'Phường Hoà Vinh'),
('22261', '564', '54', N'Phường Hoà Hiệp Trung'),
('22267', '564', '54', N'Xã Hòa Tân Đông'),
('22279', '564', '54', N'Phường Hòa Xuân Tây'),
('22282', '564', '54', N'Phường Hòa Hiệp Nam'),
('22291', '564', '54', N'Xã Hòa Xuân Đông'),
('22297', '564', '54', N'Xã Hòa Tâm'),
('22300', '564', '54', N'Xã Hòa Xuân Nam'),
('22327', '568', '56', N'Phường Vĩnh Hòa'),
('22330', '568', '56', N'Phường Vĩnh Hải'),
('22333', '568', '56', N'Phường Vĩnh Phước'),
('22336', '568', '56', N'Phường Ngọc Hiệp'),
('22339', '568', '56', N'Phường Vĩnh Thọ'),
('22348', '568', '56', N'Phường Vạn Thạnh'),
('22351', '568', '56', N'Phường Phương Sài'),
('22357', '568', '56', N'Phường Phước Hải'),
('22363', '568', '56', N'Phường Lộc Thọ'),
('22366', '568', '56', N'Phường Tân Tiến'),
('22372', '568', '56', N'Phường Phước Hòa'),
('22375', '568', '56', N'Phường Vĩnh Nguyên'),
('22378', '568', '56', N'Phường Phước Long'),
('22381', '568', '56', N'Phường Vĩnh Trường'),
('22384', '568', '56', N'Xã Vĩnh Lương'),
('22387', '568', '56', N'Xã Vĩnh Phương'),
('22390', '568', '56', N'Xã Vĩnh Ngọc'),
('22393', '568', '56', N'Xã Vĩnh Thạnh'),
('22396', '568', '56', N'Xã Vĩnh Trung'),
('22399', '568', '56', N'Xã Vĩnh Hiệp'),
('22402', '568', '56', N'Xã Vĩnh Thái'),
('22405', '568', '56', N'Xã Phước Đồng'),
('22408', '569', '56', N'Phường Cam Nghĩa'),
('22411', '569', '56', N'Phường Cam Phúc Bắc'),
('22414', '569', '56', N'Phường Cam Phúc Nam'),
('22417', '569', '56', N'Phường Cam Lộc'),
('22420', '569', '56', N'Phường Cam Phú'),
('22423', '569', '56', N'Phường Ba Ngòi'),
('22426', '569', '56', N'Phường Cam Thuận'),
('22429', '569', '56', N'Phường Cam Lợi'),
('22432', '569', '56', N'Phường Cam Linh'),
('22468', '569', '56', N'Xã Cam Thành Nam'),
('22474', '569', '56', N'Xã Cam Phước Đông'),
('22477', '569', '56', N'Xã Cam Thịnh Tây'),
('22480', '569', '56', N'Xã Cam Thịnh Đông'),
('22483', '569', '56', N'Xã Cam Lập'),
('22486', '569', '56', N'Xã Cam Bình'),
('22435', '570', '56', N'Xã Cam Tân'),
('22438', '570', '56', N'Xã Cam Hòa'),
('22441', '570', '56', N'Xã Cam Hải Đông'),
('22444', '570', '56', N'Xã Cam Hải Tây'),
('22447', '570', '56', N'Xã Sơn Tân'),
('22450', '570', '56', N'Xã Cam Hiệp Bắc'),
('22453', '570', '56', N'Thị trấn Cam Đức'),
('22456', '570', '56', N'Xã Cam Hiệp Nam'),
('22459', '570', '56', N'Xã Cam Phước Tây'),
('22462', '570', '56', N'Xã Cam Thành Bắc'),
('22465', '570', '56', N'Xã Cam An Bắc'),
('22471', '570', '56', N'Xã Cam An Nam'),
('22708', '570', '56', N'Xã Suối Cát'),
('22711', '570', '56', N'Xã Suối Tân'),
('22489', '571', '56', N'Thị trấn Vạn Giã'),
('22492', '571', '56', N'Xã Đại Lãnh'),
('22495', '571', '56', N'Xã Vạn Phước'),
('22498', '571', '56', N'Xã Vạn Long'),
('22501', '571', '56', N'Xã Vạn Bình'),
('22504', '571', '56', N'Xã Vạn Thọ'),
('22507', '571', '56', N'Xã Vạn Khánh'),
('22510', '571', '56', N'Xã Vạn Phú'),
('22513', '571', '56', N'Xã Vạn Lương'),
('22516', '571', '56', N'Xã Vạn Thắng'),
('22519', '571', '56', N'Xã Vạn Thạnh'),
('22522', '571', '56', N'Xã Xuân Sơn'),
('22525', '571', '56', N'Xã Vạn Hưng'),
('22528', '572', '56', N'Phường Ninh Hiệp'),
('22531', '572', '56', N'Xã Ninh Sơn'),
('22534', '572', '56', N'Xã Ninh Tây'),
('22537', '572', '56', N'Xã Ninh Thượng'),
('22540', '572', '56', N'Xã Ninh An'),
('22543', '572', '56', N'Phường Ninh Hải'),
('22546', '572', '56', N'Xã Ninh Thọ'),
('22549', '572', '56', N'Xã Ninh Trung'),
('22552', '572', '56', N'Xã Ninh Sim'),
('22555', '572', '56', N'Xã Ninh Xuân'),
('22558', '572', '56', N'Xã Ninh Thân'),
('22561', '572', '56', N'Phường Ninh Diêm'),
('22564', '572', '56', N'Xã Ninh Đông'),
('22567', '572', '56', N'Phường Ninh Thủy'),
('22570', '572', '56', N'Phường Ninh Đa'),
('22573', '572', '56', N'Xã Ninh Phụng'),
('22576', '572', '56', N'Xã Ninh Bình'),
('22582', '572', '56', N'Xã Ninh Phú'),
('22585', '572', '56', N'Xã Ninh Tân'),
('22588', '572', '56', N'Xã Ninh Quang'),
('22591', '572', '56', N'Phường Ninh Giang'),
('22594', '572', '56', N'Phường Ninh Hà'),
('22597', '572', '56', N'Xã Ninh Hưng'),
('22600', '572', '56', N'Xã Ninh Lộc'),
('22603', '572', '56', N'Xã Ninh Ích'),
('22606', '572', '56', N'Xã Ninh Phước'),
('22609', '573', '56', N'Thị trấn Khánh Vĩnh'),
('22612', '573', '56', N'Xã Khánh Hiệp'),
('22615', '573', '56', N'Xã Khánh Bình'),
('22618', '573', '56', N'Xã Khánh Trung'),
('22621', '573', '56', N'Xã Khánh Đông'),
('22624', '573', '56', N'Xã Khánh Thượng'),
('22627', '573', '56', N'Xã Khánh Nam'),
('22630', '573', '56', N'Xã Sông Cầu'),
('22633', '573', '56', N'Xã Giang Ly'),
('22636', '573', '56', N'Xã Cầu Bà'),
('22639', '573', '56', N'Xã Liên Sang'),
('22642', '573', '56', N'Xã Khánh Thành'),
('22645', '573', '56', N'Xã Khánh Phú'),
('22648', '573', '56', N'Xã Sơn Thái'),
('22651', '574', '56', N'Thị trấn Diên Khánh'),
('22654', '574', '56', N'Xã Diên Lâm'),
('22657', '574', '56', N'Xã Diên Điền'),
('22660', '574', '56', N'Xã Xuân Đồng'),
('22663', '574', '56', N'Xã Diên Sơn'),
('22669', '574', '56', N'Xã Diên Phú'),
('22672', '574', '56', N'Xã Diên Thọ'),
('22675', '574', '56', N'Xã Diên Phước'),
('22678', '574', '56', N'Xã Diên Lạc'),
('22681', '574', '56', N'Xã Diên Tân'),
('22684', '574', '56', N'Xã Diên Hòa'),
('22687', '574', '56', N'Xã Diên Thạnh'),
('22690', '574', '56', N'Xã Diên Toàn'),
('22693', '574', '56', N'Xã Diên An'),
('22696', '574', '56', N'Xã Bình Lộc'),
('22702', '574', '56', N'Xã Suối Hiệp'),
('22705', '574', '56', N'Xã Suối Tiên'),
('22714', '575', '56', N'Thị trấn Tô Hạp'),
('22717', '575', '56', N'Xã Thành Sơn'),
('22720', '575', '56', N'Xã Sơn Lâm'),
('22723', '575', '56', N'Xã Sơn Hiệp'),
('22726', '575', '56', N'Xã Sơn Bình'),
('22729', '575', '56', N'Xã Sơn Trung'),
('22732', '575', '56', N'Xã Ba Cụm Bắc'),
('22735', '575', '56', N'Xã Ba Cụm Nam'),
('22736', '576', '56', N'Thị trấn Trường Sa'),
('22737', '576', '56', N'Xã Song Tử Tây'),
('22739', '576', '56', N'Xã Sinh Tồn'),
('22738', '582', '58', N'Phường Đô Vinh'),
('22741', '582', '58', N'Phường Phước Mỹ'),
('22744', '582', '58', N'Phường Bảo An'),
('22750', '582', '58', N'Phường Phủ Hà'),
('22759', '582', '58', N'Phường Kinh Dinh'),
('22762', '582', '58', N'Phường Đạo Long'),
('22765', '582', '58', N'Phường Đài Sơn'),
('22768', '582', '58', N'Phường Đông Hải'),
('22771', '582', '58', N'Phường Mỹ Đông'),
('22774', '582', '58', N'Xã Thành Hải'),
('22777', '582', '58', N'Phường Văn Hải'),
('22779', '582', '58', N'Phường Mỹ Bình'),
('22780', '582', '58', N'Phường Mỹ Hải'),
('22783', '584', '58', N'Xã Phước Bình'),
('22786', '584', '58', N'Xã Phước Hòa'),
('22789', '584', '58', N'Xã Phước Tân'),
('22792', '584', '58', N'Xã Phước Tiến'),
('22795', '584', '58', N'Xã Phước Thắng'),
('22798', '584', '58', N'Xã Phước Thành'),
('22801', '584', '58', N'Xã Phước Đại'),
('22804', '584', '58', N'Xã Phước Chính'),
('22807', '584', '58', N'Xã Phước Trung'),
('22810', '585', '58', N'Thị trấn Tân Sơn'),
('22813', '585', '58', N'Xã Lâm Sơn'),
('22816', '585', '58', N'Xã Lương Sơn'),
('22819', '585', '58', N'Xã Quảng Sơn'),
('22822', '585', '58', N'Xã Mỹ Sơn'),
('22825', '585', '58', N'Xã Hòa Sơn'),
('22828', '585', '58', N'Xã Ma Nới'),
('22831', '585', '58', N'Xã Nhơn Sơn'),
('22834', '586', '58', N'Thị trấn Khánh Hải'),
('22846', '586', '58', N'Xã Vĩnh Hải'),
('22852', '586', '58', N'Xã Phương Hải'),
('22855', '586', '58', N'Xã Tân Hải'),
('22858', '586', '58', N'Xã Xuân Hải'),
('22861', '586', '58', N'Xã Hộ Hải'),
('22864', '586', '58', N'Xã Tri Hải'),
('22867', '586', '58', N'Xã Nhơn Hải'),
('22868', '586', '58', N'Xã Thanh Hải'),
('22870', '587', '58', N'Thị trấn Phước Dân'),
('22873', '587', '58', N'Xã Phước Sơn'),
('22876', '587', '58', N'Xã Phước Thái'),
('22879', '587', '58', N'Xã Phước Hậu'),
('22882', '587', '58', N'Xã Phước Thuận'),
('22888', '587', '58', N'Xã An Hải'),
('22891', '587', '58', N'Xã Phước Hữu'),
('22894', '587', '58', N'Xã Phước Hải'),
('22912', '587', '58', N'Xã Phước Vinh'),
('22837', '588', '58', N'Xã Phước Chiến'),
('22840', '588', '58', N'Xã Công Hải'),
('22843', '588', '58', N'Xã Phước Kháng'),
('22849', '588', '58', N'Xã Lợi Hải'),
('22853', '588', '58', N'Xã Bắc Sơn'),
('22856', '588', '58', N'Xã Bắc Phong'),
('22885', '589', '58', N'Xã Phước Hà'),
('22897', '589', '58', N'Xã Phước Nam'),
('22898', '589', '58', N'Xã Phước Ninh'),
('22900', '589', '58', N'Xã Nhị Hà'),
('22903', '589', '58', N'Xã Phước Dinh'),
('22906', '589', '58', N'Xã Phước Minh'),
('22909', '589', '58', N'Xã Phước Diêm'),
('22910', '589', '58', N'Xã Cà Ná'),
('22915', '593', '60', N'Phường Mũi Né'),
('22918', '593', '60', N'Phường Hàm Tiến'),
('22921', '593', '60', N'Phường Phú Hài'),
('22924', '593', '60', N'Phường Phú Thủy'),
('22927', '593', '60', N'Phường Phú Tài'),
('22930', '593', '60', N'Phường Phú Trinh'),
('22933', '593', '60', N'Phường Xuân An'),
('22936', '593', '60', N'Phường Thanh Hải'),
('22945', '593', '60', N'Phường Lạc Đạo'),
('22951', '593', '60', N'Phường Bình Hưng'),
('22954', '593', '60', N'Phường Đức Long'),
('22957', '593', '60', N'Xã Thiện Nghiệp'),
('22960', '593', '60', N'Xã Phong Nẫm'),
('22963', '593', '60', N'Xã Tiến Lợi'),
('22966', '593', '60', N'Xã Tiến Thành'),
('23231', '594', '60', N'Phường Phước Hội'),
('23232', '594', '60', N'Phường Phước Lộc'),
('23234', '594', '60', N'Phường Tân Thiện'),
('23235', '594', '60', N'Phường Tân An'),
('23237', '594', '60', N'Phường Bình Tân'),
('23245', '594', '60', N'Xã Tân Hải'),
('23246', '594', '60', N'Xã Tân Tiến'),
('23248', '594', '60', N'Xã Tân Bình'),
('23268', '594', '60', N'Xã Tân Phước'),
('22969', '595', '60', N'Thị trấn Liên Hương'),
('22972', '595', '60', N'Thị trấn Phan Rí Cửa'),
('22975', '595', '60', N'Xã Phan Dũng'),
('22978', '595', '60', N'Xã Phong Phú'),
('22981', '595', '60', N'Xã Vĩnh Hảo'),
('22984', '595', '60', N'Xã Vĩnh Tân'),
('22987', '595', '60', N'Xã Phú Lạc'),
('22990', '595', '60', N'Xã Phước Thể'),
('22993', '595', '60', N'Xã Hòa Minh'),
('22996', '595', '60', N'Xã Chí Công'),
('22999', '595', '60', N'Xã Bình Thạnh'),
('23005', '596', '60', N'Thị trấn Chợ Lầu'),
('23008', '596', '60', N'Xã Phan Sơn'),
('23011', '596', '60', N'Xã Phan Lâm'),
('23014', '596', '60', N'Xã Bình An'),
('23017', '596', '60', N'Xã Phan Điền'),
('23020', '596', '60', N'Xã Hải Ninh'),
('23023', '596', '60', N'Xã Sông Lũy'),
('23026', '596', '60', N'Xã Phan Tiến'),
('23029', '596', '60', N'Xã Sông Bình'),
('23032', '596', '60', N'Thị trấn Lương Sơn'),
('23035', '596', '60', N'Xã Phan Hòa'),
('23038', '596', '60', N'Xã Phan Thanh'),
('23041', '596', '60', N'Xã Hồng Thái'),
('23044', '596', '60', N'Xã Phan Hiệp'),
('23047', '596', '60', N'Xã Bình Tân'),
('23050', '596', '60', N'Xã Phan Rí Thành'),
('23053', '596', '60', N'Xã Hòa Thắng'),
('23056', '596', '60', N'Xã Hồng Phong'),
('23059', '597', '60', N'Thị trấn Ma Lâm'),
('23062', '597', '60', N'Thị trấn Phú Long'),
('23065', '597', '60', N'Xã La Dạ'),
('23068', '597', '60', N'Xã Đông Tiến'),
('23071', '597', '60', N'Xã Thuận Hòa'),
('23074', '597', '60', N'Xã Đông Giang'),
('23077', '597', '60', N'Xã Hàm Phú'),
('23080', '597', '60', N'Xã Hồng Liêm'),
('23083', '597', '60', N'Xã Thuận Minh'),
('23086', '597', '60', N'Xã Hồng Sơn'),
('23089', '597', '60', N'Xã Hàm Trí'),
('23092', '597', '60', N'Xã Hàm Đức'),
('23095', '597', '60', N'Xã Hàm Liêm'),
('23098', '597', '60', N'Xã Hàm Chính'),
('23101', '597', '60', N'Xã Hàm Hiệp'),
('23104', '597', '60', N'Xã Hàm Thắng'),
('23107', '597', '60', N'Xã Đa Mi'),
('23110', '598', '60', N'Thị trấn Thuận Nam'),
('23113', '598', '60', N'Xã Mỹ Thạnh'),
('23116', '598', '60', N'Xã Hàm Cần'),
('23119', '598', '60', N'Xã Mương Mán'),
('23122', '598', '60', N'Xã Hàm Thạnh'),
('23125', '598', '60', N'Xã Hàm Kiệm'),
('23128', '598', '60', N'Xã Hàm Cường'),
('23131', '598', '60', N'Xã Hàm Mỹ'),
('23134', '598', '60', N'Xã Tân Lập'),
('23137', '598', '60', N'Xã Hàm Minh'),
('23140', '598', '60', N'Xã Thuận Quí'),
('23143', '598', '60', N'Xã Tân Thuận'),
('23146', '598', '60', N'Xã Tân Thành'),
('23149', '599', '60', N'Thị trấn Lạc Tánh'),
('23152', '599', '60', N'Xã Bắc Ruộng'),
('23158', '599', '60', N'Xã Nghị Đức'),
('23161', '599', '60', N'Xã La Ngâu'),
('23164', '599', '60', N'Xã Huy Khiêm'),
('23167', '599', '60', N'Xã Măng Tố'),
('23170', '599', '60', N'Xã Đức Phú'),
('23173', '599', '60', N'Xã Đồng Kho'),
('23176', '599', '60', N'Xã Gia An'),
('23179', '599', '60', N'Xã Đức Bình'),
('23182', '599', '60', N'Xã Gia Huynh'),
('23185', '599', '60', N'Xã Đức Thuận'),
('23188', '599', '60', N'Xã Suối Kiết'),
('23191', '600', '60', N'Thị trấn Võ Xu'),
('23194', '600', '60', N'Thị trấn Đức Tài'),
('23197', '600', '60', N'Xã Đa Kai'),
('23200', '600', '60', N'Xã Sùng Nhơn'),
('23203', '600', '60', N'Xã Mê Pu'),
('23206', '600', '60', N'Xã Nam Chính'),
('23212', '600', '60', N'Xã Đức Hạnh'),
('23215', '600', '60', N'Xã Đức Tín'),
('23218', '600', '60', N'Xã Vũ Hoà'),
('23221', '600', '60', N'Xã Tân Hà'),
('23224', '600', '60', N'Xã Đông Hà'),
('23227', '600', '60', N'Xã Trà Tân'),
('23230', '601', '60', N'Thị trấn Tân Minh'),
('23236', '601', '60', N'Thị trấn Tân Nghĩa'),
('23239', '601', '60', N'Xã Sông Phan'),
('23242', '601', '60', N'Xã Tân Phúc'),
('23251', '601', '60', N'Xã Tân Đức'),
('23254', '601', '60', N'Xã Tân Thắng'),
('23255', '601', '60', N'Xã Thắng Hải'),
('23257', '601', '60', N'Xã Tân Hà'),
('23260', '601', '60', N'Xã Tân Xuân'),
('23266', '601', '60', N'Xã Sơn Mỹ'),
('23272', '602', '60', N'Xã Ngũ Phụng'),
('23275', '602', '60', N'Xã Long Hải'),
('23278', '602', '60', N'Xã Tam Thanh'),
('23281', '608', '62', N'Phường Quang Trung'),
('23284', '608', '62', N'Phường Duy Tân'),
('23287', '608', '62', N'Phường Quyết Thắng'),
('23290', '608', '62', N'Phường Trường Chinh'),
('23293', '608', '62', N'Phường Thắng Lợi'),
('23296', '608', '62', N'Phường Ngô Mây'),
('23299', '608', '62', N'Phường Thống Nhất'),
('23302', '608', '62', N'Phường Lê Lợi'),
('23305', '608', '62', N'Phường Nguyễn Trãi'),
('23308', '608', '62', N'Phường Trần Hưng Đạo'),
('23311', '608', '62', N'Xã Đắk Cấm'),
('23314', '608', '62', N'Xã Kroong'),
('23317', '608', '62', N'Xã Ngọk Bay'),
('23320', '608', '62', N'Xã Vinh Quang'),
('23323', '608', '62', N'Xã Đắk Blà'),
('23326', '608', '62', N'Xã Ia Chim'),
('23327', '608', '62', N'Xã Đăk Năng'),
('23329', '608', '62', N'Xã Đoàn Kết'),
('23332', '608', '62', N'Xã Chư Hreng'),
('23335', '608', '62', N'Xã Đắk Rơ Wa'),
('23338', '608', '62', N'Xã Hòa Bình'),
('23341', '610', '62', N'Thị trấn Đắk Glei'),
('23344', '610', '62', N'Xã Đắk Blô'),
('23347', '610', '62', N'Xã Đắk Man'),
('23350', '610', '62', N'Xã Đắk Nhoong'),
('23353', '610', '62', N'Xã Đắk Pék'),
('23356', '610', '62', N'Xã Đắk Choong'),
('23359', '610', '62', N'Xã Xốp'),
('23362', '610', '62', N'Xã Mường Hoong'),
('23365', '610', '62', N'Xã Ngọc Linh'),
('23368', '610', '62', N'Xã Đắk Long'),
('23371', '610', '62', N'Xã Đắk KRoong'),
('23374', '610', '62', N'Xã Đắk Môn'),
('23377', '611', '62', N'Thị trấn Plei Kần'),
('23380', '611', '62', N'Xã Đắk Ang'),
('23383', '611', '62', N'Xã Đắk Dục'),
('23386', '611', '62', N'Xã Đắk Nông'),
('23389', '611', '62', N'Xã Đắk Xú'),
('23392', '611', '62', N'Xã Đắk Kan'),
('23395', '611', '62', N'Xã Bờ Y'),
('23398', '611', '62', N'Xã Sa Loong'),
('23401', '612', '62', N'Thị trấn Đắk Tô'),
('23427', '612', '62', N'Xã Đắk Rơ Nga'),
('23428', '612', '62', N'Xã Ngọk Tụ'),
('23430', '612', '62', N'Xã Đắk Trăm'),
('23431', '612', '62', N'Xã Văn Lem'),
('23434', '612', '62', N'Xã Kon Đào'),
('23437', '612', '62', N'Xã Tân Cảnh'),
('23440', '612', '62', N'Xã Diên Bình'),
('23443', '612', '62', N'Xã Pô Kô'),
('23452', '613', '62', N'Xã Đắk Nên'),
('23455', '613', '62', N'Xã Đắk Ring'),
('23458', '613', '62', N'Xã Măng Buk'),
('23461', '613', '62', N'Xã Đắk Tăng'),
('23464', '613', '62', N'Xã Ngok Tem'),
('23467', '613', '62', N'Xã Pờ Ê'),
('23470', '613', '62', N'Xã Măng Cành'),
('23473', '613', '62', N'Thị trấn Măng Đen'),
('23476', '613', '62', N'Xã Hiếu'),
('23479', '614', '62', N'Thị trấn Đắk Rve'),
('23482', '614', '62', N'Xã Đắk Kôi'),
('23485', '614', '62', N'Xã Đắk Tơ Lung'),
('23488', '614', '62', N'Xã Đắk Ruồng'),
('23491', '614', '62', N'Xã Đắk Pne'),
('23494', '614', '62', N'Xã Đắk Tờ Re'),
('23497', '614', '62', N'Xã Tân Lập'),
('23500', '615', '62', N'Thị trấn Đắk Hà'),
('23503', '615', '62', N'Xã Đắk PXi'),
('23504', '615', '62', N'Xã Đăk Long'),
('23506', '615', '62', N'Xã Đắk HRing'),
('23509', '615', '62', N'Xã Đắk Ui'),
('23510', '615', '62', N'Xã Đăk Ngọk'),
('23512', '615', '62', N'Xã Đắk Mar'),
('23515', '615', '62', N'Xã Ngok Wang'),
('23518', '615', '62', N'Xã Ngok Réo'),
('23521', '615', '62', N'Xã Hà Mòn'),
('23524', '615', '62', N'Xã Đắk La'),
('23527', '616', '62', N'Thị trấn Sa Thầy'),
('23530', '616', '62', N'Xã Rơ Kơi'),
('23533', '616', '62', N'Xã Sa Nhơn'),
('23534', '616', '62', N'Xã Hơ Moong'),
('23536', '616', '62', N'Xã Mô Rai'),
('23539', '616', '62', N'Xã Sa Sơn'),
('23542', '616', '62', N'Xã Sa Nghĩa'),
('23545', '616', '62', N'Xã Sa Bình')
) AS src ([Code], [DistrictCode], [ProvinceCode], [Name])
INNER JOIN [dbo].[VnDistrict] d ON d.[Code] = src.[DistrictCode]
INNER JOIN [dbo].[VnProvince] p ON p.[Id] = d.[ProvinceId] AND p.[Code] = src.[ProvinceCode]
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[VnWard] w WHERE w.[Code] = src.[Code])
  AND NOT EXISTS (SELECT 1 FROM [dbo].[VnWard] w WHERE w.[DistrictId] = d.[Id] AND w.[Name] = src.[Name]);
GO

-- Thêm mới: Chèn Phường/Xã còn thiếu vào đúng Quận/Huyện và Tỉnh/Thành phố, không ghi đè dữ liệu cũ.
INSERT INTO [dbo].[VnWard] ([DistrictId], [Code], [Name])
SELECT d.[Id], src.[Code], src.[Name]
FROM (VALUES
('23548', '616', '62', N'Xã Ya Xiêr'),
('23551', '616', '62', N'Xã Ya Tăng'),
('23554', '616', '62', N'Xã Ya ly'),
('23404', '617', '62', N'Xã Ngọc Lây'),
('23407', '617', '62', N'Xã Đắk Na'),
('23410', '617', '62', N'Xã Măng Ri'),
('23413', '617', '62', N'Xã Ngọc Yêu'),
('23416', '617', '62', N'Xã Đắk Sao'),
('23417', '617', '62', N'Xã Đắk Rơ Ông'),
('23419', '617', '62', N'Xã Đắk Tờ Kan'),
('23422', '617', '62', N'Xã Tu Mơ Rông'),
('23425', '617', '62', N'Xã Đắk Hà'),
('23446', '617', '62', N'Xã Tê Xăng'),
('23449', '617', '62', N'Xã Văn Xuôi'),
('23535', '618', '62', N'Xã Ia Đal'),
('23537', '618', '62', N'Xã Ia Dom'),
('23538', '618', '62', N'Xã Ia Tơi'),
('23557', '622', '64', N'Phường Yên Đỗ'),
('23560', '622', '64', N'Phường Diên Hồng'),
('23563', '622', '64', N'Phường Ia Kring'),
('23566', '622', '64', N'Phường Hội Thương'),
('23569', '622', '64', N'Phường Hội Phú'),
('23570', '622', '64', N'Phường Phù Đổng'),
('23572', '622', '64', N'Phường Hoa Lư'),
('23575', '622', '64', N'Phường Tây Sơn'),
('23578', '622', '64', N'Phường Thống Nhất'),
('23579', '622', '64', N'Phường Đống Đa'),
('23581', '622', '64', N'Phường Trà Bá'),
('23582', '622', '64', N'Phường Thắng Lợi'),
('23584', '622', '64', N'Phường Yên Thế'),
('23586', '622', '64', N'Phường Chi Lăng'),
('23590', '622', '64', N'Xã Biển Hồ'),
('23596', '622', '64', N'Xã Trà Đa'),
('23599', '622', '64', N'Xã Chư Á'),
('23602', '622', '64', N'Xã An Phú'),
('23605', '622', '64', N'Xã Diên Phú'),
('23608', '622', '64', N'Xã Ia Kênh'),
('23611', '622', '64', N'Xã Gào'),
('23614', '623', '64', N'Phường An Bình'),
('23617', '623', '64', N'Phường Tây Sơn'),
('23620', '623', '64', N'Phường An Phú'),
('23623', '623', '64', N'Phường An Tân'),
('23626', '623', '64', N'Xã Tú An'),
('23627', '623', '64', N'Xã Xuân An'),
('23629', '623', '64', N'Xã Cửu An'),
('23630', '623', '64', N'Phường An Phước'),
('23632', '623', '64', N'Xã Song An'),
('23633', '623', '64', N'Phường Ngô Mây'),
('23635', '623', '64', N'Xã Thành An'),
('24041', '624', '64', N'Phường Cheo Reo'),
('24042', '624', '64', N'Phường Hòa Bình'),
('24044', '624', '64', N'Phường Đoàn Kết'),
('24045', '624', '64', N'Phường Sông Bờ'),
('24064', '624', '64', N'Xã Ia RBol'),
('24065', '624', '64', N'Xã Chư Băh'),
('24070', '624', '64', N'Xã Ia RTô'),
('24073', '624', '64', N'Xã Ia Sao'),
('23638', '625', '64', N'Thị trấn KBang'),
('23641', '625', '64', N'Xã Kon Pne'),
('23644', '625', '64', N'Xã Đăk Roong'),
('23647', '625', '64', N'Xã Sơn Lang'),
('23650', '625', '64', N'Xã KRong'),
('23653', '625', '64', N'Xã Sơ Pai'),
('23656', '625', '64', N'Xã Lơ Ku'),
('23659', '625', '64', N'Xã Đông'),
('23660', '625', '64', N'Xã Đak SMar'),
('23662', '625', '64', N'Xã Nghĩa An'),
('23665', '625', '64', N'Xã Tơ Tung'),
('23668', '625', '64', N'Xã Kông Lơng Khơng'),
('23674', '625', '64', N'Xã Kông Bơ La'),
('23677', '626', '64', N'Thị trấn Đăk Đoa'),
('23680', '626', '64', N'Xã Hà Đông'),
('23683', '626', '64', N'Xã Đăk Sơmei'),
('23684', '626', '64', N'Xã Đăk Krong'),
('23686', '626', '64', N'Xã Hải Yang'),
('23689', '626', '64', N'Xã Kon Gang'),
('23692', '626', '64', N'Xã Hà Bầu'),
('23695', '626', '64', N'Xã Nam Yang'),
('23698', '626', '64', N'Xã K'' Dang'),
('23701', '626', '64', N'Xã H'' Neng'),
('23704', '626', '64', N'Xã Tân Bình'),
('23707', '626', '64', N'Xã Glar'),
('23710', '626', '64', N'Xã A Dơk'),
('23713', '626', '64', N'Xã Trang'),
('23714', '626', '64', N'Xã HNol'),
('23716', '626', '64', N'Xã Ia Pết'),
('23719', '626', '64', N'Xã Ia Băng'),
('23722', '627', '64', N'Thị trấn Phú Hòa'),
('23725', '627', '64', N'Xã Hà Tây'),
('23728', '627', '64', N'Xã Ia Khươl'),
('23731', '627', '64', N'Xã Ia Phí'),
('23734', '627', '64', N'Thị trấn Ia Ly'),
('23737', '627', '64', N'Xã Ia Mơ Nông'),
('23738', '627', '64', N'Xã Ia Kreng'),
('23740', '627', '64', N'Xã Đăk Tơ Ver'),
('23743', '627', '64', N'Xã Hòa Phú'),
('23746', '627', '64', N'Xã Chư Đăng Ya'),
('23749', '627', '64', N'Xã Ia Ka'),
('23752', '627', '64', N'Xã Ia Nhin'),
('23755', '627', '64', N'Xã Nghĩa Hòa'),
('23761', '627', '64', N'Xã Nghĩa Hưng'),
('23764', '628', '64', N'Thị trấn Ia Kha'),
('23767', '628', '64', N'Xã Ia Sao'),
('23768', '628', '64', N'Xã Ia Yok'),
('23770', '628', '64', N'Xã Ia Hrung'),
('23771', '628', '64', N'Xã Ia Bă'),
('23773', '628', '64', N'Xã Ia Khai'),
('23776', '628', '64', N'Xã Ia KRai'),
('23778', '628', '64', N'Xã Ia Grăng'),
('23779', '628', '64', N'Xã Ia Tô'),
('23782', '628', '64', N'Xã Ia O'),
('23785', '628', '64', N'Xã Ia Dêr'),
('23788', '628', '64', N'Xã Ia Chia'),
('23791', '628', '64', N'Xã Ia Pếch'),
('23794', '629', '64', N'Thị trấn Kon Dơng'),
('23797', '629', '64', N'Xã Ayun'),
('23798', '629', '64', N'Xã Đak Jơ Ta'),
('23799', '629', '64', N'Xã Đak Ta Ley'),
('23800', '629', '64', N'Xã Hra'),
('23803', '629', '64', N'Xã Đăk Yă'),
('23806', '629', '64', N'Xã Đăk Djrăng'),
('23809', '629', '64', N'Xã Lơ Pang'),
('23812', '629', '64', N'Xã Kon Thụp'),
('23815', '629', '64', N'Xã Đê Ar'),
('23818', '629', '64', N'Xã Kon Chiêng'),
('23821', '629', '64', N'Xã Đăk Trôi'),
('23824', '630', '64', N'Thị trấn Kông Chro'),
('23827', '630', '64', N'Xã Chư Krêy'),
('23830', '630', '64', N'Xã An Trung'),
('23833', '630', '64', N'Xã Kông Yang'),
('23836', '630', '64', N'Xã Đăk Tơ Pang'),
('23839', '630', '64', N'Xã SRó'),
('23840', '630', '64', N'Xã Đắk Kơ Ning'),
('23842', '630', '64', N'Xã Đăk Song'),
('23843', '630', '64', N'Xã Đăk Pling'),
('23845', '630', '64', N'Xã Yang Trung'),
('23846', '630', '64', N'Xã Đăk Pơ Pho'),
('23848', '630', '64', N'Xã Ya Ma'),
('23851', '630', '64', N'Xã Chơ Long'),
('23854', '630', '64', N'Xã Yang Nam'),
('23857', '631', '64', N'Thị trấn Chư Ty'),
('23860', '631', '64', N'Xã Ia Dơk'),
('23863', '631', '64', N'Xã Ia Krêl'),
('23866', '631', '64', N'Xã Ia Din'),
('23869', '631', '64', N'Xã Ia Kla'),
('23872', '631', '64', N'Xã Ia Dom'),
('23875', '631', '64', N'Xã Ia Lang'),
('23878', '631', '64', N'Xã Ia Kriêng'),
('23881', '631', '64', N'Xã Ia Pnôn'),
('23884', '631', '64', N'Xã Ia Nan'),
('23887', '632', '64', N'Thị trấn Chư Prông'),
('23888', '632', '64', N'Xã Ia Kly'),
('23890', '632', '64', N'Xã Bình Giáo'),
('23893', '632', '64', N'Xã Ia Drăng'),
('23896', '632', '64', N'Xã Thăng Hưng'),
('23899', '632', '64', N'Xã Bàu Cạn'),
('23902', '632', '64', N'Xã Ia Phìn'),
('23905', '632', '64', N'Xã Ia Băng'),
('23908', '632', '64', N'Xã Ia Tôr'),
('23911', '632', '64', N'Xã Ia Boòng'),
('23914', '632', '64', N'Xã Ia O'),
('23917', '632', '64', N'Xã Ia Púch'),
('23920', '632', '64', N'Xã Ia Me'),
('23923', '632', '64', N'Xã Ia Vê'),
('23924', '632', '64', N'Xã Ia Bang'),
('23926', '632', '64', N'Xã Ia Pia'),
('23929', '632', '64', N'Xã Ia Ga'),
('23932', '632', '64', N'Xã Ia Lâu'),
('23935', '632', '64', N'Xã Ia Piơr'),
('23938', '632', '64', N'Xã Ia Mơ'),
('23941', '633', '64', N'Thị trấn Chư Sê'),
('23944', '633', '64', N'Xã Ia Tiêm'),
('23945', '633', '64', N'Xã Chư Pơng'),
('23946', '633', '64', N'Xã Bar Măih'),
('23947', '633', '64', N'Xã Bờ Ngoong'),
('23950', '633', '64', N'Xã Ia Glai'),
('23953', '633', '64', N'Xã AL Bá'),
('23954', '633', '64', N'Xã Kông HTok'),
('23956', '633', '64', N'Xã AYun'),
('23959', '633', '64', N'Xã Ia HLốp'),
('23962', '633', '64', N'Xã Ia Blang'),
('23965', '633', '64', N'Xã Dun'),
('23966', '633', '64', N'Xã Ia Pal'),
('23968', '633', '64', N'Xã H Bông'),
('23977', '633', '64', N'Xã Ia Ko'),
('23989', '634', '64', N'Xã Hà Tam'),
('23992', '634', '64', N'Xã An Thành'),
('23995', '634', '64', N'Thị trấn Đak Pơ'),
('23998', '634', '64', N'Xã Yang Bắc'),
('24001', '634', '64', N'Xã Cư An'),
('24004', '634', '64', N'Xã Tân An'),
('24007', '634', '64', N'Xã Phú An'),
('24010', '634', '64', N'Xã Ya Hội'),
('24013', '635', '64', N'Xã Pờ Tó'),
('24016', '635', '64', N'Xã Chư Răng'),
('24019', '635', '64', N'Xã Ia KDăm'),
('24022', '635', '64', N'Xã Kim Tân'),
('24025', '635', '64', N'Xã Chư Mố'),
('24028', '635', '64', N'Xã Ia Tul'),
('24031', '635', '64', N'Xã Ia Ma Rơn'),
('24034', '635', '64', N'Xã Ia Broăi'),
('24037', '635', '64', N'Xã Ia Trok'),
('24076', '637', '64', N'Thị trấn Phú Túc'),
('24079', '637', '64', N'Xã Ia RSai'),
('24082', '637', '64', N'Xã Ia RSươm'),
('24085', '637', '64', N'Xã Chư Gu'),
('24088', '637', '64', N'Xã Đất Bằng'),
('24091', '637', '64', N'Xã Ia Mláh'),
('24094', '637', '64', N'Xã Chư Drăng'),
('24097', '637', '64', N'Xã Phú Cần'),
('24100', '637', '64', N'Xã Ia HDreh'),
('24103', '637', '64', N'Xã Ia RMok'),
('24106', '637', '64', N'Xã Chư Ngọc'),
('24109', '637', '64', N'Xã Uar'),
('24112', '637', '64', N'Xã Chư Rcăm'),
('24115', '637', '64', N'Xã Krông Năng'),
('24043', '638', '64', N'Thị trấn Phú Thiện'),
('24046', '638', '64', N'Xã Chư A Thai'),
('24048', '638', '64', N'Xã Ayun Hạ'),
('24049', '638', '64', N'Xã Ia Ake'),
('24052', '638', '64', N'Xã Ia Sol'),
('24055', '638', '64', N'Xã Ia Piar'),
('24058', '638', '64', N'Xã Ia Peng'),
('24060', '638', '64', N'Xã Chrôh Pơnan'),
('24061', '638', '64', N'Xã Ia Hiao'),
('24067', '638', '64', N'Xã Ia Yeng'),
('23942', '639', '64', N'Thị trấn Nhơn Hoà'),
('23971', '639', '64', N'Xã Ia Hrú'),
('23972', '639', '64', N'Xã Ia Rong'),
('23974', '639', '64', N'Xã Ia Dreng'),
('23978', '639', '64', N'Xã Ia Hla'),
('23980', '639', '64', N'Xã Chư Don'),
('23983', '639', '64', N'Xã Ia Phang'),
('23986', '639', '64', N'Xã Ia Le'),
('23987', '639', '64', N'Xã Ia BLứ'),
('24118', '643', '66', N'Phường Tân Lập'),
('24121', '643', '66', N'Phường Tân Hòa'),
('24124', '643', '66', N'Phường Tân An'),
('24130', '643', '66', N'Phường Thành Nhất'),
('24133', '643', '66', N'Phường Thành Công'),
('24136', '643', '66', N'Phường Tân Lợi'),
('24142', '643', '66', N'Phường Tân Thành'),
('24145', '643', '66', N'Phường Tân Tiến'),
('24148', '643', '66', N'Phường Tự An'),
('24151', '643', '66', N'Phường Ea Tam'),
('24154', '643', '66', N'Phường Khánh Xuân'),
('24157', '643', '66', N'Xã Hòa Thuận'),
('24160', '643', '66', N'Xã Cư ÊBur'),
('24163', '643', '66', N'Xã Ea Tu'),
('24166', '643', '66', N'Xã Hòa Thắng'),
('24169', '643', '66', N'Xã Ea Kao'),
('24172', '643', '66', N'Xã Hòa Phú'),
('24175', '643', '66', N'Xã Hòa Khánh'),
('24178', '643', '66', N'Xã Hòa Xuân'),
('24305', '644', '66', N'Phường An Lạc'),
('24308', '644', '66', N'Phường An Bình'),
('24311', '644', '66', N'Phường Thiện An'),
('24318', '644', '66', N'Phường Đạt Hiếu'),
('24322', '644', '66', N'Phường Đoàn Kết'),
('24328', '644', '66', N'Xã Ea Drông'),
('24331', '644', '66', N'Phường Thống Nhất'),
('24332', '644', '66', N'Phường Bình Tân'),
('24334', '644', '66', N'Xã Ea Siên'),
('24337', '644', '66', N'Xã Bình Thuận'),
('24340', '644', '66', N'Xã Cư Bao'),
('24181', '645', '66', N'Thị trấn Ea Drăng'),
('24184', '645', '66', N'Xã Ea H''leo'),
('24187', '645', '66', N'Xã Ea Sol'),
('24190', '645', '66', N'Xã Ea Ral'),
('24193', '645', '66', N'Xã Ea Wy'),
('24194', '645', '66', N'Xã Cư A Mung'),
('24196', '645', '66', N'Xã Cư Mốt'),
('24199', '645', '66', N'Xã Ea Hiao'),
('24202', '645', '66', N'Xã Ea Khal'),
('24205', '645', '66', N'Xã Dliê Yang'),
('24207', '645', '66', N'Xã Ea Tir'),
('24208', '645', '66', N'Xã Ea Nam'),
('24211', '646', '66', N'Thị trấn Ea Súp'),
('24214', '646', '66', N'Xã Ia Lốp'),
('24215', '646', '66', N'Xã Ia JLơi'),
('24217', '646', '66', N'Xã Ea Rốk'),
('24220', '646', '66', N'Xã Ya Tờ Mốt'),
('24221', '646', '66', N'Xã Ia RVê'),
('24223', '646', '66', N'Xã Ea Lê'),
('24226', '646', '66', N'Xã Cư KBang'),
('24229', '646', '66', N'Xã Ea Bung'),
('24232', '646', '66', N'Xã Cư M''Lan'),
('24235', '647', '66', N'Xã Krông Na'),
('24238', '647', '66', N'Xã Ea Huar'),
('24241', '647', '66', N'Xã Ea Wer'),
('24244', '647', '66', N'Xã Tân Hoà'),
('24247', '647', '66', N'Xã Cuôr KNia'),
('24250', '647', '66', N'Xã Ea Bar'),
('24253', '647', '66', N'Xã Ea Nuôl'),
('24256', '648', '66', N'Thị trấn Ea Pốk'),
('24259', '648', '66', N'Thị trấn Quảng Phú'),
('24262', '648', '66', N'Xã Quảng Tiến'),
('24264', '648', '66', N'Xã Ea Kuêh'),
('24265', '648', '66', N'Xã Ea Kiết'),
('24268', '648', '66', N'Xã Ea Tar'),
('24271', '648', '66', N'Xã Cư Dliê M''nông'),
('24274', '648', '66', N'Xã Ea H''đinh'),
('24277', '648', '66', N'Xã Ea Tul'),
('24280', '648', '66', N'Xã Ea KPam'),
('24283', '648', '66', N'Xã Ea M''DRóh'),
('24286', '648', '66', N'Xã Quảng Hiệp'),
('24289', '648', '66', N'Xã Cư M''gar'),
('24292', '648', '66', N'Xã Ea D''Rơng'),
('24295', '648', '66', N'Xã Ea M''nang'),
('24298', '648', '66', N'Xã Cư Suê'),
('24301', '648', '66', N'Xã Cuor Đăng'),
('24307', '649', '66', N'Xã Cư Né'),
('24310', '649', '66', N'Xã Chư KBô'),
('24313', '649', '66', N'Xã Cư Pơng'),
('24314', '649', '66', N'Xã Ea Sin'),
('24316', '649', '66', N'Thị trấn Pơng Drang'),
('24317', '649', '66', N'Xã Tân Lập'),
('24319', '649', '66', N'Xã Ea Ngai'),
('24343', '650', '66', N'Thị trấn Krông Năng'),
('24346', '650', '66', N'Xã ĐLiê Ya'),
('24349', '650', '66', N'Xã Ea Tóh'),
('24352', '650', '66', N'Xã Ea Tam'),
('24355', '650', '66', N'Xã Phú Lộc'),
('24358', '650', '66', N'Xã Tam Giang'),
('24359', '650', '66', N'Xã Ea Puk'),
('24360', '650', '66', N'Xã Ea Dăh'),
('24361', '650', '66', N'Xã Ea Hồ'),
('24364', '650', '66', N'Xã Phú Xuân'),
('24367', '650', '66', N'Xã Cư Klông'),
('24370', '650', '66', N'Xã Ea Tân'),
('24373', '651', '66', N'Thị trấn Ea Kar'),
('24376', '651', '66', N'Thị trấn Ea Knốp'),
('24379', '651', '66', N'Xã Ea Sô'),
('24380', '651', '66', N'Xã Ea Sar'),
('24382', '651', '66', N'Xã Xuân Phú'),
('24385', '651', '66', N'Xã Cư Huê'),
('24388', '651', '66', N'Xã Ea Tih'),
('24391', '651', '66', N'Xã Ea Đar'),
('24394', '651', '66', N'Xã Ea Kmút'),
('24397', '651', '66', N'Xã Cư Ni'),
('24400', '651', '66', N'Xã Ea Păl'),
('24401', '651', '66', N'Xã Cư Prông'),
('24403', '651', '66', N'Xã Ea Ô'),
('24404', '651', '66', N'Xã Cư ELang'),
('24406', '651', '66', N'Xã Cư Bông'),
('24409', '651', '66', N'Xã Cư Jang'),
('24412', '652', '66', N'Thị trấn M''Đrắk'),
('24415', '652', '66', N'Xã Cư Prao'),
('24418', '652', '66', N'Xã Ea Pil'),
('24421', '652', '66', N'Xã Ea Lai'),
('24424', '652', '66', N'Xã Ea H''MLay'),
('24427', '652', '66', N'Xã Krông Jing'),
('24430', '652', '66', N'Xã Ea M'' Doal'),
('24433', '652', '66', N'Xã Ea Riêng'),
('24436', '652', '66', N'Xã Cư M''ta'),
('24439', '652', '66', N'Xã Cư K Róa'),
('24442', '652', '66', N'Xã Krông Á'),
('24444', '652', '66', N'Xã Cư San'),
('24445', '652', '66', N'Xã Ea Trang'),
('24448', '653', '66', N'Thị trấn Krông Kmar'),
('24451', '653', '66', N'Xã Dang Kang'),
('24454', '653', '66', N'Xã Cư KTy'),
('24457', '653', '66', N'Xã Hòa Thành'),
('24463', '653', '66', N'Xã Hòa Phong'),
('24466', '653', '66', N'Xã Hòa Lễ'),
('24469', '653', '66', N'Xã Yang Reh'),
('24472', '653', '66', N'Xã Ea Trul'),
('24475', '653', '66', N'Xã Khuê Ngọc Điền'),
('24478', '653', '66', N'Xã Cư Pui'),
('24481', '653', '66', N'Xã Hòa Sơn'),
('24484', '653', '66', N'Xã Cư Drăm'),
('24487', '653', '66', N'Xã Yang Mao'),
('24490', '654', '66', N'Thị trấn Phước An'),
('24493', '654', '66', N'Xã KRông Búk'),
('24496', '654', '66', N'Xã Ea Kly'),
('24499', '654', '66', N'Xã Ea Kênh'),
('24502', '654', '66', N'Xã Ea Phê'),
('24505', '654', '66', N'Xã Ea KNuec'),
('24508', '654', '66', N'Xã Ea Yông'),
('24511', '654', '66', N'Xã Hòa An'),
('24514', '654', '66', N'Xã Ea Kuăng'),
('24517', '654', '66', N'Xã Hòa Đông'),
('24520', '654', '66', N'Xã Ea Hiu'),
('24523', '654', '66', N'Xã Hòa Tiến'),
('24526', '654', '66', N'Xã Tân Tiến'),
('24529', '654', '66', N'Xã Vụ Bổn'),
('24532', '654', '66', N'Xã Ea Uy'),
('24535', '654', '66', N'Xã Ea Yiêng'),
('24538', '655', '66', N'Thị trấn Buôn Trấp'),
('24556', '655', '66', N'Xã Dray Sáp'),
('24559', '655', '66', N'Xã Ea Na'),
('24565', '655', '66', N'Xã Ea Bông'),
('24568', '655', '66', N'Xã Băng A Drênh'),
('24571', '655', '66', N'Xã Dur KMăl'),
('24574', '655', '66', N'Xã Bình Hòa'),
('24577', '655', '66', N'Xã Quảng Điền'),
('24580', '656', '66', N'Thị trấn Liên Sơn'),
('24583', '656', '66', N'Xã Yang Tao'),
('24586', '656', '66', N'Xã Bông Krang'),
('24589', '656', '66', N'Xã Đắk Liêng'),
('24592', '656', '66', N'Xã Buôn Triết'),
('24595', '656', '66', N'Xã Buôn Tría'),
('24598', '656', '66', N'Xã Đắk Phơi'),
('24601', '656', '66', N'Xã Đắk Nuê'),
('24604', '656', '66', N'Xã Krông Nô'),
('24607', '656', '66', N'Xã Nam Ka'),
('24610', '656', '66', N'Xã Ea R''Bin'),
('24540', '657', '66', N'Xã Ea Ning'),
('24541', '657', '66', N'Xã Cư Ê Wi'),
('24544', '657', '66', N'Xã Ea Ktur'),
('24547', '657', '66', N'Xã Ea Tiêu'),
('24550', '657', '66', N'Xã Ea BHốk'),
('24553', '657', '66', N'Xã Ea Hu'),
('24561', '657', '66', N'Xã Dray Bhăng'),
('24562', '657', '66', N'Xã Hòa Hiệp'),
('24611', '660', '67', N'Phường Nghĩa Đức'),
('24612', '660', '67', N'Phường Nghĩa Thành'),
('24614', '660', '67', N'Phường Nghĩa Phú'),
('24615', '660', '67', N'Phường Nghĩa Tân'),
('24617', '660', '67', N'Phường Nghĩa Trung'),
('24618', '660', '67', N'Xã Đăk R''Moan'),
('24619', '660', '67', N'Phường Quảng Thành'),
('24628', '660', '67', N'Xã Đắk Nia'),
('24616', '661', '67', N'Xã Quảng Sơn'),
('24620', '661', '67', N'Xã Quảng Hoà'),
('24622', '661', '67', N'Xã Đắk Ha'),
('24625', '661', '67', N'Xã Đắk R''Măng'),
('24631', '661', '67', N'Xã Quảng Khê'),
('24634', '661', '67', N'Xã Đắk Plao'),
('24637', '661', '67', N'Xã Đắk Som'),
('24640', '662', '67', N'Thị trấn Ea T''Ling'),
('24643', '662', '67', N'Xã Đắk Wil'),
('24646', '662', '67', N'Xã Ea Pô'),
('24649', '662', '67', N'Xã Nam Dong'),
('24652', '662', '67', N'Xã Đắk DRông'),
('24655', '662', '67', N'Xã Tâm Thắng'),
('24658', '662', '67', N'Xã Cư Knia'),
('24661', '662', '67', N'Xã Trúc Sơn'),
('24664', '663', '67', N'Thị trấn Đắk Mil'),
('24667', '663', '67', N'Xã Đắk Lao'),
('24670', '663', '67', N'Xã Đắk R''La'),
('24673', '663', '67', N'Xã Đắk Gằn'),
('24676', '663', '67', N'Xã Đức Mạnh'),
('24677', '663', '67', N'Xã Đắk N''Drót'),
('24678', '663', '67', N'Xã Long Sơn'),
('24679', '663', '67', N'Xã Đắk Sắk'),
('24682', '663', '67', N'Xã Thuận An'),
('24685', '663', '67', N'Xã Đức Minh'),
('24688', '664', '67', N'Thị trấn Đắk Mâm'),
('24691', '664', '67', N'Xã Đắk Sôr'),
('24692', '664', '67', N'Xã Nam Xuân'),
('24694', '664', '67', N'Xã Buôn Choah'),
('24697', '664', '67', N'Xã Nam Đà'),
('24699', '664', '67', N'Xã Tân Thành'),
('24700', '664', '67', N'Xã Đắk Drô'),
('24703', '664', '67', N'Xã Nâm Nung'),
('24706', '664', '67', N'Xã Đức Xuyên'),
('24709', '664', '67', N'Xã Đắk Nang'),
('24712', '664', '67', N'Xã Quảng Phú'),
('24715', '664', '67', N'Xã Nâm N''Đir'),
('24717', '665', '67', N'Thị trấn Đức An'),
('24718', '665', '67', N'Xã Đắk Môl'),
('24719', '665', '67', N'Xã Đắk Hòa'),
('24721', '665', '67', N'Xã Nam Bình'),
('24722', '665', '67', N'Xã Thuận Hà'),
('24724', '665', '67', N'Xã Thuận Hạnh'),
('24727', '665', '67', N'Xã Đắk N''Dung'),
('24728', '665', '67', N'Xã Nâm N''Jang'),
('24730', '665', '67', N'Xã Trường Xuân'),
('24733', '666', '67', N'Thị trấn Kiến Đức'),
('24745', '666', '67', N'Xã Quảng Tín'),
('24750', '666', '67', N'Xã Đắk Wer'),
('24751', '666', '67', N'Xã Nhân Cơ'),
('24754', '666', '67', N'Xã Kiến Thành'),
('24756', '666', '67', N'Xã Nghĩa Thắng'),
('24757', '666', '67', N'Xã Đạo Nghĩa'),
('24760', '666', '67', N'Xã Đắk Sin'),
('24761', '666', '67', N'Xã Hưng Bình'),
('24763', '666', '67', N'Xã Đắk Ru'),
('24766', '666', '67', N'Xã Nhân Đạo'),
('24736', '667', '67', N'Xã Quảng Trực'),
('24739', '667', '67', N'Xã Đắk Búk So'),
('24740', '667', '67', N'Xã Quảng Tâm'),
('24742', '667', '67', N'Xã Đắk R''Tíh'),
('24746', '667', '67', N'Xã Đắk Ngo'),
('24748', '667', '67', N'Xã Quảng Tân'),
('24769', '672', '68', N'Phường 7'),
('24772', '672', '68', N'Phường 8'),
('24775', '672', '68', N'Phường 12'),
('24778', '672', '68', N'Phường 9'),
('24781', '672', '68', N'Phường 2'),
('24784', '672', '68', N'Phường 1'),
('24787', '672', '68', N'Phường 6'),
('24790', '672', '68', N'Phường 5'),
('24793', '672', '68', N'Phường 4'),
('24796', '672', '68', N'Phường 10'),
('24799', '672', '68', N'Phường 11'),
('24802', '672', '68', N'Phường 3'),
('24805', '672', '68', N'Xã Xuân Thọ'),
('24808', '672', '68', N'Xã Tà Nung')
) AS src ([Code], [DistrictCode], [ProvinceCode], [Name])
INNER JOIN [dbo].[VnDistrict] d ON d.[Code] = src.[DistrictCode]
INNER JOIN [dbo].[VnProvince] p ON p.[Id] = d.[ProvinceId] AND p.[Code] = src.[ProvinceCode]
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[VnWard] w WHERE w.[Code] = src.[Code])
  AND NOT EXISTS (SELECT 1 FROM [dbo].[VnWard] w WHERE w.[DistrictId] = d.[Id] AND w.[Name] = src.[Name]);
GO

-- Thêm mới: Chèn Phường/Xã còn thiếu vào đúng Quận/Huyện và Tỉnh/Thành phố, không ghi đè dữ liệu cũ.
INSERT INTO [dbo].[VnWard] ([DistrictId], [Code], [Name])
SELECT d.[Id], src.[Code], src.[Name]
FROM (VALUES
('24810', '672', '68', N'Xã Trạm Hành'),
('24811', '672', '68', N'Xã Xuân Trường'),
('24814', '673', '68', N'Phường Lộc Phát'),
('24817', '673', '68', N'Phường Lộc Tiến'),
('24820', '673', '68', N'Phường 2'),
('24823', '673', '68', N'Phường 1'),
('24826', '673', '68', N'Phường B''lao'),
('24829', '673', '68', N'Phường Lộc Sơn'),
('24832', '673', '68', N'Xã Đạm Bri'),
('24835', '673', '68', N'Xã Lộc Thanh'),
('24838', '673', '68', N'Xã Lộc Nga'),
('24841', '673', '68', N'Xã Lộc Châu'),
('24844', '673', '68', N'Xã Đại Lào'),
('24853', '674', '68', N'Xã Đạ Tông'),
('24856', '674', '68', N'Xã Đạ Long'),
('24859', '674', '68', N'Xã Đạ M'' Rong'),
('24874', '674', '68', N'Xã Liêng Srônh'),
('24875', '674', '68', N'Xã Đạ Rsal'),
('24877', '674', '68', N'Xã Rô Men'),
('24886', '674', '68', N'Xã Phi Liêng'),
('24889', '674', '68', N'Xã Đạ K'' Nàng'),
('24846', '675', '68', N'Thị trấn Lạc Dương'),
('24847', '675', '68', N'Xã Đạ Chais'),
('24848', '675', '68', N'Xã Đạ Nhim'),
('24850', '675', '68', N'Xã Đưng KNớ'),
('24862', '675', '68', N'Xã Lát'),
('24865', '675', '68', N'Xã Đạ Sar'),
('24868', '676', '68', N'Thị trấn Nam Ban'),
('24871', '676', '68', N'Thị trấn Đinh Văn'),
('24880', '676', '68', N'Xã Phú Sơn'),
('24883', '676', '68', N'Xã Phi Tô'),
('24892', '676', '68', N'Xã Mê Linh'),
('24895', '676', '68', N'Xã Đạ Đờn'),
('24898', '676', '68', N'Xã Phúc Thọ'),
('24901', '676', '68', N'Xã Đông Thanh'),
('24904', '676', '68', N'Xã Gia Lâm'),
('24907', '676', '68', N'Xã Tân Thanh'),
('24910', '676', '68', N'Xã Tân Văn'),
('24913', '676', '68', N'Xã Hoài Đức'),
('24916', '676', '68', N'Xã Tân Hà'),
('24919', '676', '68', N'Xã Liên Hà'),
('24922', '676', '68', N'Xã Đan Phượng'),
('24925', '676', '68', N'Xã Nam Hà'),
('24928', '677', '68', N'Thị trấn D''Ran'),
('24931', '677', '68', N'Thị trấn Thạnh Mỹ'),
('24934', '677', '68', N'Xã Lạc Xuân'),
('24937', '677', '68', N'Xã Đạ Ròn'),
('24940', '677', '68', N'Xã Lạc Lâm'),
('24943', '677', '68', N'Xã Ka Đô'),
('24949', '677', '68', N'Xã Ka Đơn'),
('24952', '677', '68', N'Xã Tu Tra'),
('24955', '677', '68', N'Xã Quảng Lập'),
('24958', '678', '68', N'Thị trấn Liên Nghĩa'),
('24961', '678', '68', N'Xã Hiệp An'),
('24964', '678', '68', N'Xã Liên Hiệp'),
('24967', '678', '68', N'Xã Hiệp Thạnh'),
('24970', '678', '68', N'Xã Bình Thạnh'),
('24973', '678', '68', N'Xã N''Thol Hạ'),
('24976', '678', '68', N'Xã Tân Hội'),
('24979', '678', '68', N'Xã Tân Thành'),
('24982', '678', '68', N'Xã Phú Hội'),
('24985', '678', '68', N'Xã Ninh Gia'),
('24988', '678', '68', N'Xã Tà Năng'),
('24989', '678', '68', N'Xã Đa Quyn'),
('24991', '678', '68', N'Xã Tà Hine'),
('24994', '678', '68', N'Xã Đà Loan'),
('24997', '678', '68', N'Xã Ninh Loan'),
('25000', '679', '68', N'Thị trấn Di Linh'),
('25003', '679', '68', N'Xã Đinh Trang Thượng'),
('25006', '679', '68', N'Xã Tân Thượng'),
('25007', '679', '68', N'Xã Tân Lâm'),
('25009', '679', '68', N'Xã Tân Châu'),
('25012', '679', '68', N'Xã Tân Nghĩa'),
('25015', '679', '68', N'Xã Gia Hiệp'),
('25018', '679', '68', N'Xã Đinh Lạc'),
('25021', '679', '68', N'Xã Tam Bố'),
('25024', '679', '68', N'Xã Đinh Trang Hòa'),
('25027', '679', '68', N'Xã Liên Đầm'),
('25030', '679', '68', N'Xã Gung Ré'),
('25033', '679', '68', N'Xã Bảo Thuận'),
('25036', '679', '68', N'Xã Hòa Ninh'),
('25039', '679', '68', N'Xã Hòa Trung'),
('25042', '679', '68', N'Xã Hòa Nam'),
('25045', '679', '68', N'Xã Hòa Bắc'),
('25048', '679', '68', N'Xã Sơn Điền'),
('25051', '679', '68', N'Xã Gia Bắc'),
('25054', '680', '68', N'Thị trấn Lộc Thắng'),
('25057', '680', '68', N'Xã Lộc Bảo'),
('25060', '680', '68', N'Xã Lộc Lâm'),
('25063', '680', '68', N'Xã Lộc Phú'),
('25066', '680', '68', N'Xã Lộc Bắc'),
('25069', '680', '68', N'Xã B'' Lá'),
('25072', '680', '68', N'Xã Lộc Ngãi'),
('25075', '680', '68', N'Xã Lộc Quảng'),
('25078', '680', '68', N'Xã Lộc Tân'),
('25081', '680', '68', N'Xã Lộc Đức'),
('25084', '680', '68', N'Xã Lộc An'),
('25087', '680', '68', N'Xã Tân Lạc'),
('25090', '680', '68', N'Xã Lộc Thành'),
('25093', '680', '68', N'Xã Lộc Nam'),
('25096', '682', '68', N'Thị trấn Đạ M''ri'),
('25099', '682', '68', N'Thị trấn Ma Đa Guôi'),
('25102', '682', '68', N'Xã Đạ M''ri'),
('25105', '682', '68', N'Xã Hà Lâm'),
('25111', '682', '68', N'Xã Đạ Oai'),
('25114', '682', '68', N'Xã Bà Gia'),
('25117', '682', '68', N'Xã Ma Đa Guôi'),
('25126', '682', '68', N'Thị trấn Đạ Tẻh'),
('25129', '682', '68', N'Xã An Nhơn'),
('25132', '682', '68', N'Xã Quốc Oai'),
('25135', '682', '68', N'Xã Mỹ Đức'),
('25138', '682', '68', N'Xã Quảng Trị'),
('25141', '682', '68', N'Xã Đạ Lây'),
('25153', '682', '68', N'Xã Đạ Kho'),
('25156', '682', '68', N'Xã Đạ Pal'),
('25159', '682', '68', N'Thị trấn Cát Tiên'),
('25162', '682', '68', N'Xã Tiên Hoàng'),
('25165', '682', '68', N'Xã Phước Cát 2'),
('25168', '682', '68', N'Xã Gia Viễn'),
('25171', '682', '68', N'Xã Nam Ninh'),
('25174', '682', '68', N'Xã Mỹ Lâm'),
('25177', '682', '68', N'Xã Tư Nghĩa'),
('25180', '682', '68', N'Thị trấn Phước Cát'),
('25183', '682', '68', N'Xã Đức Phổ'),
('25186', '682', '68', N'Xã Phù Mỹ'),
('25189', '682', '68', N'Xã Quảng Ngãi'),
('25192', '682', '68', N'Xã Đồng Nai Thượng'),
('25216', '688', '70', N'Phường Thác Mơ'),
('25217', '688', '70', N'Phường Long Thủy'),
('25219', '688', '70', N'Phường Phước Bình'),
('25220', '688', '70', N'Phường Long Phước'),
('25237', '688', '70', N'Phường Sơn Giang'),
('25245', '688', '70', N'Xã Long Giang'),
('25249', '688', '70', N'Xã Phước Tín'),
('25195', '689', '70', N'Phường Tân Phú'),
('25198', '689', '70', N'Phường Tân Đồng'),
('25201', '689', '70', N'Phường Tân Bình'),
('25204', '689', '70', N'Phường Tân Xuân'),
('25205', '689', '70', N'Phường Tân Thiện'),
('25207', '689', '70', N'Xã Tân Thành'),
('25210', '689', '70', N'Phường Tiến Thành'),
('25213', '689', '70', N'Xã Tiến Hưng'),
('25320', '690', '70', N'Phường Hưng Chiến'),
('25324', '690', '70', N'Phường An Lộc'),
('25325', '690', '70', N'Phường Phú Thịnh'),
('25326', '690', '70', N'Phường Phú Đức'),
('25333', '690', '70', N'Xã Thanh Lương'),
('25336', '690', '70', N'Xã Thanh Phú'),
('25222', '691', '70', N'Xã Bù Gia Mập'),
('25225', '691', '70', N'Xã Đak Ơ'),
('25228', '691', '70', N'Xã Đức Hạnh'),
('25229', '691', '70', N'Xã Phú Văn'),
('25231', '691', '70', N'Xã Đa Kia'),
('25232', '691', '70', N'Xã Phước Minh'),
('25234', '691', '70', N'Xã Bình Thắng'),
('25267', '691', '70', N'Xã Phú Nghĩa'),
('25270', '692', '70', N'Thị trấn Lộc Ninh'),
('25273', '692', '70', N'Xã Lộc Hòa'),
('25276', '692', '70', N'Xã Lộc An'),
('25279', '692', '70', N'Xã Lộc Tấn'),
('25280', '692', '70', N'Xã Lộc Thạnh'),
('25282', '692', '70', N'Xã Lộc Hiệp'),
('25285', '692', '70', N'Xã Lộc Thiện'),
('25288', '692', '70', N'Xã Lộc Thuận'),
('25291', '692', '70', N'Xã Lộc Quang'),
('25292', '692', '70', N'Xã Lộc Phú'),
('25294', '692', '70', N'Xã Lộc Thành'),
('25297', '692', '70', N'Xã Lộc Thái'),
('25300', '692', '70', N'Xã Lộc Điền'),
('25303', '692', '70', N'Xã Lộc Hưng'),
('25305', '692', '70', N'Xã Lộc Thịnh'),
('25306', '692', '70', N'Xã Lộc Khánh'),
('25308', '693', '70', N'Thị trấn Thanh Bình'),
('25309', '693', '70', N'Xã Hưng Phước'),
('25310', '693', '70', N'Xã Phước Thiện'),
('25312', '693', '70', N'Xã Thiện Hưng'),
('25315', '693', '70', N'Xã Thanh Hòa'),
('25318', '693', '70', N'Xã Tân Thành'),
('25321', '693', '70', N'Xã Tân Tiến'),
('25327', '694', '70', N'Xã Thanh An'),
('25330', '694', '70', N'Xã An Khương'),
('25339', '694', '70', N'Xã An Phú'),
('25342', '694', '70', N'Xã Tân Lợi'),
('25345', '694', '70', N'Xã Tân Hưng'),
('25348', '694', '70', N'Xã Minh Đức'),
('25349', '694', '70', N'Xã Minh Tâm'),
('25351', '694', '70', N'Xã Phước An'),
('25354', '694', '70', N'Xã Thanh Bình'),
('25357', '694', '70', N'Thị trấn Tân Khai'),
('25360', '694', '70', N'Xã Đồng Nơ'),
('25361', '694', '70', N'Xã Tân Hiệp'),
('25438', '694', '70', N'Xã Tân Quan'),
('25363', '695', '70', N'Thị trấn Tân Phú'),
('25366', '695', '70', N'Xã Thuận Lợi'),
('25369', '695', '70', N'Xã Đồng Tâm'),
('25372', '695', '70', N'Xã Tân Phước'),
('25375', '695', '70', N'Xã Tân Hưng'),
('25378', '695', '70', N'Xã Tân Lợi'),
('25381', '695', '70', N'Xã Tân Lập'),
('25384', '695', '70', N'Xã Tân Hòa'),
('25387', '695', '70', N'Xã Thuận Phú'),
('25390', '695', '70', N'Xã Đồng Tiến'),
('25393', '695', '70', N'Xã Tân Tiến'),
('25396', '696', '70', N'Thị trấn Đức Phong'),
('25398', '696', '70', N'Xã Đường 10'),
('25399', '696', '70', N'Xã Đak Nhau'),
('25400', '696', '70', N'Xã Phú Sơn'),
('25402', '696', '70', N'Xã Thọ Sơn'),
('25404', '696', '70', N'Xã Bình Minh'),
('25405', '696', '70', N'Xã Bom Bo'),
('25408', '696', '70', N'Xã Minh Hưng'),
('25411', '696', '70', N'Xã Đoàn Kết'),
('25414', '696', '70', N'Xã Đồng Nai'),
('25417', '696', '70', N'Xã Đức Liễu'),
('25420', '696', '70', N'Xã Thống Nhất'),
('25423', '696', '70', N'Xã Nghĩa Trung'),
('25424', '696', '70', N'Xã Nghĩa Bình'),
('25426', '696', '70', N'Xã Đăng Hà'),
('25429', '696', '70', N'Xã Phước Sơn'),
('25432', '697', '70', N'Phường Hưng Long'),
('25433', '697', '70', N'Phường Thành Tâm'),
('25435', '697', '70', N'Xã Minh Lập'),
('25439', '697', '70', N'Xã Quang Minh'),
('25441', '697', '70', N'Phường Minh Hưng'),
('25444', '697', '70', N'Phường Minh Long'),
('25447', '697', '70', N'Phường Minh Thành'),
('25450', '697', '70', N'Xã Nha Bích'),
('25453', '697', '70', N'Xã Minh Thắng'),
('25240', '698', '70', N'Xã Long Bình'),
('25243', '698', '70', N'Xã Bình Tân'),
('25244', '698', '70', N'Xã Bình Sơn'),
('25246', '698', '70', N'Xã Long Hưng'),
('25250', '698', '70', N'Xã Phước Tân'),
('25252', '698', '70', N'Xã Bù Nho'),
('25255', '698', '70', N'Xã Long Hà'),
('25258', '698', '70', N'Xã Long Tân'),
('25261', '698', '70', N'Xã Phú Trung'),
('25264', '698', '70', N'Xã Phú Riềng'),
('25456', '703', '72', N'Phường 1'),
('25459', '703', '72', N'Phường 3'),
('25462', '703', '72', N'Phường 4'),
('25465', '703', '72', N'Phường Hiệp Ninh'),
('25468', '703', '72', N'Phường 2'),
('25471', '703', '72', N'Xã Thạnh Tân'),
('25474', '703', '72', N'Xã Tân Bình'),
('25477', '703', '72', N'Xã Bình Minh'),
('25480', '703', '72', N'Phường Ninh Sơn'),
('25483', '703', '72', N'Phường Ninh Thạnh'),
('25486', '705', '72', N'Thị trấn Tân Biên'),
('25489', '705', '72', N'Xã Tân Lập'),
('25492', '705', '72', N'Xã Thạnh Bắc'),
('25495', '705', '72', N'Xã Tân Bình'),
('25498', '705', '72', N'Xã Thạnh Bình'),
('25501', '705', '72', N'Xã Thạnh Tây'),
('25504', '705', '72', N'Xã Hòa Hiệp'),
('25507', '705', '72', N'Xã Tân Phong'),
('25510', '705', '72', N'Xã Mỏ Công'),
('25513', '705', '72', N'Xã Trà Vong'),
('25516', '706', '72', N'Thị trấn Tân Châu'),
('25519', '706', '72', N'Xã Tân Hà'),
('25522', '706', '72', N'Xã Tân Đông'),
('25525', '706', '72', N'Xã Tân Hội'),
('25528', '706', '72', N'Xã Tân Hòa'),
('25531', '706', '72', N'Xã Suối Ngô'),
('25534', '706', '72', N'Xã Suối Dây'),
('25537', '706', '72', N'Xã Tân Hiệp'),
('25540', '706', '72', N'Xã Thạnh Đông'),
('25543', '706', '72', N'Xã Tân Thành'),
('25546', '706', '72', N'Xã Tân Phú'),
('25549', '706', '72', N'Xã Tân Hưng'),
('25552', '707', '72', N'Thị trấn Dương Minh Châu'),
('25555', '707', '72', N'Xã Suối Đá'),
('25558', '707', '72', N'Xã Phan'),
('25561', '707', '72', N'Xã Phước Ninh'),
('25564', '707', '72', N'Xã Phước Minh'),
('25567', '707', '72', N'Xã Bàu Năng'),
('25570', '707', '72', N'Xã Chà Là'),
('25573', '707', '72', N'Xã Cầu Khởi'),
('25576', '707', '72', N'Xã Bến Củi'),
('25579', '707', '72', N'Xã Lộc Ninh'),
('25582', '707', '72', N'Xã Truông Mít'),
('25585', '708', '72', N'Thị trấn Châu Thành'),
('25588', '708', '72', N'Xã Hảo Đước'),
('25591', '708', '72', N'Xã Phước Vinh'),
('25594', '708', '72', N'Xã Đồng Khởi'),
('25597', '708', '72', N'Xã Thái Bình'),
('25600', '708', '72', N'Xã An Cơ'),
('25603', '708', '72', N'Xã Biên Giới'),
('25606', '708', '72', N'Xã Hòa Thạnh'),
('25609', '708', '72', N'Xã Trí Bình'),
('25612', '708', '72', N'Xã Hòa Hội'),
('25615', '708', '72', N'Xã An Bình'),
('25618', '708', '72', N'Xã Thanh Điền'),
('25621', '708', '72', N'Xã Thành Long'),
('25624', '708', '72', N'Xã Ninh Điền'),
('25627', '708', '72', N'Xã Long Vĩnh'),
('25630', '709', '72', N'Phường Long Hoa'),
('25633', '709', '72', N'Phường Hiệp Tân'),
('25636', '709', '72', N'Phường Long Thành Bắc'),
('25639', '709', '72', N'Xã Trường Hòa'),
('25642', '709', '72', N'Xã Trường Đông'),
('25645', '709', '72', N'Phường Long Thành Trung'),
('25648', '709', '72', N'Xã Trường Tây'),
('25651', '709', '72', N'Xã Long Thành Nam'),
('25654', '710', '72', N'Thị trấn Gò Dầu'),
('25657', '710', '72', N'Xã Thạnh Đức'),
('25660', '710', '72', N'Xã Cẩm Giang'),
('25663', '710', '72', N'Xã Hiệp Thạnh'),
('25666', '710', '72', N'Xã Bàu Đồn'),
('25669', '710', '72', N'Xã Phước Thạnh'),
('25672', '710', '72', N'Xã Phước Đông'),
('25675', '710', '72', N'Xã Phước Trạch'),
('25678', '710', '72', N'Xã Thanh Phước'),
('25681', '711', '72', N'Thị trấn Bến Cầu'),
('25684', '711', '72', N'Xã Long Chữ'),
('25687', '711', '72', N'Xã Long Phước'),
('25690', '711', '72', N'Xã Long Giang'),
('25693', '711', '72', N'Xã Tiên Thuận'),
('25696', '711', '72', N'Xã Long Khánh'),
('25699', '711', '72', N'Xã Lợi Thuận'),
('25702', '711', '72', N'Xã Long Thuận'),
('25705', '711', '72', N'Xã An Thạnh'),
('25708', '712', '72', N'Phường Trảng Bàng'),
('25711', '712', '72', N'Xã Đôn Thuận'),
('25714', '712', '72', N'Xã Hưng Thuận'),
('25717', '712', '72', N'Phường Lộc Hưng'),
('25720', '712', '72', N'Phường Gia Lộc'),
('25723', '712', '72', N'Phường Gia Bình'),
('25729', '712', '72', N'Xã Phước Bình'),
('25732', '712', '72', N'Phường An Tịnh'),
('25735', '712', '72', N'Phường An Hòa'),
('25738', '712', '72', N'Xã Phước Chỉ'),
('25741', '718', '74', N'Phường Hiệp Thành'),
('25744', '718', '74', N'Phường Phú Lợi'),
('25747', '718', '74', N'Phường Phú Cường'),
('25750', '718', '74', N'Phường Phú Hòa'),
('25753', '718', '74', N'Phường Phú Thọ'),
('25756', '718', '74', N'Phường Chánh Nghĩa'),
('25759', '718', '74', N'Phường Định Hoà'),
('25760', '718', '74', N'Phường Hoà Phú'),
('25762', '718', '74', N'Phường Phú Mỹ'),
('25763', '718', '74', N'Phường Phú Tân'),
('25765', '718', '74', N'Phường Tân An'),
('25768', '718', '74', N'Phường Hiệp An'),
('25771', '718', '74', N'Phường Tương Bình Hiệp'),
('25774', '718', '74', N'Phường Chánh Mỹ'),
('25816', '719', '74', N'Xã Trừ Văn Thố'),
('25819', '719', '74', N'Xã Cây Trường II'),
('25822', '719', '74', N'Thị trấn Lai Uyên'),
('25825', '719', '74', N'Xã Tân Hưng'),
('25828', '719', '74', N'Xã Long Nguyên'),
('25831', '719', '74', N'Xã Hưng Hòa'),
('25834', '719', '74', N'Xã Lai Hưng'),
('25777', '720', '74', N'Thị trấn Dầu Tiếng'),
('25780', '720', '74', N'Xã Minh Hoà'),
('25783', '720', '74', N'Xã Minh Thạnh'),
('25786', '720', '74', N'Xã Minh Tân'),
('25789', '720', '74', N'Xã Định An'),
('25792', '720', '74', N'Xã Long Hoà'),
('25795', '720', '74', N'Xã Định Thành'),
('25798', '720', '74', N'Xã Định Hiệp'),
('25801', '720', '74', N'Xã An Lập'),
('25804', '720', '74', N'Xã Long Tân'),
('25807', '720', '74', N'Xã Thanh An'),
('25810', '720', '74', N'Xã Thanh Tuyền'),
('25813', '721', '74', N'Phường Mỹ Phước'),
('25837', '721', '74', N'Phường Chánh Phú Hòa'),
('25840', '721', '74', N'Phường An Điền'),
('25843', '721', '74', N'Phường An Tây'),
('25846', '721', '74', N'Phường Thới Hòa'),
('25849', '721', '74', N'Phường Hòa Lợi'),
('25852', '721', '74', N'Phường Tân Định'),
('25855', '721', '74', N'Xã Phú An'),
('25858', '722', '74', N'Thị trấn Phước Vĩnh'),
('25861', '722', '74', N'Xã An Linh'),
('25864', '722', '74', N'Xã Phước Sang'),
('25865', '722', '74', N'Xã An Thái'),
('25867', '722', '74', N'Xã An Long'),
('25870', '722', '74', N'Xã An Bình'),
('25873', '722', '74', N'Xã Tân Hiệp'),
('25876', '722', '74', N'Xã Tam Lập'),
('25879', '722', '74', N'Xã Tân Long'),
('25882', '722', '74', N'Xã Vĩnh Hoà'),
('25885', '722', '74', N'Xã Phước Hoà'),
('25888', '723', '74', N'Phường Uyên Hưng'),
('25891', '723', '74', N'Phường Tân Phước Khánh'),
('25912', '723', '74', N'Phường Vĩnh Tân'),
('25915', '723', '74', N'Phường Hội Nghĩa'),
('25920', '723', '74', N'Phường Tân Hiệp'),
('25921', '723', '74', N'Phường Khánh Bình'),
('25924', '723', '74', N'Phường Phú Chánh'),
('25930', '723', '74', N'Xã Bạch Đằng'),
('25933', '723', '74', N'Phường Tân Vĩnh Hiệp'),
('25936', '723', '74', N'Phường Thạnh Phước'),
('25937', '723', '74', N'Xã Thạnh Hội'),
('25939', '723', '74', N'Phường Thái Hòa'),
('25942', '724', '74', N'Phường Dĩ An'),
('25945', '724', '74', N'Phường Tân Bình'),
('25948', '724', '74', N'Phường Tân Đông Hiệp'),
('25951', '724', '74', N'Phường Bình An'),
('25954', '724', '74', N'Phường Bình Thắng'),
('25957', '724', '74', N'Phường Đông Hòa'),
('25960', '724', '74', N'Phường An Bình'),
('25963', '725', '74', N'Phường An Thạnh'),
('25966', '725', '74', N'Phường Lái Thiêu'),
('25969', '725', '74', N'Phường Bình Chuẩn'),
('25972', '725', '74', N'Phường Thuận Giao'),
('25975', '725', '74', N'Phường An Phú'),
('25978', '725', '74', N'Phường Hưng Định'),
('25981', '725', '74', N'Xã An Sơn'),
('25984', '725', '74', N'Phường Bình Nhâm'),
('25987', '725', '74', N'Phường Bình Hòa'),
('25990', '725', '74', N'Phường Vĩnh Phú'),
('25894', '726', '74', N'Xã Tân Định'),
('25897', '726', '74', N'Xã Bình Mỹ'),
('25900', '726', '74', N'Thị trấn Tân Bình'),
('25903', '726', '74', N'Xã Tân Lập'),
('25906', '726', '74', N'Thị trấn Tân Thành'),
('25907', '726', '74', N'Xã Đất Cuốc'),
('25908', '726', '74', N'Xã Hiếu Liêm'),
('25909', '726', '74', N'Xã Lạc An'),
('25918', '726', '74', N'Xã Tân Mỹ'),
('25927', '726', '74', N'Xã Thường Tân'),
('25993', '731', '75', N'Phường Trảng Dài'),
('25996', '731', '75', N'Phường Tân Phong'),
('25999', '731', '75', N'Phường Tân Biên'),
('26002', '731', '75', N'Phường Hố Nai'),
('26005', '731', '75', N'Phường Tân Hòa'),
('26008', '731', '75', N'Phường Tân Hiệp'),
('26011', '731', '75', N'Phường Bửu Long'),
('26014', '731', '75', N'Phường Tân Mai'),
('26017', '731', '75', N'Phường Tam Hiệp'),
('26020', '731', '75', N'Phường Long Bình'),
('26023', '731', '75', N'Phường Quang Vinh'),
('26029', '731', '75', N'Phường Thống Nhất'),
('26041', '731', '75', N'Phường Trung Dũng'),
('26047', '731', '75', N'Phường Bình Đa'),
('26050', '731', '75', N'Phường An Bình'),
('26053', '731', '75', N'Phường Bửu Hòa'),
('26056', '731', '75', N'Phường Long Bình Tân'),
('26059', '731', '75', N'Phường Tân Vạn'),
('26062', '731', '75', N'Phường Tân Hạnh'),
('26065', '731', '75', N'Phường Hiệp Hòa'),
('26068', '731', '75', N'Phường Hóa An'),
('26371', '731', '75', N'Phường An Hòa'),
('26374', '731', '75', N'Phường Tam Phước'),
('26377', '731', '75', N'Phường Phước Tân'),
('26380', '731', '75', N'Xã Long Hưng'),
('26077', '732', '75', N'Phường Xuân Bình'),
('26080', '732', '75', N'Phường Xuân An'),
('26083', '732', '75', N'Phường Xuân Hoà'),
('26086', '732', '75', N'Phường Phú Bình'),
('26089', '732', '75', N'Xã Bình Lộc'),
('26092', '732', '75', N'Xã Bảo Quang'),
('26095', '732', '75', N'Phường Suối Tre'),
('26098', '732', '75', N'Phường Bảo Vinh'),
('26101', '732', '75', N'Phường Xuân Lập'),
('26104', '732', '75', N'Phường Bàu Sen'),
('26107', '732', '75', N'Xã Bàu Trâm'),
('26110', '732', '75', N'Phường Xuân Tân'),
('26113', '732', '75', N'Xã Hàng Gòn'),
('26116', '734', '75', N'Thị trấn Tân Phú'),
('26119', '734', '75', N'Xã Dak Lua'),
('26122', '734', '75', N'Xã Nam Cát Tiên'),
('26125', '734', '75', N'Xã Phú An'),
('26131', '734', '75', N'Xã Tà Lài'),
('26134', '734', '75', N'Xã Phú Lập'),
('26140', '734', '75', N'Xã Phú Thịnh'),
('26143', '734', '75', N'Xã Thanh Sơn'),
('26146', '734', '75', N'Xã Phú Sơn'),
('26149', '734', '75', N'Xã Phú Xuân'),
('26152', '734', '75', N'Xã Phú Lộc'),
('26155', '734', '75', N'Xã Phú Lâm'),
('26158', '734', '75', N'Xã Phú Bình'),
('26161', '734', '75', N'Xã Phú Thanh'),
('26164', '734', '75', N'Xã Trà Cổ'),
('26167', '734', '75', N'Xã Phú Điền'),
('26170', '735', '75', N'Thị trấn Vĩnh An'),
('26173', '735', '75', N'Xã Phú Lý'),
('26176', '735', '75', N'Xã Trị An'),
('26179', '735', '75', N'Xã Tân An'),
('26182', '735', '75', N'Xã Vĩnh Tân'),
('26185', '735', '75', N'Xã Bình Lợi'),
('26188', '735', '75', N'Xã Thạnh Phú'),
('26191', '735', '75', N'Xã Thiện Tân'),
('26194', '735', '75', N'Xã Tân Bình'),
('26200', '735', '75', N'Xã Mã Đà'),
('26206', '736', '75', N'Thị trấn Định Quán'),
('26209', '736', '75', N'Xã Thanh Sơn'),
('26212', '736', '75', N'Xã Phú Tân'),
('26215', '736', '75', N'Xã Phú Vinh'),
('26218', '736', '75', N'Xã Phú Lợi'),
('26221', '736', '75', N'Xã Phú Hòa'),
('26224', '736', '75', N'Xã Ngọc Định'),
('26227', '736', '75', N'Xã La Ngà'),
('26230', '736', '75', N'Xã Gia Canh'),
('26233', '736', '75', N'Xã Phú Ngọc'),
('26236', '736', '75', N'Xã Phú Cường'),
('26239', '736', '75', N'Xã Túc Trưng'),
('26242', '736', '75', N'Xã Phú Túc')
) AS src ([Code], [DistrictCode], [ProvinceCode], [Name])
INNER JOIN [dbo].[VnDistrict] d ON d.[Code] = src.[DistrictCode]
INNER JOIN [dbo].[VnProvince] p ON p.[Id] = d.[ProvinceId] AND p.[Code] = src.[ProvinceCode]
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[VnWard] w WHERE w.[Code] = src.[Code])
  AND NOT EXISTS (SELECT 1 FROM [dbo].[VnWard] w WHERE w.[DistrictId] = d.[Id] AND w.[Name] = src.[Name]);
GO

-- Thêm mới: Chèn Phường/Xã còn thiếu vào đúng Quận/Huyện và Tỉnh/Thành phố, không ghi đè dữ liệu cũ.
INSERT INTO [dbo].[VnWard] ([DistrictId], [Code], [Name])
SELECT d.[Id], src.[Code], src.[Name]
FROM (VALUES
('26245', '736', '75', N'Xã Suối Nho'),
('26248', '737', '75', N'Thị trấn Trảng Bom'),
('26251', '737', '75', N'Xã Thanh Bình'),
('26254', '737', '75', N'Xã Cây Gáo'),
('26257', '737', '75', N'Xã Bàu Hàm'),
('26260', '737', '75', N'Xã Sông Thao'),
('26263', '737', '75', N'Xã Sông Trầu'),
('26266', '737', '75', N'Xã Đông Hoà'),
('26269', '737', '75', N'Xã Bắc Sơn'),
('26272', '737', '75', N'Xã Hố Nai 3'),
('26275', '737', '75', N'Xã Tây Hoà'),
('26278', '737', '75', N'Xã Bình Minh'),
('26281', '737', '75', N'Xã Trung Hoà'),
('26284', '737', '75', N'Xã Đồi 61'),
('26287', '737', '75', N'Xã Hưng Thịnh'),
('26290', '737', '75', N'Xã Quảng Tiến'),
('26293', '737', '75', N'Xã Giang Điền'),
('26296', '737', '75', N'Xã An Viễn'),
('26299', '738', '75', N'Xã Gia Tân 1'),
('26302', '738', '75', N'Xã Gia Tân 2'),
('26305', '738', '75', N'Xã Gia Tân 3'),
('26308', '738', '75', N'Xã Gia Kiệm'),
('26311', '738', '75', N'Xã Quang Trung'),
('26314', '738', '75', N'Xã Bàu Hàm 2'),
('26317', '738', '75', N'Xã Hưng Lộc'),
('26320', '738', '75', N'Xã Lộ 25'),
('26323', '738', '75', N'Xã Xuân Thiện'),
('26326', '738', '75', N'Thị trấn Dầu Giây'),
('26329', '739', '75', N'Xã Sông Nhạn'),
('26332', '739', '75', N'Xã Xuân Quế'),
('26335', '739', '75', N'Xã Nhân Nghĩa'),
('26338', '739', '75', N'Xã Xuân Đường'),
('26341', '739', '75', N'Thị trấn Long Giao'),
('26344', '739', '75', N'Xã Xuân Mỹ'),
('26347', '739', '75', N'Xã Thừa Đức'),
('26350', '739', '75', N'Xã Bảo Bình'),
('26353', '739', '75', N'Xã Xuân Bảo'),
('26356', '739', '75', N'Xã Xuân Tây'),
('26359', '739', '75', N'Xã Xuân Đông'),
('26362', '739', '75', N'Xã Sông Ray'),
('26365', '739', '75', N'Xã Lâm San'),
('26368', '740', '75', N'Thị trấn Long Thành'),
('26383', '740', '75', N'Xã An Phước'),
('26386', '740', '75', N'Xã Bình An'),
('26389', '740', '75', N'Xã Long Đức'),
('26392', '740', '75', N'Xã Lộc An'),
('26395', '740', '75', N'Xã Bình Sơn'),
('26398', '740', '75', N'Xã Tam An'),
('26401', '740', '75', N'Xã Cẩm Đường'),
('26404', '740', '75', N'Xã Long An'),
('26410', '740', '75', N'Xã Bàu Cạn'),
('26413', '740', '75', N'Xã Long Phước'),
('26416', '740', '75', N'Xã Phước Bình'),
('26419', '740', '75', N'Xã Tân Hiệp'),
('26422', '740', '75', N'Xã Phước Thái'),
('26425', '741', '75', N'Thị trấn Gia Ray'),
('26428', '741', '75', N'Xã Xuân Bắc'),
('26431', '741', '75', N'Xã Suối Cao'),
('26434', '741', '75', N'Xã Xuân Thành'),
('26437', '741', '75', N'Xã Xuân Thọ'),
('26440', '741', '75', N'Xã Xuân Trường'),
('26443', '741', '75', N'Xã Xuân Hòa'),
('26446', '741', '75', N'Xã Xuân Hưng'),
('26449', '741', '75', N'Xã Xuân Tâm'),
('26452', '741', '75', N'Xã Suối Cát'),
('26455', '741', '75', N'Xã Xuân Hiệp'),
('26458', '741', '75', N'Xã Xuân Phú'),
('26461', '741', '75', N'Xã Xuân Định'),
('26464', '741', '75', N'Xã Bảo Hoà'),
('26467', '741', '75', N'Xã Lang Minh'),
('26470', '742', '75', N'Xã Phước Thiền'),
('26473', '742', '75', N'Xã Long Tân'),
('26476', '742', '75', N'Xã Đại Phước'),
('26479', '742', '75', N'Thị trấn Hiệp Phước'),
('26482', '742', '75', N'Xã Phú Hữu'),
('26485', '742', '75', N'Xã Phú Hội'),
('26488', '742', '75', N'Xã Phú Thạnh'),
('26491', '742', '75', N'Xã Phú Đông'),
('26494', '742', '75', N'Xã Long Thọ'),
('26497', '742', '75', N'Xã Vĩnh Thanh'),
('26500', '742', '75', N'Xã Phước Khánh'),
('26503', '742', '75', N'Xã Phước An'),
('26506', '747', '77', N'Phường 1'),
('26508', '747', '77', N'Phường Thắng Tam'),
('26509', '747', '77', N'Phường 2'),
('26512', '747', '77', N'Phường 3'),
('26515', '747', '77', N'Phường 4'),
('26518', '747', '77', N'Phường 5'),
('26521', '747', '77', N'Phường Thắng Nhì'),
('26524', '747', '77', N'Phường 7'),
('26526', '747', '77', N'Phường Nguyễn An Ninh'),
('26527', '747', '77', N'Phường 8'),
('26530', '747', '77', N'Phường 9'),
('26533', '747', '77', N'Phường Thắng Nhất'),
('26535', '747', '77', N'Phường Rạch Dừa'),
('26536', '747', '77', N'Phường 10'),
('26539', '747', '77', N'Phường 11'),
('26542', '747', '77', N'Phường 12'),
('26545', '747', '77', N'Xã Long Sơn'),
('26548', '748', '77', N'Phường Phước Hưng'),
('26554', '748', '77', N'Phường Phước Nguyên'),
('26557', '748', '77', N'Phường Long Toàn'),
('26558', '748', '77', N'Phường Long Tâm'),
('26560', '748', '77', N'Phường Phước Trung'),
('26563', '748', '77', N'Phường Long Hương'),
('26566', '748', '77', N'Phường Kim Dinh'),
('26567', '748', '77', N'Xã Tân Hưng'),
('26569', '748', '77', N'Xã Long Phước'),
('26572', '748', '77', N'Xã Hoà Long'),
('26574', '750', '77', N'Xã Bàu Chinh'),
('26575', '750', '77', N'Thị trấn Ngãi Giao'),
('26578', '750', '77', N'Xã Bình Ba'),
('26581', '750', '77', N'Xã Suối Nghệ'),
('26584', '750', '77', N'Xã Xuân Sơn'),
('26587', '750', '77', N'Xã Sơn Bình'),
('26590', '750', '77', N'Xã Bình Giã'),
('26593', '750', '77', N'Xã Bình Trung'),
('26596', '750', '77', N'Xã Xà Bang'),
('26599', '750', '77', N'Xã Cù Bị'),
('26602', '750', '77', N'Xã Láng Lớn'),
('26605', '750', '77', N'Xã Quảng Thành'),
('26608', '750', '77', N'Thị trấn Kim Long'),
('26611', '750', '77', N'Xã Suối Rao'),
('26614', '750', '77', N'Xã Đá Bạc'),
('26617', '750', '77', N'Xã Nghĩa Thành'),
('26620', '751', '77', N'Thị trấn Phước Bửu'),
('26623', '751', '77', N'Xã Phước Thuận'),
('26626', '751', '77', N'Xã Phước Tân'),
('26629', '751', '77', N'Xã Xuyên Mộc'),
('26632', '751', '77', N'Xã Bông Trang'),
('26635', '751', '77', N'Xã Tân Lâm'),
('26638', '751', '77', N'Xã Bàu Lâm'),
('26641', '751', '77', N'Xã Hòa Bình'),
('26644', '751', '77', N'Xã Hòa Hưng'),
('26647', '751', '77', N'Xã Hòa Hiệp'),
('26650', '751', '77', N'Xã Hòa Hội'),
('26653', '751', '77', N'Xã Bưng Riềng'),
('26656', '751', '77', N'Xã Bình Châu'),
('26659', '753', '77', N'Thị trấn Long Điền'),
('26662', '753', '77', N'Thị trấn Long Hải'),
('26668', '753', '77', N'Xã Tam An'),
('26674', '753', '77', N'Xã Phước Tỉnh'),
('26677', '753', '77', N'Xã Phước Hưng'),
('26680', '753', '77', N'Thị trấn Đất Đỏ'),
('26683', '753', '77', N'Xã Phước Long Thọ'),
('26686', '753', '77', N'Xã Phước Hội'),
('26689', '753', '77', N'Thị trấn Phước Hải'),
('26695', '753', '77', N'Xã Long Tân'),
('26698', '753', '77', N'Xã Láng Dài'),
('26704', '754', '77', N'Phường Phú Mỹ'),
('26707', '754', '77', N'Xã Tân Hoà'),
('26710', '754', '77', N'Xã Tân Hải'),
('26713', '754', '77', N'Phường Phước Hoà'),
('26716', '754', '77', N'Phường Tân Phước'),
('26719', '754', '77', N'Phường Mỹ Xuân'),
('26722', '754', '77', N'Xã Sông Xoài'),
('26725', '754', '77', N'Phường Hắc Dịch'),
('26728', '754', '77', N'Xã Châu Pha'),
('26731', '754', '77', N'Xã Tóc Tiên'),
('26773', '761', '79', N'Phường Thới An'),
('26776', '761', '79', N'Phường Tân Chánh Hiệp'),
('26779', '761', '79', N'Phường An Phú Đông'),
('26782', '761', '79', N'Phường Tân Thới Hiệp'),
('26785', '761', '79', N'Phường Trung Mỹ Tây'),
('26787', '761', '79', N'Phường Tân Hưng Thuận'),
('26788', '761', '79', N'Phường Đông Hưng Thuận'),
('26791', '761', '79', N'Phường Tân Thới Nhất'),
('26872', '764', '79', N'Phường 15'),
('26875', '764', '79', N'Phường 17'),
('26876', '764', '79', N'Phường 6'),
('26878', '764', '79', N'Phường 16'),
('26881', '764', '79', N'Phường 12'),
('26882', '764', '79', N'Phường 14'),
('26884', '764', '79', N'Phường 10'),
('26887', '764', '79', N'Phường 5'),
('26890', '764', '79', N'Phường 1'),
('26898', '764', '79', N'Phường 8'),
('26899', '764', '79', N'Phường 11'),
('26902', '764', '79', N'Phường 3'),
('26905', '765', '79', N'Phường 13'),
('26908', '765', '79', N'Phường 11'),
('26911', '765', '79', N'Phường 27'),
('26914', '765', '79', N'Phường 26'),
('26917', '765', '79', N'Phường 12'),
('26920', '765', '79', N'Phường 25'),
('26923', '765', '79', N'Phường 5'),
('26926', '765', '79', N'Phường 7'),
('26935', '765', '79', N'Phường 14'),
('26941', '765', '79', N'Phường 2'),
('26944', '765', '79', N'Phường 1'),
('26950', '765', '79', N'Phường 17'),
('26956', '765', '79', N'Phường 22'),
('26959', '765', '79', N'Phường 19'),
('26962', '765', '79', N'Phường 28'),
('26965', '766', '79', N'Phường 2'),
('26968', '766', '79', N'Phường 4'),
('26971', '766', '79', N'Phường 12'),
('26974', '766', '79', N'Phường 13'),
('26977', '766', '79', N'Phường 1'),
('26980', '766', '79', N'Phường 3'),
('26983', '766', '79', N'Phường 11'),
('26986', '766', '79', N'Phường 7'),
('26989', '766', '79', N'Phường 5'),
('26992', '766', '79', N'Phường 10'),
('26995', '766', '79', N'Phường 6'),
('26998', '766', '79', N'Phường 8'),
('27001', '766', '79', N'Phường 9'),
('27004', '766', '79', N'Phường 14'),
('27007', '766', '79', N'Phường 15'),
('27010', '767', '79', N'Phường Tân Sơn Nhì'),
('27013', '767', '79', N'Phường Tây Thạnh'),
('27016', '767', '79', N'Phường Sơn Kỳ'),
('27019', '767', '79', N'Phường Tân Quý'),
('27022', '767', '79', N'Phường Tân Thành'),
('27025', '767', '79', N'Phường Phú Thọ Hòa'),
('27028', '767', '79', N'Phường Phú Thạnh'),
('27031', '767', '79', N'Phường Phú Trung'),
('27034', '767', '79', N'Phường Hòa Thạnh'),
('27037', '767', '79', N'Phường Hiệp Tân'),
('27040', '767', '79', N'Phường Tân Thới Hòa'),
('27043', '768', '79', N'Phường 4'),
('27046', '768', '79', N'Phường 5'),
('27049', '768', '79', N'Phường 9'),
('27052', '768', '79', N'Phường 7'),
('27058', '768', '79', N'Phường 1'),
('27061', '768', '79', N'Phường 2'),
('27064', '768', '79', N'Phường 8'),
('27067', '768', '79', N'Phường 15'),
('27070', '768', '79', N'Phường 10'),
('27073', '768', '79', N'Phường 11'),
('27085', '768', '79', N'Phường 13'),
('26794', '769', '79', N'Phường Linh Xuân'),
('26797', '769', '79', N'Phường Bình Chiểu'),
('26800', '769', '79', N'Phường Linh Trung'),
('26803', '769', '79', N'Phường Tam Bình'),
('26806', '769', '79', N'Phường Tam Phú'),
('26809', '769', '79', N'Phường Hiệp Bình Phước'),
('26812', '769', '79', N'Phường Hiệp Bình Chánh'),
('26815', '769', '79', N'Phường Linh Chiểu'),
('26818', '769', '79', N'Phường Linh Tây'),
('26821', '769', '79', N'Phường Linh Đông'),
('26824', '769', '79', N'Phường Bình Thọ'),
('26827', '769', '79', N'Phường Trường Thọ'),
('26830', '769', '79', N'Phường Long Bình'),
('26833', '769', '79', N'Phường Long Thạnh Mỹ'),
('26836', '769', '79', N'Phường Tân Phú'),
('26839', '769', '79', N'Phường Hiệp Phú'),
('26842', '769', '79', N'Phường Tăng Nhơn Phú A'),
('26845', '769', '79', N'Phường Tăng Nhơn Phú B'),
('26848', '769', '79', N'Phường Phước Long B'),
('26851', '769', '79', N'Phường Phước Long A'),
('26854', '769', '79', N'Phường Trường Thạnh'),
('26857', '769', '79', N'Phường Long Phước'),
('26860', '769', '79', N'Phường Long Trường'),
('26863', '769', '79', N'Phường Phước Bình'),
('26866', '769', '79', N'Phường Phú Hữu'),
('27088', '769', '79', N'Phường Thảo Điền'),
('27091', '769', '79', N'Phường An Phú'),
('27094', '769', '79', N'Phường An Khánh'),
('27097', '769', '79', N'Phường Bình Trưng Đông'),
('27100', '769', '79', N'Phường Bình Trưng Tây'),
('27109', '769', '79', N'Phường Cát Lái'),
('27112', '769', '79', N'Phường Thạnh Mỹ Lợi'),
('27115', '769', '79', N'Phường An Lợi Đông'),
('27118', '769', '79', N'Phường Thủ Thiêm'),
('27127', '770', '79', N'Phường 14'),
('27130', '770', '79', N'Phường 12'),
('27133', '770', '79', N'Phường 11'),
('27139', '770', '79', N'Phường Võ Thị Sáu'),
('27142', '770', '79', N'Phường 9'),
('27148', '770', '79', N'Phường 4'),
('27151', '770', '79', N'Phường 5'),
('27154', '770', '79', N'Phường 3'),
('27157', '770', '79', N'Phường 2'),
('27160', '770', '79', N'Phường 1'),
('27163', '771', '79', N'Phường 15'),
('27166', '771', '79', N'Phường 13'),
('27169', '771', '79', N'Phường 14'),
('27172', '771', '79', N'Phường 12'),
('27178', '771', '79', N'Phường 10'),
('27181', '771', '79', N'Phường 9'),
('27184', '771', '79', N'Phường 1'),
('27187', '771', '79', N'Phường 8'),
('27190', '771', '79', N'Phường 2'),
('27193', '771', '79', N'Phường 4'),
('27202', '771', '79', N'Phường 6'),
('27208', '772', '79', N'Phường 15'),
('27211', '772', '79', N'Phường 5'),
('27214', '772', '79', N'Phường 14'),
('27217', '772', '79', N'Phường 11'),
('27220', '772', '79', N'Phường 3'),
('27223', '772', '79', N'Phường 10'),
('27229', '772', '79', N'Phường 8'),
('27238', '772', '79', N'Phường 7'),
('27247', '772', '79', N'Phường 1'),
('27253', '772', '79', N'Phường 16'),
('27259', '773', '79', N'Phường 13'),
('27265', '773', '79', N'Phường 9'),
('27271', '773', '79', N'Phường 8'),
('27277', '773', '79', N'Phường 18'),
('27283', '773', '79', N'Phường 4'),
('27286', '773', '79', N'Phường 3'),
('27289', '773', '79', N'Phường 16'),
('27292', '773', '79', N'Phường 2'),
('27295', '773', '79', N'Phường 15'),
('27298', '773', '79', N'Phường 1'),
('27301', '774', '79', N'Phường 4'),
('27304', '774', '79', N'Phường 9'),
('27307', '774', '79', N'Phường 2'),
('27310', '774', '79', N'Phường 12'),
('27316', '774', '79', N'Phường 7'),
('27325', '774', '79', N'Phường 1'),
('27328', '774', '79', N'Phường 11'),
('27331', '774', '79', N'Phường 14'),
('27334', '774', '79', N'Phường 5'),
('27343', '774', '79', N'Phường 13'),
('27346', '775', '79', N'Phường 14'),
('27349', '775', '79', N'Phường 13'),
('27352', '775', '79', N'Phường 9'),
('27358', '775', '79', N'Phường 12'),
('27361', '775', '79', N'Phường 2'),
('27364', '775', '79', N'Phường 11'),
('27376', '775', '79', N'Phường 8'),
('27379', '775', '79', N'Phường 1'),
('27382', '775', '79', N'Phường 7'),
('27385', '775', '79', N'Phường 10'),
('27397', '776', '79', N'Phường Rạch Ông'),
('27403', '776', '79', N'Phường Hưng Phú'),
('27409', '776', '79', N'Phường 4'),
('27415', '776', '79', N'Phường Xóm Củi'),
('27418', '776', '79', N'Phường 5'),
('27421', '776', '79', N'Phường 14'),
('27424', '776', '79', N'Phường 6'),
('27427', '776', '79', N'Phường 15'),
('27430', '776', '79', N'Phường 16'),
('27433', '776', '79', N'Phường 7'),
('27436', '777', '79', N'Phường Bình Hưng Hòa'),
('27439', '777', '79', N'Phường Bình Hưng Hoà A'),
('27442', '777', '79', N'Phường Bình Hưng Hoà B'),
('27445', '777', '79', N'Phường Bình Trị Đông'),
('27448', '777', '79', N'Phường Bình Trị Đông A'),
('27451', '777', '79', N'Phường Bình Trị Đông B'),
('27454', '777', '79', N'Phường Tân Tạo'),
('27457', '777', '79', N'Phường Tân Tạo A'),
('27460', '777', '79', N'Phường An Lạc'),
('27463', '777', '79', N'Phường An Lạc A'),
('27466', '778', '79', N'Phường Tân Thuận Đông'),
('27469', '778', '79', N'Phường Tân Thuận Tây'),
('27472', '778', '79', N'Phường Tân Kiểng'),
('27475', '778', '79', N'Phường Tân Hưng'),
('27478', '778', '79', N'Phường Bình Thuận'),
('27481', '778', '79', N'Phường Tân Quy'),
('27484', '778', '79', N'Phường Phú Thuận'),
('27487', '778', '79', N'Phường Tân Phú'),
('27490', '778', '79', N'Phường Tân Phong'),
('27493', '778', '79', N'Phường Phú Mỹ'),
('27496', '783', '79', N'Thị trấn Củ Chi'),
('27499', '783', '79', N'Xã Phú Mỹ Hưng'),
('27502', '783', '79', N'Xã An Phú'),
('27505', '783', '79', N'Xã Trung Lập Thượng'),
('27508', '783', '79', N'Xã An Nhơn Tây'),
('27511', '783', '79', N'Xã Nhuận Đức'),
('27514', '783', '79', N'Xã Phạm Văn Cội'),
('27517', '783', '79', N'Xã Phú Hòa Đông'),
('27520', '783', '79', N'Xã Trung Lập Hạ'),
('27523', '783', '79', N'Xã Trung An'),
('27526', '783', '79', N'Xã Phước Thạnh'),
('27529', '783', '79', N'Xã Phước Hiệp'),
('27532', '783', '79', N'Xã Tân An Hội'),
('27535', '783', '79', N'Xã Phước Vĩnh An'),
('27538', '783', '79', N'Xã Thái Mỹ'),
('27541', '783', '79', N'Xã Tân Thạnh Tây'),
('27544', '783', '79', N'Xã Hòa Phú'),
('27547', '783', '79', N'Xã Tân Thạnh Đông'),
('27550', '783', '79', N'Xã Bình Mỹ'),
('27553', '783', '79', N'Xã Tân Phú Trung'),
('27556', '783', '79', N'Xã Tân Thông Hội'),
('27559', '784', '79', N'Thị trấn Hóc Môn'),
('27562', '784', '79', N'Xã Tân Hiệp'),
('27565', '784', '79', N'Xã Nhị Bình'),
('27568', '784', '79', N'Xã Đông Thạnh'),
('27571', '784', '79', N'Xã Tân Thới Nhì'),
('27574', '784', '79', N'Xã Thới Tam Thôn'),
('27577', '784', '79', N'Xã Xuân Thới Sơn'),
('27580', '784', '79', N'Xã Tân Xuân'),
('27583', '784', '79', N'Xã Xuân Thới Đông'),
('27586', '784', '79', N'Xã Trung Chánh'),
('27589', '784', '79', N'Xã Xuân Thới Thượng'),
('27592', '784', '79', N'Xã Bà Điểm'),
('27595', '785', '79', N'Thị trấn Tân Túc'),
('27598', '785', '79', N'Xã Phạm Văn Hai'),
('27601', '785', '79', N'Xã Vĩnh Lộc A'),
('27604', '785', '79', N'Xã Vĩnh Lộc B'),
('27607', '785', '79', N'Xã Bình Lợi'),
('27610', '785', '79', N'Xã Lê Minh Xuân'),
('27613', '785', '79', N'Xã Tân Nhựt'),
('27616', '785', '79', N'Xã Tân Kiên'),
('27619', '785', '79', N'Xã Bình Hưng'),
('27622', '785', '79', N'Xã Phong Phú'),
('27625', '785', '79', N'Xã An Phú Tây'),
('27628', '785', '79', N'Xã Hưng Long'),
('27631', '785', '79', N'Xã Đa Phước'),
('27634', '785', '79', N'Xã Tân Quý Tây'),
('27637', '785', '79', N'Xã Bình Chánh'),
('27640', '785', '79', N'Xã Quy Đức'),
('27643', '786', '79', N'Thị trấn Nhà Bè'),
('27646', '786', '79', N'Xã Phước Kiển'),
('27649', '786', '79', N'Xã Phước Lộc'),
('27652', '786', '79', N'Xã Nhơn Đức'),
('27655', '786', '79', N'Xã Phú Xuân'),
('27658', '786', '79', N'Xã Long Thới'),
('27661', '786', '79', N'Xã Hiệp Phước'),
('27664', '787', '79', N'Thị trấn Cần Thạnh'),
('27667', '787', '79', N'Xã Bình Khánh'),
('27670', '787', '79', N'Xã Tam Thôn Hiệp'),
('27673', '787', '79', N'Xã An Thới Đông'),
('27676', '787', '79', N'Xã Thạnh An'),
('27679', '787', '79', N'Xã Long Hòa'),
('27682', '787', '79', N'Xã Lý Nhơn'),
('27685', '794', '80', N'Phường 5'),
('27691', '794', '80', N'Phường 4'),
('27692', '794', '80', N'Phường Tân Khánh'),
('27694', '794', '80', N'Phường 1'),
('27697', '794', '80', N'Phường 3'),
('27698', '794', '80', N'Phường 7'),
('27700', '794', '80', N'Phường 6'),
('27703', '794', '80', N'Xã Hướng Thọ Phú'),
('27706', '794', '80', N'Xã Nhơn Thạnh Trung'),
('27709', '794', '80', N'Xã Lợi Bình Nhơn'),
('27712', '794', '80', N'Xã Bình Tâm'),
('27715', '794', '80', N'Phường Khánh Hậu'),
('27718', '794', '80', N'Xã An Vĩnh Ngãi'),
('27787', '795', '80', N'Phường 1'),
('27788', '795', '80', N'Phường 2'),
('27790', '795', '80', N'Xã Thạnh Trị'),
('27793', '795', '80', N'Xã Bình Hiệp'),
('27799', '795', '80', N'Xã Bình Tân'),
('27805', '795', '80', N'Xã Tuyên Thạnh'),
('27806', '795', '80', N'Phường 3'),
('27817', '795', '80', N'Xã Thạnh Hưng'),
('27721', '796', '80', N'Thị trấn Tân Hưng'),
('27724', '796', '80', N'Xã Hưng Hà'),
('27727', '796', '80', N'Xã Hưng Điền B'),
('27730', '796', '80', N'Xã Hưng Điền'),
('27733', '796', '80', N'Xã Thạnh Hưng'),
('27736', '796', '80', N'Xã Hưng Thạnh'),
('27739', '796', '80', N'Xã Vĩnh Thạnh'),
('27742', '796', '80', N'Xã Vĩnh Châu B'),
('27745', '796', '80', N'Xã Vĩnh Lợi'),
('27748', '796', '80', N'Xã Vĩnh Đại'),
('27751', '796', '80', N'Xã Vĩnh Châu A'),
('27754', '796', '80', N'Xã Vĩnh Bửu'),
('27757', '797', '80', N'Thị trấn Vĩnh Hưng'),
('27760', '797', '80', N'Xã Hưng Điền A'),
('27763', '797', '80', N'Xã Khánh Hưng'),
('27766', '797', '80', N'Xã Thái Trị'),
('27769', '797', '80', N'Xã Vĩnh Trị'),
('27772', '797', '80', N'Xã Thái Bình Trung'),
('27775', '797', '80', N'Xã Vĩnh Bình'),
('27778', '797', '80', N'Xã Vĩnh Thuận'),
('27781', '797', '80', N'Xã Tuyên Bình'),
('27784', '797', '80', N'Xã Tuyên Bình Tây'),
('27796', '798', '80', N'Xã Bình Hòa Tây'),
('27802', '798', '80', N'Xã Bình Thạnh'),
('27808', '798', '80', N'Xã Bình Hòa Trung'),
('27811', '798', '80', N'Xã Bình Hòa Đông'),
('27814', '798', '80', N'Thị trấn Bình Phong Thạnh'),
('27820', '798', '80', N'Xã Tân Lập'),
('27823', '798', '80', N'Xã Tân Thành'),
('27826', '799', '80', N'Thị trấn Tân Thạnh'),
('27829', '799', '80', N'Xã Bắc Hòa'),
('27832', '799', '80', N'Xã Hậu Thạnh Tây'),
('27835', '799', '80', N'Xã Nhơn Hòa Lập'),
('27838', '799', '80', N'Xã Tân Lập'),
('27841', '799', '80', N'Xã Hậu Thạnh Đông'),
('27844', '799', '80', N'Xã Nhơn Hoà'),
('27847', '799', '80', N'Xã Kiến Bình'),
('27850', '799', '80', N'Xã Tân Thành'),
('27853', '799', '80', N'Xã Tân Bình'),
('27856', '799', '80', N'Xã Tân Ninh'),
('27859', '799', '80', N'Xã Nhơn Ninh'),
('27862', '799', '80', N'Xã Tân Hòa'),
('27865', '800', '80', N'Thị trấn Thạnh Hóa'),
('27868', '800', '80', N'Xã Tân Hiệp'),
('27871', '800', '80', N'Xã Thuận Bình'),
('27874', '800', '80', N'Xã Thạnh Phước'),
('27877', '800', '80', N'Xã Thạnh Phú'),
('27880', '800', '80', N'Xã Thuận Nghĩa Hòa'),
('27883', '800', '80', N'Xã Thủy Đông'),
('27886', '800', '80', N'Xã Thủy Tây'),
('27889', '800', '80', N'Xã Tân Tây'),
('27892', '800', '80', N'Xã Tân Đông'),
('27895', '800', '80', N'Xã Thạnh An'),
('27898', '801', '80', N'Thị trấn Đông Thành'),
('27901', '801', '80', N'Xã Mỹ Quý Đông'),
('27904', '801', '80', N'Xã Mỹ Thạnh Bắc'),
('27907', '801', '80', N'Xã Mỹ Quý Tây'),
('27910', '801', '80', N'Xã Mỹ Thạnh Tây'),
('27913', '801', '80', N'Xã Mỹ Thạnh Đông'),
('27916', '801', '80', N'Xã Bình Thành')
) AS src ([Code], [DistrictCode], [ProvinceCode], [Name])
INNER JOIN [dbo].[VnDistrict] d ON d.[Code] = src.[DistrictCode]
INNER JOIN [dbo].[VnProvince] p ON p.[Id] = d.[ProvinceId] AND p.[Code] = src.[ProvinceCode]
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[VnWard] w WHERE w.[Code] = src.[Code])
  AND NOT EXISTS (SELECT 1 FROM [dbo].[VnWard] w WHERE w.[DistrictId] = d.[Id] AND w.[Name] = src.[Name]);
GO

-- Thêm mới: Chèn Phường/Xã còn thiếu vào đúng Quận/Huyện và Tỉnh/Thành phố, không ghi đè dữ liệu cũ.
INSERT INTO [dbo].[VnWard] ([DistrictId], [Code], [Name])
SELECT d.[Id], src.[Code], src.[Name]
FROM (VALUES
('27919', '801', '80', N'Xã Bình Hòa Bắc'),
('27922', '801', '80', N'Xã Bình Hòa Hưng'),
('27925', '801', '80', N'Xã Bình Hòa Nam'),
('27928', '801', '80', N'Xã Mỹ Bình'),
('27931', '802', '80', N'Thị trấn Hậu Nghĩa'),
('27934', '802', '80', N'Thị trấn Hiệp Hòa'),
('27937', '802', '80', N'Thị trấn Đức Hòa'),
('27940', '802', '80', N'Xã Lộc Giang'),
('27943', '802', '80', N'Xã An Ninh Đông'),
('27946', '802', '80', N'Xã An Ninh Tây'),
('27949', '802', '80', N'Xã Tân Mỹ'),
('27952', '802', '80', N'Xã Hiệp Hòa'),
('27955', '802', '80', N'Xã Đức Lập Thượng'),
('27958', '802', '80', N'Xã Đức Lập Hạ'),
('27961', '802', '80', N'Xã Tân Phú'),
('27964', '802', '80', N'Xã Mỹ Hạnh Bắc'),
('27967', '802', '80', N'Xã Đức Hòa Thượng'),
('27970', '802', '80', N'Xã Hòa Khánh Tây'),
('27973', '802', '80', N'Xã Hòa Khánh Đông'),
('27976', '802', '80', N'Xã Mỹ Hạnh Nam'),
('27979', '802', '80', N'Xã Hòa Khánh Nam'),
('27982', '802', '80', N'Xã Đức Hòa Đông'),
('27985', '802', '80', N'Xã Đức Hòa Hạ'),
('27988', '802', '80', N'Xã Hựu Thạnh'),
('27991', '803', '80', N'Thị trấn Bến Lức'),
('27994', '803', '80', N'Xã Thạnh Lợi'),
('27997', '803', '80', N'Xã Lương Bình'),
('28000', '803', '80', N'Xã Thạnh Hòa'),
('28003', '803', '80', N'Xã Lương Hòa'),
('28009', '803', '80', N'Xã Tân Bửu'),
('28012', '803', '80', N'Xã An Thạnh'),
('28015', '803', '80', N'Xã Bình Đức'),
('28018', '803', '80', N'Xã Mỹ Yên'),
('28021', '803', '80', N'Xã Thanh Phú'),
('28024', '803', '80', N'Xã Long Hiệp'),
('28027', '803', '80', N'Xã Thạnh Đức'),
('28030', '803', '80', N'Xã Phước Lợi'),
('28033', '803', '80', N'Xã Nhựt Chánh'),
('28036', '804', '80', N'Thị trấn Thủ Thừa'),
('28039', '804', '80', N'Xã Long Thạnh'),
('28042', '804', '80', N'Xã Tân Thành'),
('28045', '804', '80', N'Xã Long Thuận'),
('28048', '804', '80', N'Xã Mỹ Lạc'),
('28051', '804', '80', N'Xã Mỹ Thạnh'),
('28054', '804', '80', N'Xã Bình An'),
('28057', '804', '80', N'Xã Nhị Thành'),
('28060', '804', '80', N'Xã Mỹ An'),
('28063', '804', '80', N'Xã Bình Thạnh'),
('28066', '804', '80', N'Xã Mỹ Phú'),
('28072', '804', '80', N'Xã Tân Long'),
('28075', '805', '80', N'Thị trấn Tân Trụ'),
('28078', '805', '80', N'Xã Tân Bình'),
('28084', '805', '80', N'Xã Quê Mỹ Thạnh'),
('28087', '805', '80', N'Xã Lạc Tấn'),
('28090', '805', '80', N'Xã Bình Trinh Đông'),
('28093', '805', '80', N'Xã Tân Phước Tây'),
('28096', '805', '80', N'Xã Bình Lãng'),
('28099', '805', '80', N'Xã Bình Tịnh'),
('28102', '805', '80', N'Xã Đức Tân'),
('28105', '805', '80', N'Xã Nhựt Ninh'),
('28108', '806', '80', N'Thị trấn Cần Đước'),
('28111', '806', '80', N'Xã Long Trạch'),
('28114', '806', '80', N'Xã Long Khê'),
('28117', '806', '80', N'Xã Long Định'),
('28120', '806', '80', N'Xã Phước Vân'),
('28123', '806', '80', N'Xã Long Hòa'),
('28126', '806', '80', N'Xã Long Cang'),
('28129', '806', '80', N'Xã Long Sơn'),
('28132', '806', '80', N'Xã Tân Trạch'),
('28135', '806', '80', N'Xã Mỹ Lệ'),
('28138', '806', '80', N'Xã Tân Lân'),
('28141', '806', '80', N'Xã Phước Tuy'),
('28144', '806', '80', N'Xã Long Hựu Đông'),
('28147', '806', '80', N'Xã Tân Ân'),
('28150', '806', '80', N'Xã Phước Đông'),
('28153', '806', '80', N'Xã Long Hựu Tây'),
('28156', '806', '80', N'Xã Tân Chánh'),
('28159', '807', '80', N'Thị trấn Cần Giuộc'),
('28162', '807', '80', N'Xã Phước Lý'),
('28165', '807', '80', N'Xã Long Thượng'),
('28168', '807', '80', N'Xã Long Hậu'),
('28174', '807', '80', N'Xã Phước Hậu'),
('28177', '807', '80', N'Xã Mỹ Lộc'),
('28180', '807', '80', N'Xã Phước Lại'),
('28183', '807', '80', N'Xã Phước Lâm'),
('28189', '807', '80', N'Xã Thuận Thành'),
('28192', '807', '80', N'Xã Phước Vĩnh Tây'),
('28195', '807', '80', N'Xã Phước Vĩnh Đông'),
('28198', '807', '80', N'Xã Long An'),
('28201', '807', '80', N'Xã Long Phụng'),
('28204', '807', '80', N'Xã Đông Thạnh'),
('28207', '807', '80', N'Xã Tân Tập'),
('28210', '808', '80', N'Thị trấn Tầm Vu'),
('28213', '808', '80', N'Xã Bình Quới'),
('28216', '808', '80', N'Xã Hòa Phú'),
('28219', '808', '80', N'Xã Phú Ngãi Trị'),
('28222', '808', '80', N'Xã Vĩnh Công'),
('28225', '808', '80', N'Xã Thuận Mỹ'),
('28228', '808', '80', N'Xã Hiệp Thạnh'),
('28231', '808', '80', N'Xã Phước Tân Hưng'),
('28234', '808', '80', N'Xã Thanh Phú Long'),
('28237', '808', '80', N'Xã Dương Xuân Hội'),
('28240', '808', '80', N'Xã An Lục Long'),
('28243', '808', '80', N'Xã Long Trì'),
('28246', '808', '80', N'Xã Thanh Vĩnh Đông'),
('28249', '815', '82', N'Phường 5'),
('28252', '815', '82', N'Phường 4'),
('28261', '815', '82', N'Phường 1'),
('28264', '815', '82', N'Phường 2'),
('28270', '815', '82', N'Phường 6'),
('28273', '815', '82', N'Phường 9'),
('28276', '815', '82', N'Phường 10'),
('28279', '815', '82', N'Phường Tân Long'),
('28282', '815', '82', N'Xã Đạo Thạnh'),
('28285', '815', '82', N'Xã Trung An'),
('28288', '815', '82', N'Xã Mỹ Phong'),
('28291', '815', '82', N'Xã Tân Mỹ Chánh'),
('28567', '815', '82', N'Xã Phước Thạnh'),
('28591', '815', '82', N'Xã Thới Sơn'),
('28297', '816', '82', N'Phường 2'),
('28300', '816', '82', N'Phường 1'),
('28306', '816', '82', N'Phường 5'),
('28309', '816', '82', N'Phường Long Hưng'),
('28312', '816', '82', N'Phường Long Thuận'),
('28315', '816', '82', N'Phường Long Chánh'),
('28318', '816', '82', N'Phường Long Hòa'),
('28708', '816', '82', N'Xã Bình Đông'),
('28717', '816', '82', N'Xã Bình Xuân'),
('28729', '816', '82', N'Xã Tân Trung'),
('28435', '817', '82', N'Phường 1'),
('28436', '817', '82', N'Phường 2'),
('28437', '817', '82', N'Phường 3'),
('28439', '817', '82', N'Phường 4'),
('28440', '817', '82', N'Phường 5'),
('28447', '817', '82', N'Xã Mỹ Phước Tây'),
('28450', '817', '82', N'Xã Mỹ Hạnh Đông'),
('28453', '817', '82', N'Xã Mỹ Hạnh Trung'),
('28459', '817', '82', N'Xã Tân Phú'),
('28462', '817', '82', N'Xã Tân Bình'),
('28468', '817', '82', N'Xã Tân Hội'),
('28474', '817', '82', N'Phường Nhị Mỹ'),
('28477', '817', '82', N'Xã Nhị Quý'),
('28480', '817', '82', N'Xã Thanh Hòa'),
('28483', '817', '82', N'Xã Phú Quý'),
('28486', '817', '82', N'Xã Long Khánh'),
('28321', '818', '82', N'Thị trấn Mỹ Phước'),
('28324', '818', '82', N'Xã Tân Hòa Đông'),
('28327', '818', '82', N'Xã Thạnh Tân'),
('28330', '818', '82', N'Xã Thạnh Mỹ'),
('28333', '818', '82', N'Xã Thạnh Hoà'),
('28336', '818', '82', N'Xã Phú Mỹ'),
('28339', '818', '82', N'Xã Tân Hòa Thành'),
('28342', '818', '82', N'Xã Hưng Thạnh'),
('28345', '818', '82', N'Xã Tân Lập 1'),
('28348', '818', '82', N'Xã Tân Hòa Tây'),
('28354', '818', '82', N'Xã Tân Lập 2'),
('28357', '818', '82', N'Xã Phước Lập'),
('28360', '819', '82', N'Thị trấn Cái Bè'),
('28363', '819', '82', N'Xã Hậu Mỹ Bắc B'),
('28366', '819', '82', N'Xã Hậu Mỹ Bắc A'),
('28369', '819', '82', N'Xã Mỹ Trung'),
('28372', '819', '82', N'Xã Hậu Mỹ Trinh'),
('28375', '819', '82', N'Xã Hậu Mỹ Phú'),
('28378', '819', '82', N'Xã Mỹ Tân'),
('28381', '819', '82', N'Xã Mỹ Lợi B'),
('28384', '819', '82', N'Xã Thiện Trung'),
('28387', '819', '82', N'Xã Mỹ Hội'),
('28390', '819', '82', N'Xã An Cư'),
('28393', '819', '82', N'Xã Hậu Thành'),
('28396', '819', '82', N'Xã Mỹ Lợi A'),
('28399', '819', '82', N'Xã Hòa Khánh'),
('28402', '819', '82', N'Xã Thiện Trí'),
('28405', '819', '82', N'Xã Mỹ Đức Đông'),
('28408', '819', '82', N'Xã Mỹ Đức Tây'),
('28411', '819', '82', N'Xã Đông Hòa Hiệp'),
('28414', '819', '82', N'Xã An Thái Đông'),
('28417', '819', '82', N'Xã Tân Hưng'),
('28420', '819', '82', N'Xã Mỹ Lương'),
('28423', '819', '82', N'Xã Tân Thanh'),
('28426', '819', '82', N'Xã An Thái Trung'),
('28429', '819', '82', N'Xã An Hữu'),
('28432', '819', '82', N'Xã Hòa Hưng'),
('28438', '820', '82', N'Xã Thạnh Lộc'),
('28441', '820', '82', N'Xã Mỹ Thành Bắc'),
('28444', '820', '82', N'Xã Phú Cường'),
('28456', '820', '82', N'Xã Mỹ Thành Nam'),
('28465', '820', '82', N'Xã Phú Nhuận'),
('28471', '820', '82', N'Thị trấn Bình Phú'),
('28489', '820', '82', N'Xã Cẩm Sơn'),
('28492', '820', '82', N'Xã Phú An'),
('28495', '820', '82', N'Xã Mỹ Long'),
('28498', '820', '82', N'Xã Long Tiên'),
('28501', '820', '82', N'Xã Hiệp Đức'),
('28504', '820', '82', N'Xã Long Trung'),
('28507', '820', '82', N'Xã Hội Xuân'),
('28510', '820', '82', N'Xã Tân Phong'),
('28513', '820', '82', N'Xã Tam Bình'),
('28516', '820', '82', N'Xã Ngũ Hiệp'),
('28519', '821', '82', N'Thị trấn Tân Hiệp'),
('28522', '821', '82', N'Xã Tân Hội Đông'),
('28525', '821', '82', N'Xã Tân Hương'),
('28528', '821', '82', N'Xã Tân Lý Đông'),
('28534', '821', '82', N'Xã Thân Cửu Nghĩa'),
('28537', '821', '82', N'Xã Tam Hiệp'),
('28540', '821', '82', N'Xã Điềm Hy'),
('28543', '821', '82', N'Xã Nhị Bình'),
('28549', '821', '82', N'Xã Đông Hòa'),
('28552', '821', '82', N'Xã Long Định'),
('28558', '821', '82', N'Xã Long An'),
('28561', '821', '82', N'Xã Long Hưng'),
('28564', '821', '82', N'Xã Bình Trưng'),
('28570', '821', '82', N'Xã Thạnh Phú'),
('28573', '821', '82', N'Xã Bàn Long'),
('28576', '821', '82', N'Xã Vĩnh Kim'),
('28579', '821', '82', N'Xã Bình Đức'),
('28582', '821', '82', N'Xã Song Thuận'),
('28585', '821', '82', N'Xã Kim Sơn'),
('28588', '821', '82', N'Xã Phú Phong'),
('28594', '822', '82', N'Thị trấn Chợ Gạo'),
('28597', '822', '82', N'Xã Trung Hòa'),
('28600', '822', '82', N'Xã Hòa Tịnh'),
('28603', '822', '82', N'Xã Mỹ Tịnh An'),
('28606', '822', '82', N'Xã Tân Bình Thạnh'),
('28609', '822', '82', N'Xã Phú Kiết'),
('28612', '822', '82', N'Xã Lương Hòa Lạc'),
('28615', '822', '82', N'Xã Thanh Bình'),
('28618', '822', '82', N'Xã Quơn Long'),
('28621', '822', '82', N'Xã Bình Phục Nhứt'),
('28624', '822', '82', N'Xã Đăng Hưng Phước'),
('28627', '822', '82', N'Xã Tân Thuận Bình'),
('28630', '822', '82', N'Xã Song Bình'),
('28633', '822', '82', N'Xã Bình Phan'),
('28636', '822', '82', N'Xã Long Bình Điền'),
('28639', '822', '82', N'Xã An Thạnh Thủy'),
('28642', '822', '82', N'Xã Xuân Đông'),
('28645', '822', '82', N'Xã Hòa Định'),
('28648', '822', '82', N'Xã Bình Ninh'),
('28651', '823', '82', N'Thị trấn Vĩnh Bình'),
('28654', '823', '82', N'Xã Đồng Sơn'),
('28657', '823', '82', N'Xã Bình Phú'),
('28660', '823', '82', N'Xã Đồng Thạnh'),
('28663', '823', '82', N'Xã Thành Công'),
('28666', '823', '82', N'Xã Bình Nhì'),
('28669', '823', '82', N'Xã Yên Luông'),
('28672', '823', '82', N'Xã Thạnh Trị'),
('28675', '823', '82', N'Xã Thạnh Nhựt'),
('28678', '823', '82', N'Xã Long Vĩnh'),
('28681', '823', '82', N'Xã Bình Tân'),
('28684', '823', '82', N'Xã Vĩnh Hựu'),
('28687', '823', '82', N'Xã Long Bình'),
('28702', '824', '82', N'Thị trấn Tân Hòa'),
('28705', '824', '82', N'Xã Tăng Hoà'),
('28711', '824', '82', N'Xã Tân Phước'),
('28714', '824', '82', N'Xã Gia Thuận'),
('28720', '824', '82', N'Thị trấn Vàm Láng'),
('28723', '824', '82', N'Xã Tân Tây'),
('28726', '824', '82', N'Xã Kiểng Phước'),
('28732', '824', '82', N'Xã Tân Đông'),
('28735', '824', '82', N'Xã Bình Ân'),
('28738', '824', '82', N'Xã Tân Điền'),
('28741', '824', '82', N'Xã Bình Nghị'),
('28744', '824', '82', N'Xã Phước Trung'),
('28747', '824', '82', N'Xã Tân Thành'),
('28690', '825', '82', N'Xã Tân Thới'),
('28693', '825', '82', N'Xã Tân Phú'),
('28696', '825', '82', N'Xã Phú Thạnh'),
('28699', '825', '82', N'Xã Tân Thạnh'),
('28750', '825', '82', N'Xã Phú Đông'),
('28753', '825', '82', N'Xã Phú Tân'),
('28756', '829', '83', N'Phường Phú Khương'),
('28757', '829', '83', N'Phường Phú Tân'),
('28759', '829', '83', N'Phường 8'),
('28762', '829', '83', N'Phường 6'),
('28777', '829', '83', N'Phường An Hội'),
('28780', '829', '83', N'Phường 7'),
('28783', '829', '83', N'Xã Sơn Đông'),
('28786', '829', '83', N'Xã Phú Hưng'),
('28789', '829', '83', N'Xã Bình Phú'),
('28792', '829', '83', N'Xã Mỹ Thạnh An'),
('28795', '829', '83', N'Xã Nhơn Thạnh'),
('28798', '829', '83', N'Xã Phú Nhuận'),
('28804', '831', '83', N'Xã Tân Thạch'),
('28807', '831', '83', N'Xã Qưới Sơn'),
('28810', '831', '83', N'Thị trấn Châu Thành'),
('28813', '831', '83', N'Xã Giao Long'),
('28819', '831', '83', N'Xã Phú Túc'),
('28822', '831', '83', N'Xã Phú Đức'),
('28828', '831', '83', N'Xã An Phước'),
('28831', '831', '83', N'Xã Tam Phước'),
('28834', '831', '83', N'Xã Thành Triệu'),
('28840', '831', '83', N'Xã Tân Phú'),
('28843', '831', '83', N'Xã Quới Thành'),
('28846', '831', '83', N'Xã Phước Thạnh'),
('28852', '831', '83', N'Xã Tiên Long'),
('28855', '831', '83', N'Xã Tường Đa'),
('28858', '831', '83', N'Xã Hữu Định'),
('28861', '831', '83', N'Thị trấn Tiên Thủy'),
('28870', '832', '83', N'Thị trấn Chợ Lách'),
('28873', '832', '83', N'Xã Phú Phụng'),
('28876', '832', '83', N'Xã Sơn Định'),
('28879', '832', '83', N'Xã Vĩnh Bình'),
('28882', '832', '83', N'Xã Hòa Nghĩa'),
('28885', '832', '83', N'Xã Long Thới'),
('28888', '832', '83', N'Xã Phú Sơn'),
('28891', '832', '83', N'Xã Tân Thiềng'),
('28894', '832', '83', N'Xã Vĩnh Thành'),
('28897', '832', '83', N'Xã Vĩnh Hòa'),
('28900', '832', '83', N'Xã Hưng Khánh Trung B'),
('28903', '833', '83', N'Thị trấn Mỏ Cày'),
('28930', '833', '83', N'Xã Định Thủy'),
('28939', '833', '83', N'Xã Đa Phước Hội'),
('28940', '833', '83', N'Xã Tân Hội'),
('28942', '833', '83', N'Xã Phước Hiệp'),
('28945', '833', '83', N'Xã Bình Khánh'),
('28951', '833', '83', N'Xã An Thạnh'),
('28957', '833', '83', N'Xã An Định'),
('28960', '833', '83', N'Xã Thành Thới B'),
('28963', '833', '83', N'Xã Tân Trung'),
('28966', '833', '83', N'Xã An Thới'),
('28969', '833', '83', N'Xã Thành Thới A'),
('28972', '833', '83', N'Xã Minh Đức'),
('28975', '833', '83', N'Xã Ngãi Đăng'),
('28978', '833', '83', N'Xã Cẩm Sơn'),
('28981', '833', '83', N'Xã Hương Mỹ'),
('28984', '834', '83', N'Thị trấn Giồng Trôm'),
('28987', '834', '83', N'Xã Phong Nẫm'),
('28993', '834', '83', N'Xã Mỹ Thạnh'),
('28996', '834', '83', N'Xã Châu Hòa'),
('28999', '834', '83', N'Xã Lương Hòa'),
('29002', '834', '83', N'Xã Lương Quới'),
('29005', '834', '83', N'Xã Lương Phú'),
('29008', '834', '83', N'Xã Châu Bình'),
('29011', '834', '83', N'Xã Thuận Điền'),
('29014', '834', '83', N'Xã Sơn Phú'),
('29017', '834', '83', N'Xã Bình Hoà'),
('29020', '834', '83', N'Xã Phước Long'),
('29023', '834', '83', N'Xã Hưng Phong'),
('29026', '834', '83', N'Xã Long Mỹ'),
('29029', '834', '83', N'Xã Tân Hào'),
('29032', '834', '83', N'Xã Bình Thành'),
('29035', '834', '83', N'Xã Tân Thanh'),
('29038', '834', '83', N'Xã Tân Lợi Thạnh'),
('29041', '834', '83', N'Xã Thạnh Phú Đông'),
('29044', '834', '83', N'Xã Hưng Nhượng'),
('29047', '834', '83', N'Xã Hưng Lễ'),
('29050', '835', '83', N'Thị trấn Bình Đại'),
('29053', '835', '83', N'Xã Tam Hiệp'),
('29056', '835', '83', N'Xã Long Định'),
('29059', '835', '83', N'Xã Long Hòa'),
('29062', '835', '83', N'Xã Phú Thuận'),
('29065', '835', '83', N'Xã Vang Quới Tây'),
('29068', '835', '83', N'Xã Vang Quới Đông'),
('29071', '835', '83', N'Xã Châu Hưng'),
('29077', '835', '83', N'Xã Lộc Thuận'),
('29080', '835', '83', N'Xã Định Trung'),
('29083', '835', '83', N'Xã Thới Lai'),
('29086', '835', '83', N'Xã Bình Thới'),
('29089', '835', '83', N'Xã Phú Long'),
('29092', '835', '83', N'Xã Bình Thắng'),
('29095', '835', '83', N'Xã Thạnh Trị'),
('29098', '835', '83', N'Xã Đại Hòa Lộc'),
('29101', '835', '83', N'Xã Thừa Đức'),
('29104', '835', '83', N'Xã Thạnh Phước'),
('29107', '835', '83', N'Xã Thới Thuận'),
('29110', '836', '83', N'Thị trấn Ba Tri'),
('29116', '836', '83', N'Xã Mỹ Hòa'),
('29119', '836', '83', N'Xã Tân Xuân'),
('29122', '836', '83', N'Xã Mỹ Chánh'),
('29125', '836', '83', N'Xã Bảo Thạnh'),
('29128', '836', '83', N'Xã An Phú Trung'),
('29131', '836', '83', N'Xã Mỹ Thạnh'),
('29134', '836', '83', N'Xã Mỹ Nhơn'),
('29137', '836', '83', N'Xã Phước Ngãi'),
('29143', '836', '83', N'Xã An Ngãi Trung'),
('29146', '836', '83', N'Xã Phú Lễ'),
('29149', '836', '83', N'Xã An Bình Tây'),
('29152', '836', '83', N'Xã Bảo Thuận'),
('29155', '836', '83', N'Xã Tân Hưng'),
('29158', '836', '83', N'Xã An Ngãi Tây'),
('29161', '836', '83', N'Xã An Hiệp'),
('29164', '836', '83', N'Xã Vĩnh Hòa'),
('29167', '836', '83', N'Xã Tân Thủy'),
('29170', '836', '83', N'Xã Vĩnh An'),
('29173', '836', '83', N'Xã An Đức'),
('29176', '836', '83', N'Xã An Hòa Tây'),
('29179', '836', '83', N'Thị trấn Tiệm Tôm'),
('29182', '837', '83', N'Thị trấn Thạnh Phú'),
('29185', '837', '83', N'Xã Phú Khánh'),
('29188', '837', '83', N'Xã Đại Điền'),
('29191', '837', '83', N'Xã Quới Điền'),
('29194', '837', '83', N'Xã Tân Phong'),
('29197', '837', '83', N'Xã Mỹ Hưng'),
('29200', '837', '83', N'Xã An Thạnh'),
('29203', '837', '83', N'Xã Thới Thạnh'),
('29206', '837', '83', N'Xã Hòa Lợi'),
('29209', '837', '83', N'Xã An Điền'),
('29212', '837', '83', N'Xã Bình Thạnh'),
('29215', '837', '83', N'Xã An Thuận'),
('29218', '837', '83', N'Xã An Quy'),
('29221', '837', '83', N'Xã Thạnh Hải'),
('29224', '837', '83', N'Xã An Nhơn'),
('29227', '837', '83', N'Xã Giao Thạnh'),
('29230', '837', '83', N'Xã Thạnh Phong'),
('29233', '837', '83', N'Xã Mỹ An'),
('28889', '838', '83', N'Xã Phú Mỹ'),
('28901', '838', '83', N'Xã Hưng Khánh Trung A'),
('28906', '838', '83', N'Xã Thanh Tân'),
('28909', '838', '83', N'Xã Thạnh Ngãi'),
('28912', '838', '83', N'Xã Tân Phú Tây'),
('28915', '838', '83', N'Thị trấn Phước Mỹ Trung'),
('28918', '838', '83', N'Xã Tân Thành Bình'),
('28921', '838', '83', N'Xã Thành An'),
('28924', '838', '83', N'Xã Hòa Lộc'),
('28927', '838', '83', N'Xã Tân Thanh Tây'),
('28933', '838', '83', N'Xã Tân Bình'),
('28936', '838', '83', N'Xã Nhuận Phú Tân'),
('28948', '838', '83', N'Xã Khánh Thạnh Tân'),
('29236', '842', '84', N'Phường 4'),
('29239', '842', '84', N'Phường 1'),
('29242', '842', '84', N'Phường 3'),
('29248', '842', '84', N'Phường 5'),
('29254', '842', '84', N'Phường 7'),
('29257', '842', '84', N'Phường 8'),
('29260', '842', '84', N'Phường 9'),
('29263', '842', '84', N'Xã Long Đức'),
('29266', '844', '84', N'Thị trấn Càng Long'),
('29269', '844', '84', N'Xã Mỹ Cẩm'),
('29272', '844', '84', N'Xã An Trường A'),
('29275', '844', '84', N'Xã An Trường'),
('29278', '844', '84', N'Xã Huyền Hội'),
('29281', '844', '84', N'Xã Tân An'),
('29284', '844', '84', N'Xã Tân Bình'),
('29287', '844', '84', N'Xã Bình Phú'),
('29290', '844', '84', N'Xã Phương Thạnh'),
('29293', '844', '84', N'Xã Đại Phúc'),
('29296', '844', '84', N'Xã Đại Phước'),
('29299', '844', '84', N'Xã Nhị Long Phú'),
('29302', '844', '84', N'Xã Nhị Long'),
('29305', '844', '84', N'Xã Đức Mỹ'),
('29308', '845', '84', N'Thị trấn Cầu Kè'),
('29311', '845', '84', N'Xã Hòa Ân'),
('29314', '845', '84', N'Xã Châu Điền'),
('29317', '845', '84', N'Xã An Phú Tân'),
('29320', '845', '84', N'Xã Hoà Tân'),
('29323', '845', '84', N'Xã Ninh Thới'),
('29326', '845', '84', N'Xã Phong Phú'),
('29329', '845', '84', N'Xã Phong Thạnh'),
('29332', '845', '84', N'Xã Tam Ngãi'),
('29335', '845', '84', N'Xã Thông Hòa'),
('29338', '845', '84', N'Xã Thạnh Phú'),
('29341', '846', '84', N'Thị trấn Tiểu Cần'),
('29344', '846', '84', N'Thị trấn Cầu Quan'),
('29347', '846', '84', N'Xã Phú Cần'),
('29350', '846', '84', N'Xã Hiếu Tử'),
('29353', '846', '84', N'Xã Hiếu Trung'),
('29356', '846', '84', N'Xã Long Thới'),
('29359', '846', '84', N'Xã Hùng Hòa'),
('29362', '846', '84', N'Xã Tân Hùng'),
('29365', '846', '84', N'Xã Tập Ngãi'),
('29368', '846', '84', N'Xã Ngãi Hùng'),
('29371', '846', '84', N'Xã Tân Hòa'),
('29374', '847', '84', N'Thị trấn Châu Thành'),
('29377', '847', '84', N'Xã Đa Lộc'),
('29380', '847', '84', N'Xã Mỹ Chánh'),
('29383', '847', '84', N'Xã Thanh Mỹ'),
('29386', '847', '84', N'Xã Lương Hoà A'),
('29389', '847', '84', N'Xã Lương Hòa'),
('29392', '847', '84', N'Xã Song Lộc'),
('29395', '847', '84', N'Xã Nguyệt Hóa'),
('29398', '847', '84', N'Xã Hòa Thuận'),
('29401', '847', '84', N'Xã Hòa Lợi'),
('29404', '847', '84', N'Xã Phước Hảo'),
('29407', '847', '84', N'Xã Hưng Mỹ'),
('29410', '847', '84', N'Xã Hòa Minh'),
('29413', '847', '84', N'Xã Long Hòa'),
('29416', '848', '84', N'Thị trấn Cầu Ngang'),
('29419', '848', '84', N'Thị trấn Mỹ Long'),
('29422', '848', '84', N'Xã Mỹ Long Bắc'),
('29425', '848', '84', N'Xã Mỹ Long Nam'),
('29428', '848', '84', N'Xã Mỹ Hòa'),
('29431', '848', '84', N'Xã Vĩnh Kim'),
('29434', '848', '84', N'Xã Kim Hòa'),
('29437', '848', '84', N'Xã Hiệp Hòa'),
('29440', '848', '84', N'Xã Thuận Hòa'),
('29443', '848', '84', N'Xã Long Sơn'),
('29446', '848', '84', N'Xã Nhị Trường'),
('29449', '848', '84', N'Xã Trường Thọ'),
('29452', '848', '84', N'Xã Hiệp Mỹ Đông'),
('29455', '848', '84', N'Xã Hiệp Mỹ Tây'),
('29458', '848', '84', N'Xã Thạnh Hòa Sơn'),
('29461', '849', '84', N'Thị trấn Trà Cú'),
('29462', '849', '84', N'Thị trấn Định An'),
('29464', '849', '84', N'Xã Phước Hưng'),
('29467', '849', '84', N'Xã Tập Sơn'),
('29470', '849', '84', N'Xã Tân Sơn'),
('29473', '849', '84', N'Xã An Quảng Hữu'),
('29476', '849', '84', N'Xã Lưu Nghiệp Anh'),
('29479', '849', '84', N'Xã Ngãi Xuyên'),
('29482', '849', '84', N'Xã Kim Sơn'),
('29485', '849', '84', N'Xã Thanh Sơn')
) AS src ([Code], [DistrictCode], [ProvinceCode], [Name])
INNER JOIN [dbo].[VnDistrict] d ON d.[Code] = src.[DistrictCode]
INNER JOIN [dbo].[VnProvince] p ON p.[Id] = d.[ProvinceId] AND p.[Code] = src.[ProvinceCode]
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[VnWard] w WHERE w.[Code] = src.[Code])
  AND NOT EXISTS (SELECT 1 FROM [dbo].[VnWard] w WHERE w.[DistrictId] = d.[Id] AND w.[Name] = src.[Name]);
GO

-- Thêm mới: Chèn Phường/Xã còn thiếu vào đúng Quận/Huyện và Tỉnh/Thành phố, không ghi đè dữ liệu cũ.
INSERT INTO [dbo].[VnWard] ([DistrictId], [Code], [Name])
SELECT d.[Id], src.[Code], src.[Name]
FROM (VALUES
('29488', '849', '84', N'Xã Hàm Giang'),
('29489', '849', '84', N'Xã Hàm Tân'),
('29491', '849', '84', N'Xã Đại An'),
('29494', '849', '84', N'Xã Định An'),
('29503', '849', '84', N'Xã Ngọc Biên'),
('29506', '849', '84', N'Xã Long Hiệp'),
('29509', '849', '84', N'Xã Tân Hiệp'),
('29497', '850', '84', N'Xã Đôn Xuân'),
('29500', '850', '84', N'Xã Đôn Châu'),
('29513', '850', '84', N'Thị trấn Long Thành'),
('29521', '850', '84', N'Xã Long Khánh'),
('29530', '850', '84', N'Xã Ngũ Lạc'),
('29533', '850', '84', N'Xã Long Vĩnh'),
('29536', '850', '84', N'Xã Đông Hải'),
('29512', '851', '84', N'Phường 1'),
('29515', '851', '84', N'Xã Long Toàn'),
('29516', '851', '84', N'Phường 2'),
('29518', '851', '84', N'Xã Long Hữu'),
('29524', '851', '84', N'Xã Dân Thành'),
('29527', '851', '84', N'Xã Trường Long Hòa'),
('29539', '851', '84', N'Xã Hiệp Thạnh'),
('29542', '855', '86', N'Phường 9'),
('29545', '855', '86', N'Phường 5'),
('29551', '855', '86', N'Phường 1'),
('29554', '855', '86', N'Phường 4'),
('29557', '855', '86', N'Phường 3'),
('29560', '855', '86', N'Phường 8'),
('29563', '855', '86', N'Phường Tân Ngãi'),
('29566', '855', '86', N'Phường Tân Hòa'),
('29569', '855', '86', N'Phường Tân Hội'),
('29572', '855', '86', N'Phường Trường An'),
('29578', '857', '86', N'Xã Đồng Phú'),
('29581', '857', '86', N'Xã Bình Hòa Phước'),
('29584', '857', '86', N'Xã Hòa Ninh'),
('29587', '857', '86', N'Xã An Bình'),
('29590', '857', '86', N'Xã Thanh Đức'),
('29593', '857', '86', N'Xã Tân Hạnh'),
('29596', '857', '86', N'Xã Phước Hậu'),
('29599', '857', '86', N'Xã Long Phước'),
('29602', '857', '86', N'Thị trấn Long Hồ'),
('29605', '857', '86', N'Xã Lộc Hòa'),
('29608', '857', '86', N'Xã Long An'),
('29611', '857', '86', N'Xã Phú Quới'),
('29614', '857', '86', N'Xã Thạnh Quới'),
('29617', '857', '86', N'Xã Hòa Phú'),
('29623', '858', '86', N'Xã Mỹ An'),
('29626', '858', '86', N'Xã Mỹ Phước'),
('29629', '858', '86', N'Xã An Phước'),
('29632', '858', '86', N'Xã Nhơn Phú'),
('29635', '858', '86', N'Xã Long Mỹ'),
('29638', '858', '86', N'Xã Hòa Tịnh'),
('29641', '858', '86', N'Thị trấn Cái Nhum'),
('29644', '858', '86', N'Xã Bình Phước'),
('29647', '858', '86', N'Xã Chánh An'),
('29650', '858', '86', N'Xã Tân An Hội'),
('29653', '858', '86', N'Xã Tân Long'),
('29656', '858', '86', N'Xã Tân Long Hội'),
('29659', '859', '86', N'Thị trấn Vũng Liêm'),
('29662', '859', '86', N'Xã Tân Quới Trung'),
('29665', '859', '86', N'Xã Quới Thiện'),
('29668', '859', '86', N'Xã Quới An'),
('29671', '859', '86', N'Xã Trung Chánh'),
('29674', '859', '86', N'Xã Tân An Luông'),
('29677', '859', '86', N'Xã Thanh Bình'),
('29680', '859', '86', N'Xã Trung Thành Tây'),
('29683', '859', '86', N'Xã Trung Hiệp'),
('29686', '859', '86', N'Xã Hiếu Phụng'),
('29689', '859', '86', N'Xã Trung Thành Đông'),
('29692', '859', '86', N'Xã Trung Thành'),
('29695', '859', '86', N'Xã Trung Hiếu'),
('29698', '859', '86', N'Xã Trung Ngãi'),
('29701', '859', '86', N'Xã Hiếu Thuận'),
('29704', '859', '86', N'Xã Trung Nghĩa'),
('29707', '859', '86', N'Xã Trung An'),
('29710', '859', '86', N'Xã Hiếu Nhơn'),
('29713', '859', '86', N'Xã Hiếu Thành'),
('29716', '859', '86', N'Xã Hiếu Nghĩa'),
('29719', '860', '86', N'Thị trấn Tam Bình'),
('29722', '860', '86', N'Xã Tân Lộc'),
('29725', '860', '86', N'Xã Phú Thịnh'),
('29728', '860', '86', N'Xã Hậu Lộc'),
('29731', '860', '86', N'Xã Hòa Thạnh'),
('29734', '860', '86', N'Xã Hoà Lộc'),
('29737', '860', '86', N'Xã Phú Lộc'),
('29740', '860', '86', N'Xã Song Phú'),
('29743', '860', '86', N'Xã Hòa Hiệp'),
('29746', '860', '86', N'Xã Mỹ Lộc'),
('29749', '860', '86', N'Xã Tân Phú'),
('29752', '860', '86', N'Xã Long Phú'),
('29755', '860', '86', N'Xã Mỹ Thạnh Trung'),
('29761', '860', '86', N'Xã Loan Mỹ'),
('29764', '860', '86', N'Xã Ngãi Tứ'),
('29767', '860', '86', N'Xã Bình Ninh'),
('29770', '861', '86', N'Phường Cái Vồn'),
('29771', '861', '86', N'Phường Thành Phước'),
('29806', '861', '86', N'Xã Thuận An'),
('29809', '861', '86', N'Xã Đông Thạnh'),
('29812', '861', '86', N'Xã Đông Bình'),
('29813', '861', '86', N'Phường Đông Thuận'),
('29815', '861', '86', N'Xã Mỹ Hòa'),
('29818', '861', '86', N'Xã Đông Thành'),
('29821', '862', '86', N'Thị trấn Trà Ôn'),
('29824', '862', '86', N'Xã Xuân Hiệp'),
('29827', '862', '86', N'Xã Nhơn Bình'),
('29830', '862', '86', N'Xã Hòa Bình'),
('29833', '862', '86', N'Xã Thới Hòa'),
('29836', '862', '86', N'Xã Trà Côn'),
('29839', '862', '86', N'Xã Tân Mỹ'),
('29842', '862', '86', N'Xã Hựu Thành'),
('29845', '862', '86', N'Xã Vĩnh Xuân'),
('29848', '862', '86', N'Xã Thuận Thới'),
('29851', '862', '86', N'Xã Phú Thành'),
('29857', '862', '86', N'Xã Lục Sỹ Thành'),
('29860', '862', '86', N'Xã Tích Thiện'),
('29776', '863', '86', N'Xã Tân Thành'),
('29779', '863', '86', N'Xã Thành Trung'),
('29782', '863', '86', N'Xã Tân An Thạnh'),
('29785', '863', '86', N'Xã Tân Lược'),
('29788', '863', '86', N'Xã Nguyễn Văn Thảnh'),
('29791', '863', '86', N'Xã Thành Lợi'),
('29794', '863', '86', N'Xã Mỹ Thuận'),
('29797', '863', '86', N'Xã Tân Bình'),
('29800', '863', '86', N'Thị trấn Tân Quới'),
('29869', '866', '87', N'Phường 1'),
('29872', '866', '87', N'Phường 4'),
('29875', '866', '87', N'Phường 3'),
('29878', '866', '87', N'Phường 6'),
('29881', '866', '87', N'Phường Mỹ Ngãi'),
('29884', '866', '87', N'Xã Mỹ Tân'),
('29887', '866', '87', N'Xã Mỹ Trà'),
('29888', '866', '87', N'Phường Mỹ Phú'),
('29890', '866', '87', N'Xã Tân Thuận Tây'),
('29892', '866', '87', N'Phường Hoà Thuận'),
('29893', '866', '87', N'Xã Hòa An'),
('29896', '866', '87', N'Xã Tân Thuận Đông'),
('29899', '866', '87', N'Xã Tịnh Thới'),
('29902', '867', '87', N'Phường 3'),
('29905', '867', '87', N'Phường 1'),
('29908', '867', '87', N'Phường 4'),
('29911', '867', '87', N'Phường 2'),
('29914', '867', '87', N'Xã Tân Khánh Đông'),
('29917', '867', '87', N'Phường Tân Quy Đông'),
('29919', '867', '87', N'Phường An Hoà'),
('29920', '867', '87', N'Xã Tân Quy Tây'),
('29923', '867', '87', N'Xã Tân Phú Đông'),
('29954', '868', '87', N'Phường An Lộc'),
('29955', '868', '87', N'Phường An Thạnh'),
('29959', '868', '87', N'Xã Bình Thạnh'),
('29965', '868', '87', N'Xã Tân Hội'),
('29978', '868', '87', N'Phường An Lạc'),
('29986', '868', '87', N'Phường An Bình B'),
('29989', '868', '87', N'Phường An Bình A'),
('29926', '869', '87', N'Thị trấn Sa Rài'),
('29929', '869', '87', N'Xã Tân Hộ Cơ'),
('29932', '869', '87', N'Xã Thông Bình'),
('29935', '869', '87', N'Xã Bình Phú'),
('29938', '869', '87', N'Xã Tân Thành A'),
('29941', '869', '87', N'Xã Tân Thành B'),
('29944', '869', '87', N'Xã Tân Phước'),
('29947', '869', '87', N'Xã Tân Công Chí'),
('29950', '869', '87', N'Xã An Phước'),
('29956', '870', '87', N'Xã Thường Phước 1'),
('29962', '870', '87', N'Xã Thường Thới Hậu A'),
('29971', '870', '87', N'Thị trấn Thường Thới Tiền'),
('29974', '870', '87', N'Xã Thường Phước 2'),
('29977', '870', '87', N'Xã Thường Lạc'),
('29980', '870', '87', N'Xã Long Khánh A'),
('29983', '870', '87', N'Xã Long Khánh B'),
('29992', '870', '87', N'Xã Long Thuận'),
('29995', '870', '87', N'Xã Phú Thuận B'),
('29998', '870', '87', N'Xã Phú Thuận A'),
('30001', '871', '87', N'Thị trấn Tràm Chim'),
('30004', '871', '87', N'Xã Hoà Bình'),
('30007', '871', '87', N'Xã Tân Công Sính'),
('30010', '871', '87', N'Xã Phú Hiệp'),
('30013', '871', '87', N'Xã Phú Đức'),
('30016', '871', '87', N'Xã Phú Thành B'),
('30019', '871', '87', N'Xã An Hòa'),
('30022', '871', '87', N'Xã An Long'),
('30025', '871', '87', N'Xã Phú Cường'),
('30028', '871', '87', N'Xã Phú Ninh'),
('30031', '871', '87', N'Xã Phú Thọ'),
('30034', '871', '87', N'Xã Phú Thành A'),
('30037', '872', '87', N'Thị trấn Mỹ An'),
('30040', '872', '87', N'Xã Thạnh Lợi'),
('30043', '872', '87', N'Xã Hưng Thạnh'),
('30046', '872', '87', N'Xã Trường Xuân'),
('30049', '872', '87', N'Xã Tân Kiều'),
('30052', '872', '87', N'Xã Mỹ Hòa'),
('30055', '872', '87', N'Xã Mỹ Quý'),
('30058', '872', '87', N'Xã Mỹ Đông'),
('30061', '872', '87', N'Xã Đốc Binh Kiều'),
('30064', '872', '87', N'Xã Mỹ An'),
('30067', '872', '87', N'Xã Phú Điền'),
('30070', '872', '87', N'Xã Láng Biển'),
('30073', '872', '87', N'Xã Thanh Mỹ'),
('30076', '873', '87', N'Thị trấn Mỹ Thọ'),
('30079', '873', '87', N'Xã Gáo Giồng'),
('30082', '873', '87', N'Xã Phương Thịnh'),
('30085', '873', '87', N'Xã Ba Sao'),
('30088', '873', '87', N'Xã Phong Mỹ'),
('30091', '873', '87', N'Xã Tân Nghĩa'),
('30094', '873', '87', N'Xã Phương Trà'),
('30097', '873', '87', N'Xã Nhị Mỹ'),
('30100', '873', '87', N'Xã Mỹ Thọ'),
('30103', '873', '87', N'Xã Tân Hội Trung'),
('30106', '873', '87', N'Xã An Bình'),
('30109', '873', '87', N'Xã Mỹ Hội'),
('30112', '873', '87', N'Xã Mỹ Hiệp'),
('30115', '873', '87', N'Xã Mỹ Long'),
('30118', '873', '87', N'Xã Bình Hàng Trung'),
('30121', '873', '87', N'Xã Mỹ Xương'),
('30124', '873', '87', N'Xã Bình Hàng Tây'),
('30127', '873', '87', N'Xã Bình Thạnh'),
('30130', '874', '87', N'Thị trấn Thanh Bình'),
('30133', '874', '87', N'Xã Tân Quới'),
('30136', '874', '87', N'Xã Tân Hòa'),
('30139', '874', '87', N'Xã An Phong'),
('30142', '874', '87', N'Xã Phú Lợi'),
('30145', '874', '87', N'Xã Tân Mỹ'),
('30148', '874', '87', N'Xã Bình Tấn'),
('30151', '874', '87', N'Xã Tân Huề'),
('30154', '874', '87', N'Xã Tân Bình'),
('30157', '874', '87', N'Xã Tân Thạnh'),
('30160', '874', '87', N'Xã Tân Phú'),
('30163', '874', '87', N'Xã Bình Thành'),
('30166', '874', '87', N'Xã Tân Long'),
('30169', '875', '87', N'Thị trấn Lấp Vò'),
('30172', '875', '87', N'Xã Mỹ An Hưng A'),
('30175', '875', '87', N'Xã Tân Mỹ'),
('30178', '875', '87', N'Xã Mỹ An Hưng B'),
('30181', '875', '87', N'Xã Tân Khánh Trung'),
('30184', '875', '87', N'Xã Long Hưng A'),
('30187', '875', '87', N'Xã Vĩnh Thạnh'),
('30190', '875', '87', N'Xã Long Hưng B'),
('30193', '875', '87', N'Xã Bình Thành'),
('30196', '875', '87', N'Xã Định An'),
('30199', '875', '87', N'Xã Định Yên'),
('30202', '875', '87', N'Xã Hội An Đông'),
('30205', '875', '87', N'Xã Bình Thạnh Trung'),
('30208', '876', '87', N'Thị trấn Lai Vung'),
('30211', '876', '87', N'Xã Tân Dương'),
('30214', '876', '87', N'Xã Hòa Thành'),
('30217', '876', '87', N'Xã Long Hậu'),
('30220', '876', '87', N'Xã Tân Phước'),
('30223', '876', '87', N'Xã Hòa Long'),
('30226', '876', '87', N'Xã Tân Thành'),
('30229', '876', '87', N'Xã Long Thắng'),
('30232', '876', '87', N'Xã Vĩnh Thới'),
('30235', '876', '87', N'Xã Tân Hòa'),
('30238', '876', '87', N'Xã Định Hòa'),
('30241', '876', '87', N'Xã Phong Hòa'),
('30244', '877', '87', N'Thị trấn Cái Tàu Hạ'),
('30247', '877', '87', N'Xã An Hiệp'),
('30250', '877', '87', N'Xã An Nhơn'),
('30253', '877', '87', N'Xã Tân Nhuận Đông'),
('30256', '877', '87', N'Xã Tân Bình'),
('30259', '877', '87', N'Xã Tân Phú Trung'),
('30262', '877', '87', N'Xã Phú Long'),
('30265', '877', '87', N'Xã An Phú Thuận'),
('30268', '877', '87', N'Xã Phú Hựu'),
('30271', '877', '87', N'Xã An Khánh'),
('30274', '877', '87', N'Xã Tân Phú'),
('30277', '877', '87', N'Xã Hòa Tân'),
('30280', '883', '89', N'Phường Mỹ Bình'),
('30283', '883', '89', N'Phường Mỹ Long'),
('30286', '883', '89', N'Phường Mỹ Xuyên'),
('30289', '883', '89', N'Phường Bình Đức'),
('30292', '883', '89', N'Phường Bình Khánh'),
('30295', '883', '89', N'Phường Mỹ Phước'),
('30298', '883', '89', N'Phường Mỹ Quý'),
('30301', '883', '89', N'Phường Mỹ Thới'),
('30304', '883', '89', N'Phường Mỹ Thạnh'),
('30307', '883', '89', N'Phường Mỹ Hòa'),
('30310', '883', '89', N'Xã Mỹ Khánh'),
('30313', '883', '89', N'Xã Mỹ Hoà Hưng'),
('30316', '884', '89', N'Phường Châu Phú B'),
('30319', '884', '89', N'Phường Châu Phú A'),
('30322', '884', '89', N'Phường Vĩnh Mỹ'),
('30325', '884', '89', N'Phường Núi Sam'),
('30328', '884', '89', N'Phường Vĩnh Ngươn'),
('30331', '884', '89', N'Xã Vĩnh Tế'),
('30334', '884', '89', N'Xã Vĩnh Châu'),
('30337', '886', '89', N'Thị trấn An Phú'),
('30340', '886', '89', N'Xã Khánh An'),
('30341', '886', '89', N'Thị trấn Long Bình'),
('30343', '886', '89', N'Xã Khánh Bình'),
('30346', '886', '89', N'Xã Quốc Thái'),
('30349', '886', '89', N'Xã Nhơn Hội'),
('30352', '886', '89', N'Xã Phú Hữu'),
('30355', '886', '89', N'Xã Phú Hội'),
('30358', '886', '89', N'Xã Phước Hưng'),
('30361', '886', '89', N'Xã Vĩnh Lộc'),
('30364', '886', '89', N'Xã Vĩnh Hậu'),
('30367', '886', '89', N'Xã Vĩnh Trường'),
('30370', '886', '89', N'Xã Vĩnh Hội Đông'),
('30373', '886', '89', N'Thị trấn Đa Phước'),
('30376', '887', '89', N'Phường Long Thạnh'),
('30377', '887', '89', N'Phường Long Hưng'),
('30378', '887', '89', N'Phường Long Châu'),
('30379', '887', '89', N'Xã Phú Lộc'),
('30382', '887', '89', N'Xã Vĩnh Xương'),
('30385', '887', '89', N'Xã Vĩnh Hòa'),
('30387', '887', '89', N'Xã Tân Thạnh'),
('30388', '887', '89', N'Xã Tân An'),
('30391', '887', '89', N'Xã Long An'),
('30394', '887', '89', N'Phường Long Phú'),
('30397', '887', '89', N'Xã Châu Phong'),
('30400', '887', '89', N'Xã Phú Vĩnh'),
('30403', '887', '89', N'Xã Lê Chánh'),
('30412', '887', '89', N'Phường Long Sơn'),
('30406', '888', '89', N'Thị trấn Phú Mỹ'),
('30409', '888', '89', N'Thị trấn Chợ Vàm'),
('30415', '888', '89', N'Xã Long Hoà'),
('30418', '888', '89', N'Xã Phú Long'),
('30421', '888', '89', N'Xã Phú Lâm'),
('30424', '888', '89', N'Xã Phú Hiệp'),
('30427', '888', '89', N'Xã Phú Thạnh'),
('30430', '888', '89', N'Xã Hoà Lạc'),
('30433', '888', '89', N'Xã Phú Thành'),
('30436', '888', '89', N'Xã Phú An'),
('30439', '888', '89', N'Xã Phú Xuân'),
('30442', '888', '89', N'Xã Hiệp Xương'),
('30445', '888', '89', N'Xã Phú Bình'),
('30448', '888', '89', N'Xã Phú Thọ'),
('30451', '888', '89', N'Xã Phú Hưng'),
('30454', '888', '89', N'Xã Bình Thạnh Đông'),
('30457', '888', '89', N'Xã Tân Hòa'),
('30460', '888', '89', N'Xã Tân Trung'),
('30463', '889', '89', N'Thị trấn Cái Dầu'),
('30466', '889', '89', N'Xã Khánh Hòa'),
('30469', '889', '89', N'Xã Mỹ Đức'),
('30472', '889', '89', N'Xã Mỹ Phú'),
('30475', '889', '89', N'Xã Ô Long Vỹ'),
('30478', '889', '89', N'Thị trấn Vĩnh Thạnh Trung'),
('30481', '889', '89', N'Xã Thạnh Mỹ Tây'),
('30484', '889', '89', N'Xã Bình Long'),
('30487', '889', '89', N'Xã Bình Mỹ'),
('30490', '889', '89', N'Xã Bình Thủy'),
('30493', '889', '89', N'Xã Đào Hữu Cảnh'),
('30496', '889', '89', N'Xã Bình Phú'),
('30499', '889', '89', N'Xã Bình Chánh'),
('30502', '890', '89', N'Phường Nhà Bàng'),
('30505', '890', '89', N'Phường Chi Lăng'),
('30508', '890', '89', N'Phường Núi Voi'),
('30511', '890', '89', N'Phường Nhơn Hưng'),
('30514', '890', '89', N'Phường An Phú'),
('30517', '890', '89', N'Phường Thới Sơn'),
('30520', '890', '89', N'Phường Tịnh Biên'),
('30523', '890', '89', N'Xã Văn Giáo'),
('30526', '890', '89', N'Xã An Cư'),
('30529', '890', '89', N'Xã An Nông'),
('30532', '890', '89', N'Xã Vĩnh Trung'),
('30535', '890', '89', N'Xã Tân Lợi'),
('30538', '890', '89', N'Xã An Hảo'),
('30541', '890', '89', N'Xã Tân Lập'),
('30544', '891', '89', N'Thị trấn Tri Tôn'),
('30547', '891', '89', N'Thị trấn Ba Chúc'),
('30550', '891', '89', N'Xã Lạc Quới'),
('30553', '891', '89', N'Xã Lê Trì'),
('30556', '891', '89', N'Xã Vĩnh Gia'),
('30559', '891', '89', N'Xã Vĩnh Phước'),
('30562', '891', '89', N'Xã Châu Lăng'),
('30565', '891', '89', N'Xã Lương Phi'),
('30568', '891', '89', N'Xã Lương An Trà'),
('30571', '891', '89', N'Xã Tà Đảnh'),
('30574', '891', '89', N'Xã Núi Tô'),
('30577', '891', '89', N'Xã An Tức'),
('30580', '891', '89', N'Thị trấn Cô Tô'),
('30583', '891', '89', N'Xã Tân Tuyến'),
('30586', '891', '89', N'Xã Ô Lâm'),
('30589', '892', '89', N'Thị trấn An Châu'),
('30592', '892', '89', N'Xã An Hòa'),
('30595', '892', '89', N'Xã Cần Đăng'),
('30598', '892', '89', N'Xã Vĩnh Hanh'),
('30601', '892', '89', N'Xã Bình Thạnh'),
('30604', '892', '89', N'Thị trấn Vĩnh Bình'),
('30607', '892', '89', N'Xã Bình Hòa'),
('30610', '892', '89', N'Xã Vĩnh An'),
('30613', '892', '89', N'Xã Hòa Bình Thạnh'),
('30616', '892', '89', N'Xã Vĩnh Lợi'),
('30619', '892', '89', N'Xã Vĩnh Nhuận'),
('30622', '892', '89', N'Xã Tân Phú'),
('30625', '892', '89', N'Xã Vĩnh Thành'),
('30628', '893', '89', N'Thị trấn Chợ Mới'),
('30631', '893', '89', N'Thị trấn Mỹ Luông'),
('30634', '893', '89', N'Xã Kiến An'),
('30637', '893', '89', N'Xã Mỹ Hội Đông'),
('30640', '893', '89', N'Xã Long Điền A'),
('30643', '893', '89', N'Xã Tấn Mỹ'),
('30646', '893', '89', N'Xã Long Điền B'),
('30649', '893', '89', N'Xã Kiến Thành'),
('30652', '893', '89', N'Xã Mỹ Hiệp'),
('30655', '893', '89', N'Xã Mỹ An'),
('30658', '893', '89', N'Xã Nhơn Mỹ'),
('30661', '893', '89', N'Xã Long Giang'),
('30664', '893', '89', N'Xã Long Kiến'),
('30667', '893', '89', N'Xã Bình Phước Xuân'),
('30670', '893', '89', N'Xã An Thạnh Trung'),
('30673', '893', '89', N'Thị trấn Hội An'),
('30676', '893', '89', N'Xã Hòa Bình'),
('30679', '893', '89', N'Xã Hòa An'),
('30682', '894', '89', N'Thị trấn Núi Sập'),
('30685', '894', '89', N'Thị trấn Phú Hoà'),
('30688', '894', '89', N'Thị trấn Óc Eo'),
('30691', '894', '89', N'Xã Tây Phú'),
('30692', '894', '89', N'Xã An Bình'),
('30694', '894', '89', N'Xã Vĩnh Phú'),
('30697', '894', '89', N'Xã Vĩnh Trạch'),
('30700', '894', '89', N'Xã Phú Thuận'),
('30703', '894', '89', N'Xã Vĩnh Chánh'),
('30706', '894', '89', N'Xã Định Mỹ'),
('30709', '894', '89', N'Xã Định Thành'),
('30712', '894', '89', N'Xã Mỹ Phú Đông'),
('30715', '894', '89', N'Xã Vọng Đông'),
('30718', '894', '89', N'Xã Vĩnh Khánh'),
('30721', '894', '89', N'Xã Thoại Giang'),
('30724', '894', '89', N'Xã Bình Thành'),
('30727', '894', '89', N'Xã Vọng Thê'),
('30733', '899', '91', N'Phường Vĩnh Thanh'),
('30736', '899', '91', N'Phường Vĩnh Quang'),
('30739', '899', '91', N'Phường Vĩnh Hiệp'),
('30742', '899', '91', N'Phường Vĩnh Thanh Vân'),
('30745', '899', '91', N'Phường Vĩnh Lạc'),
('30748', '899', '91', N'Phường An Hòa'),
('30751', '899', '91', N'Phường An Bình'),
('30754', '899', '91', N'Phường Rạch Sỏi'),
('30757', '899', '91', N'Phường Vĩnh Lợi'),
('30760', '899', '91', N'Phường Vĩnh Thông'),
('30763', '899', '91', N'Xã Phi Thông'),
('30766', '900', '91', N'Phường Tô Châu'),
('30769', '900', '91', N'Phường Đông Hồ'),
('30772', '900', '91', N'Phường Bình San'),
('30775', '900', '91', N'Phường Pháo Đài'),
('30778', '900', '91', N'Phường Mỹ Đức'),
('30781', '900', '91', N'Xã Tiên Hải'),
('30784', '900', '91', N'Xã Thuận Yên'),
('30787', '902', '91', N'Thị trấn Kiên Lương'),
('30790', '902', '91', N'Xã Kiên Bình'),
('30802', '902', '91', N'Xã Hòa Điền'),
('30805', '902', '91', N'Xã Dương Hòa'),
('30808', '902', '91', N'Xã Bình An'),
('30809', '902', '91', N'Xã Bình Trị'),
('30811', '902', '91', N'Xã Sơn Hải'),
('30814', '902', '91', N'Xã Hòn Nghệ'),
('30817', '903', '91', N'Thị trấn Hòn Đất'),
('30820', '903', '91', N'Thị trấn Sóc Sơn'),
('30823', '903', '91', N'Xã Bình Sơn'),
('30826', '903', '91', N'Xã Bình Giang'),
('30828', '903', '91', N'Xã Mỹ Thái'),
('30829', '903', '91', N'Xã Nam Thái Sơn'),
('30832', '903', '91', N'Xã Mỹ Hiệp Sơn'),
('30835', '903', '91', N'Xã Sơn Kiên'),
('30836', '903', '91', N'Xã Sơn Bình'),
('30838', '903', '91', N'Xã Mỹ Thuận'),
('30840', '903', '91', N'Xã Lình Huỳnh'),
('30841', '903', '91', N'Xã Thổ Sơn'),
('30844', '903', '91', N'Xã Mỹ Lâm'),
('30847', '903', '91', N'Xã Mỹ Phước'),
('30850', '904', '91', N'Thị trấn Tân Hiệp'),
('30853', '904', '91', N'Xã Tân Hội'),
('30856', '904', '91', N'Xã Tân Thành'),
('30859', '904', '91', N'Xã Tân Hiệp B'),
('30860', '904', '91', N'Xã Tân Hoà'),
('30862', '904', '91', N'Xã Thạnh Đông B'),
('30865', '904', '91', N'Xã Thạnh Đông'),
('30868', '904', '91', N'Xã Tân Hiệp A'),
('30871', '904', '91', N'Xã Tân An'),
('30874', '904', '91', N'Xã Thạnh Đông A'),
('30877', '904', '91', N'Xã Thạnh Trị'),
('30880', '905', '91', N'Thị trấn Minh Lương'),
('30883', '905', '91', N'Xã Mong Thọ A'),
('30886', '905', '91', N'Xã Mong Thọ B'),
('30887', '905', '91', N'Xã Mong Thọ'),
('30889', '905', '91', N'Xã Giục Tượng'),
('30892', '905', '91', N'Xã Vĩnh Hòa Hiệp'),
('30893', '905', '91', N'Xã Vĩnh Hoà Phú'),
('30895', '905', '91', N'Xã Minh Hòa'),
('30898', '905', '91', N'Xã Bình An'),
('30901', '905', '91', N'Xã Thạnh Lộc'),
('30904', '906', '91', N'Thị trấn Giồng Riềng'),
('30907', '906', '91', N'Xã Thạnh Hưng'),
('30910', '906', '91', N'Xã Thạnh Phước'),
('30913', '906', '91', N'Xã Thạnh Lộc'),
('30916', '906', '91', N'Xã Thạnh Hòa'),
('30917', '906', '91', N'Xã Thạnh Bình'),
('30919', '906', '91', N'Xã Bàn Thạch'),
('30922', '906', '91', N'Xã Bàn Tân Định'),
('30925', '906', '91', N'Xã Ngọc Thành'),
('30928', '906', '91', N'Xã Ngọc Chúc'),
('30931', '906', '91', N'Xã Ngọc Thuận'),
('30934', '906', '91', N'Xã Hòa Hưng'),
('30937', '906', '91', N'Xã Hoà Lợi'),
('30940', '906', '91', N'Xã Hoà An'),
('30943', '906', '91', N'Xã Long Thạnh'),
('30946', '906', '91', N'Xã Vĩnh Thạnh'),
('30947', '906', '91', N'Xã Vĩnh Phú'),
('30949', '906', '91', N'Xã Hòa Thuận'),
('30950', '906', '91', N'Xã Ngọc Hoà'),
('30952', '907', '91', N'Thị trấn Gò Quao')
) AS src ([Code], [DistrictCode], [ProvinceCode], [Name])
INNER JOIN [dbo].[VnDistrict] d ON d.[Code] = src.[DistrictCode]
INNER JOIN [dbo].[VnProvince] p ON p.[Id] = d.[ProvinceId] AND p.[Code] = src.[ProvinceCode]
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[VnWard] w WHERE w.[Code] = src.[Code])
  AND NOT EXISTS (SELECT 1 FROM [dbo].[VnWard] w WHERE w.[DistrictId] = d.[Id] AND w.[Name] = src.[Name]);
GO

-- Thêm mới: Chèn Phường/Xã còn thiếu vào đúng Quận/Huyện và Tỉnh/Thành phố, không ghi đè dữ liệu cũ.
INSERT INTO [dbo].[VnWard] ([DistrictId], [Code], [Name])
SELECT d.[Id], src.[Code], src.[Name]
FROM (VALUES
('30955', '907', '91', N'Xã Vĩnh Hòa Hưng Bắc'),
('30958', '907', '91', N'Xã Định Hòa'),
('30961', '907', '91', N'Xã Thới Quản'),
('30964', '907', '91', N'Xã Định An'),
('30967', '907', '91', N'Xã Thủy Liễu'),
('30970', '907', '91', N'Xã Vĩnh Hòa Hưng Nam'),
('30973', '907', '91', N'Xã Vĩnh Phước A'),
('30976', '907', '91', N'Xã Vĩnh Phước B'),
('30979', '907', '91', N'Xã Vĩnh Tuy'),
('30982', '907', '91', N'Xã Vĩnh Thắng'),
('30985', '908', '91', N'Thị trấn Thứ Ba'),
('30988', '908', '91', N'Xã Tây Yên'),
('30991', '908', '91', N'Xã Tây Yên A'),
('30994', '908', '91', N'Xã Nam Yên'),
('30997', '908', '91', N'Xã Hưng Yên'),
('31000', '908', '91', N'Xã Nam Thái'),
('31003', '908', '91', N'Xã Nam Thái A'),
('31006', '908', '91', N'Xã Đông Thái'),
('31009', '908', '91', N'Xã Đông Yên'),
('31018', '909', '91', N'Thị trấn Thứ Mười Một'),
('31021', '909', '91', N'Xã Thuận Hoà'),
('31024', '909', '91', N'Xã Đông Hòa'),
('31030', '909', '91', N'Xã Đông Thạnh'),
('31031', '909', '91', N'Xã Tân Thạnh'),
('31033', '909', '91', N'Xã Đông Hưng'),
('31036', '909', '91', N'Xã Đông Hưng A'),
('31039', '909', '91', N'Xã Đông Hưng B'),
('31042', '909', '91', N'Xã Vân Khánh'),
('31045', '909', '91', N'Xã Vân Khánh Đông'),
('31048', '909', '91', N'Xã Vân Khánh Tây'),
('31051', '910', '91', N'Thị trấn Vĩnh Thuận'),
('31060', '910', '91', N'Xã Vĩnh Bình Bắc'),
('31063', '910', '91', N'Xã Vĩnh Bình Nam'),
('31064', '910', '91', N'Xã Bình Minh'),
('31069', '910', '91', N'Xã Vĩnh Thuận'),
('31072', '910', '91', N'Xã Tân Thuận'),
('31074', '910', '91', N'Xã Phong Đông'),
('31075', '910', '91', N'Xã Vĩnh Phong'),
('31078', '911', '91', N'Phường Dương Đông'),
('31081', '911', '91', N'Phường An Thới'),
('31084', '911', '91', N'Xã Cửa Cạn'),
('31087', '911', '91', N'Xã Gành Dầu'),
('31090', '911', '91', N'Xã Cửa Dương'),
('31093', '911', '91', N'Xã Hàm Ninh'),
('31096', '911', '91', N'Xã Dương Tơ'),
('31102', '911', '91', N'Xã Bãi Thơm'),
('31105', '911', '91', N'Xã Thổ Châu'),
('31108', '912', '91', N'Xã Hòn Tre'),
('31111', '912', '91', N'Xã Lại Sơn'),
('31114', '912', '91', N'Xã An Sơn'),
('31115', '912', '91', N'Xã Nam Du'),
('31012', '913', '91', N'Xã Thạnh Yên'),
('31015', '913', '91', N'Xã Thạnh Yên A'),
('31027', '913', '91', N'Xã An Minh Bắc'),
('31054', '913', '91', N'Xã Vĩnh Hòa'),
('31057', '913', '91', N'Xã Hoà Chánh'),
('31066', '913', '91', N'Xã Minh Thuận'),
('30791', '914', '91', N'Xã Vĩnh Phú'),
('30793', '914', '91', N'Xã Vĩnh Điều'),
('30796', '914', '91', N'Xã Tân Khánh Hòa'),
('30797', '914', '91', N'Xã Phú Lợi'),
('30799', '914', '91', N'Xã Phú Mỹ'),
('31117', '916', '92', N'Phường Cái Khế'),
('31120', '916', '92', N'Phường An Hòa'),
('31123', '916', '92', N'Phường Thới Bình'),
('31135', '916', '92', N'Phường Tân An'),
('31144', '916', '92', N'Phường Xuân Khánh'),
('31147', '916', '92', N'Phường Hưng Lợi'),
('31149', '916', '92', N'Phường An Khánh'),
('31150', '916', '92', N'Phường An Bình'),
('31153', '917', '92', N'Phường Châu Văn Liêm'),
('31154', '917', '92', N'Phường Thới Hòa'),
('31156', '917', '92', N'Phường Thới Long'),
('31157', '917', '92', N'Phường Long Hưng'),
('31159', '917', '92', N'Phường Thới An'),
('31162', '917', '92', N'Phường Phước Thới'),
('31165', '917', '92', N'Phường Trường Lạc'),
('31168', '918', '92', N'Phường Bình Thủy'),
('31169', '918', '92', N'Phường Trà An'),
('31171', '918', '92', N'Phường Trà Nóc'),
('31174', '918', '92', N'Phường Thới An Đông'),
('31177', '918', '92', N'Phường An Thới'),
('31178', '918', '92', N'Phường Bùi Hữu Nghĩa'),
('31180', '918', '92', N'Phường Long Hòa'),
('31183', '918', '92', N'Phường Long Tuyền'),
('31186', '919', '92', N'Phường Lê Bình'),
('31189', '919', '92', N'Phường Hưng Phú'),
('31192', '919', '92', N'Phường Hưng Thạnh'),
('31195', '919', '92', N'Phường Ba Láng'),
('31198', '919', '92', N'Phường Thường Thạnh'),
('31201', '919', '92', N'Phường Phú Thứ'),
('31204', '919', '92', N'Phường Tân Phú'),
('31207', '923', '92', N'Phường Thốt Nốt'),
('31210', '923', '92', N'Phường Thới Thuận'),
('31212', '923', '92', N'Phường Thuận An'),
('31213', '923', '92', N'Phường Tân Lộc'),
('31216', '923', '92', N'Phường Trung Nhứt'),
('31217', '923', '92', N'Phường Thạnh Hoà'),
('31219', '923', '92', N'Phường Trung Kiên'),
('31227', '923', '92', N'Phường Tân Hưng'),
('31228', '923', '92', N'Phường Thuận Hưng'),
('31211', '924', '92', N'Xã Vĩnh Bình'),
('31231', '924', '92', N'Thị trấn Thanh An'),
('31232', '924', '92', N'Thị trấn Vĩnh Thạnh'),
('31234', '924', '92', N'Xã Thạnh Mỹ'),
('31237', '924', '92', N'Xã Vĩnh Trinh'),
('31240', '924', '92', N'Xã Thạnh An'),
('31241', '924', '92', N'Xã Thạnh Tiến'),
('31243', '924', '92', N'Xã Thạnh Thắng'),
('31244', '924', '92', N'Xã Thạnh Lợi'),
('31246', '924', '92', N'Xã Thạnh Qưới'),
('31252', '924', '92', N'Xã Thạnh Lộc'),
('31222', '925', '92', N'Xã Trung An'),
('31225', '925', '92', N'Xã Trung Thạnh'),
('31249', '925', '92', N'Xã Thạnh Phú'),
('31255', '925', '92', N'Xã Trung Hưng'),
('31261', '925', '92', N'Thị trấn Cờ Đỏ'),
('31264', '925', '92', N'Xã Thới Hưng'),
('31273', '925', '92', N'Xã Đông Hiệp'),
('31274', '925', '92', N'Xã Đông Thắng'),
('31276', '925', '92', N'Xã Thới Đông'),
('31277', '925', '92', N'Xã Thới Xuân'),
('31299', '926', '92', N'Thị trấn Phong Điền'),
('31300', '926', '92', N'Xã Nhơn Ái'),
('31303', '926', '92', N'Xã Giai Xuân'),
('31306', '926', '92', N'Xã Tân Thới'),
('31309', '926', '92', N'Xã Trường Long'),
('31312', '926', '92', N'Xã Mỹ Khánh'),
('31315', '926', '92', N'Xã Nhơn Nghĩa'),
('31258', '927', '92', N'Thị trấn Thới Lai'),
('31267', '927', '92', N'Xã Thới Thạnh'),
('31268', '927', '92', N'Xã Tân Thạnh'),
('31270', '927', '92', N'Xã Xuân Thắng'),
('31279', '927', '92', N'Xã Đông Bình'),
('31282', '927', '92', N'Xã Đông Thuận'),
('31285', '927', '92', N'Xã Thới Tân'),
('31286', '927', '92', N'Xã Trường Thắng'),
('31288', '927', '92', N'Xã Định Môn'),
('31291', '927', '92', N'Xã Trường Thành'),
('31294', '927', '92', N'Xã Trường Xuân'),
('31297', '927', '92', N'Xã Trường Xuân A'),
('31298', '927', '92', N'Xã Trường Xuân B'),
('31318', '930', '93', N'Phường I'),
('31321', '930', '93', N'Phường III'),
('31324', '930', '93', N'Phường IV'),
('31327', '930', '93', N'Phường V'),
('31330', '930', '93', N'Phường VII'),
('31333', '930', '93', N'Xã Vị Tân'),
('31336', '930', '93', N'Xã Hoả Lựu'),
('31338', '930', '93', N'Xã Tân Tiến'),
('31339', '930', '93', N'Xã Hoả Tiến'),
('31340', '931', '93', N'Phường Ngã Bảy'),
('31341', '931', '93', N'Phường Lái Hiếu'),
('31343', '931', '93', N'Phường Hiệp Thành'),
('31344', '931', '93', N'Phường Hiệp Lợi'),
('31411', '931', '93', N'Xã Đại Thành'),
('31414', '931', '93', N'Xã Tân Thành'),
('31342', '932', '93', N'Thị trấn Một Ngàn'),
('31345', '932', '93', N'Xã Tân Hoà'),
('31346', '932', '93', N'Thị trấn Bảy Ngàn'),
('31348', '932', '93', N'Xã Trường Long Tây'),
('31351', '932', '93', N'Xã Trường Long A'),
('31357', '932', '93', N'Xã Nhơn Nghĩa A'),
('31359', '932', '93', N'Thị trấn Rạch Gòi'),
('31360', '932', '93', N'Xã Thạnh Xuân'),
('31362', '932', '93', N'Thị trấn Cái Tắc'),
('31363', '932', '93', N'Xã Tân Phú Thạnh'),
('31366', '933', '93', N'Thị trấn Ngã Sáu'),
('31369', '933', '93', N'Xã Đông Thạnh'),
('31375', '933', '93', N'Xã Đông Phú'),
('31378', '933', '93', N'Xã Phú Hữu'),
('31379', '933', '93', N'Xã Phú Tân'),
('31381', '933', '93', N'Thị trấn Mái Dầm'),
('31384', '933', '93', N'Xã Đông Phước'),
('31387', '933', '93', N'Xã Đông Phước A'),
('31393', '934', '93', N'Thị trấn Kinh Cùng'),
('31396', '934', '93', N'Thị trấn Cây Dương'),
('31399', '934', '93', N'Xã Tân Bình'),
('31402', '934', '93', N'Xã Bình Thành'),
('31405', '934', '93', N'Xã Thạnh Hòa'),
('31408', '934', '93', N'Xã Long Thạnh'),
('31417', '934', '93', N'Xã Phụng Hiệp'),
('31420', '934', '93', N'Xã Hòa Mỹ'),
('31423', '934', '93', N'Xã Hòa An'),
('31426', '934', '93', N'Xã Phương Bình'),
('31429', '934', '93', N'Xã Hiệp Hưng'),
('31432', '934', '93', N'Xã Tân Phước Hưng'),
('31433', '934', '93', N'Thị trấn Búng Tàu'),
('31435', '934', '93', N'Xã Phương Phú'),
('31438', '934', '93', N'Xã Tân Long'),
('31441', '935', '93', N'Thị trấn Nàng Mau'),
('31444', '935', '93', N'Xã Vị Trung'),
('31447', '935', '93', N'Xã Vị Thuỷ'),
('31450', '935', '93', N'Xã Vị Thắng'),
('31453', '935', '93', N'Xã Vĩnh Thuận Tây'),
('31456', '935', '93', N'Xã Vĩnh Trung'),
('31459', '935', '93', N'Xã Vĩnh Tường'),
('31462', '935', '93', N'Xã Vị Đông'),
('31465', '935', '93', N'Xã Vị Thanh'),
('31468', '935', '93', N'Xã Vị Bình'),
('31483', '936', '93', N'Xã Thuận Hưng'),
('31484', '936', '93', N'Xã Thuận Hòa'),
('31486', '936', '93', N'Xã Vĩnh Thuận Đông'),
('31489', '936', '93', N'Thị trấn Vĩnh Viễn'),
('31490', '936', '93', N'Xã Vĩnh Viễn A'),
('31492', '936', '93', N'Xã Lương Tâm'),
('31493', '936', '93', N'Xã Lương Nghĩa'),
('31495', '936', '93', N'Xã Xà Phiên'),
('31471', '937', '93', N'Phường Thuận An'),
('31472', '937', '93', N'Phường Trà Lồng'),
('31473', '937', '93', N'Phường Bình Thạnh'),
('31474', '937', '93', N'Xã Long Bình'),
('31475', '937', '93', N'Phường Vĩnh Tường'),
('31477', '937', '93', N'Xã Long Trị'),
('31478', '937', '93', N'Xã Long Trị A'),
('31480', '937', '93', N'Xã Long Phú'),
('31481', '937', '93', N'Xã Tân Phú'),
('31498', '941', '94', N'Phường 5'),
('31501', '941', '94', N'Phường 7'),
('31504', '941', '94', N'Phường 8'),
('31507', '941', '94', N'Phường 6'),
('31510', '941', '94', N'Phường 2'),
('31516', '941', '94', N'Phường 4'),
('31519', '941', '94', N'Phường 3'),
('31522', '941', '94', N'Phường 1'),
('31525', '941', '94', N'Phường 10'),
('31569', '942', '94', N'Thị trấn Châu Thành'),
('31570', '942', '94', N'Xã Hồ Đắc Kiện'),
('31573', '942', '94', N'Xã Phú Tâm'),
('31576', '942', '94', N'Xã Thuận Hòa'),
('31582', '942', '94', N'Xã Phú Tân'),
('31585', '942', '94', N'Xã Thiện Mỹ'),
('31594', '942', '94', N'Xã An Hiệp'),
('31600', '942', '94', N'Xã An Ninh'),
('31528', '943', '94', N'Thị trấn Kế Sách'),
('31531', '943', '94', N'Thị trấn An Lạc Thôn'),
('31534', '943', '94', N'Xã Xuân Hòa'),
('31537', '943', '94', N'Xã Phong Nẫm'),
('31540', '943', '94', N'Xã An Lạc Tây'),
('31543', '943', '94', N'Xã Trinh Phú'),
('31546', '943', '94', N'Xã Ba Trinh'),
('31549', '943', '94', N'Xã Thới An Hội'),
('31552', '943', '94', N'Xã Nhơn Mỹ'),
('31555', '943', '94', N'Xã Kế Thành'),
('31558', '943', '94', N'Xã Kế An'),
('31561', '943', '94', N'Xã Đại Hải'),
('31564', '943', '94', N'Xã An Mỹ'),
('31567', '944', '94', N'Thị trấn Huỳnh Hữu Nghĩa'),
('31579', '944', '94', N'Xã Long Hưng'),
('31588', '944', '94', N'Xã Hưng Phú'),
('31591', '944', '94', N'Xã Mỹ Hương'),
('31597', '944', '94', N'Xã Mỹ Tú'),
('31603', '944', '94', N'Xã Mỹ Phước'),
('31606', '944', '94', N'Xã Thuận Hưng'),
('31609', '944', '94', N'Xã Mỹ Thuận'),
('31612', '944', '94', N'Xã Phú Mỹ'),
('31615', '945', '94', N'Thị trấn Cù Lao Dung'),
('31618', '945', '94', N'Xã An Thạnh 1'),
('31621', '945', '94', N'Xã An Thạnh Tây'),
('31624', '945', '94', N'Xã An Thạnh Đông'),
('31627', '945', '94', N'Xã Đại Ân 1'),
('31630', '945', '94', N'Xã An Thạnh 2'),
('31633', '945', '94', N'Xã An Thạnh 3'),
('31636', '945', '94', N'Xã An Thạnh Nam'),
('31639', '946', '94', N'Thị trấn Long Phú'),
('31642', '946', '94', N'Xã Song Phụng'),
('31645', '946', '94', N'Thị trấn Đại Ngãi'),
('31648', '946', '94', N'Xã Hậu Thạnh'),
('31651', '946', '94', N'Xã Long Đức'),
('31654', '946', '94', N'Xã Trường Khánh'),
('31657', '946', '94', N'Xã Phú Hữu'),
('31660', '946', '94', N'Xã Tân Hưng'),
('31663', '946', '94', N'Xã Châu Khánh'),
('31666', '946', '94', N'Xã Tân Thạnh'),
('31669', '946', '94', N'Xã Long Phú'),
('31684', '947', '94', N'Thị trấn Mỹ Xuyên'),
('31690', '947', '94', N'Xã Đại Tâm'),
('31693', '947', '94', N'Xã Tham Đôn'),
('31708', '947', '94', N'Xã Thạnh Phú'),
('31711', '947', '94', N'Xã Ngọc Đông'),
('31714', '947', '94', N'Xã Thạnh Quới'),
('31717', '947', '94', N'Xã Hòa Tú 1'),
('31720', '947', '94', N'Xã Gia Hòa 1'),
('31723', '947', '94', N'Xã Ngọc Tố'),
('31726', '947', '94', N'Xã Gia Hòa 2'),
('31729', '947', '94', N'Xã Hòa Tú II'),
('31732', '948', '94', N'Phường 1'),
('31735', '948', '94', N'Phường 2'),
('31738', '948', '94', N'Xã Vĩnh Quới'),
('31741', '948', '94', N'Xã Tân Long'),
('31744', '948', '94', N'Xã Long Bình'),
('31747', '948', '94', N'Phường 3'),
('31750', '948', '94', N'Xã Mỹ Bình'),
('31753', '948', '94', N'Xã Mỹ Quới'),
('31756', '949', '94', N'Thị trấn Phú Lộc'),
('31757', '949', '94', N'Thị trấn Hưng Lợi'),
('31759', '949', '94', N'Xã Lâm Tân'),
('31762', '949', '94', N'Xã Thạnh Tân'),
('31765', '949', '94', N'Xã Lâm Kiết'),
('31768', '949', '94', N'Xã Tuân Tức'),
('31771', '949', '94', N'Xã Vĩnh Thành'),
('31774', '949', '94', N'Xã Thạnh Trị'),
('31777', '949', '94', N'Xã Vĩnh Lợi'),
('31780', '949', '94', N'Xã Châu Hưng'),
('31783', '950', '94', N'Phường 1'),
('31786', '950', '94', N'Xã Hòa Đông'),
('31789', '950', '94', N'Phường Khánh Hòa'),
('31792', '950', '94', N'Xã Vĩnh Hiệp'),
('31795', '950', '94', N'Xã Vĩnh Hải'),
('31798', '950', '94', N'Xã Lạc Hòa'),
('31801', '950', '94', N'Phường 2'),
('31804', '950', '94', N'Phường Vĩnh Phước'),
('31807', '950', '94', N'Xã Vĩnh Tân'),
('31810', '950', '94', N'Xã Lai Hòa'),
('31672', '951', '94', N'Xã Đại Ân 2'),
('31673', '951', '94', N'Thị trấn Trần Đề'),
('31675', '951', '94', N'Xã Liêu Tú'),
('31678', '951', '94', N'Xã Lịch Hội Thượng'),
('31679', '951', '94', N'Thị trấn Lịch Hội Thượng'),
('31681', '951', '94', N'Xã Trung Bình'),
('31687', '951', '94', N'Xã Tài Văn'),
('31696', '951', '94', N'Xã Viên An'),
('31699', '951', '94', N'Xã Thạnh Thới An'),
('31702', '951', '94', N'Xã Thạnh Thới Thuận'),
('31705', '951', '94', N'Xã Viên Bình'),
('31813', '954', '95', N'Phường 2'),
('31816', '954', '95', N'Phường 3'),
('31819', '954', '95', N'Phường 5'),
('31822', '954', '95', N'Phường 7'),
('31825', '954', '95', N'Phường 1'),
('31828', '954', '95', N'Phường 8'),
('31831', '954', '95', N'Phường Nhà Mát'),
('31834', '954', '95', N'Xã Vĩnh Trạch'),
('31837', '954', '95', N'Xã Vĩnh Trạch Đông'),
('31840', '954', '95', N'Xã Hiệp Thành'),
('31843', '956', '95', N'Thị trấn Ngan Dừa'),
('31846', '956', '95', N'Xã Ninh Quới'),
('31849', '956', '95', N'Xã Ninh Quới A'),
('31852', '956', '95', N'Xã Ninh Hòa'),
('31855', '956', '95', N'Xã Lộc Ninh'),
('31858', '956', '95', N'Xã Vĩnh Lộc'),
('31861', '956', '95', N'Xã Vĩnh Lộc A'),
('31863', '956', '95', N'Xã Ninh Thạnh Lợi A'),
('31864', '956', '95', N'Xã Ninh Thạnh Lợi'),
('31867', '957', '95', N'Thị trấn Phước Long'),
('31870', '957', '95', N'Xã Vĩnh Phú Đông'),
('31873', '957', '95', N'Xã Vĩnh Phú Tây'),
('31876', '957', '95', N'Xã Phước Long'),
('31879', '957', '95', N'Xã Hưng Phú'),
('31882', '957', '95', N'Xã Vĩnh Thanh'),
('31885', '957', '95', N'Xã Phong Thạnh Tây A'),
('31888', '957', '95', N'Xã Phong Thạnh Tây B'),
('31894', '958', '95', N'Xã Vĩnh Hưng'),
('31897', '958', '95', N'Xã Vĩnh Hưng A'),
('31900', '958', '95', N'Thị trấn Châu Hưng'),
('31903', '958', '95', N'Xã Châu Hưng A'),
('31906', '958', '95', N'Xã Hưng Thành'),
('31909', '958', '95', N'Xã Hưng Hội'),
('31912', '958', '95', N'Xã Châu Thới'),
('31921', '958', '95', N'Xã Long Thạnh'),
('31942', '959', '95', N'Phường 1'),
('31945', '959', '95', N'Phường Hộ Phòng'),
('31948', '959', '95', N'Xã Phong Thạnh Đông'),
('31951', '959', '95', N'Phường Láng Tròn'),
('31954', '959', '95', N'Xã Phong Tân'),
('31957', '959', '95', N'Xã Tân Phong'),
('31960', '959', '95', N'Xã Phong Thạnh'),
('31963', '959', '95', N'Xã Phong Thạnh A'),
('31966', '959', '95', N'Xã Phong Thạnh Tây'),
('31969', '959', '95', N'Xã Tân Thạnh'),
('31972', '960', '95', N'Thị trấn Gành Hào'),
('31975', '960', '95', N'Xã Long Điền Đông'),
('31978', '960', '95', N'Xã Long Điền Đông A'),
('31981', '960', '95', N'Xã Long Điền'),
('31984', '960', '95', N'Xã Long Điền Tây'),
('31985', '960', '95', N'Xã Điền Hải'),
('31987', '960', '95', N'Xã An Trạch'),
('31988', '960', '95', N'Xã An Trạch A'),
('31990', '960', '95', N'Xã An Phúc'),
('31993', '960', '95', N'Xã Định Thành'),
('31996', '960', '95', N'Xã Định Thành A'),
('31891', '961', '95', N'Thị trấn Hòa Bình'),
('31915', '961', '95', N'Xã Minh Diệu'),
('31918', '961', '95', N'Xã Vĩnh Bình'),
('31924', '961', '95', N'Xã Vĩnh Mỹ B'),
('31927', '961', '95', N'Xã Vĩnh Hậu'),
('31930', '961', '95', N'Xã Vĩnh Hậu A'),
('31933', '961', '95', N'Xã Vĩnh Mỹ A'),
('31936', '961', '95', N'Xã Vĩnh Thịnh'),
('31999', '964', '96', N'Phường 9'),
('32002', '964', '96', N'Phường 2'),
('32005', '964', '96', N'Phường 1'),
('32008', '964', '96', N'Phường 5'),
('32014', '964', '96', N'Phường 8'),
('32017', '964', '96', N'Phường 6'),
('32020', '964', '96', N'Phường 7'),
('32022', '964', '96', N'Phường Tân Xuyên'),
('32023', '964', '96', N'Xã An Xuyên'),
('32025', '964', '96', N'Phường Tân Thành'),
('32026', '964', '96', N'Xã Tân Thành'),
('32029', '964', '96', N'Xã Tắc Vân'),
('32032', '964', '96', N'Xã Lý Văn Lâm'),
('32035', '964', '96', N'Xã Định Bình'),
('32038', '964', '96', N'Xã Hòa Thành'),
('32041', '964', '96', N'Xã Hòa Tân'),
('32044', '966', '96', N'Thị trấn U Minh'),
('32047', '966', '96', N'Xã Khánh Hòa'),
('32048', '966', '96', N'Xã Khánh Thuận'),
('32050', '966', '96', N'Xã Khánh Tiến'),
('32053', '966', '96', N'Xã Nguyễn Phích'),
('32056', '966', '96', N'Xã Khánh Lâm'),
('32059', '966', '96', N'Xã Khánh An'),
('32062', '966', '96', N'Xã Khánh Hội'),
('32065', '967', '96', N'Thị trấn Thới Bình'),
('32068', '967', '96', N'Xã Biển Bạch'),
('32069', '967', '96', N'Xã Tân Bằng'),
('32071', '967', '96', N'Xã Trí Phải'),
('32072', '967', '96', N'Xã Trí Lực'),
('32074', '967', '96', N'Xã Biển Bạch Đông'),
('32077', '967', '96', N'Xã Thới Bình'),
('32080', '967', '96', N'Xã Tân Phú'),
('32083', '967', '96', N'Xã Tân Lộc Bắc'),
('32086', '967', '96', N'Xã Tân Lộc'),
('32089', '967', '96', N'Xã Tân Lộc Đông'),
('32092', '967', '96', N'Xã Hồ Thị Kỷ'),
('32095', '968', '96', N'Thị trấn Trần Văn Thời'),
('32098', '968', '96', N'Thị trấn Sông Đốc'),
('32101', '968', '96', N'Xã Khánh Bình Tây Bắc'),
('32104', '968', '96', N'Xã Khánh Bình Tây'),
('32107', '968', '96', N'Xã Trần Hợi'),
('32108', '968', '96', N'Xã Khánh Lộc'),
('32110', '968', '96', N'Xã Khánh Bình'),
('32113', '968', '96', N'Xã Khánh Hưng'),
('32116', '968', '96', N'Xã Khánh Bình Đông'),
('32119', '968', '96', N'Xã Khánh Hải'),
('32122', '968', '96', N'Xã Lợi An'),
('32124', '968', '96', N'Xã Phong Điền'),
('32125', '968', '96', N'Xã Phong Lạc'),
('32128', '969', '96', N'Thị trấn Cái Nước'),
('32130', '969', '96', N'Xã Thạnh Phú'),
('32131', '969', '96', N'Xã Lương Thế Trân'),
('32134', '969', '96', N'Xã Phú Hưng'),
('32137', '969', '96', N'Xã Tân Hưng'),
('32140', '969', '96', N'Xã Hưng Mỹ'),
('32141', '969', '96', N'Xã Hoà Mỹ'),
('32142', '969', '96', N'Xã Đông Hưng'),
('32143', '969', '96', N'Xã Đông Thới'),
('32146', '969', '96', N'Xã Tân Hưng Đông'),
('32149', '969', '96', N'Xã Trần Thới'),
('32152', '970', '96', N'Thị trấn Đầm Dơi'),
('32155', '970', '96', N'Xã Tạ An Khương'),
('32158', '970', '96', N'Xã Tạ An Khương Đông'),
('32161', '970', '96', N'Xã Trần Phán'),
('32162', '970', '96', N'Xã Tân Trung'),
('32164', '970', '96', N'Xã Tân Đức'),
('32167', '970', '96', N'Xã Tân Thuận'),
('32170', '970', '96', N'Xã Tạ An Khương Nam'),
('32173', '970', '96', N'Xã Tân Duyệt'),
('32174', '970', '96', N'Xã Tân Dân'),
('32176', '970', '96', N'Xã Tân Tiến'),
('32179', '970', '96', N'Xã Quách Phẩm Bắc'),
('32182', '970', '96', N'Xã Quách Phẩm'),
('32185', '970', '96', N'Xã Thanh Tùng'),
('32186', '970', '96', N'Xã Ngọc Chánh'),
('32188', '970', '96', N'Xã Nguyễn Huân'),
('32191', '971', '96', N'Thị trấn Năm Căn'),
('32194', '971', '96', N'Xã Hàm Rồng'),
('32197', '971', '96', N'Xã Hiệp Tùng'),
('32200', '971', '96', N'Xã Đất Mới'),
('32201', '971', '96', N'Xã Lâm Hải'),
('32203', '971', '96', N'Xã Hàng Vịnh'),
('32206', '971', '96', N'Xã Tam Giang'),
('32209', '971', '96', N'Xã Tam Giang Đông'),
('32212', '972', '96', N'Thị trấn Cái Đôi Vàm'),
('32214', '972', '96', N'Xã Phú Thuận'),
('32215', '972', '96', N'Xã Phú Mỹ'),
('32218', '972', '96', N'Xã Phú Tân'),
('32221', '972', '96', N'Xã Tân Hải'),
('32224', '972', '96', N'Xã Việt Thắng'),
('32227', '972', '96', N'Xã Tân Hưng Tây'),
('32228', '972', '96', N'Xã Rạch Chèo'),
('32230', '972', '96', N'Xã Nguyễn Việt Khái'),
('32233', '973', '96', N'Xã Tam Giang Tây'),
('32236', '973', '96', N'Xã Tân Ân Tây'),
('32239', '973', '96', N'Xã Viên An Đông'),
('32242', '973', '96', N'Xã Viên An'),
('32244', '973', '96', N'Thị trấn Rạch Gốc'),
('32245', '973', '96', N'Xã Tân Ân'),
('32248', '973', '96', N'Xã Đất Mũi')
) AS src ([Code], [DistrictCode], [ProvinceCode], [Name])
INNER JOIN [dbo].[VnDistrict] d ON d.[Code] = src.[DistrictCode]
INNER JOIN [dbo].[VnProvince] p ON p.[Id] = d.[ProvinceId] AND p.[Code] = src.[ProvinceCode]
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[VnWard] w WHERE w.[Code] = src.[Code])
  AND NOT EXISTS (SELECT 1 FROM [dbo].[VnWard] w WHERE w.[DistrictId] = d.[Id] AND w.[Name] = src.[Name]);
GO

-- Thêm mới: Nạp danh mục địa giới hành chính 2 cấp có hiệu lực từ 01/07/2025.
-- Căn cứ: Nghị quyết 202/2025/QH15 về sắp xếp đơn vị hành chính cấp tỉnh và các nghị quyết sắp xếp cấp xã của Ủy ban Thường vụ Quốc hội.
-- Nguồn dữ liệu: https://provinces.open-api.vn/api/v2/?depth=2 (truy cập ngày 31/12/2026).
-- SHA-256 dữ liệu nguồn: 55f56e3eca86d785c36e28590ec80348ff82ad641501aae0e7f1f8ca87cb9b2e.
-- Đã đối chiếu số lượng: 34 Tỉnh/Thành phố; 3.321 đơn vị cấp xã = 687 Phường + 2.621 Xã + 13 Đặc khu.
-- Giữ tên và loại đơn vị theo nguồn tại thời điểm lấy dữ liệu, gồm các thay đổi sau năm 2025.
-- Chỉ chèn bản ghi còn thiếu theo mã; không cập nhật hoặc xóa dữ liệu hiện hữu.
-- Thêm mới: Chèn Tỉnh/Thành phố mới còn thiếu.
INSERT INTO [dbo].[VnProvince2025] ([Code], [Name], [AdministrativeType])
SELECT src.[Code], src.[Name], src.[AdministrativeType]
FROM (VALUES
('01', N'Thành phố Hà Nội', N'Thành phố Trung ương'),
('04', N'Tỉnh Cao Bằng', N'Tỉnh'),
('08', N'Tỉnh Tuyên Quang', N'Tỉnh'),
('11', N'Tỉnh Điện Biên', N'Tỉnh'),
('12', N'Tỉnh Lai Châu', N'Tỉnh'),
('14', N'Tỉnh Sơn La', N'Tỉnh'),
('15', N'Tỉnh Lào Cai', N'Tỉnh'),
('19', N'Tỉnh Thái Nguyên', N'Tỉnh'),
('20', N'Tỉnh Lạng Sơn', N'Tỉnh'),
('22', N'Thành phố Quảng Ninh', N'Thành phố Trung ương'),
('24', N'Thành phố Bắc Ninh', N'Thành phố Trung ương'),
('25', N'Tỉnh Phú Thọ', N'Tỉnh'),
('31', N'Thành phố Hải Phòng', N'Thành phố Trung ương'),
('33', N'Tỉnh Hưng Yên', N'Tỉnh'),
('37', N'Tỉnh Ninh Bình', N'Tỉnh'),
('38', N'Tỉnh Thanh Hóa', N'Tỉnh'),
('40', N'Tỉnh Nghệ An', N'Tỉnh'),
('42', N'Tỉnh Hà Tĩnh', N'Tỉnh'),
('44', N'Tỉnh Quảng Trị', N'Tỉnh'),
('46', N'Thành phố Huế', N'Thành phố Trung ương'),
('48', N'Thành phố Đà Nẵng', N'Thành phố Trung ương'),
('51', N'Tỉnh Quảng Ngãi', N'Tỉnh'),
('52', N'Tỉnh Gia Lai', N'Tỉnh'),
('56', N'Tỉnh Khánh Hòa', N'Tỉnh'),
('66', N'Tỉnh Đắk Lắk', N'Tỉnh'),
('68', N'Tỉnh Lâm Đồng', N'Tỉnh'),
('75', N'Thành phố Đồng Nai', N'Thành phố Trung ương'),
('79', N'Thành phố Hồ Chí Minh', N'Thành phố Trung ương'),
('80', N'Tỉnh Tây Ninh', N'Tỉnh'),
('82', N'Tỉnh Đồng Tháp', N'Tỉnh'),
('86', N'Tỉnh Vĩnh Long', N'Tỉnh'),
('91', N'Tỉnh An Giang', N'Tỉnh'),
('92', N'Thành phố Cần Thơ', N'Thành phố Trung ương'),
('96', N'Tỉnh Cà Mau', N'Tỉnh')
) AS src ([Code], [Name], [AdministrativeType])
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[VnProvince2025] p WHERE p.[Code] = src.[Code]);
GO

-- Thêm mới: Chèn Phường/Xã/Đặc khu mới vào đúng Tỉnh/Thành phố theo mã hành chính.
INSERT INTO [dbo].[VnWard2025] ([ProvinceId], [Code], [Name])
SELECT p.[Id], src.[Code], src.[Name]
FROM (VALUES
('00004', '01', N'Phường Ba Đình'),
('00008', '01', N'Phường Ngọc Hà'),
('00025', '01', N'Phường Giảng Võ'),
('00070', '01', N'Phường Hoàn Kiếm'),
('00082', '01', N'Phường Cửa Nam'),
('00091', '01', N'Phường Phú Thượng'),
('00097', '01', N'Phường Hồng Hà'),
('00103', '01', N'Phường Tây Hồ'),
('00118', '01', N'Phường Bồ Đề'),
('00127', '01', N'Phường Việt Hưng'),
('00136', '01', N'Phường Phúc Lợi'),
('00145', '01', N'Phường Long Biên'),
('00160', '01', N'Phường Nghĩa Đô'),
('00166', '01', N'Phường Cầu Giấy'),
('00175', '01', N'Phường Yên Hòa'),
('00190', '01', N'Phường Ô Chợ Dừa'),
('00199', '01', N'Phường Láng'),
('00226', '01', N'Phường Văn Miếu - Quốc Tử Giám'),
('00229', '01', N'Phường Kim Liên'),
('00235', '01', N'Phường Đống Đa'),
('00256', '01', N'Phường Hai Bà Trưng'),
('00283', '01', N'Phường Vĩnh Tuy'),
('00292', '01', N'Phường Bạch Mai'),
('00301', '01', N'Phường Vĩnh Hưng'),
('00316', '01', N'Phường Định Công'),
('00322', '01', N'Phường Tương Mai'),
('00328', '01', N'Phường Lĩnh Nam'),
('00331', '01', N'Phường Hoàng Mai'),
('00337', '01', N'Phường Hoàng Liệt'),
('00340', '01', N'Phường Yên Sở'),
('00352', '01', N'Phường Phương Liệt'),
('00364', '01', N'Phường Khương Đình'),
('00367', '01', N'Phường Thanh Xuân'),
('00376', '01', N'Xã Sóc Sơn'),
('00382', '01', N'Xã Kim Anh'),
('00385', '01', N'Xã Trung Giã'),
('00430', '01', N'Xã Đa Phúc'),
('00433', '01', N'Xã Nội Bài'),
('00454', '01', N'Xã Đông Anh'),
('00466', '01', N'Xã Phúc Thịnh'),
('00475', '01', N'Xã Thư Lâm'),
('00493', '01', N'Xã Thiên Lộc'),
('00508', '01', N'Xã Vĩnh Thanh'),
('00541', '01', N'Xã Phù Đổng'),
('00562', '01', N'Xã Thuận An'),
('00565', '01', N'Xã Gia Lâm'),
('00577', '01', N'Xã Bát Tràng'),
('00592', '01', N'Phường Từ Liêm'),
('00598', '01', N'Phường Thượng Cát'),
('00602', '01', N'Phường Đông Ngạc'),
('00611', '01', N'Phường Xuân Đỉnh'),
('00613', '01', N'Phường Tây Tựu'),
('00619', '01', N'Phường Phú Diễn'),
('00622', '01', N'Phường Xuân Phương'),
('00634', '01', N'Phường Tây Mỗ'),
('00637', '01', N'Phường Đại Mỗ'),
('00640', '01', N'Xã Thanh Trì'),
('00643', '01', N'Phường Thanh Liệt'),
('00664', '01', N'Xã Đại Thanh'),
('00679', '01', N'Xã Ngọc Hồi'),
('00685', '01', N'Xã Nam Phù'),
('04930', '01', N'Xã Yên Xuân'),
('08974', '01', N'Xã Quang Minh'),
('08980', '01', N'Xã Yên Lãng'),
('08995', '01', N'Xã Tiến Thắng'),
('09022', '01', N'Xã Mê Linh'),
('09552', '01', N'Phường Kiến Hưng'),
('09556', '01', N'Phường Hà Đông'),
('09562', '01', N'Phường Yên Nghĩa'),
('09568', '01', N'Phường Phú Lương'),
('09574', '01', N'Phường Sơn Tây'),
('09604', '01', N'Phường Tùng Thiện'),
('09616', '01', N'Xã Đoài Phương'),
('09619', '01', N'Xã Quảng Oai'),
('09634', '01', N'Xã Cổ Đô'),
('09661', '01', N'Xã Minh Châu'),
('09664', '01', N'Xã Vật Lại'),
('09676', '01', N'Xã Bất Bạt'),
('09694', '01', N'Xã Suối Hai'),
('09700', '01', N'Xã Ba Vì'),
('09706', '01', N'Xã Yên Bài'),
('09715', '01', N'Xã Phúc Thọ'),
('09739', '01', N'Xã Phúc Lộc'),
('09772', '01', N'Xã Hát Môn'),
('09784', '01', N'Xã Đan Phượng'),
('09787', '01', N'Xã Liên Minh'),
('09817', '01', N'Xã Ô Diên'),
('09832', '01', N'Xã Hoài Đức'),
('09856', '01', N'Xã Dương Hòa'),
('09871', '01', N'Xã Sơn Đồng'),
('09877', '01', N'Xã An Khánh'),
('09886', '01', N'Phường Dương Nội'),
('09895', '01', N'Xã Quốc Oai'),
('09910', '01', N'Xã Kiều Phú'),
('09931', '01', N'Xã Hưng Đạo'),
('09952', '01', N'Xã Phú Cát'),
('09955', '01', N'Xã Thạch Thất'),
('09982', '01', N'Xã Hạ Bằng'),
('09988', '01', N'Xã Hòa Lạc'),
('10003', '01', N'Xã Tây Phương'),
('10015', '01', N'Phường Chương Mỹ'),
('10030', '01', N'Xã Phú Nghĩa'),
('10045', '01', N'Xã Xuân Mai'),
('10072', '01', N'Xã Quảng Bị'),
('10081', '01', N'Xã Trần Phú'),
('10096', '01', N'Xã Hòa Phú'),
('10114', '01', N'Xã Thanh Oai'),
('10126', '01', N'Xã Bình Minh'),
('10144', '01', N'Xã Tam Hưng'),
('10180', '01', N'Xã Dân Hòa'),
('10183', '01', N'Xã Thường Tín'),
('10210', '01', N'Xã Hồng Vân'),
('10231', '01', N'Xã Thượng Phúc'),
('10237', '01', N'Xã Chương Dương'),
('10273', '01', N'Xã Phú Xuyên'),
('10279', '01', N'Xã Phượng Dực'),
('10330', '01', N'Xã Chuyên Mỹ'),
('10342', '01', N'Xã Đại Xuyên'),
('10354', '01', N'Xã Vân Đình'),
('10369', '01', N'Xã Ứng Thiên'),
('10402', '01', N'Xã Ứng Hòa'),
('10417', '01', N'Xã Hòa Xá'),
('10441', '01', N'Xã Mỹ Đức'),
('10459', '01', N'Xã Phúc Sơn'),
('10465', '01', N'Xã Hồng Sơn'),
('10489', '01', N'Xã Hương Sơn'),
('01273', '04', N'Phường Thục Phán'),
('01279', '04', N'Phường Nùng Trí Cao'),
('01288', '04', N'Phường Tân Giang'),
('01290', '04', N'Xã Bảo Lâm'),
('01294', '04', N'Xã Lý Bôn'),
('01297', '04', N'Xã Nam Quang'),
('01304', '04', N'Xã Quảng Lâm'),
('01318', '04', N'Xã Yên Thổ'),
('01321', '04', N'Xã Bảo Lạc'),
('01324', '04', N'Xã Cốc Pàng'),
('01327', '04', N'Xã Cô Ba'),
('01336', '04', N'Xã Khánh Xuân'),
('01339', '04', N'Xã Xuân Trường'),
('01351', '04', N'Xã Hưng Đạo'),
('01354', '04', N'Xã Huy Giáp'),
('01360', '04', N'Xã Sơn Lộ'),
('01363', '04', N'Xã Thông Nông'),
('01366', '04', N'Xã Cần Yên'),
('01387', '04', N'Xã Thanh Long'),
('01392', '04', N'Xã Trường Hà'),
('01393', '04', N'Xã Lũng Nặm'),
('01414', '04', N'Xã Tổng Cọt'),
('01438', '04', N'Xã Hà Quảng'),
('01447', '04', N'Xã Trà Lĩnh'),
('01456', '04', N'Xã Quang Hán'),
('01465', '04', N'Xã Quang Trung'),
('01477', '04', N'Xã Trùng Khánh'),
('01489', '04', N'Xã Đình Phong'),
('01501', '04', N'Xã Đàm Thủy'),
('01525', '04', N'Xã Đoài Dương'),
('01537', '04', N'Xã Lý Quốc'),
('01552', '04', N'Xã Quang Long'),
('01558', '04', N'Xã Hạ Lang'),
('01561', '04', N'Xã Vinh Quý'),
('01576', '04', N'Xã Quảng Uyên'),
('01594', '04', N'Xã Độc Lập'),
('01618', '04', N'Xã Hạnh Phúc'),
('01636', '04', N'Xã Bế Văn Đàn'),
('01648', '04', N'Xã Phục Hòa'),
('01654', '04', N'Xã Hòa An'),
('01660', '04', N'Xã Nam Tuấn'),
('01699', '04', N'Xã Nguyễn Huệ'),
('01708', '04', N'Xã Bạch Đằng'),
('01726', '04', N'Xã Nguyên Bình'),
('01729', '04', N'Xã Tĩnh Túc'),
('01738', '04', N'Xã Ca Thành'),
('01747', '04', N'Xã Minh Tâm'),
('01768', '04', N'Xã Phan Thanh'),
('01774', '04', N'Xã Tam Kim'),
('01777', '04', N'Xã Thành Công'),
('01786', '04', N'Xã Đông Khê'),
('01789', '04', N'Xã Canh Tân'),
('01792', '04', N'Xã Kim Đồng'),
('01795', '04', N'Xã Minh Khai'),
('01807', '04', N'Xã Thạch An'),
('01822', '04', N'Xã Đức Long'),
('00691', '08', N'Phường Hà Giang 2'),
('00694', '08', N'Phường Hà Giang 1'),
('00700', '08', N'Xã Ngọc Đường'),
('00706', '08', N'Xã Phú Linh'),
('00715', '08', N'Xã Lũng Cú'),
('00721', '08', N'Xã Đồng Văn'),
('00733', '08', N'Xã Sà Phìn'),
('00745', '08', N'Xã Phố Bảng'),
('00763', '08', N'Xã Lũng Phìn'),
('00769', '08', N'Xã Mèo Vạc'),
('00778', '08', N'Xã Sơn Vĩ'),
('00787', '08', N'Xã Sủng Máng'),
('00802', '08', N'Xã Khâu Vai'),
('00808', '08', N'Xã Tát Ngà'),
('00817', '08', N'Xã Niêm Sơn'),
('00820', '08', N'Xã Yên Minh'),
('00829', '08', N'Xã Thắng Mố'),
('00832', '08', N'Xã Bạch Đích'),
('00847', '08', N'Xã Mậu Duệ'),
('00859', '08', N'Xã Ngọc Long'),
('00865', '08', N'Xã Đường Thượng'),
('00871', '08', N'Xã Du Già'),
('00874', '08', N'Xã Quản Bạ'),
('00883', '08', N'Xã Cán Tỷ'),
('00889', '08', N'Xã Nghĩa Thuận'),
('00892', '08', N'Xã Tùng Vài'),
('00901', '08', N'Xã Lùng Tám'),
('00913', '08', N'Xã Vị Xuyên'),
('00919', '08', N'Xã Minh Tân'),
('00922', '08', N'Xã Thuận Hoà'),
('00925', '08', N'Xã Tùng Bá'),
('00928', '08', N'Xã Thanh Thủy'),
('00937', '08', N'Xã Lao Chải'),
('00952', '08', N'Xã Cao Bồ'),
('00958', '08', N'Xã Thượng Sơn'),
('00967', '08', N'Xã Việt Lâm'),
('00970', '08', N'Xã Linh Hồ'),
('00976', '08', N'Xã Bạch Ngọc'),
('00982', '08', N'Xã Minh Sơn'),
('00985', '08', N'Xã Giáp Trung'),
('00991', '08', N'Xã Bắc Mê'),
('00994', '08', N'Xã Minh Ngọc'),
('01006', '08', N'Xã Yên Cường'),
('01012', '08', N'Xã Đường Hồng'),
('01021', '08', N'Xã Hoàng Su Phì'),
('01024', '08', N'Xã Bản Máy'),
('01033', '08', N'Xã Thàng Tín'),
('01051', '08', N'Xã Tân Tiến'),
('01057', '08', N'Xã Pờ Ly Ngài'),
('01075', '08', N'Xã Nậm Dịch'),
('01084', '08', N'Xã Hồ Thầu'),
('01090', '08', N'Xã Thông Nguyên'),
('01096', '08', N'Xã Pà Vầy Sủ'),
('01108', '08', N'Xã Xín Mần'),
('01117', '08', N'Xã Trung Thịnh'),
('01141', '08', N'Xã Nấm Dẩn'),
('01144', '08', N'Xã Quảng Nguyên'),
('01147', '08', N'Xã Khuôn Lùng'),
('01153', '08', N'Xã Bắc Quang'),
('01156', '08', N'Xã Vĩnh Tuy'),
('01165', '08', N'Xã Đồng Tâm'),
('01171', '08', N'Xã Tân Quang'),
('01180', '08', N'Xã Bằng Hành'),
('01192', '08', N'Xã Liên Hiệp'),
('01201', '08', N'Xã Hùng An'),
('01216', '08', N'Xã Đồng Yên'),
('01225', '08', N'Xã Tiên Nguyên'),
('01234', '08', N'Xã Yên Thành'),
('01237', '08', N'Xã Quang Bình'),
('01243', '08', N'Xã Tân Trịnh'),
('01246', '08', N'Xã Bằng Lang'),
('01255', '08', N'Xã Xuân Giang'),
('01261', '08', N'Xã Tiên Yên'),
('02212', '08', N'Phường Nông Tiến'),
('02215', '08', N'Phường Minh Xuân'),
('02221', '08', N'Xã Nà Hang'),
('02239', '08', N'Xã Thượng Nông'),
('02245', '08', N'Xã Côn Lôn'),
('02248', '08', N'Xã Yên Hoa'),
('02260', '08', N'Xã Hồng Thái'),
('02266', '08', N'Xã Lâm Bình'),
('02269', '08', N'Xã Thượng Lâm'),
('02287', '08', N'Xã Chiêm Hoá'),
('02296', '08', N'Xã Bình An'),
('02302', '08', N'Xã Minh Quang'),
('02305', '08', N'Xã Trung Hà'),
('02308', '08', N'Xã Tân Mỹ'),
('02317', '08', N'Xã Yên Lập'),
('02320', '08', N'Xã Tân An'),
('02332', '08', N'Xã Kiên Đài'),
('02350', '08', N'Xã Kim Bình'),
('02353', '08', N'Xã Hoà An'),
('02359', '08', N'Xã Tri Phú'),
('02365', '08', N'Xã Yên Nguyên'),
('02374', '08', N'Xã Hàm Yên'),
('02380', '08', N'Xã Bạch Xa'),
('02392', '08', N'Xã Phù Lưu'),
('02398', '08', N'Xã Yên Phú'),
('02404', '08', N'Xã Bình Xa'),
('02407', '08', N'Xã Thái Sơn'),
('02419', '08', N'Xã Thái Hoà'),
('02425', '08', N'Xã Hùng Đức'),
('02434', '08', N'Xã Lực Hành'),
('02437', '08', N'Xã Kiến Thiết'),
('02449', '08', N'Xã Xuân Vân'),
('02455', '08', N'Xã Hùng Lợi'),
('02458', '08', N'Xã Trung Sơn'),
('02470', '08', N'Xã Tân Long'),
('02473', '08', N'Xã Yên Sơn'),
('02494', '08', N'Xã Thái Bình'),
('02509', '08', N'Phường Mỹ Lâm'),
('02512', '08', N'Phường An Tường'),
('02524', '08', N'Phường Bình Thuận'),
('02530', '08', N'Xã Nhữ Khê'),
('02536', '08', N'Xã Sơn Dương'),
('02545', '08', N'Xã Tân Trào'),
('02548', '08', N'Xã Bình Ca'),
('02554', '08', N'Xã Minh Thanh'),
('02572', '08', N'Xã Đông Thọ'),
('02578', '08', N'Xã Tân Thanh'),
('02608', '08', N'Xã Hồng Sơn'),
('02611', '08', N'Xã Phú Lương'),
('02620', '08', N'Xã Sơn Thuỷ'),
('02623', '08', N'Xã Trường Sinh'),
('03127', '11', N'Phường Điện Biên Phủ'),
('03151', '11', N'Phường Mường Lay'),
('03158', '11', N'Xã Sín Thầu'),
('03160', '11', N'Xã Mường Nhé'),
('03162', '11', N'Xã Nậm Kè'),
('03163', '11', N'Xã Mường Toong'),
('03164', '11', N'Xã Quảng Lâm'),
('03166', '11', N'Xã Mường Chà'),
('03169', '11', N'Xã Nà Hỳ'),
('03172', '11', N'Xã Na Sang'),
('03175', '11', N'Xã Chà Tở'),
('03176', '11', N'Xã Nà Bủng'),
('03181', '11', N'Xã Mường Tùng'),
('03193', '11', N'Xã Pa Ham'),
('03194', '11', N'Xã Nậm Nèn'),
('03199', '11', N'Xã Si Pa Phìn'),
('03202', '11', N'Xã Mường Pồn'),
('03203', '11', N'Xã Na Son'),
('03208', '11', N'Xã Xa Dung'),
('03214', '11', N'Xã Mường Luân'),
('03217', '11', N'Xã Tủa Chùa'),
('03220', '11', N'Xã Tủa Thàng'),
('03226', '11', N'Xã Sín Chải'),
('03241', '11', N'Xã Sính Phình'),
('03244', '11', N'Xã Sáng Nhè'),
('03253', '11', N'Xã Tuần Giáo'),
('03256', '11', N'Xã Mường Ảng'),
('03260', '11', N'Xã Pú Nhung'),
('03268', '11', N'Xã Mường Mùn'),
('03283', '11', N'Xã Chiềng Sinh'),
('03295', '11', N'Xã Quài Tở'),
('03301', '11', N'Xã Búng Lao'),
('03313', '11', N'Xã Mường Lạn'),
('03316', '11', N'Xã Nà Tấu'),
('03325', '11', N'Xã Mường Phăng'),
('03328', '11', N'Xã Thanh Nưa'),
('03334', '11', N'Phường Mường Thanh'),
('03349', '11', N'Xã Thanh Yên'),
('03352', '11', N'Xã Thanh An'),
('03356', '11', N'Xã Sam Mứn'),
('03358', '11', N'Xã Núa Ngam'),
('03368', '11', N'Xã Mường Nhà'),
('03370', '11', N'Xã Pu Nhi'),
('03382', '11', N'Xã Phình Giàng'),
('03385', '11', N'Xã Tìa Dình'),
('03388', '12', N'Phường Đoàn Kết'),
('03390', '12', N'Xã Bình Lư'),
('03394', '12', N'Xã Sin Suối Hồ'),
('03405', '12', N'Xã Tả Lèng'),
('03408', '12', N'Phường Tân Phong'),
('03424', '12', N'Xã Bản Bo'),
('03430', '12', N'Xã Khun Há'),
('03433', '12', N'Xã Bum Tở'),
('03434', '12', N'Xã Nậm Hàng'),
('03439', '12', N'Xã Thu Lũm'),
('03442', '12', N'Xã Pa Ủ'),
('03445', '12', N'Xã Mường Tè'),
('03451', '12', N'Xã Mù Cả'),
('03460', '12', N'Xã Hua Bum'),
('03463', '12', N'Xã Tà Tổng'),
('03466', '12', N'Xã Bum Nưa'),
('03472', '12', N'Xã Mường Mô'),
('03478', '12', N'Xã Sìn Hồ'),
('03487', '12', N'Xã Lê Lợi'),
('03503', '12', N'Xã Pa Tần'),
('03508', '12', N'Xã Hồng Thu'),
('03517', '12', N'Xã Nậm Tăm'),
('03529', '12', N'Xã Tủa Sín Chải'),
('03532', '12', N'Xã Pu Sam Cáp'),
('03538', '12', N'Xã Nậm Mạ'),
('03544', '12', N'Xã Nậm Cuổi'),
('03549', '12', N'Xã Phong Thổ'),
('03562', '12', N'Xã Sì Lở Lầu'),
('03571', '12', N'Xã Dào San'),
('03583', '12', N'Xã Khổng Lào'),
('03595', '12', N'Xã Than Uyên'),
('03598', '12', N'Xã Tân Uyên'),
('03601', '12', N'Xã Mường Khoa'),
('03613', '12', N'Xã Nậm Sỏ'),
('03616', '12', N'Xã Pắc Ta'),
('03618', '12', N'Xã Mường Than'),
('03637', '12', N'Xã Mường Kim'),
('03640', '12', N'Xã Khoen On'),
('03646', '14', N'Phường Tô Hiệu'),
('03664', '14', N'Phường Chiềng An'),
('03670', '14', N'Phường Chiềng Cơi'),
('03679', '14', N'Phường Chiềng Sinh'),
('03688', '14', N'Xã Mường Chiên'),
('03694', '14', N'Xã Mường Giôn'),
('03703', '14', N'Xã Quỳnh Nhai'),
('03712', '14', N'Xã Mường Sại'),
('03721', '14', N'Xã Thuận Châu'),
('03724', '14', N'Xã Bình Thuận'),
('03727', '14', N'Xã Mường É'),
('03754', '14', N'Xã Chiềng La'),
('03757', '14', N'Xã Mường Khiêng'),
('03760', '14', N'Xã Mường Bám'),
('03763', '14', N'Xã Long Hẹ'),
('03781', '14', N'Xã Co Mạ'),
('03784', '14', N'Xã Nậm Lầu'),
('03799', '14', N'Xã Muổi Nọi'),
('03808', '14', N'Xã Mường La'),
('03814', '14', N'Xã Chiềng Lao'),
('03820', '14', N'Xã Ngọc Chiến'),
('03847', '14', N'Xã Mường Bú'),
('03850', '14', N'Xã Chiềng Hoa'),
('03856', '14', N'Xã Bắc Yên'),
('03862', '14', N'Xã Xím Vàng'),
('03868', '14', N'Xã Tà Xùa'),
('03871', '14', N'Xã Pắc Ngà'),
('03880', '14', N'Xã Tạ Khoa'),
('03892', '14', N'Xã Chiềng Sại'),
('03901', '14', N'Xã Suối Tọ'),
('03907', '14', N'Xã Mường Cơi'),
('03910', '14', N'Xã Phù Yên'),
('03922', '14', N'Xã Gia Phù'),
('03943', '14', N'Xã Mường Bang'),
('03958', '14', N'Xã Tường Hạ'),
('03961', '14', N'Xã Kim Bon'),
('03970', '14', N'Xã Tân Phong'),
('03979', '14', N'Phường Mộc Sơn'),
('03980', '14', N'Phường Mộc Châu'),
('03982', '14', N'Phường Thảo Nguyên'),
('03985', '14', N'Xã Chiềng Sơn'),
('03997', '14', N'Xã Tân Yên'),
('04000', '14', N'Xã Đoàn Kết'),
('04006', '14', N'Xã Song Khủa'),
('04018', '14', N'Xã Tô Múa'),
('04033', '14', N'Phường Vân Sơn'),
('04045', '14', N'Xã Lóng Sập'),
('04048', '14', N'Xã Vân Hồ'),
('04057', '14', N'Xã Xuân Nha'),
('04075', '14', N'Xã Yên Châu'),
('04078', '14', N'Xã Chiềng Hặc'),
('04087', '14', N'Xã Yên Sơn'),
('04096', '14', N'Xã Lóng Phiêng'),
('04099', '14', N'Xã Phiêng Khoài'),
('04105', '14', N'Xã Mai Sơn'),
('04108', '14', N'Xã Chiềng Sung'),
('04117', '14', N'Xã Mường Chanh'),
('04123', '14', N'Xã Chiềng Mung'),
('04132', '14', N'Xã Chiềng Mai'),
('04136', '14', N'Xã Tà Hộc'),
('04144', '14', N'Xã Phiêng Cằm'),
('04159', '14', N'Xã Phiêng Pằn'),
('04168', '14', N'Xã Sông Mã'),
('04171', '14', N'Xã Bó Sinh'),
('04183', '14', N'Xã Mường Lầm'),
('04186', '14', N'Xã Nậm Ty'),
('04195', '14', N'Xã Chiềng Sơ'),
('04204', '14', N'Xã Chiềng Khoong'),
('04210', '14', N'Xã Huổi Một'),
('04219', '14', N'Xã Mường Hung'),
('04222', '14', N'Xã Chiềng Khương'),
('04228', '14', N'Xã Púng Bánh'),
('04231', '14', N'Xã Sốp Cộp'),
('04240', '14', N'Xã Mường Lèo'),
('04246', '14', N'Xã Mường Lạn'),
('02647', '15', N'Phường Lào Cai'),
('02671', '15', N'Phường Cam Đường'),
('02680', '15', N'Xã Hợp Thành'),
('02683', '15', N'Xã Bát Xát'),
('02686', '15', N'Xã A Mú Sung'),
('02695', '15', N'Xã Trịnh Tường'),
('02701', '15', N'Xã Y Tý'),
('02707', '15', N'Xã Dền Sáng'),
('02725', '15', N'Xã Bản Xèo'),
('02728', '15', N'Xã Mường Hum'),
('02746', '15', N'Xã Cốc San'),
('02752', '15', N'Xã Pha Long'),
('02761', '15', N'Xã Mường Khương'),
('02782', '15', N'Xã Cao Sơn'),
('02788', '15', N'Xã Bản Lầu'),
('02809', '15', N'Xã Si Ma Cai'),
('02824', '15', N'Xã Sín Chéng'),
('02839', '15', N'Xã Bắc Hà'),
('02842', '15', N'Xã Tả Củ Tỷ'),
('02848', '15', N'Xã Lùng Phình'),
('02869', '15', N'Xã Bản Liền'),
('02890', '15', N'Xã Bảo Nhai'),
('02896', '15', N'Xã Cốc Lầu'),
('02902', '15', N'Xã Phong Hải'),
('02905', '15', N'Xã Bảo Thắng'),
('02908', '15', N'Xã Tằng Loỏng'),
('02923', '15', N'Xã Gia Phú'),
('02926', '15', N'Xã Xuân Quang'),
('02947', '15', N'Xã Bảo Yên'),
('02953', '15', N'Xã Nghĩa Đô'),
('02962', '15', N'Xã Xuân Hòa'),
('02968', '15', N'Xã Thượng Hà'),
('02989', '15', N'Xã Bảo Hà'),
('02998', '15', N'Xã Phúc Khánh'),
('03004', '15', N'Xã Ngũ Chỉ Sơn'),
('03006', '15', N'Phường Sa Pa')
) AS src ([Code], [ProvinceCode], [Name])
INNER JOIN [dbo].[VnProvince2025] p ON p.[Code] = src.[ProvinceCode]
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[VnWard2025] w WHERE w.[Code] = src.[Code]);
GO

-- Thêm mới: Chèn Phường/Xã/Đặc khu mới vào đúng Tỉnh/Thành phố theo mã hành chính.
INSERT INTO [dbo].[VnWard2025] ([ProvinceId], [Code], [Name])
SELECT p.[Id], src.[Code], src.[Name]
FROM (VALUES
('03013', '15', N'Xã Tả Phìn'),
('03037', '15', N'Xã Tả Van'),
('03043', '15', N'Xã Mường Bo'),
('03046', '15', N'Xã Bản Hồ'),
('03061', '15', N'Xã Võ Lao'),
('03076', '15', N'Xã Nậm Chày'),
('03082', '15', N'Xã Văn Bàn'),
('03085', '15', N'Xã Nậm Xé'),
('03091', '15', N'Xã Chiềng Ken'),
('03103', '15', N'Xã Khánh Yên'),
('03106', '15', N'Xã Dương Quỳ'),
('03121', '15', N'Xã Minh Lương'),
('04252', '15', N'Phường Yên Bái'),
('04273', '15', N'Phường Nam Cường'),
('04279', '15', N'Phường Văn Phú'),
('04288', '15', N'Phường Nghĩa Lộ'),
('04303', '15', N'Xã Lục Yên'),
('04309', '15', N'Xã Lâm Thượng'),
('04336', '15', N'Xã Tân Lĩnh'),
('04342', '15', N'Xã Khánh Hòa'),
('04345', '15', N'Xã Mường Lai'),
('04363', '15', N'Xã Phúc Lợi'),
('04375', '15', N'Xã Mậu A'),
('04381', '15', N'Xã Lâm Giang'),
('04387', '15', N'Xã Châu Quế'),
('04399', '15', N'Xã Đông Cuông'),
('04402', '15', N'Xã Phong Dụ Hạ'),
('04423', '15', N'Xã Phong Dụ Thượng'),
('04429', '15', N'Xã Tân Hợp'),
('04441', '15', N'Xã Xuân Ái'),
('04450', '15', N'Xã Mỏ Vàng'),
('04456', '15', N'Xã Mù Cang Chải'),
('04462', '15', N'Xã Nậm Có'),
('04465', '15', N'Xã Khao Mang'),
('04474', '15', N'Xã Lao Chải'),
('04489', '15', N'Xã Chế Tạo'),
('04492', '15', N'Xã Púng Luông'),
('04498', '15', N'Xã Trấn Yên'),
('04531', '15', N'Xã Quy Mông'),
('04537', '15', N'Xã Lương Thịnh'),
('04543', '15', N'Phường Âu Lâu'),
('04564', '15', N'Xã Việt Hồng'),
('04576', '15', N'Xã Hưng Khánh'),
('04585', '15', N'Xã Hạnh Phúc'),
('04603', '15', N'Xã Tà Xi Láng'),
('04606', '15', N'Xã Trạm Tấu'),
('04609', '15', N'Xã Phình Hồ'),
('04630', '15', N'Xã Tú Lệ'),
('04636', '15', N'Xã Gia Hội'),
('04651', '15', N'Xã Sơn Lương'),
('04660', '15', N'Xã Liên Sơn'),
('04663', '15', N'Phường Trung Tâm'),
('04672', '15', N'Xã Văn Chấn'),
('04681', '15', N'Phường Cầu Thia'),
('04693', '15', N'Xã Cát Thịnh'),
('04699', '15', N'Xã Chấn Thịnh'),
('04705', '15', N'Xã Thượng Bằng La'),
('04711', '15', N'Xã Nghĩa Tâm'),
('04714', '15', N'Xã Yên Bình'),
('04717', '15', N'Xã Thác Bà'),
('04726', '15', N'Xã Cảm Nhân'),
('04744', '15', N'Xã Yên Thành'),
('04750', '15', N'Xã Bảo Ái'),
('01840', '19', N'Phường Đức Xuân'),
('01843', '19', N'Phường Bắc Kạn'),
('01849', '19', N'Xã Phong Quang'),
('01864', '19', N'Xã Bằng Thành'),
('01879', '19', N'Xã Cao Minh'),
('01882', '19', N'Xã Nghiên Loan'),
('01894', '19', N'Xã Phúc Lộc'),
('01906', '19', N'Xã Ba Bể'),
('01912', '19', N'Xã Chợ Rã'),
('01921', '19', N'Xã Thượng Minh'),
('01933', '19', N'Xã Đồng Phúc'),
('01936', '19', N'Xã Nà Phặc'),
('01942', '19', N'Xã Bằng Vân'),
('01954', '19', N'Xã Ngân Sơn'),
('01957', '19', N'Xã Thượng Quan'),
('01960', '19', N'Xã Hiệp Lực'),
('01969', '19', N'Xã Phủ Thông'),
('01981', '19', N'Xã Vĩnh Thông'),
('02008', '19', N'Xã Cẩm Giàng'),
('02014', '19', N'Xã Bạch Thông'),
('02020', '19', N'Xã Chợ Đồn'),
('02026', '19', N'Xã Nam Cường'),
('02038', '19', N'Xã Quảng Bạch'),
('02044', '19', N'Xã Yên Thịnh'),
('02071', '19', N'Xã Nghĩa Tá'),
('02083', '19', N'Xã Yên Phong'),
('02086', '19', N'Xã Chợ Mới'),
('02101', '19', N'Xã Thanh Mai'),
('02104', '19', N'Xã Tân Kỳ'),
('02107', '19', N'Xã Thanh Thịnh'),
('02116', '19', N'Xã Yên Bình'),
('02143', '19', N'Xã Văn Lang'),
('02152', '19', N'Xã Cường Lợi'),
('02155', '19', N'Xã Na Rì'),
('02176', '19', N'Xã Trần Phú'),
('02185', '19', N'Xã Côn Minh'),
('02191', '19', N'Xã Xuân Dương'),
('05443', '19', N'Phường Phan Đình Phùng'),
('05455', '19', N'Phường Quyết Thắng'),
('05467', '19', N'Phường Gia Sàng'),
('05482', '19', N'Phường Quan Triều'),
('05488', '19', N'Xã Đại Phúc'),
('05500', '19', N'Phường Tích Lương'),
('05503', '19', N'Xã Tân Cương'),
('05518', '19', N'Phường Sông Công'),
('05528', '19', N'Phường Bách Quang'),
('05533', '19', N'Phường Bá Xuyên'),
('05542', '19', N'Xã Lam Vỹ'),
('05551', '19', N'Xã Kim Phượng'),
('05563', '19', N'Xã Phượng Tiến'),
('05569', '19', N'Xã Định Hóa'),
('05581', '19', N'Xã Trung Hội'),
('05587', '19', N'Xã Bình Yên'),
('05602', '19', N'Xã Phú Đình'),
('05605', '19', N'Xã Bình Thành'),
('05611', '19', N'Xã Phú Lương'),
('05620', '19', N'Xã Yên Trạch'),
('05632', '19', N'Xã Hợp Thành'),
('05641', '19', N'Xã Vô Tranh'),
('05662', '19', N'Xã Trại Cau'),
('05665', '19', N'Xã Văn Lăng'),
('05674', '19', N'Xã Quang Sơn'),
('05680', '19', N'Xã Văn Hán'),
('05692', '19', N'Xã Đồng Hỷ'),
('05707', '19', N'Xã Nam Hòa'),
('05710', '19', N'Phường Linh Sơn'),
('05716', '19', N'Xã Võ Nhai'),
('05719', '19', N'Xã Sảng Mộc'),
('05722', '19', N'Xã Nghinh Tường'),
('05725', '19', N'Xã Thần Sa'),
('05740', '19', N'Xã La Hiên'),
('05746', '19', N'Xã Tràng Xá'),
('05755', '19', N'Xã Dân Tiến'),
('05773', '19', N'Xã Phú Xuyên'),
('05776', '19', N'Xã Đức Lương'),
('05788', '19', N'Xã Phú Lạc'),
('05800', '19', N'Xã Phú Thịnh'),
('05809', '19', N'Xã An Khánh'),
('05818', '19', N'Xã La Bằng'),
('05830', '19', N'Xã Đại Từ'),
('05845', '19', N'Xã Vạn Phú'),
('05851', '19', N'Xã Quân Chu'),
('05857', '19', N'Phường Phúc Thuận'),
('05860', '19', N'Phường Phổ Yên'),
('05881', '19', N'Xã Thành Công'),
('05890', '19', N'Phường Vạn Xuân'),
('05899', '19', N'Phường Trung Thành'),
('05908', '19', N'Xã Phú Bình'),
('05917', '19', N'Xã Tân Khánh'),
('05923', '19', N'Xã Tân Thành'),
('05941', '19', N'Xã Điềm Thụy'),
('05953', '19', N'Xã Kha Sơn'),
('05977', '20', N'Phường Đông Kinh'),
('05983', '20', N'Phường Lương Văn Tri'),
('05986', '20', N'Phường Tam Thanh'),
('06001', '20', N'Xã Đoàn Kết'),
('06004', '20', N'Xã Quốc Khánh'),
('06019', '20', N'Xã Tân Tiến'),
('06037', '20', N'Xã Kháng Chiến'),
('06040', '20', N'Xã Thất Khê'),
('06046', '20', N'Xã Tràng Định'),
('06058', '20', N'Xã Quốc Việt'),
('06073', '20', N'Xã Hoa Thám'),
('06076', '20', N'Xã Quý Hòa'),
('06079', '20', N'Xã Hồng Phong'),
('06085', '20', N'Xã Thiện Hòa'),
('06091', '20', N'Xã Thiện Thuật'),
('06103', '20', N'Xã Thiện Long'),
('06112', '20', N'Xã Bình Gia'),
('06115', '20', N'Xã Tân Văn'),
('06124', '20', N'Xã Na Sầm'),
('06148', '20', N'Xã Thụy Hùng'),
('06151', '20', N'Xã Hội Hoan'),
('06154', '20', N'Xã Văn Lãng'),
('06172', '20', N'Xã Hoàng Văn Thụ'),
('06184', '20', N'Xã Đồng Đăng'),
('06187', '20', N'Phường Kỳ Lừa'),
('06196', '20', N'Xã Ba Sơn'),
('06211', '20', N'Xã Cao Lộc'),
('06220', '20', N'Xã Công Sơn'),
('06253', '20', N'Xã Văn Quan'),
('06280', '20', N'Xã Điềm He'),
('06286', '20', N'Xã Khánh Khê'),
('06298', '20', N'Xã Yên Phúc'),
('06313', '20', N'Xã Tri Lễ'),
('06316', '20', N'Xã Tân Đoàn'),
('06325', '20', N'xã Bắc Sơn'),
('06337', '20', N'Xã Tân Tri'),
('06349', '20', N'Xã Hưng Vũ'),
('06364', '20', N'Xã Vũ Lễ'),
('06367', '20', N'Xã Vũ Lăng'),
('06376', '20', N'Xã Nhất Hòa'),
('06385', '20', N'Xã Hữu Lũng'),
('06391', '20', N'Xã Yên Bình'),
('06400', '20', N'Xã Hữu Liên'),
('06415', '20', N'Xã Vân Nham'),
('06427', '20', N'Xã Cai Kinh'),
('06436', '20', N'Xã Thiện Tân'),
('06445', '20', N'Xã Tân Thành'),
('06457', '20', N'Xã Tuấn Sơn'),
('06463', '20', N'Xã Chi Lăng'),
('06475', '20', N'Xã Bằng Mạc'),
('06481', '20', N'Xã Chiến Thắng'),
('06496', '20', N'Xã Nhân Lý'),
('06505', '20', N'Xã Vạn Linh'),
('06517', '20', N'Xã Quan Sơn'),
('06526', '20', N'Xã Na Dương'),
('06529', '20', N'Xã Lộc Bình'),
('06541', '20', N'Xã Mẫu Sơn'),
('06565', '20', N'Xã Khuất Xá'),
('06577', '20', N'Xã Thống Nhất'),
('06601', '20', N'Xã Lợi Bác'),
('06607', '20', N'Xã Xuân Dương'),
('06613', '20', N'Xã Đình Lập'),
('06616', '20', N'Xã Thái Bình'),
('06625', '20', N'Xã Kiên Mộc'),
('06637', '20', N'Xã Châu Sơn'),
('06652', '22', N'Phường Hà Tu'),
('06658', '22', N'Phường Cao Xanh'),
('06661', '22', N'Phường Việt Hưng'),
('06673', '22', N'Phường Bãi Cháy'),
('06676', '22', N'Phường Hà Lầm'),
('06685', '22', N'Phường Hồng Gai'),
('06688', '22', N'Phường Hạ Long'),
('06706', '22', N'Phường Tuần Châu'),
('06709', '22', N'Phường Móng Cái 2'),
('06712', '22', N'Phường Móng Cái 1'),
('06724', '22', N'Xã Hải Sơn'),
('06733', '22', N'Xã Hải Ninh'),
('06736', '22', N'Phường Móng Cái 3'),
('06757', '22', N'Xã Vĩnh Thực'),
('06760', '22', N'Phường Mông Dương'),
('06778', '22', N'Phường Quang Hanh'),
('06781', '22', N'Phường Cửa Ông'),
('06793', '22', N'Phường Cẩm Phả'),
('06799', '22', N'Xã Hải Hòa'),
('06811', '22', N'Phường Uông Bí'),
('06820', '22', N'Phường Vàng Danh'),
('06832', '22', N'Phường Yên Tử'),
('06838', '22', N'Xã Bình Liêu'),
('06841', '22', N'Xã Hoành Mô'),
('06856', '22', N'Xã Lục Hồn'),
('06862', '22', N'Xã Tiên Yên'),
('06874', '22', N'Xã Điền Xá'),
('06877', '22', N'Xã Đông Ngũ'),
('06886', '22', N'Xã Hải Lạng'),
('06895', '22', N'Xã Đầm Hà'),
('06913', '22', N'Xã Quảng Tân'),
('06922', '22', N'Xã Quảng Hà'),
('06931', '22', N'Xã Quảng Đức'),
('06946', '22', N'Xã Đường Hoa'),
('06967', '22', N'Xã Cái Chiên'),
('06970', '22', N'Xã Ba Chẽ'),
('06979', '22', N'Xã Kỳ Thượng'),
('06985', '22', N'Xã Lương Minh'),
('06994', '22', N'Đặc khu Vân Đồn'),
('07030', '22', N'Phường Hoành Bồ'),
('07054', '22', N'Xã Quảng La'),
('07060', '22', N'Xã Thống Nhất'),
('07069', '22', N'Phường Mạo Khê'),
('07081', '22', N'Phường Bình Khê'),
('07090', '22', N'Phường An Sinh'),
('07093', '22', N'Phường Đông Triều'),
('07114', '22', N'Phường Hoàng Quế'),
('07132', '22', N'Phường Quảng Yên'),
('07135', '22', N'Phường Đông Mai'),
('07147', '22', N'Phường Hiệp Hòa'),
('07168', '22', N'Phường Hà An'),
('07180', '22', N'Phường Liên Hòa'),
('07183', '22', N'Phường Phong Cốc'),
('07192', '22', N'Đặc khu Cô Tô'),
('07210', '24', N'Phường Bắc Giang'),
('07228', '24', N'Phường Đa Mai'),
('07246', '24', N'Xã Xuân Lương'),
('07264', '24', N'Xã Tam Tiến'),
('07282', '24', N'Xã Đồng Kỳ'),
('07288', '24', N'Xã Yên Thế'),
('07294', '24', N'Xã Bố Hạ'),
('07306', '24', N'Xã Nhã Nam'),
('07330', '24', N'Xã Phúc Hòa'),
('07333', '24', N'Xã Quang Trung'),
('07339', '24', N'Xã Tân Yên'),
('07351', '24', N'Xã Ngọc Thiện'),
('07375', '24', N'Xã Lạng Giang'),
('07381', '24', N'Xã Tiên Lục'),
('07399', '24', N'Xã Kép'),
('07420', '24', N'Xã Mỹ Thái'),
('07432', '24', N'Xã Tân Dĩnh'),
('07444', '24', N'Xã Lục Nam'),
('07450', '24', N'Xã Đông Phú'),
('07462', '24', N'Xã Bảo Đài'),
('07486', '24', N'Xã Nghĩa Phương'),
('07489', '24', N'Xã Trường Sơn'),
('07492', '24', N'Xã Lục Sơn'),
('07498', '24', N'Xã Bắc Lũng'),
('07519', '24', N'Xã Cẩm Lý'),
('07525', '24', N'Phường Chũ'),
('07531', '24', N'Xã Tân Sơn'),
('07534', '24', N'Xã Sa Lý'),
('07537', '24', N'Xã Biên Sơn'),
('07543', '24', N'Xã Sơn Hải'),
('07552', '24', N'Xã Kiên Lao'),
('07573', '24', N'Xã Biển Động'),
('07582', '24', N'Xã Lục Ngạn'),
('07594', '24', N'Xã Đèo Gia'),
('07603', '24', N'Xã Nam Dương'),
('07612', '24', N'Phường Phượng Sơn'),
('07615', '24', N'Xã Sơn Động'),
('07616', '24', N'Xã Tây Yên Tử'),
('07621', '24', N'Xã Vân Sơn'),
('07627', '24', N'Xã Đại Sơn'),
('07642', '24', N'Xã Yên Định'),
('07654', '24', N'Xã An Lạc'),
('07663', '24', N'Xã Tuấn Đạo'),
('07672', '24', N'Xã Dương Hưu'),
('07681', '24', N'Phường Yên Dũng'),
('07682', '24', N'Phường Tân An'),
('07696', '24', N'Phường Tiền Phong'),
('07699', '24', N'Phường Tân Tiến'),
('07735', '24', N'Xã Đồng Việt'),
('07738', '24', N'Phường Cảnh Thụy'),
('07774', '24', N'Phường Tự Lạn'),
('07777', '24', N'Phường Việt Yên'),
('07795', '24', N'Phường Nếnh'),
('07798', '24', N'Phường Vân Hà'),
('07822', '24', N'Xã Hoàng Vân'),
('07840', '24', N'Xã Hiệp Hoà'),
('07864', '24', N'Xã Hợp Thịnh'),
('07870', '24', N'Xã Xuân Cẩm'),
('09169', '24', N'Phường Vũ Ninh'),
('09187', '24', N'Phường Kinh Bắc'),
('09190', '24', N'Phường Võ Cường'),
('09193', '24', N'Xã Yên Phong'),
('09202', '24', N'Xã Tam Giang'),
('09205', '24', N'Xã Yên Trung'),
('09208', '24', N'Xã Tam Đa'),
('09238', '24', N'Xã Văn Môn'),
('09247', '24', N'Phường Quế Võ'),
('09253', '24', N'Phường Nhân Hòa'),
('09265', '24', N'Phường Phương Liễu'),
('09286', '24', N'Phường Nam Sơn'),
('09292', '24', N'Xã Phù Lãng'),
('09295', '24', N'Phường Bồng Lai'),
('09301', '24', N'Phường Đào Viên'),
('09313', '24', N'Xã Chi Lăng'),
('09319', '24', N'Xã Tiên Du'),
('09325', '24', N'Phường Hạp Lĩnh'),
('09334', '24', N'Xã Liên Bão'),
('09340', '24', N'Xã Đại Đồng'),
('09343', '24', N'Xã Tân Chi'),
('09349', '24', N'Xã Phật Tích'),
('09367', '24', N'Phường Từ Sơn'),
('09370', '24', N'Phường Tam Sơn'),
('09379', '24', N'Phường Phù Khê'),
('09385', '24', N'Phường Đồng Nguyên'),
('09400', '24', N'Phường Thuận Thành'),
('09409', '24', N'Phường Mão Điền'),
('09427', '24', N'Phường Trí Quả'),
('09430', '24', N'Phường Trạm Lộ'),
('09433', '24', N'Phường Song Liễu'),
('09445', '24', N'Phường Ninh Xá'),
('09454', '24', N'Xã Gia Bình'),
('09466', '24', N'Xã Cao Đức'),
('09469', '24', N'Xã Đại Lai'),
('09475', '24', N'Xã Nhân Thắng'),
('09487', '24', N'Xã Đông Cứu'),
('09496', '24', N'Xã Lương Tài'),
('09499', '24', N'Xã Trung Kênh'),
('09523', '24', N'Xã Trung Chính'),
('09529', '24', N'Xã Lâm Thao'),
('04792', '25', N'Phường Tân Hòa'),
('04795', '25', N'Phường Hòa Bình'),
('04828', '25', N'Phường Thống Nhất'),
('04831', '25', N'Xã Đà Bắc'),
('04846', '25', N'Xã Đức Nhàn'),
('04849', '25', N'Xã Tân Pheo'),
('04873', '25', N'Xã Quy Đức'),
('04876', '25', N'Xã Cao Sơn'),
('04891', '25', N'Xã Tiền Phong'),
('04894', '25', N'Phường Kỳ Sơn'),
('04897', '25', N'Xã Thịnh Minh'),
('04924', '25', N'Xã Lương Sơn'),
('04960', '25', N'Xã Liên Sơn'),
('04978', '25', N'Xã Kim Bôi'),
('04990', '25', N'Xã Nật Sơn'),
('05014', '25', N'Xã Mường Động'),
('05047', '25', N'Xã Cao Dương'),
('05068', '25', N'Xã Hợp Kim'),
('05086', '25', N'Xã Dũng Tiến'),
('05089', '25', N'Xã Cao Phong'),
('05092', '25', N'Xã Thung Nai'),
('05116', '25', N'Xã Mường Thàng'),
('05128', '25', N'Xã Tân Lạc'),
('05134', '25', N'Xã Mường Hoa'),
('05152', '25', N'Xã Vân Sơn'),
('05158', '25', N'Xã Mường Bi'),
('05191', '25', N'Xã Toàn Thắng'),
('05200', '25', N'Xã Mai Châu'),
('05206', '25', N'Xã Tân Mai'),
('05212', '25', N'Xã Pà Cò'),
('05245', '25', N'Xã Bao La'),
('05251', '25', N'Xã Mai Hạ'),
('05266', '25', N'Xã Lạc Sơn'),
('05287', '25', N'Xã Mường Vang'),
('05290', '25', N'Xã Nhân Nghĩa'),
('05293', '25', N'Xã Thượng Cốc'),
('05305', '25', N'Xã Yên Phú'),
('05323', '25', N'Xã Quyết Thắng'),
('05329', '25', N'Xã Ngọc Sơn'),
('05347', '25', N'Xã Đại Đồng'),
('05353', '25', N'Xã Yên Thủy'),
('05362', '25', N'Xã Lạc Lương'),
('05386', '25', N'Xã Yên Trị'),
('05392', '25', N'Xã Lạc Thủy'),
('05395', '25', N'Xã An Nghĩa'),
('05425', '25', N'Xã An Bình'),
('07894', '25', N'Phường Nông Trang'),
('07900', '25', N'Phường Việt Trì'),
('07909', '25', N'Phường Thanh Miếu'),
('07918', '25', N'Phường Vân Phú'),
('07942', '25', N'Phường Phú Thọ'),
('07948', '25', N'Phường Âu Cơ'),
('07954', '25', N'Phường Phong Châu'),
('07969', '25', N'Xã Đoan Hùng'),
('07996', '25', N'Xã Bằng Luân'),
('07999', '25', N'Xã Chí Đám'),
('08023', '25', N'Xã Tây Cốc'),
('08038', '25', N'Xã Chân Mộng'),
('08053', '25', N'Xã Hạ Hòa'),
('08071', '25', N'Xã Đan Thượng'),
('08110', '25', N'Xã Hiền Lương'),
('08113', '25', N'Xã Yên Kỳ'),
('08134', '25', N'Xã Văn Lang'),
('08143', '25', N'Xã Vĩnh Chân'),
('08152', '25', N'Xã Thanh Ba'),
('08173', '25', N'Xã Quảng Yên'),
('08203', '25', N'Xã Hoàng Cương'),
('08209', '25', N'Xã Đông Thành'),
('08218', '25', N'Xã Chí Tiên'),
('08227', '25', N'Xã Liên Minh'),
('08230', '25', N'Xã Phù Ninh'),
('08236', '25', N'Xã Phú Mỹ'),
('08245', '25', N'Xã Trạm Thản'),
('08254', '25', N'Xã Dân Chủ'),
('08275', '25', N'Xã Bình Phú'),
('08290', '25', N'Xã Yên Lập'),
('08296', '25', N'Xã Sơn Lương'),
('08305', '25', N'Xã Xuân Viên'),
('08311', '25', N'Xã Trung Sơn'),
('08323', '25', N'Xã Thượng Long'),
('08338', '25', N'Xã Minh Hòa'),
('08341', '25', N'Xã Cẩm Khê'),
('08344', '25', N'Xã Tiên Lương'),
('08377', '25', N'Xã Vân Bán'),
('08398', '25', N'Xã Phú Khê'),
('08416', '25', N'Xã Hùng Việt'),
('08431', '25', N'Xã Đồng Lương'),
('08434', '25', N'Xã Tam Nông'),
('08443', '25', N'Xã Hiền Quan'),
('08467', '25', N'Xã Vạn Xuân'),
('08479', '25', N'Xã Thọ Văn'),
('08494', '25', N'Xã Lâm Thao'),
('08500', '25', N'Xã Xuân Lũng'),
('08515', '25', N'Xã Hy Cương'),
('08521', '25', N'Xã Phùng Nguyên'),
('08527', '25', N'Xã Bản Nguyên'),
('08542', '25', N'Xã Thanh Sơn'),
('08545', '25', N'Xã Thu Cúc'),
('08560', '25', N'Xã Lai Đồng'),
('08566', '25', N'Xã Tân Sơn'),
('08584', '25', N'Xã Võ Miếu'),
('08590', '25', N'Xã Xuân Đài'),
('08593', '25', N'Xã Minh Đài'),
('08611', '25', N'Xã Văn Miếu'),
('08614', '25', N'Xã Cự Đồng'),
('08620', '25', N'Xã Long Cốc'),
('08632', '25', N'Xã Hương Cần'),
('08635', '25', N'Xã Khả Cửu'),
('08656', '25', N'Xã Yên Sơn'),
('08662', '25', N'Xã Đào Xá'),
('08674', '25', N'Xã Thanh Thủy'),
('08686', '25', N'Xã Tu Vũ'),
('08707', '25', N'Phường Vĩnh Yên'),
('08716', '25', N'Phường Vĩnh Phúc'),
('08740', '25', N'Phường Phúc Yên'),
('08746', '25', N'Phường Xuân Hòa'),
('08761', '25', N'Xã Lập Thạch'),
('08770', '25', N'Xã Hợp Lý'),
('08773', '25', N'Xã Yên Lãng'),
('08782', '25', N'Xã Hải Lựu'),
('08788', '25', N'Xã Thái Hòa'),
('08812', '25', N'Xã Liên Hòa'),
('08824', '25', N'Xã Tam Sơn'),
('08842', '25', N'Xã Tiên Lữ'),
('08848', '25', N'Xã Sông Lô'),
('08866', '25', N'Xã Sơn Đông'),
('08869', '25', N'Xã Tam Dương')
) AS src ([Code], [ProvinceCode], [Name])
INNER JOIN [dbo].[VnProvince2025] p ON p.[Code] = src.[ProvinceCode]
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[VnWard2025] w WHERE w.[Code] = src.[Code]);
GO

-- Thêm mới: Chèn Phường/Xã/Đặc khu mới vào đúng Tỉnh/Thành phố theo mã hành chính.
INSERT INTO [dbo].[VnWard2025] ([ProvinceId], [Code], [Name])
SELECT p.[Id], src.[Code], src.[Name]
FROM (VALUES
('08872', '25', N'Xã Tam Dương Bắc'),
('08896', '25', N'Xã Hoàng An'),
('08905', '25', N'Xã Hội Thịnh'),
('08911', '25', N'Xã Tam Đảo'),
('08914', '25', N'Xã Đạo Trù'),
('08923', '25', N'Xã Đại Đình'),
('08935', '25', N'Xã Bình Nguyên'),
('08944', '25', N'Xã Bình Tuyền'),
('08950', '25', N'Xã Bình Xuyên'),
('08971', '25', N'Xã Xuân Lãng'),
('09025', '25', N'Xã Yên Lạc'),
('09040', '25', N'Xã Tề Lỗ'),
('09043', '25', N'Xã Tam Hồng'),
('09052', '25', N'Xã Nguyệt Đức'),
('09064', '25', N'Xã Liên Châu'),
('09076', '25', N'Xã Vĩnh Tường'),
('09079', '25', N'Xã Vĩnh An'),
('09100', '25', N'Xã Vĩnh Hưng'),
('09106', '25', N'Xã Vĩnh Thành'),
('09112', '25', N'Xã Thổ Tang'),
('09154', '25', N'Xã Vĩnh Phú'),
('10507', '31', N'Phường Thành Đông'),
('10525', '31', N'Phường Hải Dương'),
('10532', '31', N'Phường Lê Thanh Nghị'),
('10537', '31', N'Phường Tân Hưng'),
('10543', '31', N'Phường Việt Hòa'),
('10546', '31', N'Phường Chí Linh'),
('10549', '31', N'Phường Chu Văn An'),
('10552', '31', N'Phường Nguyễn Trãi'),
('10570', '31', N'Phường Trần Hưng Đạo'),
('10573', '31', N'Phường Trần Nhân Tông'),
('10603', '31', N'Phường Lê Đại Hành'),
('10606', '31', N'Xã Nam Sách'),
('10615', '31', N'Xã Hợp Tiến'),
('10633', '31', N'Xã Trần Phú'),
('10642', '31', N'Xã Thái Tân'),
('10645', '31', N'Xã An Phú'),
('10660', '31', N'Phường Ái Quốc'),
('10675', '31', N'Phường Kinh Môn'),
('10678', '31', N'Phường Bắc An Phụ'),
('10705', '31', N'Xã Nam An Phụ'),
('10714', '31', N'Phường Nhị Chiểu'),
('10726', '31', N'Phường Phạm Sư Mạnh'),
('10729', '31', N'Phường Trần Liễu'),
('10744', '31', N'Phường Nguyễn Đại Năng'),
('10750', '31', N'Xã Phú Thái'),
('10756', '31', N'Xã Lai Khê'),
('10792', '31', N'Xã An Thành'),
('10804', '31', N'Xã Kim Thành'),
('10813', '31', N'Xã Thanh Hà'),
('10816', '31', N'Xã Hà Bắc'),
('10837', '31', N'Phường Nam Đồng'),
('10843', '31', N'Xã Hà Nam'),
('10846', '31', N'Xã Hà Tây'),
('10882', '31', N'Xã Hà Đông'),
('10888', '31', N'Xã Cẩm Giang'),
('10891', '31', N'Phường Tứ Minh'),
('10903', '31', N'Xã Cẩm Giàng'),
('10909', '31', N'Xã Tuệ Tĩnh'),
('10930', '31', N'Xã Mao Điền'),
('10945', '31', N'Xã Kẻ Sặt'),
('10966', '31', N'Xã Bình Giang'),
('10972', '31', N'Xã Đường An'),
('10993', '31', N'Xã Thượng Hồng'),
('10999', '31', N'Xã Gia Lộc'),
('11002', '31', N'Phường Thạch Khôi'),
('11020', '31', N'Xã Yết Kiêu'),
('11050', '31', N'Xã Gia Phúc'),
('11065', '31', N'Xã Trường Tân'),
('11074', '31', N'Xã Tứ Kỳ'),
('11086', '31', N'Xã Đại Sơn'),
('11113', '31', N'Xã Tân Kỳ'),
('11131', '31', N'Xã Chí Minh'),
('11140', '31', N'Xã Lạc Phượng'),
('11146', '31', N'Xã Nguyên Giáp'),
('11164', '31', N'Xã Vĩnh Lại'),
('11167', '31', N'Xã Tân An'),
('11203', '31', N'Xã Ninh Giang'),
('11218', '31', N'Xã Hồng Châu'),
('11224', '31', N'Xã Khúc Thừa Dụ'),
('11239', '31', N'Xã Thanh Miện'),
('11242', '31', N'Xã Nguyễn Lương Bằng'),
('11254', '31', N'Xã Bắc Thanh Miện'),
('11257', '31', N'Xã Hải Hưng'),
('11284', '31', N'Xã Nam Thanh Miện'),
('11311', '31', N'Phường Hồng Bàng'),
('11329', '31', N'Phường Ngô Quyền'),
('11359', '31', N'Phường Gia Viên'),
('11383', '31', N'Phường Lê Chân'),
('11407', '31', N'Phường An Biên'),
('11411', '31', N'Phường Đông Hải'),
('11413', '31', N'Phường Hải An'),
('11443', '31', N'Phường Kiến An'),
('11446', '31', N'Phường Phù Liễn'),
('11455', '31', N'Phường Đồ Sơn'),
('11473', '31', N'Phường Bạch Đằng'),
('11488', '31', N'Phường Lưu Kiếm'),
('11503', '31', N'Xã Việt Khê'),
('11506', '31', N'Phường Lê Ích Mộc'),
('11533', '31', N'Phường Hòa Bình'),
('11542', '31', N'Phường Nam Triệu'),
('11557', '31', N'Phường Thiên Hương'),
('11560', '31', N'Phường Thủy Nguyên'),
('11581', '31', N'Phường An Dương'),
('11593', '31', N'Phường An Phong'),
('11602', '31', N'Phường Hồng An'),
('11617', '31', N'Phường An Hải'),
('11629', '31', N'Xã An Lão'),
('11635', '31', N'Xã An Trường'),
('11647', '31', N'Xã An Quang'),
('11668', '31', N'Xã An Khánh'),
('11674', '31', N'Xã An Hưng'),
('11680', '31', N'Xã Kiến Thụy'),
('11689', '31', N'Phường Hưng Đạo'),
('11692', '31', N'Phường Dương Kinh'),
('11713', '31', N'Xã Nghi Dương'),
('11725', '31', N'Xã Kiến Minh'),
('11728', '31', N'Xã Kiến Hưng'),
('11737', '31', N'Phường Nam Đồ Sơn'),
('11749', '31', N'Xã Kiến Hải'),
('11755', '31', N'Xã Tiên Lãng'),
('11761', '31', N'Xã Quyết Thắng'),
('11779', '31', N'Xã Tân Minh'),
('11791', '31', N'Xã Tiên Minh'),
('11806', '31', N'Xã Chấn Hưng'),
('11809', '31', N'Xã Hùng Thắng'),
('11824', '31', N'Xã Vĩnh Bảo'),
('11836', '31', N'Xã Vĩnh Thịnh'),
('11842', '31', N'Xã Vĩnh Thuận'),
('11848', '31', N'Xã Vĩnh Hòa'),
('11875', '31', N'Xã Vĩnh Hải'),
('11887', '31', N'Xã Vĩnh Am'),
('11911', '31', N'Xã Nguyễn Bỉnh Khiêm'),
('11914', '31', N'Đặc khu Cát Hải'),
('11948', '31', N'Đặc khu Bạch Long Vĩ'),
('11953', '33', N'Phường Phố Hiến'),
('11977', '33', N'Xã Tân Hưng'),
('11980', '33', N'Phường Hồng Châu'),
('11983', '33', N'Phường Sơn Nam'),
('11992', '33', N'Xã Lạc Đạo'),
('11995', '33', N'Xã Đại Đồng'),
('12004', '33', N'Xã Như Quỳnh'),
('12019', '33', N'Xã Văn Giang'),
('12025', '33', N'Xã Phụng Công'),
('12031', '33', N'Xã Nghĩa Trụ'),
('12049', '33', N'Xã Mễ Sở'),
('12064', '33', N'Xã Nguyễn Văn Linh'),
('12070', '33', N'Xã Hoàn Long'),
('12073', '33', N'Xã Yên Mỹ'),
('12091', '33', N'Xã Việt Yên'),
('12103', '33', N'Phường Mỹ Hào'),
('12127', '33', N'Phường Thượng Hồng'),
('12133', '33', N'Phường Đường Hào'),
('12142', '33', N'Xã Ân Thi'),
('12148', '33', N'Xã Phạm Ngũ Lão'),
('12166', '33', N'Xã Xuân Trúc'),
('12184', '33', N'Xã Nguyễn Trãi'),
('12196', '33', N'Xã Hồng Quang'),
('12205', '33', N'Xã Khoái Châu'),
('12223', '33', N'Xã Triệu Việt Vương'),
('12238', '33', N'Xã Việt Tiến'),
('12247', '33', N'Xã Châu Ninh'),
('12271', '33', N'Xã Chí Minh'),
('12280', '33', N'Xã Lương Bằng'),
('12286', '33', N'Xã Nghĩa Dân'),
('12313', '33', N'Xã Đức Hợp'),
('12322', '33', N'Xã Hiệp Cường'),
('12337', '33', N'Xã Hoàng Hoa Thám'),
('12361', '33', N'Xã Tiên Hoa'),
('12364', '33', N'Xã Tiên Lữ'),
('12391', '33', N'Xã Quang Hưng'),
('12406', '33', N'Xã Đoàn Đào'),
('12424', '33', N'Xã Tiên Tiến'),
('12427', '33', N'Xã Tống Trân'),
('12452', '33', N'Phường Trần Hưng Đạo'),
('12454', '33', N'Phường Trần Lãm'),
('12466', '33', N'Phường Vũ Phúc'),
('12472', '33', N'Xã Quỳnh Phụ'),
('12499', '33', N'Xã A Sào'),
('12511', '33', N'Xã Minh Thọ'),
('12517', '33', N'Xã Ngọc Lâm'),
('12523', '33', N'Xã Phụ Dực'),
('12526', '33', N'Xã Đồng Bằng'),
('12532', '33', N'Xã Nguyễn Du'),
('12577', '33', N'Xã Quỳnh An'),
('12583', '33', N'Xã Tân Tiến'),
('12586', '33', N'Xã Hưng Hà'),
('12595', '33', N'Xã Ngự Thiên'),
('12613', '33', N'Xã Long Hưng'),
('12619', '33', N'Xã Diên Hà'),
('12631', '33', N'Xã Thần Khê'),
('12634', '33', N'Xã Tiên La'),
('12676', '33', N'Xã Lê Quý Đôn'),
('12685', '33', N'Xã Hồng Minh'),
('12688', '33', N'Xã Đông Hưng'),
('12694', '33', N'Xã Bắc Đông Hưng'),
('12700', '33', N'Xã Bắc Tiên Hưng'),
('12736', '33', N'Xã Đông Tiên Hưng'),
('12745', '33', N'Xã Bắc Đông Quan'),
('12754', '33', N'Xã Tiên Hưng'),
('12763', '33', N'Xã Nam Tiên Hưng'),
('12775', '33', N'Xã Nam Đông Hưng'),
('12793', '33', N'Xã Đông Quan'),
('12817', '33', N'Phường Trà Lý'),
('12826', '33', N'Xã Thái Thụy'),
('12850', '33', N'Xã Tây Thụy Anh'),
('12859', '33', N'Xã Bắc Thụy Anh'),
('12862', '33', N'Xã Đông Thụy Anh'),
('12865', '33', N'Xã Thụy Anh'),
('12904', '33', N'Xã Nam Thụy Anh'),
('12916', '33', N'Xã Bắc Thái Ninh'),
('12919', '33', N'Xã Tây Thái Ninh'),
('12922', '33', N'Xã Thái Ninh'),
('12943', '33', N'Xã Đông Thái Ninh'),
('12961', '33', N'Xã Nam Thái Ninh'),
('12970', '33', N'Xã Tiền Hải'),
('12988', '33', N'Xã Đông Tiền Hải'),
('13003', '33', N'Xã Đồng Châu'),
('13021', '33', N'Xã Ái Quốc'),
('13039', '33', N'Xã Tây Tiền Hải'),
('13057', '33', N'Xã Nam Cường'),
('13063', '33', N'Xã Nam Tiền Hải'),
('13066', '33', N'Xã Hưng Phú'),
('13075', '33', N'Xã Kiến Xương'),
('13093', '33', N'Xã Trà Giang'),
('13096', '33', N'Xã Bình Nguyên'),
('13120', '33', N'Xã Lê Lợi'),
('13132', '33', N'Xã Quang Lịch'),
('13141', '33', N'Xã Vũ Quý'),
('13159', '33', N'Xã Hồng Vũ'),
('13183', '33', N'Xã Bình Thanh'),
('13186', '33', N'Xã Bình Định'),
('13192', '33', N'Xã Vũ Thư'),
('13219', '33', N'Xã Vạn Xuân'),
('13222', '33', N'Xã Thư Trì'),
('13225', '33', N'Phường Thái Bình'),
('13246', '33', N'Xã Tân Thuận'),
('13264', '33', N'Xã Thư Vũ'),
('13279', '33', N'Xã Vũ Tiên'),
('13285', '37', N'Phường Phủ Lý'),
('13291', '37', N'Phường Phù Vân'),
('13318', '37', N'Phường Châu Sơn'),
('13324', '37', N'Phường Duy Tiên'),
('13330', '37', N'Phường Duy Tân'),
('13336', '37', N'Phường Duy Hà'),
('13348', '37', N'Phường Đồng Văn'),
('13363', '37', N'Phường Tiên Sơn'),
('13366', '37', N'Phường Hà Nam'),
('13384', '37', N'Phường Kim Bảng'),
('13393', '37', N'Phường Lê Hồ'),
('13396', '37', N'Phường Nguyễn Uý'),
('13402', '37', N'Phường Kim Thanh'),
('13420', '37', N'Phường Tam Chúc'),
('13435', '37', N'Phường Lý Thường Kiệt'),
('13444', '37', N'Phường Liêm Tuyền'),
('13456', '37', N'Xã Liêm Hà'),
('13474', '37', N'Xã Tân Thanh'),
('13483', '37', N'Xã Thanh Bình'),
('13489', '37', N'Xã Thanh Lâm'),
('13495', '37', N'Xã Thanh Liêm'),
('13501', '37', N'Xã Bình Mỹ'),
('13504', '37', N'Xã Bình Lục'),
('13531', '37', N'Xã Bình Giang'),
('13540', '37', N'Xã Bình An'),
('13558', '37', N'Xã Bình Sơn'),
('13573', '37', N'Xã Lý Nhân'),
('13579', '37', N'Xã Bắc Lý'),
('13591', '37', N'Xã Nam Xang'),
('13594', '37', N'Xã Trần Thương'),
('13597', '37', N'Xã Vĩnh Trụ'),
('13609', '37', N'Xã Nhân Hà'),
('13627', '37', N'Xã Nam Lý'),
('13669', '37', N'Phường Nam Định'),
('13684', '37', N'Phường Thiên Trường'),
('13693', '37', N'Phường Đông A'),
('13699', '37', N'Phường Thành Nam'),
('13708', '37', N'Phường Mỹ Lộc'),
('13741', '37', N'Xã Vụ Bản'),
('13750', '37', N'Xã Minh Tân'),
('13753', '37', N'Xã Hiển Khánh'),
('13777', '37', N'Phường Trường Thi'),
('13786', '37', N'Xã Liên Minh'),
('13795', '37', N'Xã Ý Yên'),
('13807', '37', N'Xã Tân Minh'),
('13822', '37', N'Xã Phong Doanh'),
('13834', '37', N'Xã Vũ Dương'),
('13864', '37', N'Xã Vạn Thắng'),
('13870', '37', N'Xã Yên Cường'),
('13879', '37', N'Xã Yên Đồng'),
('13891', '37', N'Xã Nghĩa Hưng'),
('13894', '37', N'Xã Rạng Đông'),
('13900', '37', N'Xã Đồng Thịnh'),
('13918', '37', N'Xã Nghĩa Sơn'),
('13927', '37', N'Xã Hồng Phong'),
('13939', '37', N'Xã Quỹ Nhất'),
('13957', '37', N'Xã Nghĩa Lâm'),
('13966', '37', N'Xã Nam Trực'),
('13972', '37', N'Phường Vị Khê'),
('13984', '37', N'Phường Hồng Quang'),
('13987', '37', N'Xã Nam Hồng'),
('14005', '37', N'Xã Nam Ninh'),
('14011', '37', N'Xã Nam Minh'),
('14014', '37', N'Xã Nam Đồng'),
('14026', '37', N'Xã Cổ Lễ'),
('14038', '37', N'Xã Ninh Giang'),
('14053', '37', N'Xã Trực Ninh'),
('14056', '37', N'Xã Cát Thành'),
('14062', '37', N'Xã Quang Hưng'),
('14071', '37', N'Xã Minh Thái'),
('14077', '37', N'Xã Ninh Cường'),
('14089', '37', N'Xã Xuân Trường'),
('14095', '37', N'Xã Xuân Hồng'),
('14104', '37', N'Xã Xuân Giang'),
('14122', '37', N'Xã Xuân Hưng'),
('14161', '37', N'Xã Giao Minh'),
('14167', '37', N'Xã Giao Thuỷ'),
('14179', '37', N'Xã Giao Hưng'),
('14182', '37', N'Xã Giao Hoà'),
('14194', '37', N'Xã Giao Bình'),
('14203', '37', N'Xã Giao Phúc'),
('14212', '37', N'Xã Giao Ninh'),
('14215', '37', N'Xã Hải Hậu'),
('14218', '37', N'Xã Hải Tiến'),
('14221', '37', N'Xã Hải Thịnh'),
('14236', '37', N'Xã Hải Anh'),
('14248', '37', N'Xã Hải Hưng'),
('14281', '37', N'Xã Hải An'),
('14287', '37', N'Xã Hải Quang'),
('14308', '37', N'Xã Hải Xuân'),
('14329', '37', N'Phường Hoa Lư'),
('14359', '37', N'Phường Nam Hoa Lư'),
('14362', '37', N'Phường Tam Điệp'),
('14365', '37', N'Phường Trung Sơn'),
('14371', '37', N'Phường Yên Sơn'),
('14389', '37', N'Xã Gia Lâm'),
('14401', '37', N'Xã Gia Tường'),
('14404', '37', N'Xã Cúc Phương'),
('14407', '37', N'Xã Phú Sơn'),
('14428', '37', N'Xã Nho Quan'),
('14434', '37', N'Xã Thanh Sơn'),
('14452', '37', N'Xã Quỳnh Lưu'),
('14458', '37', N'Xã Phú Long'),
('14464', '37', N'Xã Gia Viễn'),
('14482', '37', N'Xã Gia Hưng'),
('14488', '37', N'Xã Gia Vân'),
('14494', '37', N'Xã Gia Trấn'),
('14500', '37', N'Xã Đại Hoàng'),
('14524', '37', N'Xã Gia Phong'),
('14533', '37', N'Phường Tây Hoa Lư'),
('14560', '37', N'Xã Yên Khánh'),
('14563', '37', N'Xã Khánh Thiện'),
('14566', '37', N'Phường Đông Hoa Lư'),
('14608', '37', N'Xã Khánh Trung'),
('14611', '37', N'Xã Khánh Nhạc'),
('14614', '37', N'Xã Khánh Hội'),
('14620', '37', N'Xã Phát Diệm'),
('14623', '37', N'Xã Bình Minh'),
('14638', '37', N'Xã Kim Sơn'),
('14647', '37', N'Xã Quang Thiện'),
('14653', '37', N'Xã Chất Bình'),
('14674', '37', N'Xã Lai Thành'),
('14677', '37', N'Xã Định Hóa'),
('14698', '37', N'Xã Kim Đông'),
('14701', '37', N'Xã Yên Mô'),
('14725', '37', N'Phường Yên Thắng'),
('14728', '37', N'Xã Yên Từ'),
('14743', '37', N'Xã Yên Mạc'),
('14746', '37', N'Xã Đồng Thái'),
('14758', '38', N'Phường Hàm Rồng'),
('14797', '38', N'Phường Hạc Thành'),
('14812', '38', N'Phường Bỉm Sơn'),
('14818', '38', N'Phường Quang Trung'),
('14845', '38', N'Xã Mường Lát'),
('14848', '38', N'Xã Tam Chung'),
('14854', '38', N'Xã Mường Lý'),
('14857', '38', N'Xã Trung Lý'),
('14860', '38', N'Xã Quang Chiểu'),
('14863', '38', N'Xã Pù Nhi'),
('14864', '38', N'Xã Nhi Sơn'),
('14866', '38', N'Xã Mường Chanh'),
('14869', '38', N'Xã Hồi Xuân'),
('14872', '38', N'Xã Trung Thành'),
('14875', '38', N'Xã Trung Sơn'),
('14878', '38', N'Xã Phú Lệ'),
('14890', '38', N'Xã Phú Xuân'),
('14896', '38', N'Xã Hiền Kiệt'),
('14902', '38', N'Xã Nam Xuân'),
('14908', '38', N'Xã Thiên Phủ'),
('14923', '38', N'Xã Bá Thước'),
('14932', '38', N'Xã Điền Quang'),
('14950', '38', N'Xã Điền Lư'),
('14953', '38', N'Xã Quý Lương'),
('14956', '38', N'Xã Pù Luông'),
('14959', '38', N'Xã Cổ Lũng'),
('14974', '38', N'Xã Văn Nho'),
('14980', '38', N'Xã Thiết Ống'),
('15001', '38', N'Xã Trung Hạ'),
('15007', '38', N'Xã Tam Thanh'),
('15010', '38', N'Xã Sơn Thủy'),
('15013', '38', N'Xã Na Mèo'),
('15016', '38', N'Xã Quan Sơn'),
('15019', '38', N'Xã Tam Lư'),
('15022', '38', N'Xã Sơn Điện'),
('15025', '38', N'Xã Mường Mìn'),
('15031', '38', N'Xã Yên Khương'),
('15034', '38', N'Xã Yên Thắng'),
('15043', '38', N'Xã Giao An'),
('15049', '38', N'Xã Văn Phú'),
('15055', '38', N'Xã Linh Sơn'),
('15058', '38', N'Xã Đồng Lương'),
('15061', '38', N'Xã Ngọc Lặc'),
('15085', '38', N'Xã Thạch Lập'),
('15091', '38', N'Xã Ngọc Liên'),
('15106', '38', N'Xã Nguyệt Ấn'),
('15112', '38', N'Xã Kiên Thọ'),
('15124', '38', N'Xã Minh Sơn'),
('15127', '38', N'Xã Cẩm Thủy'),
('15142', '38', N'Xã Cẩm Thạch'),
('15148', '38', N'Xã Cẩm Tú'),
('15163', '38', N'Xã Cẩm Vân'),
('15178', '38', N'Xã Cẩm Tân'),
('15187', '38', N'Xã Kim Tân'),
('15190', '38', N'Xã Vân Du'),
('15199', '38', N'Xã Thạch Quảng'),
('15211', '38', N'Xã Thạch Bình'),
('15229', '38', N'Xã Thành Vinh'),
('15250', '38', N'Xã Ngọc Trạo'),
('15271', '38', N'Xã Hà Trung'),
('15274', '38', N'Xã Hà Long'),
('15286', '38', N'Xã Hoạt Giang'),
('15298', '38', N'Xã Lĩnh Toại'),
('15316', '38', N'Xã Tống Sơn'),
('15349', '38', N'Xã Vĩnh Lộc'),
('15361', '38', N'Xã Tây Đô'),
('15382', '38', N'Xã Biện Thượng'),
('15409', '38', N'Xã Yên Phú'),
('15412', '38', N'Xã Quý Lộc'),
('15421', '38', N'Xã Yên Trường'),
('15442', '38', N'Xã Yên Ninh'),
('15448', '38', N'Xã Định Hòa'),
('15457', '38', N'Xã Định Tân'),
('15469', '38', N'Xã Yên Định'),
('15499', '38', N'Xã Thọ Xuân'),
('15505', '38', N'Xã Thọ Long'),
('15520', '38', N'Xã Xuân Hòa'),
('15544', '38', N'Xã Lam Sơn'),
('15553', '38', N'Xã Sao Vàng'),
('15568', '38', N'Xã Thọ Lập'),
('15574', '38', N'Xã Xuân Tín'),
('15592', '38', N'Xã Xuân Lập'),
('15607', '38', N'Xã Bát Mọt'),
('15610', '38', N'Xã Yên Nhân'),
('15622', '38', N'Xã Vạn Xuân'),
('15628', '38', N'Xã Lương Sơn'),
('15634', '38', N'Xã Luận Thành'),
('15643', '38', N'Xã Thắng Lộc'),
('15646', '38', N'Xã Thường Xuân'),
('15658', '38', N'Xã Xuân Chinh'),
('15661', '38', N'Xã Tân Thành'),
('15664', '38', N'Xã Triệu Sơn'),
('15667', '38', N'Xã Thọ Bình'),
('15682', '38', N'Xã Hợp Tiến'),
('15715', '38', N'Xã Tân Ninh'),
('15724', '38', N'Xã Đồng Tiến'),
('15754', '38', N'Xã Thọ Ngọc'),
('15763', '38', N'Xã Thọ Phú'),
('15766', '38', N'Xã An Nông'),
('15772', '38', N'Xã Thiệu Hóa'),
('15778', '38', N'Xã Thiệu Tiến'),
('15796', '38', N'Xã Thiệu Quang'),
('15820', '38', N'Xã Thiệu Toán'),
('15835', '38', N'Xã Thiệu Trung'),
('15853', '38', N'Phường Đông Tiến'),
('15865', '38', N'Xã Hoằng Hóa'),
('15880', '38', N'Xã Hoằng Giang'),
('15889', '38', N'Xã Hoằng Phú'),
('15910', '38', N'Xã Hoằng Sơn'),
('15925', '38', N'Phường Nguyệt Viên'),
('15961', '38', N'Xã Hoằng Lộc'),
('15976', '38', N'Xã Hoằng Châu'),
('15991', '38', N'Xã Hoằng Tiến'),
('16000', '38', N'Xã Hoằng Thanh'),
('16012', '38', N'Xã Hậu Lộc'),
('16021', '38', N'Xã Triệu Lộc'),
('16033', '38', N'Xã Đông Thành'),
('16072', '38', N'Xã Hoa Lộc'),
('16078', '38', N'Xã Vạn Lộc'),
('16093', '38', N'Xã Nga Sơn'),
('16108', '38', N'Xã Tân Tiến'),
('16114', '38', N'Xã Nga Thắng'),
('16138', '38', N'Xã Hồ Vương'),
('16144', '38', N'Xã Nga An'),
('16171', '38', N'Xã Ba Đình'),
('16174', '38', N'Xã Như Xuân'),
('16177', '38', N'Xã Xuân Bình'),
('16186', '38', N'Xã Hóa Quỳ'),
('16213', '38', N'Xã Thanh Phong'),
('16222', '38', N'Xã Thanh Quân'),
('16225', '38', N'Xã Thượng Ninh'),
('16228', '38', N'Xã Như Thanh')
) AS src ([Code], [ProvinceCode], [Name])
INNER JOIN [dbo].[VnProvince2025] p ON p.[Code] = src.[ProvinceCode]
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[VnWard2025] w WHERE w.[Code] = src.[Code]);
GO

-- Thêm mới: Chèn Phường/Xã/Đặc khu mới vào đúng Tỉnh/Thành phố theo mã hành chính.
INSERT INTO [dbo].[VnWard2025] ([ProvinceId], [Code], [Name])
SELECT p.[Id], src.[Code], src.[Name]
FROM (VALUES
('16234', '38', N'Xã Xuân Du'),
('16249', '38', N'Xã Mậu Lâm'),
('16258', '38', N'Xã Xuân Thái'),
('16264', '38', N'Xã Yên Thọ'),
('16273', '38', N'Xã Thanh Kỳ'),
('16279', '38', N'Xã Nông Cống'),
('16297', '38', N'Xã Trung Chính'),
('16309', '38', N'Xã Thắng Lợi'),
('16342', '38', N'Xã Thăng Bình'),
('16348', '38', N'Xã Trường Văn'),
('16363', '38', N'Xã Tượng Lĩnh'),
('16369', '38', N'Xã Công Chính'),
('16378', '38', N'Phường Đông Sơn'),
('16417', '38', N'Phường Đông Quang'),
('16438', '38', N'Xã Lưu Vệ'),
('16480', '38', N'Xã Quảng Yên'),
('16489', '38', N'Xã Quảng Chính'),
('16498', '38', N'Xã Quảng Ngọc'),
('16516', '38', N'Phường Nam Sầm Sơn'),
('16522', '38', N'Phường Quảng Phú'),
('16531', '38', N'Phường Sầm Sơn'),
('16540', '38', N'Xã Quảng Ninh'),
('16543', '38', N'Xã Quảng Bình'),
('16549', '38', N'Xã Tiên Trang'),
('16561', '38', N'Phường Tĩnh Gia'),
('16576', '38', N'Phường Ngọc Sơn'),
('16591', '38', N'Xã Các Sơn'),
('16594', '38', N'Phường Tân Dân'),
('16597', '38', N'Phường Hải Lĩnh'),
('16609', '38', N'Phường Đào Duy Từ'),
('16624', '38', N'Phường Trúc Lâm'),
('16636', '38', N'Xã Trường Lâm'),
('16645', '38', N'Phường Hải Bình'),
('16654', '38', N'Phường Nghi Sơn'),
('16681', '40', N'Phường Thành Vinh'),
('16690', '40', N'Phường Trường Vinh'),
('16702', '40', N'Phường Vinh Phú'),
('16708', '40', N'Phường Vinh Lộc'),
('16732', '40', N'Phường Cửa Lò'),
('16738', '40', N'Xã Quế Phong'),
('16744', '40', N'Xã Thông Thụ'),
('16750', '40', N'Xã Tiền Phong'),
('16756', '40', N'Xã Tri Lễ'),
('16774', '40', N'Xã Mường Quàng'),
('16777', '40', N'Xã Quỳ Châu'),
('16792', '40', N'Xã Châu Tiến'),
('16801', '40', N'Xã Hùng Chân'),
('16804', '40', N'Xã Châu Bình'),
('16813', '40', N'Xã Mường Xén'),
('16816', '40', N'Xã Mỹ Lý'),
('16819', '40', N'Xã Bắc Lý'),
('16822', '40', N'Xã Keng Đu'),
('16828', '40', N'Xã Huồi Tụ'),
('16831', '40', N'Xã Mường Lống'),
('16834', '40', N'Xã Na Loi'),
('16837', '40', N'Xã Nậm Cắn'),
('16849', '40', N'Xã Hữu Kiệm'),
('16855', '40', N'Xã Chiêu Lưu'),
('16858', '40', N'Xã Mường Típ'),
('16870', '40', N'Xã Na Ngoi'),
('16876', '40', N'Xã Tương Dương'),
('16882', '40', N'Xã Nhôn Mai'),
('16885', '40', N'Xã Hữu Khuông'),
('16903', '40', N'Xã Nga My'),
('16906', '40', N'Xã Lượng Minh'),
('16909', '40', N'Xã Yên Hòa'),
('16912', '40', N'Xã Yên Na'),
('16933', '40', N'Xã Tam Quang'),
('16936', '40', N'Xã Tam Thái'),
('16939', '40', N'Phường Thái Hòa'),
('16941', '40', N'Xã Nghĩa Đàn'),
('16951', '40', N'Xã Nghĩa Lâm'),
('16969', '40', N'Xã Nghĩa Thọ'),
('16972', '40', N'Xã Nghĩa Hưng'),
('16975', '40', N'Xã Nghĩa Mai'),
('17011', '40', N'Phường Tây Hiếu'),
('17017', '40', N'Xã Đông Hiếu'),
('17029', '40', N'Xã Nghĩa Lộc'),
('17032', '40', N'Xã Nghĩa Khánh'),
('17035', '40', N'Xã Quỳ Hợp'),
('17044', '40', N'Xã Châu Hồng'),
('17056', '40', N'Xã Châu Lộc'),
('17059', '40', N'Xã Tam Hợp'),
('17071', '40', N'Xã Minh Hợp'),
('17077', '40', N'Xã Mường Ham'),
('17089', '40', N'Xã Mường Chọng'),
('17110', '40', N'Phường Hoàng Mai'),
('17125', '40', N'Phường Quỳnh Mai'),
('17128', '40', N'Phường Tân Mai'),
('17143', '40', N'Xã Quỳnh Văn'),
('17149', '40', N'Xã Quỳnh Tam'),
('17170', '40', N'Xã Quỳnh Sơn'),
('17176', '40', N'Xã Quỳnh Anh'),
('17179', '40', N'Xã Quỳnh Lưu'),
('17212', '40', N'Xã Quỳnh Phú'),
('17224', '40', N'Xã Quỳnh Thắng'),
('17230', '40', N'Xã Bình Chuẩn'),
('17239', '40', N'Xã Mậu Thạch'),
('17242', '40', N'Xã Cam Phục'),
('17248', '40', N'Xã Châu Khê'),
('17254', '40', N'Xã Con Cuông'),
('17263', '40', N'Xã Môn Sơn'),
('17266', '40', N'Xã Tân Kỳ'),
('17272', '40', N'Xã Tân Phú'),
('17278', '40', N'Xã Giai Xuân'),
('17284', '40', N'Xã Nghĩa Đồng'),
('17287', '40', N'Xã Tiên Đồng'),
('17305', '40', N'Xã Tân An'),
('17326', '40', N'Xã Nghĩa Hành'),
('17329', '40', N'Xã Anh Sơn'),
('17335', '40', N'Xã Thành Bình Thọ'),
('17344', '40', N'Xã Nhân Hòa'),
('17357', '40', N'Xã Vĩnh Tường'),
('17365', '40', N'Xã Anh Sơn Đông'),
('17380', '40', N'Xã Yên Xuân'),
('17395', '40', N'Xã Hùng Châu'),
('17416', '40', N'Xã Đức Châu'),
('17419', '40', N'Xã Hải Châu'),
('17443', '40', N'Xã Quảng Châu'),
('17464', '40', N'Xã Diễn Châu'),
('17476', '40', N'Xã Minh Châu'),
('17479', '40', N'Xã An Châu'),
('17488', '40', N'Xã Tân Châu'),
('17506', '40', N'Xã Yên Thành'),
('17515', '40', N'Xã Bình Minh'),
('17521', '40', N'Xã Quang Đồng'),
('17524', '40', N'Xã Giai Lạc'),
('17530', '40', N'Xã Đông Thành'),
('17560', '40', N'Xã Vân Du'),
('17569', '40', N'Xã Quan Thành'),
('17605', '40', N'Xã Hợp Minh'),
('17611', '40', N'Xã Vân Tụ'),
('17623', '40', N'Xã Bạch Ngọc'),
('17641', '40', N'Xã Lương Sơn'),
('17662', '40', N'Xã Đô Lương'),
('17677', '40', N'Xã Văn Hiến'),
('17689', '40', N'Xã Thuần Trung'),
('17707', '40', N'Xã Bạch Hà'),
('17713', '40', N'Xã Đại Đồng'),
('17722', '40', N'Xã Hạnh Lâm'),
('17728', '40', N'Xã Cát Ngạn'),
('17743', '40', N'Xã Tam Đồng'),
('17759', '40', N'Xã Sơn Lâm'),
('17770', '40', N'Xã Hoa Quân'),
('17779', '40', N'Xã Xuân Lâm'),
('17791', '40', N'Xã Kim Bảng'),
('17818', '40', N'Xã Bích Hào'),
('17827', '40', N'Xã Nghi Lộc'),
('17833', '40', N'Xã Hải Lộc'),
('17842', '40', N'Xã Thần Lĩnh'),
('17854', '40', N'Xã Văn Kiều'),
('17857', '40', N'Xã Phúc Lộc'),
('17866', '40', N'Xã Trung Lộc'),
('17878', '40', N'Xã Đông Lộc'),
('17920', '40', N'Phường Vinh Hưng'),
('17935', '40', N'Xã Nam Đàn'),
('17944', '40', N'Xã Đại Huệ'),
('17950', '40', N'Xã Vạn An'),
('17971', '40', N'Xã Kim Liên'),
('17989', '40', N'Xã Thiên Nhẫn'),
('18001', '40', N'Xã Hưng Nguyên'),
('18007', '40', N'Xã Yên Trung'),
('18028', '40', N'Xã Hưng Nguyên Nam'),
('18040', '40', N'Xã Lam Thành'),
('18073', '42', N'Phường Thành Sen'),
('18100', '42', N'Phường Trần Phú'),
('18115', '42', N'Phường Bắc Hồng Lĩnh'),
('18118', '42', N'Phường Nam Hồng Lĩnh'),
('18133', '42', N'Xã Hương Sơn'),
('18160', '42', N'Xã Sơn Hồng'),
('18163', '42', N'Xã Sơn Tiến'),
('18172', '42', N'Xã Sơn Tây'),
('18184', '42', N'Xã Sơn Giang'),
('18196', '42', N'Xã Sơn Kim 1'),
('18199', '42', N'Xã Sơn Kim 2'),
('18202', '42', N'Xã Tứ Mỹ'),
('18223', '42', N'Xã Kim Hoa'),
('18229', '42', N'Xã Đức Thọ'),
('18244', '42', N'Xã Đức Minh'),
('18262', '42', N'Xã Đức Quang'),
('18277', '42', N'Xã Đức Thịnh'),
('18304', '42', N'Xã Đức Đồng'),
('18313', '42', N'Xã Vũ Quang'),
('18322', '42', N'Xã Mai Hoa'),
('18328', '42', N'Xã Thượng Đức'),
('18352', '42', N'Xã Nghi Xuân'),
('18364', '42', N'Xã Đan Hải'),
('18373', '42', N'Xã Tiên Điền'),
('18394', '42', N'Xã Cổ Đạm'),
('18406', '42', N'Xã Can Lộc'),
('18409', '42', N'Xã Hồng Lộc'),
('18418', '42', N'Xã Tùng Lộc'),
('18436', '42', N'Xã Trường Lưu'),
('18466', '42', N'Xã Gia Hanh'),
('18481', '42', N'Xã Xuân Lộc'),
('18484', '42', N'Xã Đồng Lộc'),
('18496', '42', N'Xã Hương Khê'),
('18502', '42', N'Xã Hà Linh'),
('18523', '42', N'Xã Hương Bình'),
('18532', '42', N'Xã Hương Phố'),
('18544', '42', N'Xã Hương Xuân'),
('18547', '42', N'Xã Phúc Trạch'),
('18550', '42', N'Xã Hương Đô'),
('18562', '42', N'Xã Thạch Hà'),
('18568', '42', N'Xã Lộc Hà'),
('18583', '42', N'Xã Mai Phụ'),
('18586', '42', N'Xã Đông Kinh'),
('18601', '42', N'Xã Việt Xuyên'),
('18604', '42', N'Xã Thạch Khê'),
('18619', '42', N'Xã Đồng Tiến'),
('18628', '42', N'Xã Thạch Lạc'),
('18634', '42', N'Xã Toàn Lưu'),
('18652', '42', N'Phường Hà Huy Tập'),
('18667', '42', N'Xã Thạch Xuân'),
('18673', '42', N'Xã Cẩm Xuyên'),
('18676', '42', N'Xã Thiên Cầm'),
('18682', '42', N'Xã Yên Hòa'),
('18685', '42', N'Xã Cẩm Bình'),
('18736', '42', N'Xã Cẩm Hưng'),
('18739', '42', N'Xã Cẩm Duệ'),
('18742', '42', N'Xã Cẩm Trung'),
('18748', '42', N'Xã Cẩm Lạc'),
('18754', '42', N'Phường Sông Trí'),
('18766', '42', N'Xã Kỳ Xuân'),
('18775', '42', N'Xã Kỳ Anh'),
('18781', '42', N'Phường Hải Ninh'),
('18787', '42', N'Xã Kỳ Văn'),
('18790', '42', N'Xã Kỳ Khang'),
('18814', '42', N'Xã Kỳ Hoa'),
('18823', '42', N'Phường Vũng Áng'),
('18832', '42', N'Phường Hoành Sơn'),
('18838', '42', N'Xã Kỳ Lạc'),
('18844', '42', N'Xã Kỳ Thượng'),
('18859', '44', N'Phường Đồng Thuận'),
('18871', '44', N'Phường Đồng Sơn'),
('18880', '44', N'Phường Đồng Hới'),
('18901', '44', N'Xã Minh Hóa'),
('18904', '44', N'Xã Dân Hóa'),
('18919', '44', N'Xã Tân Thành'),
('18922', '44', N'Xã Kim Điền'),
('18943', '44', N'Xã Kim Phú'),
('18949', '44', N'Xã Đồng Lê'),
('18952', '44', N'Xã Tuyên Sơn'),
('18958', '44', N'Xã Tuyên Lâm'),
('18985', '44', N'Xã Tuyên Phú'),
('18991', '44', N'Xã Tuyên Bình'),
('18997', '44', N'Xã Tuyên Hóa'),
('19009', '44', N'Phường Ba Đồn'),
('19021', '44', N'Xã Phú Trạch'),
('19030', '44', N'Xã Trung Thuần'),
('19033', '44', N'Xã Hòa Trạch'),
('19051', '44', N'Xã Tân Gianh'),
('19057', '44', N'Xã Quảng Trạch'),
('19066', '44', N'Phường Bắc Gianh'),
('19075', '44', N'Xã Nam Ba Đồn'),
('19093', '44', N'Xã Nam Gianh'),
('19111', '44', N'Xã Hoàn Lão'),
('19126', '44', N'Xã Bắc Trạch'),
('19138', '44', N'Xã Phong Nha'),
('19141', '44', N'Xã Bố Trạch'),
('19147', '44', N'Xã Thượng Trạch'),
('19159', '44', N'Xã Đông Trạch'),
('19198', '44', N'Xã Nam Trạch'),
('19204', '44', N'Xã Trường Sơn'),
('19207', '44', N'Xã Quảng Ninh'),
('19225', '44', N'Xã Ninh Châu'),
('19237', '44', N'Xã Trường Ninh'),
('19246', '44', N'Xã Lệ Ninh'),
('19249', '44', N'Xã Lệ Thủy'),
('19255', '44', N'Xã Cam Hồng'),
('19288', '44', N'Xã Sen Ngư'),
('19291', '44', N'Xã Tân Mỹ'),
('19309', '44', N'Xã Trường Phú'),
('19318', '44', N'Xã Kim Ngân'),
('19333', '44', N'Phường Đông Hà'),
('19351', '44', N'Phường Nam Đông Hà'),
('19360', '44', N'Phường Quảng Trị'),
('19363', '44', N'Xã Vĩnh Linh'),
('19366', '44', N'Xã Bến Quan'),
('19372', '44', N'Xã Vĩnh Hoàng'),
('19405', '44', N'Xã Vĩnh Thủy'),
('19414', '44', N'Xã Cửa Tùng'),
('19429', '44', N'Xã Khe Sanh'),
('19432', '44', N'Xã Lao Bảo'),
('19435', '44', N'Xã Hướng Lập'),
('19441', '44', N'Xã Hướng Phùng'),
('19462', '44', N'Xã Tân Lập'),
('19483', '44', N'Xã A Dơi'),
('19489', '44', N'Xã Lìa'),
('19495', '44', N'Xã Gio Linh'),
('19496', '44', N'Xã Cửa Việt'),
('19501', '44', N'Xã Bến Hải'),
('19537', '44', N'Xã Cồn Tiên'),
('19555', '44', N'Xã Hướng Hiệp'),
('19564', '44', N'Xã Đakrông'),
('19567', '44', N'Xã Ba Lòng'),
('19588', '44', N'Xã Tà Rụt'),
('19594', '44', N'Xã La Lay'),
('19597', '44', N'Xã Cam Lộ'),
('19603', '44', N'Xã Hiếu Giang'),
('19624', '44', N'Xã Triệu Phong'),
('19639', '44', N'Xã Nam Cửa Việt'),
('19645', '44', N'Xã Triệu Bình'),
('19654', '44', N'Xã Triệu Cơ'),
('19669', '44', N'Xã Ái Tử'),
('19681', '44', N'Xã Diên Sanh'),
('19699', '44', N'Xã Vĩnh Định'),
('19702', '44', N'Xã Hải Lăng'),
('19735', '44', N'Xã Nam Hải Lăng'),
('19741', '44', N'Xã Mỹ Thủy'),
('19742', '44', N'Đặc khu Cồn Cỏ'),
('19753', '46', N'Phường Phú Xuân'),
('19774', '46', N'Phường Kim Long'),
('19777', '46', N'Phường Vỹ Dạ'),
('19789', '46', N'Phường Thuận Hóa'),
('19804', '46', N'Phường Hương An'),
('19813', '46', N'Phường Thủy Xuân'),
('19815', '46', N'Phường An Cựu'),
('19819', '46', N'Phường Phong Điền'),
('19828', '46', N'Phường Phong Phú'),
('19831', '46', N'Phường Phong Dinh'),
('19858', '46', N'Phường Phong Thái'),
('19867', '46', N'Xã Quảng Điền'),
('19873', '46', N'Phường Phong Quảng'),
('19885', '46', N'Xã Đan Điền'),
('19900', '46', N'Phường Thuận An'),
('19909', '46', N'Phường Dương Nỗ'),
('19918', '46', N'Xã Phú Hồ'),
('19930', '46', N'Phường Mỹ Thượng'),
('19942', '46', N'Xã Phú Vang'),
('19945', '46', N'Xã Phú Vinh'),
('19960', '46', N'Phường Phú Bài'),
('19969', '46', N'Phường Thanh Thủy'),
('19975', '46', N'Phường Hương Thủy'),
('19996', '46', N'Phường Hương Trà'),
('20014', '46', N'Phường Hóa Châu'),
('20017', '46', N'Phường Kim Trà'),
('20035', '46', N'Xã Bình Điền'),
('20044', '46', N'Xã A Lưới 2'),
('20050', '46', N'Xã A Lưới 5'),
('20056', '46', N'Xã A Lưới 1'),
('20071', '46', N'Xã A Lưới 3'),
('20101', '46', N'Xã A Lưới 4'),
('20107', '46', N'Xã Phú Lộc'),
('20122', '46', N'Xã Vinh Lộc'),
('20131', '46', N'Xã Hưng Lộc'),
('20137', '46', N'Xã Chân Mây - Lăng Cô'),
('20140', '46', N'Xã Lộc An'),
('20161', '46', N'Xã Khe Tre'),
('20179', '46', N'Xã Nam Đông'),
('20182', '46', N'Xã Long Quảng'),
('20194', '48', N'Phường Hải Vân'),
('20197', '48', N'Phường Liên Chiểu'),
('20200', '48', N'Phường Hòa Khánh'),
('20209', '48', N'Phường Thanh Khê'),
('20242', '48', N'Phường Hải Châu'),
('20257', '48', N'Phường Hòa Cường'),
('20260', '48', N'Phường Cẩm Lệ'),
('20263', '48', N'Phường Sơn Trà'),
('20275', '48', N'Phường An Hải'),
('20285', '48', N'Phường Ngũ Hành Sơn'),
('20305', '48', N'Phường An Khê'),
('20308', '48', N'Xã Bà Nà'),
('20314', '48', N'Phường Hòa Xuân'),
('20320', '48', N'Xã Hòa Vang'),
('20332', '48', N'Xã Hòa Tiến'),
('20333', '48', N'Đặc khu Hoàng Sa'),
('20335', '48', N'Phường Bàn Thạch'),
('20341', '48', N'Phường Tam Kỳ'),
('20350', '48', N'Phường Hương Trà'),
('20356', '48', N'Phường Quảng Phú'),
('20364', '48', N'Xã Chiên Đàn'),
('20380', '48', N'Xã Tây Hồ'),
('20392', '48', N'Xã Phú Ninh'),
('20401', '48', N'Phường Hội An Tây'),
('20410', '48', N'Phường Hội An'),
('20413', '48', N'Phường Hội An Đông'),
('20434', '48', N'Xã Tân Hiệp'),
('20443', '48', N'Xã Hùng Sơn'),
('20455', '48', N'Xã Tây Giang'),
('20458', '48', N'Xã Avương'),
('20467', '48', N'Xã Đông Giang'),
('20476', '48', N'Xã Sông Kôn'),
('20485', '48', N'Xã Sông Vàng'),
('20494', '48', N'Xã Bến Hiên'),
('20500', '48', N'Xã Đại Lộc'),
('20506', '48', N'Xã Thượng Đức'),
('20515', '48', N'Xã Hà Nha'),
('20539', '48', N'Xã Vu Gia'),
('20542', '48', N'Xã Phú Thuận'),
('20551', '48', N'Phường Điện Bàn'),
('20557', '48', N'Phường Điện Bàn Bắc'),
('20569', '48', N'Xã Điện Bàn Tây'),
('20575', '48', N'Phường An Thắng'),
('20579', '48', N'Phường Điện Bàn Đông'),
('20587', '48', N'Xã Gò Nổi'),
('20599', '48', N'Xã Nam Phước'),
('20611', '48', N'Xã Thu Bồn'),
('20623', '48', N'Xã Duy Xuyên'),
('20635', '48', N'Xã Duy Nghĩa'),
('20641', '48', N'Xã Quế Sơn'),
('20650', '48', N'Xã Xuân Phú'),
('20656', '48', N'Xã Nông Sơn'),
('20662', '48', N'Xã Quế Sơn Trung'),
('20669', '48', N'Xã Quế Phước'),
('20695', '48', N'Xã Thạnh Mỹ'),
('20698', '48', N'Xã La Êê'),
('20704', '48', N'Xã La Dêê'),
('20707', '48', N'Xã Nam Giang'),
('20710', '48', N'Xã Bến Giằng'),
('20716', '48', N'Xã Đắc Pring'),
('20722', '48', N'Xã Khâm Đức'),
('20728', '48', N'Xã Phước Hiệp'),
('20734', '48', N'Xã Phước Năng'),
('20740', '48', N'Xã Phước Chánh'),
('20752', '48', N'Xã Phước Thành'),
('20767', '48', N'Xã Việt An'),
('20770', '48', N'Xã Phước Trà'),
('20779', '48', N'Xã Hiệp Đức'),
('20791', '48', N'Xã Thăng Bình'),
('20794', '48', N'Xã Thăng An'),
('20818', '48', N'Xã Đồng Dương'),
('20827', '48', N'Xã Thăng Phú'),
('20836', '48', N'Xã Thăng Trường'),
('20848', '48', N'Xã Thăng Điền'),
('20854', '48', N'Xã Tiên Phước'),
('20857', '48', N'Xã Sơn Cẩm Hà'),
('20875', '48', N'Xã Lãnh Ngọc'),
('20878', '48', N'Xã Thạnh Bình'),
('20900', '48', N'Xã Trà My'),
('20908', '48', N'Xã Trà Liên'),
('20920', '48', N'Xã Trà Đốc'),
('20923', '48', N'Xã Trà Tân'),
('20929', '48', N'Xã Trà Giáp'),
('20938', '48', N'Xã Trà Leng'),
('20941', '48', N'Xã Trà Tập'),
('20944', '48', N'Xã Nam Trà My'),
('20950', '48', N'Xã Trà Linh'),
('20959', '48', N'Xã Trà Vân'),
('20965', '48', N'Xã Núi Thành'),
('20971', '48', N'Xã Tam Xuân'),
('20977', '48', N'Xã Đức Phú'),
('20984', '48', N'Xã Tam Anh'),
('20992', '48', N'Xã Tam Hải'),
('21004', '48', N'Xã Tam Mỹ'),
('21025', '51', N'Phường Cẩm Thành'),
('21028', '51', N'Phường Nghĩa Lộ'),
('21034', '51', N'Xã An Phú'),
('21040', '51', N'Xã Bình Sơn'),
('21061', '51', N'Xã Vạn Tường'),
('21085', '51', N'Xã Bình Minh'),
('21100', '51', N'Xã Bình Chương'),
('21109', '51', N'Xã Đông Sơn'),
('21115', '51', N'Xã Trà Bồng'),
('21124', '51', N'Xã Thanh Bồng'),
('21127', '51', N'Xã Đông Trà Bồng'),
('21136', '51', N'Xã Cà Đam'),
('21154', '51', N'Xã Tây Trà'),
('21157', '51', N'Xã Tây Trà Bồng'),
('21172', '51', N'Phường Trương Quang Trọng'),
('21181', '51', N'Xã Thọ Phong'),
('21196', '51', N'Xã Trường Giang'),
('21205', '51', N'Xã Ba Gia'),
('21211', '51', N'Xã Tịnh Khê'),
('21220', '51', N'Xã Sơn Tịnh'),
('21235', '51', N'Xã Tư Nghĩa'),
('21238', '51', N'Xã Vệ Giang'),
('21244', '51', N'Xã Trà Giang'),
('21250', '51', N'Xã Nghĩa Giang'),
('21289', '51', N'Xã Sơn Hà'),
('21292', '51', N'Xã Sơn Hạ'),
('21307', '51', N'Xã Sơn Linh'),
('21319', '51', N'Xã Sơn Thủy'),
('21325', '51', N'Xã Sơn Kỳ'),
('21334', '51', N'Xã Sơn Tây Thượng'),
('21340', '51', N'Xã Sơn Tây'),
('21343', '51', N'Xã Sơn Tây Hạ'),
('21349', '51', N'Xã Sơn Mai'),
('21361', '51', N'Xã Minh Long'),
('21364', '51', N'Xã Nghĩa Hành'),
('21370', '51', N'Xã Phước Giang'),
('21385', '51', N'Xã Đình Cương'),
('21388', '51', N'Xã Thiện Tín'),
('21400', '51', N'Xã Mộ Đức'),
('21409', '51', N'Xã Long Phụng'),
('21421', '51', N'Xã Mỏ Cày'),
('21433', '51', N'Xã Lân Phong'),
('21439', '51', N'Phường Đức Phổ'),
('21451', '51', N'Phường Trà Câu'),
('21457', '51', N'Xã Nguyễn Nghiêm'),
('21472', '51', N'Xã Khánh Cường'),
('21478', '51', N'Phường Sa Huỳnh'),
('21484', '51', N'Xã Ba Tơ'),
('21490', '51', N'Xã Ba Vinh'),
('21496', '51', N'Xã Ba Động'),
('21499', '51', N'Xã Ba Dinh'),
('21520', '51', N'Xã Đặng Thùy Trâm'),
('21523', '51', N'Xã Ba Tô'),
('21529', '51', N'Xã Ba Vì'),
('21538', '51', N'Xã Ba Xa')
) AS src ([Code], [ProvinceCode], [Name])
INNER JOIN [dbo].[VnProvince2025] p ON p.[Code] = src.[ProvinceCode]
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[VnWard2025] w WHERE w.[Code] = src.[Code]);
GO

-- Thêm mới: Chèn Phường/Xã/Đặc khu mới vào đúng Tỉnh/Thành phố theo mã hành chính.
INSERT INTO [dbo].[VnWard2025] ([ProvinceId], [Code], [Name])
SELECT p.[Id], src.[Code], src.[Name]
FROM (VALUES
('21548', '51', N'Đặc khu Lý Sơn'),
('23284', '51', N'Phường Đăk Cấm'),
('23293', '51', N'Phường Kon Tum'),
('23302', '51', N'Phường Đăk Bla'),
('23317', '51', N'Xã Ngọk Bay'),
('23326', '51', N'Xã Ia Chim'),
('23332', '51', N'Xã Đăk Rơ Wa'),
('23341', '51', N'Xã Đăk Pék'),
('23344', '51', N'Xã Đăk Plô'),
('23356', '51', N'Xã Xốp'),
('23365', '51', N'Xã Ngọc Linh'),
('23368', '51', N'Xã Đăk Long'),
('23374', '51', N'Xã Đăk Môn'),
('23377', '51', N'Xã Bờ Y'),
('23383', '51', N'Xã Dục Nông'),
('23392', '51', N'Xã Sa Loong'),
('23401', '51', N'Xã Đăk Tô'),
('23416', '51', N'Xã Đăk Sao'),
('23419', '51', N'Xã Đăk Tờ Kan'),
('23425', '51', N'Xã Tu Mơ Rông'),
('23428', '51', N'Xã Ngọk Tụ'),
('23430', '51', N'Xã Kon Đào'),
('23446', '51', N'Xã Măng Ri'),
('23455', '51', N'Xã Măng Bút'),
('23473', '51', N'Xã Măng Đen'),
('23476', '51', N'Xã Kon Plông'),
('23479', '51', N'Xã Đăk Rve'),
('23485', '51', N'Xã Đăk Kôi'),
('23497', '51', N'Xã Kon Braih'),
('23500', '51', N'Xã Đăk Hà'),
('23504', '51', N'Xã Đăk Pxi'),
('23510', '51', N'Xã Đăk Ui'),
('23512', '51', N'Xã Đăk Mar'),
('23515', '51', N'Xã Ngọk Réo'),
('23527', '51', N'Xã Sa Thầy'),
('23530', '51', N'Xã Rờ Kơi'),
('23534', '51', N'Xã Sa Bình'),
('23535', '51', N'Xã Ia Đal'),
('23536', '51', N'Xã Mô Rai'),
('23538', '51', N'Xã Ia Tơi'),
('23548', '51', N'Xã Ya Ly'),
('21553', '52', N'Phường Quy Nhơn Bắc'),
('21583', '52', N'Phường Quy Nhơn'),
('21589', '52', N'Phường Quy Nhơn Tây'),
('21592', '52', N'Phường Quy Nhơn Nam'),
('21601', '52', N'Phường Quy Nhơn Đông'),
('21607', '52', N'Xã Nhơn Châu'),
('21609', '52', N'Xã An Lão'),
('21616', '52', N'Xã An Vinh'),
('21622', '52', N'Xã An Toàn'),
('21628', '52', N'Xã An Hòa'),
('21637', '52', N'Phường Tam Quan'),
('21640', '52', N'Phường Bồng Sơn'),
('21655', '52', N'Phường Hoài Nhơn Bắc'),
('21661', '52', N'Phường Hoài Nhơn Tây'),
('21664', '52', N'Phường Hoài Nhơn'),
('21670', '52', N'Phường Hoài Nhơn Đông'),
('21673', '52', N'Phường Hoài Nhơn Nam'),
('21688', '52', N'Xã Hoài Ân'),
('21697', '52', N'Xã Ân Hảo'),
('21703', '52', N'Xã Vạn Đức'),
('21715', '52', N'Xã Ân Tường'),
('21727', '52', N'Xã Kim Sơn'),
('21730', '52', N'Xã Phù Mỹ'),
('21733', '52', N'Xã Bình Dương'),
('21739', '52', N'Xã Phù Mỹ Bắc'),
('21751', '52', N'Xã Phù Mỹ Đông'),
('21757', '52', N'Xã Phù Mỹ Tây'),
('21769', '52', N'Xã An Lương'),
('21775', '52', N'Xã Phù Mỹ Nam'),
('21786', '52', N'Xã Vĩnh Thạnh'),
('21787', '52', N'Xã Vĩnh Sơn'),
('21796', '52', N'Xã Vĩnh Thịnh'),
('21805', '52', N'Xã Vĩnh Quang'),
('21808', '52', N'Xã Tây Sơn'),
('21817', '52', N'Xã Bình Hiệp'),
('21820', '52', N'Xã Bình Khê'),
('21829', '52', N'Xã Bình An'),
('21835', '52', N'Xã Bình Phú'),
('21853', '52', N'Xã Phù Cát'),
('21859', '52', N'Xã Đề Gi'),
('21868', '52', N'Xã Hội Sơn'),
('21871', '52', N'Xã Hòa Hội'),
('21880', '52', N'Xã Cát Tiến'),
('21892', '52', N'Xã Xuân An'),
('21901', '52', N'Xã Ngô Mây'),
('21907', '52', N'Phường Bình Định'),
('21910', '52', N'Phường An Nhơn'),
('21925', '52', N'Phường An Nhơn Bắc'),
('21934', '52', N'Phường An Nhơn Đông'),
('21940', '52', N'Xã An Nhơn Tây'),
('21943', '52', N'Phường An Nhơn Nam'),
('21952', '52', N'Xã Tuy Phước'),
('21964', '52', N'Xã Tuy Phước Bắc'),
('21970', '52', N'Xã Tuy Phước Đông'),
('21985', '52', N'Xã Tuy Phước Tây'),
('21994', '52', N'Xã Vân Canh'),
('21997', '52', N'Xã Canh Liên'),
('22006', '52', N'Xã Canh Vinh'),
('23563', '52', N'Phường Diên Hồng'),
('23575', '52', N'Phường Pleiku'),
('23584', '52', N'Phường Thống Nhất'),
('23586', '52', N'Phường Hội Phú'),
('23590', '52', N'Xã Biển Hồ'),
('23602', '52', N'Phường An Phú'),
('23611', '52', N'Xã Gào'),
('23614', '52', N'Phường An Bình'),
('23617', '52', N'Phường An Khê'),
('23629', '52', N'Xã Cửu An'),
('23638', '52', N'Xã Kbang'),
('23644', '52', N'Xã Đak Rong'),
('23647', '52', N'Xã Sơn Lang'),
('23650', '52', N'Xã Krong'),
('23668', '52', N'Xã Tơ Tung'),
('23674', '52', N'Xã Kông Bơ La'),
('23677', '52', N'Xã Đak Đoa'),
('23683', '52', N'Xã Đak Sơmei'),
('23701', '52', N'Xã Kon Gang'),
('23710', '52', N'Xã Ia Băng'),
('23714', '52', N'Xã KDang'),
('23722', '52', N'Xã Chư Păh'),
('23728', '52', N'Xã Ia Khươl'),
('23734', '52', N'Xã Ia Ly'),
('23749', '52', N'Xã Ia Phí'),
('23764', '52', N'Xã Ia Grai'),
('23767', '52', N'Xã Ia Hrung'),
('23776', '52', N'Xã Ia Krái'),
('23782', '52', N'Xã Ia O'),
('23788', '52', N'Xã Ia Chia'),
('23794', '52', N'Xã Mang Yang'),
('23798', '52', N'Xã Ayun'),
('23799', '52', N'Xã Hra'),
('23812', '52', N'Xã Lơ Pang'),
('23818', '52', N'Xã Kon Chiêng'),
('23824', '52', N'Xã Kông Chro'),
('23830', '52', N'Xã Chư Krey'),
('23833', '52', N'Xã Ya Ma'),
('23839', '52', N'Xã SRó'),
('23842', '52', N'Xã Đăk Song'),
('23851', '52', N'Xã Chơ Long'),
('23857', '52', N'Xã Đức Cơ'),
('23866', '52', N'Xã Ia Krêl'),
('23869', '52', N'Xã Ia Dơk'),
('23872', '52', N'Xã Ia Dom'),
('23881', '52', N'Xã Ia Pnôn'),
('23884', '52', N'Xã Ia Nan'),
('23887', '52', N'Xã Chư Prông'),
('23896', '52', N'Xã Bàu Cạn'),
('23908', '52', N'Xã Ia Tôr'),
('23911', '52', N'Xã Ia Boòng'),
('23917', '52', N'Xã Ia Púch'),
('23926', '52', N'Xã Ia Pia'),
('23935', '52', N'Xã Ia Lâu'),
('23938', '52', N'Xã Ia Mơ'),
('23941', '52', N'Xã Chư Sê'),
('23942', '52', N'Xã Chư Pưh'),
('23947', '52', N'Xã Bờ Ngoong'),
('23954', '52', N'Xã Al Bá'),
('23971', '52', N'Xã Ia Hrú'),
('23977', '52', N'Xã Ia Ko'),
('23986', '52', N'Xã Ia Le'),
('23995', '52', N'Xã Đak Pơ'),
('24007', '52', N'Xã Ya Hội'),
('24013', '52', N'Xã Pờ Tó'),
('24022', '52', N'Xã Ia Pa'),
('24028', '52', N'Xã Ia Tul'),
('24043', '52', N'Xã Phú Thiện'),
('24044', '52', N'Phường Ayun Pa'),
('24049', '52', N'Xã Chư A Thai'),
('24061', '52', N'Xã Ia Hiao'),
('24065', '52', N'Xã Ia Rbol'),
('24073', '52', N'Xã Ia Sao'),
('24076', '52', N'Xã Phú Túc'),
('24100', '52', N'Xã Ia Dreh'),
('24109', '52', N'Xã Uar'),
('24112', '52', N'Xã Ia Rsai'),
('22333', '56', N'Phường Bắc Nha Trang'),
('22366', '56', N'Phường Nha Trang'),
('22390', '56', N'Phường Tây Nha Trang'),
('22402', '56', N'Phường Nam Nha Trang'),
('22411', '56', N'Phường Bắc Cam Ranh'),
('22420', '56', N'Phường Cam Ranh'),
('22423', '56', N'Phường Ba Ngòi'),
('22432', '56', N'Phường Cam Linh'),
('22435', '56', N'Xã Cam Hiệp'),
('22453', '56', N'Xã Cam Lâm'),
('22465', '56', N'Xã Cam An'),
('22480', '56', N'Xã Nam Cam Ranh'),
('22489', '56', N'Xã Vạn Ninh'),
('22498', '56', N'Xã Tu Bông'),
('22504', '56', N'Xã Đại Lãnh'),
('22516', '56', N'Xã Vạn Thắng'),
('22525', '56', N'Xã Vạn Hưng'),
('22528', '56', N'Phường Ninh Hòa'),
('22546', '56', N'Xã Bắc Ninh Hòa'),
('22552', '56', N'Xã Tây Ninh Hòa'),
('22558', '56', N'Xã Hòa Trí'),
('22561', '56', N'Phường Đông Ninh Hòa'),
('22576', '56', N'Xã Tân Định'),
('22591', '56', N'Phường Hòa Thắng'),
('22597', '56', N'Xã Nam Ninh Hòa'),
('22609', '56', N'Xã Khánh Vĩnh'),
('22612', '56', N'Xã Trung Khánh Vĩnh'),
('22615', '56', N'Xã Bắc Khánh Vĩnh'),
('22624', '56', N'Xã Tây Khánh Vĩnh'),
('22648', '56', N'Xã Nam Khánh Vĩnh'),
('22651', '56', N'Xã Diên Khánh'),
('22657', '56', N'Xã Diên Điền'),
('22660', '56', N'Xã Diên Lâm'),
('22672', '56', N'Xã Diên Thọ'),
('22678', '56', N'Xã Diên Lạc'),
('22702', '56', N'Xã Suối Hiệp'),
('22708', '56', N'Xã Suối Dầu'),
('22714', '56', N'Xã Khánh Sơn'),
('22720', '56', N'Xã Tây Khánh Sơn'),
('22732', '56', N'Xã Đông Khánh Sơn'),
('22736', '56', N'Đặc khu Trường Sa'),
('22738', '56', N'Phường Đô Vinh'),
('22741', '56', N'Phường Bảo An'),
('22759', '56', N'Phường Phan Rang'),
('22780', '56', N'Phường Đông Hải'),
('22786', '56', N'Xã Bác Ái Tây'),
('22795', '56', N'Xã Bác Ái'),
('22801', '56', N'Xã Bác Ái Đông'),
('22810', '56', N'Xã Ninh Sơn'),
('22813', '56', N'Xã Lâm Sơn'),
('22822', '56', N'Xã Mỹ Sơn'),
('22828', '56', N'Xã Anh Dũng'),
('22834', '56', N'Phường Ninh Chử'),
('22840', '56', N'Xã Công Hải'),
('22846', '56', N'Xã Vĩnh Hải'),
('22849', '56', N'Xã Thuận Bắc'),
('22852', '56', N'Xã Ninh Hải'),
('22861', '56', N'Xã Xuân Hải'),
('22870', '56', N'Xã Ninh Phước'),
('22873', '56', N'Xã Phước Hậu'),
('22888', '56', N'Xã Phước Dinh'),
('22891', '56', N'Xã Phước Hữu'),
('22897', '56', N'Xã Thuận Nam'),
('22900', '56', N'Xã Phước Hà'),
('22909', '56', N'Xã Cà Ná'),
('22015', '66', N'Phường Tuy Hòa'),
('22045', '66', N'Phường Bình Kiến'),
('22051', '66', N'Phường Sông Cầu'),
('22057', '66', N'Xã Xuân Lộc'),
('22060', '66', N'Xã Xuân Cảnh'),
('22075', '66', N'Xã Xuân Thọ'),
('22076', '66', N'Phường Xuân Đài'),
('22081', '66', N'Xã Đồng Xuân'),
('22090', '66', N'Xã Xuân Lãnh'),
('22096', '66', N'Xã Phú Mỡ'),
('22111', '66', N'Xã Xuân Phước'),
('22114', '66', N'Xã Tuy An Bắc'),
('22120', '66', N'Xã Tuy An Đông'),
('22132', '66', N'Xã Tuy An Tây'),
('22147', '66', N'Xã Ô Loan'),
('22153', '66', N'Xã Tuy An Nam'),
('22165', '66', N'Xã Sơn Hòa'),
('22171', '66', N'Xã Tây Sơn'),
('22177', '66', N'Xã Vân Hòa'),
('22192', '66', N'Xã Suối Trai'),
('22207', '66', N'Xã Sông Hinh'),
('22222', '66', N'Xã Đức Bình'),
('22225', '66', N'Xã Ea Bá'),
('22237', '66', N'Xã Ea Ly'),
('22240', '66', N'Phường Phú Yên'),
('22250', '66', N'Xã Sơn Thành'),
('22255', '66', N'Xã Tây Hòa'),
('22258', '66', N'Phường Đông Hòa'),
('22261', '66', N'Phường Hòa Hiệp'),
('22276', '66', N'Xã Hòa Thịnh'),
('22285', '66', N'Xã Hòa Mỹ'),
('22291', '66', N'Xã Hòa Xuân'),
('22303', '66', N'Xã Phú Hòa 2'),
('22319', '66', N'Xã Phú Hòa 1'),
('24121', '66', N'Phường Tân Lập'),
('24133', '66', N'Phường Buôn Ma Thuột'),
('24154', '66', N'Phường Thành Nhất'),
('24163', '66', N'Phường Tân An'),
('24169', '66', N'Phường Ea Kao'),
('24175', '66', N'Xã Hòa Phú'),
('24181', '66', N'Xã Ea Drăng'),
('24184', '66', N'Xã Ea H''Leo'),
('24187', '66', N'Xã Ea Hiao'),
('24193', '66', N'Xã Ea Wy'),
('24208', '66', N'Xã Ea Khăl'),
('24211', '66', N'Xã Ea Súp'),
('24214', '66', N'Xã Ia Lốp'),
('24217', '66', N'Xã Ea Rốk'),
('24221', '66', N'Xã Ia Rvê'),
('24229', '66', N'Xã Ea Bung'),
('24235', '66', N'Xã Buôn Đôn'),
('24241', '66', N'Xã Ea Wer'),
('24250', '66', N'Xã Ea Nuôl'),
('24259', '66', N'Xã Quảng Phú'),
('24265', '66', N'Xã Ea Kiết'),
('24277', '66', N'Xã Ea Tul'),
('24280', '66', N'Xã Cư M''gar'),
('24286', '66', N'Xã Ea M''Droh'),
('24301', '66', N'Xã Cuôr Đăng'),
('24305', '66', N'Phường Buôn Hồ'),
('24310', '66', N'Xã Krông Búk'),
('24313', '66', N'Xã Cư Pơng'),
('24316', '66', N'Xã Pơng Drang'),
('24328', '66', N'Xã Ea Drông'),
('24340', '66', N'Phường Cư Bao'),
('24343', '66', N'Xã Krông Năng'),
('24346', '66', N'Xã Dliê Ya'),
('24352', '66', N'Xã Tam Giang'),
('24364', '66', N'Xã Phú Xuân'),
('24373', '66', N'Xã Ea Kar'),
('24376', '66', N'Xã Ea Knốp'),
('24400', '66', N'Xã Ea Păl'),
('24403', '66', N'Xã Ea Ô'),
('24406', '66', N'Xã Cư Yang'),
('24412', '66', N'Xã M''Drắk'),
('24415', '66', N'Xã Cư Prao'),
('24433', '66', N'Xã Ea Riêng'),
('24436', '66', N'Xã Cư M''ta'),
('24444', '66', N'Xã Krông Á'),
('24445', '66', N'Xã Ea Trang'),
('24448', '66', N'Xã Krông Bông'),
('24454', '66', N'Xã Dang Kang'),
('24472', '66', N'Xã Hòa Sơn'),
('24478', '66', N'Xã Cư Pui'),
('24484', '66', N'Xã Yang Mao'),
('24490', '66', N'Xã Krông Pắc'),
('24496', '66', N'Xã Ea Kly'),
('24502', '66', N'Xã Ea Phê'),
('24505', '66', N'Xã Ea Knuếc'),
('24526', '66', N'Xã Tân Tiến'),
('24529', '66', N'Xã Vụ Bổn'),
('24538', '66', N'Xã Krông Ana'),
('24540', '66', N'Xã Ea Ning'),
('24544', '66', N'Xã Ea Ktur'),
('24559', '66', N'Xã Ea Na'),
('24561', '66', N'Xã Dray Bhăng'),
('24568', '66', N'Xã Dur Kmăl'),
('24580', '66', N'Xã Liên Sơn Lắk'),
('24595', '66', N'Xã Đắk Liêng'),
('24598', '66', N'Xã Đắk Phơi'),
('24604', '66', N'Xã Krông Nô'),
('24607', '66', N'Xã Nam Ka'),
('22918', '68', N'Phường Mũi Né'),
('22924', '68', N'Phường Phú Thuỷ'),
('22933', '68', N'Phường Hàm Thắng'),
('22945', '68', N'Phường Phan Thiết'),
('22954', '68', N'Phường Tiến Thành'),
('22960', '68', N'Phường Bình Thuận'),
('22963', '68', N'Xã Tuyên Quang'),
('22969', '68', N'Xã Liên Hương'),
('22972', '68', N'Xã Phan Rí Cửa'),
('22978', '68', N'Xã Tuy Phong'),
('22981', '68', N'Xã Vĩnh Hảo'),
('23005', '68', N'Xã Bắc Bình'),
('23008', '68', N'Xã Phan Sơn'),
('23020', '68', N'Xã Hải Ninh'),
('23023', '68', N'Xã Sông Lũy'),
('23032', '68', N'Xã Lương Sơn'),
('23041', '68', N'Xã Hồng Thái'),
('23053', '68', N'Xã Hòa Thắng'),
('23059', '68', N'Xã Hàm Thuận'),
('23065', '68', N'Xã La Dạ'),
('23074', '68', N'Xã Đông Giang'),
('23086', '68', N'Xã Hồng Sơn'),
('23089', '68', N'Xã Hàm Thuận Bắc'),
('23095', '68', N'Xã Hàm Liêm'),
('23110', '68', N'Xã Hàm Thuận Nam'),
('23122', '68', N'Xã Hàm Thạnh'),
('23128', '68', N'Xã Hàm Kiệm'),
('23134', '68', N'Xã Tân Lập'),
('23143', '68', N'Xã Tân Thành'),
('23149', '68', N'Xã Tánh Linh'),
('23152', '68', N'Xã Bắc Ruộng'),
('23158', '68', N'Xã Nghị Đức'),
('23173', '68', N'Xã Đồng Kho'),
('23188', '68', N'Xã Suối Kiết'),
('23191', '68', N'Xã Đức Linh'),
('23194', '68', N'Xã Hoài Đức'),
('23200', '68', N'Xã Nam Thành'),
('23227', '68', N'Xã Trà Tân'),
('23230', '68', N'Xã Tân Minh'),
('23231', '68', N'Phường Phước Hội'),
('23235', '68', N'Phường La Gi'),
('23236', '68', N'Xã Hàm Tân'),
('23246', '68', N'Xã Tân Hải'),
('23266', '68', N'Xã Sơn Mỹ'),
('23272', '68', N'Đặc khu Phú Quý'),
('24611', '68', N'Phường Bắc Gia Nghĩa'),
('24615', '68', N'Phường Nam Gia Nghĩa'),
('24616', '68', N'Xã Quảng Sơn'),
('24617', '68', N'Phường Đông Gia Nghĩa'),
('24620', '68', N'Xã Quảng Hòa'),
('24631', '68', N'Xã Quảng Khê'),
('24637', '68', N'Xã Tà Đùng'),
('24640', '68', N'Xã Cư Jút'),
('24646', '68', N'Xã Đắk Wil'),
('24649', '68', N'Xã Nam Dong'),
('24664', '68', N'Xã Đức Lập'),
('24670', '68', N'Xã Đắk Mil'),
('24678', '68', N'Xã Đắk Sắk'),
('24682', '68', N'Xã Thuận An'),
('24688', '68', N'Xã Krông Nô'),
('24697', '68', N'Xã Nam Đà'),
('24703', '68', N'Xã Nâm Nung'),
('24712', '68', N'Xã Quảng Phú'),
('24717', '68', N'Xã Đức An'),
('24718', '68', N'Xã Đắk Song'),
('24722', '68', N'Xã Thuận Hạnh'),
('24730', '68', N'Xã Trường Xuân'),
('24733', '68', N'Xã Kiến Đức'),
('24736', '68', N'Xã Quảng Trực'),
('24739', '68', N'Xã Tuy Đức'),
('24748', '68', N'Xã Quảng Tân'),
('24751', '68', N'Xã Nhân Cơ'),
('24760', '68', N'Xã Quảng Tín'),
('24778', '68', N'Phường Lâm Viên - Đà Lạt'),
('24781', '68', N'Phường Xuân Hương - Đà Lạt'),
('24787', '68', N'Phường Cam Ly - Đà Lạt'),
('24805', '68', N'Phường Xuân Trường - Đà Lạt'),
('24820', '68', N'Phường 2 Bảo Lộc'),
('24823', '68', N'Phường 1 Bảo Lộc'),
('24829', '68', N'Phường B''Lao'),
('24841', '68', N'Phường 3 Bảo Lộc'),
('24846', '68', N'Phường Lang Biang - Đà Lạt'),
('24848', '68', N'Xã Lạc Dương'),
('24853', '68', N'Xã Đam Rông 4'),
('24868', '68', N'Xã Nam Ban Lâm Hà'),
('24871', '68', N'Xã Đinh Văn Lâm Hà'),
('24875', '68', N'Xã Đam Rông 3'),
('24877', '68', N'Xã Đam Rông 2'),
('24883', '68', N'Xã Nam Hà Lâm Hà'),
('24886', '68', N'Xã Đam Rông 1'),
('24895', '68', N'Xã Phú Sơn Lâm Hà'),
('24907', '68', N'Xã Phúc Thọ Lâm Hà'),
('24916', '68', N'Xã Tân Hà Lâm Hà'),
('24931', '68', N'Xã Đơn Dương'),
('24934', '68', N'Xã D''Ran'),
('24943', '68', N'Xã Ka Đô'),
('24955', '68', N'Xã Quảng Lập'),
('24958', '68', N'Xã Đức Trọng'),
('24967', '68', N'Xã Hiệp Thạnh'),
('24976', '68', N'Xã Tân Hội'),
('24985', '68', N'Xã Ninh Gia'),
('24988', '68', N'Xã Tà Năng'),
('24991', '68', N'Xã Tà Hine'),
('25000', '68', N'Xã Di Linh'),
('25007', '68', N'Xã Đinh Trang Thượng'),
('25015', '68', N'Xã Gia Hiệp'),
('25018', '68', N'Xã Bảo Thuận'),
('25036', '68', N'Xã Hòa Ninh'),
('25042', '68', N'Xã Hòa Bắc'),
('25051', '68', N'Xã Sơn Điền'),
('25054', '68', N'Xã Bảo Lâm 1'),
('25057', '68', N'Xã Bảo Lâm 5'),
('25063', '68', N'Xã Bảo Lâm 4'),
('25084', '68', N'Xã Bảo Lâm 2'),
('25093', '68', N'Xã Bảo Lâm 3'),
('25099', '68', N'Xã Đạ Huoai'),
('25105', '68', N'Xã Đạ Huoai 2'),
('25114', '68', N'Xã Đạ Huoai 3'),
('25126', '68', N'Xã Đạ Tẻh'),
('25135', '68', N'Xã Đạ Tẻh 3'),
('25138', '68', N'Xã Đạ Tẻh 2'),
('25159', '68', N'Xã Cát Tiên'),
('25162', '68', N'Xã Cát Tiên 3'),
('25180', '68', N'Xã Cát Tiên 2'),
('25195', '75', N'Phường Bình Phước'),
('25210', '75', N'Phường Đồng Xoài'),
('25217', '75', N'Phường Phước Long'),
('25220', '75', N'Phường Phước Bình'),
('25222', '75', N'Xã Bù Gia Mập'),
('25225', '75', N'Xã Đăk Ơ'),
('25231', '75', N'Xã Đa Kia'),
('25246', '75', N'Xã Bình Tân'),
('25252', '75', N'Xã Phú Riềng'),
('25255', '75', N'Xã Long Hà'),
('25261', '75', N'Xã Phú Trung'),
('25267', '75', N'Xã Phú Nghĩa'),
('25270', '75', N'Xã Lộc Ninh'),
('25279', '75', N'Xã Lộc Tấn'),
('25280', '75', N'Xã Lộc Thạnh'),
('25292', '75', N'Xã Lộc Quang'),
('25294', '75', N'Xã Lộc Thành'),
('25303', '75', N'Xã Lộc Hưng'),
('25308', '75', N'Xã Thiện Hưng'),
('25309', '75', N'Xã Hưng Phước'),
('25318', '75', N'Xã Tân Tiến'),
('25326', '75', N'Phường Bình Long'),
('25333', '75', N'Phường An Lộc'),
('25345', '75', N'Xã Tân Hưng'),
('25349', '75', N'Xã Minh Đức'),
('25351', '75', N'Xã Tân Quan'),
('25357', '75', N'Xã Tân Khai'),
('25363', '75', N'Xã Đồng Phú'),
('25378', '75', N'Xã Tân Lợi'),
('25387', '75', N'Xã Thuận Lợi'),
('25390', '75', N'Xã Đồng Tâm'),
('25396', '75', N'Xã Bù Đăng'),
('25399', '75', N'Xã Đak Nhau')
) AS src ([Code], [ProvinceCode], [Name])
INNER JOIN [dbo].[VnProvince2025] p ON p.[Code] = src.[ProvinceCode]
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[VnWard2025] w WHERE w.[Code] = src.[Code]);
GO

-- Thêm mới: Chèn Phường/Xã/Đặc khu mới vào đúng Tỉnh/Thành phố theo mã hành chính.
INSERT INTO [dbo].[VnWard2025] ([ProvinceId], [Code], [Name])
SELECT p.[Id], src.[Code], src.[Name]
FROM (VALUES
('25402', '75', N'Xã Thọ Sơn'),
('25405', '75', N'Xã Bom Bo'),
('25417', '75', N'Xã Nghĩa Trung'),
('25420', '75', N'Xã Phước Sơn'),
('25432', '75', N'Phường Chơn Thành'),
('25441', '75', N'Phường Minh Hưng'),
('25450', '75', N'Xã Nha Bích'),
('25993', '75', N'Phường Trảng Dài'),
('26005', '75', N'Phường Hố Nai'),
('26017', '75', N'Phường Tam Hiệp'),
('26020', '75', N'Phường Long Bình'),
('26041', '75', N'Phường Trấn Biên'),
('26068', '75', N'Phường Biên Hòa'),
('26080', '75', N'Phường Long Khánh'),
('26089', '75', N'Phường Bình Lộc'),
('26098', '75', N'Phường Bảo Vinh'),
('26104', '75', N'Phường Xuân Lập'),
('26113', '75', N'Phường Hàng Gòn'),
('26116', '75', N'Xã Tân Phú'),
('26119', '75', N'Xã Đak Lua'),
('26122', '75', N'Xã Nam Cát Tiên'),
('26134', '75', N'Xã Tà Lài'),
('26158', '75', N'Xã Phú Lâm'),
('26170', '75', N'Xã Trị An'),
('26173', '75', N'Xã Phú Lý'),
('26179', '75', N'Xã Tân An'),
('26188', '75', N'Phường Tân Triều'),
('26206', '75', N'Xã Định Quán'),
('26209', '75', N'Xã Thanh Sơn'),
('26215', '75', N'Xã Phú Vinh'),
('26221', '75', N'Xã Phú Hòa'),
('26227', '75', N'Xã La Ngà'),
('26248', '75', N'Xã Trảng Bom'),
('26254', '75', N'Xã Bàu Hàm'),
('26278', '75', N'Xã Bình Minh'),
('26281', '75', N'Xã Hưng Thịnh'),
('26296', '75', N'Xã An Viễn'),
('26299', '75', N'Xã Thống Nhất'),
('26311', '75', N'Xã Gia Kiệm'),
('26326', '75', N'Xã Dầu Giây'),
('26332', '75', N'Xã Xuân Quế'),
('26341', '75', N'Xã Cẩm Mỹ'),
('26347', '75', N'Xã Xuân Đường'),
('26359', '75', N'Xã Xuân Đông'),
('26362', '75', N'Xã Sông Ray'),
('26368', '75', N'Xã Long Thành'),
('26374', '75', N'Phường Tam Phước'),
('26377', '75', N'Phường Phước Tân'),
('26380', '75', N'Phường Long Hưng'),
('26383', '75', N'Xã An Phước'),
('26389', '75', N'Xã Bình An'),
('26413', '75', N'Xã Long Phước'),
('26422', '75', N'Xã Phước Thái'),
('26425', '75', N'Xã Xuân Lộc'),
('26428', '75', N'Xã Xuân Bắc'),
('26434', '75', N'Xã Xuân Thành'),
('26446', '75', N'Xã Xuân Hòa'),
('26458', '75', N'Xã Xuân Phú'),
('26461', '75', N'Xã Xuân Định'),
('26485', '75', N'Xã Nhơn Trạch'),
('26491', '75', N'Xã Đại Phước'),
('26503', '75', N'Xã Phước An'),
('25747', '79', N'Phường Thủ Dầu Một'),
('25750', '79', N'Phường Phú Lợi'),
('25760', '79', N'Phường Bình Dương'),
('25768', '79', N'Phường Phú An'),
('25771', '79', N'Phường Chánh Hiệp'),
('25777', '79', N'Xã Dầu Tiếng'),
('25780', '79', N'Xã Minh Thạnh'),
('25792', '79', N'Xã Long Hòa'),
('25807', '79', N'Xã Thanh An'),
('25813', '79', N'Phường Bến Cát'),
('25819', '79', N'Xã Trừ Văn Thố'),
('25822', '79', N'Xã Bàu Bàng'),
('25837', '79', N'Phường Chánh Phú Hòa'),
('25840', '79', N'Phường Long Nguyên'),
('25843', '79', N'Phường Tây Nam'),
('25846', '79', N'Phường Thới Hòa'),
('25849', '79', N'Phường Hòa Lợi'),
('25858', '79', N'Xã Phú Giáo'),
('25864', '79', N'Xã Phước Thành'),
('25867', '79', N'Xã An Long'),
('25882', '79', N'Xã Phước Hòa'),
('25888', '79', N'Phường Tân Uyên'),
('25891', '79', N'Phường Tân Khánh'),
('25906', '79', N'Xã Bắc Tân Uyên'),
('25909', '79', N'Xã Thường Tân'),
('25912', '79', N'Phường Vĩnh Tân'),
('25915', '79', N'Phường Bình Cơ'),
('25920', '79', N'Phường Tân Hiệp'),
('25942', '79', N'Phường Dĩ An'),
('25945', '79', N'Phường Tân Đông Hiệp'),
('25951', '79', N'Phường Đông Hòa'),
('25966', '79', N'Phường Lái Thiêu'),
('25969', '79', N'Phường Thuận Giao'),
('25975', '79', N'Phường An Phú'),
('25978', '79', N'Phường Thuận An'),
('25987', '79', N'Phường Bình Hòa'),
('26506', '79', N'Phường Vũng Tàu'),
('26526', '79', N'Phường Tam Thắng'),
('26536', '79', N'Phường Rạch Dừa'),
('26542', '79', N'Phường Phước Thắng'),
('26545', '79', N'Xã Long Sơn'),
('26560', '79', N'Phường Bà Rịa'),
('26566', '79', N'Phường Long Hương'),
('26572', '79', N'Phường Tam Long'),
('26575', '79', N'Xã Ngãi Giao'),
('26584', '79', N'Xã Xuân Sơn'),
('26590', '79', N'Xã Bình Giã'),
('26596', '79', N'Xã Châu Đức'),
('26608', '79', N'Xã Kim Long'),
('26617', '79', N'Xã Nghĩa Thành'),
('26620', '79', N'Xã Hồ Tràm'),
('26632', '79', N'Xã Xuyên Mộc'),
('26638', '79', N'Xã Bàu Lâm'),
('26641', '79', N'Xã Hòa Hội'),
('26647', '79', N'Xã Hòa Hiệp'),
('26656', '79', N'Xã Bình Châu'),
('26659', '79', N'Xã Long Điền'),
('26662', '79', N'Xã Long Hải'),
('26680', '79', N'Xã Đất Đỏ'),
('26686', '79', N'Xã Phước Hải'),
('26704', '79', N'Phường Phú Mỹ'),
('26710', '79', N'Phường Tân Hải'),
('26713', '79', N'Phường Tân Phước'),
('26725', '79', N'Phường Tân Thành'),
('26728', '79', N'Xã Châu Pha'),
('26732', '79', N'Đặc khu Côn Đảo'),
('26737', '79', N'Phường Tân Định'),
('26740', '79', N'Phường Sài Gòn'),
('26743', '79', N'Phường Bến Thành'),
('26758', '79', N'Phường Cầu Ông Lãnh'),
('26767', '79', N'Phường An Phú Đông'),
('26773', '79', N'Phường Thới An'),
('26782', '79', N'Phường Tân Thới Hiệp'),
('26785', '79', N'Phường Trung Mỹ Tây'),
('26791', '79', N'Phường Đông Hưng Thuận'),
('26800', '79', N'Phường Linh Xuân'),
('26803', '79', N'Phường Tam Bình'),
('26809', '79', N'Phường Hiệp Bình'),
('26824', '79', N'Phường Thủ Đức'),
('26833', '79', N'Phường Long Bình'),
('26842', '79', N'Phường Tăng Nhơn Phú'),
('26848', '79', N'Phường Phước Long'),
('26857', '79', N'Phường Long Phước'),
('26860', '79', N'Phường Long Trường'),
('26876', '79', N'Phường An Nhơn'),
('26878', '79', N'Phường An Hội Đông'),
('26882', '79', N'Phường An Hội Tây'),
('26884', '79', N'Phường Gò Vấp'),
('26890', '79', N'Phường Hạnh Thông'),
('26898', '79', N'Phường Thông Tây Hội'),
('26905', '79', N'Phường Bình Lợi Trung'),
('26911', '79', N'Phường Bình Quới'),
('26929', '79', N'Phường Bình Thạnh'),
('26944', '79', N'Phường Gia Định'),
('26956', '79', N'Phường Thạnh Mỹ Tây'),
('26968', '79', N'Phường Tân Sơn Nhất'),
('26977', '79', N'Phường Tân Sơn Hòa'),
('26983', '79', N'Phường Bảy Hiền'),
('26995', '79', N'Phường Tân Hòa'),
('27004', '79', N'Phường Tân Bình'),
('27007', '79', N'Phường Tân Sơn'),
('27013', '79', N'Phường Tây Thạnh'),
('27019', '79', N'Phường Tân Sơn Nhì'),
('27022', '79', N'Phường Phú Thọ Hòa'),
('27028', '79', N'Phường Phú Thạnh'),
('27031', '79', N'Phường Tân Phú'),
('27043', '79', N'Phường Đức Nhuận'),
('27058', '79', N'Phường Cầu Kiệu'),
('27073', '79', N'Phường Phú Nhuận'),
('27094', '79', N'Phường An Khánh'),
('27097', '79', N'Phường Bình Trưng'),
('27112', '79', N'Phường Cát Lái'),
('27139', '79', N'Phường Xuân Hòa'),
('27142', '79', N'Phường Nhiêu Lộc'),
('27154', '79', N'Phường Bàn Cờ'),
('27163', '79', N'Phường Hòa Hưng'),
('27169', '79', N'Phường Diên Hồng'),
('27190', '79', N'Phường Vườn Lài'),
('27211', '79', N'Phường Hòa Bình'),
('27226', '79', N'Phường Phú Thọ'),
('27232', '79', N'Phường Bình Thới'),
('27238', '79', N'Phường Minh Phụng'),
('27259', '79', N'Phường Xóm Chiếu'),
('27265', '79', N'Phường Khánh Hội'),
('27286', '79', N'Phường Vĩnh Hội'),
('27301', '79', N'Phường Chợ Quán'),
('27316', '79', N'Phường An Đông'),
('27343', '79', N'Phường Chợ Lớn'),
('27349', '79', N'Phường Phú Lâm'),
('27364', '79', N'Phường Bình Phú'),
('27367', '79', N'Phường Bình Tây'),
('27373', '79', N'Phường Bình Tiên'),
('27418', '79', N'Phường Chánh Hưng'),
('27424', '79', N'Phường Bình Đông'),
('27427', '79', N'Phường Phú Định'),
('27439', '79', N'Phường Bình Hưng Hòa'),
('27442', '79', N'Phường Bình Tân'),
('27448', '79', N'Phường Bình Trị Đông'),
('27457', '79', N'Phường Tân Tạo'),
('27460', '79', N'Phường An Lạc'),
('27475', '79', N'Phường Tân Hưng'),
('27478', '79', N'Phường Tân Thuận'),
('27484', '79', N'Phường Phú Thuận'),
('27487', '79', N'Phường Tân Mỹ'),
('27496', '79', N'Xã Tân An Hội'),
('27508', '79', N'Xã An Nhơn Tây'),
('27511', '79', N'Xã Nhuận Đức'),
('27526', '79', N'Xã Thái Mỹ'),
('27541', '79', N'Xã Phú Hòa Đông'),
('27544', '79', N'Xã Bình Mỹ'),
('27553', '79', N'Xã Củ Chi'),
('27559', '79', N'Xã Hóc Môn'),
('27568', '79', N'Xã Đông Thạnh'),
('27577', '79', N'Xã Xuân Thới Sơn'),
('27592', '79', N'Xã Bà Điểm'),
('27595', '79', N'Xã Tân Nhựt'),
('27601', '79', N'Xã Vĩnh Lộc'),
('27604', '79', N'Xã Tân Vĩnh Lộc'),
('27610', '79', N'Xã Bình Lợi'),
('27619', '79', N'Xã Bình Hưng'),
('27628', '79', N'Xã Hưng Long'),
('27637', '79', N'Xã Bình Chánh'),
('27655', '79', N'Xã Nhà Bè'),
('27658', '79', N'Xã Hiệp Phước'),
('27664', '79', N'Xã Cần Giờ'),
('27667', '79', N'Xã Bình Khánh'),
('27673', '79', N'Xã An Thới Đông'),
('27676', '79', N'Xã Thạnh An'),
('25459', '80', N'Phường Tân Ninh'),
('25480', '80', N'Phường Bình Minh'),
('25486', '80', N'Xã Tân Biên'),
('25489', '80', N'Xã Tân Lập'),
('25498', '80', N'Xã Thạnh Bình'),
('25510', '80', N'Xã Trà Vong'),
('25516', '80', N'Xã Tân Châu'),
('25522', '80', N'Xã Tân Đông'),
('25525', '80', N'Xã Tân Hội'),
('25531', '80', N'Xã Tân Hòa'),
('25534', '80', N'Xã Tân Thành'),
('25549', '80', N'Xã Tân Phú'),
('25552', '80', N'Xã Dương Minh Châu'),
('25567', '80', N'Phường Ninh Thạnh'),
('25573', '80', N'Xã Cầu Khởi'),
('25579', '80', N'Xã Lộc Ninh'),
('25585', '80', N'Xã Châu Thành'),
('25588', '80', N'Xã Hảo Đước'),
('25591', '80', N'Xã Phước Vinh'),
('25606', '80', N'Xã Hòa Hội'),
('25621', '80', N'Xã Ninh Điền'),
('25630', '80', N'Phường Long Hoa'),
('25633', '80', N'Phường Thanh Điền'),
('25645', '80', N'Phường Hòa Thành'),
('25654', '80', N'Phường Gò Dầu'),
('25657', '80', N'Xã Thạnh Đức'),
('25663', '80', N'Xã Phước Thạnh'),
('25666', '80', N'Xã Truông Mít'),
('25672', '80', N'Phường Gia Lộc'),
('25681', '80', N'Xã Bến Cầu'),
('25684', '80', N'Xã Long Chữ'),
('25702', '80', N'Xã Long Thuận'),
('25708', '80', N'Phường Trảng Bàng'),
('25711', '80', N'Xã Hưng Thuận'),
('25729', '80', N'Xã Phước Chỉ'),
('25732', '80', N'Phường An Tịnh'),
('27694', '80', N'Phường Long An'),
('27712', '80', N'Phường Tân An'),
('27715', '80', N'Phường Khánh Hậu'),
('27721', '80', N'Xã Tân Hưng'),
('27727', '80', N'Xã Hưng Điền'),
('27736', '80', N'Xã Vĩnh Thạnh'),
('27748', '80', N'Xã Vĩnh Châu'),
('27757', '80', N'Xã Vĩnh Hưng'),
('27763', '80', N'Xã Khánh Hưng'),
('27775', '80', N'Xã Tuyên Bình'),
('27787', '80', N'Phường Kiến Tường'),
('27793', '80', N'Xã Bình Hiệp'),
('27811', '80', N'Xã Bình Hòa'),
('27817', '80', N'Xã Tuyên Thạnh'),
('27823', '80', N'Xã Mộc Hóa'),
('27826', '80', N'Xã Tân Thạnh'),
('27838', '80', N'Xã Nhơn Hòa Lập'),
('27841', '80', N'Xã Hậu Thạnh'),
('27856', '80', N'Xã Nhơn Ninh'),
('27865', '80', N'Xã Thạnh Hóa'),
('27868', '80', N'Xã Bình Thành'),
('27877', '80', N'Xã Thạnh Phước'),
('27889', '80', N'Xã Tân Tây'),
('27898', '80', N'Xã Đông Thành'),
('27907', '80', N'Xã Mỹ Quý'),
('27925', '80', N'Xã Đức Huệ'),
('27931', '80', N'Xã Hậu Nghĩa'),
('27937', '80', N'Xã Đức Hòa'),
('27943', '80', N'Xã An Ninh'),
('27952', '80', N'Xã Hiệp Hòa'),
('27964', '80', N'Xã Đức Lập'),
('27976', '80', N'Xã Mỹ Hạnh'),
('27979', '80', N'Xã Hòa Khánh'),
('27991', '80', N'Xã Bến Lức'),
('27994', '80', N'Xã Thạnh Lợi'),
('28003', '80', N'Xã Lương Hòa'),
('28015', '80', N'Xã Bình Đức'),
('28018', '80', N'Xã Mỹ Yên'),
('28036', '80', N'Xã Thủ Thừa'),
('28051', '80', N'Xã Mỹ Thạnh'),
('28066', '80', N'Xã Mỹ An'),
('28072', '80', N'Xã Tân Long'),
('28075', '80', N'Xã Tân Trụ'),
('28087', '80', N'Xã Nhựt Tảo'),
('28093', '80', N'Xã Vàm Cỏ'),
('28108', '80', N'Xã Cần Đước'),
('28114', '80', N'Xã Rạch Kiến'),
('28126', '80', N'Xã Long Cang'),
('28132', '80', N'Xã Mỹ Lệ'),
('28138', '80', N'Xã Tân Lân'),
('28144', '80', N'Xã Long Hựu'),
('28159', '80', N'Xã Cần Giuộc'),
('28165', '80', N'Xã Phước Lý'),
('28177', '80', N'Xã Mỹ Lộc'),
('28201', '80', N'Xã Phước Vĩnh Tây'),
('28207', '80', N'Xã Tân Tập'),
('28210', '80', N'Xã Tầm Vu'),
('28222', '80', N'Xã Vĩnh Công'),
('28225', '80', N'Xã Thuận Mỹ'),
('28243', '80', N'Xã An Lục Long'),
('28249', '82', N'Phường Đạo Thạnh'),
('28261', '82', N'Phường Mỹ Tho'),
('28270', '82', N'Phường Thới Sơn'),
('28273', '82', N'Phường Mỹ Phong'),
('28285', '82', N'Phường Trung An'),
('28297', '82', N'Phường Long Thuận'),
('28306', '82', N'Phường Gò Công'),
('28315', '82', N'Phường Bình Xuân'),
('28321', '82', N'Xã Tân Phước 1'),
('28327', '82', N'Xã Tân Phước 2'),
('28336', '82', N'Xã Hưng Thạnh'),
('28345', '82', N'Xã Tân Phước 3'),
('28360', '82', N'Xã Cái Bè'),
('28366', '82', N'Xã Hậu Mỹ'),
('28378', '82', N'Xã Mỹ Thiện'),
('28393', '82', N'Xã Hội Cư'),
('28405', '82', N'Xã Mỹ Đức Tây'),
('28414', '82', N'Xã Mỹ Lợi'),
('28426', '82', N'Xã Thanh Hưng'),
('28429', '82', N'Xã An Hữu'),
('28435', '82', N'Phường Mỹ Phước Tây'),
('28436', '82', N'Phường Thanh Hòa'),
('28439', '82', N'Phường Cai Lậy'),
('28444', '82', N'Xã Thạnh Phú'),
('28456', '82', N'Xã Mỹ Thành'),
('28468', '82', N'Xã Tân Phú'),
('28471', '82', N'Xã Bình Phú'),
('28477', '82', N'Phường Nhị Quý'),
('28501', '82', N'Xã Hiệp Đức'),
('28504', '82', N'Xã Long Tiên'),
('28516', '82', N'Xã Ngũ Hiệp'),
('28519', '82', N'Xã Châu Thành'),
('28525', '82', N'Xã Tân Hương'),
('28537', '82', N'Xã Long Hưng'),
('28543', '82', N'Xã Long Định'),
('28564', '82', N'Xã Bình Trưng'),
('28576', '82', N'Xã Vĩnh Kim'),
('28582', '82', N'Xã Kim Sơn'),
('28594', '82', N'Xã Chợ Gạo'),
('28603', '82', N'Xã Mỹ Tịnh An'),
('28615', '82', N'Xã Lương Hòa Lạc'),
('28627', '82', N'Xã Tân Thuận Bình'),
('28633', '82', N'Xã An Thạnh Thủy'),
('28648', '82', N'Xã Bình Ninh'),
('28651', '82', N'Xã Vĩnh Bình'),
('28660', '82', N'Xã Đồng Sơn'),
('28663', '82', N'Xã Phú Thành'),
('28678', '82', N'Xã Vĩnh Hựu'),
('28687', '82', N'Xã Long Bình'),
('28693', '82', N'Xã Tân Thới'),
('28696', '82', N'Xã Tân Phú Đông'),
('28702', '82', N'Xã Tân Hòa'),
('28720', '82', N'Xã Gia Thuận'),
('28723', '82', N'Xã Tân Đông'),
('28729', '82', N'Phường Sơn Qui'),
('28738', '82', N'Xã Tân Điền'),
('28747', '82', N'Xã Gò Công Đông'),
('29869', '82', N'Phường Cao Lãnh'),
('29884', '82', N'Phường Mỹ Ngãi'),
('29888', '82', N'Phường Mỹ Trà'),
('29905', '82', N'Phường Sa Đéc'),
('29926', '82', N'Xã Tân Hồng'),
('29929', '82', N'Xã Tân Hộ Cơ'),
('29938', '82', N'Xã Tân Thành'),
('29944', '82', N'Xã An Phước'),
('29954', '82', N'Phường An Bình'),
('29955', '82', N'Phường Hồng Ngự'),
('29971', '82', N'Xã Thường Phước'),
('29978', '82', N'Phường Thường Lạc'),
('29983', '82', N'Xã Long Khánh'),
('29992', '82', N'Xã Long Phú Thuận'),
('30001', '82', N'Xã Tràm Chim'),
('30010', '82', N'Xã Tam Nông'),
('30019', '82', N'Xã An Hòa'),
('30025', '82', N'Xã Phú Cường'),
('30028', '82', N'Xã An Long'),
('30034', '82', N'Xã Phú Thọ'),
('30037', '82', N'Xã Tháp Mười'),
('30043', '82', N'Xã Phương Thịnh'),
('30046', '82', N'Xã Trường Xuân'),
('30055', '82', N'Xã Mỹ Quí'),
('30061', '82', N'Xã Đốc Binh Kiều'),
('30073', '82', N'Xã Thanh Mỹ'),
('30076', '82', N'Xã Mỹ Thọ'),
('30085', '82', N'Xã Ba Sao'),
('30088', '82', N'Xã Phong Mỹ'),
('30112', '82', N'Xã Mỹ Hiệp'),
('30118', '82', N'Xã Bình Hàng Trung'),
('30130', '82', N'Xã Thanh Bình'),
('30154', '82', N'Xã Tân Long'),
('30157', '82', N'Xã Tân Thạnh'),
('30163', '82', N'Xã Bình Thành'),
('30169', '82', N'Xã Lấp Vò'),
('30178', '82', N'Xã Mỹ An Hưng'),
('30184', '82', N'Xã Tân Khánh Trung'),
('30208', '82', N'Xã Hòa Long'),
('30214', '82', N'Xã Tân Dương'),
('30226', '82', N'Xã Lai Vung'),
('30235', '82', N'Xã Phong Hòa'),
('30244', '82', N'Xã Phú Hựu'),
('30253', '82', N'Xã Tân Nhuận Đông'),
('30259', '82', N'Xã Tân Phú Trung'),
('28756', '86', N'Phường Phú Khương'),
('28777', '86', N'Phường An Hội'),
('28783', '86', N'Phường Sơn Đông'),
('28789', '86', N'Phường Bến Tre'),
('28807', '86', N'Xã Giao Long'),
('28810', '86', N'Xã Phú Túc'),
('28840', '86', N'Xã Tân Phú'),
('28858', '86', N'Phường Phú Tân'),
('28861', '86', N'Xã Tiên Thủy'),
('28870', '86', N'Xã Chợ Lách'),
('28879', '86', N'Xã Phú Phụng'),
('28894', '86', N'Xã Vĩnh Thành'),
('28901', '86', N'Xã Hưng Khánh Trung'),
('28903', '86', N'Xã Mỏ Cày'),
('28915', '86', N'Xã Phước Mỹ Trung'),
('28921', '86', N'Xã Tân Thành Bình'),
('28945', '86', N'Xã Đồng Khởi'),
('28948', '86', N'Xã Nhuận Phú Tân'),
('28957', '86', N'Xã An Định'),
('28969', '86', N'Xã Thành Thới'),
('28981', '86', N'Xã Hương Mỹ'),
('28984', '86', N'Xã Giồng Trôm'),
('28987', '86', N'Xã Lương Hòa'),
('28993', '86', N'Xã Lương Phú'),
('28996', '86', N'Xã Châu Hòa'),
('29020', '86', N'Xã Phước Long'),
('29029', '86', N'Xã Tân Hào'),
('29044', '86', N'Xã Hưng Nhượng'),
('29050', '86', N'Xã Bình Đại'),
('29062', '86', N'Xã Phú Thuận'),
('29077', '86', N'Xã Lộc Thuận'),
('29083', '86', N'Xã Châu Hưng'),
('29089', '86', N'Xã Thạnh Trị'),
('29104', '86', N'Xã Thạnh Phước'),
('29107', '86', N'Xã Thới Thuận'),
('29110', '86', N'Xã Ba Tri'),
('29122', '86', N'Xã Mỹ Chánh Hòa'),
('29125', '86', N'Xã Bảo Thạnh'),
('29137', '86', N'Xã Tân Xuân'),
('29143', '86', N'Xã An Ngãi Trung'),
('29158', '86', N'Xã An Hiệp'),
('29167', '86', N'Xã Tân Thủy'),
('29182', '86', N'Xã Thạnh Phú'),
('29191', '86', N'Xã Quới Điền'),
('29194', '86', N'Xã Đại Điền'),
('29221', '86', N'Xã Thạnh Hải'),
('29224', '86', N'Xã An Qui'),
('29227', '86', N'Xã Thạnh Phong'),
('29242', '86', N'Phường Trà Vinh'),
('29254', '86', N'Phường Nguyệt Hóa'),
('29263', '86', N'Phường Long Đức'),
('29266', '86', N'Xã Càng Long'),
('29275', '86', N'Xã An Trường'),
('29278', '86', N'Xã Tân An'),
('29287', '86', N'Xã Bình Phú'),
('29302', '86', N'Xã Nhị Long'),
('29308', '86', N'Xã Cầu Kè'),
('29317', '86', N'Xã An Phú Tân'),
('29329', '86', N'Xã Phong Thạnh'),
('29335', '86', N'Xã Tam Ngãi'),
('29341', '86', N'Xã Tiểu Cần'),
('29362', '86', N'Xã Hùng Hòa'),
('29365', '86', N'Xã Tập Ngãi'),
('29371', '86', N'Xã Tân Hòa'),
('29374', '86', N'Xã Châu Thành'),
('29386', '86', N'Xã Song Lộc'),
('29398', '86', N'Phường Hòa Thuận'),
('29407', '86', N'Xã Hưng Mỹ'),
('29410', '86', N'Xã Hòa Minh'),
('29413', '86', N'Xã Long Hòa'),
('29416', '86', N'Xã Cầu Ngang'),
('29419', '86', N'Xã Mỹ Long')
) AS src ([Code], [ProvinceCode], [Name])
INNER JOIN [dbo].[VnProvince2025] p ON p.[Code] = src.[ProvinceCode]
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[VnWard2025] w WHERE w.[Code] = src.[Code]);
GO

-- Thêm mới: Chèn Phường/Xã/Đặc khu mới vào đúng Tỉnh/Thành phố theo mã hành chính.
INSERT INTO [dbo].[VnWard2025] ([ProvinceId], [Code], [Name])
SELECT p.[Id], src.[Code], src.[Name]
FROM (VALUES
('29431', '86', N'Xã Vinh Kim'),
('29446', '86', N'Xã Nhị Trường'),
('29455', '86', N'Xã Hiệp Mỹ'),
('29461', '86', N'Xã Trà Cú'),
('29467', '86', N'Xã Tập Sơn'),
('29476', '86', N'Xã Lưu Nghiệp Anh'),
('29489', '86', N'Xã Hàm Giang'),
('29491', '86', N'Xã Đại An'),
('29497', '86', N'Xã Đôn Châu'),
('29506', '86', N'Xã Long Hiệp'),
('29512', '86', N'Phường Duyên Hải'),
('29513', '86', N'Xã Long Thành'),
('29516', '86', N'Phường Trường Long Hòa'),
('29518', '86', N'Xã Long Hữu'),
('29530', '86', N'Xã Ngũ Lạc'),
('29533', '86', N'Xã Long Vĩnh'),
('29536', '86', N'Xã Đông Hải'),
('29551', '86', N'Phường Long Châu'),
('29557', '86', N'Phường Phước Hậu'),
('29566', '86', N'Phường Tân Ngãi'),
('29584', '86', N'Xã An Bình'),
('29590', '86', N'Phường Thanh Đức'),
('29593', '86', N'Phường Tân Hạnh'),
('29602', '86', N'Xã Long Hồ'),
('29611', '86', N'Xã Phú Quới'),
('29623', '86', N'Xã Nhơn Phú'),
('29638', '86', N'Xã Bình Phước'),
('29641', '86', N'Xã Cái Nhum'),
('29653', '86', N'Xã Tân Long Hội'),
('29659', '86', N'Xã Trung Thành'),
('29668', '86', N'Xã Quới An'),
('29677', '86', N'Xã Quới Thiện'),
('29683', '86', N'Xã Trung Hiệp'),
('29698', '86', N'Xã Trung Ngãi'),
('29701', '86', N'Xã Hiếu Phụng'),
('29713', '86', N'Xã Hiếu Thành'),
('29719', '86', N'Xã Tam Bình'),
('29728', '86', N'Xã Cái Ngang'),
('29734', '86', N'Xã Hòa Hiệp'),
('29740', '86', N'Xã Song Phú'),
('29767', '86', N'Xã Ngãi Tứ'),
('29770', '86', N'Phường Cái Vồn'),
('29771', '86', N'Phường Bình Minh'),
('29785', '86', N'Xã Tân Lược'),
('29788', '86', N'Xã Mỹ Thuận'),
('29800', '86', N'Xã Tân Quới'),
('29812', '86', N'Phường Đông Thành'),
('29821', '86', N'Xã Trà Ôn'),
('29830', '86', N'Xã Hòa Bình'),
('29836', '86', N'Xã Trà Côn'),
('29845', '86', N'Xã Vĩnh Xuân'),
('29857', '86', N'Xã Lục Sĩ Thành'),
('30292', '91', N'Phường Bình Đức'),
('30301', '91', N'Phường Mỹ Thới'),
('30307', '91', N'Phường Long Xuyên'),
('30313', '91', N'Xã Mỹ Hòa Hưng'),
('30316', '91', N'Phường Châu Đốc'),
('30325', '91', N'Phường Vĩnh Tế'),
('30337', '91', N'Xã An Phú'),
('30341', '91', N'Xã Khánh Bình'),
('30346', '91', N'Xã Nhơn Hội'),
('30352', '91', N'Xã Phú Hữu'),
('30367', '91', N'Xã Vĩnh Hậu'),
('30376', '91', N'Phường Tân Châu'),
('30377', '91', N'Phường Long Phú'),
('30385', '91', N'Xã Vĩnh Xương'),
('30388', '91', N'Xã Tân An'),
('30403', '91', N'Xã Châu Phong'),
('30406', '91', N'Xã Phú Tân'),
('30409', '91', N'Xã Chợ Vàm'),
('30421', '91', N'Xã Phú Lâm'),
('30430', '91', N'Xã Hòa Lạc'),
('30436', '91', N'Xã Phú An'),
('30445', '91', N'Xã Bình Thạnh Đông'),
('30463', '91', N'Xã Châu Phú'),
('30469', '91', N'Xã Mỹ Đức'),
('30478', '91', N'Xã Vĩnh Thạnh Trung'),
('30481', '91', N'Xã Thạnh Mỹ Tây'),
('30487', '91', N'Xã Bình Mỹ'),
('30502', '91', N'Phường Thới Sơn'),
('30505', '91', N'Phường Chi Lăng'),
('30520', '91', N'Phường Tịnh Biên'),
('30526', '91', N'Xã An Cư'),
('30538', '91', N'Xã Núi Cấm'),
('30544', '91', N'Xã Tri Tôn'),
('30547', '91', N'Xã Ba Chúc'),
('30568', '91', N'Xã Vĩnh Gia'),
('30577', '91', N'Xã Ô Lâm'),
('30580', '91', N'Xã Cô Tô'),
('30589', '91', N'Xã An Châu'),
('30595', '91', N'Xã Cần Đăng'),
('30604', '91', N'Xã Vĩnh An'),
('30607', '91', N'Xã Bình Hòa'),
('30619', '91', N'Xã Vĩnh Hanh'),
('30628', '91', N'Xã Chợ Mới'),
('30631', '91', N'Xã Long Điền'),
('30643', '91', N'Xã Cù Lao Giêng'),
('30658', '91', N'Xã Nhơn Mỹ'),
('30664', '91', N'Xã Long Kiến'),
('30673', '91', N'Xã Hội An'),
('30682', '91', N'Xã Thoại Sơn'),
('30685', '91', N'Xã Phú Hòa'),
('30688', '91', N'Xã Óc Eo'),
('30691', '91', N'Xã Tây Phú'),
('30697', '91', N'Xã Vĩnh Trạch'),
('30709', '91', N'Xã Định Mỹ'),
('30742', '91', N'Phường Rạch Giá'),
('30760', '91', N'Phường Vĩnh Thông'),
('30766', '91', N'Phường Tô Châu'),
('30769', '91', N'Phường Hà Tiên'),
('30781', '91', N'Xã Tiên Hải'),
('30787', '91', N'Xã Kiên Lương'),
('30790', '91', N'Xã Hòa Điền'),
('30793', '91', N'Xã Vĩnh Điều'),
('30796', '91', N'Xã Giang Thành'),
('30811', '91', N'Xã Sơn Hải'),
('30814', '91', N'Xã Hòn Nghệ'),
('30817', '91', N'Xã Hòn Đất'),
('30823', '91', N'Xã Bình Sơn'),
('30826', '91', N'Xã Bình Giang'),
('30835', '91', N'Xã Sơn Kiên'),
('30838', '91', N'Xã Mỹ Thuận'),
('30850', '91', N'Xã Tân Hiệp'),
('30856', '91', N'Xã Tân Hội'),
('30874', '91', N'Xã Thạnh Đông'),
('30880', '91', N'Xã Châu Thành'),
('30886', '91', N'Xã Thạnh Lộc'),
('30898', '91', N'Xã Bình An'),
('30904', '91', N'Xã Giồng Riềng'),
('30910', '91', N'Xã Thạnh Hưng'),
('30928', '91', N'Xã Ngọc Chúc'),
('30934', '91', N'Xã Hòa Hưng'),
('30943', '91', N'Xã Long Thạnh'),
('30949', '91', N'Xã Hòa Thuận'),
('30952', '91', N'Xã Gò Quao'),
('30958', '91', N'Xã Định Hòa'),
('30970', '91', N'Xã Vĩnh Hòa Hưng'),
('30982', '91', N'Xã Vĩnh Tuy'),
('30985', '91', N'Xã An Biên'),
('30988', '91', N'Xã Tây Yên'),
('31006', '91', N'Xã Đông Thái'),
('31012', '91', N'Xã Vĩnh Hòa'),
('31018', '91', N'Xã An Minh'),
('31024', '91', N'Xã Đông Hòa'),
('31027', '91', N'Xã U Minh Thượng'),
('31031', '91', N'Xã Tân Thạnh'),
('31036', '91', N'Xã Đông Hưng'),
('31042', '91', N'Xã Vân Khánh'),
('31051', '91', N'Xã Vĩnh Phong'),
('31064', '91', N'Xã Vĩnh Bình'),
('31069', '91', N'Xã Vĩnh Thuận'),
('31078', '91', N'Đặc khu Phú Quốc'),
('31105', '91', N'Đặc khu Thổ Châu'),
('31108', '91', N'Đặc khu Kiên Hải'),
('31120', '92', N'Phường Cái Khế'),
('31135', '92', N'Phường Ninh Kiều'),
('31147', '92', N'Phường Tân An'),
('31150', '92', N'Phường An Bình'),
('31153', '92', N'Phường Ô Môn'),
('31157', '92', N'Phường Thới Long'),
('31162', '92', N'Phường Phước Thới'),
('31168', '92', N'Phường Bình Thủy'),
('31174', '92', N'Phường Thới An Đông'),
('31183', '92', N'Phường Long Tuyền'),
('31186', '92', N'Phường Cái Răng'),
('31201', '92', N'Phường Hưng Phú'),
('31207', '92', N'Phường Thốt Nốt'),
('31213', '92', N'Phường Tân Lộc'),
('31217', '92', N'Phường Trung Nhứt'),
('31228', '92', N'Phường Thuận Hưng'),
('31231', '92', N'Xã Thạnh An'),
('31232', '92', N'Xã Vĩnh Thạnh'),
('31237', '92', N'Xã Vĩnh Trinh'),
('31246', '92', N'Xã Thạnh Quới'),
('31249', '92', N'Xã Thạnh Phú'),
('31255', '92', N'Xã Trung Hưng'),
('31258', '92', N'Xã Thới Lai'),
('31261', '92', N'Xã Cờ Đỏ'),
('31264', '92', N'Xã Thới Hưng'),
('31273', '92', N'Xã Đông Hiệp'),
('31282', '92', N'Xã Đông Thuận'),
('31288', '92', N'Xã Trường Thành'),
('31294', '92', N'Xã Trường Xuân'),
('31299', '92', N'Xã Phong Điền'),
('31309', '92', N'Xã Trường Long'),
('31315', '92', N'Xã Nhơn Ái'),
('31321', '92', N'Phường Vị Thanh'),
('31333', '92', N'Phường Vị Tân'),
('31338', '92', N'Xã Hỏa Lựu'),
('31340', '92', N'Phường Ngã Bảy'),
('31342', '92', N'Xã Tân Hòa'),
('31348', '92', N'Xã Trường Long Tây'),
('31360', '92', N'Xã Thạnh Xuân'),
('31366', '92', N'Xã Châu Thành'),
('31369', '92', N'Xã Đông Phước'),
('31378', '92', N'Xã Phú Hữu'),
('31393', '92', N'Xã Hòa An'),
('31396', '92', N'Xã Hiệp Hưng'),
('31399', '92', N'Xã Tân Bình'),
('31408', '92', N'Xã Thạnh Hòa'),
('31411', '92', N'Phường Đại Thành'),
('31420', '92', N'Xã Phụng Hiệp'),
('31426', '92', N'Xã Phương Bình'),
('31432', '92', N'Xã Tân Phước Hưng'),
('31441', '92', N'Xã Vị Thủy'),
('31453', '92', N'Xã Vĩnh Thuận Đông'),
('31459', '92', N'Xã Vĩnh Tường'),
('31465', '92', N'Xã Vị Thanh 1'),
('31471', '92', N'Phường Long Mỹ'),
('31473', '92', N'Phường Long Bình'),
('31480', '92', N'Phường Long Phú 1'),
('31489', '92', N'Xã Vĩnh Viễn'),
('31492', '92', N'Xã Lương Tâm'),
('31495', '92', N'Xã Xà Phiên'),
('31507', '92', N'Phường Sóc Trăng'),
('31510', '92', N'Phường Phú Lợi'),
('31528', '92', N'Xã Kế Sách'),
('31531', '92', N'Xã An Lạc Thôn'),
('31537', '92', N'Xã Phong Nẫm'),
('31540', '92', N'Xã Thới An Hội'),
('31552', '92', N'Xã Nhơn Mỹ'),
('31561', '92', N'Xã Đại Hải'),
('31567', '92', N'Xã Mỹ Tú'),
('31569', '92', N'Xã Phú Tâm'),
('31570', '92', N'Xã Hồ Đắc Kiện'),
('31579', '92', N'Xã Long Hưng'),
('31582', '92', N'Xã Thuận Hòa'),
('31591', '92', N'Xã Mỹ Hương'),
('31594', '92', N'Xã An Ninh'),
('31603', '92', N'Xã Mỹ Phước'),
('31615', '92', N'Xã An Thạnh'),
('31633', '92', N'Xã Cù Lao Dung'),
('31639', '92', N'Xã Long Phú'),
('31645', '92', N'Xã Đại Ngãi'),
('31654', '92', N'Xã Trường Khánh'),
('31666', '92', N'Xã Tân Thạnh'),
('31673', '92', N'Xã Trần Đề'),
('31675', '92', N'Xã Liêu Tú'),
('31679', '92', N'Xã Lịch Hội Thượng'),
('31684', '92', N'Phường Mỹ Xuyên'),
('31687', '92', N'Xã Tài Văn'),
('31699', '92', N'Xã Thạnh Thới An'),
('31708', '92', N'Xã Nhu Gia'),
('31717', '92', N'Xã Hòa Tú'),
('31723', '92', N'Xã Ngọc Tố'),
('31726', '92', N'Xã Gia Hòa'),
('31732', '92', N'Phường Ngã Năm'),
('31741', '92', N'Xã Tân Long'),
('31753', '92', N'Phường Mỹ Quới'),
('31756', '92', N'Xã Phú Lộc'),
('31759', '92', N'Xã Lâm Tân'),
('31777', '92', N'Xã Vĩnh Lợi'),
('31783', '92', N'Phường Vĩnh Châu'),
('31789', '92', N'Phường Khánh Hòa'),
('31795', '92', N'Xã Vĩnh Hải'),
('31804', '92', N'Phường Vĩnh Phước'),
('31810', '92', N'Xã Lai Hòa'),
('31825', '96', N'Phường Bạc Liêu'),
('31834', '96', N'Phường Vĩnh Trạch'),
('31840', '96', N'Phường Hiệp Thành'),
('31843', '96', N'Xã Hồng Dân'),
('31849', '96', N'Xã Ninh Quới'),
('31858', '96', N'Xã Vĩnh Lộc'),
('31864', '96', N'Xã Ninh Thạnh Lợi'),
('31867', '96', N'Xã Phước Long'),
('31876', '96', N'Xã Vĩnh Phước'),
('31882', '96', N'Xã Vĩnh Thanh'),
('31885', '96', N'Xã Phong Hiệp'),
('31891', '96', N'Xã Hòa Bình'),
('31894', '96', N'Xã Châu Thới'),
('31900', '96', N'Xã Vĩnh Lợi'),
('31906', '96', N'Xã Hưng Hội'),
('31918', '96', N'Xã Vĩnh Mỹ'),
('31927', '96', N'Xã Vĩnh Hậu'),
('31942', '96', N'Phường Giá Rai'),
('31951', '96', N'Phường Láng Tròn'),
('31957', '96', N'Xã Phong Thạnh'),
('31972', '96', N'Xã Gành Hào'),
('31975', '96', N'Xã Đông Hải'),
('31985', '96', N'Xã Long Điền'),
('31988', '96', N'Xã An Trạch'),
('31993', '96', N'Xã Định Thành'),
('32002', '96', N'Phường An Xuyên'),
('32014', '96', N'Phường Lý Văn Lâm'),
('32025', '96', N'Phường Tân Thành'),
('32041', '96', N'Phường Hòa Thành'),
('32044', '96', N'Xã Nguyễn Phích'),
('32047', '96', N'Xã U Minh'),
('32059', '96', N'Xã Khánh An'),
('32062', '96', N'Xã Khánh Lâm'),
('32065', '96', N'Xã Thới Bình'),
('32069', '96', N'Xã Biển Bạch'),
('32071', '96', N'Xã Trí Phải'),
('32083', '96', N'Xã Tân Lộc'),
('32092', '96', N'Xã Hồ Thị Kỷ'),
('32095', '96', N'Xã Trần Văn Thời'),
('32098', '96', N'Xã Sông Đốc'),
('32104', '96', N'Xã Đá Bạc'),
('32110', '96', N'Xã Khánh Bình'),
('32119', '96', N'Xã Khánh Hưng'),
('32128', '96', N'Xã Cái Nước'),
('32134', '96', N'Xã Lương Thế Trân'),
('32137', '96', N'Xã Tân Hưng'),
('32140', '96', N'Xã Hưng Mỹ'),
('32152', '96', N'Xã Đầm Dơi'),
('32155', '96', N'Xã Tạ An Khương'),
('32161', '96', N'Xã Trần Phán'),
('32167', '96', N'Xã Tân Thuận'),
('32182', '96', N'Xã Quách Phẩm'),
('32185', '96', N'Xã Thanh Tùng'),
('32188', '96', N'Xã Tân Tiến'),
('32191', '96', N'Xã Năm Căn'),
('32201', '96', N'Xã Đất Mới'),
('32206', '96', N'Xã Tam Giang'),
('32212', '96', N'Xã Cái Đôi Vàm'),
('32214', '96', N'Xã Phú Mỹ'),
('32218', '96', N'Xã Phú Tân'),
('32227', '96', N'Xã Nguyễn Việt Khái'),
('32236', '96', N'Xã Tân Ân'),
('32244', '96', N'Xã Phan Ngọc Hiển'),
('32248', '96', N'Xã Đất Mũi')
) AS src ([Code], [ProvinceCode], [Name])
INNER JOIN [dbo].[VnProvince2025] p ON p.[Code] = src.[ProvinceCode]
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[VnWard2025] w WHERE w.[Code] = src.[Code]);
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

-- Sửa: View 1 hiển thị địa chỉ theo cả mô hình mới 2 cấp và mô hình cũ 3 cấp.
-- Sửa: Hiển thị cả địa chỉ 2 cấp mới và địa chỉ 3 cấp cũ; địa chỉ cũ giữ nguyên nội dung để người dùng đối chiếu.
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
    -- Sửa: Các cột cũ chỉ trả tham chiếu cũ; WardId là NULL đối với địa chỉ mới.
    w.[Id]           AS [WardId],
    w.[Code]         AS [WardCode],
    COALESCE(nw.[Name], w.[Name], N'') AS [WardName],
    ISNULL(d.[Id], 0) AS [DistrictId],
    d.[Code]         AS [DistrictCode],
    ISNULL(d.[Name], N'') AS [DistrictName],
    ISNULL(p.[Id], 0) AS [ProvinceId],
    COALESCE(np.[Code], p.[Code]) AS [ProvinceCode],
    COALESCE(np.[Name], p.[Name], N'') AS [ProvinceName],
    CASE WHEN a.[Ward2025Id] IS NOT NULL
        THEN CONCAT(a.[StreetAddress], N', ', nw.[Name], N', ', np.[Name])
        ELSE CONCAT(a.[StreetAddress], N', ', w.[Name], N', ', d.[Name], N', ', p.[Name])
    END              AS [FullAddress],
    a.[IsPrimary],
    a.[CreateTime],
    -- Thêm mới: Trả mã Phường/Xã và Tỉnh/Thành phố theo mô hình 2 cấp.
    a.[Ward2025Id],
    np.[Id]          AS [Province2025Id],
    CAST(CASE WHEN a.[Ward2025Id] IS NULL THEN 1 ELSE 0 END AS BIT) AS [IsLegacy]
FROM [dbo].[EmployeeAddress] a
INNER JOIN [dbo].[EmployeeInformation] e ON e.[Id] = a.[IdEmployee]
-- Sửa: Dùng LEFT JOIN để địa chỉ của cả hai mô hình đều được giữ trong kết quả.
LEFT JOIN [dbo].[VnWard] w       ON w.[Id] = a.[WardId]
LEFT JOIN [dbo].[VnDistrict] d   ON d.[Id] = w.[DistrictId]
LEFT JOIN [dbo].[VnProvince] p   ON p.[Id] = d.[ProvinceId]
LEFT JOIN [dbo].[VnWard2025] nw  ON nw.[Id] = a.[Ward2025Id]
LEFT JOIN [dbo].[VnProvince2025] np ON np.[Id] = nw.[ProvinceId];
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

-- ============================================================================
-- Thêm mới: Phần liên kết máy chấm công, nhập nhật ký chấm công, Wi-Fi nội bộ và phiên QR (đăng nhập & chấm công)
-- ============================================================================

-- Thêm mới: Bảng [AttendanceDevice] lưu cấu hình máy chấm công theo từng công ty (ZKTeco TCP 4370 / nhập file).
IF OBJECT_ID(N'[dbo].[AttendanceDevice]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[AttendanceDevice] (
        [Id]                  VARCHAR(20)   NOT NULL,
        [CompanyId]           VARCHAR(50)   NOT NULL CONSTRAINT [DF_AttDev_Company] DEFAULT ('CMP_A'),
        [DeviceCode]          VARCHAR(30)   NOT NULL,
        [DeviceName]          NVARCHAR(120) NOT NULL,
        [Protocol]            VARCHAR(20)   NOT NULL CONSTRAINT [DF_AttDev_Protocol] DEFAULT ('ZKTeco')
                              CONSTRAINT [CK_AttDev_Protocol] CHECK ([Protocol] IN ('ZKTeco', 'FileImport')),
        [IpAddress]           VARCHAR(64)   NULL,
        [Port]                INT           NOT NULL CONSTRAINT [DF_AttDev_Port] DEFAULT (4370),
        [SerialNumber]        VARCHAR(64)   NULL,
        [Location]            NVARCHAR(200) NULL,
        [CommKey]             INT           NOT NULL CONSTRAINT [DF_AttDev_CommKey] DEFAULT (0),
        [SyncIntervalMinutes] INT           NOT NULL CONSTRAINT [DF_AttDev_SyncInt] DEFAULT (30),
        [AutoSyncEnabled]     BIT           NOT NULL CONSTRAINT [DF_AttDev_AutoSync] DEFAULT (0),
        [IsActive]            BIT           NOT NULL CONSTRAINT [DF_AttDev_IsActive] DEFAULT (1),
        [LastSyncAt]          DATETIME2(0)  NULL,
        [LastSyncStatus]      VARCHAR(20)   NULL,
        [LastError]           NVARCHAR(500) NULL,
        [CreateTime]          DATETIME2(0)  NOT NULL CONSTRAINT [DF_AttDev_CreateTime] DEFAULT (SYSDATETIME()),
        [UpdateBy]            VARCHAR(50)   NULL,
        [UpdateTime]          DATETIME2(0)  NULL,
        [IsDeleted]           BIT           NOT NULL CONSTRAINT [DF_AttDev_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_AttendanceDevice] PRIMARY KEY CLUSTERED ([Id] ASC)
    );
END
GO

-- Thêm mới: Đảm bảo đầy đủ cột cho bảng [AttendanceDevice] khi nâng cấp CSDL cũ mà không làm mất dữ liệu.
EXEC #ContellationEnsureColumns @Table=N'AttendanceDevice', @Columns=N'[
{"column": "Id", "type": "VARCHAR(20)", "nullable": 0, "mode": "key"},
{"column": "CompanyId", "type": "VARCHAR(50)", "nullable": 0, "mode": "normal", "default": "(''CMP_A'')", "defaultName": "DF_AttDev_Company"},
{"column": "DeviceCode", "type": "VARCHAR(30)", "nullable": 0, "mode": "normal"},
{"column": "DeviceName", "type": "NVARCHAR(120)", "nullable": 0, "mode": "normal"},
{"column": "Protocol", "type": "VARCHAR(20)", "nullable": 0, "mode": "normal", "default": "(''ZKTeco'')", "defaultName": "DF_AttDev_Protocol", "check": "([Protocol] IN (''ZKTeco'', ''FileImport''))", "checkName": "CK_AttDev_Protocol"},
{"column": "IpAddress", "type": "VARCHAR(64)", "nullable": 1, "mode": "normal"},
{"column": "Port", "type": "INT", "nullable": 0, "mode": "normal", "default": "(4370)", "defaultName": "DF_AttDev_Port"},
{"column": "SerialNumber", "type": "VARCHAR(64)", "nullable": 1, "mode": "normal"},
{"column": "Location", "type": "NVARCHAR(200)", "nullable": 1, "mode": "normal"},
{"column": "CommKey", "type": "INT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_AttDev_CommKey"},
{"column": "SyncIntervalMinutes", "type": "INT", "nullable": 0, "mode": "normal", "default": "(30)", "defaultName": "DF_AttDev_SyncInt"},
{"column": "AutoSyncEnabled", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_AttDev_AutoSync"},
{"column": "IsActive", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(1)", "defaultName": "DF_AttDev_IsActive"},
{"column": "LastSyncAt", "type": "DATETIME2(0)", "nullable": 1, "mode": "normal"},
{"column": "LastSyncStatus", "type": "VARCHAR(20)", "nullable": 1, "mode": "normal"},
{"column": "LastError", "type": "NVARCHAR(500)", "nullable": 1, "mode": "normal"},
{"column": "CreateTime", "type": "DATETIME2(0)", "nullable": 0, "mode": "normal", "default": "(SYSDATETIME())", "defaultName": "DF_AttDev_CreateTime"},
{"column": "UpdateBy", "type": "VARCHAR(50)", "nullable": 1, "mode": "normal"},
{"column": "UpdateTime", "type": "DATETIME2(0)", "nullable": 1, "mode": "normal"},
{"column": "IsDeleted", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_AttDev_IsDeleted"}
]';
GO
EXEC #ContellationEnsureKey @Table=N'AttendanceDevice', @Constraint=N'PK_AttendanceDevice', @Kind=N'PRIMARY KEY', @Columns=N'["Id"]', @Definition=N'CONSTRAINT [PK_AttendanceDevice] PRIMARY KEY CLUSTERED ([Id] ASC)';
GO
EXEC #ContellationEnsureIndex @Table=N'AttendanceDevice', @Index=N'IX_AttendanceDevice_Company', @Sql=N'CREATE INDEX [IX_AttendanceDevice_Company] ON [dbo].[AttendanceDevice]([CompanyId], [IsActive], [IsDeleted]);';
GO

-- Thêm mới: Bảng [AttendanceDeviceUserMap] ánh xạ mã người dùng trên máy chấm công với nhân sự trong HRM.
IF OBJECT_ID(N'[dbo].[AttendanceDeviceUserMap]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[AttendanceDeviceUserMap] (
        [Id]           BIGINT        IDENTITY(1,1) NOT NULL,
        [CompanyId]    VARCHAR(50)   NOT NULL CONSTRAINT [DF_AttDevMap_Company] DEFAULT ('CMP_A'),
        [DeviceId]     VARCHAR(20)   NOT NULL,
        [DeviceUserId] VARCHAR(50)   NOT NULL,
        [IdEmployee]   VARCHAR(12)   NOT NULL,
        [Note]         NVARCHAR(200) NULL,
        [CreateTime]   DATETIME2(0)  NOT NULL CONSTRAINT [DF_AttDevMap_CreateTime] DEFAULT (SYSDATETIME()),
        [UpdateBy]     VARCHAR(50)   NULL,
        [UpdateTime]   DATETIME2(0)  NULL,
        [IsDeleted]    BIT           NOT NULL CONSTRAINT [DF_AttDevMap_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_AttendanceDeviceUserMap] PRIMARY KEY CLUSTERED ([Id] ASC)
    );
END
GO

EXEC #ContellationEnsureColumns @Table=N'AttendanceDeviceUserMap', @Columns=N'[
{"column": "Id", "type": "BIGINT IDENTITY(1,1) NOT NULL", "nullable": 0, "mode": "identity"},
{"column": "CompanyId", "type": "VARCHAR(50)", "nullable": 0, "mode": "normal", "default": "(''CMP_A'')", "defaultName": "DF_AttDevMap_Company"},
{"column": "DeviceId", "type": "VARCHAR(20)", "nullable": 0, "mode": "normal", "refTable": "AttendanceDevice", "refColumn": "Id"},
{"column": "DeviceUserId", "type": "VARCHAR(50)", "nullable": 0, "mode": "normal"},
{"column": "IdEmployee", "type": "VARCHAR(12)", "nullable": 0, "mode": "normal", "refTable": "EmployeeInformation", "refColumn": "Id"},
{"column": "Note", "type": "NVARCHAR(200)", "nullable": 1, "mode": "normal"},
{"column": "CreateTime", "type": "DATETIME2(0)", "nullable": 0, "mode": "normal", "default": "(SYSDATETIME())", "defaultName": "DF_AttDevMap_CreateTime"},
{"column": "UpdateBy", "type": "VARCHAR(50)", "nullable": 1, "mode": "normal"},
{"column": "UpdateTime", "type": "DATETIME2(0)", "nullable": 1, "mode": "normal"},
{"column": "IsDeleted", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_AttDevMap_IsDeleted"}
]';
GO
EXEC #ContellationEnsureKey @Table=N'AttendanceDeviceUserMap', @Constraint=N'PK_AttendanceDeviceUserMap', @Kind=N'PRIMARY KEY', @Columns=N'["Id"]', @Definition=N'CONSTRAINT [PK_AttendanceDeviceUserMap] PRIMARY KEY CLUSTERED ([Id] ASC)';
GO
EXEC #ContellationEnsureIndex @Table=N'AttendanceDeviceUserMap', @Index=N'IX_AttendanceDeviceUserMap_DevUser', @Sql=N'CREATE INDEX [IX_AttendanceDeviceUserMap_DevUser] ON [dbo].[AttendanceDeviceUserMap]([CompanyId], [DeviceId], [DeviceUserId], [IsDeleted]);';
GO

-- Thêm mới: Bảng [AttendanceImportLog] lưu lịch sử đồng bộ máy chấm công và nhập file chấm công cùng thống kê lỗi.
IF OBJECT_ID(N'[dbo].[AttendanceImportLog]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[AttendanceImportLog] (
        [Id]            BIGINT        IDENTITY(1,1) NOT NULL,
        [CompanyId]     VARCHAR(50)   NOT NULL CONSTRAINT [DF_AttImp_Company] DEFAULT ('CMP_A'),
        [DeviceId]      VARCHAR(20)   NULL,
        [SourceType]    VARCHAR(20)   NOT NULL CONSTRAINT [DF_AttImp_Source] DEFAULT ('DeviceSync')
                        CONSTRAINT [CK_AttImp_Source] CHECK ([SourceType] IN ('DeviceSync', 'FileImport')),
        [SourceName]    NVARCHAR(200) NULL,
        [StartedAt]     DATETIME2(0)  NOT NULL CONSTRAINT [DF_AttImp_Started] DEFAULT (SYSDATETIME()),
        [FinishedAt]    DATETIME2(0)  NULL,
        [TotalRows]     INT           NOT NULL CONSTRAINT [DF_AttImp_Total] DEFAULT (0),
        [ImportedRows]  INT           NOT NULL CONSTRAINT [DF_AttImp_Imported] DEFAULT (0),
        [DuplicateRows] INT           NOT NULL CONSTRAINT [DF_AttImp_Dup] DEFAULT (0),
        [FailedRows]    INT           NOT NULL CONSTRAINT [DF_AttImp_Failed] DEFAULT (0),
        [Status]        VARCHAR(20)   NOT NULL CONSTRAINT [DF_AttImp_Status] DEFAULT ('Success')
                        CONSTRAINT [CK_AttImp_Status] CHECK ([Status] IN ('Success', 'Partial', 'Failed')),
        [ErrorSummary]  NVARCHAR(MAX) NULL,
        [CreateTime]    DATETIME2(0)  NOT NULL CONSTRAINT [DF_AttImp_CreateTime] DEFAULT (SYSDATETIME()),
        [UpdateBy]      VARCHAR(50)   NULL,
        [UpdateTime]    DATETIME2(0)  NULL,
        [IsDeleted]     BIT           NOT NULL CONSTRAINT [DF_AttImp_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_AttendanceImportLog] PRIMARY KEY CLUSTERED ([Id] ASC)
    );
END
GO

EXEC #ContellationEnsureColumns @Table=N'AttendanceImportLog', @Columns=N'[
{"column": "Id", "type": "BIGINT IDENTITY(1,1) NOT NULL", "nullable": 0, "mode": "identity"},
{"column": "CompanyId", "type": "VARCHAR(50)", "nullable": 0, "mode": "normal", "default": "(''CMP_A'')", "defaultName": "DF_AttImp_Company"},
{"column": "DeviceId", "type": "VARCHAR(20)", "nullable": 1, "mode": "normal"},
{"column": "SourceType", "type": "VARCHAR(20)", "nullable": 0, "mode": "normal", "default": "(''DeviceSync'')", "defaultName": "DF_AttImp_Source", "check": "([SourceType] IN (''DeviceSync'', ''FileImport''))", "checkName": "CK_AttImp_Source"},
{"column": "SourceName", "type": "NVARCHAR(200)", "nullable": 1, "mode": "normal"},
{"column": "StartedAt", "type": "DATETIME2(0)", "nullable": 0, "mode": "normal", "default": "(SYSDATETIME())", "defaultName": "DF_AttImp_Started"},
{"column": "FinishedAt", "type": "DATETIME2(0)", "nullable": 1, "mode": "normal"},
{"column": "TotalRows", "type": "INT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_AttImp_Total"},
{"column": "ImportedRows", "type": "INT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_AttImp_Imported"},
{"column": "DuplicateRows", "type": "INT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_AttImp_Dup"},
{"column": "FailedRows", "type": "INT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_AttImp_Failed"},
{"column": "Status", "type": "VARCHAR(20)", "nullable": 0, "mode": "normal", "default": "(''Success'')", "defaultName": "DF_AttImp_Status", "check": "([Status] IN (''Success'', ''Partial'', ''Failed''))", "checkName": "CK_AttImp_Status"},
{"column": "ErrorSummary", "type": "NVARCHAR(MAX)", "nullable": 1, "mode": "normal"},
{"column": "CreateTime", "type": "DATETIME2(0)", "nullable": 0, "mode": "normal", "default": "(SYSDATETIME())", "defaultName": "DF_AttImp_CreateTime"},
{"column": "UpdateBy", "type": "VARCHAR(50)", "nullable": 1, "mode": "normal"},
{"column": "UpdateTime", "type": "DATETIME2(0)", "nullable": 1, "mode": "normal"},
{"column": "IsDeleted", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_AttImp_IsDeleted"}
]';
GO
EXEC #ContellationEnsureKey @Table=N'AttendanceImportLog', @Constraint=N'PK_AttendanceImportLog', @Kind=N'PRIMARY KEY', @Columns=N'["Id"]', @Definition=N'CONSTRAINT [PK_AttendanceImportLog] PRIMARY KEY CLUSTERED ([Id] ASC)';
GO
EXEC #ContellationEnsureIndex @Table=N'AttendanceImportLog', @Index=N'IX_AttendanceImportLog_Company', @Sql=N'CREATE INDEX [IX_AttendanceImportLog_Company] ON [dbo].[AttendanceImportLog]([CompanyId], [StartedAt] DESC);';
GO

-- Thêm mới: Bảng [AttendanceRawPunch] lưu dấu vết bản ghi quẹt chấm công gốc và mã băm chống trùng (dedupe).
IF OBJECT_ID(N'[dbo].[AttendanceRawPunch]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[AttendanceRawPunch] (
        [Id]           BIGINT        IDENTITY(1,1) NOT NULL,
        [CompanyId]    VARCHAR(50)   NOT NULL CONSTRAINT [DF_AttRaw_Company] DEFAULT ('CMP_A'),
        [DeviceId]     VARCHAR(20)   NULL,
        [DeviceUserId] VARCHAR(50)   NOT NULL,
        [IdEmployee]   VARCHAR(12)   NULL,
        [PunchTime]    DATETIME2(0)  NOT NULL,
        [PunchState]   VARCHAR(20)   NOT NULL CONSTRAINT [DF_AttRaw_State] DEFAULT ('Auto'),
        [VerifyMode]   VARCHAR(30)   NULL,
        [PunchHash]    VARCHAR(64)   NOT NULL,
        [ImportLogId]  BIGINT        NULL,
        [AttendanceId] BIGINT        NULL,
        [CreateTime]   DATETIME2(0)  NOT NULL CONSTRAINT [DF_AttRaw_CreateTime] DEFAULT (SYSDATETIME()),
        [UpdateBy]     VARCHAR(50)   NULL,
        [UpdateTime]   DATETIME2(0)  NULL,
        [IsDeleted]    BIT           NOT NULL CONSTRAINT [DF_AttRaw_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_AttendanceRawPunch] PRIMARY KEY CLUSTERED ([Id] ASC)
    );
END
GO

EXEC #ContellationEnsureColumns @Table=N'AttendanceRawPunch', @Columns=N'[
{"column": "Id", "type": "BIGINT IDENTITY(1,1) NOT NULL", "nullable": 0, "mode": "identity"},
{"column": "CompanyId", "type": "VARCHAR(50)", "nullable": 0, "mode": "normal", "default": "(''CMP_A'')", "defaultName": "DF_AttRaw_Company"},
{"column": "DeviceId", "type": "VARCHAR(20)", "nullable": 1, "mode": "normal"},
{"column": "DeviceUserId", "type": "VARCHAR(50)", "nullable": 0, "mode": "normal"},
{"column": "IdEmployee", "type": "VARCHAR(12)", "nullable": 1, "mode": "normal"},
{"column": "PunchTime", "type": "DATETIME2(0)", "nullable": 0, "mode": "normal"},
{"column": "PunchState", "type": "VARCHAR(20)", "nullable": 0, "mode": "normal", "default": "(''Auto'')", "defaultName": "DF_AttRaw_State"},
{"column": "VerifyMode", "type": "VARCHAR(30)", "nullable": 1, "mode": "normal"},
{"column": "PunchHash", "type": "VARCHAR(64)", "nullable": 0, "mode": "normal"},
{"column": "ImportLogId", "type": "BIGINT", "nullable": 1, "mode": "normal"},
{"column": "AttendanceId", "type": "BIGINT", "nullable": 1, "mode": "normal"},
{"column": "CreateTime", "type": "DATETIME2(0)", "nullable": 0, "mode": "normal", "default": "(SYSDATETIME())", "defaultName": "DF_AttRaw_CreateTime"},
{"column": "UpdateBy", "type": "VARCHAR(50)", "nullable": 1, "mode": "normal"},
{"column": "UpdateTime", "type": "DATETIME2(0)", "nullable": 1, "mode": "normal"},
{"column": "IsDeleted", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_AttRaw_IsDeleted"}
]';
GO
EXEC #ContellationEnsureKey @Table=N'AttendanceRawPunch', @Constraint=N'PK_AttendanceRawPunch', @Kind=N'PRIMARY KEY', @Columns=N'["Id"]', @Definition=N'CONSTRAINT [PK_AttendanceRawPunch] PRIMARY KEY CLUSTERED ([Id] ASC)';
GO
EXEC #ContellationEnsureIndex @Table=N'AttendanceRawPunch', @Index=N'UX_AttendanceRawPunch_Hash', @Sql=N'CREATE UNIQUE INDEX [UX_AttendanceRawPunch_Hash] ON [dbo].[AttendanceRawPunch]([CompanyId], [PunchHash]);';
GO

-- Thêm mới: Bảng [CompanyWifiRule] cấu hình danh sách Wi-Fi nội bộ (SSID/BSSID) và dải IP/CIDR cho phép chấm công trên Mobile.
IF OBJECT_ID(N'[dbo].[CompanyWifiRule]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[CompanyWifiRule] (
        [Id]            VARCHAR(20)   NOT NULL,
        [CompanyId]     VARCHAR(50)   NOT NULL CONSTRAINT [DF_WifiRule_Company] DEFAULT ('CMP_A'),
        [RuleName]      NVARCHAR(120) NOT NULL,
        [WifiSsid]      NVARCHAR(100) NULL,
        [WifiBssid]     VARCHAR(32)   NULL,
        [AllowedIpCidr] VARCHAR(64)   NULL,
        [Location]      NVARCHAR(200) NULL,
        [IsActive]      BIT           NOT NULL CONSTRAINT [DF_WifiRule_IsActive] DEFAULT (1),
        [CreateTime]    DATETIME2(0)  NOT NULL CONSTRAINT [DF_WifiRule_CreateTime] DEFAULT (SYSDATETIME()),
        [UpdateBy]      VARCHAR(50)   NULL,
        [UpdateTime]    DATETIME2(0)  NULL,
        [IsDeleted]     BIT           NOT NULL CONSTRAINT [DF_WifiRule_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_CompanyWifiRule] PRIMARY KEY CLUSTERED ([Id] ASC)
    );
END
GO

EXEC #ContellationEnsureColumns @Table=N'CompanyWifiRule', @Columns=N'[
{"column": "Id", "type": "VARCHAR(20)", "nullable": 0, "mode": "key"},
{"column": "CompanyId", "type": "VARCHAR(50)", "nullable": 0, "mode": "normal", "default": "(''CMP_A'')", "defaultName": "DF_WifiRule_Company"},
{"column": "RuleName", "type": "NVARCHAR(120)", "nullable": 0, "mode": "normal"},
{"column": "WifiSsid", "type": "NVARCHAR(100)", "nullable": 1, "mode": "normal"},
{"column": "WifiBssid", "type": "VARCHAR(32)", "nullable": 1, "mode": "normal"},
{"column": "AllowedIpCidr", "type": "VARCHAR(64)", "nullable": 1, "mode": "normal"},
{"column": "Location", "type": "NVARCHAR(200)", "nullable": 1, "mode": "normal"},
{"column": "IsActive", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(1)", "defaultName": "DF_WifiRule_IsActive"},
{"column": "CreateTime", "type": "DATETIME2(0)", "nullable": 0, "mode": "normal", "default": "(SYSDATETIME())", "defaultName": "DF_WifiRule_CreateTime"},
{"column": "UpdateBy", "type": "VARCHAR(50)", "nullable": 1, "mode": "normal"},
{"column": "UpdateTime", "type": "DATETIME2(0)", "nullable": 1, "mode": "normal"},
{"column": "IsDeleted", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_WifiRule_IsDeleted"}
]';
GO
EXEC #ContellationEnsureKey @Table=N'CompanyWifiRule', @Constraint=N'PK_CompanyWifiRule', @Kind=N'PRIMARY KEY', @Columns=N'["Id"]', @Definition=N'CONSTRAINT [PK_CompanyWifiRule] PRIMARY KEY CLUSTERED ([Id] ASC)';
GO
EXEC #ContellationEnsureIndex @Table=N'CompanyWifiRule', @Index=N'IX_CompanyWifiRule_Company', @Sql=N'CREATE INDEX [IX_CompanyWifiRule_Company] ON [dbo].[CompanyWifiRule]([CompanyId], [IsActive], [IsDeleted]);';
GO

-- Thêm mới: Bảng [QrSessionToken] quản lý mã QR ngắn hạn cho đăng nhập Desktop (single-use) và QR chấm công xoay vòng.
IF OBJECT_ID(N'[dbo].[QrSessionToken]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[QrSessionToken] (
        [Id]                 VARCHAR(64)   NOT NULL,
        [CompanyId]          VARCHAR(50)   NOT NULL CONSTRAINT [DF_QrTok_Company] DEFAULT ('CMP_A'),
        [Purpose]            VARCHAR(20)   NOT NULL CONSTRAINT [CK_QrTok_Purpose] CHECK ([Purpose] IN ('DesktopLogin', 'CheckIn')),
        [Status]             VARCHAR(20)   NOT NULL CONSTRAINT [DF_QrTok_Status] DEFAULT ('Pending')
                             CONSTRAINT [CK_QrTok_Status] CHECK ([Status] IN ('Pending', 'Approved', 'Consumed', 'Expired', 'Cancelled')),
        [RequestedCompanyId] VARCHAR(50)   NULL,
        [ApprovedUserId]     VARCHAR(50)   NULL,
        [ApprovedEmployeeId] VARCHAR(12)   NULL,
        [ApprovedUsername]   NVARCHAR(100) NULL,
        [ClientInfo]         NVARCHAR(200) NULL,
        [CreatedAt]          DATETIME2(0)  NOT NULL CONSTRAINT [DF_QrTok_CreatedAt] DEFAULT (SYSDATETIME()),
        [ExpiresAt]          DATETIME2(0)  NOT NULL,
        [ApprovedAt]         DATETIME2(0)  NULL,
        [ConsumedAt]         DATETIME2(0)  NULL,
        [CreateTime]         DATETIME2(0)  NOT NULL CONSTRAINT [DF_QrTok_CreateTime] DEFAULT (SYSDATETIME()),
        [UpdateBy]           VARCHAR(50)   NULL,
        [UpdateTime]         DATETIME2(0)  NULL,
        [IsDeleted]          BIT           NOT NULL CONSTRAINT [DF_QrTok_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_QrSessionToken] PRIMARY KEY CLUSTERED ([Id] ASC)
    );
END
GO

EXEC #ContellationEnsureColumns @Table=N'QrSessionToken', @Columns=N'[
{"column": "Id", "type": "VARCHAR(64)", "nullable": 0, "mode": "key"},
{"column": "CompanyId", "type": "VARCHAR(50)", "nullable": 0, "mode": "normal", "default": "(''CMP_A'')", "defaultName": "DF_QrTok_Company"},
{"column": "Purpose", "type": "VARCHAR(20)", "nullable": 0, "mode": "normal", "check": "([Purpose] IN (''DesktopLogin'', ''CheckIn''))", "checkName": "CK_QrTok_Purpose"},
{"column": "Status", "type": "VARCHAR(20)", "nullable": 0, "mode": "normal", "default": "(''Pending'')", "defaultName": "DF_QrTok_Status", "check": "([Status] IN (''Pending'', ''Approved'', ''Consumed'', ''Expired'', ''Cancelled''))", "checkName": "CK_QrTok_Status"},
{"column": "RequestedCompanyId", "type": "VARCHAR(50)", "nullable": 1, "mode": "normal"},
{"column": "ApprovedUserId", "type": "VARCHAR(50)", "nullable": 1, "mode": "normal"},
{"column": "ApprovedEmployeeId", "type": "VARCHAR(12)", "nullable": 1, "mode": "normal"},
{"column": "ApprovedUsername", "type": "NVARCHAR(100)", "nullable": 1, "mode": "normal"},
{"column": "ClientInfo", "type": "NVARCHAR(200)", "nullable": 1, "mode": "normal"},
{"column": "CreatedAt", "type": "DATETIME2(0)", "nullable": 0, "mode": "normal", "default": "(SYSDATETIME())", "defaultName": "DF_QrTok_CreatedAt"},
{"column": "ExpiresAt", "type": "DATETIME2(0)", "nullable": 0, "mode": "normal"},
{"column": "ApprovedAt", "type": "DATETIME2(0)", "nullable": 1, "mode": "normal"},
{"column": "ConsumedAt", "type": "DATETIME2(0)", "nullable": 1, "mode": "normal"},
{"column": "CreateTime", "type": "DATETIME2(0)", "nullable": 0, "mode": "normal", "default": "(SYSDATETIME())", "defaultName": "DF_QrTok_CreateTime"},
{"column": "UpdateBy", "type": "VARCHAR(50)", "nullable": 1, "mode": "normal"},
{"column": "UpdateTime", "type": "DATETIME2(0)", "nullable": 1, "mode": "normal"},
{"column": "IsDeleted", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_QrTok_IsDeleted"}
]';
GO
EXEC #ContellationEnsureKey @Table=N'QrSessionToken', @Constraint=N'PK_QrSessionToken', @Kind=N'PRIMARY KEY', @Columns=N'["Id"]', @Definition=N'CONSTRAINT [PK_QrSessionToken] PRIMARY KEY CLUSTERED ([Id] ASC)';
GO
EXEC #ContellationEnsureIndex @Table=N'QrSessionToken', @Index=N'IX_QrSessionToken_Purpose_Exp', @Sql=N'CREATE INDEX [IX_QrSessionToken_Purpose_Exp] ON [dbo].[QrSessionToken]([Purpose], [Status], [ExpiresAt]);';
GO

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

-- Sửa: Hiển thị cả địa chỉ 2 cấp mới và địa chỉ 3 cấp cũ; địa chỉ cũ giữ nguyên nội dung để người dùng đối chiếu.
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
    -- Sửa: Các cột cũ chỉ trả tham chiếu cũ; WardId là NULL đối với địa chỉ mới.
    w.[Id]           AS [WardId],
    w.[Code]         AS [WardCode],
    COALESCE(nw.[Name], w.[Name], N'') AS [WardName],
    ISNULL(d.[Id], 0) AS [DistrictId],
    d.[Code]         AS [DistrictCode],
    ISNULL(d.[Name], N'') AS [DistrictName],
    ISNULL(p.[Id], 0) AS [ProvinceId],
    COALESCE(np.[Code], p.[Code]) AS [ProvinceCode],
    COALESCE(np.[Name], p.[Name], N'') AS [ProvinceName],
    CASE WHEN a.[Ward2025Id] IS NOT NULL
        THEN CONCAT(a.[StreetAddress], N', ', nw.[Name], N', ', np.[Name])
        ELSE CONCAT(a.[StreetAddress], N', ', w.[Name], N', ', d.[Name], N', ', p.[Name])
    END              AS [FullAddress],
    a.[IsPrimary],
    a.[CreateTime],
    -- Thêm mới: Trả mã Phường/Xã và Tỉnh/Thành phố theo mô hình 2 cấp.
    a.[Ward2025Id],
    np.[Id]          AS [Province2025Id],
    CAST(CASE WHEN a.[Ward2025Id] IS NULL THEN 1 ELSE 0 END AS BIT) AS [IsLegacy]
FROM [dbo].[EmployeeAddress] a
INNER JOIN [dbo].[EmployeeInformation] e ON e.[Id] = a.[IdEmployee]
-- Sửa: Dùng LEFT JOIN để địa chỉ của cả hai mô hình đều được giữ trong kết quả.
LEFT JOIN [dbo].[VnWard] w       ON w.[Id] = a.[WardId]
LEFT JOIN [dbo].[VnDistrict] d   ON d.[Id] = w.[DistrictId]
LEFT JOIN [dbo].[VnProvince] p   ON p.[Id] = d.[ProvinceId]
LEFT JOIN [dbo].[VnWard2025] nw  ON nw.[Id] = a.[Ward2025Id]
LEFT JOIN [dbo].[VnProvince2025] np ON np.[Id] = nw.[ProvinceId];
GO

-- Thêm mới: Đồng bộ CompanyId của dữ liệu phát sinh theo công ty của nhân viên (sửa các dòng cũ bị mặc định 'CMP_A'),
-- chạy lại nhiều lần vẫn an toàn vì chỉ cập nhật dòng lệch.
-- ============================================================================
UPDATE x SET x.[CompanyId] = e.[CompanyId] FROM [dbo].[AttendanceLog] x INNER JOIN [dbo].[EmployeeInformation] e ON e.[Id] = x.[IdEmployee] WHERE x.[CompanyId] <> e.[CompanyId];
UPDATE x SET x.[CompanyId] = e.[CompanyId] FROM [dbo].[EmployeeKpiSummary] x INNER JOIN [dbo].[EmployeeInformation] e ON e.[Id] = x.[IdEmployee] WHERE x.[CompanyId] <> e.[CompanyId];
UPDATE x SET x.[CompanyId] = e.[CompanyId] FROM [dbo].[Pay] x INNER JOIN [dbo].[EmployeeInformation] e ON e.[Id] = x.[IdEmployee] WHERE x.[CompanyId] <> e.[CompanyId];
UPDATE x SET x.[CompanyId] = e.[CompanyId] FROM [dbo].[EmployeeShiftSchedule] x INNER JOIN [dbo].[EmployeeInformation] e ON e.[Id] = x.[IdEmployee] WHERE x.[CompanyId] <> e.[CompanyId];
GO

