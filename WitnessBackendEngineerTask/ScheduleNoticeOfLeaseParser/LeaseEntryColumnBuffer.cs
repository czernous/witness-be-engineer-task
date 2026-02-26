using System.Text.RegularExpressions;

namespace ScheduleNoticeOfLeaseParser;

/// <summary>
/// Buffers and classifies text segments from schedule lease entries into three logical columns:
/// left (registration date and plan reference), middle (property description), and right (lease date and term).
/// </summary>
/// <remarks>
/// This class uses heuristic pattern matching to intelligently route continuation lines
/// to the appropriate column based on keywords, dates, and contextual state.
/// </remarks>
internal sealed class LeaseEntryColumnBuffer
{
    private readonly List<string> _left = [];
    private readonly List<string> _middle = [];
    private readonly List<string> _right = [];

    /// <summary>
    /// Keywords that indicate lease term content (e.g., "125 years from", "beginning on").
    /// </summary>
    private static readonly string[] TermKeywords = ["years", "from", "beginning", "ending", "including", "to and"];

    /// <summary>
    /// Keywords that indicate plan reference content (e.g., "edged and numbered", "part of").
    /// </summary>
    private static readonly string[] PlanRefKeywords = ["edged", "numbered", "part of", "blue", "brown"];

    /// <summary>
    /// Regex pattern for short date format (e.g., "1.1.2009", "06.08.2013").
    /// </summary>
    private static readonly Regex DatePatternShort = new(@"^\d{1,2}\.\d{1,2}\.\d{2,4}$", RegexOptions.Compiled);

    /// <summary>
    /// Regex pattern for long date format (e.g., "01.01.2009").
    /// </summary>
    private static readonly Regex DatePatternLong = new(@"^\d{1,2}\.\d{1,2}\.\d{4}$", RegexOptions.Compiled);

    /// <summary>
    /// Regex pattern for month name date format (e.g., "October 2018").
    /// </summary>
    private static readonly Regex MonthNamePattern = new(@"^(january|february|march|april|may|june|july|august|september|october|november|december)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    /// <summary>
    /// Gets the accumulated left column content (registration date and plan reference).
    /// </summary>
    public IReadOnlyList<string> Left => _left;

    /// <summary>
    /// Gets the accumulated middle column content (property description).
    /// </summary>
    public IReadOnlyList<string> Middle => _middle;

    /// <summary>
    /// Gets the accumulated right column content (lease date and term).
    /// </summary>
    public IReadOnlyList<string> Right => _right;

    /// <summary>
    /// Adds text segments from a line to the appropriate column buffers using heuristic classification.
    /// </summary>
    /// <param name="segments">Array of text segments split from a single line (typically by 2+ spaces).</param>
    /// <remarks>
    /// The method handles three cases:
    /// - 3+ segments: First line with all columns present, intelligently splits middle and right columns.
    /// - 2 segments: Continuation line, routes based on keywords and current state.
    /// - 1 segment: Single continuation, routes based on content and accumulated state.
    /// </remarks>
    public void AddSegments(string[] segments)
    {
        if (segments.Length == 0) return;

        // 3 segments likely represent full line (3-4 columns in raw text), but need to classify middle vs right
        if (segments.Length >= 3)
        {
            AddIfNotEmpty(_left, segments[0]);

            // Check if the last segment looks like a date/term (right column content)
            if (LooksLikeDate(segments[^1]) || LooksLikeTerm(segments[^1]))
            {
                // Everything from index 1 to second-to-last goes to middle
                for (int i = 1; i < segments.Length - 1; i++)
                {
                    AddIfNotEmpty(_middle, segments[i]);
                }
                // Last segment goes to right
                AddIfNotEmpty(_right, segments[^1]);
            }
            else
            {
                // Middle is segments[1], right is everything from segments[2] onwards
                AddIfNotEmpty(_middle, segments[1]);
                AddIfNotEmpty(_right, string.Join(" ", segments.Skip(2)));
            }

            return;
        }

        // 2 segments likely represent a continuation line, need to classify
        if (segments.Length == 2)
        {
            // Continuation line or left+mid (e.g. "Edged and" + "Street, London")
            var a = segments[0];
            var b = segments[1];

            // If right column started and b looks like term/date AND a looks like plan ref, then a=left, b=right
            if (_right.Count > 0 && (LooksLikeTerm(b) || LooksLikeDate(b)) && LooksLikePlanRef(a))
            {
                AddIfNotEmpty(_left, a);   // "numbered 2 in"
                AddIfNotEmpty(_right, b);  // "1.1.2009"
                return;
            }

            // If already started the middle column
            if (_middle.Count > 0)
            {
                // Check if 'a' looks like a plan ref continuation (e.g., "numbered 2 in")
                if (LooksLikePlanRef(a))
                {
                    AddIfNotEmpty(_left, a);
                    AddIfNotEmpty(_middle, b);
                }
                // If 'b' looks like a term, then a=middle, b=right
                else if (LooksLikeTerm(b))
                {
                    AddIfNotEmpty(_middle, a);
                    AddIfNotEmpty(_right, b);
                }
                else
                {
                    // Otherwise, both segments are likely middle column continuation
                    AddIfNotEmpty(_middle, a);
                    AddIfNotEmpty(_middle, b);
                }
                return;
            }

            // Fallback
            AddIfNotEmpty(_left, a);
            AddIfNotEmpty(_middle, b);
            return;
        }

        // segments.Length == 1 - likely a wrapped fragment, need to classify based on content and state
        {
            var x = segments[0];

            if (LooksLikePlanRef(x))
            {
                AddIfNotEmpty(_left, x);
            }
            else if (LooksLikeDate(x))
            {
                AddIfNotEmpty(_right, x);
            }
            else if (_right.Count > 0)
            {
                AddIfNotEmpty(_right, x);
            }
            else if (_middle.Count > 0)
            {
                AddIfNotEmpty(_middle, x);
            }
            else
            {
                AddIfNotEmpty(_left, x);
            }
        }
    }

    /// <summary>
    /// Adds a non-empty, trimmed value to a column list.
    /// </summary>
    private static void AddIfNotEmpty(List<string> list, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
            list.Add(value.Trim());
    }

    /// <summary>
    /// Determines if a string contains lease term keywords (e.g., "years", "from", "beginning").
    /// </summary>
    private static bool LooksLikeTerm(string s)
    {
        s = s.ToLowerInvariant();
        return TermKeywords.Any(keyword => s.Contains(keyword, StringComparison.Ordinal));
    }

    /// <summary>
    /// Determines if a string matches common date formats (e.g., "1.1.2009", "October 2018").
    /// </summary>
    private static bool LooksLikeDate(string s)
    {
        // handles "1.1.2009" and also "October 2018" (month name) etc.
        s = s.Trim();
        return DatePatternShort.IsMatch(s)
            || DatePatternLong.IsMatch(s)
            || MonthNamePattern.IsMatch(s);
    }

    /// <summary>
    /// Determines if a string contains plan reference keywords (e.g., "edged", "numbered", "blue").
    /// </summary>
    private static bool LooksLikePlanRef(string s)
    {
        s = s.ToLowerInvariant();
        return PlanRefKeywords.Any(keyword => s.Contains(keyword, StringComparison.Ordinal));
    }
}