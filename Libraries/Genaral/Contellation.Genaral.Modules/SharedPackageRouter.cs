// Thêm mới: Bộ phân luồng Shared Project Contellation.Genaral ở runtime (mở/đóng gói theo nền tảng, tự mở phụ thuộc theo thứ tự topo, an toàn đa luồng).
namespace Contellation.Genaral.Modules
{
    /// <summary>
    /// Bộ định tuyến Shared Project Contellation.Genaral: áp hồ sơ nền tảng, mở/đóng gói kèm phụ thuộc.
    /// </summary>
    public sealed class SharedPackageRouter
    {
        private readonly object _sync = new();
        private readonly Dictionary<string, SharedPackageDescriptor> _packages;
        private AppPlatform _currentPlatform = AppPlatform.Custom;

        /// <summary>Khởi tạo router với danh sách gói mặc định của Contellation.Genaral.</summary>
        public SharedPackageRouter()
            : this(SharedPackageRegistry.CreateDefaultPackages())
        {
        }

        /// <summary>Khởi tạo router với danh sách gói tùy chỉnh (phục vụ kiểm thử).</summary>
        public SharedPackageRouter(IEnumerable<SharedPackageDescriptor> packages)
        {
            if (packages is null)
                throw new ArgumentNullException(nameof(packages));

            _packages = packages.ToDictionary(p => p.Id, StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>Hồ sơ nền tảng đang áp dụng.</summary>
        public AppPlatform CurrentPlatform
        {
            get { lock (_sync) return _currentPlatform; }
        }

        /// <summary>Áp hồ sơ nền tảng: mở các gói phù hợp và đóng các gói còn lại.</summary>
        public void ApplyPlatformProfile(AppPlatform platform)
        {
            lock (_sync)
            {
                _currentPlatform = platform;
                HashSet<string> desired = new(SharedPackageRegistry.GetDefaultPackageIdsForPlatform(platform), StringComparer.OrdinalIgnoreCase);

                // Đóng trước các gói không thuộc hồ sơ để tránh giữ trạng thái thừa.
                foreach (SharedPackageDescriptor package in _packages.Values.Where(p => p.IsLoaded && !desired.Contains(p.Id)).ToArray())
                    ClosePackageUnlocked(package.Id, cascadeDependents: true);

                foreach (string id in desired)
                    OpenPackageUnlocked(id);
            }
        }

        /// <summary>Mở một gói và toàn bộ phụ thuộc theo thứ tự topo.</summary>
        public void OpenPackage(string packageId)
        {
            if (string.IsNullOrWhiteSpace(packageId))
                throw new ArgumentException("Id gói không được để trống.", nameof(packageId));

            lock (_sync)
            {
                OpenPackageUnlocked(packageId);
            }
        }

        /// <summary>
        /// Đóng một gói. Nếu <paramref name="cascadeDependents"/> = <c>true</c> thì đóng luôn các gói đang phụ thuộc vào nó.
        /// </summary>
        public void ClosePackage(string packageId, bool cascadeDependents = false)
        {
            if (string.IsNullOrWhiteSpace(packageId))
                throw new ArgumentException("Id gói không được để trống.", nameof(packageId));

            lock (_sync)
            {
                ClosePackageUnlocked(packageId, cascadeDependents);
            }
        }

        /// <summary>Cho biết gói <paramref name="packageId"/> đang mở hay không.</summary>
        public bool IsPackageOpen(string packageId)
        {
            lock (_sync)
            {
                return _packages.TryGetValue(packageId, out SharedPackageDescriptor? package) && package.IsLoaded;
            }
        }

        /// <summary>Lấy danh sách các gói đang mở.</summary>
        public IReadOnlyList<SharedPackageDescriptor> GetOpenPackages()
        {
            lock (_sync)
            {
                return _packages.Values.Where(p => p.IsLoaded).OrderBy(p => p.Id).ToArray();
            }
        }

        /// <summary>Lấy danh sách các gói đang đóng.</summary>
        public IReadOnlyList<SharedPackageDescriptor> GetClosedPackages()
        {
            lock (_sync)
            {
                return _packages.Values.Where(p => !p.IsLoaded).OrderBy(p => p.Id).ToArray();
            }
        }

        /// <summary>Lấy danh sách gói được khuyến nghị cho hồ sơ nền tảng <paramref name="platform"/>.</summary>
        public IReadOnlyList<SharedPackageDescriptor> GetPackagesForPlatform(AppPlatform platform)
        {
            HashSet<string> ids = new(SharedPackageRegistry.GetDefaultPackageIdsForPlatform(platform), StringComparer.OrdinalIgnoreCase);
            lock (_sync)
            {
                return _packages.Values.Where(p => ids.Contains(p.Id)).OrderBy(p => p.Id).ToArray();
            }
        }

        /// <summary>Bảo vệ runtime: ném ngoại lệ nếu gói chưa được mở.</summary>
        public void RequirePackage(string packageId)
        {
            if (!IsPackageOpen(packageId))
                throw new InvalidOperationException($"Gói '{packageId}' chưa được mở. Hãy gọi OpenPackage hoặc ApplyPlatformProfile trước.");
        }

        /// <summary>Lấy mô tả gói theo Id (hoặc <c>null</c> nếu không tồn tại).</summary>
        public SharedPackageDescriptor? GetPackage(string packageId)
        {
            lock (_sync)
            {
                return _packages.TryGetValue(packageId, out SharedPackageDescriptor? package) ? package : null;
            }
        }

        private void OpenPackageUnlocked(string packageId)
        {
            if (!_packages.TryGetValue(packageId, out SharedPackageDescriptor? package))
                throw new KeyNotFoundException($"Không tìm thấy gói Contellation.Genaral có Id '{packageId}'.");

            if (package.IsLoaded)
                return;

            var visiting = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string depId in ResolveDependenciesTopo(packageId, visiting))
            {
                if (!_packages.TryGetValue(depId, out SharedPackageDescriptor? dep))
                    throw new KeyNotFoundException($"Gói '{packageId}' phụ thuộc vào '{depId}' nhưng không tìm thấy trong registry.");

                if (!dep.IsLoaded)
                    dep.MarkOpened();
            }
        }

        private void ClosePackageUnlocked(string packageId, bool cascadeDependents)
        {
            if (!_packages.TryGetValue(packageId, out SharedPackageDescriptor? package))
                throw new KeyNotFoundException($"Không tìm thấy gói Contellation.Genaral có Id '{packageId}'.");

            if (!package.IsLoaded)
                return;

            if (cascadeDependents)
            {
                foreach (SharedPackageDescriptor dependent in _packages.Values
                    .Where(p => p.IsLoaded && p.Dependencies.Any(d => d.Equals(packageId, StringComparison.OrdinalIgnoreCase)))
                    .ToArray())
                {
                    ClosePackageUnlocked(dependent.Id, cascadeDependents: true);
                }
            }
            else
            {
                SharedPackageDescriptor[] blockers = _packages.Values
                    .Where(p => p.IsLoaded && p.Dependencies.Any(d => d.Equals(packageId, StringComparison.OrdinalIgnoreCase)))
                    .ToArray();

                if (blockers.Length > 0)
                {
                    string names = string.Join(", ", blockers.Select(b => b.Id));
                    throw new InvalidOperationException(
                        $"Không thể đóng '{packageId}' vì vẫn còn gói đang mở phụ thuộc vào nó: {names}. " +
                        "Hãy đóng các gói phụ thuộc trước hoặc đặt cascadeDependents = true.");
                }
            }

            package.MarkClosed();
        }

        private IEnumerable<string> ResolveDependenciesTopo(string packageId, HashSet<string> visiting)
        {
            if (!visiting.Add(packageId))
                throw new InvalidOperationException($"Phát hiện vòng phụ thuộc khi mở gói '{packageId}'.");

            if (!_packages.TryGetValue(packageId, out SharedPackageDescriptor? package))
                throw new KeyNotFoundException($"Không tìm thấy gói Contellation.Genaral có Id '{packageId}'.");

            foreach (string dep in package.Dependencies)
            {
                foreach (string nested in ResolveDependenciesTopo(dep, visiting))
                    yield return nested;
            }

            visiting.Remove(packageId);
            yield return packageId;
        }
    }
}
