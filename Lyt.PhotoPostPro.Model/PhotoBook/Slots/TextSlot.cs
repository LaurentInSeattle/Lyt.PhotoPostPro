namespace Lyt.PhotoPostPro.Model.PhotoBook.Slots;

public sealed class TextSlot : Slot
{
    public string Text { get; set; } = string.Empty;

    public SlotTextStyle Style { get; set; } = SlotTextStyle.SmallBodyText;

    public void AdjustColor(Book book)
    {
        // Colorize the text to match the page background color, so that it is visible.
        bool textIsBlack = book.DefaultPageBackground == PageBackground.White;
        byte colorValue = textIsBlack ? (byte)0 : (byte)255;
        this.Style.Colorize(colorValue, colorValue, colorValue);
    }
}