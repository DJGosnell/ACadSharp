using ACadSharp.Attributes;
using ACadSharp.Classes;
using ACadSharp.Entities;
using CSMath;

namespace ACadSharp.Objects;

/// <summary>
/// Represents the context data of a <see cref="TextEntity"/> in a specific annotation scale.
/// </summary>
/// <remarks>
/// Read from DWG files only. The DWG and DXF writers leave it out.
/// </remarks>
[DxfName(DxfFileToken.TextObjectContextData)]
[DxfSubClass(DxfSubclassMarker.AnnotScaleObjectContextData)]
public class TextObjectContextData : AnnotScaleObjectContextData, IDxfClassDefined
{
	/// <summary>
	/// Second alignment point of the text in this scale.
	/// </summary>
	[DxfCodeValue(11, 21)]
	public XY AlignmentPoint { get; set; }

	/// <summary>
	/// Horizontal alignment of the text.
	/// </summary>
	[DxfCodeValue(70)]
	public TextHorizontalAlignment HorizontalAlignment { get; set; }

	/// <summary>
	/// First alignment point (insertion point) of the text in this scale.
	/// </summary>
	[DxfCodeValue(10, 20)]
	public XY InsertPoint { get; set; }

	/// <inheritdoc/>
	public override string ObjectName => DxfFileToken.TextObjectContextData;

	/// <summary>
	/// Rotation angle of the text, in radians.
	/// </summary>
	[DxfCodeValue(DxfReferenceType.IsAngle, 50)]
	public double Rotation { get; set; }

	/// <inheritdoc/>
	public DxfClass GetDxfClass()
	{
		return new DxfClass
		{
			CppClassName = DxfSubclassMarker.TextObjectContextData,
			DwgVersion = ACadVersion.AC1021,
			DxfName = DxfFileToken.TextObjectContextData,
			ItemClassId = 499,
			MaintenanceVersion = 0,
			ProxyFlags = ProxyFlags.EraseAllowed | ProxyFlags.CloningAllowed | ProxyFlags.DisablesProxyWarningDialog,
			WasZombie = false,
		};
	}
}
