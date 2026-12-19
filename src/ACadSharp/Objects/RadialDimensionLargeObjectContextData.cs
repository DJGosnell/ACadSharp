using ACadSharp.Attributes;
using ACadSharp.Classes;
using ACadSharp.Entities;
using CSMath;

namespace ACadSharp.Objects;

/// <summary>
/// Represents the context data of a jogged radius dimension (<see cref="DimensionRadius"/> with a jog) in a specific annotation scale.
/// </summary>
/// <remarks>
/// Read from DWG files only. The DWG and DXF writers leave it out.
/// </remarks>
[DxfName(DxfFileToken.RadialDimensionLargeObjectContextData)]
[DxfSubClass(DxfSubclassMarker.RadialDimensionLargeObjectContextData)]
public class RadialDimensionLargeObjectContextData : DimensionObjectContextData, IDxfClassDefined
{
	/// <summary>
	/// Point on the arc in this scale.
	/// </summary>
	[DxfCodeValue(11, 21, 31)]
	public XYZ FirstArcPoint { get; set; }

	/// <summary>
	/// Jog point in this scale.
	/// </summary>
	[DxfCodeValue(13, 23, 33)]
	public XYZ JogPoint { get; set; }

	/// <inheritdoc/>
	public override string ObjectName => DxfFileToken.RadialDimensionLargeObjectContextData;

	/// <summary>
	/// Override center in this scale.
	/// </summary>
	[DxfCodeValue(12, 22, 32)]
	public XYZ OverrideCenter { get; set; }

	/// <inheritdoc/>
	public override string SubclassMarker => DxfSubclassMarker.RadialDimensionLargeObjectContextData;

	/// <inheritdoc/>
	public DxfClass GetDxfClass()
	{
		return new DxfClass
		{
			CppClassName = DxfSubclassMarker.RadialDimensionLargeObjectContextData,
			DwgVersion = ACadVersion.AC1021,
			DxfName = DxfFileToken.RadialDimensionLargeObjectContextData,
			ItemClassId = 499,
			MaintenanceVersion = 0,
			ProxyFlags = ProxyFlags.EraseAllowed | ProxyFlags.CloningAllowed | ProxyFlags.DisablesProxyWarningDialog,
			WasZombie = false,
		};
	}
}
