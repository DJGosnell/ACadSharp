using ACadSharp.Attributes;
using ACadSharp.Classes;
using ACadSharp.Entities;
using CSMath;
using System.Collections.Generic;

namespace ACadSharp.Objects;

/// <summary>
/// Represents the context data of an <see cref="MText"/> in a specific annotation scale.
/// </summary>
/// <remarks>
/// Read from DWG files only. The DWG and DXF writers leave it out.
/// </remarks>
[DxfName(DxfFileToken.MTextObjectContextData)]
[DxfSubClass(DxfSubclassMarker.AnnotScaleObjectContextData)]
public class MTextObjectContextData : AnnotScaleObjectContextData, IDxfClassDefined
{
	/// <summary>
	/// Attachment point of the text relative to <see cref="InsertPoint"/>.
	/// </summary>
	[DxfCodeValue(70)]
	public AttachmentPointType AttachmentPoint { get; set; } = AttachmentPointType.TopLeft;

	/// <summary>
	/// Gets or sets a value indicating whether the column height is automatic.
	/// </summary>
	[DxfCodeValue(73)]
	public bool ColumnAutoHeight { get; set; }

	/// <summary>
	/// Number of columns, as stored in the file.
	/// </summary>
	[DxfCodeValue(72)]
	public int ColumnCount { get; set; }

	/// <summary>
	/// Gets or sets a value indicating whether the column flow is reversed.
	/// </summary>
	[DxfCodeValue(74)]
	public bool ColumnFlowReversed { get; set; }

	/// <summary>
	/// Gutter between columns.
	/// </summary>
	[DxfCodeValue(45)]
	public double ColumnGutter { get; set; }

	/// <summary>
	/// Column heights; stored only for dynamic columns without automatic height.
	/// </summary>
	[DxfCodeValue(46)]
	public List<double> ColumnHeights { get; private set; } = new List<double>();

	/// <summary>
	/// Column type.
	/// </summary>
	[DxfCodeValue(71)]
	public ColumnType ColumnType { get; set; } = ColumnType.NoColumns;

	/// <summary>
	/// Width of a column.
	/// </summary>
	[DxfCodeValue(44)]
	public double ColumnWidth { get; set; }

	/// <summary>
	/// Direction of the text (X axis), in world coordinates.
	/// </summary>
	[DxfCodeValue(10, 20, 30)]
	public XYZ Direction { get; set; } = XYZ.AxisX;

	/// <summary>
	/// Height of the text extents in this scale.
	/// </summary>
	[DxfCodeValue(43)]
	public double ExtentsHeight { get; set; }

	/// <summary>
	/// Width of the text extents in this scale.
	/// </summary>
	[DxfCodeValue(42)]
	public double ExtentsWidth { get; set; }

	/// <summary>
	/// Insertion point of the text in this scale, in world coordinates.
	/// </summary>
	[DxfCodeValue(11, 21, 31)]
	public XYZ InsertPoint { get; set; }

	/// <inheritdoc/>
	public override string ObjectName => DxfFileToken.MTextObjectContextData;

	/// <summary>
	/// Height of the reference rectangle in this scale.
	/// </summary>
	[DxfCodeValue(41)]
	public double RectangleHeight { get; set; }

	/// <summary>
	/// Width of the reference rectangle in this scale.
	/// </summary>
	[DxfCodeValue(40)]
	public double RectangleWidth { get; set; }

	/// <inheritdoc/>
	public override CadObject Clone()
	{
		MTextObjectContextData clone = (MTextObjectContextData)base.Clone();

		clone.ColumnHeights = new List<double>(this.ColumnHeights);

		return clone;
	}

	/// <inheritdoc/>
	public DxfClass GetDxfClass()
	{
		return new DxfClass
		{
			CppClassName = DxfSubclassMarker.MTextObjectContextData,
			DwgVersion = ACadVersion.AC1021,
			DxfName = DxfFileToken.MTextObjectContextData,
			ItemClassId = 499,
			MaintenanceVersion = 0,
			ProxyFlags = ProxyFlags.EraseAllowed | ProxyFlags.CloningAllowed | ProxyFlags.DisablesProxyWarningDialog,
			WasZombie = false,
		};
	}
}
