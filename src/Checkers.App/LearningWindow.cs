using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace Checkers.App;

/// <summary>Интерактивный урок с наглядными схемами минимакса и альфа-бета-отсечения.</summary>
public sealed class LearningWindow : Window
{
    private readonly TextBlock _feedback = new() { TextWrapping = TextWrapping.Wrap, MinHeight = 70 };

    public LearningWindow()
    {
        Title = "Обучение — как компьютер выбирает ход";
        Width = 900;
        Height = 820;
        MinWidth = 680;
        MinHeight = 600;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        var root = new StackPanel { Margin = new Thickness(24), Spacing = 14 };
        root.Children.Add(Heading("УРОК 1. КАК КОМПЬЮТЕР ВЫБИРАЕТ ХОД", 24));
        root.Children.Add(Paragraph("Представь, что компьютер играет в шашки. Он мысленно пробует несколько ходов и спрашивает себя: «Что сможет сделать соперник после моего хода?»"));
        root.Children.Add(Paragraph("Компьютер рассматривает свои ходы, а затем возможные ответы соперника. Он выбирает вариант, который останется для него наилучшим даже после самого неприятного ответа соперника. Это называется минимакс."));
        root.Children.Add(Heading("КАК ВЫГЛЯДИТ ПОИСК ХОДА", 18));
        root.Children.Add(BuildSearchDiagram());
        root.Children.Add(Paragraph("Верхний блок — выбор компьютера. Нижние блоки — ответы соперника. Число внизу — оценка позиции. Соперник старается уменьшить оценку, а компьютер — увеличить."));
        root.Children.Add(new Separator());
        root.Children.Add(Heading("ПОПРОБУЙ САМ", 18));
        root.Children.Add(Paragraph("Ход А гарантирует результат 3, потому что соперник выберет меньшее из 3 и 5. Ход Б гарантирует результат 2, потому что соперник выберет меньшее из 2 и 9."));
        root.Children.Add(Heading("Какой ход должен выбрать компьютер?", 15));
        var answers = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
        var answerA = new Button { Content = "Выбрать ход А", Padding = new Thickness(14, 8) };
        var answerB = new Button { Content = "Выбрать ход Б", Padding = new Thickness(14, 8) };
        answerA.Click += (_, _) => ShowAnswer(true);
        answerB.Click += (_, _) => ShowAnswer(false);
        answers.Children.Add(answerA);
        answers.Children.Add(answerB);
        root.Children.Add(answers);
        root.Children.Add(_feedback);
        root.Children.Add(new Separator());
        root.Children.Add(Heading("КАК РАБОТАЕТ АЛЬФА-БЕТА-ОТСЕЧЕНИЕ", 18));
        root.Children.Add(BuildPruningDiagram());
        root.Children.Add(Paragraph("Компьютер уже нашёл ход А с оценкой 3. В ветке Б соперник нашёл ответ с оценкой 2. Этого достаточно: компьютер не выберет Б вместо А. Остальные ответы в этой ветке можно не проверять. Это и есть отсечение — мы не тратим время на варианты, которые уже не могут повлиять на решение."));
        root.Children.Add(Paragraph("Запомни простую мысль: минимакс выбирает лучший ход с учётом ответа соперника, а альфа-бета-отсечение помогает быстрее отбросить бесполезные варианты."));
        Content = new ScrollViewer
        {
            Content = root,
            VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto
        };
    }

    private static Control BuildSearchDiagram()
    {
        var root = new StackPanel { Spacing = 8 };
        root.Children.Add(DiagramNode("КОМПЬЮТЕР ВЫБИРАЕТ ХОД", "#244F78"));
        root.Children.Add(Arrow());
        var branches = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*"), ColumnSpacing = 18 };
        branches.Children.Add(Branch("ХОД А", "Соперник выбирает меньшее", "3", "5", "ИТОГ: 3", "#28634B"));
        var second = Branch("ХОД Б", "Соперник выбирает меньшее", "2", "9", "ИТОГ: 2", "#78502C");
        Grid.SetColumn(second, 1);
        branches.Children.Add(second);
        root.Children.Add(branches);
        root.Children.Add(new TextBlock
        {
            Text = "КОМПЬЮТЕР СРАВНИВАЕТ: 3 больше 2 — выбирает ход А",
            HorizontalAlignment = HorizontalAlignment.Center,
            FontWeight = FontWeight.Bold,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 4)
        });
        return DiagramFrame(root);
    }

    private static Control Branch(string title, string subtitle, string left, string right, string result, string color)
    {
        var panel = new StackPanel { Spacing = 6 };
        panel.Children.Add(DiagramNode(title, color));
        panel.Children.Add(new TextBlock { Text = subtitle, FontSize = 11, TextWrapping = TextWrapping.Wrap, HorizontalAlignment = HorizontalAlignment.Center });
        var leaves = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*"), ColumnSpacing = 8 };
        var a = DiagramNode(left, "#46546B");
        var b = DiagramNode(right, "#46546B");
        Grid.SetColumn(b, 1);
        leaves.Children.Add(a);
        leaves.Children.Add(b);
        panel.Children.Add(leaves);
        panel.Children.Add(DiagramNode(result, color));
        return panel;
    }

    private static Control BuildPruningDiagram()
    {
        var root = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*"), ColumnSpacing = 18 };
        var kept = new StackPanel { Spacing = 7 };
        kept.Children.Add(DiagramNode("ВЕТКА А", "#28634B"));
        kept.Children.Add(DiagramNode("Оценка 3", "#28634B"));
        kept.Children.Add(new TextBlock { Text = "Оставляем: это лучший найденный результат", TextWrapping = TextWrapping.Wrap, FontSize = 12 });
        var cut = new StackPanel { Spacing = 7 };
        cut.Children.Add(DiagramNode("ВЕТКА Б", "#78502C"));
        cut.Children.Add(DiagramNode("Оценка 2", "#78502C"));
        cut.Children.Add(DiagramNode("ОСТАЛЬНЫЕ ВАРИАНТЫ НЕ ПРОВЕРЯЕМ", "#7A3030"));
        cut.Children.Add(new TextBlock { Text = "Они уже не улучшат выбор компьютера", TextWrapping = TextWrapping.Wrap, FontSize = 12 });
        Grid.SetColumn(cut, 1);
        root.Children.Add(kept);
        root.Children.Add(cut);
        return DiagramFrame(root);
    }

    private static Border DiagramNode(string text, string color) => new()
    {
        Background = new SolidColorBrush(Color.Parse(color)),
        BorderBrush = new SolidColorBrush(Color.Parse("#9AAEC4")),
        BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(7),
        Padding = new Thickness(10, 8),
        Child = new TextBlock
        {
            Text = text,
            Foreground = Brushes.White,
            FontWeight = FontWeight.Bold,
            HorizontalAlignment = HorizontalAlignment.Center,
            TextAlignment = TextAlignment.Center,
            TextWrapping = TextWrapping.Wrap
        }
    };

    private static Border DiagramFrame(Control child) => new()
    {
        BorderBrush = new SolidColorBrush(Color.Parse("#64748B")),
        BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(10),
        Padding = new Thickness(12),
        Child = child
    };

    private static TextBlock Arrow() => new()
    {
        Text = "↓",
        FontSize = 25,
        HorizontalAlignment = HorizontalAlignment.Center
    };

    private static TextBlock Heading(string text, double size) => new()
    {
        Text = text,
        FontSize = size,
        FontWeight = FontWeight.Bold,
        TextWrapping = TextWrapping.Wrap
    };

    private static TextBlock Paragraph(string text) => new()
    {
        Text = text,
        TextWrapping = TextWrapping.Wrap,
        FontSize = 14
    };

    private void ShowAnswer(bool choseA)
    {
        _feedback.Text = choseA
            ? "Верно! Соперник выбирает худший для нас ответ. Ход А гарантирует 3, а ход Б — только 2. Компьютер выбирает ход А."
            : "Не совсем. Соперник не станет выбирать 9, если может оставить нам 2. Поэтому ход Б гарантирует 2, а ход А — 3. Лучше выбрать А.";
    }
}
