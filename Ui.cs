using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Markup;

namespace StarlitPad;

internal static class Ui
{
    public const string Ink = "#EFF2F5", Muted = "#9FA9B4", Blue = "#CBF760", Line = "#353B43",
        Paper = "#101215", White = "#23272D", Navy = "#191C21";
    public static SolidColorBrush Paint(string hex) => new((Color)ColorConverter.ConvertFromString(hex));
    public static readonly FontFamily Mono = new("Cascadia Mono, Consolas");
    public static readonly FontFamily Body = new("Segoe UI Variable Text, Segoe UI");
    public static TextBlock Text(string s, double size = 14, string color = Ink, bool strong = false, bool mono = false)
        => new() { Text = s, FontSize = size, FontFamily = mono ? Mono : Body, Foreground = Paint(color),
            FontWeight = strong ? FontWeights.SemiBold : FontWeights.Normal, VerticalAlignment = VerticalAlignment.Center,
            TextWrapping = TextWrapping.Wrap };
    public static StackPanel Stack(params UIElement[] parts)
    {
        var p = new StackPanel();
        foreach (var part in parts) p.Children.Add(part);
        return p;
    }
    public static StackPanel Row(params UIElement[] parts)
    {
        var p = Stack(parts);
        p.Orientation = Orientation.Horizontal;
        p.VerticalAlignment = VerticalAlignment.Center;
        return p;
    }
    public static Border Space(double n=12) => new(){ Height=n, Width=n };
    public static Border Box(UIElement? child, string color, double radius=0, double pad=0) => new() {
        Child=child, Background=Paint(color), CornerRadius=new(radius), Padding=new(pad) };
    public static Border Rule() => new(){ Height=1, Background=Paint(Line), Margin=new(0,12,0,12) };
    public static DockPanel ArrangeParts(UIElement fixedPart, Dock side, UIElement body)
    {
        var p = new DockPanel();
        DockPanel.SetDock(fixedPart, side);
        p.Children.Add(fixedPart);
        p.Children.Add(body);
        return p;
    }

    private static readonly ControlTemplate Flat = (ControlTemplate)XamlReader.Parse("""
        <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
            xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="Button">
          <Border x:Name="Frame" Background="{TemplateBinding Background}" BorderBrush="{TemplateBinding BorderBrush}"
              BorderThickness="{TemplateBinding BorderThickness}" Padding="{TemplateBinding Padding}" CornerRadius="7">
            <ContentPresenter HorizontalAlignment="{TemplateBinding HorizontalContentAlignment}" VerticalAlignment="Center"/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="Frame" Property="Opacity" Value="0.91"/></Trigger>
            <Trigger Property="IsPressed" Value="True">
              <Setter TargetName="Frame" Property="Opacity" Value="0.77"/>
              <Setter TargetName="Frame" Property="RenderTransform">
                <Setter.Value><TranslateTransform Y="1.5"/></Setter.Value>
              </Setter>
            </Trigger>
            <Trigger Property="IsKeyboardFocused" Value="True"><Setter TargetName="Frame" Property="BorderBrush" Value="#C7F957"/></Trigger>
            <Trigger Property="IsEnabled" Value="False"><Setter TargetName="Frame" Property="Opacity" Value="0.42"/></Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
        """);
    public static Button ActionButton(object content, Action? clicked, string bg=White, string fg=Ink, string? outline=Line)
    {
        var button = new Button { Content=content, Template=Flat, Cursor=System.Windows.Input.Cursors.Hand,
            Background=Paint(bg), Foreground=Paint(fg), BorderThickness=new(1), BorderBrush=Paint(outline??bg),
            HorizontalContentAlignment=HorizontalAlignment.Center, Padding=new(13,10,13,10), FontFamily=Body, FontWeight=FontWeights.SemiBold, FontSize=13.5 };
        if(clicked!=null) button.Click += (_,_)=>clicked();
        return button;
    }
    public static Button Primary(string label, Action action) {
        var b=ActionButton(label,action,Blue,Paper,null);
        b.Background=new LinearGradientBrush(Paint("#DCFF84").Color,Paint("#BAEC52").Color,90);
        b.BorderBrush=Paint("#D5FB7D");
        b.MinHeight=40;
        return b;
    }
    private static readonly ControlTemplate ItemTemplate = (ControlTemplate)XamlReader.Parse("""
        <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
           xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="ComboBoxItem">
          <Border x:Name="Surface" CornerRadius="5" Background="Transparent" Padding="{TemplateBinding Padding}">
             <ContentPresenter/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property="IsSelected" Value="True"><Setter TargetName="Surface" Property="Background" Value="#3F4E2F"/></Trigger>
            <Trigger Property="IsHighlighted" Value="True"><Setter TargetName="Surface" Property="Background" Value="#343D43"/></Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
        """);
    internal static void Theme(FrameworkElement root)
    {
        var check=new Style(typeof(CheckBox));
        check.Setters.Add(new Setter(Control.TemplateProperty,(ControlTemplate)XamlReader.Parse("""
            <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="CheckBox">
              <Border x:Name="box" Background="#23272D" CornerRadius="6" BorderBrush="#393F47" BorderThickness="1" Height="35" Padding="4,0">
                <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center"/>
              </Border>
              <ControlTemplate.Triggers>
                <Trigger Property="IsChecked" Value="True">
                  <Setter TargetName="box" Property="Background" Value="#323F24"/>
                  <Setter TargetName="box" Property="BorderBrush" Value="#9CC747"/>
                  <Setter TargetName="box" Property="TextElement.Foreground" Value="#CBF760"/>
                </Trigger>
                <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="box" Property="BorderBrush" Value="#98AA80"/></Trigger>
                <Trigger Property="IsKeyboardFocused" Value="True"><Setter TargetName="box" Property="BorderBrush" Value="#CBF760"/></Trigger>
              </ControlTemplate.Triggers>
            </ControlTemplate>
            """)));
        root.Resources.Add(typeof(CheckBox),check);
        var field=new Style(typeof(TextBox));
        field.Setters.Add(new Setter(Control.ForegroundProperty,Paint(Ink)));
        field.Setters.Add(new Setter(Control.BackgroundProperty,Paint(White)));
        field.Setters.Add(new Setter(Control.BorderBrushProperty,Paint(Line)));
        field.Setters.Add(new Setter(TextBoxBase.CaretBrushProperty,Paint(Blue)));
        field.Setters.Add(new Setter(Control.TemplateProperty,(ControlTemplate)XamlReader.Parse("""
            <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
              xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="TextBox">
              <Border CornerRadius="7" Background="{TemplateBinding Background}" BorderBrush="{TemplateBinding BorderBrush}" BorderThickness="1">
                <ScrollViewer x:Name="PART_ContentHost"/>
              </Border>
              <ControlTemplate.Triggers>
                <Trigger Property="IsKeyboardFocused" Value="True"><Setter Property="BorderBrush" Value="#CBF760"/></Trigger>
              </ControlTemplate.Triggers>
            </ControlTemplate>
            """)));
        root.Resources.Add(typeof(TextBox),field);
        var scroll=new Style(typeof(ScrollBar));
        scroll.Setters.Add(new Setter(FrameworkElement.WidthProperty,9.0));
        scroll.Setters.Add(new Setter(Control.TemplateProperty,(ControlTemplate)XamlReader.Parse("""
            <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
              xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="ScrollBar">
              <Track x:Name="PART_Track" IsDirectionReversed="True" Orientation="Vertical">
                <Track.DecreaseRepeatButton><RepeatButton Command="ScrollBar.PageUpCommand" Opacity="0" /></Track.DecreaseRepeatButton>
                <Track.Thumb>
                  <Thumb><Thumb.Template><ControlTemplate TargetType="Thumb">
                    <Border Margin="6,0" CornerRadius="3" Background="#515A66"/>
                  </ControlTemplate></Thumb.Template></Thumb>
                </Track.Thumb>
                <Track.IncreaseRepeatButton><RepeatButton Command="ScrollBar.PageDownCommand" Opacity="0" /></Track.IncreaseRepeatButton>
              </Track>
            </ControlTemplate>
            """)));
        root.Resources.Add(typeof(ScrollBar),scroll);
    }
    private static readonly ControlTemplate SelectTemplate = (ControlTemplate)XamlReader.Parse("""
        <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
           xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="ComboBox">
          <Grid>
            <Border x:Name="Surface" CornerRadius="6" Background="#22262C" BorderBrush="#3A4049" BorderThickness="1">
              <DockPanel Margin="11,6">
                <Path DockPanel.Dock="Right" Stroke="#A5AEB8" StrokeThickness="1.5"
                  VerticalAlignment="Center" Data="M 0,0 L 5,5 L 10,0" Margin="8,0,1,0" />
                <ContentPresenter Content="{TemplateBinding SelectionBoxItem}" VerticalAlignment="Center"/>
              </DockPanel>
            </Border>
            <ToggleButton Focusable="False" ClickMode="Press"
              IsChecked="{Binding IsDropDownOpen,RelativeSource={RelativeSource TemplatedParent},Mode=TwoWay}">
              <ToggleButton.Template>
                <ControlTemplate TargetType="ToggleButton"><Border Background="Transparent"/></ControlTemplate>
              </ToggleButton.Template>
            </ToggleButton>
            <Popup x:Name="PART_Popup" Placement="Bottom" IsOpen="{TemplateBinding IsDropDownOpen}"
               AllowsTransparency="True" Focusable="False">
              <Border Width="{Binding ActualWidth,ElementName=Surface}" Margin="0,2" Padding="3"
                 MaxHeight="{TemplateBinding MaxDropDownHeight}" BorderBrush="#3A4049" BorderThickness="1"
                 Background="#22262C" CornerRadius="5">
                <ScrollViewer VerticalScrollBarVisibility="Auto" CanContentScroll="True">
                  <ItemsPresenter KeyboardNavigation.DirectionalNavigation="Contained"/>
                </ScrollViewer>
              </Border>
            </Popup>
          </Grid>
          <ControlTemplate.Triggers>
            <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="Surface" Property="BorderBrush" Value="#C7F957"/></Trigger>
            <Trigger Property="IsKeyboardFocusWithin" Value="True"><Setter TargetName="Surface" Property="BorderBrush" Value="#CBF760"/></Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
        """);
    public static ComboBox Pick(IEnumerable<string> labels, int selected, Action<int>? change=null)
    {
        var style = new Style(typeof(ComboBoxItem));
        style.Setters.Add(new Setter(Control.PaddingProperty,new Thickness(9,6,9,6)));
        style.Setters.Add(new Setter(Control.ForegroundProperty,Paint(Ink)));
        style.Setters.Add(new Setter(Control.TemplateProperty,ItemTemplate));
        var picker = new ComboBox { ItemsSource=labels.ToArray(), SelectedIndex=selected, FontFamily=Body,
            Template=SelectTemplate, ItemContainerStyle=style, Foreground=Paint(Ink),
            FontSize=14, Padding=new(9,7,9,7), MinHeight=40, MaxDropDownHeight=310, Background=Paint(White) };
        picker.SelectionChanged+=(_,_)=>{ if (picker.SelectedIndex>=0) change?.Invoke(picker.SelectedIndex); };
        return picker;
    }
    public static UniformGrid EqualRow(params UIElement[] items)
    {
        var row = new UniformGrid{ Rows=1 };
        foreach(var item in items) { if(item is FrameworkElement e) e.Margin=new(2); row.Children.Add(item); }
        return row;
    }
    public static TextBlock Title(string title) => Text(title,22,Ink,true);
    public static TextBlock Caption(string text) => Text(text,13,Muted,true);
    public static TextBlock Hint(string text) => Text(text,13.5,Muted);
    public static Border Notice(string text) => Box(Text(text,14,"#F5C981",true),"#332B21",7,13);
}
