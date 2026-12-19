using ACadSharp.Attributes;
using ACadSharp.Classes;
using ACadSharp.Entities;

namespace ACadSharp.Objects;

/// <summary>
/// Represents the context data of a <see cref="Hatch"/> in a specific annotation scale.
/// </summary>
/// <remarks>
/// Read from DWG files only. The DWG and DXF writers leave it out. Only the common context data and the
/// scale are read; the hatch pattern and boundary data that follow are not.
/// </remarks>
[DxfName(DxfFileToken.HatchScaleContextData)]
[DxfSubClass(DxfSubclassMarker.HatchScaleContextData)]
public class HatchScaleContextData : AnnotScaleObjectContextData, IDxfClassDefined
{
	/// <inheritdoc/>
	public override string ObjectName => DxfFileToken.HatchScaleContextData;

	/// <inheritdoc/>
	public override string SubclassMarker => DxfSubclassMarker.HatchScaleContextData;

	/// <inheritdoc/>
	public DxfClass GetDxfClass()
	{
		return new DxfClass
		{
			CppClassName = DxfSubclassMarker.HatchScaleContextData,
			DwgVersion = ACadVersion.AC1021,
			DxfName = DxfFileToken.HatchScaleContextData,
			ItemClassId = 499,
			MaintenanceVersion = 0,
			ProxyFlags = ProxyFlags.EraseAllowed | ProxyFlags.CloningAllowed | ProxyFlags.DisablesProxyWarningDialog,
			WasZombie = false,
		};
	}
}
