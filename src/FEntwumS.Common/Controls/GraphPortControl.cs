using System.Text;
using Avalonia;
using Avalonia.Data;
using Avalonia.Media;
using Avalonia.VisualTree;
using FEntwumS.Common.Types;

namespace FEntwumS.Common.Controls;

public class GraphPortControl : GenericGraphElementControl
{
	#region Properties

	public PortShape _portShape
	{
		get => GetValue(PortShapeProperty);
		set => SetValue(PortShapeProperty, value);
	}
	
	public static readonly StyledProperty<PortShape> PortShapeProperty =
		AvaloniaProperty.Register<GraphPortControl, PortShape>(nameof(_portShape),
			defaultBindingMode: BindingMode.TwoWay,
			defaultValue: PortShape.Square);

	#endregion

	#region Variables

	private Geometry _contentGeometry = new PolylineGeometry([new Point(0, 0), new Point(0, 10)], true);

	#endregion

	#region Event handling

	protected override void OnInitialized()
	{
		double lx = 0.0d,
			rx = 0.0d + ElementWidth,
			rox = rx - 5.0d,
			mx = rx - (ElementWidth / 2.0d),
			ty = 0.0d,
			by = 0.0d + ElementHeight,
			my = by - (ElementHeight / 2.0d);
		
		_contentGeometry = _portShape switch
		{
			PortShape.Square => new PolylineGeometry([
				new Point(lx, ty),
				new Point(rx, ty),
				new Point(rx, by),
				new Point(lx, by)
			], true),
			PortShape.Tag =>
			new PolylineGeometry([
				new Point(lx, ty),
				new Point(rox, ty),
				new Point(rx, my),
				new Point(rox, by),
				new Point(lx, by)
			], true),
			PortShape.SquareCircle => new GeometryGroup()
			{
				Children = [
					new RectangleGeometry(new Rect(lx, ty, ElementWidth / 2.0d, ElementHeight)),
					new EllipseGeometry(new Rect(mx + 1.0d, ty + 1.0d, (ElementWidth / 2.0d) - 2.0d, ElementHeight - 2.0d))
				]
			},
			PortShape.CircleSquare => new GeometryGroup()
			{
				Children = [
					new EllipseGeometry(new Rect(lx + 1.0d, ty + 1.0d, (ElementWidth / 2.0d) - 2.0d, ElementHeight - 2.0d)),
					new RectangleGeometry(new Rect(mx, ty, ElementWidth / 2.0d, ElementHeight))
				]
			},
			_ => throw new ArgumentOutOfRangeException()
		};
		
		base.OnInitialized();
	}

	#endregion

	#region Rendering

	public override void Render(DrawingContext context)
	{
		if (_contentGeometry.Bounds.Height >= 2.0d)
		{
			context.DrawGeometry(NetlistTheme.FillBrush, NetlistTheme.BorderPen, _contentGeometry);
		}
	}

	protected override void UpdateScale(double newScale)
	{
		base.UpdateScale(newScale);
	}

	protected override void RegenerateDrawnElements(double newScale)
	{
		if (!this.IsVisible)
		{
			return;
		}
		
		_contentGeometry.Transform = new ScaleTransform(newScale, newScale);
	}

	public override void ToSVG(FileStream svgFileStream, bool isTop, double offsetX, double offsetY, double width,
		double height)
	{
		double invariantScale = 1.0d / Scale;
		double baseX = offsetX + X * invariantScale;
		double baseY = offsetY + Y * invariantScale;
		StringBuilder svgStringBuilder = new();

		if (_contentGeometry is PolylineGeometry polylineGeometry)
		{
			svgStringBuilder.Append("<path d=\"M");
			
			bool first = true;

			foreach (Point point in polylineGeometry.Points)
			{
				if (!first)
				{
					svgStringBuilder.Append(" ");
				}
				
				svgStringBuilder.Append($"{baseX + point.X} {baseY + point.Y}");
				
				first = false;
			}

			svgStringBuilder.Append($"Z\" stroke=\"{NetlistTheme.BorderColor.ToString().ToLower()}\" stroke-width=\"{NetlistTheme.BorderThickness}\" fill=\"{NetlistTheme.FillColor.ToString().ToLower()}\" style=\"fill:#{Convert.ToString(NetlistTheme.FillColor.R, 16)}{Convert.ToString(NetlistTheme.FillColor.G, 16)}{Convert.ToString(NetlistTheme.FillColor.B, 16)};fill-opacity:{NetlistTheme.FillColor.A / 256.0d}\"/>\n");
		} else if (_contentGeometry is GeometryGroup geometryGroup)
		{
			foreach (Geometry geometry in geometryGroup.Children)
			{
				if (geometry is RectangleGeometry rectangleGeometry)
				{
					svgStringBuilder.Append(
						$"<rect x=\"{baseX + rectangleGeometry.Bounds.X * invariantScale - 0.5d * NetlistTheme.BorderThickness}\" y=\"{baseY + rectangleGeometry.Bounds.Y * invariantScale + 0.5d * NetlistTheme.BorderThickness}\" width=\"{rectangleGeometry.Bounds.Width * invariantScale - NetlistTheme.BorderThickness}\" height=\"{rectangleGeometry.Bounds.Height * invariantScale - NetlistTheme.BorderThickness}\" stroke=\"{NetlistTheme.BorderColor.ToString().ToLower()}\" stroke-width=\"{NetlistTheme.BorderThickness}\" fill=\"{NetlistTheme.FillColor.ToString().ToLower()}\" style=\"fill:#{Convert.ToString(NetlistTheme.FillColor.R, 16)}{Convert.ToString(NetlistTheme.FillColor.G, 16)}{Convert.ToString(NetlistTheme.FillColor.B, 16)};fill-opacity:{NetlistTheme.FillColor.A / 256.0d}\"/>\n");
				} else if (geometry is EllipseGeometry ellipseGeometry)
				{
					svgStringBuilder.Append($"<ellipse cx=\"{baseX + ellipseGeometry.Bounds.Center.X * invariantScale}\" cy=\"{baseY + ellipseGeometry.Bounds.Center.Y * invariantScale}\" rx=\"{ellipseGeometry.Bounds.Width * 0.5d * invariantScale}\" ry=\"{ellipseGeometry.Bounds.Height * 0.5d * invariantScale}\" stroke=\"{NetlistTheme.BorderColor.ToString().ToLower()}\" stroke-width=\"{NetlistTheme.BorderThickness}\" fill=\"{NetlistTheme.FillColor.ToString().ToLower()}\" style=\"fill:#{Convert.ToString(NetlistTheme.FillColor.R, 16)}{Convert.ToString(NetlistTheme.FillColor.G, 16)}{Convert.ToString(NetlistTheme.FillColor.B, 16)};fill-opacity:{NetlistTheme.FillColor.A / 256.0d}\"/>\n");
				}
			}
		}
		else
		{
			return;
		}
		
		var svgBytes = new UTF8Encoding(true).GetBytes(svgStringBuilder.ToString());
		
		svgFileStream.Write(svgBytes);
	}

	#endregion
}