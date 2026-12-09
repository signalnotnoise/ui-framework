using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UI_Framework;
using UI_Framework.Wpf;
using static UI_Framework.UI;

namespace UI_Framework.Checks;

[TestClass]
public sealed class FrameBorderAndBoxTests
{
    [TestMethod]
    public void FrameBorderUpdatesRetainedControlClearsAndRejectsInvalidValues() => StaTestRunner.Run(() =>
    {
        var text = new State<string>("hello");
        string? color = "#336699";
        double thickness = 2;
        using var host = new ViewHost(() => TextField(text).Border(color, thickness));
        TestVisualTree.Layout(host);
        var frame = (Border)host.Content;
        var input = (TextBox)frame.Child;
        Assert.AreEqual(Color.FromRgb(0x33, 0x66, 0x99), ((SolidColorBrush)frame.BorderBrush!).Color);
        Assert.AreEqual(new Thickness(2), frame.BorderThickness);

        color = "#CC4422";
        thickness = 3;
        host.Refresh();
        TestVisualTree.Layout(host);
        Assert.AreSame(input, frame.Child);
        Assert.AreEqual(Color.FromRgb(0xCC, 0x44, 0x22), ((SolidColorBrush)frame.BorderBrush!).Color);
        Assert.AreEqual(new Thickness(3), frame.BorderThickness);

        color = null;
        host.Refresh();
        Assert.IsNull(frame.BorderBrush);
        Assert.AreEqual(default, frame.BorderThickness);

        color = "#112233";
        thickness = 0;
        host.Refresh();
        Assert.IsNull(frame.BorderBrush);
        Assert.AreEqual(default, frame.BorderThickness);

        color = "#112233";
        thickness = 1;
        host.Refresh();
        var validContent = host.Content;

        Assert.ThrowsException<ArgumentException>(() => Text("bad").Border(" "));
        Assert.ThrowsException<ArgumentOutOfRangeException>(() => Text("bad").Border("#112233", -1));
        Assert.ThrowsException<ArgumentOutOfRangeException>(() => Text("bad").Border("#112233", double.NaN));

        color = "not-a-color";
        Assert.ThrowsException<FormatException>(host.Refresh);
        Assert.AreSame(validContent, host.Content);
        Assert.AreEqual(Color.FromRgb(0x11, 0x22, 0x33), ((SolidColorBrush)frame.BorderBrush!).Color);
    });

    [TestMethod]
    public void BoxSupportsSwatchesCirclesDividersAndSpacersWithoutFocus() => StaTestRunner.Run(() =>
    {
        var swatchColor = "#FF0000";
        using var host = new ViewHost(() => VStack(
            HStack(
                Box().Width(28).Height(28).CornerRadius(6).Border("#0000FF", 2).Background(swatchColor),
                Box().Width(12).Height(12).CornerRadius(6).Background("#00AA44")
            ).Spacing(8),
            Box().Height(1).Background("#CBD5E1"),
            FlexRow(
                Text("Left").Flex(0),
                Box().Flex(1),
                Text("Right").Flex(0)
            )
        ).Width(200));

        host.Measure(new Size(200, 100));
        host.Arrange(new Rect(0, 0, 200, 100));
        host.UpdateLayout();

        var boxes = TestVisualTree.Find<BoxElement>(host).ToArray();
        Assert.AreEqual(4, boxes.Length);
        foreach (var box in boxes)
        {
            Assert.IsFalse(box.Focusable);
            Assert.IsFalse(box.IsHitTestVisible);
            Assert.IsFalse((bool)box.GetValue(KeyboardNavigation.IsTabStopProperty));
        }

        var swatchFrame = (Border)boxes[0].Parent;
        var circleFrame = (Border)boxes[1].Parent;
        var dividerFrame = (Border)boxes[2].Parent;
        var spacerFrame = (Border)boxes[3].Parent;

        Assert.AreEqual(28d, swatchFrame.ActualWidth, 0.1);
        Assert.AreEqual(28d, swatchFrame.ActualHeight, 0.1);
        Assert.AreEqual(new CornerRadius(6), swatchFrame.CornerRadius);
        Assert.AreEqual(12d, circleFrame.ActualWidth, 0.1);
        Assert.AreEqual(12d, circleFrame.ActualHeight, 0.1);
        Assert.AreEqual(new CornerRadius(6), circleFrame.CornerRadius);
        Assert.AreEqual(200d, dividerFrame.ActualWidth, 0.1);
        Assert.AreEqual(1d, dividerFrame.ActualHeight, 0.1);
        Assert.IsTrue(spacerFrame.ActualWidth > 100);

        swatchColor = "#00FF00";
        host.Refresh();
        host.UpdateLayout();
        Assert.AreSame(boxes[0], TestVisualTree.Find<BoxElement>(host).First());
        Assert.AreEqual(Color.FromRgb(0, 255, 0), ((SolidColorBrush)swatchFrame.Background).Color);

        using var circleHost = new ViewHost(() => Box().Width(16).Height(16).CornerRadius(8).Border("#0000FF", 2).Background("#FF0000"));
        circleHost.Measure(new Size(16, 16));
        circleHost.Arrange(new Rect(0, 0, 16, 16));
        circleHost.UpdateLayout();
        var bitmap = new RenderTargetBitmap(16, 16, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(circleHost);
        var pixels = new byte[16 * 16 * 4];
        bitmap.CopyPixels(pixels, 16 * 4, 0);
        var center = (8 * 16 + 8) * 4;
        Assert.IsTrue(pixels[center + 2] > 240 && pixels[center + 1] < 15 && pixels[center + 3] == 255, "Center pixel should be red fill.");
        Assert.AreEqual((byte)0, pixels[3], "Top-left corner outside circle radius should stay transparent.");
    });
}
