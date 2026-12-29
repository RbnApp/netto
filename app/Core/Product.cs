using System.Reflection;
using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("Netto.Tests")]

namespace Netto.Core
{
    /// <summary>Name, subtitle and version, baked in from Directory.Build.props.</summary>
    public static class Product
    {
        private static readonly Assembly Self = typeof(Product).Assembly;
        public static readonly string Name = Self.GetCustomAttribute<AssemblyProductAttribute>().Product;
        public static readonly string Subtitle = Self.GetCustomAttribute<AssemblyDescriptionAttribute>().Description;
        public static readonly string Version = Self.GetCustomAttribute<AssemblyInformationalVersionAttribute>().InformationalVersion;
    }
}
