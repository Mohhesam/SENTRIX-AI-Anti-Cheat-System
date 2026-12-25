using System.Windows.Media;

namespace SENTRXAI_Dashboard
{
    public static class StatusColors
    {
        private static readonly Brush Clean = Create("#00FF8A");
        private static readonly Brush Warning = Create("#FFB000");
        private static readonly Brush Suspicious = Create("#FF4D57");
        private static readonly Brush Unknown = Create("#7D8490");

        public static Brush For(string status)
        {
            switch (status)
            {
                case "clean": return Clean;
                case "warning": return Warning;
                case "suspicious": return Suspicious;
                default: return Unknown;
            }
        }

        internal static Brush Create(string color)
        {
            var brush = (Brush)new BrushConverter().ConvertFromString(color);
            brush.Freeze();
            return brush;
        }
    }
}
