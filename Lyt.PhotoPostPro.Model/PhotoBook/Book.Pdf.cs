namespace Lyt.PhotoPostPro.Model.PhotoBook;

using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

public sealed partial class Book : IEditable
{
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

            Document document = Document.Create(container =>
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

                foreach (var page in this.Pages)
                {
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
