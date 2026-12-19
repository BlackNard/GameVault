namespace GameVault.Core;

public enum TourPlace { Centre, Library, Backups, Journal, Settings }

/// <summary>What a reply does. Only Next, Finish and AddGame move on; the rest change something and he answers where he stands.</summary>
public enum TourAction { Next, Say, Theme, SoundsOn, SoundsOff, Calm, Lively, AddGame, Finish }

public sealed record TourReply(string Text, TourAction Action, string? Answer = null, string? Value = null);

public sealed record TourStop(TourPlace Place, GeemoMood Mood, string Line, TourReply[] Replies);

/// <summary>Geemo introducing himself (issue #141): where he goes, what he says and what the player can answer.</summary>
public static class GeemoTour
{
    public static TourStop[] Script(bool updating) =>
    [
        new(TourPlace.Centre, GeemoMood.Hello,
            updating ? "Ta-da! I've had a makeover. Same games, same saves, and now I talk." : "Oh, hello! I'm Geemo. Game more.",
            [
                new("Show me around", TourAction.Next),
                new("Who are you?", TourAction.Say, "I live in your game library. I count the hours and guard the saves. Cheeky, but useful."),
            ]),
        new(TourPlace.Library, GeemoMood.Idle, "Your library: every game, and how long you've played it. No judging.", [new("Next", TourAction.Next)]),
        new(TourPlace.Backups, GeemoMood.Working, "My favourite job: copies of your saves. You play, I keep them safe.", [new("Next", TourAction.Next)]),
        new(TourPlace.Journal, GeemoMood.Cheeky, "Your journal. Write what happened, or what you swore you'd never do again.", [new("Next", TourAction.Next)]),
        new(TourPlace.Settings, GeemoMood.Hello, "Dress me up! Pick a look and watch.",
            [
                new("Retro night", TourAction.Theme, "Classic me.", "Retro night"),
                new("Cosy cream", TourAction.Theme, "Soft and warm. Very grown-up.", "Cosy cream"),
                new("Arcade", TourAction.Theme, "Insert coin!", "Arcade"),
                new("Next", TourAction.Next),
            ]),
        new(TourPlace.Settings, GeemoMood.Idle, "Too much of me? Say how loud and how lively.",
            [
                new("Mute sounds", TourAction.SoundsOff, "Mmf. Muted. Settings brings my voice back."),
                new("Sounds on", TourAction.SoundsOn, "Beep boop. Music to my ears."),
                new("Calm down", TourAction.Calm, "Okay. Sitting nicely."),
                new("Stay lively", TourAction.Lively, "Wiggle licence granted."),
                new("Next", TourAction.Next),
            ]),
        new(TourPlace.Centre, GeemoMood.Party, "That's the tour. Go on, game more!",
            updating ? [new("Back to my games", TourAction.Finish)] : [new("Add a game", TourAction.AddGame), new("Explore on my own", TourAction.Finish)]),
    ];
}
