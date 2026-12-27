using ACadSharp.IO;
using ACadSharp.Tables;
using System.IO;
using Xunit;

namespace ACadSharp.Tests.IO;

public class DimensionStyleFitTests
{
	public static TheoryData<ACadVersion, bool> Files { get; } = new TheoryData<ACadVersion, bool>
	{
		{ ACadVersion.AC1015, false },
		{ ACadVersion.AC1018, false },
		{ ACadVersion.AC1024, false },
		{ ACadVersion.AC1027, false },
		{ ACadVersion.AC1032, false },
		{ ACadVersion.AC1015, true },
		{ ACadVersion.AC1032, true },
	};

	/// <summary>
	/// DIMATFIT of each style comes back from the file.
	/// </summary>
	[Theory]
	[MemberData(nameof(Files))]
	public void DimensionTextArrowFitSurvivesTheRoundTrip(ACadVersion version, bool isDxf)
	{
		TextArrowFitType[] values = { TextArrowFitType.Both, TextArrowFitType.ArrowsFirst, TextArrowFitType.TextFirst, TextArrowFitType.BestFit };
		CadDocument document = new CadDocument();
		document.Header.Version = version;
		foreach (TextArrowFitType value in values)
		{
			document.DimensionStyles.Add(new DimensionStyle("FIT_" + value) { DimensionTextArrowFit = value });
		}

		CadDocument read = roundTrip(document, isDxf);

		foreach (TextArrowFitType value in values)
		{
			Assert.Equal(value, read.DimensionStyles["FIT_" + value].DimensionTextArrowFit);
		}
	}

	private static CadDocument roundTrip(CadDocument document, bool isDxf)
	{
		MemoryStream stream = new MemoryStream();
		if (isDxf)
		{
			using (DxfWriter writer = new DxfWriter(stream, document, false))
			{
				writer.Write();
			}

			using DxfReader dxf = new DxfReader(new MemoryStream(stream.ToArray()));
			return dxf.Read();
		}

		using (DwgWriter writer = new DwgWriter(stream, document))
		{
			writer.Write();
		}

		using DwgReader dwg = new DwgReader(new MemoryStream(stream.ToArray()));
		return dwg.Read();
	}
}
