using Antlr4.Runtime;
using Antlr4.Runtime.Misc;
using Antlr4.Runtime.Tree;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using unvell.ReoGrid.Formula;
using static excelParser;

namespace unvell.ReoGrid.MyFormula
{
    class EvalVisitor : excelBaseVisitor<STNode>
    {

        private IWorkbook workbook;
        private Worksheet worksheet;

        public EvalVisitor(IWorkbook workbook, Worksheet curWorksheet)
        {
            this.worksheet = curWorksheet;
            this.workbook = workbook;
        }

        public STNode Evaluate(string expression)
        {
            STNode ret;
            // 创建词法分析器
            var lexer = new excelLexer(new AntlrInputStream(expression));
            var tokens = new CommonTokenStream(lexer);
            // 创建语法分析器，传入词法分析器的输出的token流
            var parser = new excelParser(tokens);
            // 用 visitor 模式解析表达式
            ret = this.Visit(parser.expression());
            return ret;
        }

        public STNode CreateNode(FormulaValue Value, STNodeType type, int start, int len, List<STNode> nodes)
        {
            switch (type)
            {
                case STNodeType.NUMBER:
                    string text = Value;
                    return double.TryParse(text, out var v) ? new STNumberNode(v, start, len) : null;

                case STNodeType.IDENTIFIER:
                    return new STIdentifierNode(null, Value, start, len);

                case STNodeType.STRING:
                    return new STStringNode(Value, start, len);

                case STNodeType.RANGE:
                    return new STRangeNode(null, new RangePosition(((string)Value)), start, len);

                case STNodeType.CELL:
                    return new STCellNode(null, new CellPosition(Value), type, start, len);
                //return new STCellNode(null, new CellPosition("A2"), type, start, len);
                case STNodeType.FUNCTION_CALL:
                    return new STFunctionNode(Value, start, len, nodes);

                default:
                    return new STNode(type, start, len, nodes);
            }
        }



        public override STNode VisitNumber([NotNull] excelParser.NumberContext context)
        {
            String Value = context.GetText();
            return CreateNode(Value, STNodeType.NUMBER, context.Start.StartIndex, Value.Length, null);
        }

        public override STNode VisitText([NotNull] TextContext context)
        {
            STStringNode ret = null;
            String val = context.STRING().GetText();
            ret = (STStringNode)CreateNode(val, STNodeType.STRING, context.Start.StartIndex, val.Length, null);
            return ret;
        }

        public override STNode VisitCell_Ref([NotNull] Cell_RefContext context)
        {
            STCellNode ret = null;
            String[] cell_pos = context.CELL_REFERENCE().GetText().Split('!');
            if(cell_pos.Length == 1)
            {
                String pos = cell_pos[0];
                ret = (STCellNode)CreateNode(pos, STNodeType.CELL,
                    context.Start.StartIndex, pos.Length, null);
                ret.Worksheet = worksheet;
                ret.Position = new CellPosition(pos);
            }
            else if (cell_pos.Length == 2)
            {
                String sheetName = cell_pos[0];
                String pos = cell_pos[1];

                ret = (STCellNode)CreateNode(pos, STNodeType.CELL,
                    context.Start.StartIndex, pos.Length, null);
                ret.Worksheet = workbook.GetWorksheetByName(sheetName);
                ret.Position = new CellPosition(pos);
            }

            return ret;
        }

        /* Not implement all */
        public override STNode VisitRange_Ref([NotNull] Range_RefContext context)
        {
            STNode ret = null;
            String range = context.RANGE_REFERENCE().GetText();
            ret = CreateNode(range, STNodeType.RANGE, context.Start.StartIndex, range.Length, null);
            return ret;
        }

        public override STNode VisitChildren(IRuleNode node)
        {
            STNode ret = null;
            List<STNode> children = new List<STNode>();
            for (int i = 0; i < node.ChildCount; i ++)
            {
                STNode t = Visit(node.GetChild(i));
                children.Add(t);
            }
            ret = CreateNode(null, STNodeType.SUB_EXPR, 0, 0, children);
            return ret;
            
        }

        public override STNode VisitArgumentList([NotNull] ArgumentListContext context)
        {
            STNode ret = null;
            ret = VisitChildren(context);
            //ret = base.VisitArgumentList(context);
            return ret;
        }

        #region Expression

        public override STNode VisitConnect([NotNull] ConnectContext context)
        {
            STNode ret = null;
            STNode left = (STNode)Visit(context.expression(0));
            STNode right = (STNode)Visit(context.expression(1));

            List<STNode> children = new List<STNode>();
            children.Add(left);
            children.Add(right);

            ret = CreateNode("&", STNodeType.CONNECT, context.Start.StartIndex, "&".Length, children);
            return ret;
        }

        public override STNode VisitMulDiv([NotNull] excelParser.MulDivContext context)
        {
            // context 包含了当前节点的信息
            // context.expr(0) 和 context.expr(1) 分别表示加减法的两个操作数
            // 访问子节点，获取操作数的值
            STNode ret = null;
            STNode left = (STNode)Visit(context.expression(0));
            STNode right = (STNode)Visit(context.expression(1));

            List<STNode> children = new List<STNode>();
            children.Add(left);
            children.Add(right);

            if (context.op.Text == "*")
            {
                ret = CreateNode(null, STNodeType.MUL, context.Start.StartIndex, "*".Length, children);
            }
            else if (context.op.Text == "/")
            {
                ret = CreateNode(null, STNodeType.DIV, context.Start.StartIndex, "/".Length, children);
            }

            return ret;
        }

        public override STNode VisitAddSub([NotNull] excelParser.AddSubContext context)
        {
            // context 包含了当前节点的信息
            // context.expr(0) 和 context.expr(1) 分别表示加减法的两个操作数
            // 访问子节点，获取操作数的值
            STNode ret = null;
            STNode left = (STNode)Visit(context.expression(0));
            STNode right = (STNode)Visit(context.expression(1));

            List<STNode> children = new List<STNode>();
            children.Add(left);
            children.Add(right);
            if (context.op.Text == "+")
            {
                ret = CreateNode(null, STNodeType.ADD, context.Start.StartIndex, "+".Length, children);
            }
            else if (context.op.Text == "-")
            {
                ret = CreateNode(null, STNodeType.SUB, context.Start.StartIndex, "-".Length, children);
            }


            return ret;
        }

        public override STNode VisitSub_Expr([NotNull] excelParser.Sub_ExprContext context)
        {
            return Visit(context.expression());
        }

        public override STNode VisitUnaryOp([NotNull] excelParser.UnaryOpContext context)
        {
            STNode ret;
            STNode left = (STNode)Visit(context.expression());
            List<STNode> children = new List<STNode>();
            children.Add(left);
            if (context.op.Text == "-")
            {
                ret = CreateNode(null, STNodeType.UNARY_MINUS, context.Start.StartIndex, "+".Length, children);
            }
            else
            {
                ret = null;
                Console.WriteLine("Unsupport operation for UnaryOp");
            }
            return ret;
        }


        public override STNode VisitEqual([NotNull] EqualContext context)
        {
            STNode ret = null;
            STNode left = Visit(context.expression(0));
            STNode right = Visit(context.expression(1));
            List<STNode> children = new List<STNode>();
            children.Add(left);
            children.Add(right);

            ret = CreateNode(FormulaValue.False, STNodeType.EQUALS, context.Start.StartIndex, "==".Length, children);

            return ret;
        }
        #endregion



        #region Function
        /* Function Node Create */

        public override STNode VisitHEX2DEC([NotNull] HEX2DECContext context)
        {
            STNode ret = null;

            STNode val = Visit(context.expression());

            List<STNode> children = new List<STNode>();
            children.Add(val);
            ret = CreateNode("HEX2DEC", STNodeType.FUNCTION_CALL, context.Start.StartIndex, "HEX2DEC".Length, children);
            return ret;
        }

        public override STNode VisitDEC2HEX([NotNull] DEC2HEXContext context)
        {
            STNode ret = null;

            STNode val = Visit(context.expression());

            List<STNode> children = new List<STNode>();
            children.Add(val);
            ret = CreateNode("DEC2HEX", STNodeType.FUNCTION_CALL, context.Start.StartIndex, "DEC2HEX".Length, children);
            return ret;
        }

 
        public override STNode VisitIF([NotNull] IFContext context)
        {
            STNode ret = null;
            STNode expr = Visit(context.expression(0));
            STNode valTrue = Visit(context.expression(1));
            STNode ValFalse = Visit(context.expression(2));
            List<STNode> children = new List<STNode>();
            children.Add(expr);
            children.Add(valTrue);
            children.Add(ValFalse);
            ret = CreateNode("IF", STNodeType.FUNCTION_CALL, context.Start.StartIndex, "IF".Length + 1, children);
            return ret;
        }

        public override STNode VisitSUM([NotNull] SUMContext context)
        {
            STNode ret = null;
            STNode expr = Visit(context.argumentList());
            List<STNode> children = new List<STNode>();
            foreach (STNode t in expr.Children)
            {
                if (t != null)
                {
                    children.Add(t);
                }

            }

            ret = CreateNode("SUM", STNodeType.FUNCTION_CALL, context.Start.StartIndex, "SUM".Length, children);
            return ret;
        }

        public override STNode VisitABS([NotNull] ABSContext context)
        {
            STNode ret = null;

            STNode expr = Visit(context.expression());

            List<STNode> children = new List<STNode>();
            children.Add(expr);
            ret = CreateNode("ABS", STNodeType.FUNCTION_CALL, context.Start.StartIndex, "ABS".Length, children);

            return ret;
        }

        public override STNode VisitMAX([NotNull] MAXContext context)
        {
            STNode ret = null;
            STNode expr = Visit(context.argumentList());
            List<STNode> children = new List<STNode>();
            foreach (STNode t in expr.Children)
            {
                if (t != null)
                {
                    children.Add(t);
                }

            }

            ret = CreateNode("MAX", STNodeType.FUNCTION_CALL, context.Start.StartIndex, "MAX".Length, children);
            return ret;
        }

        public override STNode VisitMIN([NotNull] MINContext context)
        {
            STNode ret = null;
            STNode expr = Visit(context.argumentList());
            List<STNode> children = new List<STNode>();
            foreach (STNode t in expr.Children)
            {
                if (t != null)
                {
                    children.Add(t);
                }

            }

            ret = CreateNode("MIN", STNodeType.FUNCTION_CALL, context.Start.StartIndex, "MIN".Length, children);
            return ret;
        }

        public override STNode VisitAVERAGE([NotNull] AVERAGEContext context)
        {
            STNode ret = null;
            STNode expr = Visit(context.argumentList());
            List<STNode> children = new List<STNode>();
            foreach (STNode t in expr.Children)
            {
                if (t != null)
                {
                    children.Add(t);
                }

            }

            ret = CreateNode("AVERAGE", STNodeType.FUNCTION_CALL, context.Start.StartIndex, "AVERAGE".Length, children);
            return ret;
        }

        public override STNode VisitCOUNT([NotNull] COUNTContext context)
        {
            STNode ret = null;
            STNode expr = Visit(context.argumentList());
            List<STNode> children = new List<STNode>();
            foreach (STNode t in expr.Children)
            {
                if (t != null)
                {
                    children.Add(t);
                }

            }

            ret = CreateNode("COUNT", STNodeType.FUNCTION_CALL, context.Start.StartIndex, "COUNT".Length, children);
            return ret;
        }

        public override STNode VisitLOG([NotNull] LOGContext context)
        {
            STNode ret = null;
            STNode expr = Visit(context.expression());
            List<STNode> children = new List<STNode>();
            children.Add(expr);
            ret = CreateNode("LOG", STNodeType.FUNCTION_CALL, context.Start.StartIndex, "LOG".Length, children);
            return ret;
        }

        public override STNode VisitEXP([NotNull] EXPContext context)
        {
            STNode ret = null;
            STNode expr = Visit(context.expression());
            List<STNode> children = new List<STNode>();
            children.Add(expr);
            ret = CreateNode("EXP", STNodeType.FUNCTION_CALL, context.Start.StartIndex, "EXP".Length, children);
            return ret;
        }

        public override STNode VisitROUND([NotNull] ROUNDContext context)
        {
            STNode ret = null;
            STNode expr = Visit(context.argumentList());
            List<STNode> children = new List<STNode>(); 
            foreach(STNode t in expr.Children)
            {
                if(t != null)
                {
                    children.Add(t);
                }
                
            }
            
            ret = CreateNode("ROUND", STNodeType.FUNCTION_CALL, context.Start.StartIndex, "ROUND".Length, children);
            return ret;
        }

        #endregion
    }


}
