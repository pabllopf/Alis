using System;
using System.Collections.Generic;

namespace Alis.App.Engine.Editor
{
    /// <summary>Semantic categories used by the C# syntax highlighter.</summary>
    public enum CodeTokenKind
    {
        /// <summary>
        /// The plain code token kind
        /// </summary>
        Plain,
        /// <summary>
        /// The identifier code token kind
        /// </summary>
        Identifier,
        /// <summary>
        /// The keyword code token kind
        /// </summary>
        Keyword,
        /// <summary>
        /// The type name code token kind
        /// </summary>
        TypeName,
        /// <summary>
        /// The method code token kind
        /// </summary>
        Method,
        /// <summary>
        /// The string code token kind
        /// </summary>
        String,
        /// <summary>
        /// The comment code token kind
        /// </summary>
        Comment,
        /// <summary>
        /// The number code token kind
        /// </summary>
        Number,
        /// <summary>
        /// The preprocessor code token kind
        /// </summary>
        Preprocessor,
        /// <summary>
        /// The punctuation code token kind
        /// </summary>
        Punctuation
    }

    /// <summary>One highlighted source range.</summary>
    public readonly struct CodeToken
    {
        /// <summary>Initializes a token range.</summary>
        public CodeToken(int start, int length, CodeTokenKind kind)
        {
            Start = start;
            Length = length;
            Kind = kind;
        }

        /// <summary>Gets the zero-based start character index.</summary>
        public int Start { get; }

        /// <summary>Gets the character length.</summary>
        public int Length { get; }

        /// <summary>Gets the token category.</summary>
        public CodeTokenKind Kind { get; }
    }

    /// <summary>
    ///     Lightweight lexer for C# source highlighting. It recognizes comments, strings, character
    ///     literals, preprocessor directives, numbers, keywords, identifiers, type names and calls.
    /// </summary>
    public static class CSharpSyntaxHighlighter
    {
        /// <summary>
        /// The ordinal
        /// </summary>
        private static readonly HashSet<string> Keywords = new HashSet<string>(StringComparer.Ordinal)
        {
            "abstract", "as", "base", "bool", "break", "byte", "case", "catch", "char", "checked",
            "class", "const", "continue", "decimal", "default", "delegate", "do", "double", "else",
            "enum", "event", "explicit", "extern", "false", "finally", "fixed", "float", "for",
            "foreach", "goto", "if", "implicit", "in", "int", "interface", "internal", "is", "lock",
            "long", "namespace", "new", "null", "object", "operator", "out", "override", "params",
            "private", "protected", "public", "readonly", "ref", "return", "sbyte", "sealed", "short",
            "sizeof", "stackalloc", "static", "string", "struct", "switch", "this", "throw", "true",
            "try", "typeof", "uint", "ulong", "unchecked", "unsafe", "ushort", "using", "virtual",
            "void", "volatile", "while", "var", "async", "await", "record", "init", "required",
            "file", "with", "global", "partial", "yield", "when", "nameof", "dynamic", "nint", "nuint"
        };

        /// <summary>Tokenizes C# source into contiguous highlighted ranges.</summary>
        public static List<CodeToken> Tokenize(string text)
        {
            List<CodeToken> tokens = new List<CodeToken>();
            if (string.IsNullOrEmpty(text))
            {
                return tokens;
            }

            int plainStart = 0;
            int index = 0;
            while (index < text.Length)
            {
                if (text[index] == '/' && index + 1 < text.Length && text[index + 1] == '/')
                {
                    AddPlain(tokens, text, plainStart, index);
                    int end = index + 2;
                    while (end < text.Length && text[end] != '\n')
                    {
                        end++;
                    }

                    tokens.Add(new CodeToken(index, end - index, CodeTokenKind.Comment));
                    index = end;
                    plainStart = index;
                    continue;
                }

                if (text[index] == '/' && index + 1 < text.Length && text[index + 1] == '*')
                {
                    AddPlain(tokens, text, plainStart, index);
                    int end = index + 2;
                    while (end + 1 < text.Length && !(text[end] == '*' && text[end + 1] == '/'))
                    {
                        end++;
                    }

                    end = end + 1 < text.Length ? end + 2 : text.Length;
                    tokens.Add(new CodeToken(index, end - index, CodeTokenKind.Comment));
                    index = end;
                    plainStart = index;
                    continue;
                }

                if (text[index] == '#' && IsFirstNonWhitespaceOnLine(text, index))
                {
                    AddPlain(tokens, text, plainStart, index);
                    int end = index + 1;
                    while (end < text.Length && text[end] != '\n')
                    {
                        end++;
                    }

                    tokens.Add(new CodeToken(index, end - index, CodeTokenKind.Preprocessor));
                    index = end;
                    plainStart = index;
                    continue;
                }

                if (TryScanStringOrChar(text, index, out int literalEnd))
                {
                    AddPlain(tokens, text, plainStart, index);
                    tokens.Add(new CodeToken(index, literalEnd - index, CodeTokenKind.String));
                    index = literalEnd;
                    plainStart = index;
                    continue;
                }

                if (char.IsDigit(text[index]) ||
                    (text[index] == '.' && index + 1 < text.Length && char.IsDigit(text[index + 1])))
                {
                    AddPlain(tokens, text, plainStart, index);
                    int end = index + 1;
                    while (end < text.Length && (char.IsLetterOrDigit(text[end]) || text[end] == '_' || text[end] == '.'))
                    {
                        end++;
                    }

                    tokens.Add(new CodeToken(index, end - index, CodeTokenKind.Number));
                    index = end;
                    plainStart = index;
                    continue;
                }

                if (char.IsLetter(text[index]) || text[index] == '_' || text[index] == '@')
                {
                    int start = index;
                    if (text[index] == '@' && index + 1 < text.Length && (char.IsLetter(text[index + 1]) || text[index + 1] == '_'))
                    {
                        index++;
                    }

                    int end = index + 1;
                    while (end < text.Length && (char.IsLetterOrDigit(text[end]) || text[end] == '_'))
                    {
                        end++;
                    }

                    string word = text.Substring(start, end - start);
                    string trimmed = word.Length > 0 && word[0] == '@' ? word.Substring(1) : word;
                    CodeTokenKind kind;
                    if (Keywords.Contains(trimmed))
                    {
                        kind = CodeTokenKind.Keyword;
                    }
                    else if (IsCall(text, end))
                    {
                        kind = CodeTokenKind.Method;
                    }
                    else if (trimmed.Length > 0 && char.IsUpper(trimmed[0]))
                    {
                        kind = CodeTokenKind.TypeName;
                    }
                    else
                    {
                        kind = CodeTokenKind.Identifier;
                    }

                    AddPlain(tokens, text, plainStart, start);
                    tokens.Add(new CodeToken(start, end - start, kind));
                    index = end;
                    plainStart = index;
                    continue;
                }

                if (IsPunctuation(text[index]))
                {
                    AddPlain(tokens, text, plainStart, index);
                    tokens.Add(new CodeToken(index, 1, CodeTokenKind.Punctuation));
                    index++;
                    plainStart = index;
                    continue;
                }

                index++;
            }

            AddPlain(tokens, text, plainStart, text.Length);
            return tokens;
        }

        /// <summary>
        /// Adds the plain using the specified tokens
        /// </summary>
        /// <param name="tokens">The tokens</param>
        /// <param name="text">The text</param>
        /// <param name="start">The start</param>
        /// <param name="end">The end</param>
        private static void AddPlain(List<CodeToken> tokens, string text, int start, int end)
        {
            if (end > start)
            {
                tokens.Add(new CodeToken(start, end - start, CodeTokenKind.Plain));
            }
        }

        /// <summary>
        /// Ises the first non whitespace on line using the specified text
        /// </summary>
        /// <param name="text">The text</param>
        /// <param name="index">The index</param>
        /// <returns>The bool</returns>
        private static bool IsFirstNonWhitespaceOnLine(string text, int index)
        {
            int lineStart = index;
            while (lineStart > 0 && text[lineStart - 1] != '\n')
            {
                lineStart--;
            }

            for (int i = lineStart; i < index; i++)
            {
                if (text[i] != ' ' && text[i] != '\t')
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Tries the scan string or char using the specified text
        /// </summary>
        /// <param name="text">The text</param>
        /// <param name="index">The index</param>
        /// <param name="end">The end</param>
        /// <returns>The bool</returns>
        private static bool TryScanStringOrChar(string text, int index, out int end)
        {
            end = index;
            int cursor = index;
            bool verbatim = false;
            bool interpolated = false;
            while (cursor < text.Length && (text[cursor] == '@' || text[cursor] == '$'))
            {
                if (text[cursor] == '@')
                {
                    verbatim = true;
                }
                else
                {
                    interpolated = true;
                }

                cursor++;
            }

            if (cursor >= text.Length || (text[cursor] != '"' && text[cursor] != '\''))
            {
                if (cursor == index + 1 && text[index] == '@')
                {
                    return false;
                }

                return false;
            }

            if (cursor - index > 2)
            {
                return false;
            }

            char quote = text[cursor];
            if (quote == '\'' && (verbatim || interpolated))
            {
                return false;
            }

            if (quote == '"' && !verbatim && cursor + 2 < text.Length && text[cursor + 1] == '"' && text[cursor + 2] == '"')
            {
                int quotes = 0;
                while (cursor + quotes < text.Length && text[cursor + quotes] == '"')
                {
                    quotes++;
                }

                cursor += quotes;
                while (cursor < text.Length)
                {
                    if (text[cursor] == '"')
                    {
                        int count = 0;
                        while (cursor + count < text.Length && text[cursor + count] == '"')
                        {
                            count++;
                        }

                        cursor += count;
                        if (count >= quotes)
                        {
                            end = cursor;
                            return true;
                        }

                        continue;
                    }

                    cursor++;
                }

                end = text.Length;
                return true;
            }

            cursor++;
            while (cursor < text.Length)
            {
                char c = text[cursor];
                if (c == '\\' && !verbatim)
                {
                    cursor += 2;
                    continue;
                }

                if (c == quote)
                {
                    if (verbatim && quote == '"' && cursor + 1 < text.Length && text[cursor + 1] == '"')
                    {
                        cursor += 2;
                        continue;
                    }

                    cursor++;
                    break;
                }

                if (!verbatim && quote == '"' && c == '\n')
                {
                    break;
                }

                cursor++;
            }

            end = Math.Min(cursor, text.Length);
            return true;
        }

        /// <summary>
        /// Ises the call using the specified text
        /// </summary>
        /// <param name="text">The text</param>
        /// <param name="end">The end</param>
        /// <returns>The bool</returns>
        private static bool IsCall(string text, int end)
        {
            int index = end;
            while (index < text.Length && (text[index] == ' ' || text[index] == '\t'))
            {
                index++;
            }

            return index < text.Length && text[index] == '(';
        }

        /// <summary>
        /// Ises the punctuation using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The bool</returns>
        private static bool IsPunctuation(char value)
        {
            return "{}()[];,.:+-*/%=<>!&|^~?".IndexOf(value) >= 0;
        }
    }
}
