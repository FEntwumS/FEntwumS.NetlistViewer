using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Metadata;

namespace FEntwumS.Common.Controls;

public class PanningControl : UserControl
{
    #region Properties

    public double OffsetX
    {
	    get => GetValue(OffsetXProperty);
	    set => SetValue(OffsetXProperty, value);
    }
    
    public static readonly StyledProperty<double> OffsetXProperty =
	    AvaloniaProperty.Register<PanningControl, double>(nameof(OffsetX),
		    defaultBindingMode: BindingMode.TwoWay,
		    defaultValue: 0.0d);

    public double OffsetY
    {
	    get => GetValue(OffsetYProperty);
	    set => SetValue(OffsetYProperty, value);
    }
    
    public static readonly StyledProperty<double> OffsetYProperty =
	    AvaloniaProperty.Register<PanningControl, double>(nameof(OffsetY),
		    defaultBindingMode: BindingMode.TwoWay,
		    defaultValue: 0.0d);

    [Content]
    public PositionableSubControl? Child
    {
	    get => GetValue(ChildProperty);
	    set => SetValue(ChildProperty, value);
    }

    public static readonly StyledProperty<PositionableSubControl?> ChildProperty =
	    AvaloniaProperty.Register<PanningControl, PositionableSubControl?>(nameof(Child),
		    defaultBindingMode: BindingMode.TwoWay);

    public double ZoomStepSize
    {
	    get => GetValue(ZoomStepSizeProperty);
	    set => SetValue(ZoomStepSizeProperty, value);
    }
    
    public static readonly StyledProperty<double> ZoomStepSizeProperty =
	    AvaloniaProperty.Register<PanningControl, double>(nameof(ZoomStepSize),
		    defaultBindingMode: BindingMode.TwoWay,
		    defaultValue: 1.1d,
		    enableDataValidation: true,
		    validate: d => d > 1.0d);

    public Rect? ZoomBounds
    {
	    get => GetValue(ZoomBoundsProperty);
	    set => SetValue(ZoomBoundsProperty, value);
    }

    public static readonly StyledProperty<Rect?> ZoomBoundsProperty =
	    AvaloniaProperty.Register<PanningControl, Rect?>(nameof(ZoomBounds),
		    defaultBindingMode: BindingMode.TwoWay);
    
    public ICommand? ScaleChangedCommand
    {
	    get => GetValue(ScaleChangedCommandProperty);
	    set => SetValue(ScaleChangedCommandProperty, value);
    }
    
    public static readonly StyledProperty<ICommand?> ScaleChangedCommandProperty =
	    AvaloniaProperty.Register<Button, ICommand?>(nameof(ScaleChangedCommand), enableDataValidation: true);
    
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

    public double MinimumVisiblePixels
    {
	    get => GetValue(MinimumVisiblePixelsProperty);
	    set => SetValue(MinimumVisiblePixelsProperty, value);
    }

    public static readonly StyledProperty<double> MinimumVisiblePixelsProperty =
	    AvaloniaProperty.Register<PanningNetlistControl, double>(nameof(MinimumVisiblePixels),
		    defaultBindingMode: BindingMode.TwoWay,
		    defaultValue: Double.NegativeInfinity);
    
    #endregion
    
    #region Variables

    private bool _pointerPressed = false;
    private Point _pointerPosition = new Point(0, 0);
    
    #endregion
    
    #region Rendering
    
    protected override Size MeasureOverride(Size availableSize)
    {
	    if (Child is not null)
	    {
		    //Child.InvalidateMeasure();
		    Child.Measure(new Size(Child.ElementWidth, Child.ElementHeight));
	    }

	    return new Size();
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
	    double x = OffsetX,
		    y = OffsetY;

	    if (Child is not null)
	    {
		    if (!double.IsNaN(Child.X))
		    {
			    x += Child.X;
		    }

		    if (!double.IsNaN(Child.Y))
		    {
			    y += Child.Y;
		    }
		    
		    Child.Arrange(new Rect(new Point(x, y), Child.DesiredSize));
	    }

	    return finalSize;
    }

    public override void Render(DrawingContext context)
    {
	    
	    
	    base.Render(context);
    }

    #endregion
    
    #region Event handling

    private void OnPointerWheelChanged(object? sender, PointerWheelEventArgs e)
    {
	    // Get the number of scrolled steps / mouse wheel notches as well as the current cursor position
	    var verticalDelta = e.Delta.Y;
	    var pointer = e.GetPosition(this);
	    
	    // Compute the total scale difference
	    double deltaScaleToApply = Math.Pow(ZoomStepSize, verticalDelta);
	    
	    ZoomRelative(deltaScaleToApply, pointer);
	    
	    e.Handled = true;
    }
    
    private void OnPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
	    PointerPoint currentPoint = e.GetCurrentPoint(this);

	    _pointerPressed = currentPoint.Properties.IsLeftButtonPressed;

	    _pointerPosition = currentPoint.Position;
    }

    private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
	    PointerPoint currentPoint = e.GetCurrentPoint(this);

	    _pointerPressed = currentPoint.Properties.IsLeftButtonPressed;

	    _pointerPosition = currentPoint.Position;
    }

    private void OnPointerMoved(object? sender, PointerEventArgs e)
    {
	    var pointerPoints = e.GetIntermediatePoints(this);
	    Point currentPointerPosition = e.GetPosition(this);

	    if (pointerPoints.First().Properties.IsLeftButtonPressed || _pointerPressed)
	    {
		    OffsetX += currentPointerPosition.X - _pointerPosition.X;
		    OffsetY += currentPointerPosition.Y - _pointerPosition.Y;
		    
		    FixPosition();
		    
		    InvalidateArrange();
	    }
	    
	    _pointerPosition = currentPointerPosition;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs e)
    {
	    if (e.Property == ZoomBoundsProperty)
	    {
		    if (e.NewValue is Rect newZoomBounds)
		    {
			    ZoomToRect(newZoomBounds);
			    ZoomBounds = null;
		    }
	    } else if (e.Property == ChildProperty)
	    {
		    LogicalChildren.Clear();
		    VisualChildren.Clear();

		    if (e.NewValue is PositionableSubControl newChild)
		    {
			    LogicalChildren.Add(newChild);
			    VisualChildren.Add(newChild);
		    }
		    
		    InvalidateArrange();
	    } else if (e.Property == BoundsProperty)
	    {
		    FixPosition();
	    }
	    
	    base.OnPropertyChanged(e);
    }

    protected override void OnLoaded(RoutedEventArgs e)
    {
	    //Content = Child;
	    if (Child is not null)
	    {
		    if (!LogicalChildren.Contains(Child))
		    {
			    LogicalChildren.Add(Child);
		    }

		    if (!VisualChildren.Contains(Child))
		    {
			    VisualChildren.Add(Child);
		    }
	    }

	    base.OnLoaded(e);
    }

    protected override void OnUnloaded(RoutedEventArgs e)
    {
	    LogicalChildren.Clear();
	    VisualChildren.Clear();
    }

    #endregion
    
    #region Utility methods

    protected virtual void ZoomRelative(double deltaScaleToApply, Point pointerPosition)
    {
	    double newScale = 1.0d;
	    
	    // Update the scale
	    if (Child is not null)
	    {
		    double invariantScale = 1.0d / Child.Scale;
		    double minimumScale = Math.Max(MinimumSmallestDimensionLength / (Child.ElementWidth * invariantScale), MinimumSmallestDimensionLength / (Child.ElementHeight * invariantScale));
		    double maximumScale = MaximumZoom;
		    newScale = Child.Scale * deltaScaleToApply;

		    if (newScale < minimumScale)
		    {
			    deltaScaleToApply = minimumScale / Child.Scale;
		    } else if (newScale > maximumScale)
		    {
			    deltaScaleToApply = maximumScale / Child.Scale;
		    }
		    
		    Child.IsHitTestVisible = false;
		    Child.Scale *= deltaScaleToApply;
		    
	    }

	    // Update the offset in the root to visually zoom towards / away from the cursor
	    OffsetX *= deltaScaleToApply;
	    OffsetX += pointerPosition.X - pointerPosition.X * deltaScaleToApply;
	    OffsetY *= deltaScaleToApply;
	    OffsetY += pointerPosition.Y - pointerPosition.Y * deltaScaleToApply;
	    
	    FixPosition();
	    
	    ScaleChangedCommand?.Execute(newScale);
	    
	    InvalidateMeasure();
	    
	    Child?.IsHitTestVisible = true;
    }

    public void ZoomToFit()
    {
	    if (Child is not null)
	    {
		    double invariantScaleFactor = 1.0d / Child.Scale;

		    var invariantBounds = new Rect(Child.X * invariantScaleFactor,
			    Child.Y * invariantScaleFactor,
			    Child.ElementWidth * invariantScaleFactor,
			    Child.ElementHeight * invariantScaleFactor);
		    ZoomToRect(invariantBounds);
	    }
    }

    protected virtual void ZoomToRect(Rect shownBounds)
    {
	    if (Child is null)
	    {
		    return;
	    }
	    
	    double minimumScale = Math.Min(MinimumSmallestDimensionLength / Child.ElementWidth, MinimumSmallestDimensionLength / Child.ElementHeight);
	    double maximumScale = MaximumZoom;
	    
	    if (shownBounds.Width == 0 || shownBounds.Height == 0 || double.IsNaN(shownBounds.Width) || double.IsNaN(shownBounds.Height))
	    {
		    return;
	    }
	    
	    double scaleX = Bounds.Width / shownBounds.Width;
	    double scaleY = Bounds.Height / shownBounds.Height;
	    
	    double newScale = Math.Min(scaleX, scaleY);

	    if (newScale < minimumScale)
	    {
		    newScale = minimumScale;
	    } else if (newScale > maximumScale)
	    {
		    newScale = maximumScale;
	    }

	    // Set the new scale
	    Child.Scale = newScale;
	    
	    // Set the correct offset to vertically center the child
	    OffsetX = ((shownBounds.X + (shownBounds.Width / 2.0d)) * -newScale) + (Bounds.Width / 2.0d);
	    OffsetY = ((shownBounds.Y + (shownBounds.Height / 2.0d)) * -newScale) + (Bounds.Height / 2.0d);
	    
	    FixPosition();
	    
	    InvalidateMeasure();
    }

    protected virtual void FixPosition()
    {
	    if (Child is null)
	    {
		    return;
	    }

	    double scaledBuffer = Child.Scale * MinimumVisiblePixels;
	    double minimumX = -Child.ElementWidth  + scaledBuffer,
		    maximumX = Bounds.Width - scaledBuffer,
		    minimumY = -Child.ElementHeight + scaledBuffer,
		    maximumY = Bounds.Height - scaledBuffer;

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

    public PanningControl()
    {
	    // Subscribe to events
	    PointerWheelChanged += OnPointerWheelChanged;
	    PointerMoved += OnPointerMoved;
	    PointerPressed += OnPointerPressed;
	    PointerReleased += OnPointerReleased;
    }
}