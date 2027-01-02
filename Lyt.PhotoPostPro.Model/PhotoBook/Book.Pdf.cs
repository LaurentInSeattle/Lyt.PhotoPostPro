namespace Lyt.PhotoPostPro.Model.PhotoBook;

using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

using System.Security.Cryptography;

public sealed partial class Book : IEditable
{
    private static readonly string[] MonthStringKeys =
    [
        "Library.Month.January",
        "Library.Month.February",
        "Library.Month.March",
        "Library.Month.April",
        "Library.Month.May",
        "Library.Month.June",
        "Library.Month.July",
        "Library.Month.August",
        "Library.Month.September",
        "Library.Month.October",
        "Library.Month.November",
        "Library.Month.December",
    ];

    private static readonly string[] DayStringKeys =
    [
        "Library.Day.Sunday",
        "Library.Day.Monday",
        "Library.Day.Tuesday",
        "Library.Day.Wednesday",
        "Library.Day.Thursday",
        "Library.Day.Friday",
        "Library.Day.Saturday",
    ];

    private string[] MonthStrings = new string[12];
    private string[] DayStrings = new string[7];

    private void LocalizeMonthStrings()
    {
        for (int i = 0; i < 12; ++i)
        {
            string key = MonthStringKeys[i];
            string localizedMonthString = this.Localizer.Lookup(key);
            this.MonthStrings[i] = localizedMonthString.Capitalize();
        }
    }

    private string LocalizedMonthString(int month) => this.MonthStrings[month - 1];

    private void LocalizeDayStrings()
    {
        int start = this.FirstWeekDayIsMonday ? 1 : 0;
        for (int i = start; i < 7; ++i)
        {
            string key = DayStringKeys[i];
            string localizedDayString = this.Localizer.Lookup(key);
            this.DayStrings[i - start] = localizedDayString.Capitalize();
        }

        if (this.FirstWeekDayIsMonday)
        {
            string localizedDayString = this.Localizer.Lookup(DayStringKeys[0]);
            this.DayStrings[6] = localizedDayString.Capitalize();
        }
    }

    private string LocalizedDayString(int day) => this.DayStrings[day];

    public void LocalizeStrings()
    {
        if (this.IsCalendar)
        {
            this.LocalizeMonthStrings();
            this.LocalizeDayStrings();
        }
    }

    public void GeneratePdfThumbnails(Stream? outputStream)
        => this.GeneratePdf(BookResolution.Thumbnails, outputStream);

    public void GeneratePdfFiles(BookResolution bookResolution)
    {
        Task.Run(() =>
        {
            try
            {
                bool isDisplay = bookResolution == BookResolution.Display;
                if (isDisplay)
                {
                    string displayDocumentPath = this.GeneratePdf(BookResolution.Display);
                    new BookPdfGeneratedMessage(displayDocumentPath, string.Empty).Publish();
                }

                bool pageAdded = false;
                if (this.Pages.Count % 2 != 0)
                {
                    // Add a blank page to make the total number of pages even for printing purposes.
                    // This is a common requirement for physical books to ensure that the back of the
                    // last page is blank.
                    this.Pages.Add(new Page());
                    pageAdded = true;
                }

                string printDocumentPath = this.GeneratePdf(BookResolution.Print);
                if (pageAdded)
                {
                    // Remove the blank page after generating the print PDF to maintain the original state of the book.
                    this.Pages.RemoveAt(this.Pages.Count - 1);
                }

                if (!isDisplay)
                {
                    new BookPdfGeneratedMessage(printDocumentPath, string.Empty).Publish();
                }
            }
            catch (Exception ex)
            {
                string msg = "Exception thrown when generating PDF document. \n" + ex.ToString();
                Debug.WriteLine(msg);
                this.Logger.Error(msg);
                new BookPdfGeneratedMessage(string.Empty, msg).Publish();
            }
        });
    }

    private string GeneratePdf(BookResolution bookResolution, Stream? outputStream = null)
    {
        try
        {
            var start = DateTime.Now;

            Color pageBackgroundColor =
                this.DefaultPageBackground switch
                {
                    PageBackground.Black => Colors.Black,
                    PageBackground.White => Colors.White,
                    _ => throw new NotImplementedException($"Page background {this.DefaultPageBackground} is not implemented."),
                };

            void SetupPageDefaults(PageDescriptor page)
            {
                page.PageColor(pageBackgroundColor);
                page.Size(this.PageSize);
                page.Margin(0, Unit.Point);
                page.DefaultTextStyle(x => x.FontSize(20));
            }

            void CreatePage(Page page, PageDescriptor pageDescriptor)
            {
                SetupPageDefaults(pageDescriptor);

                // By wrapping the images in an Unconstrained() element, we remove it from the normal flow of
                // the parent container. Then, using Offsets to shift it to specific coordinates.
                pageDescriptor.Content()
                .Layers(layers =>
                {
                    // A PrimaryLayer is required to establish the base canvas
                    layers.PrimaryLayer();

                    // Add content as layers based on the slots in the page
                    foreach (var slot in page.Slots)
                    {
                        var position = slot.Position;
                        var descriptor =
                            layers.Layer()
                                .Unconstrained()
                                .OffsetX(position.X, Unit.Point)
                                .OffsetY(position.Y, Unit.Point)
                                .Width(position.Dx, Unit.Point)
                                .Height(position.Dy, Unit.Point);
                        if (slot is ImageSlot imageSlot)
                        {
                            // Need to crop the source image to match the page aspect ratio
                            byte[]? imageBytes = imageSlot.Image(this, bookResolution);
                            if (imageBytes is null)
                            {
                                continue;
                            }

                            var imageDescriptor = descriptor.Image(imageBytes);
                            if (imageSlot.ImageStretch == BookImageStretch.Stretch)
                            {
                                imageDescriptor.FitUnproportionally();
                            }
                            else
                            {
                                imageDescriptor.FitArea();
                            }
                        }
                        else if (slot is TextSlot textSlot)
                        {
                            if (string.IsNullOrWhiteSpace(textSlot.Text))
                            {
                                // Skip this slot if the text is not known yet 
                                Debug.WriteLine($"No text for slot: {textSlot.Id}");
                                continue;
                            }

                            var style = textSlot.Style;
                            var textDescriptor = descriptor
                                .Text(textSlot.Text)
                                .FontFamily(style.FontFamily)
                                .FontSize(style.FontSize)
                                .FontColor(style.Color);
                            if (style.FontStyle == BookFontStyle.Bold)
                            {
                                textDescriptor.Bold();
                            }
                            else if (style.FontStyle == BookFontStyle.Italic)
                            {
                                textDescriptor.Italic();
                            }
                            else if (style.FontStyle == BookFontStyle.BoldItalic)
                            {
                                textDescriptor.Bold().Italic();
                            }
                            // else: Regular, default, nothing to do 

                            if (style.TextAlignment == BookTextAlignment.Center)
                            {
                                textDescriptor.AlignCenter();
                            }
                            else if (style.TextAlignment == BookTextAlignment.Right)
                            {
                                textDescriptor.AlignRight();
                            }
                            // else : defaults to align left 
                        }
                    }
                });
            }

            void CreateCalendarPage(PageDescriptor pageDescriptor, int year, int month)
            {
                SetupPageDefaults(pageDescriptor);
                pageDescriptor.Margin(20, Unit.Point);

                // Month and Year Header
                string yearString = year.ToString("D4");
                string monthString = this.LocalizedMonthString(month);
                pageDescriptor.Header()
                    .PaddingTop(20)
                    .PaddingBottom(40)
                    .Text($"{monthString}   {yearString}")
                    .FontSize(36)
                    .Bold()
                    .AlignCenter()
                    .FontColor(Colors.Blue.Darken2);

                // Calendar Grid
                pageDescriptor.Content().Table(table =>
                {
                    // 1. Define 7 equal columns for the days of the week
                    table.ColumnsDefinition(columns =>
                    {
                        for (int i = 0; i < 7; i++)
                        {
                            columns.RelativeColumn();
                        }
                    });

                    // Add Weekday Headers
                    table.Header(header =>
                    {
                        foreach (string dayName in this.DayStrings)
                        {
                            header.Cell()
                                .Border(1)
                                .BorderColor(Colors.Grey.Lighten1)
                                .Background(Colors.Grey.Lighten3)
                                .Padding(5)
                                .AlignCenter()
                                .Text(dayName)
                                .FontSize(18)
                                .Bold();
                        }
                    });

                    // Calculate calendar offsets
                    var firstDayOfMonth = new DateTime(year, month, 1);
                    int daysInMonth = DateTime.DaysInMonth(year, month);
                    int startOffset = (int)firstDayOfMonth.DayOfWeek; // Sunday = 0, Saturday = 6
                    if (this.FirstWeekDayIsMonday)
                    {
                        --startOffset;
                        if (startOffset < 0)
                        {
                            startOffset = 6;
                        }
                    }

                    // Populate Grid Cells
                    int totalCells = (int)Math.Ceiling((startOffset + daysInMonth) / 7.0) * 7;
                    for (int cellIndex = 0; cellIndex < totalCells; cellIndex++)
                    {
                        int dayNumber = cellIndex - startOffset + 1;
                        bool isValidDay = dayNumber >= 1 && dayNumber <= daysInMonth;

                        int weekDay = cellIndex % 7; 
                        bool isSaturday = this.FirstWeekDayIsMonday ? (5 == weekDay) : (6 == weekDay);
                        bool isSunday = this.FirstWeekDayIsMonday ? (6 == weekDay) : (0 == weekDay);
                        Color cellBackground = Colors.Transparent;
                        if (!isValidDay)
                        {
                            // Gray out leading/trailing empty days
                            cellBackground = Colors.Grey.Lighten4;
                        }
                        else if (isSaturday)
                        {
                            cellBackground = Colors.LightBlue.Lighten4;
                        }
                        else if (isSunday)
                        {
                            cellBackground = Colors.LightGreen.Lighten4;
                        }

                        var cell = table.Cell()
                            .Border(1)
                            .BorderColor(Colors.Grey.Lighten1)
                            .Background(cellBackground)
                            .MinHeight(75) // Ensures consistent row heights
                            .Padding(5);

                        // Render day number on top if valid 
                        if (isValidDay)
                        {
                            cell.Column(col =>
                            {
                                col.Item().Text(dayNumber.ToString()).Bold();
                            });
                        }
                    }
                });
            }

            var document = Document.Create(container =>
            {
                if (this.WithFrontCover && this.FrontCover is not null)
                {
                    container.Page(frontCoverFront =>
                    {
                        CreatePage(this.FrontCover.FrontPage, frontCoverFront);
                    });

                    container.Page(frontCoverBack =>
                    {
                        CreatePage(this.FrontCover.BackPage, frontCoverBack);
                    });
                }

                int month = 1;
                foreach (var page in this.Pages)
                {
                    // Dont create the calendar pages in the Thumbnails preview 
                    if (bookResolution != BookResolution.Thumbnails)
                    {
                        if (this.IsCalendar && month < 14)
                        {
                            // Display an extra month 
                            int year = this.CalendarYear;
                            if (month == 13)
                            {
                                ++year;
                                month = 1;
                            }

                            container.Page(calendarPage =>
                            {
                                CreateCalendarPage(calendarPage, year, month);
                            });

                            ++month;
                        }
                    }

                    container.Page(pageContainer =>
                    {
                        CreatePage(page, pageContainer);
                    });
                }

                if (this.WithBackCover && this.BackCover is not null)
                {
                    container.Page(backCoverFront =>
                    {
                        CreatePage(this.BackCover.FrontPage, backCoverFront);
                    });
                    container.Page(backCoverBack =>
                    {
                        CreatePage(this.BackCover.BackPage, backCoverBack);
                    });
                }
            });

            string toReturn;
            switch (bookResolution)
            {
                default:
                case BookResolution.Print:
                    document.GeneratePdf(this.OutputPrintPdfPathName);
                    toReturn = this.OutputPrintPdfPathName;
                    break;

                case BookResolution.Display:
                    document.GeneratePdf(this.OutputDisplayPdfPathName);
                    toReturn = this.OutputDisplayPdfPathName;
                    break;

                case BookResolution.Thumbnails:
                    if (outputStream is not null)
                    {
                        document.GeneratePdf(outputStream);
                    }

                    toReturn = string.Empty;
                    break;
            }

            DateTime done = DateTime.Now;
            TimeSpan span = done - start;
            string msg = " Document created: " + span.TotalMilliseconds.ToString("F1") + " ms";
            Debug.WriteLine(msg);
            this.Logger.Info(msg);

            return toReturn;
        }
        catch (Exception ex)
        {
            string msg = "Exception thrown when generating PDF document. \n" + ex.ToString();
            Debug.WriteLine(msg);
            this.Logger.Error(msg);
            return string.Empty;
        }
    }
}
