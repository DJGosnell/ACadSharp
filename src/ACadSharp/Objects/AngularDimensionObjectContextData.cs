using ACadSharp.Attributes;
using ACadSharp.Classes;
using ACadSharp.Entities;
using CSMath;

namespace ACadSharp.Objects;

/// <summary>
/// Represents the context data of an angular dimension (<see cref="DimensionAngular2Line"/>) in a specific annotation scale.
/// </summary>
/// <remarks>
/// Read from DWG files only. The DWG and DXF writers leave it out.
/// </remarks>
[DxfName(DxfFileToken.AngularDimensionObjectContextData)]
[DxfSubClass(DxfSubclassMarker.AngularDimensionObjectContextData)]
public class AngularDimensionObjectContextData : DimensionObjectContextData, IDxfClassDefined
{
	/// <summary>
	/// Point on the dimension arc in this scale.
	/// </summary>
	[DxfCodeValue(11, 21, 31)]
	public XYZ ArcPoint { get; set; }

	/// <inheritdoc/>
	public override string ObjectName => DxfFileToken.AngularDimensionObjectContextData;

	/// <inheritdoc/>
	public override string SubclassMarker => DxfSubclassMarker.AngularDimensionObjectContextData;

	/// <inheritdoc/>
	public DxfClass GetDxfClass()
	{
		return new DxfClass
		{
			CppClassName = DxfSubclassMarker.AngularDimensionObjectContextData,
			DwgVersion = ACadVersion.AC1021,
			DxfName = DxfFileToken.AngularDimensionObjectContextData,
			ItemClassId = 499,
			MaintenanceVersion = 0,
			ProxyFlags = ProxyFlags.EraseAllowed | ProxyFlags.CloningAllowed | ProxyFlags.DisablesProxyWarningDialog,
			WasZombie = false,
		};
	}
}
