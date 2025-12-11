using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace ParserProject
{
    // ==================== TOKEN ====================
    public class Token
    {
        public string Type { get; set; }
        public string Value { get; set; }

        public Token(string type, string value)
        {
            Type = type;
            Value = value;
        }

        public override string ToString()
        {
            return $"<{Type}, {Value}>";
        }
    }

    // ==================== LEXER ====================
    public class Lexer
    {
        private static readonly HashSet<string> Keywords = new HashSet<string>
        {
            "int", "main", "if", "else", "return", "void", "for", "while"
        };

        private static readonly HashSet<string> Operators = new HashSet<string>
        {
            "==", "!=", "<=", ">=", "<", ">",
            "=", "+=", "-=", "*=", "/=",
            "+", "-", "*", "/", "++", "--",
            ";", ",", "(", ")", "{", "}", "[", "]"
        };

        private static readonly Dictionary<string, HashSet<string>> TokenMap = new Dictionary<string, HashSet<string>>
        {
            { "KEYWORD", Keywords },
            { "OP_RELATIONAL", new HashSet<string> { "==", "!=", "<", ">", "<=", ">=" } },
            { "OP_ASSIGN", new HashSet<string> { "=" } },
            { "OP_COMPOUND_ASSIGN", new HashSet<string> { "+=", "-=", "*=", "/=" } },
            { "OP_ARITHMETIC", new HashSet<string> { "+", "-", "*", "/" } },
            { "SPECIAL_CHAR", new HashSet<string> { ";", ",", "(", ")", "{", "}", "[", "]" } }
        };

        private string text;
        private int pos;
        private char? currentChar;

        public Lexer(string text)
        {
            this.text = text;
            pos = 0;
            currentChar = text.Length > 0 ? text[0] : (char?)null;
        }

        private void Advance()
        {
            pos++;
            currentChar = pos < text.Length ? text[pos] : (char?)null;
        }

        private char? Peek(int offset = 1)
        {
            int peekPos = pos + offset;
            return peekPos < text.Length ? text[peekPos] : (char?)null;
        }

        private void SkipWhitespace()
        {
            while (currentChar.HasValue && char.IsWhiteSpace(currentChar.Value))
            {
                Advance();
            }
        }

        private void SkipComment()
        {
            // Single-line comment
            if (currentChar == '/' && Peek() == '/')
            {
                while (currentChar.HasValue && currentChar != '\n')
                {
                    Advance();
                }
                Advance(); // skip newline
            }
            // Multi-line comment
            else if (currentChar == '/' && Peek() == '*')
            {
                Advance(); Advance(); // skip /*
                while (currentChar.HasValue && !(currentChar == '*' && Peek() == '/'))
                {
                    Advance();
                }
                Advance(); Advance(); // skip */
            }
        }

        private Token Identifier()
        {
            StringBuilder result = new StringBuilder();
            while (currentChar.HasValue && (char.IsLetterOrDigit(currentChar.Value) || currentChar == '_'))
            {
                result.Append(currentChar);
                Advance();
            }
            string word = result.ToString();
            return Keywords.Contains(word) ? new Token("KEYWORD", word) : new Token("IDENTIFIER", word);
        }

        private Token Number()
        {
            StringBuilder result = new StringBuilder();
            bool isFloat = false;

            while (currentChar.HasValue && char.IsDigit(currentChar.Value))
            {
                result.Append(currentChar);
                Advance();
            }

            if (currentChar == '.')
            {
                isFloat = true;
                result.Append('.');
                Advance();
                while (currentChar.HasValue && char.IsDigit(currentChar.Value))
                {
                    result.Append(currentChar);
                    Advance();
                }
            }

            return new Token(isFloat ? "FLOAT_LITERAL" : "INT_LITERAL", result.ToString());
        }

        private Token Operator()
        {
            var sortedOps = Operators.OrderByDescending(op => op.Length);
            foreach (var op in sortedOps)
            {
                if (pos + op.Length <= text.Length && text.Substring(pos, op.Length) == op)
                {
                    pos += op.Length;
                    currentChar = pos < text.Length ? text[pos] : (char?)null;

                    foreach (var kvp in TokenMap)
                    {
                        if (kvp.Value.Contains(op))
                        {
                            return new Token(kvp.Key, op);
                        }
                    }
                    return new Token("OPERATOR", op);
                }
            }
            throw new Exception($"Unknown operator at pos {pos}");
        }

        private Token GetNextToken()
        {
            while (currentChar.HasValue)
            {
                // Skip whitespace
                if (char.IsWhiteSpace(currentChar.Value))
                {
                    SkipWhitespace();
                    continue;
                }

                // Skip comments
                if (currentChar == '/' && (Peek() == '/' || Peek() == '*'))
                {
                    SkipComment();
                    continue;
                }

                // Identifier or keyword
                if (char.IsLetter(currentChar.Value) || currentChar == '_')
                {
                    return Identifier();
                }

                // Number
                if (char.IsDigit(currentChar.Value))
                {
                    return Number();
                }

                // Operator / special char
                if ("(){}[];=+-*/<>!,".Contains(currentChar.Value))
                {
                    return Operator();
                }

                throw new Exception($"Invalid char '{currentChar}' at pos {pos}");
            }
            return new Token("EOF", "EOF");
        }

        public List<Token> Tokenize()
        {
            List<Token> tokens = new List<Token>();
            while (true)
            {
                Token tok = GetNextToken();
                tokens.Add(tok);
                if (tok.Type == "EOF")
                    break;
            }
            return tokens;
        }
    }

    // ==================== PARSER ====================
    public class ParserError : Exception
    {
        public ParserError(string message) : base(message) { }
    }

    public class Parser
    {
        private List<Token> tokens;
        private int pos;
        private Token current;
        private HashSet<string> symbolTable;

        public Parser(List<Token> tokens)
        {
            this.tokens = tokens;
            pos = 0;
            current = tokens[0];
            symbolTable = new HashSet<string>();
        }

        private void Advance()
        {
            pos++;
            if (pos < tokens.Count)
            {
                current = tokens[pos];
            }
        }

        private Token Eat(string type = null, string value = null)
        {
            if (type != null && current.Type != type)
            {
                throw new ParserError($"Expected {type}, got {current.Type}");
            }
            if (value != null && current.Value != value)
            {
                throw new ParserError($"Expected '{value}', got '{current.Value}'");
            }
            Token tok = current;
            Advance();
            return tok;
        }

        // ---------------- PROGRAM ----------------
        public void Parse()
        {
            Program();
            Console.WriteLine("\n✅ PARSING SUCCESSFUL — Syntax is correct!");
        }

        private void Program()
        {
            Eat("KEYWORD", "int");
            Eat("KEYWORD", "main");
            Eat("SPECIAL_CHAR", "(");
            Eat("SPECIAL_CHAR", ")");
            Eat("SPECIAL_CHAR", "{");
            StatementList();
            Eat("SPECIAL_CHAR", "}");
        }

        private void StatementList()
        {
            while (current.Value != "}")
            {
                if (current.Type == "EOF")
                {
                    throw new ParserError("Unexpected EOF in block");
                }
                Statement();
            }
        }

        // ---------------- STATEMENTS ----------------
        private void Statement()
        {
            Token tok = current;
            if (tok.Type == "KEYWORD")
            {
                switch (tok.Value)
                {
                    case "int":
                        Declaration();
                        break;
                    case "return":
                        ReturnStmt();
                        break;
                    case "if":
                        IfStmt();
                        break;
                    case "for":
                        ForStmt();
                        break;
                    case "while":
                        WhileStmt();
                        break;
                }
            }
            else if (tok.Type == "IDENTIFIER")
            {
                Assignment();
            }
            else if (tok.Value == "{")
            {
                Eat("SPECIAL_CHAR", "{");
                StatementList();
                Eat("SPECIAL_CHAR", "}");
            }
            else
            {
                throw new ParserError($"Invalid statement start: {tok}");
            }
        }

        private void Declaration()
        {
            Eat("KEYWORD", "int");
            string varName = Eat("IDENTIFIER").Value;
            symbolTable.Add(varName);

            while (current.Value == ",")
            {
                Eat("SPECIAL_CHAR", ",");
                varName = Eat("IDENTIFIER").Value;
                symbolTable.Add(varName);
            }
            Eat("SPECIAL_CHAR", ";");
            Console.WriteLine("  ✓ Declaration");
        }

        private void Assignment()
        {
            string varName = Eat("IDENTIFIER").Value;
            if (!symbolTable.Contains(varName))
            {
                throw new ParserError($"Variable '{varName}' used before declaration");
            }
            Eat("OP_ASSIGN", "=");
            Expression();
            Eat("SPECIAL_CHAR", ";");
            Console.WriteLine("  ✓ Assignment");
        }

        private void ReturnStmt()
        {
            Eat("KEYWORD", "return");
            Expression();
            Eat("SPECIAL_CHAR", ";");
            Console.WriteLine("  ✓ Return statement");
        }

        private void IfStmt()
        {
            Eat("KEYWORD", "if");
            Eat("SPECIAL_CHAR", "(");
            Expression();
            Eat("SPECIAL_CHAR", ")");
            BlockOrStatement();
            if (current.Value == "else")
            {
                Eat("KEYWORD", "else");
                BlockOrStatement();
            }
            Console.WriteLine("  ✓ If statement");
        }

        private void ForStmt()
        {
            Eat("KEYWORD", "for");
            Eat("SPECIAL_CHAR", "(");

            // init
            if (current.Type == "KEYWORD" && current.Value == "int")
            {
                Declaration();
            }
            else if (current.Value != ";")
            {
                AssignmentOrExpression();
                Eat("SPECIAL_CHAR", ";");
            }
            else
            {
                Eat("SPECIAL_CHAR", ";");
            }

            // condition
            if (current.Value != ";")
            {
                Expression();
                Eat("SPECIAL_CHAR", ";");
            }
            else
            {
                Eat("SPECIAL_CHAR", ";");
            }

            // update
            if (current.Value != ")")
            {
                AssignmentOrExpression();
            }

            Eat("SPECIAL_CHAR", ")");
            BlockOrStatement();
            Console.WriteLine("  ✓ For loop");
        }

        private void WhileStmt()
        {
            Eat("KEYWORD", "while");
            Eat("SPECIAL_CHAR", "(");
            Expression();
            Eat("SPECIAL_CHAR", ")");
            BlockOrStatement();
            Console.WriteLine("  ✓ While loop");
        }

        private void BlockOrStatement()
        {
            if (current.Value == "{")
            {
                Eat("SPECIAL_CHAR", "{");
                StatementList();
                Eat("SPECIAL_CHAR", "}");
            }
            else
            {
                Statement();
            }
        }

        // ---------------- EXPRESSIONS ----------------
        private void AssignmentOrExpression()
        {
            if (current.Type == "IDENTIFIER" && PeekValue() == "=")
            {
                Assignment();
            }
            else
            {
                Expression();
            }
        }

        private void Expression()
        {
            Term();
            while (new[] { "+", "-", "<", ">", "<=", ">=", "==", "!=" }.Contains(current.Value))
            {
                Advance();
                Term();
            }
        }

        private void Term()
        {
            Factor();
            while (new[] { "*", "/" }.Contains(current.Value))
            {
                Advance();
                Factor();
            }
        }

        private void Factor()
        {
            Token tok = current;
            if (tok.Type == "INT_LITERAL" || tok.Type == "FLOAT_LITERAL")
            {
                Advance();
            }
            else if (tok.Type == "IDENTIFIER")
            {
                if (!symbolTable.Contains(tok.Value))
                {
                    throw new ParserError($"Variable '{tok.Value}' used before declaration");
                }
                Advance();
            }
            else if (tok.Value == "(")
            {
                Eat("SPECIAL_CHAR", "(");
                Expression();
                Eat("SPECIAL_CHAR", ")");
            }
            else
            {
                throw new ParserError($"Invalid factor: {tok}");
            }
        }

        private string PeekValue()
        {
            if (pos + 1 < tokens.Count)
            {
                return tokens[pos + 1].Value;
            }
            return null;
        }
    }
}