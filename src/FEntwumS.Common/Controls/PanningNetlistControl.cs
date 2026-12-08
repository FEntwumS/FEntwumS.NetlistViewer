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
	    base.OnPointerWheelChanged(e);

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

    protected override void ZoomToRect(Rect shownBounds)
    {
	    base.ZoomToRect(shownBounds);
	    
	    UpdateViewPort();
	    InvalidateMeasure();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs e)
    {
	    base.OnPropertyChanged(e);
	    
	    if (e.Property == BoundsProperty)
	    {
		    UpdateViewPort();
	    }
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

    protected override void FixPosition()
    {
	    if (Child is not GraphRootNodeControl graphRootNodeControl)
	    {
		    return;
	    }

	    var toplevelCandidates = graphRootNodeControl.Items.Where(i => i is GraphEntityNodeControl).ToList();

	    if (!toplevelCandidates.Any())
	    {
		    return;
	    }
	    
	    var toplevel = toplevelCandidates.First();

	    double minimumX = -toplevel.ElementWidth - toplevel.X + MinimumVisiblePixels,
		    maximumX = Bounds.Width - toplevel.X - MinimumVisiblePixels,
		    minimumY = -toplevel.ElementHeight - toplevel.Y + MinimumVisiblePixels,
		    maximumY = Bounds.Height - toplevel.Y - MinimumVisiblePixels;

	    if (OffsetX < minimumX)
	    {
		    OffsetX = minimumX;
	    }  else if (OffsetX > maximumX)
	    {
		    OffsetX = maximumX;
	    }
	    
	    if (OffsetY < minimumY) 
	    {
		    OffsetY = minimumY;
	    }   else if (OffsetY > maximumY) 
	    {
		    OffsetY = maximumY;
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