using ACadSharp.Entities;
using ACadSharp.IO;
using ACadSharp.Objects;
using CSMath;
using System;
using System.IO;
using System.Linq;
using Xunit;

namespace ACadSharp.Tests.Objects;

public class LayoutTests : NonGraphicalObjectTests<Layout>
{
	private const string _layoutName = "my_layout";

	[Fact]
	public void AddLayout()
	{
		CadDocument document = new CadDocument();

		Layout layout = new Layout(_layoutName);

		document.Layouts.Add(layout);

		Assert.Equal(_layoutName, layout.AssociatedBlock.Name);
		Assert.Equal(3, document.Layouts.Count());
		Assert.True(document.BlockRecords.Contains(_layoutName));
	}

	[Fact]
	public void CannotRemoveDefaultLayouts()
	{
		var document = new CadDocument();

		Assert.Throws<ArgumentException>(() => document.Layouts.Remove(Layout.ModelLayoutName));
		Assert.Throws<ArgumentException>(() => document.Layouts.Remove(Layout.PaperLayoutName));
	}

	[Fact]
	public void CreateDefaultLayout()
	{
		Layout layout = new Layout(_layoutName);

		Assert.NotEmpty(layout.Viewports);
		Assert.NotNull(layout.AssociatedBlock);
		Assert.NotNull(layout.AssociatedBlock.Layout);
		Assert.True(layout.Viewports.First().RepresentsPaper);
		Assert.False(layout.AssociatedBlock.Entities.Remove(layout.Viewports.First()));
	}

	[Fact]
	public void RemoveBlockRecordTest()
	{
		var document = new CadDocument();
		Layout layout = new Layout(_layoutName);

		document.Layouts.Add(layout);

		document.BlockRecords.Remove(_layoutName);

		Assert.Equal(2, document.Layouts.Count());
		Assert.False(document.Layouts.ContainsKey(_layoutName));
		Assert.False(document.BlockRecords.Contains(_layoutName));
	}

	[Fact]
	public void RemoveTest()
	{
		var document = new CadDocument();
		Layout layout = new Layout(_layoutName);

		document.Layouts.Add(layout);

		Assert.True(document.Layouts.Remove(_layoutName));
		Assert.Equal(2, document.Layouts.Count());
		Assert.True(document.BlockRecords.Contains(_layoutName));
		Assert.NotEqual(document.BlockRecords[_layoutName], layout.AssociatedBlock);
	}

	[Fact]
	public void CloneKeepsLastActiveViewportInTheClone()
	{
		Layout layout = new Layout(_layoutName);

		Layout clone = (Layout)layout.Clone();

		Assert.NotNull(clone.LastActiveViewport);
		Assert.NotSame(layout.LastActiveViewport, clone.LastActiveViewport);
		Assert.Same(clone.Viewports.First(), clone.LastActiveViewport);
	}

	[Fact]
	public void NewLayoutPaperViewportShowsThePaper()
	{
		Layout layout = new Layout(_layoutName);

		Viewport paper = layout.PaperViewport;
		Assert.Equal(layout.PaperHeight, paper.ViewHeight);
		Assert.Equal(new XY(layout.PaperWidth / 2, layout.PaperHeight / 2), paper.ViewCenter);
		Assert.Equal(new XYZ(layout.PaperWidth / 2, layout.PaperHeight / 2, 0), paper.Center);
		Assert.Same(paper, layout.LastActiveViewport);
	}

	[Fact]
	public void NewLayoutPaperViewportDwgRoundTrip()
	{
		CadDocument document = new CadDocument();
		Layout layout = new Layout(_layoutName);
		document.Layouts.Add(layout);

		MemoryStream stream = new MemoryStream();
		DwgWriter.Write(stream, document);
		CadDocument read = DwgReader.Read(new MemoryStream(stream.ToArray()));

		Layout readLayout = read.Layouts.First(l => l.Name == _layoutName);
		Viewport paper = readLayout.PaperViewport;
		Assert.NotNull(readLayout.LastActiveViewport);
		Assert.Equal(paper.Handle, readLayout.LastActiveViewport.Handle);
		Assert.Equal(layout.PaperHeight, paper.ViewHeight, 9);
		Assert.Equal(layout.PaperWidth / 2, paper.ViewCenter.X, 9);
		Assert.Equal(layout.PaperHeight / 2, paper.ViewCenter.Y, 9);
	}

	[Fact]
	public void UpdatePaperViewportKeepsAnExistingLastActiveViewport()
	{
		Layout layout = new Layout(_layoutName);
		Viewport other = new Viewport();
		layout.AddViewport(other);
		layout.LastActiveViewport = other;

		layout.UpdatePaperViewport();

		Assert.Same(other, layout.LastActiveViewport);
	}

	[Fact]
	public void UpdatePaperViewportTest()
	{
		string layoutName = _layoutName;
		Layout layout = new Layout(layoutName);
		layout.PaperHeight = 10;
		layout.PaperWidth = 10;

		layout.UpdatePaperViewport();

		Assert.NotNull(layout.PaperViewport);
		Assert.Equal(layout.PaperViewport.Height, layout.PaperHeight);
		Assert.Equal(layout.PaperViewport.Width, layout.PaperWidth);
		Assert.Equal(layout.PaperHeight, layout.PaperViewport.ViewHeight);
		Assert.Equal(new XY(5, 5), layout.PaperViewport.ViewCenter);
	}
}