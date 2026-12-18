namespace Contellation.Custom.Enums
{
    // Thêm mới (yêu cầu tiến độ phần trăm cho Loadings): chọn hình chỉ báo có tiến độ của style mặc định.
    /// <summary>Hình chỉ báo tiến độ của style mặc định khi IsIndeterminate = false.</summary>
    public enum LoadingProgressShape
    {
        /// <summary>Vòng tròn: phần trăm ở giữa, số lượng/dung lượng ở dưới.</summary>
        Ring,

        /// <summary>Thanh ngang: chữ tiến độ ở dưới thanh.</summary>
        Bar
    }
}
