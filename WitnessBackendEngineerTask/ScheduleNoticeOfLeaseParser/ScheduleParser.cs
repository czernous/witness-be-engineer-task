using Contracts;
using System.Text.RegularExpressions;

namespace ScheduleNoticeOfLeaseParser;

/// <summary>
/// Parses raw schedule notice of lease entries into structured lease result entries.
/// </summary>
/// <remarks>
/// This parser handles multi-line text entries where content is split across columns by whitespace.
/// It intelligently classifies text into registration details, property descriptions, and lease terms.
/// Made static for simplicity, as it is not configurable and has no state.
/// In a more complex application, this might be an instance class with injected dependencies.
/// </remarks>
public static class ScheduleParser
{
    /// <summary>
    /// Splits a line into segments using two or more consecutive spaces as the delimiter.
    /// </summary>
    /// <param name="line">The text line to split into segments.</param>
    /// <returns>An array of non-whitespace segments from the line.</returns>
    /// <summary>
    /// Splits a line into segments using two or more consecutive spaces as the delimiter.
    /// </summary>
    /// <param name="line">The text line to split into segments.</param>
    /// <returns>An array of non-whitespace segments from the line.</returns>
    private static string[] GetLineSegments(string line)
    {
        return [.. Regex.Split(line, @"\s{2,}").Where(s => !string.IsNullOrWhiteSpace(s))];
    }

    /// <summary>
    /// Extracts and removes the lessee's title from the right column content.
    /// </summary>
    /// <param name="rightColumns">The right column segments containing the lessee's title.</param>
    /// <returns>The extracted lessee's title (e.g., "TGL383606").</returns>
    /// <remarks>
    /// The lessee's title is typically the last token in the first right column segment.
    /// After extraction, the title is removed from the rightColumns list in place.
    /// For example, "06.08.2013 TGL383606" becomes "06.08.2013" with "TGL383606" returned.
    /// </remarks>
    private static string GetLesseesTitle(List<string> rightColumns)
    {
        var rightParts = rightColumns;

        string lesseesTitle = string.Empty;

        // The lessee's title is usually the last token in the right column, but sometimes 
        // the right column can have multiple segments (e.g. "including 19" + "April 2028"),
        // so we take the last token of the first right segment and then remove it from the right column.
        if (rightParts.Count > 0)
        {
            var tokens = rightParts[0]
                .Split(' ', StringSplitOptions.RemoveEmptyEntries);

            if (tokens.Length > 0)
            {
                lesseesTitle = tokens[^1]; // Last token
                rightParts[0] = string.Join(" ", tokens.Take(tokens.Length - 1));
            }
        }

        return lesseesTitle;
    }

    /// <summary>
    /// Constructs the registration date and plan reference from left column segments.
    /// </summary>
    /// <param name="leftColumns">The left column segments containing registration date and plan reference.</param>
    /// <returns>A formatted string combining the registration date and plan reference details.</returns>
    /// <remarks>
    /// The first token of the first segment is the registration date (e.g., "09.07.2009").
    /// Remaining segments contain plan reference details (e.g., "Edged and numbered 2 in blue").
    /// </remarks>
    /// <summary>
    /// Constructs the registration date and plan reference from left column segments.
    /// </summary>
    /// <param name="leftColumns">The left column segments containing registration date and plan reference.</param>
    /// <returns>A formatted string combining the registration date and plan reference details.</returns>
    /// <remarks>
    /// The first token of the first segment is the registration date (e.g., "09.07.2009").
    /// Remaining segments contain plan reference details (e.g., "Edged and numbered 2 in blue").
    /// </remarks>
    public static string GetRegistrationDateAndPlanRef(List<string> leftColumns)
    {
        if (leftColumns.Count > 0)
        {
            var first = leftColumns[0]
                .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .FirstOrDefault() ?? "";

            var rest = string.Join(" ", leftColumns.Skip(1));

            return string.IsNullOrWhiteSpace(rest)
                    ? first
                    : $"{first} {rest}";
        }

        return string.Empty;
    }

    /// <summary>
    /// Joins column segments into a single normalized string with collapsed whitespace.
    /// </summary>
    /// <param name="columns">The column segments to join and normalize.</param>
    /// <returns>A string with all segments joined and multiple spaces collapsed to single spaces.</returns>
    /// <remarks>
    /// Used for both property descriptions and lease date/term formatting.
    /// </remarks>
    /// <summary>
    /// Joins column segments into a single normalized string with collapsed whitespace.
    /// </summary>
    /// <param name="columns">The column segments to join and normalize.</param>
    /// <returns>A string with all segments joined and multiple spaces collapsed to single spaces.</returns>
    /// <remarks>
    /// Used for both property descriptions and lease date/term formatting.
    /// </remarks>
    public static string GetPropertyDescriptionOrDateOfLeaseTerm(List<string> columns) =>
         Regex.Replace(
            string.Join(" ", columns),
            @"\s+",
            " ").Trim();

    /// <summary>
    /// Parses a raw schedule entry into a structured lease result entry.
    /// </summary>
    /// <param name="entry">The raw schedule entry containing unstructured text lines.</param>
    /// <returns>A structured <see cref="ScheduleNoticeOfLease"/> with parsed and classified fields.</returns>
    /// <remarks>
    /// The parser:
    /// - Separates NOTE lines from content lines
    /// - Splits content lines into segments based on spacing
    /// - Uses heuristic classification to route segments to appropriate columns
    /// - Extracts structured fields (registration date, property description, lease terms, etc.)
    /// </remarks>
    /// <summary>
    /// Parses a raw schedule entry into a structured lease result entry.
    /// </summary>
    /// <param name="entry">The raw schedule entry containing unstructured text lines.</param>
    /// <returns>A structured <see cref="ScheduleNoticeOfLease"/> with parsed and classified fields.</returns>
    /// <remarks>
    /// The parser:
    /// - Separates NOTE lines from content lines
    /// - Splits content lines into segments based on spacing
    /// - Uses heuristic classification to route segments to appropriate columns
    /// - Extracts structured fields (registration date, property description, lease terms, etc.)
    /// </remarks>
    public static ScheduleNoticeOfLease Parse(RawScheduleNoticeOfLease entry)
    {
        // Local function to identify NOTE lines
        static bool IsNote(string? s) =>
            s?.TrimStart().StartsWith("NOTE", StringComparison.OrdinalIgnoreCase) ?? false;

        var lines = entry.EntryText
            .Select(s => s?.TrimEnd())
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .ToList();

        // Separate notes from content lines
        var notes = lines
                    .Where(IsNote)
                    .Select(l => l!.Trim())
                    .ToList();

        var contentLines = lines
                            .Where(l => !IsNote(l))
                            .ToList();

        // Parse content lines into column buffers
        var contentColumns = new LeaseEntryColumnBuffer();

        foreach (var line in contentLines)
        {
            contentColumns.AddSegments(GetLineSegments(line!));
        }

        // Extract and process column data
        var leftParts = contentColumns.Left.ToList();
        var middleParts = contentColumns.Middle.ToList();
        var rightParts = contentColumns.Right.ToList();

        var lesseesTitle = GetLesseesTitle(rightParts);

        return new ScheduleNoticeOfLease
        {
            EntryNumber = int.Parse(entry.EntryNumber),
            EntryDate = DateOnly.TryParse(entry.EntryDate, out var d) ? d : null,
            RegistrationDateAndPlanRef = GetRegistrationDateAndPlanRef(leftParts),
            PropertyDescription = GetPropertyDescriptionOrDateOfLeaseTerm(middleParts),
            DateOfLeaseAndTerm = GetPropertyDescriptionOrDateOfLeaseTerm(rightParts),
            LesseesTitle = lesseesTitle,
            Notes = notes.Count > 0 ? notes : null,
        };
    }
}
