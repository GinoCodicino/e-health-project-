using System;

/// <summary>
/// State of Leo's side quest in level 3: the storm blew away his sheet music (written on the back of
/// old IPCC report pages), the player finds the pages and brings them back.
/// Reset by LeoQuestGiver when the scene starts.
/// </summary>
public static class LeoSheetQuest
{
    public const int TotalPages = 3;

    /// <summary>The player has talked to Ethan Brooks once (Leo only asks for help after that).</summary>
    public static bool EthanMet { get; private set; }
    /// <summary>Leo asked the player to find his pages.</summary>
    public static bool Started { get; private set; }
    public static int PagesFound { get; private set; }
    public static bool AllPagesFound => PagesFound >= TotalPages;
    /// <summary>The pages were given back to Leo.</summary>
    public static bool Done { get; private set; }

    /// <summary>Something in the quest changed.</summary>
    public static event Action Changed;

    public static void Reset()
    {
        EthanMet = Started = Done = false;
        PagesFound = 0;
        Changed?.Invoke();
    }

    public static void MeetEthan() { if (!EthanMet) { EthanMet = true; Changed?.Invoke(); } }
    public static void Start() { if (!Started) { Started = true; Changed?.Invoke(); } }
    public static void FindPage() { if (PagesFound < TotalPages) { PagesFound++; Changed?.Invoke(); } }
    public static void Finish() { if (!Done) { Done = true; Changed?.Invoke(); } }
}
