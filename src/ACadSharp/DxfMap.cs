using ACadSharp.Attributes;
using ACadSharp.Entities;
using ACadSharp.Tables;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace ACadSharp
{
	public class DxfMap : DxfMapBase
	{
		/// <summary>
		/// Cache of created DXF mapped classes.
		/// </summary>
		private static readonly ConcurrentDictionary<Type, DxfMap> _cache = new ConcurrentDictionary<Type, DxfMap>();

		public Dictionary<string, DxfClassMap> SubClasses { get; private set; } = new Dictionary<string, DxfClassMap>();

		/// <summary>
		/// Creates a dxf map for an <see cref="Entity"/> or a <see cref="TableEntry"/>
		/// </summary>
		/// <remarks>
		/// This method does not work with the entities <see cref="AttributeEntity"/> and <see cref="AttributeDefinition"/>
		/// </remarks>
		public static DxfMap Create<T>()
			where T : CadObject
		{
			return DxfMap.Create(typeof(T));
		}

		//Useful only for none cad objects
		internal static DxfMap Create(Type type, string name = null)
		{
			if (tryGetFromCache(type, out var map))
			{
				return map;
			}

			map = new DxfMap();
			bool isDimensionStyle = false;

			DxfNameAttribute dxf = type.GetCustomAttribute<DxfNameAttribute>();

			if (string.IsNullOrEmpty(name))
			{
				map.Name = dxf?.Name;
			}
			else
			{
				map.Name = name;
			}

			for (Type t = type; t != null; t = t.BaseType)
			{
				DxfSubClassAttribute subclass = t.GetCustomAttribute<DxfSubClassAttribute>();

				if (t.Equals(typeof(DimensionStyle)))
				{
					isDimensionStyle = true;
				}

				if (t.Equals(typeof(CadObject)))
				{
					addClassProperties(map, t);
					break;
				}
				else if (subclass != null && subclass.IsEmpty)
				{
					DxfClassMap classMap = map.SubClasses.Last().Value;

					addClassProperties(classMap, t);

					if (subclass.ClassName != null)
					{
						map.SubClasses.Add(subclass.ClassName, new DxfClassMap(subclass.ClassName));
					}
				}
				else if (t.GetCustomAttribute<DxfSubClassAttribute>() != null)
				{
					DxfClassMap classMap = new DxfClassMap();
					classMap.Name = subclass.ClassName;

					addClassProperties(classMap, t);

					map.SubClasses.Add(classMap.Name, classMap);
				}
			}

			if (isDimensionStyle)
			{
				//TODO: Dimensions use the 105 instead of the 5... try to find a better fix
				map.DxfProperties.Add(105, map.DxfProperties[5]);
				map.DxfProperties.Remove(5);
			}

			map.SubClasses =
				new Dictionary<string, DxfClassMap>(map.SubClasses.Reverse()
					.ToDictionary(o => o.Key, o => o.Value));

			_cache.TryAdd(type, map);

			//The cache can be cleared by another thread at any moment, the built map stands in for a missed read
			if (tryGetFromCache(type, out DxfMap cached))
			{
				return cached;
			}

			return copy(map);
		}

		/// <summary>
		/// Clears the map cache.
		/// </summary>
		public static void ClearCache()
		{
			_cache.Clear();
		}

		/// <inheritdoc/>
		public override string ToString()
		{
			return $"DxfMap:{this.Name}";
		}

		private static bool tryGetFromCache(Type type, out DxfMap map)
		{
			map = null;

			if (_cache.TryGetValue(type, out var curr))
			{
				map = copy(curr);
				return true;
			}

			return false;
		}

		private static DxfMap copy(DxfMap source)
		{
			DxfMap map = new DxfMap();
			map.Name = source.Name;

			foreach (var p in source.DxfProperties)
			{
				map.DxfProperties.Add(p.Key, p.Value);
			}

			foreach (var sub in source.SubClasses)
			{
				map.SubClasses.Add(sub.Key, sub.Value);
			}

			return map;
		}
	}
}
