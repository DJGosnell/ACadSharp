using ACadSharp.Entities;
using ACadSharp.IO;
using ACadSharp.Objects.Evaluations;
using ACadSharp.Tables;
using CSMath;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;

namespace ACadSharp.Tests.IO;

public class DynamicBlockVisibilityTests
{
	public static TheoryData<bool, ACadVersion> Formats { get; } = new()
	{
		{ false, ACadVersion.AC1018 },
		{ false, ACadVersion.AC1024 },
		{ false, ACadVersion.AC1027 },
		{ false, ACadVersion.AC1032 },
		{ true, ACadVersion.AC1018 },
		{ true, ACadVersion.AC1024 },
		{ true, ACadVersion.AC1027 },
		{ true, ACadVersion.AC1032 },
	};

	public static TheoryData<string> SampleFiles { get; } = new()
	{
		"BLOCKVISIBILITYPARAMETER.dwg",
		"BLOCKVISIBILITYPARAMETER.dxf",
	};

	private const string _blockName = "dynamic_visibility";

	private static readonly string[] _stateNames = { "Open", "Closed", "Empty" };

	//Entity indices of the block visible in each state, the entity 0 is not controlled by the parameter
	private static readonly int[][] _stateEntities =
	{
		new[] { 1, 2, 3 },
		new[] { 3, 4 },
		new int[0],
	};

	//State selected by each insert of the document
	private static readonly string[] _insertStates = { "Open", "Closed", "Empty", "Closed" };

	[Theory]
	[MemberData(nameof(Formats))]
	public void RoundTripKeepsStatesAndSelection(bool dxf, ACadVersion version)
	{
		CadDocument doc = createDocument(version, out BlockRecord block, out List<Insert> inserts);
		ulong[] entityHandles = block.Entities.Select(e => e.Handle).ToArray();

		CadDocument read = roundTrip(doc, dxf, true);

		BlockRecord readBlock = read.BlockRecords[_blockName];
		BlockVisibilityParameter parameter = readBlock.VisibilityParameter;
		Assert.NotNull(parameter);
		Assert.True(readBlock.IsDynamic);
		Assert.Equal("Visibility1", parameter.ElementName);
		Assert.Equal(_stateNames, parameter.States.Values.Select(s => s.Name).ToArray());
		Assert.Equal(
			entityHandles.Skip(1).OrderBy(h => h),
			parameter.Entities.Select(e => e.Handle).OrderBy(h => h));

		for (int i = 0; i < _stateNames.Length; i++)
		{
			BlockVisibilityParameter.State state = parameter.States[_stateNames[i]];
			Assert.All(state.Entities, e => Assert.Same(readBlock, e.Owner));
			Assert.Equal(
				_stateEntities[i].Select(n => entityHandles[n]).OrderBy(h => h),
				state.Entities.Select(e => e.Handle).OrderBy(h => h));

			Assert.Equal(
				new[] { 0 }.Concat(_stateEntities[i]).Select(n => entityHandles[n]).OrderBy(h => h),
				readBlock.GetVisibleEntities(_stateNames[i]).Select(e => e.Handle).OrderBy(h => h));
		}

		for (int i = 0; i < inserts.Count; i++)
		{
			Insert insert = read.GetCadObject<Insert>(inserts[i].Handle);

			Assert.Same(readBlock, insert.DynamicBlock);
			Assert.Equal(_insertStates[i], insert.VisibilityState);

			Assert.NotSame(readBlock, insert.Block);
			Assert.True(insert.Block.IsAnonymous);
			Assert.Same(readBlock, insert.Block.Source);

			int state = Array.IndexOf(_stateNames, _insertStates[i]);
			Assert.Equal(
				new[] { 0 }.Concat(_stateEntities[state]).OrderBy(n => n),
				insert.Block.Entities.Select((e, n) => (e, n)).Where(p => !p.e.IsInvisible).Select(p => p.n));
		}

		Insert first = read.GetCadObject<Insert>(inserts[1].Handle);
		Insert second = read.GetCadObject<Insert>(inserts[3].Handle);
		Assert.Same(first.Block, second.Block);
	}

	/// <summary>
	/// The code 281 stands in AcDbBlockParameter and in AcDbBlockVisibilityParameter, with a value of its own in each.
	/// </summary>
	[Theory]
	[MemberData(nameof(Formats))]
	public void ChainActionsAndTheFlagOfTheVisibilityParameterAreTwoValues(bool dxf, ACadVersion version)
	{
		foreach (bool chainActions in new[] { false, true })
		{
			CadDocument doc = createDocument(version, out BlockRecord block, out _);
			block.VisibilityParameter.ChainActions = chainActions;
			block.VisibilityParameter.Value281 = !chainActions;

			BlockVisibilityParameter parameter = roundTrip(doc, dxf, true).BlockRecords[_blockName].VisibilityParameter;

			Assert.Equal(chainActions, parameter.ChainActions);
			Assert.Equal(!chainActions, parameter.Value281);
		}
	}

	[Theory]
	[MemberData(nameof(Formats))]
	public void DocumentWithoutDynamicBlocks(bool dxf, ACadVersion version)
	{
		CadDocument doc = new CadDocument(version);
		BlockRecord block = new BlockRecord("plain");
		block.Entities.Add(new Line(XYZ.Zero, new XYZ(1, 1, 0)));
		doc.BlockRecords.Add(block);
		Insert insert = new Insert(block);
		doc.Entities.Add(insert);

		CadDocument read = roundTrip(doc, dxf, true);

		Insert readInsert = read.GetCadObject<Insert>(insert.Handle);
		Assert.Equal("plain", readInsert.Block.Name);
		Assert.Single(readInsert.Block.Entities);
		Assert.Null(readInsert.Block.VisibilityParameter);
		Assert.False(readInsert.Block.IsDynamic);
		Assert.Null(readInsert.DynamicBlock);
		Assert.Null(readInsert.VisibilityState);
		Assert.Null(readInsert.XDictionary);
	}

	[Theory]
	[MemberData(nameof(Formats))]
	public void WriteWithoutDynamicBlockDataKeepsTheGeometryOfEachInsert(bool dxf, ACadVersion version)
	{
		CadDocument doc = createDocument(version, out _, out List<Insert> inserts);

		CadDocument read = roundTrip(doc, dxf, false);

		Assert.Null(read.BlockRecords[_blockName].VisibilityParameter);
		for (int i = 0; i < inserts.Count; i++)
		{
			Insert insert = read.GetCadObject<Insert>(inserts[i].Handle);
			int state = Array.IndexOf(_stateNames, _insertStates[i]);

			Assert.Equal(inserts[i].Block.Name, insert.Block.Name);
			Assert.Equal(
				new[] { 0 }.Concat(_stateEntities[state]).OrderBy(n => n),
				insert.Block.Entities.Select((e, n) => (e, n)).Where(p => !p.e.IsInvisible).Select(p => p.n));
		}
	}

	[Theory]
	[MemberData(nameof(SampleFiles))]
	public void SampleInsertsSelectTheirState(string file)
	{
		string path = Path.Combine(TestVariables.SamplesFolder, "dynamic-blocks", file);
		CadDocument doc = file.EndsWith(".dxf", StringComparison.OrdinalIgnoreCase)
			? DxfReader.Read(path)
			: DwgReader.Read(path);

		BlockRecord block = doc.BlockRecords["block_visibility_parameter"];
		BlockVisibilityParameter parameter = block.VisibilityParameter;

		Assert.NotNull(parameter);
		Assert.Equal(
			new[] { "VisibilityState0", "VisibilityState1", "HideAll", "ShowAll" },
			parameter.States.Values.Select(s => s.Name).ToArray());
		Assert.False(parameter.ChainActions);
		Assert.True(parameter.Value281);
		Assert.Equal(5, parameter.Entities.Count);
		Assert.Equal(new[] { 4, 3, 2, 3 }, parameter.States.Values.Select(s => s.Entities.Count).ToArray());

		Dictionary<ulong, string> expected = new()
		{
			{ 0x252, "VisibilityState0" },
			{ 0x268, "HideAll" },
			{ 0x284, "VisibilityState1" },
			{ 0x28C, "ShowAll" },
		};

		foreach (KeyValuePair<ulong, string> item in expected)
		{
			Insert insert = doc.GetCadObject<Insert>(item.Key);

			Assert.Same(block, insert.DynamicBlock);
			Assert.Equal(item.Value, insert.VisibilityState);
			Assert.Equal(
				block.GetVisibleEntities(item.Value).Count(),
				insert.Block.Entities.Count(e => !e.IsInvisible));
		}
	}

	[Fact]
	public void SelectedStateWithoutStoredData()
	{
		CadDocument doc = createDocument(ACadVersion.AC1032, out BlockRecord block, out List<Insert> inserts);

		Insert direct = new Insert(block);
		doc.Entities.Add(direct);
		Assert.Same(block, direct.Block);
		Assert.Same(block, direct.DynamicBlock);
		Assert.Equal("Open", direct.VisibilityState);

		Insert insert = inserts[1];
		insert.XDictionary.Clear();
		Assert.Same(block, insert.DynamicBlock);
		Assert.Equal("Closed", insert.VisibilityState);
	}

	[Fact]
	public void SetVisibilityStateChangesTheBlock()
	{
		CadDocument doc = createDocument(ACadVersion.AC1032, out BlockRecord block, out List<Insert> inserts);
		Insert insert = inserts[0];
		BlockRecord open = insert.Block;
		int blocks = doc.BlockRecords.Count;

		insert.SetVisibilityState("closed");

		Assert.Equal("Closed", insert.VisibilityState);
		Assert.Same(inserts[1].Block, insert.Block);
		Assert.Same(block, insert.DynamicBlock);
		Assert.Equal(blocks, doc.BlockRecords.Count);

		insert.SetVisibilityState("Open");

		Assert.Same(open, insert.Block);
		Assert.Same(open, block.GetVisibilityRepresentation("Open"));
	}

	[Fact]
	public void InvalidCallsAreRejected()
	{
		CadDocument doc = createDocument(ACadVersion.AC1032, out BlockRecord block, out List<Insert> inserts);

		Assert.Throws<ArgumentException>(() => inserts[0].SetVisibilityState("missing"));
		Assert.Throws<ArgumentException>(() => block.GetVisibleEntities("missing"));
		Assert.Throws<ArgumentException>(() => block.VisibilityParameter.IsVisible(block.Entities.First(), "missing"));

		BlockRecord plain = new BlockRecord("plain");
		doc.BlockRecords.Add(plain);
		Insert insert = new Insert(plain);
		doc.Entities.Add(insert);

		Assert.Throws<InvalidOperationException>(() => insert.SetVisibilityState("Open"));
		Assert.Throws<InvalidOperationException>(() => plain.GetVisibleEntities("Open"));
		Assert.Throws<InvalidOperationException>(() => plain.GetVisibilityRepresentation("Open"));

		BlockRecord detached = new BlockRecord("detached");
		detached.CreateVisibilityParameter().AddState("Open", detached.Entities);
		Assert.Throws<InvalidOperationException>(() => detached.GetVisibilityRepresentation("Open"));
		Assert.Throws<InvalidOperationException>(() => new Insert(detached).SetVisibilityState("Open"));
	}

	[Fact]
	public void CreateVisibilityParameterReturnsTheExistingOne()
	{
		BlockRecord block = new BlockRecord("block");

		Assert.Null(block.VisibilityParameter);

		BlockVisibilityParameter parameter = block.CreateVisibilityParameter("States");

		Assert.Same(parameter, block.VisibilityParameter);
		Assert.Same(parameter, block.CreateVisibilityParameter());
		Assert.Equal("States", parameter.ElementName);
		Assert.Single(block.EvaluationGraph.Nodes);
	}

	[Fact]
	public void InsertOfADynamicBlockKeepsTheParameterInTheDocument()
	{
		CadDocument doc = new CadDocument();
		BlockRecord block = new BlockRecord(_blockName);
		block.Entities.Add(new Line(XYZ.Zero, new XYZ(5, 0, 0)));
		doc.BlockRecords.Add(block);
		BlockVisibilityParameter parameter = block.CreateVisibilityParameter();
		parameter.AddState("Open", block.Entities);
		ulong handle = parameter.Handle;

		Insert insert = new Insert(block);
		doc.Entities.Add(insert);

		Assert.NotEqual(0ul, handle);
		Assert.Equal(handle, parameter.Handle);
		Assert.Same(doc, parameter.Document);
		Assert.Same(parameter, doc.GetCadObject<BlockVisibilityParameter>(handle));
		Assert.Same(block, insert.Block);
		Assert.Single(doc.BlockRecords.Where(b => b.Name == _blockName));
	}

	private static CadDocument createDocument(ACadVersion version, out BlockRecord block, out List<Insert> inserts)
	{
		CadDocument doc = new CadDocument(version);

		block = new BlockRecord(_blockName);
		block.Entities.Add(new Circle { Radius = 5 });
		block.Entities.Add(new Line(XYZ.Zero, new XYZ(5, 0, 0)));
		block.Entities.Add(new Line(XYZ.Zero, new XYZ(0, 5, 0)));
		block.Entities.Add(new Line(XYZ.Zero, new XYZ(-5, 0, 0)));
		block.Entities.Add(new Line(XYZ.Zero, new XYZ(0, -5, 0)));
		doc.BlockRecords.Add(block);

		Entity[] entities = block.Entities.ToArray();
		BlockVisibilityParameter parameter = block.CreateVisibilityParameter();
		parameter.Location = new XYZ(1, 2, 0);
		parameter.Entities.AddRange(entities.Skip(1));
		for (int i = 0; i < _stateNames.Length; i++)
		{
			parameter.AddState(_stateNames[i], _stateEntities[i].Select(n => entities[n]));
		}

		inserts = new List<Insert>();
		for (int i = 0; i < _insertStates.Length; i++)
		{
			Insert insert = new Insert(block) { InsertPoint = new XYZ(20 * i, 0, 0) };
			doc.Entities.Add(insert);
			insert.SetVisibilityState(_insertStates[i]);
			inserts.Add(insert);
		}

		return doc;
	}

	private static CadDocument roundTrip(CadDocument doc, bool dxf, bool writeDynamicBlockData)
	{
		List<string> errors = new List<string>();
		NotificationEventHandler onNotification = (sender, e) =>
		{
			if (e.NotificationType == NotificationType.Error)
			{
				errors.Add(e.Message);
			}
		};

		MemoryStream stream = new MemoryStream();
		CadDocument read;
		if (dxf)
		{
			DxfWriter.Write(stream, doc, false, new DxfWriterConfiguration { WriteDynamicBlockData = writeDynamicBlockData }, onNotification);
			read = DxfReader.Read(new MemoryStream(stream.ToArray()), onNotification);
		}
		else
		{
			DwgWriter.Write(stream, doc, new DwgWriterConfiguration { WriteDynamicBlockData = writeDynamicBlockData }, onNotification);
			read = DwgReader.Read(new MemoryStream(stream.ToArray()), onNotification);
		}

		Assert.Empty(errors);

		return read;
	}
}
