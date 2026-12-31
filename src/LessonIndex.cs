using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Web.Script.Serialization;

// One immutable handbook per Studio. Never cache a user's plan, selection or warnings.
internal sealed class LessonIndex {
    static readonly ConditionalWeakTable<List<Reading>,LessonIndex> cache =
        new ConditionalWeakTable<List<Reading>,LessonIndex>();

    internal static LessonIndex For(List<Reading> book) {
        return cache.GetValue(book, pages => new LessonIndex(pages));
    }

    internal sealed class Entry {
        internal readonly Reading Lesson;
        internal readonly string Label, Number, Code, Title, Keywords, Body;
        readonly string scope;

        internal Entry(Reading lesson, IEnumerable<string> examples) {
            Lesson = lesson;
            Number = lesson.Page.ToString();
            Code = "P" + Number;
            Label = Code + "      " + Handbook.Chapters[lesson.Chapter] + "   /   " + lesson.Title;
            Title = Fold(lesson.Title);
            Keywords = Fold(string.Join(" ", examples));
            scope = string.Join(" ", Title, Handbook.Chapters[lesson.Chapter], Keywords, Code);
            // Keep field boundaries: a match must not span different paragraphs.
            Body = Fold(string.Join("\n", new[] {lesson.Part, lesson.Lead}.Concat(lesson.Notes).Distinct()));
        }

        // Mirror the priority of the two cmdk views when WebView2 is unavailable.
        internal int Rank(string q, string[] words) {
            const StringComparison match = StringComparison.OrdinalIgnoreCase;
            if (q == Number || q.Equals(Code, match)) return 0;
            if (Title.Equals(q, match)) return 1;
            if (Title.IndexOf(q, match) >= 0) return 2;
            if (Code.StartsWith(q, match)) return 3;
            if (words.All(word => scope.IndexOf(word, match) >= 0)) return 4;
            return Body.IndexOf(q, match) >= 0 ? 5 : -1;
        }
    }

    internal static string Fold(string text) {
        if (string.IsNullOrEmpty(text)) return "";
        try { return text.Normalize(NormalizationForm.FormKC); }
        catch (ArgumentException) { return text; }
    }

    readonly Entry[] rows;
    readonly Lazy<string> lessonsJson;
    LessonIndex(List<Reading> pages) {
        var titles = ExampleCatalog.All.ToLookup(x => x.Page, x => x.Title);
        rows = pages.Select(p => new Entry(p, titles[p.Page])).ToArray();
        lessonsJson = new Lazy<string>(SerializeLessons);
    }

    internal IEnumerable<Entry> Find(string foldedQuery) {
        if (foldedQuery.Length == 0) return rows;
        var words = foldedQuery.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
        var buckets = Enumerable.Range(0, 6).Select(_ => new List<Entry>()).ToArray();
        foreach (var row in rows) {
            int rank = row.Rank(foldedQuery, words);
            if (rank >= 0) buckets[rank].Add(row);
        }
        return buckets.SelectMany(bucket => bucket);
    }

    string SerializeLessons() {
        var json = new JavaScriptSerializer { RecursionLimit = 14, MaxJsonLength = 524288 };
        return json.Serialize(rows.Select(x => new {
            page = x.Lesson.Page, title = x.Lesson.Title, chapter = Handbook.Chapters[x.Lesson.Chapter],
            body = x.Body,
            keywords = x.Keywords
        }).ToArray());
    }

    internal string LessonsJson { get { return lessonsJson.Value; } }
}
