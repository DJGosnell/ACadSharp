using ACadSharp.Entities;
using ACadSharp.IO;
using ACadSharp.Objects;
using ACadSharp.Tables;
using CSMath;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;

namespace ACadSharp.Tests.IO.DWG;

/// <summary>
/// The annotation scale context data of TEXT, MTEXT, LEADER and dimension entities, read from DWG files and
/// written and read back in DWG and DXF. Hatch context data is left out by the writers.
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
	[InlineData(ACadVersion.AC1024)]
	public void AutoCadText_WritersKeepTheContextData(ACadVersion version)
	{
		CadDocument source = DwgReader.Read(Path.Combine(TestVariables.SamplesFolder, "sample_AC1032.dwg"));
		List<TextEntity> texts = source.Entities.OfType<TextEntity>().Where(t => contextData(t).OfType<TextObjectContextData>().Any()).ToList();
		Assert.NotEmpty(texts);
		source.Header.Version = version;

		foreach (CadDocument read in writeAndRead(source))
		{
			foreach (TextEntity text in texts)
			{
				TextEntity back = read.GetCadObject<TextEntity>(text.Handle);
				Assert.NotNull(back);
				assertEqual(contextData(text).ToList(), contextData(back).ToList());
			}
		}
	}

	[Fact]
	public void Writers_WriteTheContextDataOfEachType()
	{
		CadDocument document = new CadDocument();
		document.Header.Version = ACadVersion.AC1032;
		Scale one = new Scale("1:1") { PaperUnits = 1, DrawingUnits = 1 };
		Scale fifty = new Scale("1:50") { PaperUnits = 1, DrawingUnits = 50 };
		BlockRecord picture = new BlockRecord("CONTEXT_PICTURE");
		picture.Entities.Add(new Line(XYZ.Zero, new XYZ(10, 0, 0)));
		document.BlockRecords.Add(picture);

		TextEntity text = new TextEntity { Value = "TEXT", Height = 2.5 };
		add(text, new TextObjectContextData
		{
			HorizontalAlignment = TextHorizontalAlignment.Center,
			Rotation = 0.5,
			InsertPoint = new XY(1, 2),
			AlignmentPoint = new XY(3, 4),
		}, one, true);
		add(text, new TextObjectContextData { InsertPoint = new XY(10, 20), AlignmentPoint = new XY(30, 40) }, fifty, false);

		MText mtext = new MText { Value = "MTEXT", Height = 2.5 };
		add(mtext, new MTextObjectContextData
		{
			AttachmentPoint = AttachmentPointType.MiddleCenter,
			Direction = new XYZ(0, 1, 0),
			InsertPoint = new XYZ(5, 6, 0),
			RectangleWidth = 40,
			RectangleHeight = 20,
			ExtentsWidth = 38,
			ExtentsHeight = 18,
		}, one, true);
		MTextObjectContextData columns = new MTextObjectContextData
		{
			InsertPoint = new XYZ(50, 60, 0),
			ColumnType = ColumnType.DynamicColumns,
			ColumnCount = 2,
			ColumnWidth = 15,
			ColumnGutter = 2,
			ColumnFlowReversed = true,
		};
		columns.ColumnHeights.Add(11);
		columns.ColumnHeights.Add(12);
		add(mtext, columns, fifty, false);

		Leader leader = new Leader();
		leader.Vertices.Add(XYZ.Zero);
		leader.Vertices.Add(new XYZ(10, 10, 0));
		LeaderObjectContextData leaderData = new LeaderObjectContextData
		{
			HookLineOnXDirection = true,
			AnnotationOffset = new XYZ(1, 2, 0),
			EndPointProjection = new XYZ(3, 4, 0),
		};
		leaderData.Vertices.Add(new XYZ(1, 1, 0));
		leaderData.Vertices.Add(new XYZ(20, 21, 0));
		leaderData.Vertices.Add(new XYZ(30, 21, 0));
		add(leader, leaderData, one, true);

		DimensionAligned aligned = new DimensionAligned(XYZ.Zero, new XYZ(10, 0, 0));
		add(aligned, dimensionData(new AlignedDimensionObjectContextData { DimensionLinePoint = new XYZ(1, 5, 0) }, picture), one, true);
		add(aligned, dimensionData(new AngularDimensionObjectContextData { ArcPoint = new XYZ(2, 5, 0) }, picture), fifty, false);
		DimensionRadius radius = new DimensionRadius();
		add(radius, dimensionData(new RadialDimensionObjectContextData { FirstArcPoint = new XYZ(3, 5, 0) }, picture), one, true);
		add(radius, dimensionData(new RadialDimensionLargeObjectContextData { FirstArcPoint = new XYZ(1, 1, 0), OverrideCenter = new XYZ(2, 2, 0), JogPoint = new XYZ(3, 3, 0) }, picture), fifty, false);
		DimensionDiameter diameter = new DimensionDiameter();
		add(diameter, dimensionData(new DiametricDimensionObjectContextData { FirstArcPoint = new XYZ(4, 4, 0), DefinitionPoint = new XYZ(5, 5, 0) }, picture), one, true);
		add(diameter, dimensionData(new OrdinateDimensionObjectContextData { FeatureLocation = new XYZ(6, 6, 0), LeaderEndpoint = new XYZ(7, 7, 0) }, picture), fifty, false);

		Hatch hatch = new Hatch();
		hatch.Pattern = HatchPattern.Solid;
		Hatch.BoundaryPath path = new Hatch.BoundaryPath();
		Hatch.BoundaryPath.Polyline edge = new Hatch.BoundaryPath.Polyline { IsClosed = true };
		edge.Vertices.Add(new XYZ(0, 0, 0));
		edge.Vertices.Add(new XYZ(1, 0, 0));
		edge.Vertices.Add(new XYZ(1, 1, 0));
		path.Edges.Add(edge);
		hatch.Paths.Add(path);
		add(hatch, new HatchScaleContextData(), one, true);

		List<Entity> entities = new List<Entity> { text, mtext, leader, aligned, radius, diameter, hatch };
		document.Entities.AddRange(entities);

		foreach (CadDocument read in writeAndRead(document))
		{
			foreach (Entity entity in entities)
			{
				Entity back = read.GetCadObject<Entity>(entity.Handle);
				Assert.NotNull(back);
				List<AnnotScaleObjectContextData> expected = contextData(entity).Where(d => d is not HatchScaleContextData).ToList();
				assertEqual(expected, contextData(back).ToList());
			}
		}
	}

	private static DimensionObjectContextData dimensionData(DimensionObjectContextData data, BlockRecord block)
	{
		data.Block = block;
		data.TextLocation = new XY(4, 5);
		data.IsDefaultTextLocation = true;
		data.TextRotation = 0.25;
		data.Value293 = true;
		data.TextOutsideLine = true;
		data.SuppressOutsideExtension = false;
		data.TextArrowFit = true;
		data.TextInside = false;
		data.TextMovement = true;
		data.OverrideCode = 3;
		data.HasSecondArrow = true;
		data.FlipSecondArrow = false;
		data.FlipFirstArrow = true;
		return data;
	}

	private static void add(Entity entity, AnnotScaleObjectContextData data, Scale scale, bool isDefault)
	{
		CadDictionary extension = entity.CreateExtendedDictionary();
		if (!extension.TryGetEntry("AcDbContextDataManager", out CadDictionary manager))
		{
			manager = new CadDictionary();
			extension.Add("AcDbContextDataManager", manager);
		}

		if (!manager.TryGetEntry("ACDB_ANNOTATIONSCALES", out CadDictionary scales))
		{
			scales = new CadDictionary();
			manager.Add("ACDB_ANNOTATIONSCALES", scales);
		}

		data.Scale = scale;
		data.Default = isDefault;
		scales.Add("*A" + (scales.Count() + 1), data);
	}

	private static IEnumerable<CadDocument> writeAndRead(CadDocument source)
	{
		MemoryStream dwg = new MemoryStream();
		using (DwgWriter writer = new DwgWriter(dwg, source))
		{
			writer.Write();
		}

		yield return DwgReader.Read(new MemoryStream(dwg.ToArray()));

		MemoryStream dxf = new MemoryStream();
		using (DxfWriter writer = new DxfWriter(dxf, source, false))
		{
			writer.Write();
		}

		yield return DxfReader.Read(new MemoryStream(dxf.ToArray()));
	}

	private static void assertEqual(List<AnnotScaleObjectContextData> expected, List<AnnotScaleObjectContextData> actual)
	{
		Assert.Equal(expected.Count, actual.Count);
		for (int i = 0; i < expected.Count; i++)
		{
			AnnotScaleObjectContextData e = expected[i];
			AnnotScaleObjectContextData a = actual[i];
			Assert.Equal(e.GetType(), a.GetType());
			Assert.Equal(e.Default, a.Default);
			Assert.Equal(e.Version, a.Version);
			Assert.Equal(e.Scale.Name, a.Scale.Name);
			Assert.Equal(e.Scale.PaperUnits, a.Scale.PaperUnits);
			Assert.Equal(e.Scale.DrawingUnits, a.Scale.DrawingUnits);

			switch (e)
			{
				case TextObjectContextData t:
					TextObjectContextData ta = (TextObjectContextData)a;
					Assert.Equal(t.HorizontalAlignment, ta.HorizontalAlignment);
					Assert.Equal(t.Rotation, ta.Rotation, 9);
					assertXY(t.InsertPoint, ta.InsertPoint);
					assertXY(t.AlignmentPoint, ta.AlignmentPoint);
					break;
				case MTextObjectContextData m:
					MTextObjectContextData ma = (MTextObjectContextData)a;
					Assert.Equal(m.AttachmentPoint, ma.AttachmentPoint);
					assertXYZ(m.Direction, ma.Direction);
					assertXYZ(m.InsertPoint, ma.InsertPoint);
					Assert.Equal(m.RectangleWidth, ma.RectangleWidth, 9);
					Assert.Equal(m.RectangleHeight, ma.RectangleHeight, 9);
					Assert.Equal(m.ExtentsWidth, ma.ExtentsWidth, 9);
					Assert.Equal(m.ExtentsHeight, ma.ExtentsHeight, 9);
					Assert.Equal(m.ColumnType, ma.ColumnType);
					if (m.ColumnType != ColumnType.NoColumns)
					{
						Assert.Equal(m.ColumnCount, ma.ColumnCount);
						Assert.Equal(m.ColumnWidth, ma.ColumnWidth, 9);
						Assert.Equal(m.ColumnGutter, ma.ColumnGutter, 9);
						Assert.Equal(m.ColumnAutoHeight, ma.ColumnAutoHeight);
						Assert.Equal(m.ColumnFlowReversed, ma.ColumnFlowReversed);
						Assert.Equal(m.ColumnHeights, ma.ColumnHeights);
					}
					break;
				case LeaderObjectContextData l:
					LeaderObjectContextData la = (LeaderObjectContextData)a;
					Assert.Equal(l.Vertices.Count, la.Vertices.Count);
					for (int v = 0; v < l.Vertices.Count; v++)
					{
						assertXYZ(l.Vertices[v], la.Vertices[v]);
					}
					assertXYZ(l.HorizontalDirection, la.HorizontalDirection);
					Assert.Equal(l.HookLineOnXDirection, la.HookLineOnXDirection);
					assertXYZ(l.AnnotationOffset, la.AnnotationOffset);
					assertXYZ(l.EndPointProjection, la.EndPointProjection);
					break;
				case DimensionObjectContextData d:
					DimensionObjectContextData da = (DimensionObjectContextData)a;
					assertXY(d.TextLocation, da.TextLocation);
					Assert.Equal(d.IsDefaultTextLocation, da.IsDefaultTextLocation);
					Assert.Equal(d.TextRotation, da.TextRotation, 9);
					Assert.Equal(d.Block?.Name, da.Block?.Name);
					Assert.Equal(d.Value293, da.Value293);
					Assert.Equal(d.TextOutsideLine, da.TextOutsideLine);
					Assert.Equal(d.SuppressOutsideExtension, da.SuppressOutsideExtension);
					Assert.Equal(d.TextArrowFit, da.TextArrowFit);
					Assert.Equal(d.TextInside, da.TextInside);
					Assert.Equal(d.TextMovement, da.TextMovement);
					Assert.Equal(d.OverrideCode, da.OverrideCode);
					Assert.Equal(d.HasSecondArrow, da.HasSecondArrow);
					Assert.Equal(d.FlipSecondArrow, da.FlipSecondArrow);
					Assert.Equal(d.FlipFirstArrow, da.FlipFirstArrow);
					assertDimensionPoints(d, da);
					break;
			}
		}
	}

	private static void assertDimensionPoints(DimensionObjectContextData e, DimensionObjectContextData a)
	{
		switch (e)
		{
			case AlignedDimensionObjectContextData x:
				assertXYZ(x.DimensionLinePoint, ((AlignedDimensionObjectContextData)a).DimensionLinePoint);
				break;
			case AngularDimensionObjectContextData x:
				assertXYZ(x.ArcPoint, ((AngularDimensionObjectContextData)a).ArcPoint);
				break;
			case DiametricDimensionObjectContextData x:
				assertXYZ(x.FirstArcPoint, ((DiametricDimensionObjectContextData)a).FirstArcPoint);
				assertXYZ(x.DefinitionPoint, ((DiametricDimensionObjectContextData)a).DefinitionPoint);
				break;
			case OrdinateDimensionObjectContextData x:
				assertXYZ(x.FeatureLocation, ((OrdinateDimensionObjectContextData)a).FeatureLocation);
				assertXYZ(x.LeaderEndpoint, ((OrdinateDimensionObjectContextData)a).LeaderEndpoint);
				break;
			case RadialDimensionLargeObjectContextData x:
				assertXYZ(x.FirstArcPoint, ((RadialDimensionLargeObjectContextData)a).FirstArcPoint);
				assertXYZ(x.OverrideCenter, ((RadialDimensionLargeObjectContextData)a).OverrideCenter);
				assertXYZ(x.JogPoint, ((RadialDimensionLargeObjectContextData)a).JogPoint);
				break;
			case RadialDimensionObjectContextData x:
				assertXYZ(x.FirstArcPoint, ((RadialDimensionObjectContextData)a).FirstArcPoint);
				break;
		}
	}

	private static void assertXY(XY e, XY a)
	{
		Assert.Equal(e.X, a.X, 9);
		Assert.Equal(e.Y, a.Y, 9);
	}

	private static void assertXYZ(XYZ e, XYZ a)
	{
		Assert.Equal(e.X, a.X, 9);
		Assert.Equal(e.Y, a.Y, 9);
		Assert.Equal(e.Z, a.Z, 9);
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
