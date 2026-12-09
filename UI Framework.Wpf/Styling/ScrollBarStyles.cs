using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Markup;
using System.Windows.Media;
using UI_Framework;

namespace UI_Framework.Wpf;

/// <summary>Scoped vertical and horizontal ScrollBar styling using slim rounded thumbs.</summary>
internal static class ScrollBarStyles
{
    private const string ThumbNormalKey = "ScrollBarThumbNormalBrush";
    private const string ThumbHoverKey = "ScrollBarThumbHoverBrush";
    private const string ThumbDragKey = "ScrollBarThumbDragBrush";
    private const double TrackThickness = 10.0;

    internal static Style Create(ThemePalette palette)
    {
        var style = new Style(typeof(ScrollBar));
        style.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        style.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(0)));
        style.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style.Setters.Add(new Setter(FrameworkElement.WidthProperty, TrackThickness));
        style.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, TrackThickness));
        style.Setters.Add(new Setter(FrameworkElement.HeightProperty, double.NaN));
        style.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, 0.0));
        style.Setters.Add(new Setter(Control.TemplateProperty, CreateTemplate(horizontal: false, palette)));

        var horizontal = new Trigger { Property = ScrollBar.OrientationProperty, Value = Orientation.Horizontal };
        horizontal.Setters.Add(new Setter(FrameworkElement.WidthProperty, double.NaN));
        horizontal.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, 0.0));
        horizontal.Setters.Add(new Setter(FrameworkElement.HeightProperty, TrackThickness));
        horizontal.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, TrackThickness));
        horizontal.Setters.Add(new Setter(Control.TemplateProperty, CreateTemplate(horizontal: true, palette)));
        style.Triggers.Add(horizontal);
        return style;
    }

    private static ControlTemplate CreateTemplate(bool horizontal, ThemePalette palette)
    {
        var directionReversed = horizontal ? "False" : "True";
        var decreaseCommand = horizontal ? "ScrollBar.PageLeftCommand" : "ScrollBar.PageUpCommand";
        var increaseCommand = horizontal ? "ScrollBar.PageRightCommand" : "ScrollBar.PageDownCommand";
        var xaml = $$"""
            <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                             TargetType="{x:Type ScrollBar}">
                <Border Background="{TemplateBinding Background}">
                    <Track x:Name="PART_Track" IsDirectionReversed="{{directionReversed}}">
                        <Track.DecreaseRepeatButton>
                            <RepeatButton Command="{x:Static {{decreaseCommand}}}" Focusable="False">
                                <RepeatButton.Template>
                                    <ControlTemplate TargetType="{x:Type RepeatButton}">
                                        <Border Background="Transparent" />
                                    </ControlTemplate>
                                </RepeatButton.Template>
                            </RepeatButton>
                        </Track.DecreaseRepeatButton>
                        <Track.Thumb>
                            <Thumb>
                                <Thumb.Template>
                                    <ControlTemplate TargetType="{x:Type Thumb}">
                                        <Border x:Name="ThumbChrome"
                                                Margin="2"
                                                CornerRadius="4"
                                                Background="{DynamicResource {{ThumbNormalKey}}}" />
                                        <ControlTemplate.Triggers>
                                            <Trigger Property="IsMouseOver" Value="True">
                                                <Setter TargetName="ThumbChrome" Property="Background" Value="{DynamicResource {{ThumbHoverKey}}}" />
                                            </Trigger>
                                            <Trigger Property="IsDragging" Value="True">
                                                <Setter TargetName="ThumbChrome" Property="Background" Value="{DynamicResource {{ThumbDragKey}}}" />
                                            </Trigger>
                                        </ControlTemplate.Triggers>
                                    </ControlTemplate>
                                </Thumb.Template>
                            </Thumb>
                        </Track.Thumb>
                        <Track.IncreaseRepeatButton>
                            <RepeatButton Command="{x:Static {{increaseCommand}}}" Focusable="False">
                                <RepeatButton.Template>
                                    <ControlTemplate TargetType="{x:Type RepeatButton}">
                                        <Border Background="Transparent" />
                                    </ControlTemplate>
                                </RepeatButton.Template>
                            </RepeatButton>
                        </Track.IncreaseRepeatButton>
                    </Track>
                </Border>
            </ControlTemplate>
            """;
        var template = (ControlTemplate)XamlReader.Parse(xaml);
        template.Resources[ThumbNormalKey] = palette[nameof(ThemeTokens.Border)];
        template.Resources[ThumbHoverKey] = palette[nameof(ThemeTokens.Muted)];
        template.Resources[ThumbDragKey] = palette[nameof(ThemeTokens.Accent)];
        return template;
    }
}
