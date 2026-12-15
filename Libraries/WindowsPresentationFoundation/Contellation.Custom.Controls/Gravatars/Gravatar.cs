using Contellation.Custom.Controls.Gravatars;
using Contellation.Custom.Helpers;
using Contellation.Custom.Interfaces.Control;
using System.Windows.Controls;

namespace Contellation.Custom.Controls
{

    public class Gravatar : ContentControl
    {
        // Thêm: thiếu DefaultStyleKey → control dùng style của ContentControl, template Gravatar.xaml không được áp dụng.
        static Gravatar()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(Gravatar), new FrameworkPropertyMetadata(typeof(Gravatar)));
        }

        public In_Gravatar Generator
        {
            get { return (In_Gravatar)GetValue(GeneratorProperty); }
            set { SetValue(GeneratorProperty, value); }
        }
        public static readonly DependencyProperty GeneratorProperty = DependencyProperty.Register(nameof(Generator), typeof(In_Gravatar),
            typeof(Gravatar), new PropertyMetadata(new GravatarGenerator()));

        public string Id
        {
            get { return (string)GetValue(IdProperty); }
            set { SetValue(IdProperty, value); }
        }
        public static readonly DependencyProperty IdProperty = DependencyProperty.Register(nameof(Id), typeof(string),
            typeof(Gravatar), new PropertyMetadata(default(string), OnIdChanged));
        private static void OnIdChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var ctl = (Gravatar)d;
            if (ctl.Source != null) return;
            ctl.Content = ctl.Generator.GetGravatar((string)e.NewValue);
        }

        public ImageSource Source
        {
            get { return (ImageSource)GetValue(SourceProperty); }
            set { SetValue(SourceProperty, value); }
        }
        public static readonly DependencyProperty SourceProperty = DependencyProperty.Register(nameof(Source), typeof(ImageSource),
            typeof(Gravatar), new PropertyMetadata(default(ImageSource), OnSourceChanged));

        private static void OnSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var ctl = (Gravatar)d;
            var v = (ImageSource)e.NewValue;

            // Sửa: khoá "SecondaryRegionBrush" (HandyControl) không có trong thư viện → Background bị gán null (mất nền).
            // Khi bỏ Source thì xoá giá trị cục bộ để Background trở về giá trị của style.
            if (v != null) ctl.SetCurrentValue(BackgroundProperty, new ImageBrush(v) { Stretch = Stretch.UniformToFill });
            else ctl.ClearValue(BackgroundProperty);
        }
    }
}
