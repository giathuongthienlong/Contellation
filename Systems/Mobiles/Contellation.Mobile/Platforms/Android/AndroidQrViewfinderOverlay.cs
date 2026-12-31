// Thêm mới: Lớp phủ khung ngắm quét QR (viewfinder) màu san hô kèm hướng dẫn tiếng Việt "Đưa mã QR vào khung".
#if ANDROID
using Android.Content;
using Android.Graphics;
using Android.Views;

namespace Contellation.Mobile.Platforms.Android
{
    /// <summary>
    /// Vẽ lớp nền mờ xung quanh khung quét vuông ở giữa màn hình, 4 góc nhấn san hô và dòng hướng dẫn tiếng Việt.
    /// </summary>
    public sealed class AndroidQrViewfinderOverlay : global::Android.Views.View
    {
        private readonly global::Android.Graphics.Paint _maskPaint;
        private readonly global::Android.Graphics.Paint _framePaint;
        private readonly global::Android.Graphics.Paint _cornerPaint;
        private readonly global::Android.Graphics.Paint _textPaint;

        public AndroidQrViewfinderOverlay(Context context) : base(context)
        {
            _maskPaint = new global::Android.Graphics.Paint
            {
                Color = global::Android.Graphics.Color.Argb(150, 0, 0, 0)
            };
            _maskPaint.SetStyle(global::Android.Graphics.Paint.Style.Fill);

            _framePaint = new global::Android.Graphics.Paint(PaintFlags.AntiAlias)
            {
                Color = global::Android.Graphics.Color.Argb(140, 255, 255, 255),
                StrokeWidth = 2f
            };
            _framePaint.SetStyle(global::Android.Graphics.Paint.Style.Stroke);

            // Màu san hô đồng bộ ThemePalette.AccentBrush (#FFFF6B6B).
            _cornerPaint = new global::Android.Graphics.Paint(PaintFlags.AntiAlias)
            {
                Color = global::Android.Graphics.Color.Rgb(255, 107, 107),
                StrokeWidth = 10f,
                StrokeCap = global::Android.Graphics.Paint.Cap.Round
            };
            _cornerPaint.SetStyle(global::Android.Graphics.Paint.Style.Stroke);

            float density = context.Resources?.DisplayMetrics?.Density ?? 2f;
            _textPaint = new global::Android.Graphics.Paint(PaintFlags.AntiAlias)
            {
                Color = global::Android.Graphics.Color.White,
                TextSize = 16f * density,
                TextAlign = global::Android.Graphics.Paint.Align.Center
            };
        }

        protected override void OnDraw(Canvas canvas)
        {
            base.OnDraw(canvas);
            float w = Width;
            float h = Height;
            float boxSize = Math.Min(w, h) * 0.68f;
            float left = (w - boxSize) / 2f;
            float top = (h - boxSize) / 2f - h * 0.04f;
            float right = left + boxSize;
            float bottom = top + boxSize;

            // Vẽ 4 dải tối che ngoài khung ngắm.
            canvas.DrawRect(0, 0, w, top, _maskPaint);
            canvas.DrawRect(0, top, left, bottom, _maskPaint);
            canvas.DrawRect(right, top, w, bottom, _maskPaint);
            canvas.DrawRect(0, bottom, w, h, _maskPaint);

            // Khung mảnh & 4 góc san hô nổi bật.
            canvas.DrawRect(left, top, right, bottom, _framePaint);

            float cornerLen = boxSize * 0.14f;
            // Góc trên trái.
            canvas.DrawLine(left, top, left + cornerLen, top, _cornerPaint);
            canvas.DrawLine(left, top, left, top + cornerLen, _cornerPaint);
            // Góc trên phải.
            canvas.DrawLine(right - cornerLen, top, right, top, _cornerPaint);
            canvas.DrawLine(right, top, right, top + cornerLen, _cornerPaint);
            // Góc dưới trái.
            canvas.DrawLine(left, bottom, left + cornerLen, bottom, _cornerPaint);
            canvas.DrawLine(left, bottom - cornerLen, left, bottom, _cornerPaint);
            // Góc dưới phải.
            canvas.DrawLine(right - cornerLen, bottom, right, bottom, _cornerPaint);
            canvas.DrawLine(right, bottom - cornerLen, right, bottom, _cornerPaint);

            float density = Context?.Resources?.DisplayMetrics?.Density ?? 2f;
            canvas.DrawText("Đưa mã QR vào khung", w / 2f, bottom + 36f * density, _textPaint);
        }
    }
}
#endif
