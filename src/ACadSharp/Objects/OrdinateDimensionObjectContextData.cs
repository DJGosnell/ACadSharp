using ACadSharp.Attributes;
using ACadSharp.Classes;
using ACadSharp.Entities;
using CSMath;

namespace ACadSharp.Objects;

/// <summary>
/// Represents the context data of an ordinate dimension (<see cref="DimensionOrdinate"/>) in a specific annotation scale.
/// </summary>
/// <remarks>
/// Read from DWG files only. The DWG and DXF writers leave it out.
/// </remarks>
[DxfName(DxfFileToken.OrdinateDimensionObjectContextData)]
[DxfSubClass(DxfSubclassMarker.OrdinateDimensionObjectContextData)]
public class OrdinateDimensionObjectContextData : DimensionObjectContextData, IDxfClassDefined
{
	/// <summary>
	/// Feature location in this scale.
	/// </summary>
	[DxfCodeValue(11, 21, 31)]
	public XYZ FeatureLocation { get; set; }

	/// <summary>
	/// End point of the leader in this scale.
	/// </summary>
	[DxfCodeValue(12, 22, 32)]
	public XYZ LeaderEndpoint { get; set; }

	/// <inheritdoc/>
	public override string ObjectName => DxfFileToken.OrdinateDimensionObjectContextData;

	/// <inheritdoc/>
	public override string SubclassMarker => DxfSubclassMarker.OrdinateDimensionObjectContextData;

	/// <inheritdoc/>
	public DxfClass GetDxfClass()
	{
		return new DxfClass
		{
			CppClassName = DxfSubclassMarker.OrdinateDimensionObjectContextData,
			DwgVersion = ACadVersion.AC1021,
			DxfName = DxfFileToken.OrdinateDimensionObjectContextData,
			ItemClassId = 499,
			MaintenanceVersion = 0,
			ProxyFlags = ProxyFlags.EraseAllowed | ProxyFlags.CloningAllowed | ProxyFlags.DisablesProxyWarningDialog,
			WasZombie = false,
		};
	}
}
