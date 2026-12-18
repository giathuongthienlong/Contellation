using System.Windows;

[assembly: ThemeInfo(
    ResourceDictionaryLocation.None,            //where theme specific resource dictionaries are located
                                                //(used if a resource is not found in the page,
                                                // or application resource dictionaries)
    ResourceDictionaryLocation.SourceAssembly   //where the generic resource dictionary is located
                                                //(used if a resource is not found in the page,
                                                // app, or any theme specific resource dictionaries)
)]

// Thêm (quy ước thư viện): xmlns URI cho control, để ứng dụng viết xmlns:ui="http://schemas.contellation.com/wpf"
// thay cho chuỗi clr-namespace dài; cách cũ (clr-namespace) vẫn dùng được nên không ảnh hưởng mã đang có.
// Chỉ ánh xạ Contellation.Custom.Controls: các namespace Interactivity (Interactivities / Events.Interactivity / Extensions.Interactivity)
// có lớp trùng tên (Behavior, TriggerBase, TriggerAction, ...) nên gộp vào một URI sẽ gây mơ hồ — giữ clr-namespace.
// Lưu ý: XAML bên trong chính assembly này vẫn phải dùng clr-namespace (giới hạn của WPF với XmlnsDefinition cùng assembly).
[assembly: XmlnsDefinition("http://schemas.contellation.com/wpf", "Contellation.Custom.Controls")]
[assembly: XmlnsPrefix("http://schemas.contellation.com/wpf", "ui")]
