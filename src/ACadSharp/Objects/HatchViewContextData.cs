using ACadSharp.Attributes;
using ACadSharp.Classes;
using ACadSharp.Entities;

namespace ACadSharp.Objects;

/// <summary>
/// Represents the context data of a <see cref="Hatch"/> in a specific annotation scale and view.
/// </summary>
/// <remarks>
/// Read from DWG files only. The DWG and DXF writers leave it out. Only the common context data and the
/// scale are read; the view, hatch pattern and boundary data that follow are not.
/// </remarks>
[DxfName(DxfFileToken.HatchViewContextData)]
[DxfSubClass(DxfSubclassMarker.HatchViewContextData)]
public class HatchViewContextData : AnnotScaleObjectContextData, IDxfClassDefined
{
	/// <inheritdoc/>
	public override string ObjectName => DxfFileToken.HatchViewContextData;

	/// <inheritdoc/>
	public override string SubclassMarker => DxfSubclassMarker.HatchViewContextData;

	/// <inheritdoc/>
	public DxfClass GetDxfClass()
	{
		return new DxfClass
		{
			CppClassName = DxfSubclassMarker.HatchViewContextData,
			DwgVersion = ACadVersion.AC1021,
			DxfName = DxfFileToken.HatchViewContextData,
			ItemClassId = 499,
			MaintenanceVersion = 0,
			ProxyFlags = ProxyFlags.EraseAllowed | ProxyFlags.CloningAllowed | ProxyFlags.DisablesProxyWarningDialog,
			WasZombie = false,
		};
	}
}
