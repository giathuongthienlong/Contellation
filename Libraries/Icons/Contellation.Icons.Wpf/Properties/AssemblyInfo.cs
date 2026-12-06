using System.Windows.Markup;

// Dùng trong XAML:  xmlns:icons="http://schemas.contellation.com/icons"
[assembly: XmlnsDefinition("http://schemas.contellation.com/icons", "Contellation.Icons")]
[assembly: XmlnsDefinition("http://schemas.contellation.com/icons", "Contellation.Icons", AssemblyName = "Contellation.Icons.Core")]
[assembly: XmlnsPrefix("http://schemas.contellation.com/icons", "icons")]
