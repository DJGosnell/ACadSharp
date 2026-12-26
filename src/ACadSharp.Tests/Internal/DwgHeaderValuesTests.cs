using ACadSharp.Header;
using ACadSharp.IO;
using ACadSharp.IO.DWG;
using ACadSharp.IO.DWG.DwgStreamReaders;
using ACadSharp.Tables;
using System;
using System.IO;
using System.Text;
using Xunit;
using Xunit.Abstractions;

namespace ACadSharp.Tests.Internal;

/// <summary>
/// Values of the DWG header that share a type with a neighbour, or are stored as a handle: written
/// into a wrong place or as a null handle they give a file that reads without an error.
/// </summary>
public class DwgHeaderValuesTests : DwgSectionWriterTestBase
{
	public static TheoryData<ACadVersion> HeaderVersions { get; } = new TheoryData<ACadVersion>
	{
		ACadVersion.AC1014,
		ACadVersion.AC1015,
		ACadVersion.AC1018,
		ACadVersion.AC1021,
		ACadVersion.AC1024,
		ACadVersion.AC1027,
		ACadVersion.AC1032,
	};

	public DwgHeaderValuesTests(ITestOutputHelper output) : base(output)
	{
	}

	private static CadHeader roundTrip(ACadVersion version, Action<CadHeader> set)
	{
		CadDocument document = new CadDocument();
		document.Header.Version = version;
		set(document.Header);

		Stream stream = new MemoryStream();
		DwgHeaderWriter writer = new DwgHeaderWriter(stream, document, Encoding.Default);
		writer.Write();

		IDwgStreamReader sreader = DwgStreamReaderBase.GetStreamHandler(version, stream, resetPositon: true);
		CadHeader read = new CadHeader { Version = version };
		DwgHeaderReader reader = new DwgHeaderReader(version, sreader, read);
		reader.Read(read.MaintenanceVersion, out _);

		return read;
	}

	public static TheoryData<ACadVersion> FileVersions { get; } = new TheoryData<ACadVersion>
	{
		ACadVersion.AC1015,
		ACadVersion.AC1018,
		ACadVersion.AC1024,
		ACadVersion.AC1027,
		ACadVersion.AC1032,
	};

	private static CadHeader rewrite(CadDocument document)
	{
		MemoryStream stream = new MemoryStream();
		using (DwgWriter writer = new DwgWriter(stream, document))
		{
			writer.Write();
		}

		return DwgReader.Read(new MemoryStream(stream.ToArray())).Header;
	}

	private static CadDocument withArrowsAndLineTypes(ACadVersion version)
	{
		CadDocument document = new CadDocument();
		document.Header.Version = version;
		foreach (string name in new[] { "_ArchTick", "_Dot", "_Open30", "_Oblique" })
		{
			document.BlockRecords.Add(new BlockRecord(name));
		}

		foreach (string name in new[] { "LineA", "LineB", "LineC" })
		{
			document.LineTypes.Add(new LineType(name));
		}

		return document;
	}

	[Theory]
	[MemberData(nameof(FileVersions))]
	public void ArrowBlocksAndLineTypesOfDimensionsSurviveTheRoundTrip(ACadVersion version)
	{
		CadDocument document = withArrowsAndLineTypes(version);
		document.Header.DimensionBlockName = "_ArchTick";
		document.Header.DimensionBlockNameFirst = "_Dot";
		document.Header.DimensionBlockNameSecond = "_Open30";
		document.Header.ArrowBlockName = "_Oblique";
		document.Header.DimensionLineType = "LineA";
		document.Header.DimensionTex1 = "LineB";
		document.Header.DimensionTex2 = "LineC";

		CadHeader read = rewrite(document);

		Assert.Equal("_ArchTick", read.DimensionBlockName);
		Assert.Equal("_Dot", read.DimensionBlockNameFirst);
		Assert.Equal("_Open30", read.DimensionBlockNameSecond);
		Assert.Equal("_Oblique", read.ArrowBlockName);

		//Stored from R2007 on
		if (version >= ACadVersion.AC1021)
		{
			Assert.Equal("LineA", read.DimensionLineType);
			Assert.Equal("LineB", read.DimensionTex1);
			Assert.Equal("LineC", read.DimensionTex2);
		}
	}

	/// <summary>
	/// The header of a DXF file names the arrow blocks of AutoCAD without the underscore of their record.
	/// </summary>
	[Fact]
	public void ArrowBlockNamesOfADxfHeaderFindTheirRecord()
	{
		CadDocument document = withArrowsAndLineTypes(ACadVersion.AC1032);
		document.Header.DimensionBlockName = "ArchTick";
		document.Header.ArrowBlockName = "Oblique";

		CadHeader read = rewrite(document);

		Assert.Equal("_ArchTick", read.DimensionBlockName);
		Assert.Equal("_Oblique", read.ArrowBlockName);
	}

	[Fact]
	public void NamesWithoutARecordAreWrittenAsNone()
	{
		CadDocument document = withArrowsAndLineTypes(ACadVersion.AC1032);
		document.Header.DimensionBlockName = "NotThere";
		document.Header.DimensionLineType = "NotThere";
		document.Header.DimensionTex1 = string.Empty;
		document.Header.DimensionTex2 = null;

		CadHeader read = rewrite(document);

		Assert.Equal(string.Empty, read.DimensionBlockName);
		Assert.True(string.IsNullOrEmpty(read.DimensionBlockNameFirst));
		Assert.Equal(string.Empty, read.ArrowBlockName);
		Assert.Equal(string.Empty, read.DimensionLineType);
		Assert.Equal(string.Empty, read.DimensionTex1);
		Assert.Equal(string.Empty, read.DimensionTex2);
	}

	/// <summary>
	/// The line types of the styles of a new document are not set. A line type in the header would be an override
	/// of the current style for every new dimension.
	/// </summary>
	[Fact]
	public void ANewDocumentHasNoLineTypesForDimensions()
	{
		CadHeader read = rewrite(new CadDocument());

		Assert.Equal(string.Empty, read.DimensionLineType);
		Assert.Equal(string.Empty, read.DimensionTex1);
		Assert.Equal(string.Empty, read.DimensionTex2);
	}

	[Theory]
	[InlineData("sample_AC1021.dwg")]
	[InlineData("sample_AC1024.dwg")]
	[InlineData("sample_AC1027.dwg")]
	[InlineData("sample_AC1032.dwg")]
	public void ArrowBlocksAndLineTypesAreReadFromAutoCadFiles(string sample)
	{
		CadHeader header = DwgReader.Read(Path.Combine(TestVariables.SamplesFolder, sample)).Header;

		//The values of the DXF file saved from the same drawing
		Assert.Equal("_BoxBlank", header.DimensionBlockName);
		Assert.Equal(string.Empty, header.ArrowBlockName);
		Assert.Equal("BATTING", header.DimensionLineType, ignoreCase: true);
		Assert.Equal("TRACKS", header.DimensionTex1, ignoreCase: true);
		Assert.Equal("ZIGZAG", header.DimensionTex2, ignoreCase: true);
	}

	[Theory]
	[MemberData(nameof(HeaderVersions))]
	public void SuppressedDimensionLinesAndExtensionLinesAreFourValues(ACadVersion version)
	{
		for (int i = 0; i < 4; i++)
		{
			CadHeader read = roundTrip(version, h =>
			{
				h.DimensionSuppressFirstDimensionLine = i == 0;
				h.DimensionSuppressSecondDimensionLine = i == 1;
				h.DimensionSuppressFirstExtensionLine = i == 2;
				h.DimensionSuppressSecondExtensionLine = i == 3;
			});

			Assert.Equal(i == 0, read.DimensionSuppressFirstDimensionLine);
			Assert.Equal(i == 1, read.DimensionSuppressSecondDimensionLine);
			Assert.Equal(i == 2, read.DimensionSuppressFirstExtensionLine);
			Assert.Equal(i == 3, read.DimensionSuppressSecondExtensionLine);
		}
	}

	[Theory]
	[MemberData(nameof(HeaderVersions))]
	public void EditingTimesKeepTheirDaysAndTheTimeOfTheDay(ACadVersion version)
	{
		TimeSpan editing = new TimeSpan(33, 21, 36, 5, 250);
		TimeSpan timer = new TimeSpan(0, 23, 59, 59, 999);

		CadHeader read = roundTrip(version, h =>
		{
			h.TotalEditingTime = editing;
			h.UserElapsedTimeSpan = timer;
		});

		Assert.Equal(editing, read.TotalEditingTime);
		Assert.Equal(timer, read.UserElapsedTimeSpan);
	}

	[Theory]
	[MemberData(nameof(HeaderVersions))]
	public void IntersectionColorAndInterfereColorAreTwoValues(ACadVersion version)
	{
		CadHeader read = roundTrip(version, h =>
		{
			h.IntersectionColor = new Color(3);
			h.InterfereColor = new Color(5);
		});

		//The first is stored from R2004 on, the second from R2007 on
		CadHeader defaults = new CadHeader();
		Assert.Equal(version >= ACadVersion.AC1018 ? new Color(3) : defaults.IntersectionColor, read.IntersectionColor);
		Assert.Equal(version >= ACadVersion.AC1021 ? new Color(5) : defaults.InterfereColor, read.InterfereColor);
	}

	[Fact]
	public void IntersectionColorIsReadFromAutoCadFiles()
	{
		string sample = Path.Combine(TestVariables.SamplesFolder, "sample_AC1032");
		CadHeader dwg = DwgReader.Read(sample + ".dwg").Header;
		CadHeader dxf = DxfReader.Read(sample + "_ascii.dxf").Header;

		Assert.Equal(Color.ByEntity, dwg.IntersectionColor);
		Assert.Equal(new Color(1), dwg.InterfereColor);
		Assert.Equal(Color.ByEntity, dxf.IntersectionColor);
		Assert.Equal(new Color(1), dxf.InterfereColor);
	}

	[Fact]
	public void IntersectionColorSurvivesDxf()
	{
		CadDocument document = new CadDocument();
		document.Header.IntersectionColor = new Color(3);
		document.Header.InterfereColor = new Color(5);

		MemoryStream stream = new MemoryStream();
		using (DxfWriter writer = new DxfWriter(stream, document, false))
		{
			writer.Configuration.WriteAllHeaderVariables = true;
			writer.Write();
		}

		using DxfReader reader = new DxfReader(new MemoryStream(stream.ToArray()));
		CadHeader read = reader.Read().Header;
		Assert.Equal(new Color(3), read.IntersectionColor);
		Assert.Equal(new Color(5), read.InterfereColor);
	}
}
