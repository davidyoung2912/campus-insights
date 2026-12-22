namespace CampusInsights.Api.Domain;

/// <summary>Who a new message concerns. Keys stay inside the data layer and these rules; everyone listed can already see the record.</summary>
public sealed record ThreadPost(string SubjectType, long AuthorKey)
{
    public IReadOnlyCollection<long> Mentioned { get; init; } = [];
    public long? AskedOf { get; init; }
    /// <summary>Who asked the question this message answers.</summary>
    public long? AnsweredAsker { get; init; }
    /// <summary>People who have written in the thread, and whoever the record belongs to.</summary>
    public IReadOnlyCollection<long> Involved { get; init; } = [];
}

public sealed record ThreadNotice(string Code, string Title, IReadOnlyList<long> Recipients);

/// <summary>
/// One notice per person per message, the most pressing first: a question, a mention, an answer, then a reply. Action and note threads keep the event codes they
/// had before threads (ACTION_COMMENT, ACTION_MENTION, NOTE_REPLY, NOTE_MENTION). The author is never told.
/// </summary>
public static class ThreadNotices
{
    public static IReadOnlyList<ThreadNotice> Plan(ThreadPost post)
    {
        var told = new HashSet<long> { post.AuthorKey };
        var notices = new List<ThreadNotice>();
        void Add(string code, string title, IEnumerable<long?> people)
        {
            var fresh = people.OfType<long>().Where(told.Add).ToList();
            if (fresh.Count > 0) notices.Add(new ThreadNotice(code, title, fresh));
        }

        var (mention, mentionTitle, reply, replyTitle) = post.SubjectType switch
        {
            ThreadSubjects.Action => ("ACTION_MENTION", "You were mentioned on an action", "ACTION_COMMENT", "New comment on an action"),
            ThreadSubjects.Note => ("NOTE_MENTION", "You were mentioned on a note", "NOTE_REPLY", "Your note has a reply"),
            _ => ("THREAD_MENTION", "You were mentioned in a conversation", "THREAD_REPLY", "New message in a conversation"),
        };
        Add("THREAD_QUESTION", "A question for you", [post.AskedOf]);
        Add(mention, mentionTitle, post.Mentioned.Select(k => (long?)k));
        Add("THREAD_ANSWERED", "Your question was answered", [post.AnsweredAsker]);
        Add(reply, replyTitle, post.Involved.Select(k => (long?)k));
        return notices;
    }
}
