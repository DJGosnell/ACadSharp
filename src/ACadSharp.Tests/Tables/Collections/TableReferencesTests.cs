using ACadSharp.Entities;
using ACadSharp.Tables;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace ACadSharp.Tests.Tables.Collections;

public class TableReferencesTests
{
	[Fact]
	public void ReferencesInOrderAddedTest()
	{
		//More references than one block of the reference set holds
		CadDocument doc = new CadDocument();
		Layer layer = new Layer("many");
		doc.Layers.Add(layer);

		List<Line> lines = new List<Line>();
		for (int i = 0; i < 10000; i++)
		{
			Line line = new Line { Layer = layer };
			lines.Add(line);
			doc.Entities.Add(line);
		}

		Assert.True(lines.SequenceEqual(doc.Layers.GetReferences("many")));
		Assert.True(lines.SequenceEqual(doc.LineTypes.GetReferences(LineType.ByLayerName).OfType<Line>()));
		Assert.Empty(doc.Layers.GetReferences(Layer.DefaultName).OfType<Line>());
	}

	[Fact]
	public void ReferenceAfterRemovalTakesFreedPlaceTest()
	{
		//The order of a HashSet: a reference added after removals takes the place freed last
		CadDocument doc = new CadDocument();
		Layer layer = new Layer("many");
		doc.Layers.Add(layer);

		List<Line> lines = new List<Line>();
		HashSet<Line> expected = new HashSet<Line>();
		for (int i = 0; i < 6000; i++)
		{
			Line line = new Line { Layer = layer };
			lines.Add(line);
			expected.Add(line);
			doc.Entities.Add(line);
		}

		foreach (int i in new[] { 10, 4500, 4096, 0, 5999 })
		{
			expected.Remove(lines[i]);
			doc.Entities.Remove(lines[i]);
		}

		for (int i = 0; i < 8; i++)
		{
			Line line = new Line { Layer = layer };
			expected.Add(line);
			doc.Entities.Add(line);
		}

		Assert.True(expected.SequenceEqual(doc.Layers.GetReferences("many")));
	}

	[Fact]
	public void RemoveEntryAssignsDefaultToEveryReferenceTest()
	{
		CadDocument doc = new CadDocument();
		Layer layer = new Layer("removed");
		LineType lineType = new LineType("removed");
		doc.Layers.Add(layer);
		doc.LineTypes.Add(lineType);

		List<Line> lines = new List<Line>();
		for (int i = 0; i < 5000; i++)
		{
			Line line = new Line { Layer = layer, LineType = lineType };
			lines.Add(line);
			doc.Entities.Add(line);
		}

		doc.Layers.Remove("removed");
		doc.LineTypes.Remove("removed");

		Assert.All(lines, l => Assert.Same(doc.Layers[Layer.DefaultName], l.Layer));
		Assert.All(lines, l => Assert.Same(doc.LineTypes.GetDefaultEntry(), l.LineType));
		Assert.Empty(doc.Layers.GetReferences("removed"));
		Assert.Empty(doc.LineTypes.GetReferences("removed"));
	}

	[Fact]
	public void RemoveEntryKeepsReferencesMovedToAnotherEntryTest()
	{
		CadDocument doc = new CadDocument();
		Layer from = new Layer("from");
		Layer to = new Layer("to");
		doc.Layers.Add(from);
		doc.Layers.Add(to);
		LineType fromType = new LineType("from");
		LineType toType = new LineType("to");
		doc.LineTypes.Add(fromType);
		doc.LineTypes.Add(toType);

		Line line = new Line { Layer = from, LineType = fromType };
		doc.Entities.Add(line);
		line.Layer = to;
		line.LineType = toType;

		Assert.Empty(doc.Layers.GetReferences("from"));
		Assert.Empty(doc.LineTypes.GetReferences("from"));

		doc.Layers.Remove("from");
		doc.LineTypes.Remove("from");

		Assert.Same(to, line.Layer);
		Assert.Same(toType, line.LineType);
		Assert.Contains(line, doc.Layers.GetReferences("to"));
		Assert.Contains(line, doc.LineTypes.GetReferences("to"));
	}

	[Fact]
	public void RenameKeepsReferencesAndRemovalTest()
	{
		CadDocument doc = new CadDocument();
		Layer layer = new Layer("original");
		doc.Layers.Add(layer);

		Line first = new Line { Layer = layer };
		Line second = new Line { Layer = layer };
		doc.Entities.Add(first);
		doc.Entities.Add(second);

		layer.Name = "renamed";
		doc.Entities.Remove(first);

		Assert.Equal(new[] { second }, doc.Layers.GetReferences("renamed"));
		Assert.Empty(doc.Layers.GetReferences("original"));
	}

	[Fact]
	public void MoveBetweenDocumentsTest()
	{
		CadDocument source = new CadDocument();
		CadDocument target = new CadDocument();
		source.Layers.Add(new Layer("shared"));

		Line line = new Line { Layer = new Layer("shared") };
		Line other = new Line { Layer = new Layer("shared") };
		source.Entities.Add(line);
		source.Entities.Add(other);

		source.Entities.Remove(line);
		target.Entities.Add(line);

		Assert.Equal(new[] { other }, source.Layers.GetReferences("shared"));
		Assert.Equal(new[] { line }, target.Layers.GetReferences("shared"));
		Assert.Same(target.Layers["shared"], line.Layer);

		target.Entities.Remove(line);

		Assert.Empty(target.Layers.GetReferences("shared"));
		Assert.Equal(new[] { other }, source.Layers.GetReferences("shared"));
	}

	[Fact]
	public void CloneHasNoReferenceTest()
	{
		CadDocument doc = new CadDocument();
		Layer layer = new Layer("cloned");
		doc.Layers.Add(layer);

		Line line = new Line { Layer = layer };
		doc.Entities.Add(line);

		Line clone = (Line)line.Clone();
		doc.Entities.Add(clone);
		doc.Entities.Remove(clone);

		Assert.Equal(new[] { line }, doc.Layers.GetReferences("cloned"));
	}

	[Fact]
	public void PolylineVerticesFollowLayerTest()
	{
		CadDocument doc = new CadDocument();
		Layer layer = new Layer("vertices");

		Polyline2D polyline = new Polyline2D();
		polyline.Vertices.Add(new Vertex2D());
		polyline.Vertices.Add(new Vertex2D());
		doc.Entities.Add(polyline);

		polyline.Layer = layer;

		Assert.Equal(3, doc.Layers.GetReferences("vertices").Count());
		Assert.All(polyline.Vertices, v => Assert.Same(doc.Layers["vertices"], v.Layer));
	}
}
