using ACadSharp.Attributes;

namespace ACadSharp.Objects.Evaluations;

public partial class EvaluationGraph
{
	/// <summary>
	/// Represents a graph node of a <see cref="EvaluationGraph"/>.
	/// </summary>
	public class Node
	{
		/// <summary>
		/// Unknown
		/// </summary>
		[DxfCodeValue(92)]
		public int Data1 { get; internal set; }

		/// <summary>
		/// Unknown
		/// </summary>
		[DxfCodeValue(92)]
		public int Data2 { get; internal set; }

		/// <summary>
		/// Unknown
		/// </summary>
		[DxfCodeValue(92)]
		public int Data3 { get; internal set; }

		/// <summary>
		/// Unknown
		/// </summary>
		[DxfCodeValue(92)]
		public int Data4 { get; internal set; }

		/// <summary>
		/// Gets a <see cref="EvaluationExpression"/> associated with this <see cref="Node"/>.
		/// </summary>
		[DxfCodeValue(360)]
		public EvaluationExpression Expression
		{
			get
			{
				return this._expression;
			}
			set
			{
				if (value != null)
				{
					this._evaluationGraph?.Document?.AddCadObject(value);
				}

				if (this._expression != null)
				{
					this._evaluationGraph?.Document?.RemoveCadObject(this._expression);
				}

				this._expression = value;
				if (value != null)
				{
					value.Owner = this._evaluationGraph;
				}
			}
		}

		/// <summary>
		/// Gets or sets the flags of this <see cref="Node"/>.
		/// </summary>
		[DxfCodeValue(93)]
		public NodeFlags Flags { get; set; }

		/// <summary>
		/// Gets or sets the index of the next <see cref="Node"/> in the list of
		/// graph nodes in the owning <see cref="EvaluationGraph"/>.
		/// </summary>
		[DxfCodeValue(95)]
		public int Id { get; set; }

		/// <summary>
		/// Gets or sets the index of this <see cref="Node"/> in the list of
		/// graph nodes in the owning <see cref="EvaluationGraph"/>.
		/// </summary>
		[DxfCodeValue(91)]
		public int Index { get; set; }

		private EvaluationExpression _expression;

		private EvaluationGraph _evaluationGraph;

		public Node(EvaluationGraph evaluationGraph)
		{
			this._evaluationGraph = evaluationGraph;
		}

		/// <summary>
		/// Creates a deep copy of this <see cref="Node"/>.
		/// </summary>
		/// <returns>A deep copy of this <see cref="Node"/>, the copy does not belong to a graph.</returns>
		public Node Clone()
		{
			return this.Clone(null);
		}

		internal Node Clone(EvaluationGraph owner)
		{
			Node clone = (Node)this.MemberwiseClone();

			//The copy must not share the expression or the graph, assigning the expression updates the document of the graph
			clone._evaluationGraph = owner;
			clone._expression = null;
			clone.Expression = (EvaluationExpression)this._expression?.Clone();

			return clone;
		}
	}
}