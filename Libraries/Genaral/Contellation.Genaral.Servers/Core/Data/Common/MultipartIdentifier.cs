using System.Diagnostics;
using System.Text;

#nullable enable
namespace Core.Data.Common
{
    internal class MultipartIdentifier
    {
        private const char IdentifierSeparator = '.';
        private const string IdentifierStartCharacters = "[\"";
        private const string IdentifierEndCharacters = "]\"";

        private const int MaxParts = 4;
        internal const int ServerIndex = 0;
        internal const int CatalogIndex = 1;
        internal const int SchemaIndex = 2;
        internal const int TableIndex = 3;

        private enum MPIState
        {
            MPI_Value,
            MPI_ParseNonQuote,
            MPI_LookForSeparator,
            MPI_LookForNextCharOrSeparator,
            MPI_ParseQuote,
            MPI_RightQuote,
        }

        private static void IncrementStringCount(string identifier, string?[] ary, ref int position, string property)
        {
            ++position;
            int limit = ary.Length;
            if (position >= limit)
            {
                throw ADP.InvalidMultipartNameToManyParts(property, identifier, limit);
            }
            ary[position] = string.Empty;
        }

        private static bool ContainsChar(string str, char ch) =>
#if NET
            str.Contains(ch);
#else
            str.IndexOf(ch) != -1;
#endif

        internal static string?[] ParseMultipartIdentifier(string identifier, string property, bool throwOnEmptyMultipartIdentifier, int limit = MaxParts)
        {
            Debug.Assert(limit > 0 && limit <= MaxParts);

            string?[] parts = new string?[limit];   
            int stringCount = 0;                        
            MPIState state = MPIState.MPI_Value;        

            StringBuilder sb = new StringBuilder(identifier.Length); 
            StringBuilder? whitespaceSB = null;                       
            char rightQuoteChar = ' ';                               
            for (int index = 0; index < identifier.Length; ++index)
            {
                char testchar = identifier[index];
                switch (state)
                {
                    case MPIState.MPI_Value:
                        {
                            int quoteIndex;
                            if (char.IsWhiteSpace(testchar))
                            {
                                continue;
                            }
                            else if (testchar == IdentifierSeparator)
                            {
                                parts[stringCount] = string.Empty;
                                IncrementStringCount(identifier, parts, ref stringCount, property);
                            }
                            else if ((quoteIndex = IdentifierStartCharacters.IndexOf(testchar)) != -1)
                            {
                                rightQuoteChar = IdentifierEndCharacters[quoteIndex];
                                sb.Length = 0;
                                state = MPIState.MPI_ParseQuote;
                            }
                            else if (ContainsChar(IdentifierEndCharacters, testchar))
                            {
                                throw ADP.InvalidMultipartNameIncorrectUsageOfQuotes(property, identifier);
                            }
                            else
                            {
                                sb.Length = 0;
                                sb.Append(testchar);
                                state = MPIState.MPI_ParseNonQuote;
                            }
                            break;
                        }

                    case MPIState.MPI_ParseNonQuote:
                        {
                            if (testchar == IdentifierSeparator)
                            {
                                // Set the currently parsed string
                                parts[stringCount] = sb.ToString();
                                IncrementStringCount(identifier, parts, ref stringCount, property);
                                state = MPIState.MPI_Value;
                            }
                            else if (ContainsChar(IdentifierEndCharacters, testchar))
                            {
                                throw ADP.InvalidMultipartNameIncorrectUsageOfQuotes(property, identifier);
                            }
                            else if (ContainsChar(IdentifierStartCharacters, testchar))
                            {
                                throw ADP.InvalidMultipartNameIncorrectUsageOfQuotes(property, identifier);
                            }
                            else if (char.IsWhiteSpace(testchar))
                            {
                                parts[stringCount] = sb.ToString();

                                whitespaceSB ??= new StringBuilder();
                                whitespaceSB.Length = 0;
                                whitespaceSB.Append(testchar);
                                state = MPIState.MPI_LookForNextCharOrSeparator;
                            }
                            else
                            {
                                sb.Append(testchar);
                            }
                            break;
                        }

                    case MPIState.MPI_LookForNextCharOrSeparator:
                        {
                            if (testchar == IdentifierSeparator)
                            {
                                IncrementStringCount(identifier, parts, ref stringCount, property);
                                state = MPIState.MPI_Value;
                            }
                            else if (!char.IsWhiteSpace(testchar))
                            {
                                sb.Append(whitespaceSB);
                                sb.Append(testchar);
                                parts[stringCount] = sb.ToString();
                                state = MPIState.MPI_ParseNonQuote;
                            }
                            else
                            {
                                whitespaceSB ??= new StringBuilder();
                                whitespaceSB.Append(testchar);
                            }
                            break;
                        }

                    case MPIState.MPI_ParseQuote:
                        {
                            if (testchar == rightQuoteChar)
                            {
                                state = MPIState.MPI_RightQuote;
                            }
                            else
                            {
                                sb.Append(testchar);
                            }
                            break;
                        }

                    case MPIState.MPI_RightQuote:
                        {
                            if (testchar == rightQuoteChar)
                            {
                                sb.Append(testchar);
                                state = MPIState.MPI_ParseQuote;
                            }
                            else if (testchar == IdentifierSeparator)
                            {
                                parts[stringCount] = sb.ToString();
                                IncrementStringCount(identifier, parts, ref stringCount, property);
                                state = MPIState.MPI_Value;
                            }
                            else if (!char.IsWhiteSpace(testchar))
                            {
                                throw ADP.InvalidMultipartNameIncorrectUsageOfQuotes(property, identifier);
                            }
                            else
                            {
                                parts[stringCount] = sb.ToString();
                                state = MPIState.MPI_LookForSeparator;
                            }
                            break;
                        }

                    case MPIState.MPI_LookForSeparator:
                        {
                            if (testchar == IdentifierSeparator)
                            {
                                IncrementStringCount(identifier, parts, ref stringCount, property);
                                state = MPIState.MPI_Value;
                            }
                            else if (!char.IsWhiteSpace(testchar))
                            {
                                throw ADP.InvalidMultipartNameIncorrectUsageOfQuotes(property, identifier);
                            }
                            break;
                        }
                }
            }

            switch (state)
            {
                case MPIState.MPI_Value:
                case MPIState.MPI_LookForSeparator:
                case MPIState.MPI_LookForNextCharOrSeparator:
                    break;

                case MPIState.MPI_ParseNonQuote:
                case MPIState.MPI_RightQuote:
                    parts[stringCount] = sb.ToString();
                    break;

                case MPIState.MPI_ParseQuote:
                default:
                    throw ADP.InvalidMultipartNameIncorrectUsageOfQuotes(property, identifier);
            }

            if (parts[0] == null)
            {
                if (throwOnEmptyMultipartIdentifier)
                {
                    throw ADP.InvalidMultipartName(property, identifier);
                }
            }
            else
            {
                int offset = limit - stringCount - 1;
                if (offset > 0)
                {
                    for (int x = limit - 1; x >= offset; --x)
                    {
                        parts[x] = parts[x - offset];
                        parts[x - offset] = null;
                    }
                }
            }
            return parts;
        }
    }
}
