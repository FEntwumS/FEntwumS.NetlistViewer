using FEntwumS.Common.Controls;

namespace FEntwumS.Common.Interfaces;

public interface IFileSaveService
{
	public Task SaveToSVGAsync(GraphEntityNodeControl graphNodeControl);
}