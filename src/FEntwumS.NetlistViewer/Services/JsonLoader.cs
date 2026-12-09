using System.Text.Json.Nodes;
using Avalonia;
using FEntwumS.Common.Builders;
using FEntwumS.Common.Controls;
using FEntwumS.Common.Interfaces;
using FEntwumS.Common.Services;
using FEntwumS.Common.Types;
using FEntwumS.NetlistViewer.Helpers;
using Microsoft.Extensions.Logging;
using OneWare.Essentials.Services;

namespace FEntwumS.NetlistViewer.Services;

public class JsonLoader : IJsonLoader
{

	public double MaxWidth { get; set; }
	public double MaxHeight { get; set; }

	private long NodeCnt { get; set; }
	private long EdgeCnt { get; set; }
	private long JunctionCnt { get; set; }
	private long LabelCnt { get; set; }
	private long PortCnt { get; set; }
	private long BendCnt { get; set; }
	private long CharCnt { get; set; }
	private readonly ILogger _logger;
	
	private DRect? ClickedElementRect { get; set; }
	private DRect? ClickedElementParentRect { get; set; }
	private readonly IViewportDimensionService? _viewportDimensionService;

	public JsonLoader()
	{
		_viewportDimensionService = ServiceManager.GetViewportDimensionService();
		_logger = ServiceManager.GetService<ILogger>();
	}

	public (GraphNodeControl, GraphNodeControl?) ParseJson(double xRef, double yRef,
		Stream netlistStream, UInt64 netlistId, string clickedElementPath = "")
	{
		JsonNode? netlistRootNode = JsonNode.Parse(netlistStream);
		GraphNodeControl? clickedNode = null;
		string clickedElementParentPath = string.Empty;

		if (clickedElementPath == null)
		{
			clickedElementPath = string.Empty;
		}

		var clickedElementPathSplit = clickedElementPath.Split(' ');

		if (clickedElementPathSplit.Length < 2)
		{
			clickedElementParentPath = string.Empty;
		}
		else
		{
			clickedElementParentPath = string.Join(" ", clickedElementPathSplit, 0, clickedElementPathSplit.Length - 1);
		}

		_logger.Log("Start loading elements");
		_logger.Log("====");

		NodeCnt = 0;
		LabelCnt = 0;
		PortCnt = 0;
		BendCnt = 0;
		EdgeCnt = 0;
		JunctionCnt = 0;
		CharCnt = 0;

		MaxWidth = 0;
		MaxHeight = 0;

		double rootwidth = 0.0d, rootheight = 0.0d;

		if (netlistRootNode is not null)
		{
			if (netlistRootNode.AsObject().ContainsKey("width"))
			{
				rootwidth = netlistRootNode["width"]!.GetValue<double>();
			}

			if (netlistRootNode.AsObject().ContainsKey("height"))
			{
				rootheight = netlistRootNode["height"]!.GetValue<double>();
			}
		}

		var rootNode = GenericGraphElementBuilder<GraphRootNodeControl>.Create()
			.WithX(0.0d)
			.WithY(0.0d)
			.WithWidth(rootwidth)
			.WithHeight(rootheight)
			.WithZIndex(0)
			.Build();

		if (netlistRootNode is null) return (rootNode, clickedNode);

		var (clickedNodeCandidate, clickedNodeParentCandidate) = CreateNode(netlistRootNode, rootNode, xRef, yRef, 0, clickedElementPath, clickedElementParentPath);

		if (clickedNodeCandidate is not null && clickedNodeCandidate.Items
			    .Any(c => c is GraphNodeControl))
		{
			clickedNode = clickedNodeCandidate;
		}
		else
		{
			clickedNode = clickedNodeParentCandidate;
		}

		// check for clicked elements
		// TODO was anything clicked????
		// if (_viewportDimensionService.getCurrentElementCount(netlistId) == 0)
		// {
		// 	_viewportDimensionService.SetZoomElementDimensions(netlistId,
		// 		new DRect(0, 0, MaxWidth, MaxHeight, 0, null));
		// }
		// else if (items.Count > _viewportDimensionService.getCurrentElementCount(netlistId))
		// {
		// 	// expansion
		//
		// 	_viewportDimensionService.SetZoomElementDimensions(netlistId, ClickedElementRect);
		// }
		// else
		// {
		// 	// collapse
		//
		// 	_viewportDimensionService.SetZoomElementDimensions(netlistId, ClickedElementParentRect);
		// }
		//
		// _viewportDimensionService.SetCurrentElementCount(netlistId, items.Count);
		//
		// _viewportDimensionService.SetMaxHeight(netlistId, MaxHeight);
		// _viewportDimensionService.SetMaxWidth(netlistId, MaxWidth);


		_logger.Log("====");
		_logger.Log("All elements loaded");
		_logger.Log("Statistics:");

		// Dispose of the JSON document, as we dont need to keep it around
		netlistRootNode = new JsonObject();

		// Call the garbage collector to free dozens of MB of RAM
		// If the GC isn't called explicitly, the dead objects of the JSON file will just stay in the Gen 2 Heap
		GC.Collect();

		_logger.Log($"Number of Objects: {NodeCnt + PortCnt + EdgeCnt + JunctionCnt + LabelCnt}");
		_logger.Log("Number of nodes: " + NodeCnt);
		_logger.Log("Number of ports: " + PortCnt);
		_logger.Log("Number of edges: " + EdgeCnt);
		_logger.Log("Average number of bendpoints per edge: " + ((float)BendCnt / (float)EdgeCnt));
		_logger.Log("Number of junctions: " + JunctionCnt);
		_logger.Log("Number of labels: " + LabelCnt);
		_logger.Log("Average number of characters per label: " + ((float)CharCnt / (float)LabelCnt));
		_logger.Log("Max width: " + MaxWidth);
		_logger.Log("Max height: " + MaxHeight);

		return (rootNode, clickedNode);
	}

	public (GraphNodeControl?, GraphNodeControl?) CreateNode(JsonNode node, GraphNodeControl parent, double xRef, double yRef,
		ushort depth, string clickedElementPath, string clickedElementParentPath)
	{
		JsonArray? children = node["children"] as JsonArray;
		double x = 0;
		double y = 0;
		double nWidth = 0;
		double nHeight = 0;

		string celltype = "";
		string cellname = "";
		string path = "";
		string src = "";

		GraphNodeControl? clickedNode = null,
			clickedNodeParent = null;

		bool isScaffolding = false;

		ushort newDepth = (ushort) (depth + 1);

		JsonNode? layoutOptions = node["layoutOptions"] as JsonNode;

		if (node.AsObject().ContainsKey("x"))
		{
			x = node["x"]!.GetValue<double>();
		}

		if (node.AsObject().ContainsKey("y"))
		{
			y = node["y"]!.GetValue<double>();
		}

		if (node.AsObject().ContainsKey("width"))
		{
			nWidth = node["width"]!.GetValue<double>();
		}

		if (node.AsObject().ContainsKey("height"))
		{
			nHeight = node["height"]!.GetValue<double>();
		}

		if (layoutOptions is not null)
		{
			if (layoutOptions.AsObject().ContainsKey("celltype"))
			{
				celltype = layoutOptions["celltype"]!.GetValue<string>();
			}

			if (layoutOptions.AsObject().ContainsKey("cellname"))
			{
				cellname = layoutOptions["cellname"]!.GetValue<string>();
			}

			if (layoutOptions.AsObject().ContainsKey("location-path"))
			{
				path = layoutOptions["location-path"]!.GetValue<string>();
			}

			if (layoutOptions.AsObject().ContainsKey("src-location"))
			{
				src = layoutOptions["src-location"]!.GetValue<string>();
			}

			if (layoutOptions.AsObject().ContainsKey("scaffolding-element"))
			{
				isScaffolding = layoutOptions["scaffolding-element"]!.GetValue<string>() == "true";
			}
		}

		if (path != string.Empty)
		{
			if (path == clickedElementPath)
			{
				ClickedElementRect = new DRect(xRef + x, yRef + y, nWidth, nHeight, depth, null);
			}
			else if (path == clickedElementParentPath)
			{
				ClickedElementParentRect = new DRect(xRef + x, yRef + y, nWidth, nHeight, depth, null);
			}
		}
		else if (!string.IsNullOrEmpty(clickedElementPath) &&
		         clickedElementParentPath == string.Empty && depth == 1)
		{
			ClickedElementParentRect = new DRect(0, 0, MaxWidth, MaxHeight, depth, null);
		}

		if (xRef + x + nWidth > MaxWidth)
		{
			MaxWidth = xRef + (x + nWidth);
		}

		if (yRef + y + nHeight > MaxHeight)
		{
			MaxHeight = yRef + (y + nHeight);
		}
		
		var prevParent = parent;

		if (!string.Equals((string)node["id"]!, "root", StringComparison.Ordinal))
		{
			#if DEBUG
			
			isScaffolding = isScaffolding && !ServiceManager.GetService<ISettingsService>().GetSettingValue<bool>(FentwumSNetlistViewerSettingsHelper.ShowScaffolding);
			
			#endif
			
			if (!isScaffolding )
			{
				if (celltype == "HDL_ENTITY")
				{
					parent = (GraphNodeBuilder<GraphEntityNodeControl>.Create()
							.WithCellName(cellname)
							.WithCellType(celltype)
							.WithExpandCollapseInteractionControlIf(celltype == "HDL_ENTITY" && depth >= 2)
							.WithJumpToSourceContextMenuAction()
							.WithSaveToSVGContextMenuAction()
							.WithLocationPath(path)
							.WithX(xRef + x)
							.WithY(yRef + y)
							.WithWidth(nWidth)
							.WithHeight(nHeight)
							.WithSrclocation(src)
							.WithZIndex(depth) as GraphNodeBuilder<GraphEntityNodeControl>)
						.Build();
				}
				else
				{
					parent = (GraphNodeBuilder<GraphNodeControl>.Create()
							.WithCellName(cellname)
							.WithCellType(celltype)
							.WithExpandCollapseInteractionControlIf(celltype == "HDL_ENTITY" && depth >= 2)
							.WithJumpToSourceContextMenuAction()
							.WithLocationPath(path)
							.WithX(xRef + x)
							.WithY(yRef + y)
							.WithWidth(nWidth)
							.WithHeight(nHeight)
							.WithSrclocation(src)
							.WithZIndex(depth) as GraphNodeBuilder<GraphNodeControl>)
						.Build();
				}

				if (path != string.Empty)
				{
					if (path == clickedElementPath)
					{
						clickedNode = parent;
					}
					else if (path == clickedElementParentPath)
					{
						clickedNodeParent = parent;
					}
				}

				prevParent.Items.Add(parent);

				NodeCnt++;
			}
		}

		JsonArray? labels = node["labels"] as JsonArray;

		List<GraphLabelControl> createdlabels = new();
		
		if (labels != null)
		{
			createdlabels = CreateLabels(labels, prevParent, xRef + x, yRef + y, newDepth);
		}

		JsonArray? ports = node["ports"] as JsonArray;
		List<GraphPortControl> createdPorts = new();

		if (ports != null)
		{
			createdPorts = CreatePorts(ports, prevParent, parent, x, y, newDepth);
		}

		if (!isScaffolding && celltype == "HDL_ENTITY" && parent is GraphEntityNodeControl entityControl)
		{
			entityControl.associatedPortsAndLabels.AddRange(createdlabels);
			entityControl.associatedPortsAndLabels.AddRange(createdPorts);
		}

		JsonArray? edges = node["edges"] as JsonArray;

		if (edges != null)
		{
			if (!isScaffolding)
			{
				CreateEdges(edges, parent, 0, 0, newDepth);
			}
			else
			{
				CreateEdges(edges, parent, x, y, newDepth);
			}
		}

		if (children == null) return (clickedNode, clickedNodeParent);
		foreach (JsonNode? child in children)
		{
			if (child is not null)
			{
				var (childClickedNodeCandidate, childClickedNodeParentCandidate) = CreateNode(child, parent, 0, 0, newDepth, clickedElementPath, clickedElementParentPath);

				if (clickedNode is null && childClickedNodeCandidate is not null)
				{
					clickedNode = childClickedNodeCandidate;
				}

				if (clickedNodeParent is null && childClickedNodeParentCandidate is not null)
				{
					clickedNodeParent = childClickedNodeParentCandidate;
				}
			}
		}
		
		return (clickedNode, clickedNodeParent);
	}

	public List<GraphLabelControl> CreateLabels(JsonArray labels, GraphNodeControl parent, double xRef,
		double yRef, ushort depth)
	{
		double x = 0;
		double y = 0;
		double w = 0;
		double h = 0;
		string text = "";
		double fontSize = 10.0d;
		JsonNode? layoutOptions;
		List<GraphLabelControl> createdLabels = new();
		
		foreach (JsonNode? label in labels)
		{
			if (label is null) continue;

			x = 0;
			y = 0;
			w = 0;
			h = 0;
			text = "";
			layoutOptions = label["layoutOptions"] as JsonNode;

			if (label.AsObject().ContainsKey("x"))
			{
				x = label["x"]!.GetValue<double>();
			}

			if (label.AsObject().ContainsKey("y"))
			{
				y = label["y"]!.GetValue<double>();
			}

			if (label.AsObject().ContainsKey("width"))
			{
				w = label["width"]!.GetValue<double>();
			}

			if (label.AsObject().ContainsKey("height"))
			{
				h = label["height"]!.GetValue<double>();
			}

			if (label.AsObject().ContainsKey("text"))
			{
				text = label["text"]!.GetValue<string>();

				CharCnt += text.Length;
			}

			if (layoutOptions != null)
			{
				if (layoutOptions.AsObject().ContainsKey("font-size"))
				{
					fontSize = double.Parse(layoutOptions["font-size"]!.GetValue<string>(),
						System.Globalization.CultureInfo.InvariantCulture);
				}

				if (layoutOptions.AsObject().ContainsKey("actual-width"))
				{
					w = Convert.ToDouble(layoutOptions["actual-width"]!.GetValue<string>());
				}
			}

			if (h < 2.0d)
			{
				h = fontSize + 5;
				y -= h / 2.0d;
			}

			if (w < 0)
			{
				continue;
			}

			GraphLabelControl newLabel = (GraphLabelBuilder.Create()
					.WithContent(text)
					.WithFontSize(fontSize)
					.WithX(xRef + x)
					.WithY(yRef + y)
					.WithWidth(w)
					.WithHeight(h)
					.WithZIndex(depth) as GraphLabelBuilder)
				.Build(); 

			parent.Items.Add(newLabel);
			
			createdLabels.Add(newLabel);

			LabelCnt++;
		}

		return createdLabels;
	}

	public List<GraphPortControl> CreatePorts(JsonArray ports, GraphNodeControl parent, GraphNodeControl attachedTo, double xRef,
		double yRef, ushort depth)
	{
		double x = 0;
		double y = 0;
		double w = 0;
		double h = 0;
		bool notConnected = false;
		bool isScaffolding = false;
		PortShape portShape = PortShape.Square;
		List<GraphPortControl> createdPorts = new();

		foreach (JsonNode? port in ports)
		{
			if (port is null) continue;

			x = 0;
			y = 0;
			w = 0;
			h = 0;
			notConnected = false;
			isScaffolding = false;
			portShape = PortShape.Square;
			
			JsonArray? labels = port["labels"] as JsonArray;
			JsonNode? layoutOptions = port["layoutOptions"] as JsonNode;

			if (port.AsObject().ContainsKey("x"))
			{
				x = port["x"]!.GetValue<double>();
			}

			if (port.AsObject().ContainsKey("y"))
			{
				y = port["y"]!.GetValue<double>();
			}

			if (port.AsObject().ContainsKey("width"))
			{
				w = port["width"]!.GetValue<double>();
			}

			if (port.AsObject().ContainsKey("height"))
			{
				h = port["height"]!.GetValue<double>();
			}

			if (labels is not null)
			{
				CreateLabels(labels, attachedTo, x, y, (ushort)(depth + 1));
			}

			if (layoutOptions is not null)
			{
				if (layoutOptions.AsObject().ContainsKey("scaffolding-element"))
				{
					isScaffolding = layoutOptions["scaffolding-element"]!.GetValue<string>() == "true";
				}
				
				if (layoutOptions.AsObject().ContainsKey("not-connected"))
				{
					notConnected = layoutOptions["not-connected"]!.GetValue<string>() == "true";
				}

				if (layoutOptions.AsObject().ContainsKey("port-shape"))
				{
					string shapeString = layoutOptions["port-shape"]!.GetValue<string>();

					if (shapeString == "SQUARE")
					{
						portShape = PortShape.Square;
					} else if (shapeString == "TAG")
					{
						portShape = PortShape.Tag;
					} else if (shapeString == "CIRCLE_SQUARE")
					{
						portShape = PortShape.CircleSquare;
					} else if (shapeString == "SQUARE_CIRCLE")
					{
						portShape = PortShape.SquareCircle;
					}
				}
			}

			if (h < 1.0d)
			{
				h  = 10.0d;
			}
			
#if DEBUG
			
			isScaffolding = isScaffolding && !ServiceManager.GetService<ISettingsService>().GetSettingValue<bool>(FentwumSNetlistViewerSettingsHelper.ShowScaffolding);
			
#endif

			if (!isScaffolding)
			{
				GraphPortControl newPort = (GraphPortBuilder.Create()
						.WithPortShape(portShape)
						.WithX(xRef + x)
						.WithY(yRef + y)
						.WithWidth(w)
						.WithHeight(h)
						.WithZIndex(depth) as GraphPortBuilder)
					.Build();
				
				parent.Items.Add(newPort);
				
				createdPorts.Add(newPort);

				PortCnt++;
			}
		}
		
		return createdPorts;
	}

	public void CreateEdges(JsonArray edges, GraphNodeControl parent, double xRef,
		double yRef, ushort depth)
	{
		double x = 0;
		double y = 0;
		JsonArray? sections;
		JsonNode? start;
		JsonNode? end;
		JsonArray? bendpoints;
		Point cPoint = new Point();
		Point ePoint = new Point();
		JsonNode? layoutOptions;
		string locationpath;
		string src;
		string signalname;
		int indexInSignal;
		string signaltype;
		bool noTip = false;
		JunctionShape junctionShape = JunctionShape.Circle;
		bool isScaffolding = false;

		foreach (JsonNode? edge in edges)
		{
			if (edge is null) continue;

			locationpath = "";
			src = "";
			signalname = "";
			indexInSignal = 0;
			signaltype = "";
			noTip = false;
			junctionShape = JunctionShape.Circle;
			isScaffolding = false;

			sections = edge["sections"] as JsonArray;

			if (sections == null)
			{
				continue;
			}

			foreach (JsonNode? section in sections)
			{
				if (section is null) continue;

				start = section["startPoint"];
				end = section["endPoint"];
				bendpoints = section["bendPoints"] as JsonArray;
				List<Point> pointList = new List<Point>();
				layoutOptions = edge["layoutOptions"] as JsonNode;
				
				if (layoutOptions is not null)
				{
					if (layoutOptions.AsObject().ContainsKey("src-location"))
					{
						src = layoutOptions["src-location"]!.GetValue<string>();
					}

					if (layoutOptions.AsObject().ContainsKey("location-path"))
					{
						locationpath = layoutOptions["location-path"]!.GetValue<string>();
					}

					if (layoutOptions.AsObject().ContainsKey("signalname"))
					{
						signalname = layoutOptions["signalname"]!.GetValue<string>();
					}

					if (layoutOptions.AsObject().ContainsKey("index-in-signal"))
					{
						// GetValue<int>() somehow does not (always?) work with negative integers
						// Therefore this construct is used
						indexInSignal = Convert.ToInt32(layoutOptions["index-in-signal"]!.GetValue<string>());
					}

					if (layoutOptions.AsObject().ContainsKey("signaltype"))
					{
						signaltype = layoutOptions["signaltype"]!.GetValue<string>();
					}

					if (layoutOptions.AsObject().ContainsKey("no-tip"))
					{
						noTip = layoutOptions["no-tip"]!.GetValue<string>() == "true";
					}
					
					if (layoutOptions.AsObject().ContainsKey("scaffolding-element"))
					{
						isScaffolding = layoutOptions["scaffolding-element"]!.GetValue<string>() == "true";
					}

					if (layoutOptions.AsObject().ContainsKey("junction-shape"))
					{
						string shapeString = layoutOptions["junction-shape"]!.GetValue<string>();

						if (shapeString == "CIRCLE")
						{
							junctionShape = JunctionShape.Circle;
						} else if (shapeString == "SQUARE")
						{
							junctionShape = JunctionShape.Square;
						}  else if (shapeString == "DIAMOND")
						{
							junctionShape = JunctionShape.Diamond;
						} else if (shapeString == "TRIANGLE_LEFT")
						{
							junctionShape = JunctionShape.TriangleLeft;
						} else if (shapeString == "TRIANGLE_RIGHT")
						{
							junctionShape = JunctionShape.TriangleRight;
						}
					}
				}

				// Move to start
				if (start != null)
				{
					if (start.AsObject().ContainsKey("x"))
					{
						x = start["x"]!.GetValue<double>();
					}

					if (start.AsObject().ContainsKey("y"))
					{
						y = start["y"]!.GetValue<double>();
					}

					cPoint = new Point(x, y);

					pointList.Add(cPoint);
				}

				// Add bends
				if (bendpoints != null)
				{
					foreach (JsonNode? bend in bendpoints)
					{
						if (bend is null) continue;

						x = 0;
						y = 0;

						if (bend.AsObject().ContainsKey("x"))
						{
							x = bend["x"]!.GetValue<double>();
						}

						if (bend.AsObject().ContainsKey("y"))
						{
							y = bend["y"]!.GetValue<double>();
						}

						cPoint = new Point(x, y);

						pointList.Add(cPoint);

						BendCnt++;
					}
				}

				// Add end
				if (end != null)
				{
					x = 0;
					y = 0;

					if (end.AsObject().ContainsKey("x"))
					{
						x = end["x"]!.GetValue<double>();
					}

					if (end.AsObject().ContainsKey("y"))
					{
						y = end["y"]!.GetValue<double>();
					}

					ePoint = new Point(x, y);

					pointList.Add(ePoint);
				}

				if (!noTip)
				{
					// Create arrow tip
					double xDir = cPoint.X - ePoint.X;
					double yDir = cPoint.Y - ePoint.Y;

					double mag = Math.Sqrt(xDir * xDir + yDir * yDir);

					xDir /= mag;
					yDir /= mag;

					xDir *= 7;
					yDir *= 7;

					// Angle of 30 degrees
					double xUp = 0.86 * xDir - (0.5) * yDir;
					double yUp = (0.5) * xDir + 0.86 * yDir;
					double xDown = (-0.86) * xDir - (0.5) * yDir;
					double yDown = (0.5) * xDir + (-0.86) * yDir;

					Point upPoint = new Point(ePoint.X + xUp, ePoint.Y + yUp);
					Point downPoint = new Point(ePoint.X - xDown, ePoint.Y - yDown);

					pointList.Add(upPoint);
					pointList.Add(ePoint);
					pointList.Add(downPoint);

					BendCnt += 3;
				}
				
#if DEBUG
			
				isScaffolding = isScaffolding && !ServiceManager.GetService<ISettingsService>().GetSettingValue<bool>(FentwumSNetlistViewerSettingsHelper.ShowScaffolding);
			
#endif

				if (!isScaffolding)
				{
					parent.Items.Add((GraphEdgeBuilder.Create()
							.WithIsThick(signaltype == "BUNDLED" || signaltype == "BUNDLED_CONSTANT")
							.WithPoints(pointList)
							.WithX(xRef)
							.WithY(yRef)
							.WithWidth(1000)
							.WithHeight(1000)
							.WithZIndex(depth) as GraphEdgeBuilder)
						.Build());

					EdgeCnt++;
				}
			}

			if (edge["labels"] is JsonArray labels)
			{
				CreateLabels(labels, parent, xRef, yRef, (ushort)(depth + 1));
			}

			JsonArray? junctionPoints = edge["junctionPoints"] as JsonArray;

			if (junctionPoints is not null)
			{
				CreateJunctionPoints(junctionPoints, parent, xRef, yRef, (ushort)(depth + 1), junctionShape);
			}
		}
	}

	public void CreateJunctionPoints(JsonArray junctionPoints, GraphNodeControl parent,
		double xRef, double yRef, ushort depth, JunctionShape junctionShape)
	{
		double x = 0;
		double y = 0;
		foreach (JsonNode? junctionPoint in junctionPoints)
		{
			if (junctionPoint is null) continue;

			x = 0;
			y = 0;

			if (junctionPoint.AsObject().ContainsKey("x"))
			{
				x = junctionPoint["x"]!.GetValue<double>();
			}

			if (junctionPoint.AsObject().ContainsKey("y"))
			{
				y = junctionPoint["y"]!.GetValue<double>();
			}

			// Add offset to move junction point to line center
			// offset is the radius of the junction point symbol
			// x -= 3;
			// y -= 3;

			parent.Items.Add((GraphJunctionBuilder.Create()
				.WithJunctionShape(junctionShape)
				.WithX(xRef + x)
				.WithY(yRef + y)
				.WithWidth(7.5d)
				.WithHeight(7.5d)
				.WithZIndex(depth) as GraphJunctionBuilder)
				.Build()
				);

			JunctionCnt++;
		}
	}

	public double GetMaxWidth()
	{
		_logger.Log("Maxwidth: " + MaxWidth);
		return MaxWidth;
	}

	public double GetMaxHeight()
	{
		_logger.Log("Maxheight: " + MaxHeight);
		return MaxHeight;
	}
}