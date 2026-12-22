using Contellation.Genaral.Enums.Server;
using Core.Data.Common;
using Core.Data.SqlClient;
using Interop.Windows;
using Interop.Windows.Kernel32;
using Interop.Windows.NtDll;
using Microsoft.Win32.SafeHandles;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Core.Data.SqlTypes
{
    public sealed class SqlFileStream : Stream
    {
        #region Constants

        private const int DefaultBufferSize = 1;

        private const FileOptions AllowedOptions = FileOptions.WriteThrough |
                                                   FileOptions.Asynchronous |
                                                   FileOptions.RandomAccess |
                                                   FileOptions.SequentialScan;

        private const ushort IoControlCodeFunctionCode = 2392;

        private static readonly byte[] EaNameString = new byte[]
        {
            (byte)'F', (byte)'i', (byte)'l', (byte)'e', (byte)'s', (byte)'t', (byte)'r', (byte)'e', (byte)'a',
            (byte)'m', (byte)'_', (byte)'T', (byte)'r', (byte)'a', (byte)'n', (byte)'s', (byte)'a', (byte)'c',
            (byte)'t', (byte)'i', (byte)'o', (byte)'n', (byte)'_', (byte)'T', (byte)'a', (byte)'g', (byte) '\0',
        };

#if NETFRAMEWORK
        private const short MaxWin32PathLengthChars = short.MaxValue - 1;
        private static readonly char[] InvalidPathCharacters = Path.GetInvalidPathChars();
#endif

        #endregion

        #region Member Variables

        private static int _objectTypeCount;

        private readonly string _path;
        private readonly byte[] _transactionContext;
        private readonly int _objectId = Interlocked.Increment(ref _objectTypeCount);

        private FileStream _fileStream;
        private bool _isDisposed;

        #endregion

        #region Construction / Destruction

        public SqlFileStream(string path, byte[] transactionContext, FileAccess access)
            : this(path, transactionContext, access, FileOptions.None, 0)
        { }

        public SqlFileStream(
            string path,
            byte[] transactionContext,
            FileAccess access,
            FileOptions options,
            long allocationSize)
        {
            if (!OsConstants.IsWindows)
            {
                throw new PlatformNotSupportedException(Strings.SqlFileStream_NotSupported);
            }

#if NETFRAMEWORK
            const string scopeFormat = "<sc.SqlFileStream.ctor|API> {0} access={1} options={2} path='{3}'";
#else
            const string scopeFormat = "SqlFileStream.ctor | API | Object Id {0} | Access {1} | Options {2} | Path '{3}'";
#endif

            long scopeId = SqlClientEventSource.Log.TryScopeEnterEvent(scopeFormat, _objectId, (int)access, (int)options, path);
            using (SqlClientEventScope.Create(scopeId))
            {
                //-----------------------------------------------------------------
                // precondition validation
                if (transactionContext == null)
                {
                    throw ADP.ArgumentNull("transactionContext");
                }

                if (path == null)
                {
                    throw ADP.ArgumentNull("path");
                }
                //-----------------------------------------------------------------

                _isDisposed = false;
                _fileStream = null;

                string normalizedPath = GetFullPathInternal(path);
                OpenSqlFileStream(normalizedPath, transactionContext, access, options, allocationSize);

                // only set internal state once the file has actually been successfully opened
                _path = normalizedPath;
                _transactionContext = (byte[])transactionContext.Clone();
            }
        }

        ~SqlFileStream()
        {
            Dispose(false);
        }

        #endregion

        #region Properties

        public override bool CanRead
        {
            get
            {
                ThrowIfDisposed();
                return _fileStream.CanRead;
            }
        }

        public override bool CanSeek
        {
            get
            {
                ThrowIfDisposed();
                return _fileStream.CanSeek;
            }
        }

#if NETFRAMEWORK
        [ComVisible(false)]
#endif
        public override bool CanTimeout
        {
            get
            {
                ThrowIfDisposed();
                return _fileStream.CanTimeout;
            }
        }

        public override bool CanWrite
        {
            get
            {
                ThrowIfDisposed();
                return _fileStream.CanWrite;
            }
        }

        public override long Length
        {
            get
            {
                ThrowIfDisposed();
                return _fileStream.Length;
            }
        }

        public string Name
        {
            get
            {
                AssertPathFormat(_path);
                return _path;
            }
        }

        public override long Position
        {
            get
            {
                ThrowIfDisposed();
                return _fileStream.Position;
            }
            set
            {
                ThrowIfDisposed();
                _fileStream.Position = value;
            }
        }

#if NETFRAMEWORK
        [ComVisible(false)]
#endif
        public override int ReadTimeout
        {
            get
            {
                ThrowIfDisposed();
                return _fileStream.ReadTimeout;
            }
            set
            {
                ThrowIfDisposed();
                _fileStream.ReadTimeout = value;
            }
        }

        public byte[] TransactionContext =>
            (byte[])_transactionContext?.Clone();

#if NETFRAMEWORK
        [ComVisible(false)]
#endif
        public override int WriteTimeout
        {
            get
            {
                ThrowIfDisposed();
                return _fileStream.WriteTimeout;
            }
            set
            {
                ThrowIfDisposed();
                _fileStream.WriteTimeout = value;
            }
        }

        #endregion

        #region Public Methods

#if NETFRAMEWORK
        [HostProtection(ExternalThreading = true)]
#endif
        public override IAsyncResult BeginRead(byte[] buffer, int offset, int count, AsyncCallback callback, object state)
        {
            ThrowIfDisposed();
            return _fileStream.BeginRead(buffer, offset, count, callback, state);
        }

#if NETFRAMEWORK
        [HostProtection(ExternalThreading = true)]
#endif
        public override IAsyncResult BeginWrite(byte[] buffer, int offset, int count, AsyncCallback callback, object state)
        {
            ThrowIfDisposed();

            IAsyncResult asyncResult = _fileStream.BeginWrite(buffer, offset, count, callback, state);

            if (count == 1)
            {
                _fileStream.Flush();
            }

            return asyncResult;
        }

        public override int EndRead(IAsyncResult asyncResult)
        {
            ThrowIfDisposed();
            return _fileStream.EndRead(asyncResult);
        }

        public override void EndWrite(IAsyncResult asyncResult)
        {
            ThrowIfDisposed();
            _fileStream.EndWrite(asyncResult);
        }

        public override void Flush()
        {
            ThrowIfDisposed();
            _fileStream.Flush();
        }

        public override int Read([In, Out] byte[] buffer, int offset, int count)
        {
            ThrowIfDisposed();
            return _fileStream.Read(buffer, offset, count);
        }

        public override int ReadByte()
        {
            ThrowIfDisposed();
            return _fileStream.ReadByte();
        }

        public override long Seek(long offset, SeekOrigin origin)
        {
            ThrowIfDisposed();
            return _fileStream.Seek(offset, origin);
        }

        public override void SetLength(long value)
        {
            ThrowIfDisposed();
            _fileStream.SetLength(value);
        }

        public override void Write(byte[] buffer, int offset, int count)
        {
            ThrowIfDisposed();

            _fileStream.Write(buffer, offset, count);

            if (count == 1)
            {
                _fileStream.Flush();
            }
        }

        public override void WriteByte(byte value)
        {
            ThrowIfDisposed();

            _fileStream.WriteByte(value);

            _fileStream.Flush();
        }

        #endregion

        protected override void Dispose(bool disposing)
        {
            try
            {
                if (!_isDisposed)
                {
                    try
                    {
                        if (disposing)
                        {
                            if (_fileStream != null)
                            {
                                _fileStream.Close();
                                _fileStream = null;
                            }
                        }
                    }
                    finally
                    {
                        _isDisposed = true;
                    }
                }
            }
            finally
            {
                base.Dispose(disposing);
            }
        }

        #region Private Helper Methods

        [Conditional("DEBUG")]
        private static void AssertPathFormat(string path)
        {
            Debug.Assert(path != null);
            Debug.Assert(path == path.Trim());
            Debug.Assert(path.Length > 0);
            Debug.Assert(path.StartsWith(@"\\", StringComparison.OrdinalIgnoreCase));

#if NETFRAMEWORK
            Debug.Assert(path.Length <= MaxWin32PathLengthChars);
            Debug.Assert(path.IndexOfAny(InvalidPathCharacters) < 0);
#endif
        }

#if NETFRAMEWORK
        private static void DemandAccessPermission (string path, FileAccess access)
        {
            AssertPathFormat(path);

            FileIOPermissionAccess demandPermissions;
            switch (access)
            {
                case FileAccess.Read:
                    demandPermissions = FileIOPermissionAccess.Read;
                    break;

                case FileAccess.Write:
                    demandPermissions = FileIOPermissionAccess.Write;
                    break;

                case FileAccess.ReadWrite:
                default:
                    Debug.Assert(access is FileAccess.ReadWrite);
                    demandPermissions = FileIOPermissionAccess.Read | FileIOPermissionAccess.Write;
                    break;
            }

            FileIOPermission filePerm;
            bool pathTooLong = false;

            try
            {
                filePerm = new FileIOPermission(demandPermissions, path);
                filePerm.Demand();
            }
            catch (PathTooLongException e)
            {
                pathTooLong = true;
                ADP.TraceExceptionWithoutRethrow(e);
            }

            if (pathTooLong)
            {
                filePerm = new FileIOPermission(PermissionState.Unrestricted) { AllFiles = demandPermissions };
                filePerm.Demand();
            }
        }
#endif

        private static string GetFullPathInternal(string path)
        {

            path = path.Trim();
            if (path.Length == 0)
            {
                throw ADP.Argument(StringsHelper.GetString(Strings.SqlFileStream_InvalidPath), "path");
            }

            if (!path.StartsWith(@"\\", StringComparison.Ordinal) || IsDevicePath(path))
            {
                throw ADP.Argument(StringsHelper.GetString(Strings.SqlFileStream_InvalidPath), "path");
            }

#if NETFRAMEWORK
            path = GetFullPathNameNetfx(path);
#else
            path = Path.GetFullPath(path);
#endif

            if (IsDevicePath(path) || IsDeviceUncPath(path))
            {
                throw ADP.Argument(StringsHelper.GetString(Strings.SqlFileStream_PathNotValidDiskResource), "path");
            }

            return path;
        }

#if NETFRAMEWORK
        
        private static string GetFullPathNameNetfx(string path)
        {
            
            StringBuilder buffer = new StringBuilder(path.Length + 1);

            int fullPathLength = Kernel32.GetFullPathName(path, buffer.Capacity, buffer, IntPtr.Zero);

            if (fullPathLength > buffer.Capacity)
            {
                buffer.Capacity = fullPathLength;
                fullPathLength = Kernel32.GetFullPathName(path, buffer.Capacity, buffer, IntPtr.Zero);
            }

            if (fullPathLength == 0)
            {
                int lastError = Marshal.GetLastWin32Error();
                if (lastError == 0)
                {
                    throw ADP.Argument(StringsHelper.GetString(Strings.SqlFileStream_InvalidPath), "path");
                }

                Win32Exception e = new Win32Exception(lastError);
                ADP.TraceExceptionAsReturnValue(e);
                throw e;
            }

            Debug.Assert(fullPathLength <= buffer.Capacity,
                string.Format(
                CultureInfo.InvariantCulture,
                "second call to GetFullPathName returned greater size: {0} > {1}",
                fullPathLength,
                buffer.Capacity));

            Debug.Assert(buffer.Length <= MaxWin32PathLengthChars,
                "kernel32.dll GetFullPathName returned path longer than max");

            return buffer.ToString();
        }
#endif

        private static string InitializeNtPath(string path)
        {
            AssertPathFormat(path);

            string uniqueId = Guid.NewGuid().ToString("N");
            return IsDeviceUncPath(path)
                ? string.Format(CultureInfo.InvariantCulture, @"{0}\{1}", path.Replace(@"\\.", @"\??"), uniqueId)
                : string.Format(CultureInfo.InvariantCulture, @"\??\UNC\{0}\{1}", path.Trim('\\'), uniqueId);
        }

        private static bool IsDevicePath(string path)
        {
            return IsExtendedPath(path)
                   ||
                   (
                       path.Length >= 4
                       && IsDirectorySeparator(path[0])
                       && IsDirectorySeparator(path[1])
                       && (path[2] == '.' || path[2] == '?')
                       && IsDirectorySeparator(path[3])
                   );
        }

        private static bool IsDeviceUncPath(string path)
        {
            return path.Length >= 8
                   && IsDevicePath(path)
                   && IsDirectorySeparator(path[7])
                   && path[4] == 'U'
                   && path[5] == 'N'
                   && path[6] == 'C';
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static bool IsDirectorySeparator(char c) =>
            c == Path.DirectorySeparatorChar || c == Path.AltDirectorySeparatorChar;

        private static bool IsExtendedPath(string path)
        {
            return path.Length >= 4
                   && path[0] == '\\'
                   && (path[1] == '\\' || path[1] == '?')
                   && path[2] == '?'
                   && path[3] == '\\';
        }

        private static FileStream OpenFileStream(SafeFileHandle fileHandle, FileAccess access, FileOptions options)
        {
#if NETFRAMEWORK
            bool bRevertAssert = false;
            try
            {
                SecurityPermission sp = new SecurityPermission(SecurityPermissionFlag.UnmanagedCode);
                sp.Assert();
                bRevertAssert = true;

                return new FileStream(fileHandle, access, DefaultBufferSize,(options & FileOptions.Asynchronous) != 0);
            }
            finally
            {
                if (bRevertAssert)
                {
                    CodeAccessPermission.RevertAssert();
                }
            }
#else
            return new FileStream(fileHandle, access, DefaultBufferSize, (options & FileOptions.Asynchronous) != 0);
#endif
        }

        private void OpenSqlFileStream(
            string path,
            byte[] transactionContext,
            FileAccess access,
            FileOptions options,
            long allocationSize)
        {
            if (access is not (FileAccess.Read or FileAccess.Write or FileAccess.ReadWrite))
            {
                throw ADP.ArgumentOutOfRange("access");
            }

            if ((options & ~AllowedOptions) != 0)
            {
                throw ADP.ArgumentOutOfRange("options");
            }

#if NETFRAMEWORK
            DemandAccessPermission(path, access);
#endif

            CreateOptions createOptions = 0;
            CreateDisposition createDisposition = 0;
            DesiredAccess desiredAccess = DesiredAccess.FILE_READ_ATTRIBUTES |
                                          DesiredAccess.SYNCHRONIZE;
            FileShare shareAccess = 0;

            switch (access)
            {
                case FileAccess.Read:
                    desiredAccess |= DesiredAccess.FILE_READ_DATA;
                    shareAccess = FileShare.Delete | FileShare.ReadWrite;
                    createDisposition = CreateDisposition.FILE_OPEN;
                    break;

                case FileAccess.Write:
                    desiredAccess |= DesiredAccess.FILE_WRITE_DATA;
                    shareAccess = FileShare.Delete | FileShare.Read;
                    createDisposition = CreateDisposition.FILE_OVERWRITE;
                    break;

                case FileAccess.ReadWrite:
                    desiredAccess |= DesiredAccess.FILE_READ_DATA |
                                     DesiredAccess.FILE_WRITE_DATA;
                    shareAccess = FileShare.Delete | FileShare.Read;
                    createDisposition = CreateDisposition.FILE_OVERWRITE;
                    break;

                    // Note: default case is heuristically unreachable due to check above.
            }

            if ((options & FileOptions.WriteThrough) != 0)
            {
                createOptions |= CreateOptions.FILE_WRITE_THROUGH;
            }

            if ((options & FileOptions.Asynchronous) == 0)
            {
                createOptions |= CreateOptions.FILE_SYNCHRONOUS_IO_NONALERT;
            }

            if ((options & FileOptions.SequentialScan) != 0)
            {
                createOptions |= CreateOptions.FILE_SEQUENTIAL_ONLY;
            }

            if ((options & FileOptions.RandomAccess) != 0)
            {
                createOptions |= CreateOptions.FILE_RANDOM_ACCESS;
            }

            SafeFileHandle fileHandle = null;
            try
            {
                string mappedPath = InitializeNtPath(path);

                Kernel32.SetThreadErrorMode(Kernel32.SEM_FAILCRITICALERRORS, out uint oldMode);

                // Make the interop call to open the file
                int retval;
                try
                {
                    if (transactionContext.Length >= ushort.MaxValue)
                    {
                        throw ADP.ArgumentOutOfRange("transactionContext");
                    }

                    IntPtr handle;

#if NETFRAMEWORK
                    const string traceEventMessage = "<sc.SqlFileStream.OpenSqlFileStream|ADV> {0}, desiredAccess=0x{1}, allocationSize={2}, fileAttributes=0x00, shareAccess=0x{3}, dwCreateDisposition=0x{4}, createOptions=0x{5}";
                    (retval, handle) = NtDll.CreateFile(
                        path: mappedPath,
                        eaName: EaNameString,
                        eaValue: transactionContext,
                        desiredAccess: desiredAccess,
                        fileAttributes: 0,
                        shareAccess: shareAccess,
                        createDisposition: createDisposition,
                        createOptions: createOptions,
                        impersonationLevel: ImpersonationLevel.SecurityAnonymous,
                        isDynamicTracking: false,
                        isEffectiveOnly: false);
#else
                    const string traceEventMessage = "SqlFileStream.OpenSqlFileStream | ADV | Object Id {0}, Desired Access 0x{1}, Allocation Size {2}, File Attributes 0, Share Access 0x{3}, Create Disposition 0x{4}, Create Options 0x{5}";
                    (retval, handle) = NtDll.CreateFile(
                        path: mappedPath,
                        eaName: EaNameString,
                        eaValue: transactionContext,
                        desiredAccess: desiredAccess,
                        fileAttributes: 0,
                        shareAccess: shareAccess,
                        createDisposition: createDisposition,
                        createOptions: createOptions);
#endif

                    SqlClientEventSource.Log.TryAdvancedTraceEvent(traceEventMessage, _objectId, (int)desiredAccess, allocationSize, (int)shareAccess, createDisposition, createOptions);

                    fileHandle = new SafeFileHandle(handle, true);
                }
                finally
                {
                    Kernel32.SetThreadErrorMode(oldMode, out oldMode);
                }

                switch (retval)
                {
                    case 0:
                        break;

                    case SystemErrors.ERROR_SHARING_VIOLATION:
                        throw ADP.InvalidOperation(StringsHelper.GetString(Strings.SqlFileStream_FileAlreadyInTransaction));

                    case SystemErrors.ERROR_INVALID_PARAMETER:
                        throw ADP.Argument(StringsHelper.GetString(Strings.SqlFileStream_InvalidParameter));

                    case SystemErrors.ERROR_FILE_NOT_FOUND:
                        DirectoryNotFoundException dirNotFoundException = new DirectoryNotFoundException();
                        ADP.TraceExceptionAsReturnValue(dirNotFoundException);
                        throw dirNotFoundException;

                    default:
                        uint error = NtDll.RtlNtStatusToDosError(retval);
                        if (error == SystemErrors.ERROR_MR_MID_NOT_FOUND)
                        {
                            // status code could not be mapped to a Win32 error code
                            error = (uint)retval;
                        }

                        Win32Exception win32Exception = new Win32Exception(unchecked((int)error));
                        ADP.TraceExceptionAsReturnValue(win32Exception);
                        throw win32Exception;
                }

                // Make sure the file handle is usable for us
                if (fileHandle.IsInvalid)
                {
                    Win32Exception e = new Win32Exception(SystemErrors.ERROR_INVALID_HANDLE);
                    ADP.TraceExceptionAsReturnValue(e);
                    throw e;
                }

                if (Kernel32.GetFileType(fileHandle) != FileTypes.FILE_TYPE_DISK)
                {
                    fileHandle.Dispose();
                    throw ADP.Argument(StringsHelper.GetString(Strings.SqlFileStream_PathNotValidDiskResource));
                }

                if (access is FileAccess.ReadWrite)
                {
                    uint ioControlCode = Kernel32.CtlCode(
                        Kernel32.FILE_DEVICE_FILE_SYSTEM,
                        IoControlCodeFunctionCode,
                        (byte)IoControlTransferType.METHOD_BUFFERED,
                        (byte)IoControlCodeAccess.FILE_ANY_ACCESS);

                    if (!Kernel32.DeviceIoControl(fileHandle, ioControlCode, IntPtr.Zero, 0, IntPtr.Zero, 0, out _, IntPtr.Zero))
                    {
                        Win32Exception e = new Win32Exception(Marshal.GetLastWin32Error());
                        ADP.TraceExceptionAsReturnValue(e);
                        throw e;
                    }
                }

                Debug.Assert(_fileStream is null);
                _fileStream = OpenFileStream(fileHandle, access, options);
            }
            catch
            {
                if (fileHandle is not null && !fileHandle.IsInvalid)
                {
                    fileHandle.Dispose();
                }

                throw;
            }
        }

        private void ThrowIfDisposed()
        {
            if (_isDisposed)
            {
                throw ADP.ObjectDisposed(this);
            }
        }

        #endregion
    }
}
