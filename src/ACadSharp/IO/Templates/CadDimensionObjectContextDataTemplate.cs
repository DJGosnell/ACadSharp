using ACadSharp.Objects;
using ACadSharp.Tables;

namespace ACadSharp.IO.Templates;

internal class CadDimensionObjectContextDataTemplate : CadAnnotScaleObjectContextDataTemplate
{
	public ulong? BlockHandle { get; set; }

	public string BlockName { get; set; }

	public CadDimensionObjectContextDataTemplate(DimensionObjectContextData cadObject)
		: base(cadObject)
	{
	}

	protected override void build(CadDocumentBuilder builder)
	{
		base.build(builder);

		DimensionObjectContextData contextData = (DimensionObjectContextData)this.CadObject;
		if (builder.TryGetCadObject(this.BlockHandle, out BlockRecord block)
			|| (!string.IsNullOrEmpty(this.BlockName) && builder.TryGetTableEntry(this.BlockName, out block)))
		{
			contextData.Block = block;
		}
	}
}
