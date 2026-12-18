namespace XHS.service.PurchaseOrder
{
    public sealed class PdfTextElement
    {
        public PdfTextElement(
            int pageNumber,
            string value,
            double x,
            double y,
            double width,
            double height,
            string fontName,
            double fontSize)
        {
            PageNumber = pageNumber;
            Value = value ?? string.Empty;
            X = x;
            Y = y;
            Width = width;
            Height = height;
            FontName = fontName;
            FontSize = fontSize;
        }

        public int PageNumber { get; private set; }
        public string Value { get; private set; }
        public double X { get; private set; }
        public double Y { get; private set; }
        public double Width { get; private set; }
        public double Height { get; private set; }
        public string FontName { get; private set; }
        public double FontSize { get; private set; }
    }
}
