namespace Lyt.PhotoPostPro.Model.Messaging;

public sealed record class BookListChangedMessage;

public sealed record class BookPagesChangedMessage(int PageToShow);

public sealed record class BookPageEditedMessage(Page Page);

public sealed record class BookEditTextSlotMessage(Page Page, Slot Slot);

public sealed record class BookStylesEditedMessage();

public sealed record class BookPdfGeneratedMessage(string DocumentPath, string Message);

public sealed record class BookImagesImportedMessage(int ImageCount, string Message);
