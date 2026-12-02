using Avalonia;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;

namespace FEntwumS.Common.Controls;

public class PanningNetlistControl : PanningControl
{
    #region Properties

    public ulong NetlistId
    {
        get => GetValue(NetlistIdProperty);
        set => SetValue(NetlistIdProperty, value);
    }
    
    public static readonly StyledProperty<ulong> NetlistIdProperty =
        AvaloniaProperty.Register<PanningNetlistControl, ulong>(nameof(NetlistId),
            defaultBindingMode: BindingMode.TwoWay);
    
    public string ProjectRootFolder
    {
	    get => GetValue(ProjectRootFolderProperty);
	    set => SetValue(ProjectRootFolderProperty, value);
    }
    
    public static readonly  StyledProperty<string> ProjectRootFolderProperty =
	    AvaloniaProperty.Register<PanningNetlistControl, string>(nameof(ProjectRootFolder),
		    defaultBindingMode: BindingMode.TwoWay);

    /*
     * This Property sets the maximum zoom level allowed for this netlist. This limits the maximum magnification the
     * user can zoom to, thereby preventing a crash caused by font sizes being limited
     */
    public double MaximumZoom
    {
	    get => GetValue(MaximumZoomProperty);
	    set => SetValue(MaximumZoomProperty, value);
    }
    
    public static readonly StyledProperty<double> MaximumZoomProperty =
	    AvaloniaProperty.Register<PanningNetlistControl, double>(nameof(MaximumZoom),
		    defaultBindingMode: BindingMode.TwoWay,
		    defaultValue: 5.0d);

    /*
     * This Property sets the minimum length of either the X or Y dimension of the toplevel after scaling has been applied.
     * It is measured in Avalonia pixels. This prevents the user from zooming out too far and thereby losing content
     */
    public double MinimumSmallestDimensionLength
    {
	    get => GetValue(MinimumSmallestDimensionLengthProperty);
	    set => SetValue(MinimumSmallestDimensionLengthProperty, value);
    }
    
    public static readonly StyledProperty<double> MinimumSmallestDimensionLengthProperty =
	    AvaloniaProperty.Register<PanningNetlistControl, double>(nameof(MinimumSmallestDimensionLength),
		    defaultBindingMode: BindingMode.TwoWay,
		    defaultValue: 100.0d);
    
    #endregion
    
    #region Variables

    private bool hasBeenLoadedBefore = false;
    
    #endregion
    
    #region Event Handling

    protected override void OnLoaded(RoutedEventArgs e)
    {
	    base.OnLoaded(e);

	    if (Child is not null && double.IsNaN(Child.Scale))
	    {
		    Child = null;
	    }

	    if (!hasBeenLoadedBefore && Child is not null)
	    {
		    hasBeenLoadedBefore = true;
		    
		    ZoomToFit();
	    }
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
	    if (Child is null)
	    {
		    base.OnPointerWheelChanged(e);
		    return;
	    }

	    if (Child.Bounds.Width <= MinimumSmallestDimensionLength
	        || Child.Bounds.Height <= MinimumSmallestDimensionLength
	        || Child.Scale >= MaximumZoom)
	    {
		    base.OnPointerWheelChanged(e);
	    }

	    double delta = 0.0d;
	    bool needsRescale = false;

	    if (Child.Bounds.Width < MinimumSmallestDimensionLength)
	    {
		    delta = MinimumSmallestDimensionLength / Child.Bounds.Width;
		    needsRescale = true;
	    } else if (Child.Bounds.Height < MinimumSmallestDimensionLength)
	    {
		    delta = MinimumSmallestDimensionLength / Child.Bounds.Height;
		    needsRescale = true;
	    } else if (Child.Scale > MaximumZoom)
	    {
		    delta = MaximumZoom / Child.Scale;
		    needsRescale = true;
	    }

	    if (needsRescale)
	    {
		    ZoomRelative(delta, e.GetPosition(this));
	    }

	    UpdateViewPort();
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
	    base.OnPointerMoved(e);

	    if (e.Properties.IsLeftButtonPressed)
	    {
		    UpdateViewPort();
	    }
    }

    protected override void ZoomToRect(Rect shownBounds, double minimumScale = Double.Epsilon, double maximumScale = Double.PositiveInfinity)
    {
	    if (Child is not null)
	    {
		    if (Child.ElementHeight > Child.ElementWidth)
		    {
			    minimumScale = MinimumSmallestDimensionLength / Child.ElementWidth;
		    }
		    else
		    {
			    minimumScale = MinimumSmallestDimensionLength / Child.ElementHeight;
		    }

		    maximumScale = MaximumZoom;
	    }
	    
	    base.ZoomToRect(shownBounds, minimumScale, maximumScale);
	    
	    UpdateViewPort();
	    InvalidateMeasure();
    }

    private void UpdateViewPort()
    {
	    if (Child is GraphRootNodeControl graphRootNodeControl)
	    {
		    double horizontalOffset = this.Bounds.Width * 0.1d;
		    double verticalOffset = this.Bounds.Height * 0.1d;

		    double viewPortX = -OffsetX - horizontalOffset;
		    double viewPortY = -OffsetY - verticalOffset;
		    double viewPortWidth = this.Bounds.Width + 2 * horizontalOffset;
		    double viewPortHeight = this.Bounds.Height + 2 *verticalOffset;
		    
		    graphRootNodeControl.CurrentViewPort = new Rect(viewPortX, viewPortY, viewPortWidth, viewPortHeight);
	    }
    }

    #endregion
    
    #region Rendering

    public override void Render(DrawingContext context)
    {
        context.DrawRectangle(Brushes.White, null, Bounds);
    }
    
    #endregion
}