namespace Contellation.Custom.Enums.Control.DataGrid
{
    /// <summary>Chế độ phân trang của <c>ui:DataGrid</c>.</summary>
    public enum DataGridPagingMode
    {
        /// <summary>Không phân trang (mặc định).</summary>
        None,

        /// <summary>
        /// Phân trang phía client: ItemsSource chứa toàn bộ dữ liệu, DataGrid tự cắt trang
        /// (sau khi đã lọc và sắp xếp).
        /// </summary>
        Client,

        /// <summary>
        /// Phân trang phía server: ItemsSource chỉ chứa dữ liệu của trang hiện tại. Ứng dụng đặt <c>TotalItems</c>
        /// và nạp lại dữ liệu khi nhận sự kiện <c>PageChanged</c> / lệnh <c>PageChangedCommand</c>.
        /// </summary>
        Server,
    }
}
