using ACadSharp.Entities;
using ACadSharp.IO.DWG;
using ACadSharp.Tables;
using ACadSharp.Tables.Collections;
using CSMath;
using System.IO;
using System.Text;
using Xunit;

namespace ACadSharp.Tests.Internal;

public class DwgMInsertWriterTests
{
	public static TheoryData<ACadVersion> Versions { get; } = new TheoryData<ACadVersion>
	{
		ACadVersion.AC1015,
		ACadVersion.AC1018,
		ACadVersion.AC1024,
		ACadVersion.AC1027,
		ACadVersion.AC1032,
	};

	/// <summary>
	/// The array values stand once in the object. AutoCAD discards an object with data left over (Error 67), while a
	/// read with this library does not see it.
	/// </summary>
	[Theory]
	[MemberData(nameof(Versions))]
	public void ArrayValuesAreWrittenOnce(ACadVersion version)
	{
		//Two BS with a value below 256, 10 bits each, and two BD with a value, 66 bits each
		const int arrayBytes = (2 * 10 + 2 * 66) / 8;

		Assert.Equal(sectionLength(version, 1, 1) + arrayBytes, sectionLength(version, 3, 2));
	}

	private static long sectionLength(ACadVersion version, ushort columns, ushort rows)
	{
		CadDocument document = new CadDocument();
		document.Header.Version = version;
		BlockRecord block = new BlockRecord("CELL");
		document.BlockRecords.Add(block);
		document.Entities.Add(new Insert(block)
		{
			InsertPoint = new XYZ(10, 20, 0),
			ColumnCount = columns,
			RowCount = rows,
			ColumnSpacing = 6.5,
			RowSpacing = 4.5,
		});

		//DwgWriter makes the table for R2000
		document.VEntityControl = new ViewportEntityControl(document);

		MemoryStream stream = new MemoryStream();
		new DwgObjectWriter(stream, document, Encoding.Default).Write();
		return stream.Length;
	}
}
