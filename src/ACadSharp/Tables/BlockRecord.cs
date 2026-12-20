using ACadSharp.Attributes;
using ACadSharp.Blocks;
using ACadSharp.Entities;
using ACadSharp.Objects;
using ACadSharp.Objects.Evaluations;
using ACadSharp.Types.Units;
using CSMath;
using ACadSharp.XData;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace ACadSharp.Tables;

/// <summary>
/// Represents a <see cref="BlockRecord"/> entry
/// </summary>
/// <remarks>
/// Object name <see cref="DxfFileToken.TableBlockRecord"/> <br/>
/// Dxf class name <see cref="DxfSubclassMarker.BlockRecord"/>
/// </remarks>
[DxfName(DxfFileToken.TableBlockRecord)]
[DxfSubClass(DxfSubclassMarker.BlockRecord)]
public class BlockRecord : TableEntry, IGeometricEntity
{
	/// <summary>
	/// Create an instance of the *Model_Space block.
	/// </summary>
	/// <remarks>
	/// It only can be one Model in each document.
	/// </remarks>
	public static BlockRecord ModelSpace
	{
		get
		{
			BlockRecord record = new BlockRecord(ModelSpaceName);

			Layout layout = new Layout();
			layout.Name = Layout.ModelLayoutName;
			layout.AssociatedBlock = record;

			return record;
		}
	}

	/// <summary>
	/// Create an instance of the *Paper_Space block.
	/// </summary>
	/// <remarks>
	/// This is the default paper space in the document.
	/// </remarks>
	public static BlockRecord PaperSpace
	{
		get
		{
			BlockRecord record = new BlockRecord(PaperSpaceName);

			Layout layout = new Layout();
			layout.Name = Layout.PaperLayoutName;
			layout.AssociatedBlock = record;

			layout.UpdatePaperViewport();

			return record;
		}
	}

	/// <summary>
	/// Attribute definitions in this block
	/// </summary>
	public IEnumerable<AttributeDefinition> AttributeDefinitions
	{
		get
		{
			return this.Entities.OfType<AttributeDefinition>();
		}
	}

	/// <summary>
	/// End block entity for this Block record.
	/// </summary>
	public BlockEnd BlockEnd
	{
		get { return this._blockEnd; }
		internal set
		{
			this._blockEnd = value;
			this._blockEnd.Owner = this;
		}
	}

	/// <summary>
	/// Block entity for this record.
	/// </summary>
	public Block BlockEntity
	{
		get { return this._blockEntity; }
		internal set
		{
			this._blockEntity = value;
			this._blockEntity.Owner = this;
		}
	}

	/// <summary>
	/// Specifies the scaling allowed for the block.
	/// </summary>
	[DxfCodeValue(DxfReferenceType.Optional, 281)]
	public bool CanScale { get; set; } = true;

	/// <summary>
	/// Entities owned by this block.
	/// </summary>
	/// <remarks>
	/// Entities with an owner cannot be added to another block.
	/// </remarks>
	public CadObjectCollection<Entity> Entities { get; private set; }

	/// <summary>
	/// Gets the evaluation graph for this block if it has dynamic properties attached to it.
	/// </summary>
	public EvaluationGraph EvaluationGraph
	{
		get
		{
			if (this.XDictionary == null)
			{
				return null;
			}
			else if (this.XDictionary.TryGetEntry(EvaluationGraph.DictionaryEntryName, out EvaluationGraph table))
			{
				return table;
			}
			else
			{
				return null;
			}
		}
	}

	//This seems to be the right way to set the flags for the block records
	public new BlockTypeFlags Flags { get { return this.BlockEntity.Flags; } set { this.BlockEntity.Flags = value; } }

	/// <summary>
	/// Flag indicating if the Block has Attributes attached
	/// </summary>
	public bool HasAttributes
	{
		get
		{
			return this.Entities.OfType<AttributeDefinition>().Any();
		}
	}

	/// <summary>
	/// Blocks with the anonymous flag set are managed by this library or the editing software,
	/// this may affect the entities or the block properties.
	/// </summary>
	public bool IsAnonymous
	{
		get
		{
			return (this.Flags & BlockTypeFlags.Anonymous) != 0;
		}
		set
		{
			if (value)
			{
				this.Flags |= BlockTypeFlags.Anonymous;
			}
			else
			{
				this.Flags &= ~BlockTypeFlags.Anonymous;
			}
		}
	}

	/// <summary>
	/// Active flag if it has an <see cref="Objects.Evaluations.EvaluationGraph"/> attached to it with dynamic expressions.
	/// </summary>
	public bool IsDynamic
	{
		get
		{
			//Doesn't seem to be reliable
			return this.EvaluationGraph != null;
		}
	}

	/// <summary>
	/// Specifies whether the block can be exploded.
	/// </summary>
	[DxfCodeValue(DxfReferenceType.Optional, 280)]
	public bool IsExplodable { get; set; }

	/// <summary>
	/// Gets or sets a value indicating whether the XRef is unloaded.
	/// </summary>
	/// <remarks>
	/// This flag only takes effect if its an external reference.
	/// </remarks>
	public bool IsUnloaded
	{
		get { return this.BlockEntity.IsUnloaded; }
		set
		{
			this.BlockEntity.IsUnloaded = value;
		}
	}

	/// <summary>
	/// Associated Layout.
	/// </summary>
	[DxfCodeValue(DxfReferenceType.Handle, 340)]
	public Layout Layout
	{
		get { return this._layout; }
		internal set
		{
			this._layout = value;
		}
	}

	/// <inheritdoc/>
	public override string ObjectName => DxfFileToken.TableBlockRecord;

	/// <inheritdoc/>
	public override ObjectType ObjectType => ObjectType.BLOCK_HEADER;

	/// <summary>
	/// DXF: Binary data for bitmap preview.
	/// </summary>
	/// <remarks>
	/// Optional
	/// </remarks>
	[DxfCodeValue(DxfReferenceType.Optional, 310)]
	public byte[] Preview { get; set; }

	/// <summary>
	/// Sort entities table for this block record.
	/// </summary>
	public SortEntitiesTable SortEntitiesTable
	{
		get
		{
			if (this.XDictionary == null)
			{
				return null;
			}
			else if (this.XDictionary.TryGetEntry(SortEntitiesTable.DictionaryEntryName, out SortEntitiesTable table))
			{
				return table;
			}
			else
			{
				return null;
			}
		}
	}

	/// <summary>
	/// Gets the source block. <br/>
	/// Only present if the block is dynamic and is in the same document as its source.
	/// </summary>
	public BlockRecord Source
	{
		get
		{
			if (this.Document == null
				|| !this.IsAnonymous
				|| this.ExtendedData == null)
			{
				return null;
			}

			if (this.ExtendedData.TryGet(AppId.BlockRepBTag, out ExtendedData data))
			{
				ExtendedDataHandle handle = data.Records.OfType<ExtendedDataHandle>().FirstOrDefault();
				return (BlockRecord)handle.ResolveReference(this.Document);
			}

			return null;
		}
	}

	/// <inheritdoc/>
	public override string SubclassMarker => DxfSubclassMarker.BlockRecord;

	/// <summary>
	/// Gets the visibility parameter of this block, null if the block has none.
	/// </summary>
	/// <remarks>
	/// The parameter belongs to the dynamic block definition, for an anonymous block
	/// that represents a dynamic block use <see cref="Source"/>.
	/// </remarks>
	public BlockVisibilityParameter VisibilityParameter
	{
		get
		{
			return this.EvaluationGraph?.Nodes
				.Select(n => n.Expression)
				.OfType<BlockVisibilityParameter>()
				.FirstOrDefault();
		}
	}

	/// <summary>
	/// Block insertion units
	/// </summary>
	// [DxfCodeValue(70)]	//Table entry uses flags and has the same code but dwg saves also the block record flags
	public UnitsType Units { get; set; }

	/// <summary>
	/// ViewPorts attached to this block
	/// </summary>
	public IEnumerable<Viewport> Viewports
	{
		get
		{
			return this.Entities.OfType<Viewport>();
		}
	}

	/// <summary>
	/// Prefix used for naming any anonymous block managed by ACadSharp.
	/// </summary>
	public const string AnonymousPrefix = "*A";

	/// <summary>
	/// Default block record name for the model space
	/// </summary>
	public const string ModelSpaceName = "*Model_Space";

	/// <summary>
	/// Default block record name for the paper space
	/// </summary>
	public const string PaperSpaceName = "*Paper_Space";

	private BlockEnd _blockEnd;

	private Block _blockEntity;

	private Layout _layout;

	/// <summary>
	/// Default constructor.
	/// </summary>
	/// <param name="name">Unique name for this block record.</param>
	public BlockRecord(string name) : base(name)
	{
		this.BlockEntity = new Block(this);
		this.BlockEnd = new BlockEnd(this);
		this.Entities = new CadObjectCollection<Entity>(this);

		this.Entities.OnBeforeRemove += this.onEntitiesBeforeRemove;
		this.Entities.OnRemove += this.onEntitiesRemove;
	}

	/// <summary>
	/// Initializes a new instance of the <c>BlockRecord</c> class as an external reference drawing.
	/// </summary>
	/// <param name="name">Block name.</param>
	/// <param name="xrefFile">External reference path name.</param>
	/// <param name="isOverlay">Specifies if the external reference is an overlay, by default it is set to false.</param>
	/// <remarks>Only DWG files can be used as externally referenced blocks.</remarks>
	public BlockRecord(string name, string xrefFile, bool isOverlay = false) : this(name)
	{
		if (string.IsNullOrEmpty(xrefFile))
		{
			throw new ArgumentNullException(nameof(xrefFile));
		}

		if (xrefFile.IndexOfAny(Path.GetInvalidPathChars()) == 0)
		{
			throw new ArgumentException("File path contains invalid characters.", nameof(xrefFile));
		}

		this.BlockEntity.XRefPath = xrefFile;
		this.Flags = BlockTypeFlags.XRef | BlockTypeFlags.XRefResolved;
		if (isOverlay)
		{
			this.Flags |= BlockTypeFlags.XRefOverlay;
		}
	}

	internal BlockRecord() : base()
	{
		this.BlockEntity = new Block(this);
		this.BlockEnd = new BlockEnd(this);
		this.Entities = new CadObjectCollection<Entity>(this);
		this.Entities.OnRemove += this.onEntitiesRemove;
	}

	/// <inheritdoc/>
	public void ApplyTransform(Transform transform)
	{
		foreach (Entity item in this.Entities)
		{
			item.ApplyTransform(transform);
		}
	}

	/// <inheritdoc/>
	public override CadObject Clone()
	{
		BlockRecord clone = (BlockRecord)base.Clone();

		clone.Layout = null;

		if (this.SortEntitiesTable != null)
		{
			clone.XDictionary.Remove(SortEntitiesTable.DictionaryEntryName);
		}

		clone.Entities = new CadObjectCollection<Entity>(clone);
		clone.Entities.OnRemove += clone.onEntitiesRemove;
		foreach (var item in this.GetSortedEntities())
		{
			var e = (Entity)item.Clone();
			clone.Entities.Add(e);
		}

		clone.BlockEntity = (Block)this.BlockEntity.Clone();
		clone.BlockEntity.Owner = clone;
		clone.BlockEnd = (BlockEnd)this.BlockEnd.Clone();
		clone.BlockEnd.Owner = clone;

		return clone;
	}

	/// <summary>
	/// Creates the visibility parameter of this block, and the evaluation graph that holds it if the block has none.
	/// </summary>
	/// <param name="name">Name of the parameter.</param>
	/// <returns>The parameter of the block, the existing one if the block already has it.</returns>
	/// <remarks>
	/// The writers save the parameter only if <see cref="IO.CadWriterConfiguration.WriteDynamicBlockData"/> is set.
	/// </remarks>
	public BlockVisibilityParameter CreateVisibilityParameter(string name = "Visibility1")
	{
		BlockVisibilityParameter parameter = this.VisibilityParameter;
		if (parameter != null)
		{
			return parameter;
		}

		CadDictionary dictionary = this.XDictionary;
		if (dictionary == null)
		{
			dictionary = this.CreateExtendedDictionary();
			dictionary.HardOwnerFlag = true;
			dictionary.ClonningFlags = DictionaryCloningFlags.KeepExisting;
		}

		if (!dictionary.TryGetEntry(EvaluationGraph.DictionaryEntryName, out EvaluationGraph graph))
		{
			graph = new EvaluationGraph();
			dictionary.Add(EvaluationGraph.DictionaryEntryName, graph);
		}

		int id = 1;
		int index = 0;
		foreach (EvaluationGraph.Node n in graph.Nodes)
		{
			id = Math.Max(id, n.Id + 1);
			index++;
		}

		parameter = new BlockVisibilityParameter
		{
			Id = id,
			Value98 = 33,
			Value99 = 329,
			ElementName = name,
			Label = name,
			Description = string.Empty,
			Value281 = true,
		};

		EvaluationGraph.Node node = graph.CreateNode();
		node.Index = index;
		node.Id = id;
		node.Flags = EvaluationGraph.NodeFlags.UnresTree;
		node.Data1 = -1;
		node.Data2 = -1;
		node.Data3 = -1;
		node.Data4 = -1;
		node.Expression = parameter;

		graph.Value96 = Math.Max(graph.Value96, id);
		graph.Value97 = Math.Max(graph.Value97, id);

		return parameter;
	}

	/// <summary>
	/// Gets the entities of this block that are visible in a state of its visibility parameter.
	/// </summary>
	/// <param name="stateName">Name of the state.</param>
	/// <returns>The entities in the order of <see cref="Entities"/>.</returns>
	/// <exception cref="InvalidOperationException">The block has no visibility parameter.</exception>
	/// <exception cref="ArgumentException">The parameter has no state with the name.</exception>
	public IEnumerable<Entity> GetVisibleEntities(string stateName)
	{
		bool[] visible = this.getStateVisibility(stateName);

		List<Entity> entities = new List<Entity>();
		int i = 0;
		foreach (Entity entity in this.Entities)
		{
			if (visible[i++])
			{
				entities.Add(entity);
			}
		}

		return entities;
	}

	/// <summary>
	/// Gets the anonymous block that represents this dynamic block in a state of its visibility parameter,
	/// the block an <see cref="Insert"/> in that state refers to. The block is created if the document has none.
	/// </summary>
	/// <param name="stateName">Name of the state.</param>
	/// <returns>
	/// An anonymous block in the document of this block with a copy of each entity, the entities hidden in the state
	/// are flagged as invisible, and <see cref="Source"/> set to this block.
	/// </returns>
	/// <exception cref="InvalidOperationException">The block has no visibility parameter or is not in a document.</exception>
	/// <exception cref="ArgumentException">The parameter has no state with the name.</exception>
	public BlockRecord GetVisibilityRepresentation(string stateName)
	{
		if (this.Document == null)
		{
			throw new InvalidOperationException("The block must be in a document.");
		}

		bool[] visible = this.getStateVisibility(stateName);

		foreach (BlockRecord record in this.Document.BlockRecords)
		{
			if (record != this && record.Source == this && record.matchesVisibility(visible))
			{
				return record;
			}
		}

		int n = 1;
		while (this.Document.BlockRecords.Contains($"*U{n}"))
		{
			n++;
		}

		BlockRecord representation = new BlockRecord($"*U{n}");
		representation.IsAnonymous = true;
		representation.Units = this.Units;
		representation.IsExplodable = this.IsExplodable;
		representation.CanScale = this.CanScale;
		representation.BlockEntity.BasePoint = this.BlockEntity.BasePoint;

		int i = 0;
		foreach (Entity entity in this.Entities)
		{
			Entity copy = (Entity)entity.Clone();
			copy.IsInvisible = !visible[i++];
			representation.Entities.Add(copy);
		}

		this.Document.BlockRecords.Add(representation);

		representation.ExtendedData.Add(AppId.BlockRepBTag, new ExtendedData(new ExtendedDataRecord[]
		{
			new ExtendedDataInteger16(1),
			new ExtendedDataHandle(this.Handle),
		}));

		return representation;
	}

	/// <summary>
	/// Create an entity sorter table for this block.
	/// </summary>
	/// <returns></returns>
	public SortEntitiesTable CreateSortEntitiesTable()
	{
		CadDictionary dictionary = this.CreateExtendedDictionary();

		if (dictionary.TryGetEntry(SortEntitiesTable.DictionaryEntryName, out SortEntitiesTable table))
		{
			return table;
		}

		table = new SortEntitiesTable(this);

		dictionary.Add(table);

		return table;
	}

	/// <summary>
	/// Get the bounding box for all the entities in the block.
	/// </summary>
	/// <returns></returns>
	public BoundingBox GetBoundingBox()
	{
		return this.GetBoundingBox(true);
	}

	/// <summary>
	/// Get the bounding box for all the entities in the block.
	/// </summary>
	/// <param name="ignoreInfinite">Ignore infinite entities, default: true</param>
	/// <returns></returns>
	public BoundingBox GetBoundingBox(bool ignoreInfinite)
	{
		BoundingBox box = BoundingBox.Null;
		foreach (var item in this.Entities)
		{
			BoundingBox itemBox = item.GetBoundingBox();

			if (itemBox.Extent == BoundingBoxExtent.Infinite && ignoreInfinite)
			{
				continue;
			}

			box = box.Merge(itemBox);
		}

		return box;
	}

	/// <summary>
	/// Get the entities in this block record sorted by it's handle and the sorter assigned if is present.
	/// </summary>
	/// <remarks>
	/// If the record is not in a document the entities will not be sorted unless there is a
	/// <see cref="SortEntitiesTable"/> assigned to the block.
	/// </remarks>
	/// <returns></returns>
	public IEnumerable<Entity> GetSortedEntities()
	{
		if (this.SortEntitiesTable == null)
		{
			return this.Entities.OrderBy(e => e.Handle);
		}

		List<(ulong, Entity)> entities = new();
		foreach (var entity in this.Entities)
		{
			ulong sorter = this.SortEntitiesTable.GetSorterHandle(entity);
			entities.Add((sorter, entity));
		}

		return entities.OrderBy(e => e.Item1).Select(e => e.Item2);
	}

	internal override void AssignDocument(CadDocument doc)
	{
		base.AssignDocument(doc);

		doc.RegisterCollection(this.Entities);
	}

	internal override void UnassignDocument()
	{
		this.Document.UnregisterCollection(this.Entities);

		base.UnassignDocument();
	}

	internal bool matchesVisibility(bool[] visible)
	{
		if (this.Entities.Count != visible.Length)
		{
			return false;
		}

		int i = 0;
		foreach (Entity entity in this.Entities)
		{
			if (entity.IsInvisible == visible[i++])
			{
				return false;
			}
		}

		return true;
	}

	internal bool[] getStateVisibility(string stateName)
	{
		BlockVisibilityParameter parameter = this.VisibilityParameter;
		if (parameter == null)
		{
			throw new InvalidOperationException("The block has no visibility parameter.");
		}

		if (stateName == null || !parameter.States.TryGetValue(stateName, out BlockVisibilityParameter.State state))
		{
			throw new ArgumentException($"State {stateName} not found.", nameof(stateName));
		}

		HashSet<Entity> controlled = new HashSet<Entity>(parameter.Entities);
		HashSet<Entity> shown = new HashSet<Entity>(state.Entities);

		bool[] visible = new bool[this.Entities.Count];
		int i = 0;
		foreach (Entity entity in this.Entities)
		{
			visible[i++] = shown.Contains(entity) || !controlled.Contains(entity);
		}

		return visible;
	}

	private void onEntitiesBeforeRemove(object sender, CollectionChangedEventArgs e)
	{
		if (e.Item is Viewport vp && vp.RepresentsPaper)
		{
			e.Cancel = true;
		}
	}

	private void onEntitiesRemove(object sender, CollectionChangedEventArgs e)
	{
		//A layout does not keep a removed viewport as its last active viewport: the paper viewport takes its place
		if (e.Item is Viewport vp && this.Layout != null && this.Layout.LastActiveViewport == vp)
		{
			this.Layout.LastActiveViewport = this.Layout.PaperViewport;
		}
	}
}