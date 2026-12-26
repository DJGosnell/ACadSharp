using ACadSharp.Entities;
using ACadSharp.IO;
using ACadSharp.Tables;
using ACadSharp.XData;
using CSMath;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;

namespace ACadSharp.Tests.IO.DXF;

public class DxfInsertTests
{
	private const string _app = "TEST_APP";

	/// <summary>
	/// The extended data ends the data of an entity: AutoCAD refuses a file with another code after it
	/// ("Premature end of object").
	/// </summary>
	[Fact]
	public void TheFlagOfTheAttributesStandsBeforeTheExtendedData()
	{
		List<(int Code, string Value)> insert = written(true).SkipWhile(p => p != (0, "INSERT")).Skip(1).TakeWhile(p => p.Code != 0).ToList();

		Assert.Equal("1", Assert.Single(insert, p => p.Code == 66).Value);
		Assert.Equal(_app, Assert.Single(insert, p => p.Code == 1001).Value);
		Assert.All(insert.SkipWhile(p => p.Code != 1001), p => Assert.True(p.Code >= 1000));
	}

	[Fact]
	public void AnInsertWithoutAttributesHasNoFlag()
	{
		List<(int Code, string Value)> insert = written(false).SkipWhile(p => p != (0, "INSERT")).Skip(1).TakeWhile(p => p.Code != 0).ToList();

		Assert.DoesNotContain(insert, p => p.Code == 66);
		Assert.Single(insert, p => p.Code == 1001);
	}

	[Fact]
	public void AttributesAndExtendedDataSurviveTheRoundTrip()
	{
		using DxfReader reader = new DxfReader(new MemoryStream(write(true)));
		Insert insert = reader.Read().Entities.OfType<Insert>().Single();

		Assert.Equal("VALUE", insert.Attributes.Single().Value);
		Assert.True(insert.ExtendedData.TryGet(_app, out ExtendedData data));
		Assert.Single(data.Records);
	}

	private static byte[] write(bool attribute)
	{
		CadDocument document = new CadDocument();
		BlockRecord block = new BlockRecord("CELL");
		block.Entities.Add(new Line(XYZ.Zero, new XYZ(4, 2, 0)));
		document.BlockRecords.Add(block);

		Insert insert = new Insert(block);
		if (attribute)
		{
			insert.Attributes.Add(new AttributeEntity { Tag = "TAG", Value = "VALUE", Height = 1 });
		}

		document.Entities.Add(insert);
		insert.ExtendedData.Add(document.AppIds.TryAdd(new AppId(_app)), new ExtendedDataRecord[] { new ExtendedDataString("text") });

		MemoryStream stream = new MemoryStream();
		using (DxfWriter writer = new DxfWriter(stream, document, false))
		{
			writer.Write();
		}

		return stream.ToArray();
	}

	private static IEnumerable<(int Code, string Value)> written(bool attribute)
	{
		using StreamReader reader = new StreamReader(new MemoryStream(write(attribute)));
		string code;
		while ((code = reader.ReadLine()) != null)
		{
			yield return (int.Parse(code), reader.ReadLine());
		}
	}
}
