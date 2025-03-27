using Interpreter;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ProgramBreeder
{
	internal abstract class NodeCreator
	{
		protected Random r => Program.r;
		public abstract Node createTerminalNode(NodeClass cl, ProgramStatistics constrains);
		public abstract DirectiveNode createTerminalDirective(ProgramStatistics stats);
		public abstract NumericNode createTerminalNumeric(ProgramStatistics constrains);
		public abstract Node createPrototypeNode(NodeType type);
		public abstract Node createRandomNode(NodeClass cl, NodeTypeFrequencyProfile profile, ProgramStatistics constrains);
		public abstract Node createRandomNonTerminalNode(NodeClass cl, NodeType? parrentType, NodeTypeRelativizedFrequencyProfile profile, ProgramStatistics constrains);
		public abstract Node createRandomTree(NodeClass cl, NodeTypeFrequencyProfile profile, int depth, ProgramStatistics contrains);
		public abstract Node createRandomTree(NodeClass cl, NodeTypeRelativizedFrequencyProfile profile, int depth, NodeType? parrentType, ProgramStatistics contrains);

		private static Lazy<NodeCreator> defaultCreatorSingleton = new Lazy<NodeCreator>(() => new DefaultNodeCreator());

		public static NodeCreator defaultCreator() 
		{ 
			return defaultCreatorSingleton.Value;
		}

	}

	internal class DefaultNodeCreator : NodeCreator
	{
		/// <summary>
		/// Creates a new terminal node for given class.
		/// </summary>
		/// <param name="cl"></param>
		/// <returns></returns>
		public override Node createTerminalNode(NodeClass cl, ProgramStatistics stats)
		{
			switch (cl)
			{
				case NodeClass.directive:
					return createTerminalDirective(stats);
				case NodeClass.numeric:
					return createTerminalNumeric(stats);
				case NodeClass.boolean:
					return createTerminalBool(stats);
				default:
					throw new Exception();
			}
		}
		
		/// <summary>
		/// Creates a new terminal directive selected randomly from 
		/// terminalDirective, dirAssign, dirSetOutput, dirAddLast,	dirAddFirst, dirRemoveLast, dirRemoveFirst
		/// The nextDirective property will be set to terminalDirective (i.e. End;)
		/// </summary>
		/// <param name="cl"></param>
		/// <returns></returns>
		public override DirectiveNode createTerminalDirective(ProgramStatistics stats)
		{
			List<Func<DirectiveNode>> actions = new List<Func<DirectiveNode>>();
			List<double> probabilities = new List<double>();
			
			// terminal directive
			actions.Add(() => directiveTerminal.instance);
			probabilities.Add(1);

			// assign directive
			int variableIndex = r.Next(stats.maxVariableIndex + 1);	//allows to assign also to a new variable
			actions.Add(() =>
			{
				stats.logAssignedVariable(variableIndex);
				return new directiveAssign(new NumericConstant(variableIndex), createTerminalNumeric(stats));
			});
			probabilities.Add(50);

			// addFirst directive
			int listIndex = r.Next(stats.maxListIndex + 1); //allows to assign also to a new list
			actions.Add(() =>
			{
				stats.logAddedToList(listIndex);
				return new directiveAddFirst(new NumericConstant(listIndex), createTerminalNumeric(stats));
			});
			probabilities.Add(1);

			// addLast directive
			actions.Add(() =>
			{
				stats.logAddedToList(listIndex);
				return new directiveAddLast(new NumericConstant(listIndex), createTerminalNumeric(stats));
			});
			probabilities.Add(1);

			// setOutput directive
			if (stats.outputsCount > 0)    //the program has numeric outputs
			{
				int outputIndex = r.Next(stats.outputsCount);
				actions.Add(() => new directiveSetOutput(new NumericConstant(outputIndex), createTerminalNumeric(stats)));
				probabilities.Add(10);
			}

			// remove-from-list directive
			if (stats.maxListIndex > 0)    //the program did add to a list
			{
				int readlistIndex = r.Next(stats.maxListIndex);
				actions.Add(() => new directiveRemoveLast(new NumericConstant(readlistIndex)));
				probabilities.Add(1);

				actions.Add(() => new directiveRemoveFirst(new NumericConstant(readlistIndex)));
				probabilities.Add(1);
			}

			// increment-decrement directives
			if (stats.maxVariableIndex > 0) // some variables have been assigned
			{
				int variableReadIndex = r.Next(stats.maxVariableIndex);

				// increment directive
				actions.Add(() =>
				{
					return new directiveIncrement(new NumericConstant(variableReadIndex));
				});
				probabilities.Add(1);

				// decrement directive
				actions.Add(() =>
				{
					return new directiveDecrement(new NumericConstant(variableReadIndex));
				});
				probabilities.Add(1);
			}

			var res = ActionSelector.Select(actions.Zip(probabilities, (a, b) => (a, b)).ToList());
			res.setNextDirective(directiveTerminal.instance);
			return res;
		}

		/// <summary>
		/// 
		/// </summary>
		/// <param name="stats"></param>
		/// <returns></returns>
		public override NumericNode createTerminalNumeric(ProgramStatistics stats)
		{
			List<Func<NumericNode>> actions = new List<Func<NumericNode>>();
			List<double> probabilities = new List<double>();

			// numeric constant
			actions.Add(() => new NumericConstant(r.Next(10)));
			probabilities.Add(1);

			// read variable
			if (stats.maxVariableIndex > 0)	// some variable has been assigned
			{
				int variableIndex = r.Next(stats.maxVariableIndex);
				actions.Add(() => new ValueGetter(new NumericConstant(variableIndex)));
				probabilities.Add(1);
			}

			// read input
			if (stats.inputsCount > 0)    //the program has numeric inputs
			{
				int inputIndex = r.Next(stats.inputsCount);
				actions.Add(() => new ReadInputNode(inputIndex));
				if (stats.unreadInputs.Contains(inputIndex)) probabilities.Add(10);	// higher probability for inputs not yet read
				else probabilities.Add(1);
				stats.logInputRead(inputIndex);
			}

			// read list
			if (stats.maxListIndex > 0)    //the program did assign to local list
			{
				int listIndex = r.Next(stats.maxListIndex);
				actions.Add(() => new ListSizeGetter(new NumericConstant(listIndex)));
				probabilities.Add(1);

				actions.Add(() => new ListValueGetter(new NumericConstant(listIndex), new NumericConstant(r.Next(10))));
				probabilities.Add(1);

				actions.Add(() => new ListGetFirst(new NumericConstant(listIndex)));
				probabilities.Add(1);

				actions.Add(() => new ListGetLast(new NumericConstant(listIndex)));
				probabilities.Add(1);
			}

			return ActionSelector.Select(actions.Zip(probabilities, (a, b) => (a, b)).ToList());
		}

		public BoolNode createTerminalBool(ProgramStatistics stats)
		{
			// terminal bool nodes are not supported so this creates a bool subtree of depth 1 where the arguments are not boolan
			
			List<Func<BoolNode>> actions = new List<Func<BoolNode>>();
			List<double> probabilities = new List<double>();

			// == node
			actions.Add(() => new BoolEqualsOperator(createTerminalNumeric(stats), createTerminalNumeric(stats)));
			probabilities.Add(1);

			// <= node
			actions.Add(() => new BoolLessEqualOperator(createTerminalNumeric(stats), createTerminalNumeric(stats)));
			probabilities.Add(1);

			// < node
			actions.Add(() => new BoolLessOperator(createTerminalNumeric(stats), createTerminalNumeric(stats)));
			probabilities.Add(1);

			return ActionSelector.Select(actions.Zip(probabilities, (a, b) => (a, b)).ToList());
		}


		/// <summary>
		/// Creates a new non-terminal node for given class.
		/// </summary>
		/// <param name="cl"></param>
		/// <returns></returns>
		public Node createNonterminalNode(NodeClass cl, ProgramStatistics stats)
		{
			switch (cl)
			{
				case NodeClass.directive:
					return createNonterminalDirective(stats);
				case NodeClass.numeric:
					return createNonterminalNumeric(stats);
				case NodeClass.boolean:
					return createNonterminalBool(stats);
				default:
					throw new Exception();
			}
		}

		/// <summary>
		/// Creates a new non-constant node for given class. I.e. node that actually reads a variable
		/// </summary>
		/// <param name="cl"></param>
		/// <returns></returns>
		public Node createNonConstantNode(NodeClass cl, ProgramStatistics stats)
		{
			switch (cl)
			{
				case NodeClass.directive:
					throw new Exception();
				case NodeClass.numeric:
					return createNonConstantNumeric(stats);
				case NodeClass.boolean:
					return createNonConstantBool(stats);
				default:
					throw new Exception();
			}
		}

		/// <summary>
		/// Creates a new non-terminal directive selected randomly from 
		/// dirFor, dirForeach, dirWhile, dirIf, dirIfElse.
		/// The successor nodes will NOT be set by this method
		/// </summary>
		/// <param name="cl"></param>
		/// <returns></returns>
		public DirectiveNode createNonterminalDirective(ProgramStatistics stats)
		{
			List<Func<DirectiveNode>> actions = new List<Func<DirectiveNode>>();
			List<double> probabilities = new List<double>();

			// dirFor
			actions.Add(() =>
			{
				DirectiveNode node = new directiveFOR();
				int varIndex = stats.maxVariableIndex;
				stats.logAssignedVariable(varIndex);
				node.setSuccessor(new NumericConstant(varIndex), 0);    // we set the iterator variable to a fresh var
																		// other successors will be generated later
				return node;
			});
			probabilities.Add(1);

			if (stats.maxListIndex > 0)    //the program did assign to local list
			{
				// dirForeach
				actions.Add(() =>
				{
					DirectiveNode node = new directiveFOREACH();
					int listIndex = r.Next(stats.maxListIndex);
					node.setSuccessor(new NumericConstant(listIndex), 1);   // we set the list index rightaway, other successors will be generated later
					return node;
				});
				probabilities.Add(10);
			}

			// dirWhile
			actions.Add(() => {
				DirectiveNode node = new directiveWHILE();
				node.setSuccessor(createNonConstantBool(stats), 0);
				// we set the condition to be non trivial
				// other successors will be generated later
				return node;
			});
			probabilities.Add(10);

			// dirIf
			actions.Add(() => {
				DirectiveNode node = new directiveIF();
				node.setSuccessor(createNonConstantBool(stats), 0);
				// we set the condition to be non trivial (if (false), if (true))
				// other successors will be generated later
				return node;
			});
			probabilities.Add(30);  // higher probablity than for "for", "foreach" or "while"

			// dirIfElse
			actions.Add(() => {
				DirectiveNode node = new directiveIFELSE();
				node.setSuccessor(createNonConstantBool(stats), 0);
				// we set the condition to be non trivial (if (false), if (true))
				// other successors will be generated later
				return node;
			});
			probabilities.Add(15);

			return ActionSelector.Select(actions.Zip(probabilities, (a, b) => (a, b)).ToList());
		}

		/// <summary>
		/// Creates a new non-terminal numeric node selected randomly from 
		/// Log, Sin, Tan, Sqr,	Sqrt, Plus,	Minus, Div, Mod, Multiply
		/// /// The successor nodes will NOT be set by this method
		/// </summary>
		/// <param name="stats"></param>
		/// <returns></returns>
		public NumericNode createNonterminalNumeric(ProgramStatistics stats)
		{
			List<Func<NumericNode>> actions = new List<Func<NumericNode>>();
			List<double> probabilities = new List<double>();

			// Log
			actions.Add(() => new LogFunction());
			probabilities.Add(1);

			// Sin
			actions.Add(() => new SinFunction());
			probabilities.Add(1);

			// Tan
			actions.Add(() => new TanFunction());
			probabilities.Add(1);

			// Sqr
			actions.Add(() => new SquareFunction());
			probabilities.Add(1);

			// Sqrt
			actions.Add(() => new RootFunction());
			probabilities.Add(10);

			// Plus
			actions.Add(() => new PlusOperator());
			probabilities.Add(100);

			// Minus
			actions.Add(() => new MinusOperator());
			probabilities.Add(100);

			// Div
			actions.Add(() => new DivOperator());
			probabilities.Add(100);

			// Mod
			actions.Add(() => new ModOperator());
			probabilities.Add(50);

			// Multiply
			actions.Add(() => new MultiplyOperator());
			probabilities.Add(100);

			// Multiply
			actions.Add(() => new BoolToNumber());
			probabilities.Add(100);

			return ActionSelector.Select(actions.Zip(probabilities, (a, b) => (a, b)).ToList());
		}

		/// <summary>
		/// Creates a new non-constant boolean selected randomly from 
		/// Equals, Less, LessEq, AND, OR, XOR, NOT
		/// Some successor nodes might be set by this method
		/// </summary>
		/// <param name="cl"></param>
		/// <returns></returns>
		public BoolNode createNonConstantBool(ProgramStatistics stats)
		{
			List<Func<BoolNode>> actions = new List<Func<BoolNode>>();
			List<double> probabilities = new List<double>();

			// Equals
			actions.Add(() => new BoolEqualsOperator(createNonConstantNumeric(stats), createTerminalNumeric(stats)));
			probabilities.Add(100);

			// Less
			actions.Add(() => new BoolLessOperator(createNonConstantNumeric(stats), createTerminalNumeric(stats)));
			probabilities.Add(100);

			// LessEq
			actions.Add(() => new BoolLessEqualOperator(createNonConstantNumeric(stats), createTerminalNumeric(stats)));
			probabilities.Add(200);

			// AND
			actions.Add(() => new BoolANDOperator(createNonConstantBool(stats), createNonConstantBool(stats)));
			probabilities.Add(50);

			// OR
			actions.Add(() => new BoolOROperator(createNonConstantBool(stats), createNonConstantBool(stats)));
			probabilities.Add(50);

			// XOR
			actions.Add(() => new BoolXOROperator(createNonConstantBool(stats), createNonConstantBool(stats)));
			probabilities.Add(10);

			// NOT
			actions.Add(() => new BoolLogicNotOperator(createNonConstantBool(stats)));
			probabilities.Add(50);

			return ActionSelector.Select(actions.Zip(probabilities, (a, b) => (a, b)).ToList());
		}

		/// <summary>
		/// Creates a new non-terminal numeric node selected randomly from 
		/// Log, Sin, Tan, Sqr,	Sqrt, Plus,	Minus, Div, Mod, Multiply
		/// /// The successor nodes will NOT be set by this method
		/// </summary>
		/// <param name="stats"></param>
		/// <returns></returns>
		public NumericNode createNonConstantNumeric(ProgramStatistics stats)
		{
			List<Func<NumericNode>> actions = new List<Func<NumericNode>>();
			List<double> probabilities = new List<double>();

			// read variable
			if (stats.maxVariableIndex > 0) // some variable has been assigned
			{
				int variableIndex = r.Next(stats.maxVariableIndex);
				actions.Add(() => new ValueGetter(new NumericConstant(variableIndex)));
				probabilities.Add(1000);
			}

			// read input
			if (stats.inputsCount > 0)    //the program has numeric inputs
			{
				int inputIndex = r.Next(stats.inputsCount);
				actions.Add(() => new ReadInputNode(inputIndex));
				if (stats.unreadInputs.Contains(inputIndex)) probabilities.Add(1000); // higher probability for inputs not yet read
				else probabilities.Add(10);
				stats.logInputRead(inputIndex);
			}

			// read list
			if (stats.maxListIndex > 0)    //the program did assign to local list
			{
				int listIndex = r.Next(stats.maxListIndex);
				actions.Add(() => new ListSizeGetter(new NumericConstant(listIndex)));
				probabilities.Add(1);

				actions.Add(() => new ListValueGetter(new NumericConstant(listIndex), new NumericConstant(r.Next(10))));
				probabilities.Add(1);

				actions.Add(() => new ListGetFirst(new NumericConstant(listIndex)));
				probabilities.Add(1);

				actions.Add(() => new ListGetLast(new NumericConstant(listIndex)));
				probabilities.Add(1);
			}

			// Log
			actions.Add(() => new LogFunction(createNonConstantNumeric(stats)));
			probabilities.Add(1);

			// Sin
			actions.Add(() => new SinFunction(createNonConstantNumeric(stats)));
			probabilities.Add(1);

			// Tan
			actions.Add(() => new TanFunction(createNonConstantNumeric(stats)));
			probabilities.Add(1);

			// Sqr
			actions.Add(() => new SquareFunction(createNonConstantNumeric(stats)));
			probabilities.Add(1);

			// Sqrt
			actions.Add(() => new RootFunction(createNonConstantNumeric(stats)));
			probabilities.Add(10);

			// Plus
			actions.Add(() => new PlusOperator(createNonConstantNumeric(stats), createTerminalNumeric(stats)));
			probabilities.Add(100);

			// Minus
			actions.Add(() => new MinusOperator(createNonConstantNumeric(stats), createTerminalNumeric(stats)));
			probabilities.Add(100);

			// Div
			actions.Add(() => new DivOperator(createNonConstantNumeric(stats), createTerminalNumeric(stats)));
			probabilities.Add(50);

			// Mod
			actions.Add(() => new ModOperator(createNonConstantNumeric(stats), createTerminalNumeric(stats)));
			probabilities.Add(50);

			// Multiply
			actions.Add(() => new MultiplyOperator(createNonConstantNumeric(stats), createTerminalNumeric(stats)));
			probabilities.Add(100);

			// Bool to number
			actions.Add(() => new BoolToNumber(createNonConstantBool(stats)));
			probabilities.Add(100);

			return ActionSelector.Select(actions.Zip(probabilities, (a, b) => (a, b)).ToList());
		}

		/// <summary>
		/// Creates a new non-terminal boolean selected randomly from 
		/// Equals, Less, LessEq, AND, OR, XOR, NOT
		/// The successor nodes will NOT be set by this method
		/// </summary>
		/// <param name="cl"></param>
		/// <returns></returns>
		public BoolNode createNonterminalBool(ProgramStatistics stats)
		{
			//TODO select the probabilities from a profile. Also for other node types and methods
			List<Func<BoolNode>> actions = new List<Func<BoolNode>>();
			List<double> probabilities = new List<double>();

			// Equals
			actions.Add(() => new BoolEqualsOperator());
			probabilities.Add(100);

			// Less
			actions.Add(() => new BoolLessOperator());
			probabilities.Add(50);

			// LessEq
			actions.Add(() => new BoolLessEqualOperator());
			probabilities.Add(100);

			// AND
			actions.Add(() => new BoolANDOperator());
			probabilities.Add(50);

			// OR
			actions.Add(() => new BoolOROperator());
			probabilities.Add(50);

			// XOR
			actions.Add(() => new BoolXOROperator());
			probabilities.Add(20);

			// NOT
			actions.Add(() => new BoolLogicNotOperator());
			probabilities.Add(50);

			return ActionSelector.Select(actions.Zip(probabilities, (a, b) => (a, b)).ToList());
		}

		/// <summary>
		/// Creates new node of given type. The returned node is a prototype with default value. 
		/// E.g. for numeric constant it will always have a value zero, in case of node that requires successors, these seuccessors will be set to null. (It is necessarry to set them later.)
		/// </summary>
		/// <param name="type"></param>
		/// <returns></returns>
		public override Node createPrototypeNode(NodeType type)
		{
			return NodeFactory.createNode(type);
		}

		/// <summary>
		/// Creates a new fully initialized node whose type is selected randomly based on distribution in given NodeTypeFrequencyProfile object. Node that require value to be set (like numeric constants) will receive a random number between 0 and 10 as their value.
		/// If the node requires successors to be specified, such successors will be created and default-value-node will be used.
		/// </summary>
		/// <param name="cl"></param>
		/// <param name="profile"></param>
		/// <returns></returns>
		public override Node createRandomNode(NodeClass cl, NodeTypeFrequencyProfile profile, ProgramStatistics stats)
		{
			// todo use the profile for probabilities

			List<Func<Node>> actions = new List<Func<Node>>();
			List<double> probabilities = new List<double>();

			actions.Add(() => createNonterminalNode(cl, stats));
			probabilities.Add(1);

			actions.Add(() => createTerminalNode(cl, stats));
			probabilities.Add(2);

			return ActionSelector.Select(actions.Zip(probabilities, (a, b) => (a, b)).ToList());
		}

		/// <summary>
		/// Creates a new fully initialized node whose type is selected randomly based on distribution in given NodeTypeFrequencyProfile object. Node that require value to be set (like numeric constants) will receive a random number between 0 and 10 as their value.
		/// If the node requires successors to be specified, such successors will be created and default-value-node will be used.
		/// </summary>
		/// <param name="cl"></param>
		/// <param name="profile"></param>
		/// <returns></returns>
		public override Node createRandomNonTerminalNode(NodeClass cl, NodeType? parrentType, NodeTypeRelativizedFrequencyProfile profile, ProgramStatistics stats)
		{
			switch (cl)
			{
				case NodeClass.directive:
					return createNonterminalDirective(stats);
				case NodeClass.numeric:
					return createNonterminalNumeric(stats);
				case NodeClass.boolean:
					return createNonterminalBool(stats);
				default:
					throw new NotImplementedException();
			}
		}

		/// <summary>
		/// Creates a tree of fully instantiated nodes with given depth. Nodes at the leaf level will be default-value-nodes.
		/// </summary>
		/// <param name="cl"></param>
		/// <param name="profile"></param>
		/// <param name="depth"></param>
		/// <returns></returns>
		public override Node createRandomTree(NodeClass cl, NodeTypeFrequencyProfile profile, int depth, ProgramStatistics contrains)
		{
			if (depth == 0)
				return createTerminalNode(cl, contrains);
			Node root = createRandomNode(cl, profile, contrains);
			foreach (var slot in root.successors.getSlots())
			{
				if (slot.nodeConnectedToSlot != null) continue; // some successors might already be assigned
				slot.setNodeConnectedToSlot(createRandomTree(slot.argumentClass, profile, depth - 1, contrains));
			}
			return root;
		}

		/// <summary>
		/// Creates a tree of fully instantiated nodes with given depth. Nodes at the leaf level will be default-value-nodes.
		/// </summary>
		/// <param name="cl"></param>
		/// <param name="profile"></param>
		/// <param name="depth"></param>
		/// <returns></returns>
		public override Node createRandomTree(NodeClass cl, NodeTypeRelativizedFrequencyProfile profile, int depth, NodeType? parrentType, ProgramStatistics contrains)
		{
			if (depth == 0)
				return createTerminalNode(cl, contrains);
			Node root = createRandomNonTerminalNode(cl, parrentType, profile, contrains);

			foreach (var slot in root.successors.getSlots())
			{
				slot.setNodeConnectedToSlot(createRandomTree(slot.argumentClass, profile, depth - 1, root?.type, contrains));
			}
			return root;
		}

	}
}


