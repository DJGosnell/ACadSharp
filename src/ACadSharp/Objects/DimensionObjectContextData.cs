using ACadSharp.Attributes;
using ACadSharp.Entities;
using ACadSharp.Tables;
using CSMath;

namespace ACadSharp.Objects;

/// <summary>
/// Base class of the context data of a <see cref="Dimension"/> in a specific annotation scale.
/// </summary>
/// <remarks>
/// Read from DWG files only. The DWG and DXF writers leave it out.
/// </remarks>
[DxfSubClass(DxfSubclassMarker.DimensionObjectContextData)]
public abstract class DimensionObjectContextData : AnnotScaleObjectContextData
{
	/// <summary>
	/// Block with the geometry of the dimension in this scale.
	/// </summary>
	[DxfCodeValue(DxfReferenceType.Name, 2)]
	public BlockRecord Block { get; set; }

	/// <summary>
	/// Gets or sets a value indicating whether the first arrow is flipped.
	/// </summary>
	[DxfCodeValue(297)]
	public bool FlipFirstArrow { get; set; }

	/// <summary>
	/// Gets or sets a value indicating whether the second arrow is flipped.
	/// </summary>
	[DxfCodeValue(296)]
	public bool FlipSecondArrow { get; set; }

	/// <summary>
	/// Gets or sets a value indicating whether the second arrow is drawn.
	/// </summary>
	[DxfCodeValue(295)]
	public bool HasSecondArrow { get; set; }

	/// <summary>
	/// Gets or sets a value indicating whether <see cref="TextLocation"/> is the default text position.
	/// </summary>
	[DxfCodeValue(294)]
	public bool IsDefaultTextLocation { get; set; }

	/// <summary>
	/// Override code of the dimension variables in this scale.
	/// </summary>
	[DxfCodeValue(280)]
	public byte OverrideCode { get; set; }

	/// <summary>
	/// DIMATFIT flag in this scale.
	/// </summary>
	[DxfCodeValue(70)]
	public bool TextArrowFit { get; set; }

	/// <summary>
	/// DIMTIX: text placed inside the extension lines in this scale.
	/// </summary>
	[DxfCodeValue(292)]
	public bool TextInside { get; set; }

	/// <summary>
	/// Text location (middle point of the text) in this scale.
	/// </summary>
	[DxfCodeValue(10, 20)]
	public XY TextLocation { get; set; }

	/// <summary>
	/// DIMTMOVE flag in this scale.
	/// </summary>
	[DxfCodeValue(71)]
	public bool TextMovement { get; set; }

	/// <summary>
	/// DIMTOFL: dimension line drawn between the extension lines in this scale.
	/// </summary>
	[DxfCodeValue(298)]
	public bool TextOutsideLine { get; set; }

	/// <summary>
	/// Rotation of the text, in radians.
	/// </summary>
	[DxfCodeValue(DxfReferenceType.IsAngle, 140)]
	public double TextRotation { get; set; }

	/// <summary>
	/// DIMOSXD flag in this scale.
	/// </summary>
	[DxfCodeValue(291)]
	public bool SuppressOutsideExtension { get; set; }

	/// <summary>
	/// Unknown flag stored in the DXF code 293.
	/// </summary>
	[DxfCodeValue(293)]
	public bool Value293 { get; set; }

	/// <inheritdoc/>
	public override string SubclassMarker => DxfSubclassMarker.DimensionObjectContextData;
}
