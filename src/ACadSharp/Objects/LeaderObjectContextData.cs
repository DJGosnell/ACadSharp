using ACadSharp.Attributes;
using ACadSharp.Classes;
using ACadSharp.Entities;
using CSMath;
using System.Collections.Generic;

namespace ACadSharp.Objects;

/// <summary>
/// Represents the context data of a <see cref="Leader"/> in a specific annotation scale.
/// </summary>
/// <remarks>
/// Read from DWG files only. The DWG and DXF writers leave it out.
/// </remarks>
[DxfName(DxfFileToken.LeaderObjectContextData)]
[DxfSubClass(DxfSubclassMarker.AnnotScaleObjectContextData)]
public class LeaderObjectContextData : AnnotScaleObjectContextData, IDxfClassDefined
{
	/// <summary>
	/// Offset of the annotation insertion point in this scale.
	/// </summary>
	[DxfCodeValue(12, 22, 32)]
	public XYZ AnnotationOffset { get; set; }

	/// <summary>
	/// Projection of the leader end point in this scale.
	/// </summary>
	[DxfCodeValue(13, 23, 33)]
	public XYZ EndPointProjection { get; set; }

	/// <summary>
	/// Gets or sets a value indicating whether the hookline points in the direction of <see cref="HorizontalDirection"/>.
	/// </summary>
	[DxfCodeValue(290)]
	public bool HookLineOnXDirection { get; set; }

	/// <summary>
	/// Horizontal direction of the leader.
	/// </summary>
	[DxfCodeValue(11, 21, 31)]
	public XYZ HorizontalDirection { get; set; } = XYZ.AxisX;

	/// <inheritdoc/>
	public override string ObjectName => DxfFileToken.LeaderObjectContextData;

	/// <summary>
	/// Vertices of the leader in this scale, in world coordinates.
	/// </summary>
	[DxfCodeValue(DxfReferenceType.Count, 70)]
	[DxfCollectionCodeValue(10, 20, 30)]
	public List<XYZ> Vertices { get; private set; } = new List<XYZ>();

	/// <inheritdoc/>
	public override CadObject Clone()
	{
		LeaderObjectContextData clone = (LeaderObjectContextData)base.Clone();

		clone.Vertices = new List<XYZ>(this.Vertices);

		return clone;
	}

	/// <inheritdoc/>
	public DxfClass GetDxfClass()
	{
		return new DxfClass
		{
			CppClassName = DxfSubclassMarker.LeaderObjectContextData,
			DwgVersion = ACadVersion.AC1021,
			DxfName = DxfFileToken.LeaderObjectContextData,
			ItemClassId = 499,
			MaintenanceVersion = 0,
			ProxyFlags = ProxyFlags.EraseAllowed | ProxyFlags.CloningAllowed | ProxyFlags.DisablesProxyWarningDialog,
			WasZombie = false,
		};
	}
}
