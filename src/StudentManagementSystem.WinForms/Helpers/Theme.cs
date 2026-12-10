namespace StudentManagementSystem.WinForms.Helpers;

public static class Theme
{
    public static readonly Color Primary = ColorTranslator.FromHtml("#2563EB");
    public static readonly Color PrimaryDark = ColorTranslator.FromHtml("#1D4ED8");
    public static readonly Color Secondary = ColorTranslator.FromHtml("#1E293B");
    public static readonly Color SecondaryLight = ColorTranslator.FromHtml("#334155");
    public static readonly Color Background = ColorTranslator.FromHtml("#F8FAFC");
    public static readonly Color Surface = Color.White;
    public static readonly Color TextColor = ColorTranslator.FromHtml("#0F172A");
    public static readonly Color Muted = ColorTranslator.FromHtml("#64748B");
    public static readonly Color Border = ColorTranslator.FromHtml("#E2E8F0");
    public static readonly Color Success = ColorTranslator.FromHtml("#16A34A");
    public static readonly Color Warning = ColorTranslator.FromHtml("#F59E0B");
    public static readonly Color Error = ColorTranslator.FromHtml("#DC2626");
    public static readonly Color ErrorLight = ColorTranslator.FromHtml("#FEE2E2");
    public static readonly Color Selection = ColorTranslator.FromHtml("#DBEAFE");

    public static readonly Font Regular = new("Segoe UI", 10F);
    public static readonly Font Bold = new("Segoe UI", 10F, FontStyle.Bold);
    public static readonly Font Title = new("Segoe UI", 20F, FontStyle.Bold);
    public static readonly Font Heading = new("Segoe UI", 13F, FontStyle.Bold);
}
