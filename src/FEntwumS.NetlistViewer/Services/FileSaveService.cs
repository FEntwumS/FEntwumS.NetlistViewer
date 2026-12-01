using Avalonia.Controls;
using Avalonia.Platform.Storage;
using FEntwumS.Common.Controls;
using FEntwumS.Common.Interfaces;
using FEntwumS.Common.Services;
using Microsoft.Extensions.Logging;
using OneWare.Essentials.Helpers;
using OneWare.Essentials.Services;

namespace FEntwumS.NetlistViewer.Services;

public class FileSaveService : IFileSaveService
{
	private ILogger _logger;

	public FileSaveService()
	{
		this._logger = ServiceManager.GetService<ILogger>();
	}

	public async Task SaveToSVGAsync(GraphEntityNodeControl graphNodeControl)
	{
		// Get the toplevel visual
		if (TopLevel.GetTopLevel(graphNodeControl) is not { } toplevelVisual)
		{
			_logger.Error("The root visual could not be found; Aborting...");
			return;
		}
		
		_logger.LogInformation("Opening file dialog");
		
		// Get the save file path through the file picker
		var path = await StorageProviderHelper.SelectSaveFileAsync(toplevelVisual,
			"Export netlist to SVG",
			null,
			".svg",
			"netlist.svg",
			true,
			new FilePickerFileType("SVG Image") {Patterns = ["*.svg"]});

		if (path == null)
		{
			_logger.LogInformation("No path was selected; Cancelling...");
			
			return;
		}
		
		_logger.LogInformation($"Save file path set to {path}");

		try
		{
			_logger.LogInformation("Opening save file...");
			var file = File.Open(path, FileMode.Create, FileAccess.Write, FileShare.ReadWrite);
			
			_logger.LogInformation("Save file is open for writing...");
			
			// Actually write SVG
			graphNodeControl.ToSVG(file, true, 0.0d, 0.0d, 100.0d, 100.0d);
			
			file.Close();
			
			_logger.LogInformation("File closed");
		}
		catch (Exception exception)
		{
			_logger.Error(exception.Message,  exception);
		}
	}
}