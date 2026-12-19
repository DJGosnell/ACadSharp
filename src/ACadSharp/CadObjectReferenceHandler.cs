using ACadSharp.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace ACadSharp;

/// <summary>
/// The reference handlers whose latest reference of an <see cref="Entity"/> is kept in the entity.
/// </summary>
internal enum ReferenceSlotKind : byte
{
	/// <summary>
	/// The latest reference of every owner is kept in the handler.
	/// </summary>
	None,

	/// <summary>
	/// Handler of the layers table.
	/// </summary>
	Layer,

	/// <summary>
	/// Handler of the line types table.
	/// </summary>
	LineType,
}

/// <summary>
/// The latest reference an owner added to a reference handler: the set that received it and its place in the set.
/// </summary>
internal struct ReferenceSlot
{
	/// <summary>
	/// Identifier of the set, 0 when the owner added no reference.
	/// </summary>
	public int SetId;

	/// <summary>
	/// Place of the reference in the set.
	/// </summary>
	public int Index;

	private static int _lastSetId;

	/// <summary>
	/// Gets an identifier that no other set of references in the process has, never 0.
	/// </summary>
	public static int NextSetId()
	{
		int id;
		do
		{
			id = Interlocked.Increment(ref _lastSetId);
		}
		while (id == 0);

		return id;
	}
}

internal class CadObjectReferenceHandler<TKey, TValue>
{
	private readonly Dictionary<TKey, HolderSet> _references = new();

	private readonly ReferenceSlotKind _slotKind;

	private Dictionary<CadObject, ReferenceSlot> _referencesByOwner;

	public CadObjectReferenceHandler()
	{
	}

	public CadObjectReferenceHandler(ReferenceSlotKind slotKind)
	{
		this._slotKind = slotKind;
	}

	public void AddReference(TKey key, CadObject owner, Action<TValue> assignTo)
	{
		this.addReference(key, owner, assignTo);
	}

	/// <summary>
	/// Adds a reference whose assignment receives the owner, so one delegate serves every owner.
	/// </summary>
	public void AddReference(TKey key, CadObject owner, Action<CadObject, TValue> assignTo)
	{
		this.addReference(key, owner, assignTo);
	}

	public void RemoveReference(TKey key, CadObject owner)
	{
		if (this._references.TryGetValue(key, out HolderSet holders)
			&& this.tryGetLatest(owner, out ReferenceSlot latest))
		{
			if (latest.SetId == holders.Id)
			{
				holders.Remove(latest.Index, owner);
			}

			if (holders.Count == 0)
			{
				this._references.Remove(key);
			}
		}
	}

	public void ChangeKey(TKey current, TKey newKey)
	{
		if (this._references.Remove(current, out HolderSet holders))
		{
			this._references[newKey] = holders;
		}
	}

	public IEnumerable<CadObject> GetReferences(TKey key)
	{
		if (this._references.TryGetValue(key, out HolderSet holders))
		{
			return holders.GetOwners();
		}

		return Enumerable.Empty<CadObject>();
	}

	public void RemoveReference(TKey key, TValue value)
	{
		if (this._references.Remove(key, out HolderSet holders))
		{
			holders.AssignAll(value);
		}
	}

	private void addReference(TKey key, CadObject owner, object assignTo)
	{
		if (!this._references.TryGetValue(key, out HolderSet holders))
		{
			holders = new HolderSet();
			this._references[key] = holders;
		}

		ReferenceSlot latest;
		latest.SetId = holders.Id;
		latest.Index = holders.Add(owner, assignTo);

		if (this._slotKind != ReferenceSlotKind.None && owner is Entity entity)
		{
			if (this._slotKind == ReferenceSlotKind.Layer)
			{
				entity.LayerReference = latest;
			}
			else
			{
				entity.LineTypeReference = latest;
			}
		}
		else
		{
			this._referencesByOwner ??= new Dictionary<CadObject, ReferenceSlot>();
			this._referencesByOwner[owner] = latest;
		}
	}

	private bool tryGetLatest(CadObject owner, out ReferenceSlot latest)
	{
		if (this._slotKind != ReferenceSlotKind.None && owner is Entity entity)
		{
			latest = this._slotKind == ReferenceSlotKind.Layer ? entity.LayerReference : entity.LineTypeReference;
			return latest.SetId != 0;
		}

		if (this._referencesByOwner == null)
		{
			latest = default;
			return false;
		}

		return this._referencesByOwner.TryGetValue(owner, out latest);
	}

	private struct Holder
	{
		/// <summary>
		/// An <see cref="Action{TValue}"/> or an <see cref="Action{CadObject, TValue}"/>.
		/// </summary>
		public object AssignTo;

		/// <summary>
		/// Null when the place is free.
		/// </summary>
		public CadObject Owner;
	}

	/// <summary>
	/// The references to one key, in the order of a <see cref="HashSet{T}"/>: a new reference takes the place freed last,
	/// else the end.
	/// </summary>
	/// <remarks>
	/// The places are held in blocks of a fixed size once the first block is full, so a set that grows does not copy
	/// what it holds.
	/// </remarks>
	private sealed class HolderSet
	{
		public int Count { get; private set; }

		public int Id { get; } = ReferenceSlot.NextSetId();

		private const int _blockShift = 12;

		private const int _blockSize = 1 << _blockShift;

		private Holder[] _first = new Holder[4];

		private int[] _free;

		private int _freeCount;

		private List<Holder[]> _more;

		private int _used;

		private int _version;

		public int Add(CadObject owner, object assignTo)
		{
			int index;
			if (this._freeCount > 0)
			{
				index = this._free[--this._freeCount];
			}
			else
			{
				index = this._used++;
				this.ensureBlock(index);
			}

			ref Holder holder = ref this.at(index);
			holder.Owner = owner;
			holder.AssignTo = assignTo;
			this.Count++;
			this._version++;

			return index;
		}

		public void AssignAll(TValue value)
		{
			for (int i = 0; i < this._used; i++)
			{
				Holder holder = this.at(i);
				if (holder.Owner == null)
				{
					continue;
				}

				if (holder.AssignTo is Action<TValue> assign)
				{
					assign(value);
				}
				else
				{
					((Action<CadObject, TValue>)holder.AssignTo)(holder.Owner, value);
				}
			}
		}

		public IEnumerable<CadObject> GetOwners()
		{
			int version = this._version;
			for (int i = 0; i < this._used; i++)
			{
				CadObject owner = this.at(i).Owner;
				if (owner != null)
				{
					yield return owner;

					if (version != this._version)
					{
						throw new InvalidOperationException("Collection was modified; enumeration operation may not execute.");
					}
				}
			}
		}

		public void Remove(int index, CadObject owner)
		{
			if (index >= this._used)
			{
				return;
			}

			ref Holder holder = ref this.at(index);
			if (!ReferenceEquals(holder.Owner, owner))
			{
				return;
			}

			holder = default;

			if (this._free == null)
			{
				this._free = new int[4];
			}
			else if (this._freeCount == this._free.Length)
			{
				Array.Resize(ref this._free, this._free.Length * 2);
			}

			this._free[this._freeCount++] = index;
			this.Count--;
			this._version++;
		}

		private ref Holder at(int index)
		{
			if (index < _blockSize)
			{
				return ref this._first[index];
			}

			return ref this._more[(index >> _blockShift) - 1][index & (_blockSize - 1)];
		}

		private void ensureBlock(int index)
		{
			if (index < _blockSize)
			{
				if (index == this._first.Length)
				{
					Array.Resize(ref this._first, this._first.Length * 2);
				}
			}
			else if ((index & (_blockSize - 1)) == 0)
			{
				this._more ??= new List<Holder[]>();
				this._more.Add(new Holder[_blockSize]);
			}
		}
	}
}
