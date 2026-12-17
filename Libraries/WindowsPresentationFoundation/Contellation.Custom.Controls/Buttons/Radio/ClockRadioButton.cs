namespace Contellation.Custom.Controls
{
    /// <summary>RadioButton dùng cho mặt đồng hồ: mang số giờ/phút <see cref="Num"/>.</summary>
    public class ClockRadioButton : RadioButton
    {
        /// <summary>Giá trị số (giờ hoặc phút) của nút.</summary>
        public int Num { get; set; }
    }
}
