using ACadSharp.Entities;
using ACadSharp.IO;
using ACadSharp.Objects;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;

namespace ACadSharp.Tests.IO.DWG;

/// <summary>
/// The annotation scale context data of TEXT, MTEXT, LEADER and dimension entities, read from DWG files. The
/// writers leave these objects out.
/// </summary>
public class DwgObjectContextDataTests
{
	/// <summary>
	/// Names a DWG file with annotative MTEXT; the MTEXT test is left out without it.
	/// </summary>
	public const string MTextSampleVariable = "ACADSHARP_CONTEXTDATA_DWG";

	public static TheoryData<string> AutoCadSamples { get; } = new() { "sample_AC1024.dwg", "sample_AC1027.dwg", "sample_AC1032.dwg" };

	[Theory]
	[MemberData(nameof(AutoCadSamples))]
	public void AutoCadText_ReadsTheContextDataOfItsScale(string sample)
	{
		CadDocument document = DwgReader.Read(Path.Combine(TestVariables.SamplesFolder, sample));

		List<(TextEntity Text, TextObjectContextData Data)> found = document.Entities.OfType<TextEntity>()
			.SelectMany(t => contextData(t).OfType<TextObjectContextData>().Select(d => (t, d)))
			.ToList();

		Assert.NotEmpty(found);
		foreach ((TextEntity text, TextObjectContextData data) in found)
		{
			Assert.True(data.Default);
			Assert.Equal("1:1", data.Scale.Name);
			Assert.Equal(text.InsertPoint.X, data.InsertPoint.X, 9);
			Assert.Equal(text.InsertPoint.Y, data.InsertPoint.Y, 9);
			Assert.Equal(text.Rotation, data.Rotation, 9);
			Assert.Equal(text.HorizontalAlignment, data.HorizontalAlignment);
		}
	}

	[Fact]
	public void AnnotativeMText_ReadsTheContextDataOfItsScales()
	{
		string path = Environment.GetEnvironmentVariable(MTextSampleVariable);
		if (string.IsNullOrEmpty(path))
		{
			return;
		}

		CadDocument document = DwgReader.Read(path);

		List<(MText Text, MTextObjectContextData Data)> found = document.BlockRecords.SelectMany(b => b.Entities).OfType<MText>()
			.SelectMany(t => contextData(t).OfType<MTextObjectContextData>().Select(d => (t, d)))
			.ToList();

		Assert.NotEmpty(found);
		foreach ((MText text, MTextObjectContextData data) in found)
		{
			Assert.NotNull(data.Scale);
			if (!data.Default)
			{
				continue;
			}

			Assert.Equal(text.AttachmentPoint, data.AttachmentPoint);
			Assert.Equal(text.InsertPoint.X, data.InsertPoint.X, 9);
			Assert.Equal(text.InsertPoint.Y, data.InsertPoint.Y, 9);
			Assert.Equal(text.RectangleWidth, data.RectangleWidth, 9);
		}
	}

	[Theory]
	[InlineData(ACadVersion.AC1032)]
	[InlineData(ACadVersion.AC1018)]
	public void Writers_LeaveTheContextDataOut(ACadVersion version)
	{
		CadDocument source = DwgReader.Read(Path.Combine(TestVariables.SamplesFolder, "sample_AC1032.dwg"));
		int texts = source.Entities.OfType<TextEntity>().Count();
		Assert.Contains(source.Entities.OfType<TextEntity>(), t => contextData(t).OfType<TextObjectContextData>().Any());
		source.Header.Version = version;

		MemoryStream dwg = new MemoryStream();
		using (DwgWriter writer = new DwgWriter(dwg, source))
		{
			writer.Write();
		}

		MemoryStream dxf = new MemoryStream();
		using (DxfWriter writer = new DxfWriter(dxf, source, false))
		{
			writer.Write();
		}

		CadDocument fromDwg = DwgReader.Read(new MemoryStream(dwg.ToArray()));
		CadDocument fromDxf = DxfReader.Read(new MemoryStream(dxf.ToArray()));

		Assert.Equal(texts, fromDwg.Entities.OfType<TextEntity>().Count());
		Assert.Equal(texts, fromDxf.Entities.OfType<TextEntity>().Count());
		Assert.DoesNotContain(fromDwg.Entities, e => contextData(e).Any());
	}

	private static IEnumerable<AnnotScaleObjectContextData> contextData(Entity entity)
	{
		if (entity.XDictionary == null
			|| !entity.XDictionary.TryGetEntry("AcDbContextDataManager", out CadDictionary manager))
		{
			return Enumerable.Empty<AnnotScaleObjectContextData>();
		}

		return manager.OfType<CadDictionary>().SelectMany(d => d.OfType<AnnotScaleObjectContextData>());
	}
}
