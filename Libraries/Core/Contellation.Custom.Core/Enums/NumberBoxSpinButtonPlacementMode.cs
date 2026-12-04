namespace Contellation.Custom.Enums.Control
{
    /// <summary>
    /// Cách hiển thị nút tăng/giảm (spin) của NumberBox.
    /// </summary>
    public enum NumberBoxSpinButtonPlacementMode
    {
        /// <summary>
        /// Không hiển thị nút spin.
        /// </summary>
        Hidden,

        /// <summary>
        /// Nút spin thu gọn theo chiều dọc, mở rộng khi NumberBox có focus.
        /// </summary>
        Compact,

        /// <summary>
        /// Nút spin hiển thị mở rộng theo chiều ngang.
        /// </summary>
        Inline
    }
}
