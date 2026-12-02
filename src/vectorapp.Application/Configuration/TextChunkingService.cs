using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Abp.Dependency;
using Abp.UI;
using Castle.Core.Logging;
using vectorapp.Configuration.Dtos;
using vectorapp.Chat;
using vectorapp.Enums;

namespace vectorapp.Configuration;

/// <summary>
/// Service for chunking text content for knowledge chunks
/// </summary>
public interface ITextChunkingService
{
    /// <summary>
    /// Chunks text into knowledge chunks based on configuration
    /// </summary>
    List<(string text, string metadata)> ChunkText(
        string text,
        string source,
        ChunkingConfig config);
}

public class TextChunkingService : ITextChunkingService, ITransientDependency
{
    public ILogger Logger { get; set; } = NullLogger.Instance;

    /// <summary>
    /// Chunks text into smaller pieces for embedding and retrieval
    /// Uses overlap to maintain context between chunks
    /// </summary>
    public List<(string text, string metadata)> ChunkText(
        string text,
        string source,
        ChunkingConfig config)
    {
        if (string.IsNullOrWhiteSpace(text))
            return new List<(string, string)>();

        if (config == null)
            throw new UserFriendlyException("Chunking configuration is required.");

        // CRITICAL: Strip out function onScriptLoad and any JSON-LD directly before chunking
        // This catches the exact problem patterns you're seeing
        text = StripKnownProblematicPatterns(text);

        // NEW: Final cleanup pass before chunking
        text = FinalCleanupPass(text);

        var chunks = new List<(string text, string metadata)>();

        // Split by paragraphs first
        var paragraphs = text.Split(new[] { "\n\n", "\r\n\r\n" }, StringSplitOptions.RemoveEmptyEntries);

        int chunkIndex = 0;
        int textPosition = 0;

        foreach (var paragraph in paragraphs)
        {
            if (string.IsNullOrWhiteSpace(paragraph))
                continue;

            var trimmedParagraph = paragraph.Trim();

            // If paragraph is smaller than maxChars, use it as one chunk
            if (trimmedParagraph.Length <= config.MaxChars)
            {
                chunks.Add((
                    text: trimmedParagraph,
                    metadata: $"chunk_{chunkIndex}|source:{source}|position:{textPosition}"
                ));
                chunkIndex++;
                textPosition += trimmedParagraph.Length;
                continue;
            }

            // Split long paragraph into chunks with overlap
            var paragraphChunks = ChunkLongText(trimmedParagraph, config.MaxChars, config.OverlapChars);

            foreach (var chunk in paragraphChunks)
            {
                chunks.Add((
                    text: chunk,
                    metadata: $"chunk_{chunkIndex}|source:{source}|position:{textPosition}"
                ));
                chunkIndex++;
                textPosition += chunk.Length;
            }
        }

        Logger.Info($"Created {chunks.Count} chunks from text (source: {source})");

        return chunks;
    }

    /// <summary>
    /// Strips out known problematic patterns that appear in your chunks
    /// </summary>
    private string StripKnownProblematicPatterns(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return "";

        // Remove the exact "function onScriptLoad()" pattern
        text = Regex.Replace(text, @"function\s+onScriptLoad\s*\([^)]*\)\s*\{[^}]*\}", " ", RegexOptions.IgnoreCase);

        // Remove appendAntiForgeryToken calls and similar
        text = Regex.Replace(text, @"appendAntiForgeryToken\s*\([^)]*\)", " ", RegexOptions.IgnoreCase);

        // Remove all text between { and } (JSON objects, function bodies)
        // This is the most aggressive approach
        text = RemoveJsonObjectsAndCode(text);

        // Clean up any remaining code-like content
        text = Regex.Replace(text, @"\bfunction\b|\bvar\b|\bconst\b|\blet\b", " ", RegexOptions.IgnoreCase);

        return text;
    }

    /// <summary>
    /// Final cleanup pass to remove any remaining code/JSON/metadata before chunking
    /// </summary>
    private string FinalCleanupPass(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return "";

        // Remove URLs
        text = Regex.Replace(text, @"https?://[^\s]+", " ");
        text = Regex.Replace(text, @"www\.[^\s]+", " ");

        // Remove email addresses
        text = Regex.Replace(text, @"[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}", " ");

        // Remove phone numbers
        text = Regex.Replace(text, @"\+?1?\s*\(?[0-9]{3}\)?[-.\s]?[0-9]{3}[-.\s]?[0-9]{4}", " ");

        // Remove coordinate/number patterns (latitude/longitude)
        text = Regex.Replace(text, @"-?\d+\.\d{10,}", " ");

        // Split by words and filter
        var words = text.Split(new[] { ' ', '\t', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
        var cleanedWords = words.Where(word =>
        {
            // Remove if too short
            if (word.Length < 2)
                return false;

            // Remove pure numbers
            if (word.All(char.IsDigit))
                return false;

            // Remove if mostly special characters
            var letterCount = word.Count(char.IsLetter);
            var digitCount = word.Count(char.IsDigit);
            var otherCount = word.Length - letterCount - digitCount;

            if (letterCount + digitCount == 0)  // All special chars
                return false;

            if (otherCount > (letterCount + digitCount) * 0.5)  // >50% special chars
                return false;

            // Remove if has code patterns
            if (word.Contains("__") || word.Contains("&&") || word.Contains("||") || word.Contains("=="))
                return false;

            // Remove if looks like escaped text
            if (word.StartsWith("\\") || word.Contains("\\\\"))
                return false;

            return true;
        });

        text = string.Join(" ", cleanedWords);

        // Final whitespace cleanup
        text = Regex.Replace(text, @"\s+", " ");
        return text.Trim();
    }

    /// <summary>
    /// Removes ALL text between curly braces (JSON objects, function bodies, etc.)
    /// This is the most reliable way to remove JSON-LD and code blocks
    /// </summary>
    private string RemoveJsonObjectsAndCode(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return "";

        var result = new StringBuilder();
        int braceDepth = 0;
        bool inString = false;
        char stringChar = ' ';

        foreach (var ch in text)
        {
            // Track if we're inside a string
            if ((ch == '"' || ch == '\'') && (result.Length == 0 || result[result.Length - 1] != '\\'))
            {
                if (!inString)
                {
                    inString = true;
                    stringChar = ch;
                }
                else if (ch == stringChar)
                {
                    inString = false;
                }
            }

            // If not in a string, track brace depth
            if (!inString)
            {
                if (ch == '{')
                {
                    braceDepth++;
                    continue;  // Skip this character
                }
                else if (ch == '}')
                {
                    braceDepth--;
                    continue;  // Skip this character
                }
            }

            // Only add character if we're not inside braces
            if (braceDepth == 0)
            {
                result.Append(ch);
            }
        }

        return result.ToString();
    }

    /// <summary>
    /// Chunks a long text string with overlap between chunks
    /// </summary>
    private List<string> ChunkLongText(string text, int maxChars, int overlapChars)
    {
        var chunks = new List<string>();

        if (text.Length <= maxChars)
        {
            chunks.Add(text);
            return chunks;
        }

        // Split by sentences first if possible
        var sentences = text.Split(new[] { ". ", "! ", "? " }, StringSplitOptions.None);

        var currentChunk = "";
        var chunkStartIndex = 0;

        foreach (var sentence in sentences)
        {
            var sentenceWithPunctuation = sentence.TrimEnd() + ".";

            // If adding this sentence would exceed maxChars, save current chunk
            if (!string.IsNullOrEmpty(currentChunk) &&
                (currentChunk.Length + sentenceWithPunctuation.Length > maxChars))
            {
                chunks.Add(currentChunk);

                // Create overlap by taking last overlapChars from current chunk
                if (overlapChars > 0 && currentChunk.Length > overlapChars)
                {
                    currentChunk = currentChunk.Substring(currentChunk.Length - overlapChars);
                }
                else
                {
                    currentChunk = "";
                }

                chunkStartIndex += currentChunk.Length;
            }

            currentChunk += (string.IsNullOrEmpty(currentChunk) ? "" : " ") + sentenceWithPunctuation;
        }

        // Add final chunk
        if (!string.IsNullOrEmpty(currentChunk))
        {
            chunks.Add(currentChunk);
        }

        // Fallback: if no sentence splitting worked, do character-based chunking
        if (chunks.Count == 0)
        {
            for (int i = 0; i < text.Length; i += (maxChars - overlapChars))
            {
                var length = Math.Min(maxChars, text.Length - i);
                chunks.Add(text.Substring(i, length));
            }
        }

        return chunks;
    }
}

