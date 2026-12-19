using ACadSharp.Attributes;
using ACadSharp.Classes;
using ACadSharp.Entities;
using CSMath;

namespace ACadSharp.Objects;

/// <summary>
/// Represents the context data of a radial dimension (<see cref="DimensionRadius"/>) in a specific annotation scale.
/// </summary>
/// <remarks>
/// Read from DWG files only. The DWG and DXF writers leave it out.
/// </remarks>
[DxfName(DxfFileToken.RadialDimensionObjectContextData)]
[DxfSubClass(DxfSubclassMarker.RadialDimensionObjectContextData)]
public class RadialDimensionObjectContextData : DimensionObjectContextData, IDxfClassDefined
{
	/// <summary>
	/// Point on the arc in this scale.
	/// </summary>
	[DxfCodeValue(11, 21, 31)]
	public XYZ FirstArcPoint { get; set; }

	/// <inheritdoc/>
	public override string ObjectName => DxfFileToken.RadialDimensionObjectContextData;

	/// <inheritdoc/>
	public override string SubclassMarker => DxfSubclassMarker.RadialDimensionObjectContextData;

	/// <inheritdoc/>
	public DxfClass GetDxfClass()
	{
		return new DxfClass
		{
			CppClassName = DxfSubclassMarker.RadialDimensionObjectContextData,
			DwgVersion = ACadVersion.AC1021,
			DxfName = DxfFileToken.RadialDimensionObjectContextData,
			ItemClassId = 499,
			MaintenanceVersion = 0,
			ProxyFlags = ProxyFlags.EraseAllowed | ProxyFlags.CloningAllowed | ProxyFlags.DisablesProxyWarningDialog,
			WasZombie = false,
		};
	}
}
