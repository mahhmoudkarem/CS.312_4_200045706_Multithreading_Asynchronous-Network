namespace StudentManagementSystem.WinForms.Controls;

public class StatCard : CardPanel
{
    private readonly Label _value;

    public StatCard(string title, Color accent)
    {
        Size = new Size(190, 92);
        Margin = new Padding(0, 0, 14, 14);

        var caption = Ui.Lbl(title, false, 9.5F, Theme.Muted);
        caption.Location = new Point(16, 14);

        _value = Ui.Lbl("0", true, 24F, accent);
        _value.Location = new Point(14, 38);

        Controls.Add(caption);
        Controls.Add(_value);
    }

    public string Value
    {
        get => _value.Text;
        set => _value.Text = value;
    }
}
