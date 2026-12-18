using ACadSharp.Entities;
using ACadSharp.Types;

namespace ACadSharp.Tables;

/// <summary>
/// The layer properties that one viewport overrides for one <see cref="Layer"/> (VP Color, VP Linetype,
/// VP Lineweight and VP Transparency in AutoCAD).
/// </summary>
/// <remarks>
/// A property that is <see langword="null"/> is not overridden: the viewport uses the layer's own value.
/// See <see cref="Layer.GetViewportOverride(Viewport)"/> and <see cref="Layer.SetViewportOverride(LayerViewportOverride)"/>.
/// </remarks>
public class LayerViewportOverride
{
	/// <summary>
	/// Color used by the layer in the viewport; an indexed (1-255) or a true color.
	/// </summary>
	public Color? Color { get; set; }

	/// <summary>
	/// Gets a value indicating whether no property is overridden.
	/// </summary>
	public bool IsEmpty
	{
		get
		{
			return this.Color == null
				&& this.LineType == null
				&& this.LineWeight == null
				&& this.Transparency == null;
		}
	}

	/// <summary>
	/// Line type used by the layer in the viewport.
	/// </summary>
	/// <remarks>
	/// The line type must belong to the same document as the layer, otherwise it is written as a null reference.
	/// </remarks>
	public LineType LineType { get; set; }

	/// <summary>
	/// Line weight used by the layer in the viewport.
	/// </summary>
	public LineWeightType? LineWeight { get; set; }

	/// <summary>
	/// Transparency used by the layer in the viewport.
	/// </summary>
	public Transparency? Transparency { get; set; }

	/// <summary>
	/// Viewport the override applies to.
	/// </summary>
	public Viewport Viewport { get; }

	/// <summary>
	/// Initializes a new instance of the <see cref="LayerViewportOverride"/> class with no property overridden.
	/// </summary>
	/// <param name="viewport">The viewport the override applies to.</param>
	/// <exception cref="System.ArgumentNullException"><paramref name="viewport"/> is null.</exception>
	public LayerViewportOverride(Viewport viewport)
	{
		this.Viewport = viewport ?? throw new System.ArgumentNullException(nameof(viewport));
	}
}
