namespace Lyt.PhotoPostPro.Workflow.Book.Edit;

public static class TextStyleUtilities
{
    public static SolidColorBrush FromTextStyle(SlotTextStyle textStyle)
        => new(Color.FromRgb(textStyle.Red, textStyle.Green, textStyle.Blue));

    public static TextAlignment FromTextStyleTextAlignment(SlotTextStyle textStyle)
        => textStyle.TextAlignment switch
        {
            BookTextAlignment.Center => TextAlignment.Center,
            BookTextAlignment.Right => TextAlignment.Right,
            _ => TextAlignment.Left,
        };

    public static (FontStyle, FontWeight) FromTextStyleFontStyle(SlotTextStyle textStyle)
    {
        var fontStyle = textStyle.FontStyle switch
        {
            BookFontStyle.BoldItalic or BookFontStyle.Italic => FontStyle.Italic,
            _ => FontStyle.Normal,
        };

        var fontWeight = textStyle.FontStyle switch
        {
            BookFontStyle.BoldItalic or BookFontStyle.Bold => FontWeight.Bold,
            _ => FontWeight.Normal,
        };

        return (fontStyle, fontWeight);
    }

    public static Stretch StretchFromImageSlot(ImageSlot slot)
        => slot.ImageStretch switch
        {
            BookImageStretch.Stretch => Stretch.Fill,
            _ => Stretch.Uniform,
        };
}
