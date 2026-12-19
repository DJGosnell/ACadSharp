namespace ACadSharp.IO.DWG.DwgStreamWriters;

internal interface IDwgFileHeaderWriter
{
	int HandleSectionOffset { get; }

	void AddSection(string name, System.IO.MemoryStream stream, bool isCompressed, int decompsize = 0x7400);

	/// <summary>
	/// Adds a section that is written to the returned stream, which is closed when the section is complete. Nothing
	/// else is added to the file before that.
	/// </summary>
	/// <returns>Null when the writer needs the whole section in memory: use <see cref="AddSection"/>.</returns>
	System.IO.Stream OpenSection(string name, bool isCompressed, int decompsize = 0x7400);

	void WriteFile();
}
