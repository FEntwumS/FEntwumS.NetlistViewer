using System.Globalization;
using System.Text;
using Avalonia;
using Avalonia.Data;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace FEntwumS.Common.Controls;

public class GraphLabelControl : GenericGraphElementControl
{
    #region Properties

    public string? Content
    {
        get => GetValue(ContentProperty);
        set => SetValue(ContentProperty, value ?? "");
    }
    
    public static readonly StyledProperty<string> ContentProperty =
        AvaloniaProperty.Register<GraphLabelControl, string>(nameof(Content),
            defaultBindingMode: BindingMode.TwoWay);

    public double Fontsize
    {
        get => GetValue(FontSizeProperty);
        set => SetValue(FontSizeProperty, value);
    }
    
    public static readonly StyledProperty<double> FontSizeProperty =
        AvaloniaProperty.Register<GraphLabelControl, double>(nameof(Fontsize),
            defaultBindingMode: BindingMode.TwoWay,
            defaultValue: 10.0d,
            enableDataValidation: true,
            validate: d => d > 0.0d);

    #endregion

    #region Variables

    private FormattedText _formattedContent = new FormattedText("",
        CultureInfo.InvariantCulture,
        FlowDirection.LeftToRight,
        new Typeface(new FontFamily("avares://FEntwumS.Common/Assets/Fonts#Martian Mono Std Rg")),
        10,
        Brushes.Black);

    #endregion

    #region Event handling

    #endregion
    
    #region Rendering

    public override void Render(DrawingContext context)
    {
	    if (!this.GetVisualParent().IsVisible || !this.IsVisible)
	    {
		    return;
	    }
	    
	    if (Scale >= 0.2d)
	    {
		    context.DrawText(_formattedContent, new Point(0, 0));
	    }
    }

    protected override void UpdateScale(double newScale)
    {
	    base.UpdateScale(newScale);
    }

    protected override void RegenerateDrawnElements(double newScale)
    {
	    if (!this.GetVisualParent().IsVisible || !this.IsVisible)
	    {
		    return;
	    }
	    
	    _formattedContent = new FormattedText(Content ?? "",
		    CultureInfo.InvariantCulture,
		    FlowDirection.LeftToRight,
		    NetlistTheme.Typeface,
		    Fontsize * newScale,
		    NetlistTheme.TextBrush);
    }

    public override void ToSVG(FileStream svgFileStream, bool isTop, double offsetX, double offsetY, double width,
	    double height)
    {
	    double invariantScale = 1.0d / Scale;
	    double baseX = offsetX + X * invariantScale;
	    double baseY = offsetY + Y * invariantScale + Fontsize;
	    
	    // Font sizes in SVG seem to render roughly twenty percent smaller than in OWS/Avalonia. This is corrected for better exports
	    // Additionally, a the textLength attribute is specified to prevent overly long labels in SVG viewers that do not support using embedded fonts
	    string svgString = $"<text x=\"{baseX}\" y=\"{baseY}\" font-family=\"MartianMono, monospace\" font-size=\"{Fontsize * 1.25d}px\" textLength=\"{ElementWidth * invariantScale - 1.0d}\" lengthAdjust=\"spacingAndGlyphs\">{Content}</text>";
		
	    var svgBytes = new UTF8Encoding(true).GetBytes(svgString);
		
	    svgFileStream.Write(svgBytes);
    }

    #endregion
}