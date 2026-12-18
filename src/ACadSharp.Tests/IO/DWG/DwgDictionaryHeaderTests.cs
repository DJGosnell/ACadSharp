using ACadSharp.IO;
using ACadSharp.IO.DWG;
using ACadSharp.Objects;
using System.IO;
using System.Linq;
using System.Reflection;
using Xunit;

namespace ACadSharp.Tests.IO.DWG;

/// <summary>
/// The dictionary handles of the DWG header and the VISUALSTYLE objects: what AutoCAD writes, and what a DWG written
/// here gives back. AutoCAD recovers a drawing whose header has no PLOTSETTINGS, PLOTSTYLES or VISUALSTYLE dictionary
/// handle, and discards a visual style whose brightness is written as a long from R2010 (Error 67).
/// </summary>
public class DwgDictionaryHeaderTests
{
	public static TheoryData<string> AutoCadSamples { get; } = new() { "sample_AC1024.dwg", "sample_AC1027.dwg", "sample_AC1032.dwg" };

	public static TheoryData<ACadVersion> WrittenVersions { get; } = new()
	{
		ACadVersion.AC1015, ACadVersion.AC1018, ACadVersion.AC1024, ACadVersion.AC1027, ACadVersion.AC1032,
	};

	[Theory]
	[MemberData(nameof(AutoCadSamples))]
	public void AutoCadVisualStyles_ReadTheBrightnessAsADouble(string sample)
	{
		CadDocument document = DwgReader.Read(Path.Combine(TestVariables.SamplesFolder, sample));
		CadDictionary styles = document.RootDictionary.GetEntry<CadDictionary>(CadDictionary.AcadVisualStyle);
		VisualStyle dim = styles.OfType<VisualStyle>().Single(s => s.Description == "Dim");
		VisualStyle brighten = styles.OfType<VisualStyle>().Single(s => s.Description == "Brighten");
		VisualStyle basic = styles.OfType<VisualStyle>().Single(s => s.Description == "Basic");

		Assert.Equal(-50, dim.Brightness);
		Assert.Equal(50, brighten.Brightness);
		// The fields after the brightness are read in step: as in the style without brightness.
		Assert.Equal(basic.ShadowType, dim.ShadowType);
		Assert.Equal(basic.ShadowType, brighten.ShadowType);
		Assert.Equal(basic.LightingEnabled, dim.LightingEnabled);
		Assert.Equal(basic.BlurAmount, dim.BlurAmount);
	}

	[Theory]
	[MemberData(nameof(AutoCadSamples))]
	public void AutoCadHeader_NamesTheDictionaries(string sample)
	{
		using DwgReader reader = new DwgReader(Path.Combine(TestVariables.SamplesFolder, sample));
		CadDocument document = reader.Read();
		assertHeaderDictionaries(reader, document);
	}

	[Theory]
	[MemberData(nameof(WrittenVersions))]
	public void WrittenHeader_NamesTheDictionaries_AndVisualStylesKeepTheirFields(ACadVersion version)
	{
		CadDocument source = DwgReader.Read(Path.Combine(TestVariables.SamplesFolder, "sample_AC1032.dwg"));
		source.Header.Version = version;
		MemoryStream stream = new MemoryStream();
		using (DwgWriter writer = new DwgWriter(stream, source))
		{
			writer.Write();
		}

		using DwgReader reader = new DwgReader(new MemoryStream(stream.ToArray()));
		CadDocument document = reader.Read();
		assertHeaderDictionaries(reader, document);

		CadDictionary sourceStyles = source.RootDictionary.GetEntry<CadDictionary>(CadDictionary.AcadVisualStyle);
		CadDictionary styles = document.RootDictionary.GetEntry<CadDictionary>(CadDictionary.AcadVisualStyle);
		Assert.Equal(sourceStyles.Count(), styles.Count());
		if (version < ACadVersion.AC1024)
		{
			return;
		}

		foreach (VisualStyle expected in sourceStyles.OfType<VisualStyle>())
		{
			VisualStyle actual = styles.OfType<VisualStyle>().Single(s => s.Description == expected.Description);
			Assert.Equal(expected.Brightness, actual.Brightness);
			Assert.Equal(expected.ShadowType, actual.ShadowType);
			Assert.Equal(expected.EdgeSilhouetteWidth, actual.EdgeSilhouetteWidth);
			if (version >= ACadVersion.AC1027)
			{
				// Written from R2013 only.
				Assert.Equal(expected.LightingEnabled, actual.LightingEnabled);
				Assert.Equal(expected.FocusWidth, actual.FocusWidth);
				Assert.Equal(expected.EdgeTexturePath, actual.EdgeTexturePath);
			}
		}
	}

	private static void assertHeaderDictionaries(DwgReader reader, CadDocument document)
	{
		DwgHeaderHandlesCollection handles = headerHandles(reader);
		Assert.Equal(document.RootDictionary.Handle, handles.DICTIONARY_NAMED_OBJECTS);
		Assert.Equal(entry(document, CadDictionary.AcadLayout), handles.DICTIONARY_LAYOUTS);
		Assert.Equal(entry(document, CadDictionary.AcadPlotSettings), handles.DICTIONARY_PLOTSETTINGS);
		Assert.Equal(entry(document, CadDictionary.AcadPlotStyleName), handles.DICTIONARY_PLOTSTYLES);
		if (document.Header.Version >= ACadVersion.AC1021)
		{
			Assert.Equal(entry(document, CadDictionary.AcadVisualStyle), handles.DICTIONARY_VISUALSTYLE);
		}
	}

	private static ulong? entry(CadDocument document, string name)
	{
		return document.RootDictionary.TryGetEntry(name, out CadDictionary dictionary) ? dictionary.Handle : null;
	}

	private static DwgHeaderHandlesCollection headerHandles(DwgReader reader)
	{
		object builder = typeof(DwgReader).GetField("_builder", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(reader);
		return ((DwgDocumentBuilder)builder).HeaderHandles;
	}
}
