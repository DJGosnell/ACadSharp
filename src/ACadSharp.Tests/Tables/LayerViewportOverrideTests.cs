using ACadSharp.Entities;
using ACadSharp.IO;
using ACadSharp.Objects;
using ACadSharp.Tables;
using ACadSharp.Types;
using CSMath;
using System;
using System.IO;
using System.Linq;
using Xunit;

namespace ACadSharp.Tests.Tables;

public class LayerViewportOverrideTests
{
	[Fact]
	public void ClearingTheLastOverrideRemovesTheRecords()
	{
		CadDocument doc = createDocument(out Layer layer, out Viewport left, out _);
		layer.SetViewportOverride(new LayerViewportOverride(left) { Color = new Color(1), LineWeight = LineWeightType.W50 });

		Assert.True(layer.RemoveViewportOverride(left));

		Assert.Null(layer.GetViewportOverride(left));
		Assert.False(layer.XDictionary.ContainsKey(Layer.ViewportColorOverrideRecordName));
		Assert.False(layer.XDictionary.ContainsKey(Layer.ViewportLineWeightOverrideRecordName));
		Assert.False(layer.RemoveViewportOverride(left));
	}

	[Fact]
	public void DwgRoundTripKeepsOverrides()
	{
		CadDocument doc = createDocument(out Layer layer, out Viewport left, out Viewport right);
		LineType dashed = doc.LineTypes[LineType.ContinuousName];
		layer.SetViewportOverride(new LayerViewportOverride(left) { Color = new Color(6), LineType = dashed, LineWeight = LineWeightType.W50 });
		layer.SetViewportOverride(new LayerViewportOverride(right) { Color = new Color(10, 20, 30), Transparency = new Transparency(40) });

		MemoryStream stream = new MemoryStream();
		DwgWriter.Write(stream, doc);
		CadDocument read = DwgReader.Read(new MemoryStream(stream.ToArray()));

		Layer readLayer = read.Layers[layer.Name];
		Viewport readLeft = read.GetCadObject<Viewport>(left.Handle);
		Viewport readRight = read.GetCadObject<Viewport>(right.Handle);

		LayerViewportOverride a = readLayer.GetViewportOverride(readLeft);
		Assert.NotNull(a);
		Assert.Equal(6, a.Color.Value.Index);
		Assert.Equal(LineType.ContinuousName, a.LineType.Name);
		Assert.Equal(LineWeightType.W50, a.LineWeight);
		Assert.Null(a.Transparency);

		LayerViewportOverride b = readLayer.GetViewportOverride(readRight);
		Assert.NotNull(b);
		Assert.True(b.Color.Value.IsTrueColor);
		Assert.Equal(new byte[] { 10, 20, 30 }, new[] { b.Color.Value.R, b.Color.Value.G, b.Color.Value.B });
		Assert.Equal(40, b.Transparency.Value.Value);
		Assert.Null(b.LineType);
		Assert.Null(b.LineWeight);

		Assert.Equal(2, readLayer.GetViewportOverrides().Count());
	}

	[Fact]
	public void GetWithoutOverridesIsNull()
	{
		createDocument(out Layer layer, out Viewport left, out _);

		Assert.Null(layer.GetViewportOverride(left));
		Assert.Empty(layer.GetViewportOverrides());
		Assert.Null(layer.XDictionary);
	}

	[Fact]
	public void InvalidValuesAreRejected()
	{
		createDocument(out Layer layer, out Viewport left, out _);

		Assert.Throws<ArgumentException>(() => layer.SetViewportOverride(new LayerViewportOverride(left) { Color = Color.ByLayer }));
		Assert.Throws<ArgumentException>(() => layer.SetViewportOverride(new LayerViewportOverride(left) { Color = Color.ByBlock }));
		Assert.Throws<ArgumentException>(() => layer.SetViewportOverride(new LayerViewportOverride(left) { LineWeight = LineWeightType.ByLayer }));
		Assert.Throws<ArgumentException>(() => layer.SetViewportOverride(new LayerViewportOverride(left) { Transparency = Transparency.ByLayer }));
		Assert.Throws<ArgumentNullException>(() => new LayerViewportOverride(null));
	}

	[Fact]
	public void RecordsHaveTheDocumentedStructure()
	{
		createDocument(out Layer layer, out Viewport left, out _);
		layer.SetViewportOverride(new LayerViewportOverride(left) { Color = new Color(6), LineWeight = LineWeightType.W50, Transparency = new Transparency(50) });

		XRecord color = (XRecord)layer.XDictionary[Layer.ViewportColorOverrideRecordName];
		Assert.Equal(DictionaryCloningFlags.KeepExisting, color.CloningFlags);
		Assert.Equal(
			new (int, object)[] { (102, "{ADSK_LYR_COLOR_OVERRIDE"), (335, left), (420, unchecked((int)0xC3000006)), (102, "}") },
			color.Entries.Select(e => (e.Code, e.Value)).ToArray());

		XRecord weight = (XRecord)layer.XDictionary[Layer.ViewportLineWeightOverrideRecordName];
		Assert.Equal(
			new (int, object)[] { (102, "{ADSK_LYR_LINEWT_OVERRIDE"), (335, left), (91, 50), (102, "}") },
			weight.Entries.Select(e => (e.Code, e.Value)).ToArray());

		XRecord alpha = (XRecord)layer.XDictionary[Layer.ViewportTransparencyOverrideRecordName];
		Assert.Equal(Transparency.ToAlphaValue(new Transparency(50)), alpha.Entries.Single(e => e.Code == 440).Value);

		Assert.False(layer.XDictionary.ContainsKey(Layer.ViewportLineTypeOverrideRecordName));
	}

	[Fact]
	public void SetReplacesOnlyTheGivenViewport()
	{
		createDocument(out Layer layer, out Viewport left, out Viewport right);
		layer.SetViewportOverride(new LayerViewportOverride(left) { Color = new Color(1) });
		layer.SetViewportOverride(new LayerViewportOverride(right) { Color = new Color(2), LineWeight = LineWeightType.W30 });

		layer.SetViewportOverride(new LayerViewportOverride(left) { LineWeight = LineWeightType.W100 });

		LayerViewportOverride a = layer.GetViewportOverride(left);
		Assert.Null(a.Color);
		Assert.Equal(LineWeightType.W100, a.LineWeight);

		LayerViewportOverride b = layer.GetViewportOverride(right);
		Assert.Equal(2, b.Color.Value.Index);
		Assert.Equal(LineWeightType.W30, b.LineWeight);

		XRecord weight = (XRecord)layer.XDictionary[Layer.ViewportLineWeightOverrideRecordName];
		Assert.Equal(8, weight.Entries.Count());
	}

	[Fact]
	public void SettingAnEmptyOverrideRemovesIt()
	{
		createDocument(out Layer layer, out Viewport left, out _);
		layer.SetViewportOverride(new LayerViewportOverride(left) { Color = new Color(3) });

		layer.SetViewportOverride(new LayerViewportOverride(left));

		Assert.Null(layer.GetViewportOverride(left));
	}

	[Fact]
	public void UnrelatedEntriesAreKept()
	{
		createDocument(out Layer layer, out Viewport left, out _);
		XRecord record = new XRecord(Layer.ViewportColorOverrideRecordName);
		layer.CreateExtendedDictionary().Add(record);
		record.CreateEntry(1, "kept");

		layer.SetViewportOverride(new LayerViewportOverride(left) { Color = new Color(3) });
		layer.RemoveViewportOverride(left);

		Assert.Equal(new (int, object)[] { (1, "kept") }, record.Entries.Select(e => (e.Code, e.Value)).ToArray());
	}

	private static CadDocument createDocument(out Layer layer, out Viewport left, out Viewport right)
	{
		CadDocument doc = new CadDocument();
		layer = new Layer("override_layer");
		doc.Layers.Add(layer);

		Layout layout = new Layout("override_layout");
		doc.Layouts.Add(layout);
		left = new Viewport { Center = new XYZ(60, 100, 0), Width = 100, Height = 80, ViewCenter = new XY(0, 0), ViewHeight = 800 };
		right = new Viewport { Center = new XYZ(200, 100, 0), Width = 100, Height = 80, ViewCenter = new XY(0, 0), ViewHeight = 800 };
		layout.AddViewport(left);
		layout.AddViewport(right);

		return doc;
	}
}
