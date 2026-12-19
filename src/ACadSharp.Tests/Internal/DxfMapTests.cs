using ACadSharp.Attributes;
using ACadSharp.Entities;
using ACadSharp.IO;
using ACadSharp.Tables;
using ACadSharp.Tests.Common;
using CSMath;
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace ACadSharp.Tests.Internal;

public class DxfMapTests
{
	public static readonly TheoryData<Type> Types;

	static DxfMapTests()
	{
		Types = new TheoryData<Type>();

		var d = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.ManifestModule.Name == "ACadSharp.dll");

		foreach (var item in d.GetTypes().Where(i => !i.IsAbstract && i.IsPublic))
		{
			if (item.IsSubclassOf(typeof(Entity))
				|| item.IsSubclassOf(typeof(TableEntry)))
			{
				if (item == typeof(UnknownEntity) 
					|| item == typeof(PdfUnderlay))
				{
					continue;
				}

				Types.Add(item);
			}
		}
	}

	[Theory]
	[MemberData(nameof(Types))]
	public void CreateMapTest(Type t)
	{
		DxfNameAttribute att = t.GetCustomAttribute<DxfNameAttribute>();
		DxfSubClassAttribute subclass = t.GetCustomAttribute<DxfSubClassAttribute>();
		CadObject obj = Factory.CreateObject(t);

		Assert.NotNull(att);

		if (subclass != null && !obj.HasDynamicSubclass)
		{
			Assert.True(obj.SubclassMarker == subclass.ClassName);
		}

		DxfMap map = DxfMap.Create(t);
	}

	[Fact]
	public void TableEntryMapTest()
	{
		var map = DxfMap.Create<AppId>();

		Assert.True(map.SubClasses.ContainsKey(DxfSubclassMarker.TableRecord));
		Assert.True(map.SubClasses.ContainsKey(DxfSubclassMarker.ApplicationId));
	}

	[Fact]
	public void PolylineMapTest()
	{
		var map = DxfMap.Create<Polyline2D>();

		Assert.True(map.SubClasses.ContainsKey(DxfSubclassMarker.Entity));
		Assert.True(map.SubClasses.ContainsKey(DxfSubclassMarker.Polyline));
	}

	[Fact]
	public async Task CreateDuringClearCacheTest()
	{
		Type[] types = { typeof(Line), typeof(Circle), typeof(Layer), typeof(AppId), typeof(Polyline2D) };
		bool stop = false;

		Task clear = Task.Run(() =>
		{
			while (!Volatile.Read(ref stop))
			{
				DxfMap.ClearCache();
			}
		});

		try
		{
			Parallel.For(0, 8, _ =>
			{
				for (int i = 0; i < 20000; i++)
				{
					Type type = types[i % types.Length];
					DxfMap map = DxfMap.Create(type);

					Assert.NotNull(map);
					Assert.NotEmpty(map.SubClasses);
					Assert.NotEmpty(map.DxfProperties);
				}
			});
		}
		finally
		{
			Volatile.Write(ref stop, true);
			await clear;
		}
	}

	[Fact]
	public void ParallelDxfReadsKeepEntitiesTest()
	{
		const int lines = 50;
		const int circles = 20;

		CadDocument document = new CadDocument();
		for (int i = 0; i < lines; i++)
		{
			document.Entities.Add(new Line { StartPoint = new XYZ(i, 0, 0), EndPoint = new XYZ(i, 10, 0) });
		}

		for (int i = 0; i < circles; i++)
		{
			document.Entities.Add(new Circle { Center = new XYZ(i, i, 0), Radius = 1 + i });
		}

		byte[] bytes;
		using (MemoryStream stream = new MemoryStream())
		{
			DxfWriter.Write(stream, document, configuration: new DxfWriterConfiguration { CloseStream = false });
			bytes = stream.ToArray();
		}

		int layers = document.Layers.Count;
		int lineTypes = document.LineTypes.Count;

		//Every reader uses the default configuration, so each one clears the shared map cache when it is disposed
		Parallel.For(0, 200, new ParallelOptions { MaxDegreeOfParallelism = 8 }, _ =>
		{
			CadDocument read = DxfReader.Read(new MemoryStream(bytes));

			Assert.Equal(lines, read.Entities.OfType<Line>().Count());
			Assert.Equal(circles, read.Entities.OfType<Circle>().Count());
			Assert.Equal(layers, read.Layers.Count);
			Assert.Equal(lineTypes, read.LineTypes.Count);
		});
	}
}
