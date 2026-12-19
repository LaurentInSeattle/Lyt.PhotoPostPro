namespace Lyt.PhotoPostPro.Model.PhotoBook.Layouts;

public sealed class LandscapeDualImageLayout : Layout
{
    public static void Create(Book book, Page page)
    {
        var layout = new LandscapeDualImageLayout();
        layout.Build(book, page);
        var slot0 = (ImageSlot)page.Slots[0];
        slot0.BookImageId = Guid.Empty;
        var slot1 = (ImageSlot)page.Slots[1];
        slot1.BookImageId = Guid.Empty;
    }

    public LandscapeDualImageLayout() : base(PageLayout.DualImage)
    {
        base.ImageSlots.Add(new SlotPosition(0.08f, 0.08f, 0.52f, 0.4f));
        base.ImageSlots.Add(new SlotPosition(0.4f, 0.42f, 0.52f, 0.4f));
    }
}

public sealed class LandscapeDualImageLayoutWithLegends : Layout
{
    public static void Create(Book book, Page page, string textLeft, string textRight)
    {
        var layout = new LandscapeDualImageLayoutWithLegends();
        layout.Build(book, page);
        var slot0 = (ImageSlot)page.Slots[0];
        slot0.BookImageId = Guid.Empty;
        var slot1 = (ImageSlot)page.Slots[1];
        slot1.BookImageId = Guid.Empty;

        SlotTextStyle styleToUse = SlotTextStyle.LargeBodyText;
        foreach (var customStyle in book.TextStyles)
        {
            if (customStyle.FriendlyName == styleToUse.FriendlyName)
            {
                styleToUse = customStyle;
                break;
            }
        }

        var slot2 = (TextSlot)page.Slots[2];
        slot2.Text = textLeft;
        slot2.Style = styleToUse;
        var slot3 = (TextSlot)page.Slots[3];
        slot3.Text = textRight;
        slot3.Style = styleToUse;
    }

    public LandscapeDualImageLayoutWithLegends() : base(PageLayout.DualImageWithLegends)
    {
        base.ImageSlots.Add(new SlotPosition(0.1f, 0.08f, 0.35f, 0.7f));
        base.ImageSlots.Add(new SlotPosition(0.55f, 0.08f, 0.35f, 0.7f));
        base.TextSlots.Add(new SlotPosition(0.1f, 0.8f, 0.35f, 0.1f));
        base.TextSlots.Add(new SlotPosition(0.55f, 0.8f, 0.35f, 0.1f));
    }
}

public sealed class PortraitDualImageLayout : Layout
{
    public static void Create(Book book, Page page, string textLeft, string textRight)
    {
        var layout = new PortraitDualImageLayout();
        layout.Build(book, page);
        var slot0 = (ImageSlot)page.Slots[0];
        slot0.BookImageId = Guid.Empty;
        var slot1 = (ImageSlot)page.Slots[1];
        slot1.BookImageId = Guid.Empty;
    }

    public PortraitDualImageLayout() : base(PageLayout.DualImage)
    {
        base.ImageSlots.Add(new SlotPosition(0.1f, 0.07f, 0.8f, 0.44f));
        base.ImageSlots.Add(new SlotPosition(0.1f, 0.56f, 0.8f, 0.44f));
    }
}

public sealed class PortraitDualImageLayoutWithLegends : Layout
{
    public static void Create(Book book, Page page, string textLeft, string textRight)
    {
        var layout = new PortraitDualImageLayoutWithLegends();
        layout.Build(book, page);
        var slot0 = (ImageSlot)page.Slots[0];
        slot0.BookImageId = Guid.Empty;
        var slot1 = (ImageSlot)page.Slots[1];
        slot1.BookImageId = Guid.Empty;

        SlotTextStyle styleToUse = SlotTextStyle.LargeBodyText;
        foreach (var customStyle in book.TextStyles)
        {
            if (customStyle.FriendlyName == styleToUse.FriendlyName)
            {
                styleToUse = customStyle;
                break;
            }
        }

        var slot2 = (TextSlot)page.Slots[2];
        slot2.Text = textLeft;
        slot2.Style = styleToUse;
        var slot3 = (TextSlot)page.Slots[3];
        slot3.Text = textRight;
        slot3.Style = styleToUse;
    }

    public PortraitDualImageLayoutWithLegends() : base(PageLayout.DualImageWithLegends)
    {
        base.ImageSlots.Add(new SlotPosition(0.1f, 0.07f, 0.8f, 0.34f));
        base.ImageSlots.Add(new SlotPosition(0.1f, 0.56f, 0.8f, 0.34f));
        base.TextSlots.Add(new SlotPosition(0.1f, 0.45f, 0.8f, 0.08f));
        base.TextSlots.Add(new SlotPosition(0.1f, 0.92f, 0.8f, 0.08f));
    }
}
