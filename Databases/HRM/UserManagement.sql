-- ============================================================================
-- CƠ SỞ DỮ LIỆU: [UserManagement]
-- MỤC ĐÍCH: Quản lý tài khoản đăng nhập, phiên làm việc (API/Token), nhật ký
--           bảo mật và phân quyền RBAC liên kết trực tiếp với vai trò/quyền
--           gốc của SQL Server (sys.database_principals, sys.database_role_members,
--           IS_MEMBER, IS_SRVROLEMEMBER) và đồng bộ 1-1 với nhân sự trong [HRM].
-- TƯƠNG THÍCH: SQL Server 2019+ (15.0) - Thuần T-SQL, không phụ thuộc thư viện ngoài.
-- GHI CHÚ: Mọi khối lệnh đều có chú thích lý do thêm mới theo quy chuẩn Contellation.
-- ============================================================================

-- Thêm mới: Tự động tạo Database [UserManagement] nếu chưa tồn tại để script chạy lặp lại an toàn (idempotent).
IF DB_ID(N'UserManagement') IS NULL
BEGIN
    CREATE DATABASE [UserManagement];
END
GO

USE [UserManagement]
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
-- PHẦN 1: TẠO CÁC VAI TRÒ GỐC CỦA SQL SERVER (NATIVE DATABASE ROLES)
-- Lý do thêm mới: Phân loại các cấp quyền quản lý HRM trực tiếp trên cơ chế
-- phân quyền chuẩn của SQL Server để cả tầng API lẫn truy cập DB trực tiếp
-- đều dùng chung một chuẩn phân quyền thống nhất.
-- ============================================================================

IF DATABASE_PRINCIPAL_ID(N'db_hrm_sysadmin') IS NULL
    CREATE ROLE [db_hrm_sysadmin]; -- Cấp 1: Quản trị hệ thống toàn quyền (tương đương db_owner)
GO
IF DATABASE_PRINCIPAL_ID(N'db_hrm_hr_manager') IS NULL
    CREATE ROLE [db_hrm_hr_manager]; -- Cấp 2: Quản lý Nhân sự (toàn bộ hồ sơ, hợp đồng, ca làm việc)
GO
IF DATABASE_PRINCIPAL_ID(N'db_hrm_payroll_officer') IS NULL
    CREATE ROLE [db_hrm_payroll_officer]; -- Cấp 3: Chuyên viên Lương - Bảo hiểm - Thuế TNCN
GO
IF DATABASE_PRINCIPAL_ID(N'db_hrm_dept_manager') IS NULL
    CREATE ROLE [db_hrm_dept_manager]; -- Cấp 4: Trưởng phòng ban (quản lý phòng, giao & đánh giá To-do Task/KPI)
GO
IF DATABASE_PRINCIPAL_ID(N'db_hrm_team_lead') IS NULL
    CREATE ROLE [db_hrm_team_lead]; -- Cấp 5: Trưởng nhóm (giao & kiểm thử To-do Task, theo dõi ca nhóm)
GO
IF DATABASE_PRINCIPAL_ID(N'db_hrm_employee') IS NULL
    CREATE ROLE [db_hrm_employee]; -- Cấp 6: Nhân viên (tự phục vụ hồ sơ, chấm công, xem lương/task cá nhân, nhắn tin)
GO
IF DATABASE_PRINCIPAL_ID(N'db_hrm_auditor') IS NULL
    CREATE ROLE [db_hrm_auditor]; -- Cấp 7: Kiểm toán / Báo cáo (chỉ đọc dữ liệu tổng hợp & nhật ký)
GO

-- ============================================================================
-- PHẦN 2: BẢNG NGƯỜI DÙNG, PHIÊN ĐĂNG NHẬP & NHẬT KÝ BẢO MẬT
-- ============================================================================

-- Thêm mới: Bảng [Users] lưu tài khoản đăng nhập và liên kết 1-1 với [HRM].[dbo].[EmployeeInformation].[Id]
-- qua cột [EmployeeId] (varchar(12)), đồng thời gắn kết với SQL Login / SQL Database User của SQL Server.
IF OBJECT_ID(N'[dbo].[Users]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[Users] (
        [UserId]              UNIQUEIDENTIFIER NOT NULL CONSTRAINT [DF_Users_UserId] DEFAULT (NEWSEQUENTIALID()),
        [Username]            NVARCHAR(64)     NOT NULL,
        [Email]               NVARCHAR(150)    NULL,
        [EmployeeId]          VARCHAR(12)      NULL, -- Khớp kiểu varchar(12) với [HRM].[dbo].[EmployeeInformation].[Id]
        [PasswordHash]        VARBINARY(64)    NOT NULL, -- Lưu băm PBKDF2-HMAC-SHA512, tuyệt đối không lưu mật khẩu thô
        [PasswordSalt]        VARBINARY(32)    NOT NULL,
        [PasswordAlgorithm]   NVARCHAR(30)     NOT NULL CONSTRAINT [DF_Users_PasswordAlgo] DEFAULT (N'PBKDF2-HMAC-SHA512'),
        [PasswordIterations]  INT              NOT NULL CONSTRAINT [DF_Users_PasswordIter] DEFAULT (100000),
        [IsActive]            BIT              NOT NULL CONSTRAINT [DF_Users_IsActive] DEFAULT (1),
        [IsLocked]            BIT              NOT NULL CONSTRAINT [DF_Users_IsLocked] DEFAULT (0),
        [FailedLoginCount]    INT              NOT NULL CONSTRAINT [DF_Users_FailedCount] DEFAULT (0),
        [LockoutEndUtc]       DATETIME2(0)     NULL,
        [MustChangePassword]  BIT              NOT NULL CONSTRAINT [DF_Users_MustChangePwd] DEFAULT (0),
        [LastLoginAt]         DATETIME2(0)     NULL,
        [PasswordChangedAt]   DATETIME2(0)     NULL,
        [SqlLoginName]        SYSNAME          NULL, -- Tên Login ở tầng SQL Server Instance (sys.server_principals)
        [SqlDatabaseUserName] SYSNAME          NULL, -- Tên User ở tầng Database (sys.database_principals)
        [CreateTime]          DATETIME         NOT NULL CONSTRAINT [DF_Users_CreateTime] DEFAULT (GETDATE()),
        [UpdateTime]          DATETIME         NULL,
        [UpdateBy]            VARCHAR(12)      NULL,
        [IsDeleted]           BIT              NOT NULL CONSTRAINT [DF_Users_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_Users] PRIMARY KEY CLUSTERED ([UserId] ASC),
        CONSTRAINT [UQ_Users_Username] UNIQUE ([Username])
    );

    -- Thêm mới: Ràng buộc duy nhất có lọc để đảm bảo 1 nhân viên HRM chỉ gắn tối đa 1 tài khoản đang hoạt động.


END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [Users] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'Users', @Columns=N'[
{"column": "UserId", "type": "UNIQUEIDENTIFIER", "nullable": 0, "mode": "key", "default": "(NEWSEQUENTIALID())", "defaultName": "DF_Users_UserId"},
{"column": "Username", "type": "NVARCHAR(64)", "nullable": 0, "mode": "normal"},
{"column": "Email", "type": "NVARCHAR(150)", "nullable": 1, "mode": "normal"},
{"column": "EmployeeId", "type": "VARCHAR(12)", "nullable": 1, "mode": "normal"},
{"column": "PasswordHash", "type": "VARBINARY(64)", "nullable": 0, "mode": "normal"},
{"column": "PasswordSalt", "type": "VARBINARY(32)", "nullable": 0, "mode": "normal"},
{"column": "PasswordAlgorithm", "type": "NVARCHAR(30)", "nullable": 0, "mode": "normal", "default": "(N''PBKDF2-HMAC-SHA512'')", "defaultName": "DF_Users_PasswordAlgo"},
{"column": "PasswordIterations", "type": "INT", "nullable": 0, "mode": "normal", "default": "(100000)", "defaultName": "DF_Users_PasswordIter"},
{"column": "IsActive", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(1)", "defaultName": "DF_Users_IsActive"},
{"column": "IsLocked", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_Users_IsLocked"},
{"column": "FailedLoginCount", "type": "INT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_Users_FailedCount"},
{"column": "LockoutEndUtc", "type": "DATETIME2(0)", "nullable": 1, "mode": "normal"},
{"column": "MustChangePassword", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_Users_MustChangePwd"},
{"column": "LastLoginAt", "type": "DATETIME2(0)", "nullable": 1, "mode": "normal"},
{"column": "PasswordChangedAt", "type": "DATETIME2(0)", "nullable": 1, "mode": "normal"},
{"column": "SqlLoginName", "type": "SYSNAME", "nullable": 1, "mode": "normal"},
{"column": "SqlDatabaseUserName", "type": "SYSNAME", "nullable": 1, "mode": "normal"},
{"column": "CreateTime", "type": "DATETIME", "nullable": 0, "mode": "normal", "default": "(GETDATE())", "defaultName": "DF_Users_CreateTime"},
{"column": "UpdateTime", "type": "DATETIME", "nullable": 1, "mode": "normal"},
{"column": "UpdateBy", "type": "VARCHAR(12)", "nullable": 1, "mode": "normal"},
{"column": "IsDeleted", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_Users_IsDeleted"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [Users].
EXEC #ContellationEnsureKey @Table=N'Users', @Constraint=N'PK_Users', @Kind=N'PRIMARY KEY', @Columns=N'["UserId"]', @Definition=N'CONSTRAINT [PK_Users] PRIMARY KEY CLUSTERED ([UserId] ASC)';
EXEC #ContellationEnsureKey @Table=N'Users', @Constraint=N'UQ_Users_Username', @Kind=N'UNIQUE', @Columns=N'["Username"]', @Definition=N'CONSTRAINT [UQ_Users_Username] UNIQUE ([Username])';
GO

-- Chỉnh sửa: tạo index cả khi [Users] đã tồn tại, nếu index trước đó chưa được tạo.
EXEC #ContellationEnsureIndex @Table=N'Users', @Index=N'UX_Users_EmployeeId', @Sql=N'CREATE UNIQUE NONCLUSTERED INDEX [UX_Users_EmployeeId] ON [dbo].[Users] ([EmployeeId]) WHERE [EmployeeId] IS NOT NULL AND [IsDeleted] = 0;';
EXEC #ContellationEnsureIndex @Table=N'Users', @Index=N'UX_Users_Email', @Sql=N'CREATE UNIQUE NONCLUSTERED INDEX [UX_Users_Email] ON [dbo].[Users] ([Email]) WHERE [Email] IS NOT NULL AND [IsDeleted] = 0;';
EXEC #ContellationEnsureIndex @Table=N'Users', @Index=N'IX_Users_SqlDatabaseUserName', @Sql=N'CREATE NONCLUSTERED INDEX [IX_Users_SqlDatabaseUserName] ON [dbo].[Users] ([SqlDatabaseUserName]) WHERE [SqlDatabaseUserName] IS NOT NULL;';
GO


-- Thêm mới: Bảng [UserSessions] quản lý phiên đăng nhập / Refresh Token cho tầng HRM API (JWT/Session).
IF OBJECT_ID(N'[dbo].[UserSessions]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[UserSessions] (
        [SessionId]        UNIQUEIDENTIFIER NOT NULL CONSTRAINT [DF_UserSessions_Id] DEFAULT (NEWSEQUENTIALID()),
        [UserId]           UNIQUEIDENTIFIER NOT NULL,
        [RefreshTokenHash] VARBINARY(64)    NOT NULL,
        [DeviceInfo]       NVARCHAR(200)    NULL,
        [IpAddress]        VARCHAR(45)      NULL, -- Hỗ trợ cả IPv4 và IPv6
        [IssuedAt]         DATETIME2(0)     NOT NULL CONSTRAINT [DF_UserSessions_IssuedAt] DEFAULT (SYSUTCDATETIME()),
        [ExpiresAt]        DATETIME2(0)     NOT NULL,
        [RevokedAt]        DATETIME2(0)     NULL,
        [RevokedReason]    NVARCHAR(200)    NULL,
        CONSTRAINT [PK_UserSessions] PRIMARY KEY CLUSTERED ([SessionId] ASC)
    );

END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [UserSessions] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'UserSessions', @Columns=N'[
{"column": "SessionId", "type": "UNIQUEIDENTIFIER", "nullable": 0, "mode": "key", "default": "(NEWSEQUENTIALID())", "defaultName": "DF_UserSessions_Id"},
{"column": "UserId", "type": "UNIQUEIDENTIFIER", "nullable": 0, "mode": "normal", "refTable": "Users", "refColumn": "UserId"},
{"column": "RefreshTokenHash", "type": "VARBINARY(64)", "nullable": 0, "mode": "normal"},
{"column": "DeviceInfo", "type": "NVARCHAR(200)", "nullable": 1, "mode": "normal"},
{"column": "IpAddress", "type": "VARCHAR(45)", "nullable": 1, "mode": "normal"},
{"column": "IssuedAt", "type": "DATETIME2(0)", "nullable": 0, "mode": "normal", "default": "(SYSUTCDATETIME())", "defaultName": "DF_UserSessions_IssuedAt"},
{"column": "ExpiresAt", "type": "DATETIME2(0)", "nullable": 0, "mode": "normal"},
{"column": "RevokedAt", "type": "DATETIME2(0)", "nullable": 1, "mode": "normal"},
{"column": "RevokedReason", "type": "NVARCHAR(200)", "nullable": 1, "mode": "normal"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [UserSessions].
EXEC #ContellationEnsureKey @Table=N'UserSessions', @Constraint=N'PK_UserSessions', @Kind=N'PRIMARY KEY', @Columns=N'["SessionId"]', @Definition=N'CONSTRAINT [PK_UserSessions] PRIMARY KEY CLUSTERED ([SessionId] ASC)';
GO

-- Chỉnh sửa: tạo khóa ngoại của [UserSessions] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'UserSessions', @Column=N'UserId', @RefTable=N'Users', @RefColumn=N'UserId', @Constraint=N'FK_UserSessions_Users';
GO

-- Chỉnh sửa: tạo index cả khi [UserSessions] đã tồn tại, nếu index trước đó chưa được tạo.
EXEC #ContellationEnsureIndex @Table=N'UserSessions', @Index=N'IX_UserSessions_UserId_ExpiresAt', @Sql=N'CREATE NONCLUSTERED INDEX [IX_UserSessions_UserId_ExpiresAt] ON [dbo].[UserSessions] ([UserId], [ExpiresAt]) WHERE [RevokedAt] IS NULL;';
GO


-- Thêm mới: Bảng [LoginAuditLogs] ghi nhận toàn bộ lịch sử đăng nhập thành công/thất bại và khóa tài khoản.
IF OBJECT_ID(N'[dbo].[LoginAuditLogs]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[LoginAuditLogs] (
        [AuditId]    BIGINT           IDENTITY(1,1) NOT NULL,
        [UserId]     UNIQUEIDENTIFIER NULL,
        [Username]   NVARCHAR(64)     NOT NULL,
        [EmployeeId] VARCHAR(12)      NULL,
        [EventType]  VARCHAR(30)      NOT NULL, -- LOGIN_SUCCESS, LOGIN_FAILED, LOGOUT, LOCKED_OUT, PASSWORD_CHANGED
        [IpAddress]  VARCHAR(45)      NULL,
        [UserAgent]  NVARCHAR(300)    NULL,
        [Detail]     NVARCHAR(500)    NULL,
        [CreatedAt]  DATETIME2(0)     NOT NULL CONSTRAINT [DF_LoginAuditLogs_CreatedAt] DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_LoginAuditLogs] PRIMARY KEY CLUSTERED ([AuditId] ASC),
        CONSTRAINT [CK_LoginAuditLogs_EventType] CHECK ([EventType] IN (
            'LOGIN_SUCCESS', 'LOGIN_FAILED', 'LOGOUT', 'LOCKED_OUT', 'PASSWORD_CHANGED', 'TOKEN_REFRESHED'
        ))
    );

END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [LoginAuditLogs] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'LoginAuditLogs', @Columns=N'[
{"column": "AuditId", "type": "BIGINT IDENTITY(1,1) NOT NULL", "nullable": 0, "mode": "identity"},
{"column": "UserId", "type": "UNIQUEIDENTIFIER", "nullable": 1, "mode": "normal"},
{"column": "Username", "type": "NVARCHAR(64)", "nullable": 0, "mode": "normal"},
{"column": "EmployeeId", "type": "VARCHAR(12)", "nullable": 1, "mode": "normal"},
{"column": "EventType", "type": "VARCHAR(30)", "nullable": 0, "mode": "normal"},
{"column": "IpAddress", "type": "VARCHAR(45)", "nullable": 1, "mode": "normal"},
{"column": "UserAgent", "type": "NVARCHAR(300)", "nullable": 1, "mode": "normal"},
{"column": "Detail", "type": "NVARCHAR(500)", "nullable": 1, "mode": "normal"},
{"column": "CreatedAt", "type": "DATETIME2(0)", "nullable": 0, "mode": "normal", "default": "(SYSUTCDATETIME())", "defaultName": "DF_LoginAuditLogs_CreatedAt"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [LoginAuditLogs].
EXEC #ContellationEnsureKey @Table=N'LoginAuditLogs', @Constraint=N'PK_LoginAuditLogs', @Kind=N'PRIMARY KEY', @Columns=N'["AuditId"]', @Definition=N'CONSTRAINT [PK_LoginAuditLogs] PRIMARY KEY CLUSTERED ([AuditId] ASC)';
GO

-- Chỉnh sửa: tạo index cả khi [LoginAuditLogs] đã tồn tại, nếu index trước đó chưa được tạo.
EXEC #ContellationEnsureIndex @Table=N'LoginAuditLogs', @Index=N'IX_LoginAuditLogs_User_CreatedAt', @Sql=N'CREATE NONCLUSTERED INDEX [IX_LoginAuditLogs_User_CreatedAt] ON [dbo].[LoginAuditLogs] ([UserId], [CreatedAt] DESC);';
GO


-- Thêm mới: Bảng [SecurityAuditLogs] lưu vết thay đổi vai trò, quyền chi tiết và đồng bộ SQL Server Role.
IF OBJECT_ID(N'[dbo].[SecurityAuditLogs]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[SecurityAuditLogs] (
        [AuditId]      BIGINT           IDENTITY(1,1) NOT NULL,
        [ActorUserId]  UNIQUEIDENTIFIER NULL,
        [TargetUserId] UNIQUEIDENTIFIER NULL,
        [ActionType]   VARCHAR(40)      NOT NULL, -- ROLE_ASSIGNED, ROLE_REVOKED, SQL_ROLE_SYNCED, PERM_OVERRIDE, USER_LOCKED
        [OldValue]     NVARCHAR(MAX)    NULL,
        [NewValue]     NVARCHAR(MAX)    NULL,
        [CreatedAt]    DATETIME2(0)     NOT NULL CONSTRAINT [DF_SecurityAuditLogs_CreatedAt] DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_SecurityAuditLogs] PRIMARY KEY CLUSTERED ([AuditId] ASC)
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [SecurityAuditLogs] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'SecurityAuditLogs', @Columns=N'[
{"column": "AuditId", "type": "BIGINT IDENTITY(1,1) NOT NULL", "nullable": 0, "mode": "identity"},
{"column": "ActorUserId", "type": "UNIQUEIDENTIFIER", "nullable": 1, "mode": "normal"},
{"column": "TargetUserId", "type": "UNIQUEIDENTIFIER", "nullable": 1, "mode": "normal"},
{"column": "ActionType", "type": "VARCHAR(40)", "nullable": 0, "mode": "normal"},
{"column": "OldValue", "type": "NVARCHAR(MAX)", "nullable": 1, "mode": "normal"},
{"column": "NewValue", "type": "NVARCHAR(MAX)", "nullable": 1, "mode": "normal"},
{"column": "CreatedAt", "type": "DATETIME2(0)", "nullable": 0, "mode": "normal", "default": "(SYSUTCDATETIME())", "defaultName": "DF_SecurityAuditLogs_CreatedAt"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [SecurityAuditLogs].
EXEC #ContellationEnsureKey @Table=N'SecurityAuditLogs', @Constraint=N'PK_SecurityAuditLogs', @Kind=N'PRIMARY KEY', @Columns=N'["AuditId"]', @Definition=N'CONSTRAINT [PK_SecurityAuditLogs] PRIMARY KEY CLUSTERED ([AuditId] ASC)';
GO


-- ============================================================================
-- PHẦN 3: BẢNG PHÂN QUYỀN RBAC & ÁNH XẠ VỚI QUYỀN SQL SERVER
-- ============================================================================

-- Thêm mới: Bảng [Roles] định nghĩa các vai trò nghiệp vụ theo thứ bậc quản lý (ManagementLevel 1..7)
-- và phạm vi dữ liệu (Global / Department / Team / Self).
IF OBJECT_ID(N'[dbo].[Roles]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[Roles] (
        [RoleId]          VARCHAR(20)   NOT NULL,
        [RoleCode]        VARCHAR(50)   NOT NULL,
        [DisplayName]     NVARCHAR(100) NOT NULL,
        [Description]     NVARCHAR(300) NULL,
        [ManagementLevel] TINYINT       NOT NULL, -- 1 = Cao nhất (SysAdmin) ... 7 = Chỉ đọc (Auditor)
        [ScopeType]       VARCHAR(20)   NOT NULL, -- Global, Department, Team, Self
        [IsSystemRole]    BIT           NOT NULL CONSTRAINT [DF_Roles_IsSystem] DEFAULT (1),
        [CreateTime]      DATETIME      NOT NULL CONSTRAINT [DF_Roles_CreateTime] DEFAULT (GETDATE()),
        [UpdateTime]      DATETIME      NULL,
        [UpdateBy]        VARCHAR(12)   NULL,
        [IsDeleted]       BIT           NOT NULL CONSTRAINT [DF_Roles_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_Roles] PRIMARY KEY CLUSTERED ([RoleId] ASC),
        CONSTRAINT [UQ_Roles_RoleCode] UNIQUE ([RoleCode]),
        CONSTRAINT [CK_Roles_ScopeType] CHECK ([ScopeType] IN ('Global', 'Department', 'Team', 'Self'))
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [Roles] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'Roles', @Columns=N'[
{"column": "RoleId", "type": "VARCHAR(20)", "nullable": 0, "mode": "key"},
{"column": "RoleCode", "type": "VARCHAR(50)", "nullable": 0, "mode": "normal"},
{"column": "DisplayName", "type": "NVARCHAR(100)", "nullable": 0, "mode": "normal"},
{"column": "Description", "type": "NVARCHAR(300)", "nullable": 1, "mode": "normal"},
{"column": "ManagementLevel", "type": "TINYINT", "nullable": 0, "mode": "normal"},
{"column": "ScopeType", "type": "VARCHAR(20)", "nullable": 0, "mode": "normal"},
{"column": "IsSystemRole", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(1)", "defaultName": "DF_Roles_IsSystem"},
{"column": "CreateTime", "type": "DATETIME", "nullable": 0, "mode": "normal", "default": "(GETDATE())", "defaultName": "DF_Roles_CreateTime"},
{"column": "UpdateTime", "type": "DATETIME", "nullable": 1, "mode": "normal"},
{"column": "UpdateBy", "type": "VARCHAR(12)", "nullable": 1, "mode": "normal"},
{"column": "IsDeleted", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_Roles_IsDeleted"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [Roles].
EXEC #ContellationEnsureKey @Table=N'Roles', @Constraint=N'PK_Roles', @Kind=N'PRIMARY KEY', @Columns=N'["RoleId"]', @Definition=N'CONSTRAINT [PK_Roles] PRIMARY KEY CLUSTERED ([RoleId] ASC)';
EXEC #ContellationEnsureKey @Table=N'Roles', @Constraint=N'UQ_Roles_RoleCode', @Kind=N'UNIQUE', @Columns=N'["RoleCode"]', @Definition=N'CONSTRAINT [UQ_Roles_RoleCode] UNIQUE ([RoleCode])';
GO


-- Thêm mới: Bảng [SqlRoleMappings] là cầu nối trực tiếp giữa vai trò ứng dụng [Roles]
-- và vai trò gốc của SQL Server (Database Role + Fixed Server/Database Role tương ứng).
IF OBJECT_ID(N'[dbo].[SqlRoleMappings]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[SqlRoleMappings] (
        [MappingId]           INT           IDENTITY(1,1) NOT NULL,
        [RoleId]              VARCHAR(20)   NOT NULL,
        [SqlRoleName]         SYSNAME       NOT NULL, -- Khớp với sys.database_principals.name (vd: db_hrm_hr_manager)
        [SqlServerFixedRole]  SYSNAME       NULL,     -- Quyền cố định SQL Server tương ứng (vd: sysadmin, db_owner, db_datareader)
        [DefaultSchema]       SYSNAME       NOT NULL CONSTRAINT [DF_SqlRoleMappings_Schema] DEFAULT (N'dbo'),
        [CanExecuteAdminProc] BIT           NOT NULL CONSTRAINT [DF_SqlRoleMappings_AdminProc] DEFAULT (0),
        [Description]         NVARCHAR(300) NULL,
        [CreateTime]          DATETIME      NOT NULL CONSTRAINT [DF_SqlRoleMappings_CreateTime] DEFAULT (GETDATE()),
        CONSTRAINT [PK_SqlRoleMappings] PRIMARY KEY CLUSTERED ([MappingId] ASC),
        CONSTRAINT [UQ_SqlRoleMappings_RoleId] UNIQUE ([RoleId]),
        CONSTRAINT [UQ_SqlRoleMappings_SqlRoleName] UNIQUE ([SqlRoleName])
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [SqlRoleMappings] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'SqlRoleMappings', @Columns=N'[
{"column": "MappingId", "type": "INT IDENTITY(1,1) NOT NULL", "nullable": 0, "mode": "identity"},
{"column": "RoleId", "type": "VARCHAR(20)", "nullable": 0, "mode": "normal", "refTable": "Roles", "refColumn": "RoleId"},
{"column": "SqlRoleName", "type": "SYSNAME", "nullable": 0, "mode": "normal"},
{"column": "SqlServerFixedRole", "type": "SYSNAME", "nullable": 1, "mode": "normal"},
{"column": "DefaultSchema", "type": "SYSNAME", "nullable": 0, "mode": "normal", "default": "(N''dbo'')", "defaultName": "DF_SqlRoleMappings_Schema"},
{"column": "CanExecuteAdminProc", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_SqlRoleMappings_AdminProc"},
{"column": "Description", "type": "NVARCHAR(300)", "nullable": 1, "mode": "normal"},
{"column": "CreateTime", "type": "DATETIME", "nullable": 0, "mode": "normal", "default": "(GETDATE())", "defaultName": "DF_SqlRoleMappings_CreateTime"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [SqlRoleMappings].
EXEC #ContellationEnsureKey @Table=N'SqlRoleMappings', @Constraint=N'PK_SqlRoleMappings', @Kind=N'PRIMARY KEY', @Columns=N'["MappingId"]', @Definition=N'CONSTRAINT [PK_SqlRoleMappings] PRIMARY KEY CLUSTERED ([MappingId] ASC)';
EXEC #ContellationEnsureKey @Table=N'SqlRoleMappings', @Constraint=N'UQ_SqlRoleMappings_RoleId', @Kind=N'UNIQUE', @Columns=N'["RoleId"]', @Definition=N'CONSTRAINT [UQ_SqlRoleMappings_RoleId] UNIQUE ([RoleId])';
EXEC #ContellationEnsureKey @Table=N'SqlRoleMappings', @Constraint=N'UQ_SqlRoleMappings_SqlRoleName', @Kind=N'UNIQUE', @Columns=N'["SqlRoleName"]', @Definition=N'CONSTRAINT [UQ_SqlRoleMappings_SqlRoleName] UNIQUE ([SqlRoleName])';
GO

-- Chỉnh sửa: tạo khóa ngoại của [SqlRoleMappings] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'SqlRoleMappings', @Column=N'RoleId', @RefTable=N'Roles', @RefColumn=N'RoleId', @Constraint=N'FK_SqlRoleMappings_Roles';
GO


-- Thêm mới: Bảng [Permissions] định nghĩa chi tiết từng quyền thao tác theo Module.Resource.Action.
IF OBJECT_ID(N'[dbo].[Permissions]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[Permissions] (
        [PermissionId]   VARCHAR(20)   NOT NULL,
        [PermissionCode] VARCHAR(100)  NOT NULL, -- Vd: HRM.Employee.Read, HRM.Payroll.Approve, HRM.Task.Evaluate
        [ModuleName]     NVARCHAR(50)  NOT NULL, -- HRM, Payroll, Attendance, Task, KPI, Chat, UserManagement
        [ResourceName]   NVARCHAR(50)  NOT NULL,
        [ActionName]     VARCHAR(30)   NOT NULL, -- Read, Write, Delete, Approve, Calculate, Evaluate, Manage, SyncSql
        [Description]    NVARCHAR(250) NULL,
        [CreateTime]     DATETIME      NOT NULL CONSTRAINT [DF_Permissions_CreateTime] DEFAULT (GETDATE()),
        [IsDeleted]      BIT           NOT NULL CONSTRAINT [DF_Permissions_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_Permissions] PRIMARY KEY CLUSTERED ([PermissionId] ASC),
        CONSTRAINT [UQ_Permissions_Code] UNIQUE ([PermissionCode])
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [Permissions] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'Permissions', @Columns=N'[
{"column": "PermissionId", "type": "VARCHAR(20)", "nullable": 0, "mode": "key"},
{"column": "PermissionCode", "type": "VARCHAR(100)", "nullable": 0, "mode": "normal"},
{"column": "ModuleName", "type": "NVARCHAR(50)", "nullable": 0, "mode": "normal"},
{"column": "ResourceName", "type": "NVARCHAR(50)", "nullable": 0, "mode": "normal"},
{"column": "ActionName", "type": "VARCHAR(30)", "nullable": 0, "mode": "normal"},
{"column": "Description", "type": "NVARCHAR(250)", "nullable": 1, "mode": "normal"},
{"column": "CreateTime", "type": "DATETIME", "nullable": 0, "mode": "normal", "default": "(GETDATE())", "defaultName": "DF_Permissions_CreateTime"},
{"column": "IsDeleted", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_Permissions_IsDeleted"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [Permissions].
EXEC #ContellationEnsureKey @Table=N'Permissions', @Constraint=N'PK_Permissions', @Kind=N'PRIMARY KEY', @Columns=N'["PermissionId"]', @Definition=N'CONSTRAINT [PK_Permissions] PRIMARY KEY CLUSTERED ([PermissionId] ASC)';
EXEC #ContellationEnsureKey @Table=N'Permissions', @Constraint=N'UQ_Permissions_Code', @Kind=N'UNIQUE', @Columns=N'["PermissionCode"]', @Definition=N'CONSTRAINT [UQ_Permissions_Code] UNIQUE ([PermissionCode])';
GO


-- Thêm mới: Bảng [RolePermissions] gán quyền ALLOW / DENY cho từng Role (tương tự mô hình GRANT/DENY của SQL Server).
IF OBJECT_ID(N'[dbo].[RolePermissions]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[RolePermissions] (
        [RoleId]       VARCHAR(20) NOT NULL,
        [PermissionId] VARCHAR(20) NOT NULL,
        [GrantType]    VARCHAR(10) NOT NULL CONSTRAINT [DF_RolePermissions_Grant] DEFAULT ('ALLOW'),
        [CreateTime]   DATETIME    NOT NULL CONSTRAINT [DF_RolePermissions_CreateTime] DEFAULT (GETDATE()),
        [UpdateBy]     VARCHAR(12) NULL,
        CONSTRAINT [PK_RolePermissions] PRIMARY KEY CLUSTERED ([RoleId] ASC, [PermissionId] ASC),
        CONSTRAINT [CK_RolePermissions_GrantType] CHECK ([GrantType] IN ('ALLOW', 'DENY'))
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [RolePermissions] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'RolePermissions', @Columns=N'[
{"column": "RoleId", "type": "VARCHAR(20)", "nullable": 0, "mode": "key", "refTable": "Roles", "refColumn": "RoleId"},
{"column": "PermissionId", "type": "VARCHAR(20)", "nullable": 0, "mode": "key", "refTable": "Permissions", "refColumn": "PermissionId"},
{"column": "GrantType", "type": "VARCHAR(10)", "nullable": 0, "mode": "normal", "default": "(''ALLOW'')", "defaultName": "DF_RolePermissions_Grant"},
{"column": "CreateTime", "type": "DATETIME", "nullable": 0, "mode": "normal", "default": "(GETDATE())", "defaultName": "DF_RolePermissions_CreateTime"},
{"column": "UpdateBy", "type": "VARCHAR(12)", "nullable": 1, "mode": "normal"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [RolePermissions].
EXEC #ContellationEnsureKey @Table=N'RolePermissions', @Constraint=N'PK_RolePermissions', @Kind=N'PRIMARY KEY', @Columns=N'["RoleId","PermissionId"]', @Definition=N'CONSTRAINT [PK_RolePermissions] PRIMARY KEY CLUSTERED ([RoleId] ASC, [PermissionId] ASC)';
GO

-- Chỉnh sửa: tạo khóa ngoại của [RolePermissions] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'RolePermissions', @Column=N'RoleId', @RefTable=N'Roles', @RefColumn=N'RoleId', @Constraint=N'FK_RolePermissions_Roles';
EXEC #ContellationEnsureForeignKey @Table=N'RolePermissions', @Column=N'PermissionId', @RefTable=N'Permissions', @RefColumn=N'PermissionId', @Constraint=N'FK_RolePermissions_Permissions';
GO


-- Thêm mới: Bảng [UserRoles] gán vai trò cho người dùng, hỗ trợ giới hạn phạm vi theo phòng ban HRM ([DepartmentScopeId]).
IF OBJECT_ID(N'[dbo].[UserRoles]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[UserRoles] (
        [UserId]            UNIQUEIDENTIFIER NOT NULL,
        [RoleId]            VARCHAR(20)      NOT NULL,
        [DepartmentScopeId] VARCHAR(10)      NULL, -- Khớp với [HRM].[dbo].[Department].[Id] khi ScopeType = 'Department'
        [AssignedAt]        DATETIME2(0)     NOT NULL CONSTRAINT [DF_UserRoles_AssignedAt] DEFAULT (SYSUTCDATETIME()),
        [ExpiresAt]         DATETIME2(0)     NULL,
        [AssignedBy]        VARCHAR(12)      NULL,
        CONSTRAINT [PK_UserRoles] PRIMARY KEY CLUSTERED ([UserId] ASC, [RoleId] ASC)
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [UserRoles] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'UserRoles', @Columns=N'[
{"column": "UserId", "type": "UNIQUEIDENTIFIER", "nullable": 0, "mode": "key", "refTable": "Users", "refColumn": "UserId"},
{"column": "RoleId", "type": "VARCHAR(20)", "nullable": 0, "mode": "key", "refTable": "Roles", "refColumn": "RoleId"},
{"column": "DepartmentScopeId", "type": "VARCHAR(10)", "nullable": 1, "mode": "normal"},
{"column": "AssignedAt", "type": "DATETIME2(0)", "nullable": 0, "mode": "normal", "default": "(SYSUTCDATETIME())", "defaultName": "DF_UserRoles_AssignedAt"},
{"column": "ExpiresAt", "type": "DATETIME2(0)", "nullable": 1, "mode": "normal"},
{"column": "AssignedBy", "type": "VARCHAR(12)", "nullable": 1, "mode": "normal"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [UserRoles].
EXEC #ContellationEnsureKey @Table=N'UserRoles', @Constraint=N'PK_UserRoles', @Kind=N'PRIMARY KEY', @Columns=N'["UserId","RoleId"]', @Definition=N'CONSTRAINT [PK_UserRoles] PRIMARY KEY CLUSTERED ([UserId] ASC, [RoleId] ASC)';
GO

-- Chỉnh sửa: tạo khóa ngoại của [UserRoles] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'UserRoles', @Column=N'UserId', @RefTable=N'Users', @RefColumn=N'UserId', @Constraint=N'FK_UserRoles_Users';
EXEC #ContellationEnsureForeignKey @Table=N'UserRoles', @Column=N'RoleId', @RefTable=N'Roles', @RefColumn=N'RoleId', @Constraint=N'FK_UserRoles_Roles';
GO


-- Thêm mới: Bảng [UserPermissionOverrides] cho phép ghi đè quyền riêng lẻ theo từng User (DENY luôn ưu tiên hơn ALLOW).
IF OBJECT_ID(N'[dbo].[UserPermissionOverrides]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[UserPermissionOverrides] (
        [UserId]       UNIQUEIDENTIFIER NOT NULL,
        [PermissionId] VARCHAR(20)      NOT NULL,
        [GrantType]    VARCHAR(10)      NOT NULL, -- ALLOW hoặc DENY (DENY thắng ALLOW giống SQL Server)
        [Reason]       NVARCHAR(250)    NULL,
        [ExpiresAt]    DATETIME2(0)     NULL,
        [AssignedAt]   DATETIME2(0)     NOT NULL CONSTRAINT [DF_UserPermOverrides_AssignedAt] DEFAULT (SYSUTCDATETIME()),
        [AssignedBy]   VARCHAR(12)      NULL,
        CONSTRAINT [PK_UserPermissionOverrides] PRIMARY KEY CLUSTERED ([UserId] ASC, [PermissionId] ASC),
        CONSTRAINT [CK_UserPermOverrides_GrantType] CHECK ([GrantType] IN ('ALLOW', 'DENY'))
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [UserPermissionOverrides] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'UserPermissionOverrides', @Columns=N'[
{"column": "UserId", "type": "UNIQUEIDENTIFIER", "nullable": 0, "mode": "key", "refTable": "Users", "refColumn": "UserId"},
{"column": "PermissionId", "type": "VARCHAR(20)", "nullable": 0, "mode": "key", "refTable": "Permissions", "refColumn": "PermissionId"},
{"column": "GrantType", "type": "VARCHAR(10)", "nullable": 0, "mode": "normal"},
{"column": "Reason", "type": "NVARCHAR(250)", "nullable": 1, "mode": "normal"},
{"column": "ExpiresAt", "type": "DATETIME2(0)", "nullable": 1, "mode": "normal"},
{"column": "AssignedAt", "type": "DATETIME2(0)", "nullable": 0, "mode": "normal", "default": "(SYSUTCDATETIME())", "defaultName": "DF_UserPermOverrides_AssignedAt"},
{"column": "AssignedBy", "type": "VARCHAR(12)", "nullable": 1, "mode": "normal"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [UserPermissionOverrides].
EXEC #ContellationEnsureKey @Table=N'UserPermissionOverrides', @Constraint=N'PK_UserPermissionOverrides', @Kind=N'PRIMARY KEY', @Columns=N'["UserId","PermissionId"]', @Definition=N'CONSTRAINT [PK_UserPermissionOverrides] PRIMARY KEY CLUSTERED ([UserId] ASC, [PermissionId] ASC)';
GO

-- Chỉnh sửa: tạo khóa ngoại của [UserPermissionOverrides] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'UserPermissionOverrides', @Column=N'UserId', @RefTable=N'Users', @RefColumn=N'UserId', @Constraint=N'FK_UserPermOverrides_Users';
EXEC #ContellationEnsureForeignKey @Table=N'UserPermissionOverrides', @Column=N'PermissionId', @RefTable=N'Permissions', @RefColumn=N'PermissionId', @Constraint=N'FK_UserPermOverrides_Permissions';
GO


-- ============================================================================
-- PHẦN 4: VIEW & STORED PROCEDURES KẾT NỐI TRỰC TIẾP VỚI METADATA SQL SERVER
-- ============================================================================

-- Thêm mới: View [vw_UserEffectiveSqlRoles] đối chiếu trực tiếp người dùng với
-- sys.database_principals và sys.database_role_members của SQL Server để biết
-- trạng thái đồng bộ quyền thực tế trên máy chủ SQL.
CREATE OR ALTER VIEW [dbo].[vw_UserEffectiveSqlRoles]
AS
SELECT
    u.[UserId],
    u.[Username],
    u.[EmployeeId],
    u.[SqlLoginName],
    u.[SqlDatabaseUserName],
    r.[RoleId],
    r.[RoleCode],
    r.[DisplayName]       AS [RoleDisplayName],
    r.[ManagementLevel],
    r.[ScopeType],
    ur.[DepartmentScopeId],
    m.[SqlRoleName],
    m.[SqlServerFixedRole],
    CASE
        WHEN dpMember.[principal_id] IS NOT NULL AND drm.[member_principal_id] IS NOT NULL THEN CAST(1 AS BIT)
        ELSE CAST(0 AS BIT)
    END AS [IsMemberInSqlServer]
FROM [dbo].[Users] u
INNER JOIN [dbo].[UserRoles] ur
    ON ur.[UserId] = u.[UserId]
   AND (ur.[ExpiresAt] IS NULL OR ur.[ExpiresAt] > SYSUTCDATETIME())
INNER JOIN [dbo].[Roles] r
    ON r.[RoleId] = ur.[RoleId]
   AND r.[IsDeleted] = 0
INNER JOIN [dbo].[SqlRoleMappings] m
    ON m.[RoleId] = r.[RoleId]
LEFT JOIN sys.database_principals dpRole
    ON dpRole.[name] = m.[SqlRoleName]
   AND dpRole.[type] = 'R'
LEFT JOIN sys.database_principals dpMember
    ON dpMember.[name] = u.[SqlDatabaseUserName]
   AND dpMember.[type] IN ('S', 'U', 'G', 'E', 'X')
LEFT JOIN sys.database_role_members drm
    ON drm.[role_principal_id] = dpRole.[principal_id]
   AND drm.[member_principal_id] = dpMember.[principal_id]
WHERE u.[IsDeleted] = 0;
GO

-- Thêm mới: Stored Procedure [sp_SyncUserToSqlRole] tự động đồng bộ User vào/ra khỏi
-- Database Role gốc của SQL Server (ALTER ROLE ... ADD/DROP MEMBER) và ghi SecurityAuditLogs.
CREATE OR ALTER PROCEDURE [dbo].[sp_SyncUserToSqlRole]
    @UserId      UNIQUEIDENTIFIER,
    @RoleId      VARCHAR(20),
    @Action      VARCHAR(10) = 'ADD', -- 'ADD' hoặc 'REMOVE'
    @ActorUserId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @SqlUserName SYSNAME;
    DECLARE @SqlRoleName SYSNAME;
    DECLARE @SqlCmd      NVARCHAR(500);

    IF @Action NOT IN ('ADD', 'REMOVE')
    BEGIN
        RAISERROR(N'Tham số @Action chỉ chấp nhận ADD hoặc REMOVE.', 16, 1);
        RETURN;
    END

    SELECT @SqlUserName = [SqlDatabaseUserName]
    FROM [dbo].[Users]
    WHERE [UserId] = @UserId AND [IsDeleted] = 0;

    SELECT @SqlRoleName = [SqlRoleName]
    FROM [dbo].[SqlRoleMappings]
    WHERE [RoleId] = @RoleId;

    IF @SqlUserName IS NULL
    BEGIN
        RAISERROR(N'Tài khoản chưa được gán SqlDatabaseUserName nên không thể đồng bộ vai trò SQL Server.', 16, 1);
        RETURN;
    END

    IF @SqlRoleName IS NULL
    BEGIN
        RAISERROR(N'Vai trò %s chưa có ánh xạ trong bảng SqlRoleMappings.', 16, 1, @RoleId);
        RETURN;
    END

    -- Kiểm tra thực tế trong sys.database_principals trước khi thực thi ALTER ROLE
    IF DATABASE_PRINCIPAL_ID(@SqlUserName) IS NULL
    BEGIN
        RAISERROR(N'SQL Database User [%s] chưa tồn tại trong cơ sở dữ liệu [UserManagement].', 16, 1, @SqlUserName);
        RETURN;
    END

    IF DATABASE_PRINCIPAL_ID(@SqlRoleName) IS NULL
    BEGIN
        RAISERROR(N'SQL Database Role [%s] chưa tồn tại trong cơ sở dữ liệu [UserManagement].', 16, 1, @SqlRoleName);
        RETURN;
    END

    IF @Action = 'ADD'
        SET @SqlCmd = N'ALTER ROLE ' + QUOTENAME(@SqlRoleName) + N' ADD MEMBER ' + QUOTENAME(@SqlUserName) + N';';
    ELSE
        SET @SqlCmd = N'ALTER ROLE ' + QUOTENAME(@SqlRoleName) + N' DROP MEMBER ' + QUOTENAME(@SqlUserName) + N';';

    EXEC sp_executesql @SqlCmd;

    INSERT INTO [dbo].[SecurityAuditLogs] ([ActorUserId], [TargetUserId], [ActionType], [OldValue], [NewValue])
    VALUES (
        @ActorUserId,
        @UserId,
        'SQL_ROLE_SYNCED',
        NULL,
        CONCAT(N'Action=', @Action, N'; SqlUser=', @SqlUserName, N'; SqlRole=', @SqlRoleName)
    );
END
GO

-- Thêm mới: Stored Procedure [sp_CheckUserPermission] kiểm tra quyền tổng hợp giữa:
-- (1) Trạng thái tài khoản, (2) Quyền gốc SQL Server (IS_SRVROLEMEMBER / IS_MEMBER / sys.database_role_members),
-- (3) Ghi đè cá nhân [UserPermissionOverrides] (DENY thắng ALLOW), và (4) [RolePermissions].
CREATE OR ALTER PROCEDURE [dbo].[sp_CheckUserPermission]
    @UserId            UNIQUEIDENTIFIER,
    @PermissionCode    VARCHAR(100),
    @DepartmentScopeId VARCHAR(10) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @IsActive            BIT = 0;
    DECLARE @IsLocked            BIT = 0;
    DECLARE @LockoutEndUtc       DATETIME2(0);
    DECLARE @SqlDatabaseUserName SYSNAME;
    DECLARE @PermissionId        VARCHAR(20);
    DECLARE @IsAllowed           BIT = 0;
    DECLARE @DecisionSource      NVARCHAR(100) = N'DEFAULT_DENY';
    DECLARE @BestLevel           TINYINT = 255;
    DECLARE @BestScope           VARCHAR(20) = 'Self';

    SELECT
        @IsActive            = [IsActive],
        @IsLocked            = [IsLocked],
        @LockoutEndUtc       = [LockoutEndUtc],
        @SqlDatabaseUserName = [SqlDatabaseUserName]
    FROM [dbo].[Users]
    WHERE [UserId] = @UserId AND [IsDeleted] = 0;

    IF @IsActive = 0 OR (@IsLocked = 1 AND (@LockoutEndUtc IS NULL OR @LockoutEndUtc > SYSUTCDATETIME()))
    BEGIN
        SELECT CAST(0 AS BIT) AS [IsAllowed], N'ACCOUNT_INACTIVE_OR_LOCKED' AS [DecisionSource],
               @BestLevel AS [ManagementLevel], @BestScope AS [ScopeType];
        RETURN;
    END

    -- Kiểm tra quyền quản trị tối cao trực tiếp trên SQL Server của phiên hiện tại hoặc SQL User được gán
    IF IS_SRVROLEMEMBER('sysadmin') = 1 OR IS_MEMBER('db_owner') = 1 OR IS_MEMBER('db_hrm_sysadmin') = 1
    BEGIN
        SELECT CAST(1 AS BIT) AS [IsAllowed], N'SQL_SERVER_NATIVE_ADMIN' AS [DecisionSource],
               CAST(1 AS TINYINT) AS [ManagementLevel], 'Global' AS [ScopeType];
        RETURN;
    END

    -- Kiểm tra nếu SqlDatabaseUserName của User là thành viên thực tế của db_hrm_sysadmin trong SQL Server
    IF @SqlDatabaseUserName IS NOT NULL AND EXISTS (
        SELECT 1
        FROM sys.database_role_members drm
        INNER JOIN sys.database_principals dpRole   ON dpRole.[principal_id]   = drm.[role_principal_id]
        INNER JOIN sys.database_principals dpMember ON dpMember.[principal_id] = drm.[member_principal_id]
        WHERE dpMember.[name] = @SqlDatabaseUserName
          AND dpRole.[name] IN (N'db_owner', N'db_hrm_sysadmin')
    )
    BEGIN
        SELECT CAST(1 AS BIT) AS [IsAllowed], N'SQL_DATABASE_ROLE_ADMIN' AS [DecisionSource],
               CAST(1 AS TINYINT) AS [ManagementLevel], 'Global' AS [ScopeType];
        RETURN;
    END

    SELECT @PermissionId = [PermissionId]
    FROM [dbo].[Permissions]
    WHERE [PermissionCode] = @PermissionCode AND [IsDeleted] = 0;

    IF @PermissionId IS NULL
    BEGIN
        SELECT CAST(0 AS BIT) AS [IsAllowed], N'PERMISSION_NOT_FOUND' AS [DecisionSource],
               @BestLevel AS [ManagementLevel], @BestScope AS [ScopeType];
        RETURN;
    END

    -- Ưu tiên 1: Ghi đè DENY ở cấp người dùng (theo đúng nguyên tắc DENY thắng ALLOW của SQL Server)
    IF EXISTS (
        SELECT 1 FROM [dbo].[UserPermissionOverrides]
        WHERE [UserId] = @UserId
          AND [PermissionId] = @PermissionId
          AND [GrantType] = 'DENY'
          AND ([ExpiresAt] IS NULL OR [ExpiresAt] > SYSUTCDATETIME())
    )
    BEGIN
        SELECT CAST(0 AS BIT) AS [IsAllowed], N'USER_OVERRIDE_DENY' AS [DecisionSource],
               @BestLevel AS [ManagementLevel], @BestScope AS [ScopeType];
        RETURN;
    END

    -- Ưu tiên 2: Ghi đè ALLOW ở cấp người dùng
    IF EXISTS (
        SELECT 1 FROM [dbo].[UserPermissionOverrides]
        WHERE [UserId] = @UserId
          AND [PermissionId] = @PermissionId
          AND [GrantType] = 'ALLOW'
          AND ([ExpiresAt] IS NULL OR [ExpiresAt] > SYSUTCDATETIME())
    )
    BEGIN
        SELECT CAST(1 AS BIT) AS [IsAllowed], N'USER_OVERRIDE_ALLOW' AS [DecisionSource],
               CAST(6 AS TINYINT) AS [ManagementLevel], 'Self' AS [ScopeType];
        RETURN;
    END

    -- Ưu tiên 3: Tổng hợp các Role hợp lệ từ cả [UserRoles] lẫn thành viên thực tế trong SQL Server Role
    ;WITH EffectiveRoles AS (
        SELECT r.[RoleId], r.[ManagementLevel], r.[ScopeType], ur.[DepartmentScopeId]
        FROM [dbo].[UserRoles] ur
        INNER JOIN [dbo].[Roles] r ON r.[RoleId] = ur.[RoleId] AND r.[IsDeleted] = 0
        WHERE ur.[UserId] = @UserId
          AND (ur.[ExpiresAt] IS NULL OR ur.[ExpiresAt] > SYSUTCDATETIME())
          AND (@DepartmentScopeId IS NULL OR r.[ScopeType] = 'Global' OR ur.[DepartmentScopeId] IS NULL OR ur.[DepartmentScopeId] = @DepartmentScopeId)

        UNION

        SELECT r.[RoleId], r.[ManagementLevel], r.[ScopeType], NULL AS [DepartmentScopeId]
        FROM sys.database_role_members drm
        INNER JOIN sys.database_principals dpRole   ON dpRole.[principal_id]   = drm.[role_principal_id]
        INNER JOIN sys.database_principals dpMember ON dpMember.[principal_id] = drm.[member_principal_id]
        INNER JOIN [dbo].[SqlRoleMappings] m        ON m.[SqlRoleName]         = dpRole.[name]
        INNER JOIN [dbo].[Roles] r                  ON r.[RoleId]              = m.[RoleId] AND r.[IsDeleted] = 0
        WHERE dpMember.[name] = @SqlDatabaseUserName
    )
    SELECT
        @BestLevel = ISNULL(MIN(er.[ManagementLevel]), 255),
        @BestScope = CASE
                        WHEN MAX(CASE WHEN er.[ScopeType] = 'Global' THEN 4
                                      WHEN er.[ScopeType] = 'Department' THEN 3
                                      WHEN er.[ScopeType] = 'Team' THEN 2 ELSE 1 END) = 4 THEN 'Global'
                        WHEN MAX(CASE WHEN er.[ScopeType] = 'Global' THEN 4
                                      WHEN er.[ScopeType] = 'Department' THEN 3
                                      WHEN er.[ScopeType] = 'Team' THEN 2 ELSE 1 END) = 3 THEN 'Department'
                        WHEN MAX(CASE WHEN er.[ScopeType] = 'Global' THEN 4
                                      WHEN er.[ScopeType] = 'Department' THEN 3
                                      WHEN er.[ScopeType] = 'Team' THEN 2 ELSE 1 END) = 2 THEN 'Team'
                        ELSE 'Self'
                     END,
        @IsAllowed = CASE
                        WHEN SUM(CASE WHEN rp.[GrantType] = 'DENY'  THEN 1 ELSE 0 END) > 0 THEN 0
                        WHEN SUM(CASE WHEN rp.[GrantType] = 'ALLOW' THEN 1 ELSE 0 END) > 0 THEN 1
                        ELSE 0
                     END,
        @DecisionSource = CASE
                        WHEN SUM(CASE WHEN rp.[GrantType] = 'DENY'  THEN 1 ELSE 0 END) > 0 THEN N'ROLE_PERMISSION_DENY'
                        WHEN SUM(CASE WHEN rp.[GrantType] = 'ALLOW' THEN 1 ELSE 0 END) > 0 THEN N'ROLE_AND_SQL_ROLE_ALLOW'
                        ELSE N'DEFAULT_DENY'
                     END
    FROM EffectiveRoles er
    INNER JOIN [dbo].[RolePermissions] rp
        ON rp.[RoleId] = er.[RoleId]
       AND rp.[PermissionId] = @PermissionId;

    SELECT
        @IsAllowed      AS [IsAllowed],
        @DecisionSource AS [DecisionSource],
        @BestLevel      AS [ManagementLevel],
        @BestScope      AS [ScopeType];
END
GO

-- Thêm mới: Stored Procedure [sp_LoginUser] phục vụ luồng đăng nhập cho HRM API:
-- kiểm tra khóa tài khoản, đối chiếu mật khẩu đã băm, tự khóa sau 5 lần sai (15 phút),
-- ghi nhật ký [LoginAuditLogs] và trả về hồ sơ User + EmployeeId + danh sách Role/Permission.
CREATE OR ALTER PROCEDURE [dbo].[sp_LoginUser]
    @UsernameOrEmail NVARCHAR(150),
    @PasswordHash    VARBINARY(64) = NULL, -- Nếu API tự xác thực PBKDF2 bằng salt trước, có thể truyền hash để đối chiếu
    @IpAddress       VARCHAR(45)   = NULL,
    @UserAgent       NVARCHAR(300) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @UserId           UNIQUEIDENTIFIER;
    DECLARE @Username         NVARCHAR(64);
    DECLARE @EmployeeId       VARCHAR(12);
    DECLARE @StoredHash       VARBINARY(64);
    DECLARE @IsActive         BIT;
    DECLARE @IsLocked         BIT;
    DECLARE @FailedCount      INT;
    DECLARE @LockoutEndUtc    DATETIME2(0);
    DECLARE @NowUtc           DATETIME2(0) = SYSUTCDATETIME();

    SELECT
        @UserId        = [UserId],
        @Username      = [Username],
        @EmployeeId    = [EmployeeId],
        @StoredHash    = [PasswordHash],
        @IsActive      = [IsActive],
        @IsLocked      = [IsLocked],
        @FailedCount   = [FailedLoginCount],
        @LockoutEndUtc = [LockoutEndUtc]
    FROM [dbo].[Users]
    WHERE ([Username] = @UsernameOrEmail OR [Email] = @UsernameOrEmail)
      AND [IsDeleted] = 0;

    IF @UserId IS NULL
    BEGIN
        INSERT INTO [dbo].[LoginAuditLogs] ([Username], [EventType], [IpAddress], [UserAgent], [Detail])
        VALUES (LEFT(@UsernameOrEmail, 64), 'LOGIN_FAILED', @IpAddress, @UserAgent, N'Tài khoản không tồn tại.');

        SELECT CAST(0 AS BIT) AS [Success], N'INVALID_CREDENTIALS' AS [ErrorCode], N'Sai tên đăng nhập hoặc mật khẩu.' AS [Message];
        RETURN;
    END

    IF @IsActive = 0
    BEGIN
        INSERT INTO [dbo].[LoginAuditLogs] ([UserId], [Username], [EmployeeId], [EventType], [IpAddress], [UserAgent], [Detail])
        VALUES (@UserId, @Username, @EmployeeId, 'LOGIN_FAILED', @IpAddress, @UserAgent, N'Tài khoản đã bị vô hiệu hóa.');

        SELECT CAST(0 AS BIT) AS [Success], N'ACCOUNT_DISABLED' AS [ErrorCode], N'Tài khoản đã bị vô hiệu hóa.' AS [Message];
        RETURN;
    END

    -- Tự động mở khóa nếu đã hết thời gian tạm khóa
    IF @IsLocked = 1 AND @LockoutEndUtc IS NOT NULL AND @LockoutEndUtc <= @NowUtc
    BEGIN
        UPDATE [dbo].[Users]
        SET [IsLocked] = 0, [FailedLoginCount] = 0, [LockoutEndUtc] = NULL
        WHERE [UserId] = @UserId;
        SET @IsLocked = 0;
        SET @FailedCount = 0;
    END

    IF @IsLocked = 1
    BEGIN
        INSERT INTO [dbo].[LoginAuditLogs] ([UserId], [Username], [EmployeeId], [EventType], [IpAddress], [UserAgent], [Detail])
        VALUES (@UserId, @Username, @EmployeeId, 'LOCKED_OUT', @IpAddress, @UserAgent, N'Tài khoản đang bị tạm khóa do nhập sai nhiều lần.');

        SELECT CAST(0 AS BIT) AS [Success], N'ACCOUNT_LOCKED' AS [ErrorCode], N'Tài khoản đang bị tạm khóa.' AS [Message], @LockoutEndUtc AS [LockoutEndUtc];
        RETURN;
    END

    -- Đối chiếu hash mật khẩu nếu tầng gọi truyền vào
    IF @PasswordHash IS NOT NULL AND @PasswordHash <> @StoredHash
    BEGIN
        SET @FailedCount = @FailedCount + 1;
        IF @FailedCount >= 5
        BEGIN
            UPDATE [dbo].[Users]
            SET [FailedLoginCount] = @FailedCount,
                [IsLocked]         = 1,
                [LockoutEndUtc]    = DATEADD(MINUTE, 15, @NowUtc)
            WHERE [UserId] = @UserId;

            INSERT INTO [dbo].[LoginAuditLogs] ([UserId], [Username], [EmployeeId], [EventType], [IpAddress], [UserAgent], [Detail])
            VALUES (@UserId, @Username, @EmployeeId, 'LOCKED_OUT', @IpAddress, @UserAgent, N'Sai mật khẩu 5 lần liên tiếp, khóa 15 phút.');

            SELECT CAST(0 AS BIT) AS [Success], N'ACCOUNT_LOCKED' AS [ErrorCode], N'Nhập sai mật khẩu quá 5 lần. Tài khoản bị khóa 15 phút.' AS [Message];
            RETURN;
        END
        ELSE
        BEGIN
            UPDATE [dbo].[Users] SET [FailedLoginCount] = @FailedCount WHERE [UserId] = @UserId;

            INSERT INTO [dbo].[LoginAuditLogs] ([UserId], [Username], [EmployeeId], [EventType], [IpAddress], [UserAgent], [Detail])
            VALUES (@UserId, @Username, @EmployeeId, 'LOGIN_FAILED', @IpAddress, @UserAgent, CONCAT(N'Sai mật khẩu lần ', @FailedCount));

            SELECT CAST(0 AS BIT) AS [Success], N'INVALID_CREDENTIALS' AS [ErrorCode], N'Sai tên đăng nhập hoặc mật khẩu.' AS [Message];
            RETURN;
        END
    END

    -- Đăng nhập thành công
    UPDATE [dbo].[Users]
    SET [FailedLoginCount] = 0,
        [LastLoginAt]      = @NowUtc
    WHERE [UserId] = @UserId;

    INSERT INTO [dbo].[LoginAuditLogs] ([UserId], [Username], [EmployeeId], [EventType], [IpAddress], [UserAgent], [Detail])
    VALUES (@UserId, @Username, @EmployeeId, 'LOGIN_SUCCESS', @IpAddress, @UserAgent, N'Đăng nhập thành công.');

    -- Kết quả 1: Thông tin người dùng & liên kết nhân sự HRM
    SELECT
        CAST(1 AS BIT) AS [Success],
        u.[UserId],
        u.[Username],
        u.[Email],
        u.[EmployeeId],
        u.[MustChangePassword],
        u.[SqlLoginName],
        u.[SqlDatabaseUserName],
        u.[LastLoginAt]
    FROM [dbo].[Users] u
    WHERE u.[UserId] = @UserId;

    -- Kết quả 2: Các vai trò & ánh xạ SQL Server Role của người dùng
    SELECT *
    FROM [dbo].[vw_UserEffectiveSqlRoles]
    WHERE [UserId] = @UserId;

    -- Kết quả 3: Danh sách Permission hiệu lực (loại trừ các quyền bị DENY)
    SELECT DISTINCT p.[PermissionCode], p.[ModuleName], p.[ResourceName], p.[ActionName]
    FROM [dbo].[UserRoles] ur
    INNER JOIN [dbo].[RolePermissions] rp ON rp.[RoleId] = ur.[RoleId] AND rp.[GrantType] = 'ALLOW'
    INNER JOIN [dbo].[Permissions] p      ON p.[PermissionId] = rp.[PermissionId] AND p.[IsDeleted] = 0
    WHERE ur.[UserId] = @UserId
      AND (ur.[ExpiresAt] IS NULL OR ur.[ExpiresAt] > @NowUtc)
      AND NOT EXISTS (
          SELECT 1 FROM [dbo].[UserPermissionOverrides] upo
          WHERE upo.[UserId] = @UserId
            AND upo.[PermissionId] = p.[PermissionId]
            AND upo.[GrantType] = 'DENY'
            AND (upo.[ExpiresAt] IS NULL OR upo.[ExpiresAt] > @NowUtc)
      );
END
GO

-- ============================================================================
-- PHẦN 5: DỮ LIỆU KHỞI TẠO MẪU (SEED DATA) CHO VAI TRÒ, SQL ROLE & QUYỀN HRM
-- Lý do thêm mới: Cung cấp sẵn bộ khung phân quyền 7 cấp chuẩn hóa để API
-- có thể vận hành ngay sau khi chạy script mà không bị trùng lặp khi chạy lại.
-- ============================================================================

-- 5.1. Seed 7 vai trò chuẩn theo thứ bậc quản lý
MERGE [dbo].[Roles] AS tgt
USING (VALUES
    ('ROL_SYS',  'SYS_ADMIN',       N'Quản trị hệ thống',           N'Toàn quyền quản trị hệ thống, tài khoản và phân quyền SQL Server', 1, 'Global'),
    ('ROL_HRM',  'HR_MANAGER',      N'Quản lý Nhân sự',             N'Quản lý toàn bộ hồ sơ nhân sự, hợp đồng, phòng ban, ca làm việc',  2, 'Global'),
    ('ROL_PAY',  'PAYROLL_OFFICER', N'Chuyên viên Lương - BH - Thuế', N'Tính lương chuẩn VN, bảo hiểm, thuế TNCN và chốt bảng công',     3, 'Global'),
    ('ROL_DPM',  'DEPT_MANAGER',    N'Trưởng phòng ban',            N'Quản lý nhân sự phòng, giao việc To-do Task và đánh giá KPI',       4, 'Department'),
    ('ROL_TLD',  'TEAM_LEAD',       N'Trưởng nhóm',                 N'Giao việc, kiểm thử To-do Task và theo dõi ca làm việc của nhóm',   5, 'Team'),
    ('ROL_EMP',  'EMPLOYEE',        N'Nhân viên',                   N'Tự phục vụ hồ sơ cá nhân, chấm công, xem lương, task và nhắn tin',  6, 'Self'),
    ('ROL_AUD',  'AUDITOR',         N'Kiểm toán / Chỉ đọc',         N'Chỉ đọc dữ liệu báo cáo và nhật ký hệ thống, không được chỉnh sửa', 7, 'Global')
) AS src ([RoleId], [RoleCode], [DisplayName], [Description], [ManagementLevel], [ScopeType])
ON tgt.[RoleId] = src.[RoleId]
WHEN NOT MATCHED BY TARGET THEN
    INSERT ([RoleId], [RoleCode], [DisplayName], [Description], [ManagementLevel], [ScopeType])
    VALUES (src.[RoleId], src.[RoleCode], src.[DisplayName], src.[Description], src.[ManagementLevel], src.[ScopeType]);
GO

-- 5.2. Seed ánh xạ giữa Role ứng dụng và SQL Server Database Role
MERGE [dbo].[SqlRoleMappings] AS tgt
USING (VALUES
    ('ROL_SYS', N'db_hrm_sysadmin',        N'db_owner',       1, N'Toàn quyền trên UserManagement & HRM tương đương db_owner'),
    ('ROL_HRM', N'db_hrm_hr_manager',      N'db_datawriter',  0, N'Đọc/ghi nghiệp vụ Nhân sự, Ca làm việc, Hồ sơ'),
    ('ROL_PAY', N'db_hrm_payroll_officer', N'db_datawriter',  0, N'Đọc/ghi nghiệp vụ Chấm công, Bảng lương, Bảo hiểm, Thuế TNCN'),
    ('ROL_DPM', N'db_hrm_dept_manager',    N'db_datareader',  0, N'Đọc dữ liệu phòng ban & thực thi thủ tục giao/đánh giá Task, KPI'),
    ('ROL_TLD', N'db_hrm_team_lead',       N'db_datareader',  0, N'Đọc dữ liệu nhóm & thực thi thủ tục kiểm thử To-do Task'),
    ('ROL_EMP', N'db_hrm_employee',        N'db_datareader',  0, N'Chỉ truy cập qua View/SP tự phục vụ của bản thân'),
    ('ROL_AUD', N'db_hrm_auditor',         N'db_datareader',  0, N'Chỉ được phép SELECT trên các bảng/view kiểm toán và báo cáo')
) AS src ([RoleId], [SqlRoleName], [SqlServerFixedRole], [CanExecuteAdminProc], [Description])
ON tgt.[RoleId] = src.[RoleId]
WHEN NOT MATCHED BY TARGET THEN
    INSERT ([RoleId], [SqlRoleName], [SqlServerFixedRole], [CanExecuteAdminProc], [Description])
    VALUES (src.[RoleId], src.[SqlRoleName], src.[SqlServerFixedRole], src.[CanExecuteAdminProc], src.[Description]);
GO

-- 5.3. Seed danh mục quyền chi tiết (Permissions) phủ đủ 5 phân hệ HRM + UserManagement
MERGE [dbo].[Permissions] AS tgt
USING (VALUES
    ('PRM_EMP_R',  'HRM.Employee.Read',       N'HRM',            N'Employee',   'Read',      N'Xem hồ sơ nhân sự'),
    ('PRM_EMP_W',  'HRM.Employee.Write',      N'HRM',            N'Employee',   'Write',     N'Thêm/sửa hồ sơ nhân sự, bằng cấp, bảo hiểm, kinh nghiệm'),
    ('PRM_EMP_D',  'HRM.Employee.Delete',     N'HRM',            N'Employee',   'Delete',    N'Xóa mềm hồ sơ nhân sự'),
    ('PRM_EMP_RO', 'HRM.Employee.ReadOwn',    N'HRM',            N'Employee',   'Read',      N'Tự xem hồ sơ cá nhân'),
    ('PRM_DEP_M',  'HRM.Department.Manage',   N'HRM',            N'Department', 'Manage',    N'Quản lý cây phòng ban và chức vụ'),
    ('PRM_SHF_M',  'HRM.Shift.Manage',        N'Attendance',     N'Shift',      'Manage',    N'Cấu hình loại ca, ca làm việc và phân ca'),
    ('PRM_ATT_CI', 'HRM.Attendance.CheckIn',  N'Attendance',     N'Attendance', 'Write',     N'Chấm công vào/ra theo ca'),
    ('PRM_ATT_R',  'HRM.Attendance.Read',     N'Attendance',     N'Attendance', 'Read',      N'Xem bảng công và lịch sử chấm công'),
    ('PRM_ATT_A',  'HRM.Attendance.Approve',  N'Attendance',     N'Attendance', 'Approve',   N'Duyệt đơn nghỉ phép, tăng ca và chốt công'),
    ('PRM_TSK_R',  'HRM.Task.Read',           N'Task',           N'TodoTask',   'Read',      N'Xem danh sách công việc'), -- Sửa: Dịch mô tả quyền sang tiếng Việt.
    ('PRM_TSK_AS', 'HRM.Task.Assign',         N'Task',           N'TodoTask',   'Write',     N'Giao công việc theo cấp bậc/phòng ban'), -- Sửa: Dịch mô tả quyền sang tiếng Việt.
    ('PRM_TSK_TS', 'HRM.Task.Test',           N'Task',           N'TodoTask',   'Evaluate',  N'Thực hiện bước kiểm thử trên bảng theo dõi công việc'), -- Sửa: Dịch mô tả quyền sang tiếng Việt.
    ('PRM_TSK_EV', 'HRM.Task.Evaluate',       N'Task',           N'TodoTask',   'Evaluate',  N'Hoàn thành và chấm điểm thang 10 (5 sao) cho công việc'), -- Sửa: Dịch mô tả quyền sang tiếng Việt.
    ('PRM_KPI_R',  'HRM.KPI.Read',            N'KPI',            N'KpiSummary', 'Read',      N'Xem báo cáo KPI'),
    ('PRM_KPI_C',  'HRM.KPI.Calculate',       N'KPI',            N'KpiSummary', 'Calculate', N'Chạy tính KPI từ bảng theo dõi công việc'), -- Sửa: Dịch mô tả quyền sang tiếng Việt.
    ('PRM_PAY_R',  'HRM.Payroll.Read',        N'Payroll',        N'Pay',        'Read',      N'Xem bảng lương toàn công ty'),
    ('PRM_PAY_RO', 'HRM.Payroll.ReadOwn',     N'Payroll',        N'Pay',        'Read',      N'Tự xem phiếu lương cá nhân'),
    ('PRM_PAY_C',  'HRM.Payroll.Calculate',   N'Payroll',        N'Pay',        'Calculate', N'Chạy tính lương chuẩn Việt Nam (BHXH/BHYT/BHTN/TNCN)'),
    ('PRM_PAY_A',  'HRM.Payroll.Approve',     N'Payroll',        N'Pay',        'Approve',   N'Phê duyệt và khóa kỳ lương'),
    ('PRM_CHT_S',  'HRM.Chat.Send',           N'Chat',           N'Message',    'Write',     N'Nhắn tin nội bộ trong nền tảng'),
    ('PRM_CHT_M',  'HRM.Chat.ManageGroup',    N'Chat',           N'Conversation','Manage',   N'Tạo và quản trị nhóm chat phòng ban/dự án'),
    ('PRM_UM_M',   'UM.User.Manage',          N'UserManagement', N'Users',      'Manage',    N'Quản lý tài khoản đăng nhập và khóa/mở khóa'),
    ('PRM_UM_SQL', 'UM.Role.SyncSql',         N'UserManagement', N'SqlRole',    'SyncSql',   N'Đồng bộ phân quyền giữa ứng dụng và SQL Server Role'),
    ('PRM_AUD_R',  'UM.Audit.Read',           N'UserManagement', N'AuditLog',   'Read',      N'Xem nhật ký đăng nhập và nhật ký bảo mật')
) AS src ([PermissionId], [PermissionCode], [ModuleName], [ResourceName], [ActionName], [Description])
ON tgt.[PermissionId] = src.[PermissionId]
WHEN NOT MATCHED BY TARGET THEN
    INSERT ([PermissionId], [PermissionCode], [ModuleName], [ResourceName], [ActionName], [Description])
    VALUES (src.[PermissionId], src.[PermissionCode], src.[ModuleName], src.[ResourceName], src.[ActionName], src.[Description]);
GO

-- Thêm mới: Dịch mô tả quyền về công việc đã có trong cơ sở dữ liệu; chỉ đổi mô tả còn giữ giá trị mặc định cũ.
UPDATE [dbo].[Permissions] SET [Description] = N'Xem danh sách công việc' WHERE [PermissionId] = 'PRM_TSK_R' AND [Description] COLLATE Latin1_General_100_BIN2 = N'Xem danh sách To-do Task';
UPDATE [dbo].[Permissions] SET [Description] = N'Giao công việc theo cấp bậc/phòng ban' WHERE [PermissionId] = 'PRM_TSK_AS' AND [Description] COLLATE Latin1_General_100_BIN2 = N'Giao To-do Task theo cấp bậc/phòng ban';
UPDATE [dbo].[Permissions] SET [Description] = N'Hoàn thành và chấm điểm thang 10 (5 sao) cho công việc' WHERE [PermissionId] = 'PRM_TSK_EV' AND [Description] COLLATE Latin1_General_100_BIN2 = N'Hoàn thành và chấm điểm thang 10 (5 sao) cho To-do Task';
UPDATE [dbo].[Permissions] SET [Description] = N'Chạy tính KPI từ bảng theo dõi công việc' WHERE [PermissionId] = 'PRM_KPI_C' AND [Description] COLLATE Latin1_General_100_BIN2 = N'Chạy tính KPI từ To-do Task';
UPDATE [dbo].[Permissions] SET [Description] = N'Thực hiện bước kiểm thử trên bảng theo dõi công việc' WHERE [PermissionId] = 'PRM_TSK_TS' AND [Description] COLLATE Latin1_General_100_BIN2 = N'Thực hiện bước Kiểm thử (Testing) trên To-do Task';
GO

-- 5.4. Gán ma trận quyền mặc định cho từng vai trò
;WITH SeedRolePerms AS (
    -- SysAdmin: Toàn bộ quyền
    SELECT 'ROL_SYS' AS [RoleId], [PermissionId], 'ALLOW' AS [GrantType] FROM [dbo].[Permissions]
    UNION ALL
    -- HR Manager: Nhân sự, phòng ban, ca làm việc, chấm công, KPI, chat
    SELECT 'ROL_HRM', [PermissionId], 'ALLOW' FROM [dbo].[Permissions]
    WHERE [PermissionId] IN ('PRM_EMP_R','PRM_EMP_W','PRM_EMP_D','PRM_EMP_RO','PRM_DEP_M','PRM_SHF_M','PRM_ATT_CI','PRM_ATT_R','PRM_ATT_A','PRM_TSK_R','PRM_TSK_AS','PRM_TSK_EV','PRM_KPI_R','PRM_KPI_C','PRM_PAY_RO','PRM_CHT_S','PRM_CHT_M')
    UNION ALL
    -- Payroll Officer: Xem nhân sự, chấm công, KPI, tính/duyệt lương
    SELECT 'ROL_PAY', [PermissionId], 'ALLOW' FROM [dbo].[Permissions]
    WHERE [PermissionId] IN ('PRM_EMP_R','PRM_EMP_RO','PRM_ATT_CI','PRM_ATT_R','PRM_KPI_R','PRM_KPI_C','PRM_PAY_R','PRM_PAY_RO','PRM_PAY_C','PRM_PAY_A','PRM_CHT_S')
    UNION ALL
    -- Dept Manager: Xem nhân sự phòng, duyệt phép/OT, giao & đánh giá To-do Task, xem KPI, quản lý nhóm chat
    SELECT 'ROL_DPM', [PermissionId], 'ALLOW' FROM [dbo].[Permissions]
    WHERE [PermissionId] IN ('PRM_EMP_R','PRM_EMP_RO','PRM_ATT_CI','PRM_ATT_R','PRM_ATT_A','PRM_TSK_R','PRM_TSK_AS','PRM_TSK_TS','PRM_TSK_EV','PRM_KPI_R','PRM_PAY_RO','PRM_CHT_S','PRM_CHT_M')
    UNION ALL
    -- Team Lead: Giao & kiểm thử To-do Task, chấm công, chat
    SELECT 'ROL_TLD', [PermissionId], 'ALLOW' FROM [dbo].[Permissions]
    WHERE [PermissionId] IN ('PRM_EMP_RO','PRM_ATT_CI','PRM_ATT_R','PRM_TSK_R','PRM_TSK_AS','PRM_TSK_TS','PRM_KPI_R','PRM_PAY_RO','PRM_CHT_S','PRM_CHT_M')
    UNION ALL
    -- Employee: Tự phục vụ hồ sơ, chấm công, xem task/lương cá nhân, nhắn tin
    SELECT 'ROL_EMP', [PermissionId], 'ALLOW' FROM [dbo].[Permissions]
    WHERE [PermissionId] IN ('PRM_EMP_RO','PRM_ATT_CI','PRM_TSK_R','PRM_PAY_RO','PRM_CHT_S')
    UNION ALL
    -- Auditor: Chỉ đọc báo cáo & nhật ký
    SELECT 'ROL_AUD', [PermissionId], 'ALLOW' FROM [dbo].[Permissions]
    WHERE [PermissionId] IN ('PRM_EMP_R','PRM_ATT_R','PRM_TSK_R','PRM_KPI_R','PRM_PAY_R','PRM_AUD_R')
)
MERGE [dbo].[RolePermissions] AS tgt
USING SeedRolePerms AS src
ON tgt.[RoleId] = src.[RoleId] AND tgt.[PermissionId] = src.[PermissionId]
WHEN NOT MATCHED BY TARGET THEN
    INSERT ([RoleId], [PermissionId], [GrantType])
    VALUES (src.[RoleId], src.[PermissionId], src.[GrantType]);
GO

-- ============================================================================
-- PHẦN 6: CẤP QUYỀN ĐỐI TƯỢNG TRỰC TIẾP TRÊN SQL SERVER (GRANT / DENY)
-- Lý do thêm mới: Thực thi bảo mật theo nguyên tắc đặc quyền tối thiểu (Least Privilege)
-- ngay ở tầng SQL Server Database Engine cho các vai trò db_hrm_*.
-- ============================================================================

-- Quản trị hệ thống được toàn quyền trên schema dbo của UserManagement
GRANT CONTROL ON SCHEMA::[dbo] TO [db_hrm_sysadmin];
GO

-- Các vai trò nghiệp vụ được phép thực thi thủ tục đăng nhập và kiểm tra quyền
-- Thêm mới: chỉ cấp hoặc từ chối quyền khi đối tượng tồn tại, tránh lỗi dây chuyền.
IF OBJECT_ID(N'[dbo].[sp_LoginUser]') IS NOT NULL GRANT EXECUTE ON OBJECT::[dbo].[sp_LoginUser]           TO [db_hrm_hr_manager], [db_hrm_payroll_officer], [db_hrm_dept_manager], [db_hrm_team_lead], [db_hrm_employee], [db_hrm_auditor];
IF OBJECT_ID(N'[dbo].[sp_CheckUserPermission]') IS NOT NULL GRANT EXECUTE ON OBJECT::[dbo].[sp_CheckUserPermission] TO [db_hrm_hr_manager], [db_hrm_payroll_officer], [db_hrm_dept_manager], [db_hrm_team_lead], [db_hrm_employee], [db_hrm_auditor];
IF OBJECT_ID(N'[dbo].[vw_UserEffectiveSqlRoles]') IS NOT NULL GRANT SELECT  ON OBJECT::[dbo].[vw_UserEffectiveSqlRoles] TO [db_hrm_hr_manager], [db_hrm_auditor];
GO

-- Chỉ SysAdmin được phép đồng bộ thành viên vào SQL Server Database Role
-- Thêm mới: chỉ cấp hoặc từ chối quyền khi đối tượng tồn tại, tránh lỗi dây chuyền.
IF OBJECT_ID(N'[dbo].[sp_SyncUserToSqlRole]') IS NOT NULL GRANT EXECUTE ON OBJECT::[dbo].[sp_SyncUserToSqlRole] TO [db_hrm_sysadmin];
IF OBJECT_ID(N'[dbo].[sp_SyncUserToSqlRole]') IS NOT NULL DENY  EXECUTE ON OBJECT::[dbo].[sp_SyncUserToSqlRole] TO [db_hrm_employee], [db_hrm_auditor], [db_hrm_team_lead];
GO

-- Kiểm toán viên chỉ được phép đọc bảng nhật ký và vai trò, bị chặn mọi thao tác ghi/xóa
-- Thêm mới: chỉ cấp hoặc từ chối quyền khi đối tượng tồn tại, tránh lỗi dây chuyền.
IF OBJECT_ID(N'[dbo].[LoginAuditLogs]') IS NOT NULL GRANT SELECT ON OBJECT::[dbo].[LoginAuditLogs]    TO [db_hrm_auditor];
IF OBJECT_ID(N'[dbo].[SecurityAuditLogs]') IS NOT NULL GRANT SELECT ON OBJECT::[dbo].[SecurityAuditLogs] TO [db_hrm_auditor];
IF OBJECT_ID(N'[dbo].[Roles]') IS NOT NULL GRANT SELECT ON OBJECT::[dbo].[Roles]             TO [db_hrm_auditor];
IF OBJECT_ID(N'[dbo].[SqlRoleMappings]') IS NOT NULL GRANT SELECT ON OBJECT::[dbo].[SqlRoleMappings]   TO [db_hrm_auditor];
DENY  INSERT, UPDATE, DELETE ON SCHEMA::[dbo]     TO [db_hrm_auditor];
GO

-- Chặn nhân viên thường truy vấn trực tiếp bảng mật khẩu [Users] (chỉ đi qua SP)
-- Thêm mới: chỉ cấp hoặc từ chối quyền khi đối tượng tồn tại, tránh lỗi dây chuyền.
IF OBJECT_ID(N'[dbo].[Users]') IS NOT NULL DENY SELECT, INSERT, UPDATE, DELETE ON OBJECT::[dbo].[Users] TO [db_hrm_employee];
GO


-- ============================================================================
-- PHẦN MỞ RỘNG: ĐA CÔNG TY (MULTI-COMPANY) & PHÂN QUYỀN MODULE (SHARED PROJECT)
-- Thêm mới: Hỗ trợ cây công ty mẹ - con (A thấy A, AB, AC; AB chỉ thấy AB),
-- và phân quyền sử dụng các module API (HRM, CRM...) ngay khi đăng nhập.
-- ============================================================================
USE [UserManagement];
GO

-- 1. Bảng [Company]: Cây tổng công ty và công ty con
IF OBJECT_ID(N'[dbo].[Company]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[Company] (
        [Id]               VARCHAR(50)    NOT NULL CONSTRAINT [PK_Company] PRIMARY KEY,
        [CompanyCode]      VARCHAR(50)    NOT NULL CONSTRAINT [UQ_Company_Code] UNIQUE,
        [DisplayName]      NVARCHAR(200)  NOT NULL,
        [ParentCompanyId]  VARCHAR(50)    NULL,
        [HierarchyPath]    VARCHAR(500)   NOT NULL CONSTRAINT [DF_Company_Path] DEFAULT '/',
        [HierarchyLevel]   INT            NOT NULL CONSTRAINT [DF_Company_Level] DEFAULT 0,
        [TaxCode]          VARCHAR(50)    NULL,
        [Address]          NVARCHAR(300)  NULL,
        [IsActive]         BIT            NOT NULL CONSTRAINT [DF_Company_IsActive] DEFAULT 1,
        [IsDeleted]        BIT            NOT NULL CONSTRAINT [DF_Company_IsDeleted] DEFAULT 0,
        [CreateTime]       DATETIME2(0)   NOT NULL CONSTRAINT [DF_Company_CreateTime] DEFAULT SYSDATETIME(),
        [UpdateTime]       DATETIME2(0)   NULL,
        [UpdateBy]         VARCHAR(50)    NULL
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [Company] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'Company', @Columns=N'[
{"column": "Id", "type": "VARCHAR(50)", "nullable": 0, "mode": "key"},
{"column": "CompanyCode", "type": "VARCHAR(50)", "nullable": 0, "mode": "normal"},
{"column": "DisplayName", "type": "NVARCHAR(200)", "nullable": 0, "mode": "normal"},
{"column": "ParentCompanyId", "type": "VARCHAR(50)", "nullable": 1, "mode": "normal", "refTable": "Company", "refColumn": "Id"},
{"column": "HierarchyPath", "type": "VARCHAR(500)", "nullable": 0, "mode": "normal", "default": "(''/'')", "defaultName": "DF_Company_Path"},
{"column": "HierarchyLevel", "type": "INT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_Company_Level"},
{"column": "TaxCode", "type": "VARCHAR(50)", "nullable": 1, "mode": "normal"},
{"column": "Address", "type": "NVARCHAR(300)", "nullable": 1, "mode": "normal"},
{"column": "IsActive", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(1)", "defaultName": "DF_Company_IsActive"},
{"column": "IsDeleted", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_Company_IsDeleted"},
{"column": "CreateTime", "type": "DATETIME2(0)", "nullable": 0, "mode": "normal", "default": "(SYSDATETIME())", "defaultName": "DF_Company_CreateTime"},
{"column": "UpdateTime", "type": "DATETIME2(0)", "nullable": 1, "mode": "normal"},
{"column": "UpdateBy", "type": "VARCHAR(50)", "nullable": 1, "mode": "normal"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [Company].
EXEC #ContellationEnsureKey @Table=N'Company', @Constraint=N'PK_Company', @Kind=N'PRIMARY KEY', @Columns=N'["Id"]', @Definition=N'CONSTRAINT [PK_Company] PRIMARY KEY ([Id])';
EXEC #ContellationEnsureKey @Table=N'Company', @Constraint=N'UQ_Company_Code', @Kind=N'UNIQUE', @Columns=N'["CompanyCode"]', @Definition=N'CONSTRAINT [UQ_Company_Code] UNIQUE ([CompanyCode])';
GO

-- Chỉnh sửa: tạo khóa ngoại của [Company] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'Company', @Column=N'ParentCompanyId', @RefTable=N'Company', @RefColumn=N'Id', @Constraint=N'FK_Company_Parent';
GO

-- Chỉnh sửa: tạo index cả khi [Company] đã tồn tại, nếu index trước đó chưa được tạo.
EXEC #ContellationEnsureIndex @Table=N'Company', @Index=N'IX_Company_Parent', @Sql=N'CREATE INDEX [IX_Company_Parent] ON [dbo].[Company]([ParentCompanyId]);';
GO


-- 2. Bảng [UserCompanyAccess]: Phân quyền phạm vi công ty cho từng tài khoản
-- AccessScope = 'Self' (chỉ thấy chính công ty đó) | 'IncludeSubsidiaries' (thấy cả công ty con)
IF OBJECT_ID(N'[dbo].[UserCompanyAccess]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[UserCompanyAccess] (
        [Id]               INT IDENTITY(1,1) NOT NULL CONSTRAINT [PK_UserCompanyAccess] PRIMARY KEY,
        [UserId]           UNIQUEIDENTIFIER  NOT NULL,
        [CompanyId]        VARCHAR(50)       NOT NULL,
        [AccessScope]      VARCHAR(30)       NOT NULL CONSTRAINT [DF_UserCompanyAccess_Scope] DEFAULT 'Self'
                           CONSTRAINT [CK_UserCompanyAccess_Scope] CHECK ([AccessScope] IN ('Self', 'IncludeSubsidiaries')),
        [IsDefault]        BIT               NOT NULL CONSTRAINT [DF_UserCompanyAccess_IsDefault] DEFAULT 0,
        [AssignedBy]       VARCHAR(50)       NULL,
        [CreateTime]       DATETIME2(0)      NOT NULL CONSTRAINT [DF_UserCompanyAccess_CreateTime] DEFAULT SYSDATETIME(),
        CONSTRAINT [UQ_UserCompanyAccess_User_Company] UNIQUE ([UserId], [CompanyId])
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [UserCompanyAccess] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'UserCompanyAccess', @Columns=N'[
{"column": "Id", "type": "INT IDENTITY(1,1) NOT NULL", "nullable": 0, "mode": "identity"},
{"column": "UserId", "type": "UNIQUEIDENTIFIER", "nullable": 0, "mode": "normal", "refTable": "Users", "refColumn": "UserId"},
{"column": "CompanyId", "type": "VARCHAR(50)", "nullable": 0, "mode": "normal", "refTable": "Company", "refColumn": "Id"},
{"column": "AccessScope", "type": "VARCHAR(30)", "nullable": 0, "mode": "normal", "default": "(''Self'')", "defaultName": "DF_UserCompanyAccess_Scope", "check": "([AccessScope] IN (''Self'', ''IncludeSubsidiaries''))", "checkName": "CK_UserCompanyAccess_Scope"},
{"column": "IsDefault", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_UserCompanyAccess_IsDefault"},
{"column": "AssignedBy", "type": "VARCHAR(50)", "nullable": 1, "mode": "normal"},
{"column": "CreateTime", "type": "DATETIME2(0)", "nullable": 0, "mode": "normal", "default": "(SYSDATETIME())", "defaultName": "DF_UserCompanyAccess_CreateTime"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [UserCompanyAccess].
EXEC #ContellationEnsureKey @Table=N'UserCompanyAccess', @Constraint=N'UQ_UserCompanyAccess_User_Company', @Kind=N'UNIQUE', @Columns=N'["UserId","CompanyId"]', @Definition=N'CONSTRAINT [UQ_UserCompanyAccess_User_Company] UNIQUE ([UserId], [CompanyId])';
EXEC #ContellationEnsureKey @Table=N'UserCompanyAccess', @Constraint=N'PK_UserCompanyAccess', @Kind=N'PRIMARY KEY', @Columns=N'["Id"]', @Definition=N'CONSTRAINT [PK_UserCompanyAccess] PRIMARY KEY ([Id])';
GO

-- Chỉnh sửa: tạo khóa ngoại của [UserCompanyAccess] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'UserCompanyAccess', @Column=N'UserId', @RefTable=N'Users', @RefColumn=N'UserId', @Constraint=N'FK_UserCompanyAccess_User';
EXEC #ContellationEnsureForeignKey @Table=N'UserCompanyAccess', @Column=N'CompanyId', @RefTable=N'Company', @RefColumn=N'Id', @Constraint=N'FK_UserCompanyAccess_Company';
GO


-- 3. Bảng [AppModule]: Danh mục các Shared Project / Module của hệ thống (HRM, CRM...)
IF OBJECT_ID(N'[dbo].[AppModule]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[AppModule] (
        [Id]               VARCHAR(50)    NOT NULL CONSTRAINT [PK_AppModule] PRIMARY KEY,
        [ModuleCode]       VARCHAR(50)    NOT NULL CONSTRAINT [UQ_AppModule_Code] UNIQUE,
        [DisplayName]      NVARCHAR(150)  NOT NULL,
        [Description]      NVARCHAR(500)  NULL,
        [IsActive]         BIT            NOT NULL CONSTRAINT [DF_AppModule_IsActive] DEFAULT 1,
        [CreateTime]       DATETIME2(0)   NOT NULL CONSTRAINT [DF_AppModule_CreateTime] DEFAULT SYSDATETIME()
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [AppModule] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'AppModule', @Columns=N'[
{"column": "Id", "type": "VARCHAR(50)", "nullable": 0, "mode": "key"},
{"column": "ModuleCode", "type": "VARCHAR(50)", "nullable": 0, "mode": "normal"},
{"column": "DisplayName", "type": "NVARCHAR(150)", "nullable": 0, "mode": "normal"},
{"column": "Description", "type": "NVARCHAR(500)", "nullable": 1, "mode": "normal"},
{"column": "IsActive", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(1)", "defaultName": "DF_AppModule_IsActive"},
{"column": "CreateTime", "type": "DATETIME2(0)", "nullable": 0, "mode": "normal", "default": "(SYSDATETIME())", "defaultName": "DF_AppModule_CreateTime"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [AppModule].
EXEC #ContellationEnsureKey @Table=N'AppModule', @Constraint=N'PK_AppModule', @Kind=N'PRIMARY KEY', @Columns=N'["Id"]', @Definition=N'CONSTRAINT [PK_AppModule] PRIMARY KEY ([Id])';
EXEC #ContellationEnsureKey @Table=N'AppModule', @Constraint=N'UQ_AppModule_Code', @Kind=N'UNIQUE', @Columns=N'["ModuleCode"]', @Definition=N'CONSTRAINT [UQ_AppModule_Code] UNIQUE ([ModuleCode])';
GO


-- 4. Bảng [CompanyModule]: Đăng ký module mà từng công ty được phép sử dụng
IF OBJECT_ID(N'[dbo].[CompanyModule]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[CompanyModule] (
        [Id]               INT IDENTITY(1,1) NOT NULL CONSTRAINT [PK_CompanyModule] PRIMARY KEY,
        [CompanyId]        VARCHAR(50)       NOT NULL,
        [ModuleId]         VARCHAR(50)       NOT NULL,
        [IsEnabled]        BIT               NOT NULL CONSTRAINT [DF_CompanyModule_Enabled] DEFAULT 1,
        [LicenseExpiresAt] DATETIME2(0)      NULL,
        [CreateTime]       DATETIME2(0)      NOT NULL CONSTRAINT [DF_CompanyModule_CreateTime] DEFAULT SYSDATETIME(),
        CONSTRAINT [UQ_CompanyModule_Company_Module] UNIQUE ([CompanyId], [ModuleId])
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [CompanyModule] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'CompanyModule', @Columns=N'[
{"column": "Id", "type": "INT IDENTITY(1,1) NOT NULL", "nullable": 0, "mode": "identity"},
{"column": "CompanyId", "type": "VARCHAR(50)", "nullable": 0, "mode": "normal", "refTable": "Company", "refColumn": "Id"},
{"column": "ModuleId", "type": "VARCHAR(50)", "nullable": 0, "mode": "normal", "refTable": "AppModule", "refColumn": "Id"},
{"column": "IsEnabled", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(1)", "defaultName": "DF_CompanyModule_Enabled"},
{"column": "LicenseExpiresAt", "type": "DATETIME2(0)", "nullable": 1, "mode": "normal"},
{"column": "CreateTime", "type": "DATETIME2(0)", "nullable": 0, "mode": "normal", "default": "(SYSDATETIME())", "defaultName": "DF_CompanyModule_CreateTime"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [CompanyModule].
EXEC #ContellationEnsureKey @Table=N'CompanyModule', @Constraint=N'UQ_CompanyModule_Company_Module', @Kind=N'UNIQUE', @Columns=N'["CompanyId","ModuleId"]', @Definition=N'CONSTRAINT [UQ_CompanyModule_Company_Module] UNIQUE ([CompanyId], [ModuleId])';
EXEC #ContellationEnsureKey @Table=N'CompanyModule', @Constraint=N'PK_CompanyModule', @Kind=N'PRIMARY KEY', @Columns=N'["Id"]', @Definition=N'CONSTRAINT [PK_CompanyModule] PRIMARY KEY ([Id])';
GO

-- Chỉnh sửa: tạo khóa ngoại của [CompanyModule] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'CompanyModule', @Column=N'CompanyId', @RefTable=N'Company', @RefColumn=N'Id', @Constraint=N'FK_CompanyModule_Company';
EXEC #ContellationEnsureForeignKey @Table=N'CompanyModule', @Column=N'ModuleId', @RefTable=N'AppModule', @RefColumn=N'Id', @Constraint=N'FK_CompanyModule_Module';
GO


-- 5. Bảng [UserModuleAccess]: Phân quyền chi tiết ALLOW/DENY module cho từng tài khoản
IF OBJECT_ID(N'[dbo].[UserModuleAccess]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[UserModuleAccess] (
        [Id]               INT IDENTITY(1,1) NOT NULL CONSTRAINT [PK_UserModuleAccess] PRIMARY KEY,
        [UserId]           UNIQUEIDENTIFIER  NOT NULL,
        [ModuleId]         VARCHAR(50)       NOT NULL,
        [CompanyId]        VARCHAR(50)       NULL,
        [Effect]           VARCHAR(10)       NOT NULL CONSTRAINT [DF_UserModuleAccess_Effect] DEFAULT 'ALLOW'
                           CONSTRAINT [CK_UserModuleAccess_Effect] CHECK ([Effect] IN ('ALLOW', 'DENY')),
        [AssignedBy]       VARCHAR(50)       NULL,
        [CreateTime]       DATETIME2(0)      NOT NULL CONSTRAINT [DF_UserModuleAccess_CreateTime] DEFAULT SYSDATETIME()
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [UserModuleAccess] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'UserModuleAccess', @Columns=N'[
{"column": "Id", "type": "INT IDENTITY(1,1) NOT NULL", "nullable": 0, "mode": "identity"},
{"column": "UserId", "type": "UNIQUEIDENTIFIER", "nullable": 0, "mode": "normal", "refTable": "Users", "refColumn": "UserId"},
{"column": "ModuleId", "type": "VARCHAR(50)", "nullable": 0, "mode": "normal", "refTable": "AppModule", "refColumn": "Id"},
{"column": "CompanyId", "type": "VARCHAR(50)", "nullable": 1, "mode": "normal", "refTable": "Company", "refColumn": "Id"},
{"column": "Effect", "type": "VARCHAR(10)", "nullable": 0, "mode": "normal", "default": "(''ALLOW'')", "defaultName": "DF_UserModuleAccess_Effect", "check": "([Effect] IN (''ALLOW'', ''DENY''))", "checkName": "CK_UserModuleAccess_Effect"},
{"column": "AssignedBy", "type": "VARCHAR(50)", "nullable": 1, "mode": "normal"},
{"column": "CreateTime", "type": "DATETIME2(0)", "nullable": 0, "mode": "normal", "default": "(SYSDATETIME())", "defaultName": "DF_UserModuleAccess_CreateTime"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [UserModuleAccess].
EXEC #ContellationEnsureKey @Table=N'UserModuleAccess', @Constraint=N'PK_UserModuleAccess', @Kind=N'PRIMARY KEY', @Columns=N'["Id"]', @Definition=N'CONSTRAINT [PK_UserModuleAccess] PRIMARY KEY ([Id])';
GO

-- Chỉnh sửa: tạo khóa ngoại của [UserModuleAccess] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'UserModuleAccess', @Column=N'UserId', @RefTable=N'Users', @RefColumn=N'UserId', @Constraint=N'FK_UserModuleAccess_User';
EXEC #ContellationEnsureForeignKey @Table=N'UserModuleAccess', @Column=N'ModuleId', @RefTable=N'AppModule', @RefColumn=N'Id', @Constraint=N'FK_UserModuleAccess_Module';
EXEC #ContellationEnsureForeignKey @Table=N'UserModuleAccess', @Column=N'CompanyId', @RefTable=N'Company', @RefColumn=N'Id', @Constraint=N'FK_UserModuleAccess_Company';
GO

-- Chỉnh sửa: tạo index cả khi [UserModuleAccess] đã tồn tại, nếu index trước đó chưa được tạo.
EXEC #ContellationEnsureIndex @Table=N'UserModuleAccess', @Index=N'IX_UserModuleAccess_User', @Sql=N'CREATE INDEX [IX_UserModuleAccess_User] ON [dbo].[UserModuleAccess]([UserId], [ModuleId]);';
GO


-- 6. Hàm Inline Table-Valued Function: Trả danh sách CompanyId mà @UserId được quyền nhìn thấy
-- Quy tắc: Tổng công ty A (IncludeSubsidiaries) thấy A, AB, AC; Công ty con AB chỉ thấy AB (không thấy AC).
CREATE OR ALTER FUNCTION [dbo].[fn_UserVisibleCompanies](@UserId UNIQUEIDENTIFIER)
RETURNS TABLE
AS
RETURN
(
    WITH DirectAccess AS (
        SELECT uca.[CompanyId], uca.[AccessScope], uca.[IsDefault]
        FROM [dbo].[UserCompanyAccess] uca
        INNER JOIN [dbo].[Company] c ON c.[Id] = uca.[CompanyId] AND c.[IsActive] = 1 AND c.[IsDeleted] = 0
        WHERE uca.[UserId] = @UserId
    ),
    CompanyTree AS (
        -- Nút gốc mà người dùng được gán trực tiếp
        SELECT da.[CompanyId], da.[AccessScope], da.[IsDefault]
        FROM DirectAccess da
        UNION ALL
        -- Đệ quy xuống công ty con chỉ khi AccessScope = 'IncludeSubsidiaries'
        SELECT child.[Id] AS [CompanyId], ct.[AccessScope], CAST(0 AS BIT) AS [IsDefault]
        FROM CompanyTree ct
        INNER JOIN [dbo].[Company] child ON child.[ParentCompanyId] = ct.[CompanyId]
        WHERE ct.[AccessScope] = 'IncludeSubsidiaries'
          AND child.[IsActive] = 1
          AND child.[IsDeleted] = 0
    )
    SELECT
        [CompanyId],
        CAST(MAX(CAST([IsDefault] AS INT)) AS BIT) AS [IsDefault]
    FROM CompanyTree
    GROUP BY [CompanyId]
);
GO

-- 7. Stored Procedure: Lấy danh sách công ty người dùng được phép truy cập
CREATE OR ALTER PROCEDURE [dbo].[sp_GetUserAccessibleCompanies]
    @UserId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    -- SYS_ADMIN thấy toàn bộ công ty đang hoạt động
    IF EXISTS (
        SELECT 1
        FROM [dbo].[UserRoles] ur
        INNER JOIN [dbo].[Roles] r ON r.[RoleId] = ur.[RoleId]
        WHERE ur.[UserId] = @UserId AND r.[RoleCode] = 'SYS_ADMIN'
    )
    BEGIN
        SELECT
            c.[Id],
            c.[CompanyCode],
            c.[DisplayName],
            c.[ParentCompanyId],
            c.[HierarchyPath],
            c.[HierarchyLevel],
            c.[TaxCode],
            c.[Address],
            c.[IsActive],
            CAST(CASE WHEN c.[ParentCompanyId] IS NULL THEN 1 ELSE 0 END AS BIT) AS [IsDefault]
        FROM [dbo].[Company] c
        WHERE c.[IsActive] = 1 AND c.[IsDeleted] = 0
        ORDER BY c.[HierarchyLevel], c.[CompanyCode];
        RETURN;
    END

    SELECT
        c.[Id],
        c.[CompanyCode],
        c.[DisplayName],
        c.[ParentCompanyId],
        c.[HierarchyPath],
        c.[HierarchyLevel],
        c.[TaxCode],
        c.[Address],
        c.[IsActive],
        v.[IsDefault]
    FROM [dbo].[fn_UserVisibleCompanies](@UserId) v
    INNER JOIN [dbo].[Company] c ON c.[Id] = v.[CompanyId]
    ORDER BY v.[IsDefault] DESC, c.[HierarchyLevel], c.[CompanyCode];
END
GO

-- 8. Stored Procedure: Lấy danh sách Module (Shared Project) được phép dùng khi đăng nhập
CREATE OR ALTER PROCEDURE [dbo].[sp_GetUserAllowedModules]
    @UserId    UNIQUEIDENTIFIER,
    @CompanyId VARCHAR(50) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    -- SYS_ADMIN được quyền truy cập toàn bộ Module đang bật
    IF EXISTS (
        SELECT 1
        FROM [dbo].[UserRoles] ur
        INNER JOIN [dbo].[Roles] r ON r.[RoleId] = ur.[RoleId]
        WHERE ur.[UserId] = @UserId AND r.[RoleCode] = 'SYS_ADMIN'
    )
    BEGIN
        SELECT m.[Id], m.[ModuleCode], m.[DisplayName], m.[Description], m.[IsActive]
        FROM [dbo].[AppModule] m
        WHERE m.[IsActive] = 1
        ORDER BY m.[ModuleCode];
        RETURN;
    END

    SELECT DISTINCT m.[Id], m.[ModuleCode], m.[DisplayName], m.[Description], m.[IsActive]
    FROM [dbo].[AppModule] m
    INNER JOIN [dbo].[UserModuleAccess] uma
        ON uma.[ModuleId] = m.[Id]
       AND uma.[UserId] = @UserId
       AND uma.[Effect] = 'ALLOW'
       AND (uma.[CompanyId] IS NULL OR @CompanyId IS NULL OR uma.[CompanyId] = @CompanyId)
    WHERE m.[IsActive] = 1
      -- Phải được bật ở cấp công ty (nếu có truyền @CompanyId)
      AND (
          @CompanyId IS NULL
          OR EXISTS (
              SELECT 1 FROM [dbo].[CompanyModule] cm
              WHERE cm.[CompanyId] = @CompanyId
                AND cm.[ModuleId] = m.[Id]
                AND cm.[IsEnabled] = 1
                AND (cm.[LicenseExpiresAt] IS NULL OR cm.[LicenseExpiresAt] >= SYSDATETIME())
          )
      )
      -- Nguyên tắc DENY luôn thắng ALLOW
      AND NOT EXISTS (
          SELECT 1 FROM [dbo].[UserModuleAccess] d
          WHERE d.[UserId] = @UserId
            AND d.[ModuleId] = m.[Id]
            AND d.[Effect] = 'DENY'
            AND (d.[CompanyId] IS NULL OR @CompanyId IS NULL OR d.[CompanyId] = @CompanyId)
      )
    ORDER BY m.[ModuleCode];
END
GO

-- 9. Stored Procedure: Kiểm tra nhanh 1 tài khoản có quyền dùng Module hay không
CREATE OR ALTER PROCEDURE [dbo].[sp_CheckUserModuleAccess]
    @UserId     UNIQUEIDENTIFIER,
    @ModuleCode VARCHAR(50),
    @CompanyId  VARCHAR(50) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    CREATE TABLE #Allowed (
        [Id] VARCHAR(50), [ModuleCode] VARCHAR(50), [DisplayName] NVARCHAR(150), [Description] NVARCHAR(500), [IsActive] BIT
    );
    INSERT INTO #Allowed EXEC [dbo].[sp_GetUserAllowedModules] @UserId = @UserId, @CompanyId = @CompanyId;

    SELECT CAST(CASE WHEN EXISTS (SELECT 1 FROM #Allowed WHERE [ModuleCode] = @ModuleCode) THEN 1 ELSE 0 END AS BIT) AS [IsAllowed];
    DROP TABLE #Allowed;
END
GO

-- 10. Dữ liệu mẫu công ty (A -> AB, AC) và Module (HRM, CRM)
IF NOT EXISTS (SELECT 1 FROM [dbo].[Company] WHERE [Id] = 'CMP_A')
    INSERT INTO [dbo].[Company] ([Id], [CompanyCode], [DisplayName], [ParentCompanyId], [HierarchyPath], [HierarchyLevel])
    VALUES ('CMP_A', 'A', N'Tổng Công ty A', NULL, '/CMP_A/', 0);

IF NOT EXISTS (SELECT 1 FROM [dbo].[Company] WHERE [Id] = 'CMP_AB')
    INSERT INTO [dbo].[Company] ([Id], [CompanyCode], [DisplayName], [ParentCompanyId], [HierarchyPath], [HierarchyLevel])
    VALUES ('CMP_AB', 'AB', N'Công ty con AB', 'CMP_A', '/CMP_A/CMP_AB/', 1);

IF NOT EXISTS (SELECT 1 FROM [dbo].[Company] WHERE [Id] = 'CMP_AC')
    INSERT INTO [dbo].[Company] ([Id], [CompanyCode], [DisplayName], [ParentCompanyId], [HierarchyPath], [HierarchyLevel])
    VALUES ('CMP_AC', 'AC', N'Công ty con AC', 'CMP_A', '/CMP_A/CMP_AC/', 1);

IF NOT EXISTS (SELECT 1 FROM [dbo].[AppModule] WHERE [Id] = 'MOD_HRM')
    INSERT INTO [dbo].[AppModule] ([Id], [ModuleCode], [DisplayName], [Description])
    VALUES ('MOD_HRM', 'HRM', N'Quản trị Nhân sự (HRM)', N'Phân hệ nhân sự, chấm công, KPI, lương, vi phạm, hợp đồng và nhắn tin nội bộ');

IF NOT EXISTS (SELECT 1 FROM [dbo].[AppModule] WHERE [Id] = 'MOD_CRM')
    INSERT INTO [dbo].[AppModule] ([Id], [ModuleCode], [DisplayName], [Description])
    VALUES ('MOD_CRM', 'CRM', N'Quản trị Khách hàng (CRM)', N'Phân hệ quản lý khách hàng, cơ hội bán hàng và chăm sóc sau bán');

-- Công ty A & AC dùng HRM + CRM; Công ty AB chỉ dùng HRM
IF NOT EXISTS (SELECT 1 FROM [dbo].[CompanyModule] WHERE [CompanyId] = 'CMP_A' AND [ModuleId] = 'MOD_HRM')
    INSERT INTO [dbo].[CompanyModule] ([CompanyId], [ModuleId], [IsEnabled]) VALUES ('CMP_A', 'MOD_HRM', 1);
IF NOT EXISTS (SELECT 1 FROM [dbo].[CompanyModule] WHERE [CompanyId] = 'CMP_A' AND [ModuleId] = 'MOD_CRM')
    INSERT INTO [dbo].[CompanyModule] ([CompanyId], [ModuleId], [IsEnabled]) VALUES ('CMP_A', 'MOD_CRM', 1);
IF NOT EXISTS (SELECT 1 FROM [dbo].[CompanyModule] WHERE [CompanyId] = 'CMP_AB' AND [ModuleId] = 'MOD_HRM')
    INSERT INTO [dbo].[CompanyModule] ([CompanyId], [ModuleId], [IsEnabled]) VALUES ('CMP_AB', 'MOD_HRM', 1);
IF NOT EXISTS (SELECT 1 FROM [dbo].[CompanyModule] WHERE [CompanyId] = 'CMP_AC' AND [ModuleId] = 'MOD_HRM')
    INSERT INTO [dbo].[CompanyModule] ([CompanyId], [ModuleId], [IsEnabled]) VALUES ('CMP_AC', 'MOD_HRM', 1);
IF NOT EXISTS (SELECT 1 FROM [dbo].[CompanyModule] WHERE [CompanyId] = 'CMP_AC' AND [ModuleId] = 'MOD_CRM')
    INSERT INTO [dbo].[CompanyModule] ([CompanyId], [ModuleId], [IsEnabled]) VALUES ('CMP_AC', 'MOD_CRM', 1);
GO

-- 11. Cấp quyền thực thi các SP đa công ty & phân quyền module cho các SQL Server Database Roles
-- Thêm mới: chỉ cấp hoặc từ chối quyền khi đối tượng tồn tại, tránh lỗi dây chuyền.
IF OBJECT_ID(N'[dbo].[sp_GetUserAccessibleCompanies]') IS NOT NULL GRANT EXECUTE ON OBJECT::[dbo].[sp_GetUserAccessibleCompanies] TO [db_hrm_hr_manager], [db_hrm_payroll_officer], [db_hrm_dept_manager], [db_hrm_team_lead], [db_hrm_employee], [db_hrm_auditor];
IF OBJECT_ID(N'[dbo].[sp_GetUserAllowedModules]') IS NOT NULL GRANT EXECUTE ON OBJECT::[dbo].[sp_GetUserAllowedModules]       TO [db_hrm_hr_manager], [db_hrm_payroll_officer], [db_hrm_dept_manager], [db_hrm_team_lead], [db_hrm_employee], [db_hrm_auditor];
IF OBJECT_ID(N'[dbo].[sp_CheckUserModuleAccess]') IS NOT NULL GRANT EXECUTE ON OBJECT::[dbo].[sp_CheckUserModuleAccess]       TO [db_hrm_hr_manager], [db_hrm_payroll_officer], [db_hrm_dept_manager], [db_hrm_team_lead], [db_hrm_employee], [db_hrm_auditor];
IF OBJECT_ID(N'[dbo].[Company]') IS NOT NULL GRANT SELECT  ON OBJECT::[dbo].[Company]                        TO [db_hrm_hr_manager], [db_hrm_auditor];
IF OBJECT_ID(N'[dbo].[AppModule]') IS NOT NULL GRANT SELECT  ON OBJECT::[dbo].[AppModule]                      TO [db_hrm_hr_manager], [db_hrm_auditor];
GO

/* ============================================================================
 * BỔ SUNG ĐỢT 2 (A7): MA TRẬN PHÂN QUYỀN MENU - API THEO PHÂN HỆ & VAI TRÒ
 * (AppMenu dạng cây theo Module, AppApiEndpoint, MenuApiMapping, RoleMenuAccess)
 * ============================================================================ */

-- 12.1. Bảng cây Menu ứng dụng theo từng phân hệ (HRM, CRM...)
IF OBJECT_ID(N'[dbo].[AppMenu]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[AppMenu] (
        [Id]           VARCHAR(50)   NOT NULL,
        [ModuleId]     VARCHAR(50)   NOT NULL,
        [ParentMenuId] VARCHAR(50)   NULL,
        [MenuCode]     VARCHAR(60)   NOT NULL,
        [DisplayName]  NVARCHAR(150) NOT NULL,
        [RoutePath]    NVARCHAR(200) NULL,
        [IconKey]      VARCHAR(80)   NULL,
        [SortOrder]    INT           NOT NULL CONSTRAINT [DF_AppMenu_Sort] DEFAULT (0),
        [IsVisible]    BIT           NOT NULL CONSTRAINT [DF_AppMenu_Vis] DEFAULT (1),
        [IsActive]     BIT           NOT NULL CONSTRAINT [DF_AppMenu_Act] DEFAULT (1),
        [CreateTime]   DATETIME2(0)  NOT NULL CONSTRAINT [DF_AppMenu_CreateTime] DEFAULT (SYSDATETIME()),
        [UpdateBy]     VARCHAR(50)   NULL,
        [UpdateTime]   DATETIME2(0)  NULL,
        [IsDeleted]    BIT           NOT NULL CONSTRAINT [DF_AppMenu_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_AppMenu] PRIMARY KEY CLUSTERED ([Id] ASC),
        CONSTRAINT [UQ_AppMenu_Code] UNIQUE ([MenuCode])
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [AppMenu] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'AppMenu', @Columns=N'[
{"column": "Id", "type": "VARCHAR(50)", "nullable": 0, "mode": "key"},
{"column": "ModuleId", "type": "VARCHAR(50)", "nullable": 0, "mode": "normal", "refTable": "AppModule", "refColumn": "Id"},
{"column": "ParentMenuId", "type": "VARCHAR(50)", "nullable": 1, "mode": "normal", "refTable": "AppMenu", "refColumn": "Id"},
{"column": "MenuCode", "type": "VARCHAR(60)", "nullable": 0, "mode": "normal"},
{"column": "DisplayName", "type": "NVARCHAR(150)", "nullable": 0, "mode": "normal"},
{"column": "RoutePath", "type": "NVARCHAR(200)", "nullable": 1, "mode": "normal"},
{"column": "IconKey", "type": "VARCHAR(80)", "nullable": 1, "mode": "normal"},
{"column": "SortOrder", "type": "INT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_AppMenu_Sort"},
{"column": "IsVisible", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(1)", "defaultName": "DF_AppMenu_Vis"},
{"column": "IsActive", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(1)", "defaultName": "DF_AppMenu_Act"},
{"column": "CreateTime", "type": "DATETIME2(0)", "nullable": 0, "mode": "normal", "default": "(SYSDATETIME())", "defaultName": "DF_AppMenu_CreateTime"},
{"column": "UpdateBy", "type": "VARCHAR(50)", "nullable": 1, "mode": "normal"},
{"column": "UpdateTime", "type": "DATETIME2(0)", "nullable": 1, "mode": "normal"},
{"column": "IsDeleted", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_AppMenu_IsDeleted"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [AppMenu].
EXEC #ContellationEnsureKey @Table=N'AppMenu', @Constraint=N'PK_AppMenu', @Kind=N'PRIMARY KEY', @Columns=N'["Id"]', @Definition=N'CONSTRAINT [PK_AppMenu] PRIMARY KEY CLUSTERED ([Id] ASC)';
EXEC #ContellationEnsureKey @Table=N'AppMenu', @Constraint=N'UQ_AppMenu_Code', @Kind=N'UNIQUE', @Columns=N'["MenuCode"]', @Definition=N'CONSTRAINT [UQ_AppMenu_Code] UNIQUE ([MenuCode])';
GO

-- Chỉnh sửa: tạo khóa ngoại của [AppMenu] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'AppMenu', @Column=N'ModuleId', @RefTable=N'AppModule', @RefColumn=N'Id', @Constraint=N'FK_AppMenu_Module';
EXEC #ContellationEnsureForeignKey @Table=N'AppMenu', @Column=N'ParentMenuId', @RefTable=N'AppMenu', @RefColumn=N'Id', @Constraint=N'FK_AppMenu_Parent';
GO

-- Chỉnh sửa: tạo index cả khi [AppMenu] đã tồn tại, nếu index trước đó chưa được tạo.
EXEC #ContellationEnsureIndex @Table=N'AppMenu', @Index=N'IX_AppMenu_Module_Parent', @Sql=N'CREATE INDEX [IX_AppMenu_Module_Parent] ON [dbo].[AppMenu]([ModuleId], [ParentMenuId], [SortOrder]);';
GO


-- 12.2. Bảng danh mục API Endpoint theo phân hệ
IF OBJECT_ID(N'[dbo].[AppApiEndpoint]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[AppApiEndpoint] (
        [Id]                     VARCHAR(50)   NOT NULL,
        [ModuleId]               VARCHAR(50)   NOT NULL,
        [HttpMethod]             VARCHAR(10)   NOT NULL,
        [RouteTemplate]          VARCHAR(200)  NOT NULL,
        [DisplayName]            NVARCHAR(150) NOT NULL,
        [RequiredPermissionCode] VARCHAR(100)  NULL,
        [IsActive]               BIT           NOT NULL CONSTRAINT [DF_AppApiEp_Act] DEFAULT (1),
        [CreateTime]             DATETIME2(0)  NOT NULL CONSTRAINT [DF_AppApiEp_CreateTime] DEFAULT (SYSDATETIME()),
        [UpdateBy]               VARCHAR(50)   NULL,
        [UpdateTime]             DATETIME2(0)  NULL,
        [IsDeleted]              BIT           NOT NULL CONSTRAINT [DF_AppApiEp_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_AppApiEndpoint] PRIMARY KEY CLUSTERED ([Id] ASC),
        CONSTRAINT [UQ_AppApiEndpoint_MethodRoute] UNIQUE ([HttpMethod], [RouteTemplate])
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [AppApiEndpoint] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'AppApiEndpoint', @Columns=N'[
{"column": "Id", "type": "VARCHAR(50)", "nullable": 0, "mode": "key"},
{"column": "ModuleId", "type": "VARCHAR(50)", "nullable": 0, "mode": "normal", "refTable": "AppModule", "refColumn": "Id"},
{"column": "HttpMethod", "type": "VARCHAR(10)", "nullable": 0, "mode": "normal"},
{"column": "RouteTemplate", "type": "VARCHAR(200)", "nullable": 0, "mode": "normal"},
{"column": "DisplayName", "type": "NVARCHAR(150)", "nullable": 0, "mode": "normal"},
{"column": "RequiredPermissionCode", "type": "VARCHAR(100)", "nullable": 1, "mode": "normal"},
{"column": "IsActive", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(1)", "defaultName": "DF_AppApiEp_Act"},
{"column": "CreateTime", "type": "DATETIME2(0)", "nullable": 0, "mode": "normal", "default": "(SYSDATETIME())", "defaultName": "DF_AppApiEp_CreateTime"},
{"column": "UpdateBy", "type": "VARCHAR(50)", "nullable": 1, "mode": "normal"},
{"column": "UpdateTime", "type": "DATETIME2(0)", "nullable": 1, "mode": "normal"},
{"column": "IsDeleted", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_AppApiEp_IsDeleted"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [AppApiEndpoint].
EXEC #ContellationEnsureKey @Table=N'AppApiEndpoint', @Constraint=N'PK_AppApiEndpoint', @Kind=N'PRIMARY KEY', @Columns=N'["Id"]', @Definition=N'CONSTRAINT [PK_AppApiEndpoint] PRIMARY KEY CLUSTERED ([Id] ASC)';
EXEC #ContellationEnsureKey @Table=N'AppApiEndpoint', @Constraint=N'UQ_AppApiEndpoint_MethodRoute', @Kind=N'UNIQUE', @Columns=N'["HttpMethod","RouteTemplate"]', @Definition=N'CONSTRAINT [UQ_AppApiEndpoint_MethodRoute] UNIQUE ([HttpMethod], [RouteTemplate])';
GO

-- Chỉnh sửa: tạo khóa ngoại của [AppApiEndpoint] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'AppApiEndpoint', @Column=N'ModuleId', @RefTable=N'AppModule', @RefColumn=N'Id', @Constraint=N'FK_AppApiEndpoint_Module';
GO


-- 12.3. Bảng ánh xạ Menu <-> API Endpoint (hành động Read/Create/Update/Delete/Approve)
IF OBJECT_ID(N'[dbo].[MenuApiMapping]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[MenuApiMapping] (
        [Id]           INT          IDENTITY(1,1) NOT NULL,
        [MenuId]       VARCHAR(50)  NOT NULL,
        [EndpointId]   VARCHAR(50)  NOT NULL,
        [AccessAction] VARCHAR(20)  NOT NULL CONSTRAINT [DF_MenuApiMap_Action] DEFAULT ('Read')
                       CONSTRAINT [CK_MenuApiMap_Action] CHECK ([AccessAction] IN ('Read', 'Create', 'Update', 'Delete', 'Approve')),
        [CreateTime]   DATETIME2(0) NOT NULL CONSTRAINT [DF_MenuApiMap_CreateTime] DEFAULT (SYSDATETIME()),
        CONSTRAINT [PK_MenuApiMapping] PRIMARY KEY CLUSTERED ([Id] ASC),
        CONSTRAINT [UQ_MenuApiMapping_Pair] UNIQUE ([MenuId], [EndpointId])
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [MenuApiMapping] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'MenuApiMapping', @Columns=N'[
{"column": "Id", "type": "INT IDENTITY(1,1) NOT NULL", "nullable": 0, "mode": "identity"},
{"column": "MenuId", "type": "VARCHAR(50)", "nullable": 0, "mode": "normal", "refTable": "AppMenu", "refColumn": "Id"},
{"column": "EndpointId", "type": "VARCHAR(50)", "nullable": 0, "mode": "normal", "refTable": "AppApiEndpoint", "refColumn": "Id"},
{"column": "AccessAction", "type": "VARCHAR(20)", "nullable": 0, "mode": "normal", "default": "(''Read'')", "defaultName": "DF_MenuApiMap_Action", "check": "([AccessAction] IN (''Read'', ''Create'', ''Update'', ''Delete'', ''Approve''))", "checkName": "CK_MenuApiMap_Action"},
{"column": "CreateTime", "type": "DATETIME2(0)", "nullable": 0, "mode": "normal", "default": "(SYSDATETIME())", "defaultName": "DF_MenuApiMap_CreateTime"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [MenuApiMapping].
EXEC #ContellationEnsureKey @Table=N'MenuApiMapping', @Constraint=N'PK_MenuApiMapping', @Kind=N'PRIMARY KEY', @Columns=N'["Id"]', @Definition=N'CONSTRAINT [PK_MenuApiMapping] PRIMARY KEY CLUSTERED ([Id] ASC)';
EXEC #ContellationEnsureKey @Table=N'MenuApiMapping', @Constraint=N'UQ_MenuApiMapping_Pair', @Kind=N'UNIQUE', @Columns=N'["MenuId","EndpointId"]', @Definition=N'CONSTRAINT [UQ_MenuApiMapping_Pair] UNIQUE ([MenuId], [EndpointId])';
GO

-- Chỉnh sửa: tạo khóa ngoại của [MenuApiMapping] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'MenuApiMapping', @Column=N'MenuId', @RefTable=N'AppMenu', @RefColumn=N'Id', @Constraint=N'FK_MenuApiMapping_Menu';
EXEC #ContellationEnsureForeignKey @Table=N'MenuApiMapping', @Column=N'EndpointId', @RefTable=N'AppApiEndpoint', @RefColumn=N'Id', @Constraint=N'FK_MenuApiMapping_Endpoint';
GO


-- 12.4. Bảng cấp quyền Menu cho từng Vai trò (có thể thu hẹp theo CompanyId)
IF OBJECT_ID(N'[dbo].[RoleMenuAccess]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[RoleMenuAccess] (
        [Id]         INT          IDENTITY(1,1) NOT NULL,
        [RoleId]     VARCHAR(20)  NOT NULL,
        [MenuId]     VARCHAR(50)  NOT NULL,
        [CompanyId]  VARCHAR(50)  NULL,
        [CanView]    BIT          NOT NULL CONSTRAINT [DF_RoleMenu_View] DEFAULT (1),
        [CanCreate]  BIT          NOT NULL CONSTRAINT [DF_RoleMenu_Create] DEFAULT (0),
        [CanUpdate]  BIT          NOT NULL CONSTRAINT [DF_RoleMenu_Update] DEFAULT (0),
        [CanDelete]  BIT          NOT NULL CONSTRAINT [DF_RoleMenu_Delete] DEFAULT (0),
        [CanApprove] BIT          NOT NULL CONSTRAINT [DF_RoleMenu_Approve] DEFAULT (0),
        [CreateTime] DATETIME2(0) NOT NULL CONSTRAINT [DF_RoleMenu_CreateTime] DEFAULT (SYSDATETIME()),
        [UpdateBy]   VARCHAR(50)  NULL,
        [UpdateTime] DATETIME2(0) NULL,
        [IsDeleted]  BIT          NOT NULL CONSTRAINT [DF_RoleMenu_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_RoleMenuAccess] PRIMARY KEY CLUSTERED ([Id] ASC)
    );
END
GO

-- Thêm mới: bổ sung cột còn thiếu trên bảng [RoleMenuAccess] cũ; giữ nguyên dữ liệu và các cột đã có.
EXEC #ContellationEnsureColumns @Table=N'RoleMenuAccess', @Columns=N'[
{"column": "Id", "type": "INT IDENTITY(1,1) NOT NULL", "nullable": 0, "mode": "identity"},
{"column": "RoleId", "type": "VARCHAR(20)", "nullable": 0, "mode": "normal", "refTable": "Roles", "refColumn": "RoleId"},
{"column": "MenuId", "type": "VARCHAR(50)", "nullable": 0, "mode": "normal", "refTable": "AppMenu", "refColumn": "Id"},
{"column": "CompanyId", "type": "VARCHAR(50)", "nullable": 1, "mode": "normal", "refTable": "Company", "refColumn": "Id"},
{"column": "CanView", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(1)", "defaultName": "DF_RoleMenu_View"},
{"column": "CanCreate", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_RoleMenu_Create"},
{"column": "CanUpdate", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_RoleMenu_Update"},
{"column": "CanDelete", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_RoleMenu_Delete"},
{"column": "CanApprove", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_RoleMenu_Approve"},
{"column": "CreateTime", "type": "DATETIME2(0)", "nullable": 0, "mode": "normal", "default": "(SYSDATETIME())", "defaultName": "DF_RoleMenu_CreateTime"},
{"column": "UpdateBy", "type": "VARCHAR(50)", "nullable": 1, "mode": "normal"},
{"column": "UpdateTime", "type": "DATETIME2(0)", "nullable": 1, "mode": "normal"},
{"column": "IsDeleted", "type": "BIT", "nullable": 0, "mode": "normal", "default": "(0)", "defaultName": "DF_RoleMenu_IsDeleted"}
]';
GO

-- Thêm mới: khôi phục khóa chính/UNIQUE còn thiếu của [RoleMenuAccess].
EXEC #ContellationEnsureKey @Table=N'RoleMenuAccess', @Constraint=N'PK_RoleMenuAccess', @Kind=N'PRIMARY KEY', @Columns=N'["Id"]', @Definition=N'CONSTRAINT [PK_RoleMenuAccess] PRIMARY KEY CLUSTERED ([Id] ASC)';
GO

-- Chỉnh sửa: tạo khóa ngoại của [RoleMenuAccess] sau bảng để đối chiếu kiểu thực tế và khôi phục khóa ngoại bị thiếu.
EXEC #ContellationEnsureForeignKey @Table=N'RoleMenuAccess', @Column=N'RoleId', @RefTable=N'Roles', @RefColumn=N'RoleId', @Constraint=N'FK_RoleMenuAccess_Role';
EXEC #ContellationEnsureForeignKey @Table=N'RoleMenuAccess', @Column=N'MenuId', @RefTable=N'AppMenu', @RefColumn=N'Id', @Constraint=N'FK_RoleMenuAccess_Menu';
EXEC #ContellationEnsureForeignKey @Table=N'RoleMenuAccess', @Column=N'CompanyId', @RefTable=N'Company', @RefColumn=N'Id', @Constraint=N'FK_RoleMenuAccess_Company';
GO

-- Chỉnh sửa: tạo index cả khi [RoleMenuAccess] đã tồn tại, nếu index trước đó chưa được tạo.
EXEC #ContellationEnsureIndex @Table=N'RoleMenuAccess', @Index=N'IX_RoleMenuAccess_Role_Menu', @Sql=N'CREATE INDEX [IX_RoleMenuAccess_Role_Menu] ON [dbo].[RoleMenuAccess]([RoleId], [MenuId], [CompanyId]);';
GO


-- Views cho ma trận Menu - API
CREATE OR ALTER VIEW [dbo].[vw_AppMenuTree] AS
SELECT m.*, am.[ModuleCode], am.[DisplayName] AS [ModuleName]
FROM [dbo].[AppMenu] m
INNER JOIN [dbo].[AppModule] am ON am.[Id] = m.[ModuleId]
WHERE m.[IsDeleted] = 0;
GO

CREATE OR ALTER VIEW [dbo].[vw_MenuApiMatrix] AS
SELECT mm.[Id], mm.[MenuId], m.[MenuCode], m.[DisplayName] AS [MenuName],
       mm.[EndpointId], ep.[HttpMethod], ep.[RouteTemplate], ep.[DisplayName] AS [EndpointName],
       mm.[AccessAction], am.[ModuleCode]
FROM [dbo].[MenuApiMapping] mm
INNER JOIN [dbo].[AppMenu] m ON m.[Id] = mm.[MenuId] AND m.[IsDeleted] = 0
INNER JOIN [dbo].[AppApiEndpoint] ep ON ep.[Id] = mm.[EndpointId] AND ep.[IsDeleted] = 0
INNER JOIN [dbo].[AppModule] am ON am.[Id] = m.[ModuleId];
GO

-- 12.5. SP: Lấy danh sách Menu người dùng được phép xem (lọc theo Module + Vai trò + Công ty)
CREATE OR ALTER PROCEDURE [dbo].[sp_GetUserAllowedMenus]
    @UserId     UNIQUEIDENTIFIER,
    @CompanyId  VARCHAR(50) = NULL,
    @ModuleCode VARCHAR(50) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @IsSysAdmin BIT = CASE WHEN EXISTS (
        SELECT 1 FROM [dbo].[UserRoles] ur
        INNER JOIN [dbo].[Roles] r ON r.[RoleId] = ur.[RoleId]
        WHERE ur.[UserId] = @UserId AND (ur.[ExpiresAt] IS NULL OR ur.[ExpiresAt] > SYSUTCDATETIME()) AND EXISTS (SELECT 1 FROM [dbo].[Roles] activeRole WHERE activeRole.[RoleId] = ur.[RoleId] AND activeRole.[IsDeleted] = 0) /* Đã sửa: [UserRoles] quản lý hiệu lực bằng [ExpiresAt], không có [IsActive]. */ AND r.[RoleCode] = 'SYS_ADMIN'
    ) THEN 1 ELSE 0 END;

    IF @IsSysAdmin = 1
    BEGIN
        SELECT m.[Id], m.[ModuleId], am.[ModuleCode], m.[ParentMenuId], m.[MenuCode], m.[DisplayName],
               m.[RoutePath], m.[IconKey], m.[SortOrder], m.[IsVisible],
               CAST(1 AS BIT) AS [CanView], CAST(1 AS BIT) AS [CanCreate], CAST(1 AS BIT) AS [CanUpdate],
               CAST(1 AS BIT) AS [CanDelete], CAST(1 AS BIT) AS [CanApprove]
        FROM [dbo].[AppMenu] m
        INNER JOIN [dbo].[AppModule] am ON am.[Id] = m.[ModuleId]
        WHERE m.[IsDeleted] = 0 AND m.[IsActive] = 1 AND m.[IsVisible] = 1
          AND (@ModuleCode IS NULL OR am.[ModuleCode] = @ModuleCode)
        ORDER BY am.[ModuleCode], m.[SortOrder], m.[MenuCode];
        RETURN;
    END

    CREATE TABLE #AllowedMod (
        [Id] VARCHAR(50), [ModuleCode] VARCHAR(50), [DisplayName] NVARCHAR(150), [Description] NVARCHAR(500), [IsActive] BIT
    );
    INSERT INTO #AllowedMod EXEC [dbo].[sp_GetUserAllowedModules] @UserId = @UserId, @CompanyId = @CompanyId;

    SELECT
        m.[Id], m.[ModuleId], am.[ModuleCode], m.[ParentMenuId], m.[MenuCode], m.[DisplayName],
        m.[RoutePath], m.[IconKey], m.[SortOrder], m.[IsVisible],
        CAST(MAX(CAST(rma.[CanView] AS INT)) AS BIT)    AS [CanView],
        CAST(MAX(CAST(rma.[CanCreate] AS INT)) AS BIT)  AS [CanCreate],
        CAST(MAX(CAST(rma.[CanUpdate] AS INT)) AS BIT)  AS [CanUpdate],
        CAST(MAX(CAST(rma.[CanDelete] AS INT)) AS BIT)  AS [CanDelete],
        CAST(MAX(CAST(rma.[CanApprove] AS INT)) AS BIT) AS [CanApprove]
    FROM [dbo].[AppMenu] m
    INNER JOIN #AllowedMod am ON am.[Id] = m.[ModuleId]
    INNER JOIN [dbo].[RoleMenuAccess] rma ON rma.[MenuId] = m.[Id] AND rma.[IsDeleted] = 0 AND rma.[CanView] = 1
          AND (rma.[CompanyId] IS NULL OR @CompanyId IS NULL OR rma.[CompanyId] = @CompanyId)
    INNER JOIN [dbo].[UserRoles] ur ON ur.[RoleId] = rma.[RoleId] AND ur.[UserId] = @UserId AND (ur.[ExpiresAt] IS NULL OR ur.[ExpiresAt] > SYSUTCDATETIME()) AND EXISTS (SELECT 1 FROM [dbo].[Roles] activeRole WHERE activeRole.[RoleId] = ur.[RoleId] AND activeRole.[IsDeleted] = 0) /* Đã sửa: [UserRoles] quản lý hiệu lực bằng [ExpiresAt], không có [IsActive]. */
    WHERE m.[IsDeleted] = 0 AND m.[IsActive] = 1 AND m.[IsVisible] = 1
      AND (@ModuleCode IS NULL OR am.[ModuleCode] = @ModuleCode)
    GROUP BY m.[Id], m.[ModuleId], am.[ModuleCode], m.[ParentMenuId], m.[MenuCode], m.[DisplayName],
             m.[RoutePath], m.[IconKey], m.[SortOrder], m.[IsVisible]
    ORDER BY am.[ModuleCode], m.[SortOrder], m.[MenuCode];

    DROP TABLE #AllowedMod;
END
GO

-- 12.6. SP: Kiểm tra quyền truy cập ở mức Endpoint dựa trên ma trận MenuApiMapping + RoleMenuAccess
CREATE OR ALTER PROCEDURE [dbo].[sp_CheckUserEndpointAccess]
    @UserId        UNIQUEIDENTIFIER,
    @HttpMethod    VARCHAR(10),
    @RouteTemplate VARCHAR(200),
    @CompanyId     VARCHAR(50) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS (
        SELECT 1 FROM [dbo].[UserRoles] ur
        INNER JOIN [dbo].[Roles] r ON r.[RoleId] = ur.[RoleId]
        WHERE ur.[UserId] = @UserId AND (ur.[ExpiresAt] IS NULL OR ur.[ExpiresAt] > SYSUTCDATETIME()) AND EXISTS (SELECT 1 FROM [dbo].[Roles] activeRole WHERE activeRole.[RoleId] = ur.[RoleId] AND activeRole.[IsDeleted] = 0) /* Đã sửa: [UserRoles] quản lý hiệu lực bằng [ExpiresAt], không có [IsActive]. */ AND r.[RoleCode] = 'SYS_ADMIN'
    )
    BEGIN
        SELECT CAST(1 AS BIT) AS [IsAllowed], N'SYS_ADMIN' AS [Reason];
        RETURN;
    END

    -- Nếu endpoint chưa được khai báo trong AppApiEndpoint thì mặc định cho qua (không khóa nhầm endpoint nội bộ).
    IF NOT EXISTS (
        SELECT 1 FROM [dbo].[AppApiEndpoint]
        WHERE [HttpMethod] = @HttpMethod AND [RouteTemplate] = @RouteTemplate AND [IsActive] = 1 AND [IsDeleted] = 0
    )
    BEGIN
        SELECT CAST(1 AS BIT) AS [IsAllowed], N'UNREGISTERED_ENDPOINT' AS [Reason];
        RETURN;
    END

    IF EXISTS (
        SELECT 1
        FROM [dbo].[AppApiEndpoint] ep
        INNER JOIN [dbo].[MenuApiMapping] mm ON mm.[EndpointId] = ep.[Id]
        INNER JOIN [dbo].[RoleMenuAccess] rma ON rma.[MenuId] = mm.[MenuId] AND rma.[IsDeleted] = 0
              AND (rma.[CompanyId] IS NULL OR @CompanyId IS NULL OR rma.[CompanyId] = @CompanyId)
        INNER JOIN [dbo].[UserRoles] ur ON ur.[RoleId] = rma.[RoleId] AND ur.[UserId] = @UserId AND (ur.[ExpiresAt] IS NULL OR ur.[ExpiresAt] > SYSUTCDATETIME()) AND EXISTS (SELECT 1 FROM [dbo].[Roles] activeRole WHERE activeRole.[RoleId] = ur.[RoleId] AND activeRole.[IsDeleted] = 0) /* Đã sửa: [UserRoles] quản lý hiệu lực bằng [ExpiresAt], không có [IsActive]. */
        WHERE ep.[HttpMethod] = @HttpMethod
          AND ep.[RouteTemplate] = @RouteTemplate
          AND ep.[IsActive] = 1 AND ep.[IsDeleted] = 0
          AND (
              (mm.[AccessAction] = 'Read'    AND rma.[CanView] = 1) OR
              (mm.[AccessAction] = 'Create'  AND rma.[CanCreate] = 1) OR
              (mm.[AccessAction] = 'Update'  AND rma.[CanUpdate] = 1) OR
              (mm.[AccessAction] = 'Delete'  AND rma.[CanDelete] = 1) OR
              (mm.[AccessAction] = 'Approve' AND rma.[CanApprove] = 1)
          )
    )
    BEGIN
        SELECT CAST(1 AS BIT) AS [IsAllowed], N'ROLE_MENU_GRANTED' AS [Reason];
        RETURN;
    END

    SELECT CAST(0 AS BIT) AS [IsAllowed], N'MENU_API_DENIED' AS [Reason];
END
GO

-- 12.7. Dữ liệu mẫu Menu HRM mặc định (idempotent)
IF NOT EXISTS (SELECT 1 FROM [dbo].[AppMenu] WHERE [Id] = 'MENU_HRM_ROOT')
    INSERT INTO [dbo].[AppMenu] ([Id], [ModuleId], [ParentMenuId], [MenuCode], [DisplayName], [RoutePath], [IconKey], [SortOrder])
    VALUES ('MENU_HRM_ROOT', 'MOD_HRM', NULL, 'HRM_ROOT', N'Quản trị Nhân sự', '/hrm', 'People', 1);
IF NOT EXISTS (SELECT 1 FROM [dbo].[AppMenu] WHERE [Id] = 'MENU_HRM_EMP')
    INSERT INTO [dbo].[AppMenu] ([Id], [ModuleId], [ParentMenuId], [MenuCode], [DisplayName], [RoutePath], [IconKey], [SortOrder])
    VALUES ('MENU_HRM_EMP', 'MOD_HRM', 'MENU_HRM_ROOT', 'HRM_EMPLOYEES', N'Hồ sơ nhân sự', '/hrm/employees', 'Badge', 10);
IF NOT EXISTS (SELECT 1 FROM [dbo].[AppMenu] WHERE [Id] = 'MENU_HRM_ATT')
    INSERT INTO [dbo].[AppMenu] ([Id], [ModuleId], [ParentMenuId], [MenuCode], [DisplayName], [RoutePath], [IconKey], [SortOrder])
    VALUES ('MENU_HRM_ATT', 'MOD_HRM', 'MENU_HRM_ROOT', 'HRM_ATTENDANCE', N'Chấm công & Đơn từ', '/hrm/attendance', 'CalendarClock', 20);
IF NOT EXISTS (SELECT 1 FROM [dbo].[AppMenu] WHERE [Id] = 'MENU_HRM_VIOL')
    INSERT INTO [dbo].[AppMenu] ([Id], [ModuleId], [ParentMenuId], [MenuCode], [DisplayName], [RoutePath], [IconKey], [SortOrder])
    VALUES ('MENU_HRM_VIOL', 'MOD_HRM', 'MENU_HRM_ROOT', 'HRM_VIOLATIONS', N'Vi phạm & Khiếu nại', '/hrm/violations', 'ShieldAlert', 30);
IF NOT EXISTS (SELECT 1 FROM [dbo].[AppMenu] WHERE [Id] = 'MENU_HRM_PAY')
    INSERT INTO [dbo].[AppMenu] ([Id], [ModuleId], [ParentMenuId], [MenuCode], [DisplayName], [RoutePath], [IconKey], [SortOrder])
    VALUES ('MENU_HRM_PAY', 'MOD_HRM', 'MENU_HRM_ROOT', 'HRM_PAYROLL', N'KPI & Lương VN', '/hrm/payroll', 'Wallet', 40);
IF NOT EXISTS (SELECT 1 FROM [dbo].[AppMenu] WHERE [Id] = 'MENU_HRM_PERM')
    INSERT INTO [dbo].[AppMenu] ([Id], [ModuleId], [ParentMenuId], [MenuCode], [DisplayName], [RoutePath], [IconKey], [SortOrder])
    VALUES ('MENU_HRM_PERM', 'MOD_HRM', 'MENU_HRM_ROOT', 'HRM_PERMISSIONS', N'Phân quyền Menu - API', '/hrm/menus', 'Lock', 50);
GO

-- Thêm mới: Đổi tên menu công việc sang tiếng Việt. Chỉ cập nhật khi tên còn đúng giá trị mặc định cũ,
-- giữ nguyên tên do người quản trị tự đặt; chạy lại nhiều lần không thay đổi thêm. Không đổi mã menu hay đường dẫn.
-- Dữ liệu mặc định hiện tại sinh mục 04.1 từ phía ứng dụng; câu lệnh này áp dụng cho các menu công việc có lưu trong AppMenu.
USE [UserManagement];
UPDATE [dbo].[AppMenu]
SET [DisplayName] = CASE
        WHEN [DisplayName] COLLATE Latin1_General_100_BIN2 = N'04.1 To-do Kanban' OR [MenuCode] = 'HRM_TODO_KANBAN'
            THEN N'04.1 Bảng theo dõi công việc'
        ELSE N'Bảng theo dõi công việc'
    END
WHERE ([MenuCode] IN ('HRM_TODO_KANBAN', 'HRM_TASKS') OR [RoutePath] IN (N'/hrm/tasks', N'/tasks'))
  AND (
       ([DisplayName] COLLATE Latin1_General_100_BIN2 = N'04.1 To-do Kanban' AND DATALENGTH([DisplayName]) = DATALENGTH(N'04.1 To-do Kanban'))
    OR ([DisplayName] COLLATE Latin1_General_100_BIN2 = N'To-do Kanban' AND DATALENGTH([DisplayName]) = DATALENGTH(N'To-do Kanban'))
    OR ([DisplayName] COLLATE Latin1_General_100_BIN2 = N'To-do Task (3 bước)' AND DATALENGTH([DisplayName]) = DATALENGTH(N'To-do Task (3 bước)'))
    OR ([DisplayName] COLLATE Latin1_General_100_BIN2 = N'To-do Task' AND DATALENGTH([DisplayName]) = DATALENGTH(N'To-do Task'))
    OR ([DisplayName] COLLATE Latin1_General_100_BIN2 = N'To-do Kanban (3 bước)' AND DATALENGTH([DisplayName]) = DATALENGTH(N'To-do Kanban (3 bước)'))
  );
GO

-- Cấp quyền 7 SQL Roles cho các bảng, view và SP ma trận Menu - API
-- Thêm mới: chỉ cấp hoặc từ chối quyền khi đối tượng tồn tại, tránh lỗi dây chuyền.
IF OBJECT_ID(N'[dbo].[AppMenu]') IS NOT NULL GRANT SELECT, INSERT, UPDATE, DELETE ON [dbo].[AppMenu]        TO [db_hrm_sysadmin];
IF OBJECT_ID(N'[dbo].[AppMenu]') IS NOT NULL GRANT SELECT                         ON [dbo].[AppMenu]        TO [db_hrm_hr_manager], [db_hrm_payroll_officer], [db_hrm_dept_manager], [db_hrm_team_lead], [db_hrm_employee], [db_hrm_auditor];
IF OBJECT_ID(N'[dbo].[AppApiEndpoint]') IS NOT NULL GRANT SELECT, INSERT, UPDATE, DELETE ON [dbo].[AppApiEndpoint] TO [db_hrm_sysadmin];
IF OBJECT_ID(N'[dbo].[AppApiEndpoint]') IS NOT NULL GRANT SELECT                         ON [dbo].[AppApiEndpoint] TO [db_hrm_hr_manager], [db_hrm_auditor];
IF OBJECT_ID(N'[dbo].[MenuApiMapping]') IS NOT NULL GRANT SELECT, INSERT, UPDATE, DELETE ON [dbo].[MenuApiMapping] TO [db_hrm_sysadmin];
IF OBJECT_ID(N'[dbo].[MenuApiMapping]') IS NOT NULL GRANT SELECT                         ON [dbo].[MenuApiMapping] TO [db_hrm_hr_manager], [db_hrm_auditor];
IF OBJECT_ID(N'[dbo].[RoleMenuAccess]') IS NOT NULL GRANT SELECT, INSERT, UPDATE, DELETE ON [dbo].[RoleMenuAccess] TO [db_hrm_sysadmin];
IF OBJECT_ID(N'[dbo].[RoleMenuAccess]') IS NOT NULL GRANT SELECT                         ON [dbo].[RoleMenuAccess] TO [db_hrm_hr_manager], [db_hrm_auditor];
IF OBJECT_ID(N'[dbo].[vw_AppMenuTree]') IS NOT NULL GRANT SELECT ON [dbo].[vw_AppMenuTree]   TO [db_hrm_sysadmin], [db_hrm_hr_manager], [db_hrm_payroll_officer], [db_hrm_dept_manager], [db_hrm_team_lead], [db_hrm_employee], [db_hrm_auditor];
IF OBJECT_ID(N'[dbo].[vw_MenuApiMatrix]') IS NOT NULL GRANT SELECT ON [dbo].[vw_MenuApiMatrix] TO [db_hrm_sysadmin], [db_hrm_hr_manager], [db_hrm_auditor];
IF OBJECT_ID(N'[dbo].[sp_GetUserAllowedMenus]') IS NOT NULL GRANT EXECUTE ON OBJECT::[dbo].[sp_GetUserAllowedMenus]     TO [db_hrm_sysadmin], [db_hrm_hr_manager], [db_hrm_payroll_officer], [db_hrm_dept_manager], [db_hrm_team_lead], [db_hrm_employee], [db_hrm_auditor];
IF OBJECT_ID(N'[dbo].[sp_CheckUserEndpointAccess]') IS NOT NULL GRANT EXECUTE ON OBJECT::[dbo].[sp_CheckUserEndpointAccess] TO [db_hrm_sysadmin], [db_hrm_hr_manager], [db_hrm_payroll_officer], [db_hrm_dept_manager], [db_hrm_team_lead], [db_hrm_employee], [db_hrm_auditor];
GO

-- Thêm mới: xóa các thủ tục tạm vì đã hoàn tất nâng cấp.
DROP PROCEDURE IF EXISTS #ContellationEnsureColumns;
DROP PROCEDURE IF EXISTS #ContellationEnsureForeignKey;
DROP PROCEDURE IF EXISTS #ContellationEnsureIndex;
DROP PROCEDURE IF EXISTS #ContellationEnsureKey;
GO

-- ============================================================================
-- Thêm mới: Khởi tạo tài khoản mẫu để kiểm thử đăng nhập trên WPF và API.
-- Chỉ lưu giá trị băm PBKDF2-HMAC-SHA512 dạng VARBINARY; đổi mật khẩu hoặc vô hiệu hóa các tài khoản mẫu trước khi dùng thực tế.
-- Chạy lại script không ghi đè mật khẩu và không khôi phục quyền đã bị người quản trị thay đổi hoặc thu hồi.
USE [UserManagement];
GO

-- Thêm mới: Tạo tài khoản mẫu [admin] cùng quyền ban đầu nếu tài khoản chưa tồn tại.
SET XACT_ABORT ON;
BEGIN TRY
    BEGIN TRANSACTION;
    IF NOT EXISTS (SELECT 1 FROM [dbo].[Users] WITH (UPDLOCK, HOLDLOCK) WHERE [Username] = N'admin')
       AND NOT EXISTS (SELECT 1 FROM [dbo].[Users] WHERE [UserId] = 'a0000000-0000-4000-8000-000000000001')
    BEGIN
        INSERT INTO [dbo].[Users] ([UserId], [Username], [EmployeeId], [PasswordHash], [PasswordSalt], [PasswordAlgorithm], [PasswordIterations], [IsActive])
        VALUES ('a0000000-0000-4000-8000-000000000001', N'admin', NULL, 0xBA6D72ADB96E66F8DCE8B91FAFD7476903E6188DB66D7F91CBE6BA4EA1BC809C1EEA49C8ACCF45631A30BFBC83D2850CFC022F3AC2E2F37168B421ACAF520998, 0x7E74A989647E91FA86AEAA45419B525C2008EA82553BD14490128735305917B3, N'PBKDF2-HMAC-SHA512', 100000, 1);

        INSERT INTO [dbo].[UserRoles] ([UserId], [RoleId]) VALUES ('a0000000-0000-4000-8000-000000000001', 'ROL_SYS');
        INSERT INTO [dbo].[UserCompanyAccess] ([UserId], [CompanyId], [AccessScope], [IsDefault])
        VALUES ('a0000000-0000-4000-8000-000000000001', 'CMP_A', 'IncludeSubsidiaries', 1);
        INSERT INTO [dbo].[UserModuleAccess] ([UserId], [ModuleId], [CompanyId], [Effect])
        VALUES ('a0000000-0000-4000-8000-000000000001', 'MOD_HRM', 'CMP_A', 'ALLOW');
        INSERT INTO [dbo].[UserModuleAccess] ([UserId], [ModuleId], [CompanyId], [Effect])
        VALUES ('a0000000-0000-4000-8000-000000000001', 'MOD_CRM', 'CMP_A', 'ALLOW');
    END;
    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO

-- Thêm mới: Tạo tài khoản mẫu [nv001] cùng quyền ban đầu nếu tài khoản chưa tồn tại.
SET XACT_ABORT ON;
BEGIN TRY
    BEGIN TRANSACTION;
    IF NOT EXISTS (SELECT 1 FROM [dbo].[Users] WITH (UPDLOCK, HOLDLOCK) WHERE [Username] = N'nv001')
       AND NOT EXISTS (SELECT 1 FROM [dbo].[Users] WHERE [UserId] = 'a0000000-0000-4000-8000-000000000002')
       AND NOT EXISTS (SELECT 1 FROM [dbo].[Users] WHERE [EmployeeId] = 'NV001' AND [IsDeleted] = 0)
    BEGIN
        INSERT INTO [dbo].[Users] ([UserId], [Username], [EmployeeId], [PasswordHash], [PasswordSalt], [PasswordAlgorithm], [PasswordIterations], [IsActive])
        VALUES ('a0000000-0000-4000-8000-000000000002', N'nv001', 'NV001', 0xFB8484F7417804F676F207239619F5F4368AA6AD767E850C0CA3AF60D8A4BB74FA7F90706F783C97B73456859AF858EA3CBF7E446A4E85271C6ED12813EE6F4E, 0xAAF42FC68A503DDAA348873FE4311DC54AF2D7763F063F3839D3B7DF593687BD, N'PBKDF2-HMAC-SHA512', 100000, 1);

        INSERT INTO [dbo].[UserRoles] ([UserId], [RoleId]) VALUES ('a0000000-0000-4000-8000-000000000002', 'ROL_EMP');
        INSERT INTO [dbo].[UserCompanyAccess] ([UserId], [CompanyId], [AccessScope], [IsDefault])
        VALUES ('a0000000-0000-4000-8000-000000000002', 'CMP_AB', 'IncludeSubsidiaries', 1);
        INSERT INTO [dbo].[UserModuleAccess] ([UserId], [ModuleId], [CompanyId], [Effect])
        VALUES ('a0000000-0000-4000-8000-000000000002', 'MOD_HRM', 'CMP_AB', 'ALLOW');
    END;
    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO


-- Thêm mới: Cấp menu xem mặc định cho nhân viên; chỉ thêm khi nhân viên chưa có bất kỳ cấu hình menu nào.
IF NOT EXISTS (SELECT 1 FROM [dbo].[RoleMenuAccess] WHERE [RoleId] = 'ROL_EMP')
BEGIN
    INSERT INTO [dbo].[RoleMenuAccess] ([RoleId], [MenuId], [CanView])
    SELECT 'ROL_EMP', [Id], 1
    FROM [dbo].[AppMenu]
    WHERE [Id] IN ('MENU_HRM_ROOT', 'MENU_HRM_ATT');
END
GO
