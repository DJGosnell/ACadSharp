namespace ACadSharp.Header
{
	/// <summary>
	/// Controls paper space linetype scaling (system variable PSLTSCALE).
	/// </summary>
	/// <remarks>
	/// The member names are reversed relative to the values AutoCAD uses: PSLTSCALE 1 (<see cref="Normal"/>, AutoCAD's
	/// default) means viewport scaling governs linetype scaling, PSLTSCALE 0 (<see cref="Viewport"/>) means no special
	/// linetype scaling. The names are kept for compatibility; the stored value is the one AutoCAD reads and writes.
	/// The per-layout copy is <see cref="ACadSharp.Objects.LayoutFlags.PaperSpaceLinetypeScaling"/>.
	/// </remarks>
	public enum SpaceLineTypeScaling : short
	{
		/// <summary>
		/// PSLTSCALE 0: no special linetype scaling; linetype dash lengths are based on the drawing units of the space
		/// the objects were created in, scaled by LTSCALE.
		/// </summary>
		/// <remarks>
		/// The name does not match the value: viewport scaling does not govern linetype scaling at this value.
		/// </remarks>
		Viewport = 0,
		/// <summary>
		/// PSLTSCALE 1: viewport scaling governs linetype scaling; dash lengths in a viewport are based on paper space
		/// units, so dashes look the same in viewports of different scales. AutoCAD's default.
		/// </summary>
		/// <remarks>
		/// The name does not match the value: this is the value at which viewport scaling governs linetype scaling.
		/// </remarks>
		Normal = 1,
	}
}
