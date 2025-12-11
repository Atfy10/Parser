using System;
using System.Diagnostics.Metrics;
using System.IO;
using System.Text;

namespace ParserProject
{
    class Program
    {
        static string LoadFile(string path)
        {
            try
            {
                return File.ReadAllText(path, Encoding.UTF8);
            }
            catch (FileNotFoundException)
            {
                Console.WriteLine($"File '{path}' not found");
                return null;
            }
        }

        static void Main(string[] args)
        {
            Console.WriteLine("=== Mini-C Compiler - Lexer & Parser ===\n");

            // يمكنك تغيير اسم الملف هنا
            string filePath = "D:\\Abdulrahman\\Study\\College Files\\Compiler\\Parser\\Parser\\program.c";

            // إذا تم تمرير ملف من command line
            if (args.Length > 0)
            {
                filePath = args[0];
            }

            string code = LoadFile(filePath);
            if (code == null)
            {
                Console.WriteLine("\nPress any key to exit...");
                Console.ReadKey();
                Environment.Exit(1);
            }

            Console.WriteLine("Source code:");
            Console.WriteLine("─────────────────────────────────────");
            Console.WriteLine(code);
            Console.WriteLine("─────────────────────────────────────\n");

            // ============ LEXER ============
            Console.WriteLine("Tokens:");
            Console.WriteLine("─────────────────────────────────────");
            Lexer lexer = new Lexer(code);
            var tokens = lexer.Tokenize();

            for (int i = 0; i < tokens.Count - 1; i++)
            {
                Console.WriteLine($"  {tokens[i]}");
            }
            Console.WriteLine("─────────────────────────────────────\n");

            // ============ PARSER ============
            Console.WriteLine("Parsing...");
            Console.WriteLine("─────────────────────────────────────");
            try
            {
                Parser parser = new Parser(tokens);
                parser.Parse();
            }
            catch (Exception e)
            {
                Console.WriteLine($"\n❌ PARSING FAILED: {e.Message}");
            }

            Console.WriteLine("\nPress any key to exit...");
            Console.ReadKey();
        }
    }
}