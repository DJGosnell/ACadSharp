using ACadSharp.Attributes;
using ACadSharp.Classes;
using ACadSharp.Entities;
using CSMath;

namespace ACadSharp.Objects;

/// <summary>
/// Represents the context data of a diametric dimension (<see cref="DimensionDiameter"/>) in a specific annotation scale.
/// </summary>
/// <remarks>
/// Read from DWG files only. The DWG and DXF writers leave it out.
/// </remarks>
[DxfName(DxfFileToken.DiametricDimensionObjectContextData)]
[DxfSubClass(DxfSubclassMarker.DiametricDimensionObjectContextData)]
public class DiametricDimensionObjectContextData : DimensionObjectContextData, IDxfClassDefined
{
	/// <summary>
	/// First point on the arc in this scale.
	/// </summary>
	[DxfCodeValue(11, 21, 31)]
	public XYZ FirstArcPoint { get; set; }

	/// <summary>
	/// Definition point in this scale.
	/// </summary>
	[DxfCodeValue(12, 22, 32)]
	public XYZ DefinitionPoint { get; set; }

	/// <inheritdoc/>
	public override string ObjectName => DxfFileToken.DiametricDimensionObjectContextData;

	/// <inheritdoc/>
	public override string SubclassMarker => DxfSubclassMarker.DiametricDimensionObjectContextData;

	/// <inheritdoc/>
	public DxfClass GetDxfClass()
	{
		return new DxfClass
		{
			CppClassName = DxfSubclassMarker.DiametricDimensionObjectContextData,
			DwgVersion = ACadVersion.AC1021,
			DxfName = DxfFileToken.DiametricDimensionObjectContextData,
			ItemClassId = 499,
			MaintenanceVersion = 0,
			ProxyFlags = ProxyFlags.EraseAllowed | ProxyFlags.CloningAllowed | ProxyFlags.DisablesProxyWarningDialog,
			WasZombie = false,
		};
	}
}
