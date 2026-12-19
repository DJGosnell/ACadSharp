using ACadSharp.Attributes;
using ACadSharp.Extensions;
using ACadSharp.IO;
using ACadSharp.Objects;
using ACadSharp.Tables;
using CSMath;
using CSMath.Extensions;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ACadSharp.Objects.Evaluations;

namespace ACadSharp.Entities;

/// <summary>
/// Represents a <see cref="Insert"/> entity.
/// </summary>
/// <remarks>
/// Object name <see cref="DxfFileToken.EntityInsert"/> <br/>
/// Dxf class name <see cref="DxfSubclassMarker.Insert"/>
/// </remarks>
[DxfName(DxfFileToken.EntityInsert)]
[DxfSubClass(DxfSubclassMarker.Insert)]
public class Insert : Entity, IOrientable
{
	/// <summary>
	/// Attributes from the block reference
	/// </summary>
	/// <remarks>
	/// If an attribute should be added in this collection a definition will be added into the block reference as well
	/// </remarks>
	public SeqendCollection<AttributeEntity> Attributes { get; private set; }

	/// <summary>
	/// Gets the insert block definition.
	/// </summary>
	[DxfCodeValue(DxfReferenceType.Name, 2)]
	public BlockRecord Block { get; internal set; }

	/// <summary>
	/// Gets the dynamic block definition this insert comes from, null if the insert is not of a dynamic block.
	/// </summary>
	/// <remarks>
	/// An insert of a dynamic block refers in <see cref="Block"/> to an anonymous block with the geometry of its state,
	/// the definition is taken from the representation data of the insert or from <see cref="BlockRecord.Source"/>.
	/// </remarks>
	public BlockRecord DynamicBlock
	{
		get
		{
			if (this.XDictionary != null
				&& this.XDictionary.TryGetEntry(BlockRepresentationEntryName, out CadDictionary representation)
				&& representation.TryGetEntry(RepresentationDataEntryName, out BlockRepresentationData data)
				&& data.Block != null)
			{
				return data.Block;
			}

			if (this.Block == null)
			{
				return null;
			}

			BlockRecord source = this.Block.Source;
			if (source != null)
			{
				return source;
			}

			return this.Block.IsDynamic ? this.Block : null;
		}
	}

	/// <summary>
	/// Column count
	/// </summary>
	[DxfCodeValue(DxfReferenceType.Optional, 70)]
	public ushort ColumnCount { get; set; } = 1;

	/// <summary>
	/// Column spacing
	/// </summary>
	[DxfCodeValue(DxfReferenceType.Optional, 44)]
	public double ColumnSpacing { get; set; } = 0;

	/// <summary>
	/// True if the insert has attribute entities in it
	/// </summary>
	[DxfCodeValue(DxfReferenceType.Ignored, 66)]
	public bool HasAttributes
	{ get { return this.Attributes.Any(); } }

	/// <inheritdoc/>
	public override bool HasDynamicSubclass => true;

	/// <summary>
	/// A 3D WCS coordinate representing the insertion or origin point.
	/// </summary>
	[DxfCodeValue(10, 20, 30)]
	public XYZ InsertPoint { get; set; } = XYZ.Zero;

	/// <summary>
	/// Specifies the rotation angle for the object.
	/// </summary>
	public bool IsMultiple { get { return this.RowCount > 1 || this.ColumnCount > 1; } }

	/// <inheritdoc/>
	[DxfCodeValue(210, 220, 230)]
	public XYZ Normal { get; set; } = XYZ.AxisZ;

	/// <inheritdoc/>
	public override string ObjectName => DxfFileToken.EntityInsert;

	/// <inheritdoc/>
	public override ObjectType ObjectType
	{
		get
		{
			if (this.RowCount > 1 || this.ColumnCount > 1)
			{
				return ObjectType.MINSERT;
			}
			else
			{
				return ObjectType.INSERT;
			}
		}
	}

	/// <summary>
	/// Specifies the rotation angle for the object.
	/// </summary>
	/// <value>
	/// The rotation angle in radians.
	/// </value>
	[DxfCodeValue(DxfReferenceType.IsAngle, 50)]
	public double Rotation { get; set; } = 0.0;

	/// <summary>
	/// Row count
	/// </summary>
	[DxfCodeValue(DxfReferenceType.Optional, 71)]
	public ushort RowCount { get; set; } = 1;

	/// <summary>
	/// Row spacing
	/// </summary>
	[DxfCodeValue(DxfReferenceType.Optional, 45)]
	public double RowSpacing { get; set; } = 0;

	/// <summary>
	/// Gets or set the spatial filter entry for this <see cref="Insert"/> entity.
	/// </summary>
	public SpatialFilter SpatialFilter
	{
		get
		{
			if (this.XDictionary != null
				&& this.XDictionary.TryGetEntry(Filter.FilterEntryName, out CadDictionary filters))
			{
				return filters.GetEntry<SpatialFilter>(SpatialFilter.SpatialFilterEntryName);
			}

			return null;
		}
		set
		{
			if (this.XDictionary == null)
			{
				this.CreateExtendedDictionary();
			}

			if (!this.XDictionary.TryGetEntry(Filter.FilterEntryName, out CadDictionary filters))
			{
				filters = new CadDictionary(Filter.FilterEntryName);
				this.XDictionary.Add(filters);
			}

			filters.Remove(SpatialFilter.SpatialFilterEntryName);
			filters.Add(SpatialFilter.SpatialFilterEntryName, value);
		}
	}

	/// <inheritdoc/>
	public override string SubclassMarker => this.IsMultiple ? DxfSubclassMarker.MInsert : DxfSubclassMarker.Insert;

	/// <summary>
	/// Gets the name of the visibility state this insert selects,
	/// null if <see cref="DynamicBlock"/> is null or has no visibility parameter.
	/// </summary>
	/// <remarks>
	/// The name is read from the block data stored with the insert. Without that data it is the state whose
	/// visible entities match the anonymous block of the insert, and the first state of the parameter
	/// for an insert that refers to the definition itself.
	/// </remarks>
	public string VisibilityState
	{
		get
		{
			BlockRecord definition = this.DynamicBlock;
			BlockVisibilityParameter parameter = definition?.VisibilityParameter;
			if (parameter == null)
			{
				return null;
			}

			if (this.XDictionary != null
				&& this.XDictionary.TryGetEntry(BlockRepresentationEntryName, out CadDictionary representation)
				&& representation.TryGetEntry(AppDataCacheEntryName, out CadDictionary cache)
				&& cache.TryGetEntry(EnhancedBlockDataEntryName, out CadDictionary blockData)
				&& blockData.TryGetEntry(parameter.Id.ToString(CultureInfo.InvariantCulture), out XRecord record))
			{
				foreach (XRecord.Entry entry in record.Entries)
				{
					if (entry.Code == 1
						&& entry.Value is string name
						&& parameter.States.TryGetValue(name, out BlockVisibilityParameter.State stored))
					{
						return stored.Name;
					}
				}
			}

			if (this.Block == definition)
			{
				return parameter.States.Values.FirstOrDefault()?.Name;
			}

			foreach (BlockVisibilityParameter.State state in parameter.States.Values)
			{
				if (this.Block.matchesVisibility(definition.getStateVisibility(state.Name)))
				{
					return state.Name;
				}
			}

			return null;
		}
	}

	/// <summary>
	/// X scale factor.
	/// </summary>
	[DxfCodeValue(41)]
	public double XScale { get; set; } = 1;

	/// <summary>
	/// Y scale factor.
	/// </summary>
	[DxfCodeValue(42)]
	public double YScale { get; set; } = 1;

	/// <summary>
	/// Z scale factor.
	/// </summary>
	[DxfCodeValue(43)]
	public double ZScale { get; set; } = 1;

	/// <summary>
	/// Entry name in the extended dictionary of an insert for the dictionary with the dynamic block data.
	/// </summary>
	public const string BlockRepresentationEntryName = "AcDbBlockRepresentation";

	/// <summary>
	/// Entry name in the block representation dictionary for the <see cref="BlockRepresentationData"/>.
	/// </summary>
	public const string RepresentationDataEntryName = "AcDbRepData";

	/// <summary>
	/// Entry name in the block representation dictionary for the dictionary with the cached application data.
	/// </summary>
	public const string AppDataCacheEntryName = "AppDataCache";

	/// <summary>
	/// Entry name in the application data cache for the dictionary with one record per parameter of the dynamic block.
	/// </summary>
	public const string EnhancedBlockDataEntryName = "ACAD_ENHANCEDBLOCKDATA";

	/// <summary>
	/// Constructor to reference an insert to a block record
	/// </summary>
	/// <param name="block">Block Record to reference</param>
	/// <exception cref="ArgumentNullException"></exception>
	public Insert(BlockRecord block) : this()
	{
		if (block is null) throw new ArgumentNullException(nameof(block));

		if (block.Document != null)
		{
			this.Block = (BlockRecord)block.Clone();
		}
		else
		{
			this.Block = block;
		}

		foreach (var item in block.AttributeDefinitions)
		{
			var att = new AttributeEntity(item);

			Transform transform = this.GetTransform();
			att.ApplyTransform(transform);

			this.Attributes.Add(att);
		}
	}

	internal Insert() : base()
	{
		this.initCollections();
	}

	/// <inheritdoc/>
	public override void ApplyTransform(Transform transform)
	{
		XYZ newPosition = transform.ApplyTransform(this.InsertPoint);
		XYZ newNormal = this.transformNormal(transform, this.Normal);

		Matrix3 transOW = Matrix3.ArbitraryAxis(this.Normal);
		transOW *= Matrix3.RotationZ(this.Rotation);

		Matrix3 transWO = Matrix3.ArbitraryAxis(newNormal);
		transWO = transWO.Transpose();

		var transformation = new Matrix3(transform.Matrix);
		XYZ v = transOW * XYZ.AxisX;
		v = transformation * v;
		v = transWO * v;
		double newRotation = new XY(v.X, v.Y).GetAngle();

		transWO = Matrix3.RotationZ(newRotation).Transpose() * transWO;

		XYZ s = transOW * new XYZ(this.XScale, this.YScale, this.ZScale);
		s = transformation * s;
		s = transWO * s;
		XYZ newScale = new XYZ(
			s.X.IsZero() ? MathHelper.Epsilon : s.X,
			s.Y.IsZero() ? MathHelper.Epsilon : s.Y,
			s.Z.IsZero() ? MathHelper.Epsilon : s.Z);

		this.Normal = newNormal;
		this.InsertPoint = newPosition;
		this.XScale = newScale.X;
		this.YScale = newScale.Y;
		this.ZScale = newScale.Z;
		this.Rotation = newRotation;

		foreach (AttributeEntity att in this.Attributes)
		{
			att.ApplyTransform(transform);
		}
	}

	/// <inheritdoc/>
	public override CadObject Clone()
	{
		Insert clone = (Insert)base.Clone();

		clone.Block = (BlockRecord)this.Block?.Clone();

		clone.initCollections();
		foreach (var att in this.Attributes)
		{
			clone.Attributes.Add((AttributeEntity)att.Clone());
		}

		return clone;
	}

	/// <summary>
	/// Returns an enumerable collection of entities representing the exploded contents of the block, with all entities
	/// transformed into the current coordinate system.
	/// </summary>
	/// <remarks>The returned entities are clones or converted equivalents of the original block entities, with
	/// geometric transformations applied. For example, arcs and circles are converted to their corresponding geometric
	/// representations. The original block and its entities remain unchanged.</remarks>
	/// <returns>An enumerable collection of <see cref="Entity"/> objects that make up the exploded block. Each entity is
	/// transformed according to the block's transform. The collection may be empty if the block contains no entities.</returns>
	public IEnumerable<Entity> Explode()
	{
		Transform transform = this.GetTransform();
		foreach (var e in this.Block.Entities)
		{
			Entity c;
			switch (e)
			{
				case Arc arc:
					arc.GetEndVertices(out XYZ start, out XYZ end);

					Arc a = new Arc(
							transform.ApplyTransform(arc.Center),
							transform.ApplyTransform(start),
							transform.ApplyTransform(end),
							arc.Normal);

					a.MatchProperties(e);

					yield return a;
					continue;
				case Circle circle:
					c = new Ellipse()
					{
						MajorAxisEndPoint = XYZ.AxisX * circle.Radius,
						RadiusRatio = 1,
						Center = circle.Center,
						Normal = circle.Normal,
					};
					c.MatchProperties(e);
					break;
				default:
					c = e.CloneTyped();
					break;
			}

			c.ApplyTransform(transform);

			yield return c;
		}
	}

	/// <inheritdoc/>
	public override BoundingBox GetBoundingBox()
	{
		BoundingBox box = this.Block.GetBoundingBox();

		var t = this.GetTransform();

		var min = t.ApplyTransform(box.Min);
		var max = t.ApplyTransform(box.Max);

		return new BoundingBox(min, max);
	}

	/// <summary>
	/// Get the transform that will be applied to the entities in the <see cref="BlockRecord"/> when this entity is processed.
	/// This accounts for the block base point so the inserted geometry lands in the expected position.
	/// </summary>
	/// <returns></returns>
	public Transform GetTransform()
	{
		var world = Matrix4.GetArbitraryAxis(this.Normal);
		XYZ basePoint = this.Block?.BlockEntity?.BasePoint ?? XYZ.Zero;
		var translation = Transform.CreateTranslation(this.InsertPoint - basePoint);
		var rotation = Transform.CreateRotation(XYZ.AxisZ, this.Rotation);
		var scale = Transform.CreateScaling(new XYZ(this.XScale, this.YScale, this.ZScale));

		return new Transform(world * translation.Matrix * rotation.Matrix * scale.Matrix);
	}

	/// <inheritdoc/>
	public override bool IsValid(CadFileFormat format, ACadVersion version, out IList<string> errors)
	{
		var result = base.IsValid(format, version, out errors);

		if (this.Block == null)
		{
			errors.Add($"Insert entity has no block reference.");
			result = false;
		}

		return result;
	}

	/// <summary>
	/// Selects a visibility state of the dynamic block of this insert.
	/// </summary>
	/// <param name="stateName">Name of a state of the visibility parameter of <see cref="DynamicBlock"/>.</param>
	/// <remarks>
	/// <see cref="Block"/> changes to the anonymous block of the state, see <see cref="BlockRecord.GetVisibilityRepresentation(string)"/>,
	/// and the state is stored in the extended dictionary of the insert.
	/// The writers save the dynamic block data only if <see cref="CadWriterConfiguration.WriteDynamicBlockData"/> is set.
	/// </remarks>
	/// <exception cref="InvalidOperationException">
	/// The insert is not in a document, or is not of a dynamic block with a visibility parameter.
	/// </exception>
	/// <exception cref="ArgumentException">The parameter has no state with the name.</exception>
	public void SetVisibilityState(string stateName)
	{
		if (this.Document == null)
		{
			throw new InvalidOperationException("The insert must be in a document.");
		}

		BlockRecord definition = this.DynamicBlock;
		BlockVisibilityParameter parameter = definition?.VisibilityParameter;
		if (parameter == null)
		{
			throw new InvalidOperationException("The insert is not of a dynamic block with a visibility parameter.");
		}

		this.Block = definition.GetVisibilityRepresentation(stateName);
		stateName = parameter.States[stateName].Name;

		CadDictionary dictionary = this.XDictionary;
		if (dictionary == null)
		{
			dictionary = this.CreateExtendedDictionary();
			dictionary.HardOwnerFlag = true;
			dictionary.ClonningFlags = DictionaryCloningFlags.KeepExisting;
		}

		CadDictionary representation = getOrCreateDictionary(dictionary, BlockRepresentationEntryName);

		if (!representation.TryGetEntry(RepresentationDataEntryName, out BlockRepresentationData data))
		{
			data = new BlockRepresentationData { Version = 1 };
			representation.Add(RepresentationDataEntryName, data);
		}

		data.Block = definition;

		CadDictionary cache = getOrCreateDictionary(representation, AppDataCacheEntryName);
		CadDictionary blockData = getOrCreateDictionary(cache, EnhancedBlockDataEntryName);

		string key = parameter.Id.ToString(CultureInfo.InvariantCulture);
		if (!blockData.TryGetEntry(key, out XRecord record))
		{
			record = new XRecord { CloningFlags = DictionaryCloningFlags.KeepExisting };
			blockData.Add(key, record);
		}

		//Same layout as the record AutoCAD stores for a visibility parameter
		record.Clear();
		record.CreateEntry(1071, 135625452);
		record.CreateEntry(1071, 184556386);
		record.CreateEntry(70, (short)25);
		record.CreateEntry(70, (short)104);
		record.CreateEntry(10, parameter.Location);
		record.CreateEntry(1, stateName);
	}

	/// <summary>
	/// Updates all attribute definitions contained in the block reference as <see cref="AttributeDefinition"/> entities in the insert.
	/// </summary>
	/// <remarks>
	/// This will update the attributes based on their <see cref="AttributeBase.Tag"/>.
	/// </remarks>
	public void UpdateAttributes()
	{
		var atts = this.Attributes.ToArray();

		foreach (AttributeEntity att in atts)
		{
			//Tags are not unique, is it needed? check how the different applications link the atts
			if (!this.Block.AttributeDefinitions.Select(d => d.Tag).Contains(att.Tag))
			{
				this.Attributes.Remove(att);
			}
		}

		foreach (AttributeDefinition attdef in this.Block.AttributeDefinitions)
		{
			if (!this.Attributes.Select(d => d.Tag).Contains(attdef.Tag))
			{
				AttributeEntity att = new AttributeEntity(attdef);

				Transform transform = this.GetTransform();
				att.ApplyTransform(transform);

				this.Attributes.Add(att);
			}
		}
	}

	internal override void AssignDocument(CadDocument doc)
	{
		base.AssignDocument(doc);

		doc.RegisterCollection(this.Attributes);

		//Should only be triggered for internal use
		if (this.Block == null)
			return;

		if (doc.BlockRecords.TryGetValue(this.Block.Name, out BlockRecord blk))
		{
			this.Block = blk;
		}
		else
		{
			doc.BlockRecords.Add(this.Block);
		}
	}

	internal override void UnassignDocument()
	{
		this.Block = (BlockRecord)this.Block.Clone();
		this.Document.UnregisterCollection(this.Attributes);

		base.UnassignDocument();
	}

	private static CadDictionary getOrCreateDictionary(CadDictionary parent, string name)
	{
		if (!parent.TryGetEntry(name, out CadDictionary dictionary))
		{
			dictionary = new CadDictionary { HardOwnerFlag = true, ClonningFlags = DictionaryCloningFlags.KeepExisting };
			parent.Add(name, dictionary);
		}

		return dictionary;
	}

	private void initCollections()
	{
		this.Attributes = new SeqendCollection<AttributeEntity>(this);
	}
}