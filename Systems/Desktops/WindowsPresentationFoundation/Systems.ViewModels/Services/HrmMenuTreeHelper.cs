using Systems.Interfaces.Enums;
// Thêm mới: Bộ chuyển đổi cây Menu từ API /api/hrm/menus/my sang các nhóm SidebarSection khớp thiết kế Figma 01.2.
using DTO.Authentication;
using DTO.Interfaces.Authentication;
using Systems.Interfaces;
using Systems.ViewModels.Models;

namespace Systems.ViewModels.Services
{
    /// <summary>
    /// Dựng danh sách nhóm điều hướng thanh bên trái từ kết quả /api/hrm/menus/my.
    /// </summary>
    public static class HrmMenuTreeHelper
    {
        /// <summary>
        /// Chuyển cây <see cref="En_UserMenuTreeNode"/> thành danh sách <see cref="In_SidebarSection"/>.
        /// Nếu API trả về cây có nút cha làm nhóm thì lấy trực tiếp; nếu danh sách phẳng thì tự gom nhóm theo mã/đường dẫn.
        /// </summary>
        public static List<In_SidebarSection> BuildSections(IReadOnlyList<En_UserMenuTreeNode> apiNodes, string activeModuleCode)
        {
            string module = string.IsNullOrWhiteSpace(activeModuleCode) ? "HRM" : activeModuleCode.Trim().ToUpperInvariant();
            List<En_UserMenuTreeNode> visible = (apiNodes ?? Array.Empty<En_UserMenuTreeNode>())
                .Where(n => n.CanView)
                .OrderBy(n => n.SortOrder)
                .ToList();

            if (visible.Count == 0)
                return BuildFallbackSections(module);

            // Trường hợp 1: Cây có nút cha chứa danh sách con (Section -> NavItem).
            bool hasGroupedChildren = visible.Any(n => n.Children is { Count: > 0 });
            if (hasGroupedChildren)
            {
                var sections = new List<In_SidebarSection>();
                var standaloneItems = new List<In_SidebarNavItem>();

                foreach (En_UserMenuTreeNode root in visible)
                {
                    List<In_SidebarNavItem> children = (root.Children ?? new List<In_UserMenuTreeNode>())
                        .Where(c => c.CanView)
                        .OrderBy(c => c.SortOrder)
                        // Thay đổi: Mở rộng HRM_EMPLOYEES thành 4 màn hình 02.1–02.4 và HRM_ATTENDANCE thành 3 màn hình 03.1–03.3, kế thừa nguyên vẹn cờ quyền từ API.
                        .SelectMany(c => ExpandNavItems(c))
                        .ToList();

                    if (children.Count > 0)
                    {
                        sections.Add(new En_SidebarSection
                        {
                            Title = root.DisplayName.Trim().ToUpperInvariant(),
                            Items = children
                        });
                    }
                    else
                    {
                        standaloneItems.Add(ToNavItem(root));
                    }
                }

                if (standaloneItems.Count > 0)
                {
                    sections.Insert(0, new En_SidebarSection
                    {
                        Title = "TỔNG QUAN",
                        Items = standaloneItems
                    });
                }

                EnsureDashboardFirst(sections, module);
                return sections;
            }

            // Trường hợp 2: Danh sách phẳng -> gom vào các nhóm chuẩn theo Figma 01.2.
            var grouped = new Dictionary<string, List<In_SidebarNavItem>>(StringComparer.OrdinalIgnoreCase);
            foreach (En_UserMenuTreeNode node in visible)
            {
                string groupName = ResolveSectionTitle(node, module);
                if (!grouped.TryGetValue(groupName, out List<In_SidebarNavItem>? bucket))
                {
                    bucket = new List<In_SidebarNavItem>();
                    grouped[groupName] = bucket;
                }
                bucket.AddRange(ExpandNavItems(node));
            }

            string[] preferredOrder =
            {
                "TỔNG QUAN",
                "NHÂN SỰ",
                "CHẤM CÔNG & CA",
                "CÔNG VIỆC & LƯƠNG",
                "QUẢN TRỊ KHÁC",
                "KHÁCH HÀNG (CRM)",
                "HỆ THỐNG"
            };

            var orderedSections = new List<In_SidebarSection>();
            foreach (string key in preferredOrder)
            {
                if (grouped.TryGetValue(key, out List<In_SidebarNavItem>? items) && items.Count > 0)
                {
                    orderedSections.Add(new En_SidebarSection { Title = key, Items = items });
                    grouped.Remove(key);
                }
            }

            foreach (KeyValuePair<string, List<In_SidebarNavItem>> rest in grouped)
            {
                if (rest.Value.Count > 0)
                    orderedSections.Add(new En_SidebarSection { Title = rest.Key, Items = rest.Value });
            }

            EnsureDashboardFirst(orderedSections, module);
            // Thêm mới: Đảm bảo mọi tài khoản HRM đều thấy mục 06.2 Nhắn tin nội bộ ngay cả khi không có quyền menu 06.1 Phân quyền.
            if (module == "HRM") EnsureInternalChatPresent(orderedSections);
            return orderedSections;
        }

        // Thêm mới: Hiển thị tên tiếng Việt cho mục công việc ngay cả khi cơ sở dữ liệu chưa chạy lại script;
        // chỉ thay tên mặc định cũ, giữ nguyên tên mà người dùng đã tự đặt.
        private static string TranslateTaskMenuName(In_UserMenuTreeNode node)
        {
            string code = (node.MenuCode ?? string.Empty).Trim().ToUpperInvariant();
            string route = (node.RoutePath ?? string.Empty).Trim().ToLowerInvariant();
            if (code is "HRM_TODO_KANBAN" or "HRM_TASKS" || route is "/hrm/tasks" or "/tasks")
            {
                if (node.DisplayName is "04.1 To-do Kanban" or "To-do Kanban" or "To-do Task (3 bước)" or "To-do Task" or "To-do Kanban (3 bước)")
                    return code == "HRM_TODO_KANBAN" || node.DisplayName.StartsWith("04.1", StringComparison.Ordinal)
                        ? "04.1 Bảng theo dõi công việc"
                        : "Bảng theo dõi công việc";
            }
            return node.DisplayName;
        }

        private static In_SidebarNavItem ToNavItem(In_UserMenuTreeNode node) => new En_SidebarNavItem
        {
            Id = node.Id,
            MenuCode = node.MenuCode,
            // Sửa: Ánh xạ tên menu công việc cũ sang tiếng Việt.
            DisplayName = TranslateTaskMenuName(node),
            RoutePath = node.RoutePath,
            IconKey = node.IconKey,
            // Thêm mới: Ánh xạ mã menu / IconKey sang chuỗi biểu tượng Contellation.Icons (fa:...) để hiện khi menu mở rộng lẫn thu gọn.
            IconKind = ResolveIconKind(node.MenuCode, node.IconKey, node.RoutePath),
            CanView = node.CanView,
            CanCreate = node.CanCreate,
            CanUpdate = node.CanUpdate,
            CanDelete = node.CanDelete,
            CanApprove = node.CanApprove
        };

        private static string ResolveSectionTitle(En_UserMenuTreeNode node, string module)
        {
            string probe = $"{node.MenuCode} {node.RoutePath} {node.DisplayName}".ToUpperInvariant();
            if (module == "CRM")
                return probe.Contains("DASHBOARD") || probe.Contains("TỔNG QUAN") ? "TỔNG QUAN" : "KHÁCH HÀNG (CRM)";

            if (probe.Contains("DASHBOARD") || probe.Contains("TRANG CHỦ") || probe.Contains("TỔNG QUAN"))
                return "TỔNG QUAN";
            if (probe.Contains("EMP") || probe.Contains("NHÂN SỰ") || probe.Contains("LÝ LỊCH") || probe.Contains("ORG") || probe.Contains("TỔ CHỨC"))
                return "NHÂN SỰ";
            if (probe.Contains("SHIFT") || probe.Contains("ATTEND") || probe.Contains("CHẤM CÔNG") || probe.Contains("LEAVE") || probe.Contains("ĐƠN"))
                return "CHẤM CÔNG & CA";
            if (probe.Contains("TASK") || probe.Contains("PAYROLL") || probe.Contains("LƯƠNG") || probe.Contains("KPI"))
                return "CÔNG VIỆC & LƯƠNG";
            if (probe.Contains("VIOLAT") || probe.Contains("REWARD") || probe.Contains("CONTRACT") || probe.Contains("ASSET") || probe.Contains("TRAIN"))
                return "QUẢN TRỊ KHÁC";
            return "HỆ THỐNG";
        }

        private static void EnsureDashboardFirst(List<In_SidebarSection> sections, string module)
        {
            bool hasDashboard = sections.SelectMany(s => s.Items).Any(IsDashboardItem);
            if (!hasDashboard)
            {
                var dash = new En_SidebarNavItem
                {
                    Id = $"{module}_DASHBOARD",
                    MenuCode = $"{module}_DASHBOARD",
                    DisplayName = module == "CRM" ? "Trang chủ CRM (Dashboard)" : "Trang chủ (Dashboard)",
                    RoutePath = "/dashboard",
                    // Thêm mới: Biểu tượng trang chủ cho mục Dashboard.
                    IconKind = "fa:House",
                    CanView = true
                };

                sections.Insert(0, new En_SidebarSection
                {
                    Title = "TỔNG QUAN",
                    Items = new List<In_SidebarNavItem> { dash }
                });
            }
        }

        // Thêm mới: Bổ sung mục 06.2 Nhắn tin nội bộ vào nhóm HỆ THỐNG nếu vai trò hiện tại chưa có menu HRM_PERMISSIONS.
        private static void EnsureInternalChatPresent(List<In_SidebarSection> sections)
        {
            if (sections.SelectMany(s => s.Items).Any(i => string.Equals(i.MenuCode, "HRM_INTERNAL_CHAT", StringComparison.OrdinalIgnoreCase)))
                return;

            var chatItem = new En_SidebarNavItem
            {
                Id = "HRM_INTERNAL_CHAT",
                MenuCode = "HRM_INTERNAL_CHAT",
                DisplayName = "06.2 Nhắn tin nội bộ",
                RoutePath = "/hrm/chat",
                IconKind = "fa:Comments",
                CanView = true,
                CanCreate = true,
                CanUpdate = true
            };

            In_SidebarSection? sysSection = sections.FirstOrDefault(s => s.Title == "HỆ THỐNG");
            if (sysSection is not null)
            {
                int idx = sections.IndexOf(sysSection);
                var updatedItems = new List<In_SidebarNavItem>(sysSection.Items) { chatItem };
                sections[idx] = new En_SidebarSection { Title = sysSection.Title, Items = updatedItems };
            }
            else
                sections.Add(new En_SidebarSection { Title = "HỆ THỐNG", Items = new List<In_SidebarNavItem> { chatItem } });
        }

        public static bool IsDashboardItem(In_SidebarNavItem? item)
        {
            if (item is null) return false;
            string probe = $"{item.MenuCode} {item.RoutePath} {item.DisplayName}".ToUpperInvariant();
            return probe.Contains("DASHBOARD") || probe.Contains("TRANG CHỦ");
        }

        // Thêm mới: Ánh xạ mục menu được chọn sang khóa màn hình Core HRM tương ứng.
        public static E_HrmScreenKey ResolveScreenKey(In_SidebarNavItem? item)
        {
            if (item is null || IsDashboardItem(item)) return E_HrmScreenKey.Dashboard;
            string code = (item.MenuCode ?? string.Empty).Trim().ToUpperInvariant();
            string route = (item.RoutePath ?? string.Empty).Trim().ToLowerInvariant();

            if (code == "HRM_EMP_LIST" || code == "HRM_EMPLOYEES" || route == "/hrm/employees")
                return E_HrmScreenKey.EmployeeList;
            if (code == "HRM_EMP_DETAIL" || route == "/hrm/employees/detail")
                return E_HrmScreenKey.EmployeeDetail;
            if (code == "HRM_EMP_RESUME" || route == "/hrm/employees/resume")
                return E_HrmScreenKey.EmployeeResume;
            if (code == "HRM_ORG_CHART" || route == "/hrm/org-chart")
                return E_HrmScreenKey.OrgChart;
            if (code == "HRM_SHIFT_SETUP" || route == "/hrm/shifts")
                return E_HrmScreenKey.ShiftSetup;
            if (code == "HRM_SCHEDULE_ATTENDANCE" || code == "HRM_ATTENDANCE" || route == "/hrm/attendance")
                return E_HrmScreenKey.ScheduleAttendance;
            if (code == "HRM_ATTENDANCE_REQUESTS" || route == "/hrm/attendance-requests")
                return E_HrmScreenKey.AttendanceRequests;
            // Thêm mới: Ánh xạ màn hình 03.4 Máy chấm công & Wi-Fi và 03.5 Kiosk & QR chấm công.
            if (code == "HRM_ATTENDANCE_DEVICES" || route == "/hrm/attendance-devices")
                return E_HrmScreenKey.AttendanceDevices;
            if (code == "HRM_ATTENDANCE_KIOSK_QR" || route == "/hrm/attendance-kiosk-qr")
                return E_HrmScreenKey.AttendanceKioskQr;
            // Thêm mới: Ánh xạ 8 màn hình Operations (04.1–06.2).
            if (code == "HRM_TODO_KANBAN" || route == "/hrm/tasks")
                return E_HrmScreenKey.TodoKanban;
            if (code == "HRM_PAYROLL_VN" || code == "HRM_PAYROLL" || route == "/hrm/payroll")
                return E_HrmScreenKey.PayrollVn;
            if (code == "HRM_KPI_EVAL" || route == "/hrm/kpi")
                return E_HrmScreenKey.KpiEvaluation;
            if (code == "HRM_VIOLATIONS_LIST" || code == "HRM_VIOLATIONS" || route == "/hrm/violations")
                return E_HrmScreenKey.Violations;
            if (code == "HRM_REWARDS" || route == "/hrm/rewards")
                return E_HrmScreenKey.Rewards;
            if (code == "HRM_CONTRACTS_ASSETS_TRAINING" || route == "/hrm/contracts-assets-training")
                return E_HrmScreenKey.ContractsAssetsTraining;
            if (code == "HRM_PERMISSIONS_MATRIX" || code == "HRM_PERMISSIONS" || route == "/hrm/menus")
                return E_HrmScreenKey.Permissions;
            if (code == "HRM_INTERNAL_CHAT" || route == "/hrm/chat")
                return E_HrmScreenKey.InternalChat;

            return E_HrmScreenKey.PermissionsFallback;
        }

        // Thêm mới: Mở rộng mục menu cha từ API thành các màn hình Core HRM chi tiết với cùng cờ quyền CanView/CanCreate/CanUpdate/CanDelete/CanApprove.
        private static IEnumerable<In_SidebarNavItem> ExpandNavItems(In_UserMenuTreeNode node)
        {
            string code = (node.MenuCode ?? string.Empty).Trim().ToUpperInvariant();
            if (code == "HRM_EMPLOYEES")
            {
                yield return CloneWith(node, "HRM_EMP_LIST", "02.1 Danh sách nhân sự", "/hrm/employees");
                yield return CloneWith(node, "HRM_ORG_CHART", "02.4 Sơ đồ tổ chức", "/hrm/org-chart");
                yield break;
            }
            if (code == "HRM_ATTENDANCE")
            {
                yield return CloneWith(node, "HRM_SHIFT_SETUP", "03.1 Cấu hình Ca làm việc", "/hrm/shifts");
                yield return CloneWith(node, "HRM_SCHEDULE_ATTENDANCE", "03.2 Phân ca & Chấm công", "/hrm/attendance");
                yield return CloneWith(node, "HRM_ATTENDANCE_REQUESTS", "03.3 Đơn từ & Phép năm", "/hrm/attendance-requests");
                // Thêm mới: Bổ sung màn hình 03.4 Máy chấm công & Wi-Fi nội bộ và 03.5 Kiosk & QR chấm công.
                yield return CloneWith(node, "HRM_ATTENDANCE_DEVICES", "03.4 Máy chấm công & Wi-Fi", "/hrm/attendance-devices");
                yield return CloneWith(node, "HRM_ATTENDANCE_KIOSK_QR", "03.5 Kiosk & QR chấm công", "/hrm/attendance-kiosk-qr");
                yield break;
            }
            // Thêm mới: Mở rộng 3 nhóm menu Operations thành 8 màn hình chi tiết 04.1–06.2 kế thừa đầy đủ cờ quyền từ API.
            if (code == "HRM_PAYROLL")
            {
                // Sửa: Đổi tên hiển thị mục 04.1 sang tiếng Việt, giữ nguyên mã menu và đường dẫn.
                yield return CloneWith(node, "HRM_TODO_KANBAN", "04.1 Bảng theo dõi công việc", "/hrm/tasks");
                yield return CloneWith(node, "HRM_PAYROLL_VN", "04.2 Tính lương chuẩn VN", "/hrm/payroll");
                yield return CloneWith(node, "HRM_KPI_EVAL", "04.3 Đánh giá KPI", "/hrm/kpi");
                yield break;
            }
            if (code == "HRM_VIOLATIONS")
            {
                yield return CloneWith(node, "HRM_VIOLATIONS_LIST", "05.1 Vi phạm & Kỷ luật", "/hrm/violations");
                yield return CloneWith(node, "HRM_REWARDS", "05.2 Khen thưởng", "/hrm/rewards");
                yield return CloneWith(node, "HRM_CONTRACTS_ASSETS_TRAINING", "05.3 Hợp đồng · Tài sản · Đào tạo", "/hrm/contracts-assets-training");
                yield break;
            }
            if (code == "HRM_PERMISSIONS")
            {
                yield return CloneWith(node, "HRM_PERMISSIONS_MATRIX", "06.1 Phân quyền", "/hrm/menus");
                yield return CloneWith(node, "HRM_INTERNAL_CHAT", "06.2 Nhắn tin nội bộ", "/hrm/chat");
                yield break;
            }
            yield return ToNavItem(node);
        }

        private static En_SidebarNavItem CloneWith(In_UserMenuTreeNode source, string menuCode, string displayName, string routePath) => new()
        {
            Id = menuCode,
            MenuCode = menuCode,
            DisplayName = displayName,
            RoutePath = routePath,
            // Thêm mới: Gán biểu tượng tương ứng cho từng mục menu con mở rộng.
            IconKind = ResolveIconKind(menuCode, source.IconKey, routePath),
            CanView = source.CanView,
            CanCreate = source.CanCreate,
            CanUpdate = source.CanUpdate,
            CanDelete = source.CanDelete,
            CanApprove = source.CanApprove
        };

        // Thêm mới: Ánh xạ mã menu / IconKey từ AppMenu / RoutePath sang biểu tượng FontAwesome trong Contellation.Icons.Wpf.
        public static string ResolveIconKind(string? menuCode, string? iconKey, string? routePath)
        {
            string code = (menuCode ?? string.Empty).Trim().ToUpperInvariant();
            string route = (routePath ?? string.Empty).Trim().ToLowerInvariant();
            string key = (iconKey ?? string.Empty).Trim().ToLowerInvariant();

            if (code.Contains("DASHBOARD") || route.Contains("dashboard")) return "fa:House";
            if (code == "HRM_EMP_LIST" || code == "HRM_EMPLOYEES" || route == "/hrm/employees") return "fa:Users";
            if (code == "HRM_ORG_CHART" || code == "HRM_ORG" || route.Contains("org")) return "fa:Sitemap";
            if (code == "HRM_SHIFT_SETUP" || code == "HRM_SHIFTS" || route.Contains("shift")) return "fa:Clock";
            if (code == "HRM_SCHEDULE_ATTENDANCE" || code == "HRM_ATTENDANCE" || route == "/hrm/attendance") return "fa:CalendarDays";
            if (code == "HRM_ATTENDANCE_REQUESTS" || code == "HRM_REQUESTS" || route.Contains("request")) return "fa:FileLines";
            // Sửa: Ưu tiên khớp mã menu và route cụ thể của từng màn hình 04.1–06.2 trước khi rơi về IconKey của menu cha.
            if (code.Contains("TASK") || code.Contains("TODO") || route.Contains("task")) return "fa:ListCheck";
            if (code.Contains("KPI") || route.Contains("kpi")) return "fa:ChartLine";
            if (code.Contains("REWARD") || route.Contains("reward")) return "fa:Award";
            if (code.Contains("CONTRACT") || route.Contains("contract")) return "fa:Briefcase";
            if (code.Contains("CHAT") || route.Contains("chat")) return "fa:Comments";
            if (code.Contains("VIOLAT") || route.Contains("violation") || key == "shieldalert") return "fa:ShieldHalved";
            if (code.Contains("PAYROLL") || route.Contains("payroll") || key == "wallet") return "fa:Wallet";
            if (code.Contains("PERM") || code.Contains("ROLE") || route.Contains("menu") || route.Contains("role") || key == "lock") return "fa:Lock";
            if (code.Contains("CUSTOMER") || route.Contains("customer")) return "fa:AddressCard";

            return key switch
            {
                "people" or "badge" => "fa:Users",
                "calendarclock" => "fa:CalendarCheck",
                _ => "fa:Building"
            };
        }

        private static List<In_SidebarSection> BuildFallbackSections(string module)
        {
            if (module == "CRM")
            {
                return new List<In_SidebarSection>
                {
                    new En_SidebarSection
                    {
                        Title = "TỔNG QUAN",
                        Items = new List<In_SidebarNavItem>
                        {
                            new En_SidebarNavItem { Id = "CRM_DASHBOARD", MenuCode = "CRM_DASHBOARD", DisplayName = "Trang chủ CRM (Dashboard)", RoutePath = "/crm/dashboard", IconKind = ResolveIconKind("CRM_DASHBOARD", null, "/crm/dashboard"), CanView = true }
                        }
                    },
                    new En_SidebarSection
                    {
                        Title = "KHÁCH HÀNG (CRM)",
                        Items = new List<In_SidebarNavItem>
                        {
                            new En_SidebarNavItem { Id = "CRM_CUSTOMERS", MenuCode = "CRM_CUSTOMERS", DisplayName = "Danh sách Khách hàng", RoutePath = "/crm/customers", IconKind = ResolveIconKind("CRM_CUSTOMERS", null, "/crm/customers"), CanView = true }
                        }
                    }
                };
            }

            return new List<In_SidebarSection>
            {
                new En_SidebarSection
                {
                    Title = "TỔNG QUAN",
                    Items = new List<In_SidebarNavItem>
                    {
                        new En_SidebarNavItem { Id = "HRM_DASHBOARD", MenuCode = "HRM_DASHBOARD", DisplayName = "Trang chủ (Dashboard)", RoutePath = "/dashboard", IconKind = ResolveIconKind("HRM_DASHBOARD", null, "/dashboard"), CanView = true }
                    }
                },
                new En_SidebarSection
                {
                    Title = "NHÂN SỰ",
                    Items = new List<In_SidebarNavItem>
                    {
                        new En_SidebarNavItem { Id = "HRM_EMPLOYEES", MenuCode = "HRM_EMPLOYEES", DisplayName = "Hồ sơ nhân sự", RoutePath = "/employees", IconKind = ResolveIconKind("HRM_EMPLOYEES", null, "/employees"), CanView = true },
                        new En_SidebarNavItem { Id = "HRM_ORG", MenuCode = "HRM_ORG", DisplayName = "Sơ đồ tổ chức & Công ty", RoutePath = "/org-chart", IconKind = ResolveIconKind("HRM_ORG", null, "/org-chart"), CanView = true }
                    }
                },
                new En_SidebarSection
                {
                    Title = "CHẤM CÔNG & CA",
                    Items = new List<In_SidebarNavItem>
                    {
                        new En_SidebarNavItem { Id = "HRM_SHIFTS", MenuCode = "HRM_SHIFTS", DisplayName = "Cấu hình Ca làm việc", RoutePath = "/shifts", IconKind = ResolveIconKind("HRM_SHIFTS", null, "/shifts"), CanView = true },
                        new En_SidebarNavItem { Id = "HRM_ATTENDANCE", MenuCode = "HRM_ATTENDANCE", DisplayName = "Lịch & Chấm công", RoutePath = "/attendance", IconKind = ResolveIconKind("HRM_ATTENDANCE", null, "/attendance"), CanView = true },
                        new En_SidebarNavItem { Id = "HRM_REQUESTS", MenuCode = "HRM_REQUESTS", DisplayName = "Đơn từ & Biểu mẫu", RoutePath = "/requests", IconKind = ResolveIconKind("HRM_REQUESTS", null, "/requests"), CanView = true }
                    }
                },
                new En_SidebarSection
                {
                    Title = "CÔNG VIỆC & LƯƠNG",
                    Items = new List<In_SidebarNavItem>
                    {
                        // Sửa: Dịch tên mục công việc trong menu dự phòng.
                        new En_SidebarNavItem { Id = "HRM_TASKS", MenuCode = "HRM_TASKS", DisplayName = "Bảng theo dõi công việc", RoutePath = "/tasks", IconKind = ResolveIconKind("HRM_TASKS", null, "/tasks"), CanView = true },
                        new En_SidebarNavItem { Id = "HRM_PAYROLL", MenuCode = "HRM_PAYROLL", DisplayName = "Tính lương chuẩn VN", RoutePath = "/payroll", IconKind = ResolveIconKind("HRM_PAYROLL", null, "/payroll"), CanView = true },
                        new En_SidebarNavItem { Id = "HRM_KPI", MenuCode = "HRM_KPI", DisplayName = "Đánh giá KPI", RoutePath = "/kpi", IconKind = ResolveIconKind("HRM_KPI", null, "/kpi"), CanView = true }
                    }
                },
                new En_SidebarSection
                {
                    Title = "QUẢN TRỊ KHÁC",
                    Items = new List<In_SidebarNavItem>
                    {
                        new En_SidebarNavItem { Id = "HRM_VIOLATIONS", MenuCode = "HRM_VIOLATIONS", DisplayName = "Vi phạm & Kỷ luật", RoutePath = "/violations", IconKind = ResolveIconKind("HRM_VIOLATIONS", null, "/violations"), CanView = true },
                        new En_SidebarNavItem { Id = "HRM_REWARDS", MenuCode = "HRM_REWARDS", DisplayName = "Khen thưởng", RoutePath = "/rewards", IconKind = ResolveIconKind("HRM_REWARDS", null, "/rewards"), CanView = true },
                        new En_SidebarNavItem { Id = "HRM_CONTRACTS", MenuCode = "HRM_CONTRACTS", DisplayName = "Hợp đồng · Tài sản · Đào tạo", RoutePath = "/contracts", IconKind = ResolveIconKind("HRM_CONTRACTS", null, "/contracts"), CanView = true }
                    }
                },
                new En_SidebarSection
                {
                    Title = "HỆ THỐNG",
                    Items = new List<In_SidebarNavItem>
                    {
                        new En_SidebarNavItem { Id = "HRM_PERMISSIONS", MenuCode = "HRM_PERMISSIONS", DisplayName = "Phân quyền", RoutePath = "/permissions", IconKind = ResolveIconKind("HRM_PERMISSIONS", null, "/permissions"), CanView = true },
                        new En_SidebarNavItem { Id = "HRM_CHAT", MenuCode = "HRM_CHAT", DisplayName = "Nhắn tin nội bộ", RoutePath = "/chat", IconKind = ResolveIconKind("HRM_CHAT", null, "/chat"), CanView = true }
                    }
                }
            };
        }
    }
}
