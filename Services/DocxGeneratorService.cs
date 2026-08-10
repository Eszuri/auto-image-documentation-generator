using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;
using AutoDocxGenerator.Models;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using A = DocumentFormat.OpenXml.Drawing;
using DW = DocumentFormat.OpenXml.Drawing.Wordprocessing;
using PIC = DocumentFormat.OpenXml.Drawing.Pictures;

namespace AutoDocxGenerator.Services
{
    public enum DimensionMode
    {
        BasedOnWidth = 0,  // Lebar Gambar (Width)
        BasedOnHeight = 1  // Tinggi Gambar (Height)
    }

    public enum LayoutMode
    {
        AutoFlowLeftToRight = 0, // Kiri ke Kanan (Wrap ke Bawah saat Mentok)
        OnePerRowCentered = 1,   // 1 Gambar per Baris (Tengah)
        OnePerPageWithBreak = 2  // 1 Gambar per Halaman (Page Break)
    }

    public enum MarginMode
    {
        Normal = 0,   // 1" (2.54 cm)
        Narrow = 1,   // 0.5" (1.27 cm)
        Moderate = 2, // Top/Bottom 1", Left/Right 0.75" (1.91 cm)
        Wide = 3,     // Top/Bottom 1", Left/Right 2" (5.08 cm)
        Zero = 4      // 0" (0 cm)
    }

    public interface IDocxGeneratorService
    {
        Task GenerateDocxAsync(
            IList<ImageItem> images,
            string outputPath,
            double dimensionValue,
            DimensionMode dimensionMode,
            bool isInch,
            LayoutMode layoutMode,
            MarginMode marginMode,
            IProgress<int>? progress,
            CancellationToken cancellationToken);
    }

    public class DocxGeneratorService : IDocxGeneratorService
    {
        private const long EmusPerInch = 914400L;

        public async Task GenerateDocxAsync(
            IList<ImageItem> images,
            string outputPath,
            double dimensionValue,
            DimensionMode dimensionMode,
            bool isInch,
            LayoutMode layoutMode,
            MarginMode marginMode,
            IProgress<int>? progress,
            CancellationToken cancellationToken)
        {
            await Task.Run(() =>
            {
                var dir = Path.GetDirectoryName(outputPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                using var wordDoc = WordprocessingDocument.Create(outputPath, WordprocessingDocumentType.Document);
                var mainPart = wordDoc.AddMainDocumentPart();
                mainPart.Document = new Document();
                var body = mainPart.Document.AppendChild(new Body());

                ApplyPageMargins(body, marginMode);

                double targetDimensionInches = isInch ? dimensionValue : (dimensionValue / 2.54);
                int totalImages = images.Count;

                if (layoutMode == LayoutMode.AutoFlowLeftToRight)
                {
                    var currentParagraph = new Paragraph(
                        new ParagraphProperties(
                            new Justification { Val = JustificationValues.Left },
                            new SpacingBetweenLines { After = "120", Before = "120", Line = "280", LineRule = LineSpacingRuleValues.Auto }
                        )
                    );
                    body.AppendChild(currentParagraph);

                    for (int i = 0; i < totalImages; i++)
                    {
                        cancellationToken.ThrowIfCancellationRequested();

                        var item = images[i];
                        string relationshipId = AddImagePart(mainPart, item.FilePath);

                        var (dpiX, dpiY) = GetImageDpi(item.FilePath);
                        var (cx, cy) = CalculateEmus(item.OriginalWidth, item.OriginalHeight, targetDimensionInches, dimensionMode, dpiX, dpiY);

                        var drawing = CreateDrawingElement(relationshipId, item.FileName, cx, cy, i + 1);

                        currentParagraph.AppendChild(new Run(drawing));

                        if (i < totalImages - 1)
                        {
                            currentParagraph.AppendChild(new Run(new Text(" ") { Space = SpaceProcessingModeValues.Preserve }));
                        }

                        progress?.Report((int)(((i + 1) / (double)totalImages) * 100));
                    }
                }
                else if (layoutMode == LayoutMode.OnePerRowCentered)
                {
                    for (int i = 0; i < totalImages; i++)
                    {
                        cancellationToken.ThrowIfCancellationRequested();

                        var item = images[i];
                        string relationshipId = AddImagePart(mainPart, item.FilePath);

                        var (dpiX, dpiY) = GetImageDpi(item.FilePath);
                        var (cx, cy) = CalculateEmus(item.OriginalWidth, item.OriginalHeight, targetDimensionInches, dimensionMode, dpiX, dpiY);

                        var drawing = CreateDrawingElement(relationshipId, item.FileName, cx, cy, i + 1);

                        var para = new Paragraph(
                            new ParagraphProperties(
                                new Justification { Val = JustificationValues.Center },
                                new SpacingBetweenLines { After = "120", Before = "120" }
                            ),
                            new Run(drawing)
                        );

                        body.AppendChild(para);
                        progress?.Report((int)(((i + 1) / (double)totalImages) * 100));
                    }
                }
                else if (layoutMode == LayoutMode.OnePerPageWithBreak)
                {
                    for (int i = 0; i < totalImages; i++)
                    {
                        cancellationToken.ThrowIfCancellationRequested();

                        var item = images[i];
                        string relationshipId = AddImagePart(mainPart, item.FilePath);

                        var (dpiX, dpiY) = GetImageDpi(item.FilePath);
                        var (cx, cy) = CalculateEmus(item.OriginalWidth, item.OriginalHeight, targetDimensionInches, dimensionMode, dpiX, dpiY);

                        var drawing = CreateDrawingElement(relationshipId, item.FileName, cx, cy, i + 1);

                        var para = new Paragraph(
                            new ParagraphProperties(
                                new Justification { Val = JustificationValues.Center },
                                new SpacingBetweenLines { After = "120", Before = "120" }
                            ),
                            new Run(drawing)
                        );

                        body.AppendChild(para);

                        if (i < totalImages - 1)
                        {
                            body.AppendChild(new Paragraph(new Run(new Break { Type = BreakValues.Page })));
                        }

                        progress?.Report((int)(((i + 1) / (double)totalImages) * 100));
                    }
                }

                mainPart.Document.Save();
            }, cancellationToken);
        }

        private static (double DpiX, double DpiY) GetImageDpi(string imagePath)
        {
            try
            {
                using var stream = File.OpenRead(imagePath);
                var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.None);
                if (decoder.Frames.Count > 0)
                {
                    double dpiX = decoder.Frames[0].DpiX;
                    double dpiY = decoder.Frames[0].DpiY;

                    if (dpiX <= 0 || double.IsNaN(dpiX) || double.IsInfinity(dpiX)) dpiX = 96.0;
                    if (dpiY <= 0 || double.IsNaN(dpiY) || double.IsInfinity(dpiY)) dpiY = 96.0;

                    return (dpiX, dpiY);
                }
            }
            catch
            {
                // Fallback to 96 DPI
            }
            return (96.0, 96.0);
        }

        private static (long Cx, long Cy) CalculateEmus(
            int originalWidthPx, 
            int originalHeightPx, 
            double targetDimensionInches, 
            DimensionMode dimensionMode, 
            double dpiX, 
            double dpiY)
        {
            if (originalWidthPx <= 0) originalWidthPx = 800;
            if (originalHeightPx <= 0) originalHeightPx = 600;

            double dpiScaleX = dpiX / 96.0;
            double dpiScaleY = dpiY / 96.0;

            if (dimensionMode == DimensionMode.BasedOnHeight)
            {
                long cy = (long)(targetDimensionInches * EmusPerInch * dpiScaleY);
                double aspectRatio = (double)originalWidthPx / originalHeightPx;
                double targetWidthInches = targetDimensionInches * aspectRatio;
                long cx = (long)(targetWidthInches * EmusPerInch * dpiScaleX);
                return (cx, cy);
            }
            else
            {
                long cx = (long)(targetDimensionInches * EmusPerInch * dpiScaleX);
                double aspectRatio = (double)originalHeightPx / originalWidthPx;
                double targetHeightInches = targetDimensionInches * aspectRatio;
                long cy = (long)(targetHeightInches * EmusPerInch * dpiScaleY);
                return (cx, cy);
            }
        }

        private static void ApplyPageMargins(Body body, MarginMode marginMode)
        {
            // 1 inch = 1440 dxa
            var (top, bottom, left, right) = marginMode switch
            {
                MarginMode.Narrow => (720, 720, 720, 720),       // 0.5" (1.27 cm)
                MarginMode.Moderate => (1440, 1440, 1080, 1080), // Top/Bottom 1", Left/Right 0.75" (1.91 cm)
                MarginMode.Wide => (1440, 1440, 2880, 2880),     // Top/Bottom 1", Left/Right 2" (5.08 cm)
                MarginMode.Zero => (0, 0, 0, 0),                 // 0" (0 cm)
                _ => (1440, 1440, 1440, 1440)                    // Normal 1" (2.54 cm)
            };

            var sectionProps = new SectionProperties(
                new PageMargin
                {
                    Top = top,
                    Bottom = bottom,
                    Left = (uint)left,
                    Right = (uint)right
                }
            );

            body.AppendChild(sectionProps);
        }

        private static string AddImagePart(MainDocumentPart mainPart, string imagePath)
        {
            string ext = Path.GetExtension(imagePath).ToLowerInvariant();
            string contentType = ext switch
            {
                ".png" => "image/png",
                ".gif" => "image/gif",
                ".bmp" => "image/bmp",
                ".tiff" or ".tif" => "image/tiff",
                _ => "image/jpeg"
            };

            var imagePart = mainPart.AddImagePart(contentType);
            using var stream = File.OpenRead(imagePath);
            imagePart.FeedData(stream);

            return mainPart.GetIdOfPart(imagePart);
        }

        private static Drawing CreateDrawingElement(string relationshipId, string imageName, long cx, long cy, int imageIndex)
        {
            return new Drawing(
                new DW.Inline(
                    new DW.Extent { Cx = cx, Cy = cy },
                    new DW.EffectExtent { LeftEdge = 0L, TopEdge = 0L, RightEdge = 0L, BottomEdge = 0L },
                    new DW.DocProperties { Id = (uint)imageIndex, Name = $"Image_{imageIndex}", Description = imageName },
                    new DW.NonVisualGraphicFrameDrawingProperties(
                        new A.GraphicFrameLocks { NoChangeAspect = true }
                    ),
                    new A.Graphic(
                        new A.GraphicData(
                            new PIC.Picture(
                                new PIC.NonVisualPictureProperties(
                                    new PIC.NonVisualDrawingProperties { Id = (uint)imageIndex, Name = $"Picture_{imageIndex}" },
                                    new PIC.NonVisualPictureDrawingProperties()
                                ),
                                new PIC.BlipFill(
                                    new A.Blip { Embed = relationshipId, CompressionState = A.BlipCompressionValues.Print },
                                    new A.Stretch(new A.FillRectangle())
                                ),
                                new PIC.ShapeProperties(
                                    new A.Transform2D(
                                        new A.Offset { X = 0L, Y = 0L },
                                        new A.Extents { Cx = cx, Cy = cy }
                                    ),
                                    new A.PresetGeometry(new A.AdjustValueList()) { Preset = A.ShapeTypeValues.Rectangle }
                                )
                            )
                        )
                        { Uri = "http://schemas.openxmlformats.org/drawingml/2006/picture" }
                    )
                )
                {
                    DistanceFromTop = 0U,
                    DistanceFromBottom = 0U,
                    DistanceFromLeft = 0U,
                    DistanceFromRight = 0U
                }
            );
        }
    }
}
