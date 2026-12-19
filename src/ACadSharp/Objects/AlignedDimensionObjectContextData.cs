using ACadSharp.Attributes;
using ACadSharp.Classes;
using ACadSharp.Entities;
using CSMath;

namespace ACadSharp.Objects;

/// <summary>
/// Represents the context data of an aligned or linear dimension (<see cref="DimensionAligned"/>) in a specific annotation scale.
/// </summary>
/// <remarks>
/// Read from DWG files only. The DWG and DXF writers leave it out.
/// </remarks>
[DxfName(DxfFileToken.AlignedDimensionObjectContextData)]
[DxfSubClass(DxfSubclassMarker.AlignedDimensionObjectContextData)]
public class AlignedDimensionObjectContextData : DimensionObjectContextData, IDxfClassDefined
{
	/// <summary>
	/// Point on the dimension line in this scale.
	/// </summary>
	[DxfCodeValue(11, 21, 31)]
	public XYZ DimensionLinePoint { get; set; }

	/// <inheritdoc/>
	public override string ObjectName => DxfFileToken.AlignedDimensionObjectContextData;

	/// <inheritdoc/>
	public override string SubclassMarker => DxfSubclassMarker.AlignedDimensionObjectContextData;

	/// <inheritdoc/>
	public DxfClass GetDxfClass()
	{
		return new DxfClass
		{
			CppClassName = DxfSubclassMarker.AlignedDimensionObjectContextData,
			DwgVersion = ACadVersion.AC1021,
			DxfName = DxfFileToken.AlignedDimensionObjectContextData,
			ItemClassId = 499,
			MaintenanceVersion = 0,
			ProxyFlags = ProxyFlags.EraseAllowed | ProxyFlags.CloningAllowed | ProxyFlags.DisablesProxyWarningDialog,
			WasZombie = false,
		};
	}
}
